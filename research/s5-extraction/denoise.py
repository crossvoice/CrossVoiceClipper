"""S5 measurement: noise reduction (D99), MossFormer2_SE_48K against DeepFilterNet3.

Runs in the research environment `.local/venvs/s5-denoise` (the engine's Python with its packages,
plus einops and rotary-embedding-torch). MossFormer2_SE_48K (ClearerVoice-Studio, Apache-2.0) runs on
the GPU with PyTorch; DeepFilterNet3 (a third-party ONNX conversion, MIT/Apache) runs on the processor
with the engine's onnxruntime, which gives the same sound as the GPU would: only quality is compared.

  synthetic  30 clean voice lines (my Tarkov videos, studio recordings at 48 kHz) mixed with 30
             stretches of my Mandalorian copies where no phrase was transcribed (music and
             effects), at 0, 5 and 10 dB. Against the clean line: SI-SDR, the ECAPA cosine, the boss
             centroid's recognition (S4 rule, 0.35) and the word error of the transcription.
  real       my 17 phrases marked «Es Mando, con ruido» (D92), cut with S4's listening margins:
             the ECAPA cosine to Mando's reference centroid before and after cleaning.
  page       a blind listening page: each real phrase and 6 mixtures in three versions (original and
             both models) in a seeded random order per item; I pick the best.
  score      my choices by model.

Usage (Git Bash, repository root):
  V=.local/venvs/s5-denoise/Scripts/python.exe
  export CLIPPER_MODELS='%USERPROFILE%\\CrossVoiceClipper\\.local\\live-s3\\models'
  $V -I research/s5-extraction/denoise.py synthetic .local/evidence/s5-20261119/denoise
  $V -I research/s5-extraction/denoise.py real      .local/evidence/s5-20261119/denoise
  $V -I research/s5-extraction/denoise.py page      .local/evidence/s5-20261119/denoise
  python research/s5-extraction/my_check.py serve-dir .local/evidence/s5-20261119/denoise/page 8766
  $V -I research/s5-extraction/denoise.py score     .local/evidence/s5-20261119/denoise
"""

import json
import random
import sqlite3
import subprocess
import sys
import time
import types
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "research" / "s4-voices"))
sys.path.insert(0, str(REPO / "src" / "inference"))

from voices_lib import Encoder, write_json  # noqa: E402

LOCAL = REPO / ".local"
DENOISE = LOCAL / "research" / "s5-denoise"
FFMPEG = LOCAL / "live-s3" / "models" / "tools" / "ffmpeg" / "ffmpeg.exe"
TARKOV = LOCAL / "datasets" / "my-tarkov-voicelines"
MY_CHECK = LOCAL / "evidence" / "s5-20261119" / "my-check"
LIBRARY = Path(r"%USERPROFILE%\Documents\CrossVoice Clipper\Library\Mandalorian")
PROJECT_DB = DENOISE / "my-mandalorian" / "clipper-project.db"  # a copy, never the live file
SEED = 20261119
SR = 48000


# ------------------------------------------------------------------ audio
def ffmpeg_read(path, start=0.0, seconds=None, rate=SR):
    import numpy as np

    args = [str(FFMPEG), "-v", "error", "-ss", f"{start:.3f}"]
    if seconds is not None:
        args += ["-t", f"{seconds:.3f}"]
    args += ["-i", str(path), "-ac", "1", "-ar", str(rate), "-f", "f32le", "-"]
    data = subprocess.run(args, capture_output=True, check=True).stdout
    return np.frombuffer(data, dtype="float32").copy()


def to16k(audio):
    import torch
    from torchaudio.functional import resample

    return resample(torch.from_numpy(audio), SR, 16000).numpy()


def rms(x):
    import numpy as np

    return float(np.sqrt(np.mean(np.square(x, dtype="float64")) + 1e-12))


def si_sdr(estimate, reference):
    import numpy as np

    n = min(len(estimate), len(reference))
    e, r = estimate[:n].astype("float64"), reference[:n].astype("float64")
    r = r - r.mean()
    e = e - e.mean()
    target = (e @ r) / (r @ r + 1e-12) * r
    noise = e - target
    return float(10 * np.log10((target @ target + 1e-12) / (noise @ noise + 1e-12)))


def write_wav(path, audio):
    import numpy as np
    import soundfile

    peak = float(np.max(np.abs(audio))) if len(audio) else 0.0
    if peak > 0.99:
        audio = audio * (0.99 / peak)
    soundfile.write(str(path), audio, SR, subtype="PCM_16")


# ------------------------------------------------------------------ models
class MossFormer2:
    """MossFormer2_SE_48K with ClearerVoice-Studio's 48 kHz one-pass decoding (decode.py), for clips up to
    20 s: Kaldi fbank (60 bins, 40 ms Hamming frames every 8 ms) with its deltas -> mask -> STFT x mask ->
    inverse STFT."""

    def __init__(self):
        import torch

        sys.modules.setdefault("torchinfo", types.SimpleNamespace(summary=lambda *a, **k: None))
        sys.path.insert(0, str(DENOISE / "mossformer2-code"))
        from models.mossformer2_se.mossformer2_se_wrapper import TestNet

        self.torch = torch
        self.model = TestNet()
        checkpoint = torch.load(DENOISE / "mossformer2-weights" / "last_best_checkpoint.pt", map_location="cpu",
                                weights_only=True)
        state = checkpoint.get("model", checkpoint)
        own = self.model.state_dict()
        loaded = 0
        for key in own:
            for candidate in (key, "module." + key, "model." + key, "module.model." + key):
                if candidate in state and state[candidate].shape == own[key].shape:
                    own[key] = state[candidate]
                    loaded += 1
                    break
        if loaded != len(own):
            raise RuntimeError(f"MossFormer2: loaded {loaded} of {len(own)} tensors")
        self.model.load_state_dict(own)
        self.model = self.model.to("cuda").eval()

    def enhance(self, audio):
        import torchaudio

        torch = self.torch
        torch.manual_seed(SEED)
        length = len(audio)
        # A frame-length tail of silence, so the uncentered STFT's frames cover the clip's last samples.
        x = torch.from_numpy(audio.astype("float32")) * 32768.0
        x = torch.cat([x, torch.zeros(1920)])
        with torch.inference_mode():
            fbank = torchaudio.compliance.kaldi.fbank(x.unsqueeze(0), dither=1.0, frame_length=40.0,
                                                      frame_shift=8.0, num_mel_bins=60, sample_frequency=SR,
                                                      window_type="hamming")
            tr = fbank.transpose(0, 1)
            d1 = torchaudio.functional.compute_deltas(tr)
            d2 = torchaudio.functional.compute_deltas(d1)
            features = torch.cat([fbank, d1.transpose(0, 1), d2.transpose(0, 1)], dim=1).unsqueeze(0).to("cuda")
            mask = self.model(features)[-1]
            window = torch.hamming_window(1920, periodic=False, device="cuda")
            spectrum = torch.stft(x.to("cuda"), 1920, 384, 1920, center=False, window=window, return_complex=True)
            masked = spectrum * mask.permute(2, 1, 0)[:, :, 0]
            out = torch.istft(masked, n_fft=1920, hop_length=384, win_length=1920, window=window, center=False,
                              length=len(x))
        return (out[:length] / 32768.0).float().cpu().numpy()


class DeepFilter3:
    def __init__(self):
        sys.path.insert(0, str(DENOISE / "dfn3-onnx"))
        from DeepFilterNet3Onnx import DeepFilterNet3Onnx

        self.model = DeepFilterNet3Onnx(str(DENOISE / "dfn3-onnx"))

    def enhance(self, audio):
        return self.model.enhance(audio, sr=SR)


def timed(model, audio):
    import torch

    start = time.perf_counter()
    out = model.enhance(audio)
    if torch.cuda.is_available():
        torch.cuda.synchronize()
    return out, time.perf_counter() - start


# ------------------------------------------------------------------ helpers
def word_error(hyp, ref):
    import re

    h = re.findall(r"[a-z0-9']+", hyp.lower())
    r = re.findall(r"[a-z0-9']+", ref.lower())
    d = list(range(len(h) + 1))
    for i, rw in enumerate(r, 1):
        prev, d[0] = d[0], i
        for j, hw in enumerate(h, 1):
            prev, d[j] = d[j], min(d[j] + 1, d[j - 1] + 1, prev + (rw != hw))
    return d[len(h)] / max(len(r), 1)


def transcribe_text(runner, audio16):
    segments, _ = runner.transcribe(audio16, language="en", task="transcribe", batch_size=8, beam_size=5,
                                    word_timestamps=False, vad_filter=False, condition_on_previous_text=False)
    return " ".join(s.text.strip() for s in segments).strip()


def centroid(vectors):
    import numpy as np

    c = np.mean(np.stack(vectors), axis=0)
    return c / max(float(np.linalg.norm(c)), 1e-8)


# ------------------------------------------------------------------ synthetic
def clean_lines(rng):
    """30 voice lines of 1-5 s from the Tarkov transcripts, away from the windows of my check."""
    from voices_lib import utterances

    data = json.loads((MY_CHECK / "candidates.json").read_text(encoding="utf-8"))
    lines = []
    for file in ("IpKEf8Mwp04", "WiWP7_FyfCs"):
        words = [{"word": w["word"], "start": w["start"], "end": w["end"]} for w in data["transcripts"][f"{file}-16k"]]
        for group in utterances(words):
            start, end = group[0]["start"], group[-1]["end"]
            if 1.0 <= end - start <= 5.0:
                lines.append({"file": file, "start": start, "end": end,
                              "text": " ".join(w["word"] for w in group).strip()})
    rng.shuffle(lines)
    return lines[:30]


def background_stretches(rng, count=30, seconds=6.0):
    """Stretches of the Mandalorian copies with no phrase for `seconds` + 2 s around them."""
    db = sqlite3.connect(f"file:{PROJECT_DB}?mode=ro", uri=True)
    items = db.execute("select id, audio_file, duration_ms from source_items where audio_file is not null").fetchall()
    gaps = []
    for item_id, audio_file, duration in items:
        spans = sorted(db.execute("select start_ms, end_ms from phrases where item_id=?", (item_id,)).fetchall())
        previous = 60000  # skip the first minute (titles)
        for start, end in spans:
            if start - previous >= (seconds + 2) * 1000:
                gaps.append((audio_file, (previous + start) / 2000 - seconds / 2))
            previous = max(previous, end)
    rng.shuffle(gaps)
    return gaps[:count]


def stage_synthetic(out):
    import numpy as np

    import clipper_inference

    rng = random.Random(SEED)
    out.mkdir(parents=True, exist_ok=True)
    (out / "synthetic").mkdir(exist_ok=True)
    lines = clean_lines(rng)
    beds = background_stretches(rng)
    audio = {f: ffmpeg_read(TARKOV / f"{f}-48k.wav") for f in ("IpKEf8Mwp04", "WiWP7_FyfCs")}
    encoder = Encoder(clipper_inference.load_voices())
    # Boss centroids from every other line of each video.
    centroids = {}
    data = json.loads((MY_CHECK / "candidates.json").read_text(encoding="utf-8"))
    from voices_lib import utterances
    for f in audio:
        words = [{"word": w["word"], "start": w["start"], "end": w["end"]} for w in data["transcripts"][f"{f}-16k"]]
        vectors = []
        used = [(l["start"], l["end"]) for l in lines if l["file"] == f]
        for group in utterances(words):
            s, e = group[0]["start"], group[-1]["end"]
            if e - s >= 0.6 and not any(a < e and b > s for a, b in used):
                v = encoder.encode(to16k(audio[f][int(s * SR):int(e * SR)]))
                if v is not None:
                    vectors.append(v)
        centroids[f] = centroid(vectors)
    items = []
    for index, (line, (bed_file, bed_start)) in enumerate(zip(lines, beds)):
        clean = audio[line["file"]][int((line["start"] - 0.1) * SR):int((line["end"] + 0.25) * SR)]
        bed = ffmpeg_read(LIBRARY / bed_file, bed_start, len(clean) / SR)
        if len(bed) < len(clean):
            bed = np.pad(bed, (0, len(clean) - len(bed)))
        for snr in (0, 5, 10):
            gain = rms(clean) / max(rms(bed), 1e-6) / (10 ** (snr / 20))
            items.append({"id": f"s{index:02d}_{snr:02d}db", "line": line, "snr": snr,
                          "clean": clean, "noisy": clean + bed[:len(clean)] * gain})
    del encoder
    models = {"mossformer2": MossFormer2(), "deepfilter3": DeepFilter3()}
    _, runner = clipper_inference.load_transcription()
    encoder = Encoder(clipper_inference.load_voices())
    rows, seconds = [], {name: 0.0 for name in models}
    for item in items:
        versions = {"noisy": item["noisy"]}
        for name, model in models.items():
            versions[name], spent = timed(model, item["noisy"])
            seconds[name] += spent
        reference = transcribe_text(runner, to16k(item["clean"]))
        clean_vec = encoder.encode(to16k(item["clean"]))
        boss = centroids[item["line"]["file"]]
        other = centroids["WiWP7_FyfCs" if item["line"]["file"] == "IpKEf8Mwp04" else "IpKEf8Mwp04"]
        row = {"id": item["id"], "snr": item["snr"], "seconds": round(len(item["clean"]) / SR, 2),
               "reference_text": reference}
        for name, version in versions.items():
            v = encoder.encode(to16k(version))
            row[name] = {"si_sdr": round(si_sdr(version, item["clean"]), 2),
                         "cosine_to_clean": round(float(v @ clean_vec), 3) if v is not None else None,
                         "boss_cosine": round(float(v @ boss), 3) if v is not None else None,
                         "boss_recognized": bool(v is not None and float(v @ boss) >= 0.35
                                                 and float(v @ boss) - float(v @ other) >= 0.10),
                         "wer": round(word_error(transcribe_text(runner, to16k(version)), reference), 3)}
            write_wav(out / "synthetic" / f"{item['id']}_{name}.wav", version)
        write_wav(out / "synthetic" / f"{item['id']}_clean.wav", item["clean"])
        rows.append(row)
    audio_seconds = sum(r["seconds"] for r in rows)
    summary = {}
    for snr in (0, 5, 10):
        part = [r for r in rows if r["snr"] == snr]
        summary[str(snr)] = {name: {
            "si_sdr_median": round(float(np.median([r[name]["si_sdr"] for r in part])), 2),
            "cosine_to_clean_median": round(float(np.median([r[name]["cosine_to_clean"] for r in part
                                                              if r[name]["cosine_to_clean"] is not None])), 3),
            "boss_recognized": sum(r[name]["boss_recognized"] for r in part),
            "wer_mean": round(float(np.mean([r[name]["wer"] for r in part])), 3)}
            for name in ("noisy", "mossformer2", "deepfilter3")}
    timing = {name: {"seconds": round(s, 2), "realtime_factor": round(s / audio_seconds, 4)} for name, s in seconds.items()}
    write_json(out / "synthetic.json", {"summary": summary, "timing": timing, "rows": rows, "n": len(rows)})
    print(json.dumps({"summary": summary, "timing": timing}, indent=1))


# ------------------------------------------------------------------ real
def stage_real(out):
    import numpy as np

    import clipper_inference

    db = sqlite3.connect(f"file:{PROJECT_DB}?mode=ro", uri=True)
    files = dict(db.execute("select id, audio_file from source_items").fetchall())
    voices = dict(db.execute("select id, name from voices").fetchall())
    mando = next(v for v, n in voices.items() if n == "Mando")
    noisy = db.execute("select phrase_id, item_id, start_ms, end_ms, text from phrase_labels "
                       "where kind='Noisy' order by labeled_utc").fetchall()
    references = db.execute("select item_id, start_ms, end_ms, voice_id from phrase_labels where kind='Voice'").fetchall()
    encoder = Encoder(clipper_inference.load_voices())
    centroids = {}
    for voice_id in {r[3] for r in references}:
        vectors = []
        for item_id, start, end, vid in references:
            if vid == voice_id:
                v = encoder.encode(to16k(ffmpeg_read(LIBRARY / files[item_id], start / 1000,
                                                     (end - start) / 1000)))
                if v is not None:
                    vectors.append(v)
        if len(vectors) >= 3:
            centroids[voices[voice_id]] = centroid(vectors)
    models = {"mossformer2": MossFormer2(), "deepfilter3": DeepFilter3()}
    (out / "real").mkdir(parents=True, exist_ok=True)
    rows = []
    for n, (phrase_id, item_id, start, end, text) in enumerate(noisy):
        a, b = max(0, start - 100) / 1000, (end + 250) / 1000
        original = ffmpeg_read(LIBRARY / files[item_id], a, b - a)
        versions = {"original": original}
        for name, model in models.items():
            versions[name], _ = timed(model, original)
        row = {"n": n + 1, "phrase": phrase_id, "text": text, "seconds": round(len(original) / SR, 2)}
        for name, version in versions.items():
            v = encoder.encode(to16k(version))
            sims = {c: round(float(v @ vec), 3) for c, vec in centroids.items()} if v is not None else {}
            best = max(sims, key=sims.get) if sims else None
            row[name] = {"mando_cosine": sims.get("Mando"), "closest": best}
            write_wav(out / "real" / f"r{n + 1:02d}_{name}.wav", version)
        rows.append(row)
    summary = {name: {"mando_cosine_median": round(float(np.median([r[name]["mando_cosine"] for r in rows
                                                                    if r[name]["mando_cosine"] is not None])), 3),
                      "closest_is_mando": sum(r[name]["closest"] == "Mando" for r in rows),
                      "mando_at_0.35": sum((r[name]["mando_cosine"] or 0) >= 0.35 for r in rows)}
               for name in ("original", "mossformer2", "deepfilter3")}
    write_json(out / "real.json", {"characters": sorted(centroids), "summary": summary, "rows": rows})
    print(json.dumps({"characters": sorted(centroids), "summary": summary}, indent=1))


# ------------------------------------------------------------------ listening page
PAGE = """<!doctype html>
<html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Reducción de ruido a ciegas</title>
<style>
:root{--bg:#0b0d12;--card:#151922;--line:#262c38;--text:#e8ebf1;--muted:#9aa3b2;--accent:#3b82f6;--ok:#22c55e}
body{margin:0;background:var(--bg);color:var(--text);font:15px/1.45 "Segoe UI",system-ui,sans-serif}
main{max-width:980px;margin:0 auto;padding:24px 16px 64px}
h1{font-size:22px;margin:0 0 6px} p{color:var(--muted);margin:0 0 18px}
.bar{position:sticky;top:0;background:var(--bg);padding:10px 0;border-bottom:1px solid var(--line);margin-bottom:16px}
.item{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:14px;margin-bottom:12px}
.item.done{border-color:#1e3a8a}
.row{display:flex;gap:10px;align-items:center;flex-wrap:wrap;margin:6px 0}
.label{min-width:24px;font-weight:600} audio{height:32px;flex:1;min-width:220px}
.text{color:var(--muted);font-style:italic;margin-bottom:6px}
.answers{display:flex;flex-wrap:wrap;gap:8px;margin-top:8px}
button{background:#1c2230;color:var(--text);border:1px solid var(--line);border-radius:8px;padding:7px 12px;cursor:pointer;font:inherit}
button.on{background:var(--accent);border-color:var(--accent);color:#fff}
.saved{color:var(--ok);font-size:13px;margin-left:8px}
</style></head><body><main>
<h1>Reducción de ruido a ciegas</h1>
<p>Cada frase está tres veces, en un orden distinto cada vez: la original y dos versiones limpiadas. Elige la que suena mejor para usarla como clip: voz clara, natural y sin cortes. Si ninguna mejora a otra, elige «Igual». Las respuestas se guardan solas.</p>
<div class="bar"><span id="count"></span><span class="saved" id="saved"></span></div>
<div id="list"></div>
</main><script>
const ITEMS = __ITEMS__;
let answers = {};
const list = document.getElementById('list');
function render(){
  list.innerHTML = '';
  for (const it of ITEMS){
    const div = document.createElement('div'); div.className = 'item' + (answers[it.n] ? ' done' : '');
    let html = `<div class="text">${it.n}. «${it.text}»</div>`;
    it.versions.forEach((v, i) => { html += `<div class="row"><span class="label">${i+1}</span><audio controls preload="none" src="${v}"></audio></div>`; });
    html += '<div class="answers"></div>';
    div.innerHTML = html;
    const box = div.querySelector('.answers');
    const options = it.versions.map((_, i) => [String(i+1), 'Mejor la ' + (i+1)]).concat([['same', 'Igual']]);
    for (const [key, label] of options){
      const b = document.createElement('button'); b.textContent = label; if (answers[it.n] === key) b.className = 'on';
      b.onclick = () => save(it.n, key); box.appendChild(b);
    }
    list.appendChild(div);
  }
  document.getElementById('count').textContent = `${Object.keys(answers).length} de ${ITEMS.length} respondidas`;
}
async function save(n, key){
  answers[n] = key; render();
  const r = await fetch('answers', {method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify(answers)});
  document.getElementById('saved').textContent = r.ok ? 'Guardado' : 'No se pudo guardar';
}
fetch('answers.json').then(r => r.ok ? r.json() : {}).then(a => { answers = a || {}; render(); }).catch(render);
</script></body></html>
"""


def stage_page(out):
    import shutil

    rng = random.Random(SEED)
    page = out / "page"
    (page / "audio").mkdir(parents=True, exist_ok=True)
    real = json.loads((out / "real.json").read_text(encoding="utf-8"))["rows"]
    synthetic = json.loads((out / "synthetic.json").read_text(encoding="utf-8"))["rows"]
    picks = [r for r in synthetic if r["snr"] in (0, 5)]
    rng.shuffle(picks)
    entries = [("real", f"r{r['n']:02d}", r["text"], "original") for r in real]
    entries += [("synthetic", r["id"], r["reference_text"], "noisy") for r in picks[:6]]
    rng.shuffle(entries)
    items, key = [], []
    for n, (kind, base, text, first) in enumerate(entries, 1):
        names = [first, "mossformer2", "deepfilter3"]
        rng.shuffle(names)
        versions = []
        for i, name in enumerate(names, 1):
            target = f"audio/{n:02d}_{i}.wav"
            shutil.copyfile(out / kind / f"{base}_{name}.wav", page / target)
            versions.append(target)
        items.append({"n": n, "text": text, "versions": versions})
        key.append({"n": n, "kind": kind, "base": base, "order": names})
    (page / "index.html").write_text(PAGE.replace("__ITEMS__", json.dumps(items, ensure_ascii=False)), encoding="utf-8")
    write_json(out / "page-key.json", key)
    print(f"{len(items)} items")


def stage_score(out):
    key = json.loads((out / "page-key.json").read_text(encoding="utf-8"))
    answers = json.loads((out / "page" / "answers.json").read_text(encoding="utf-8"))
    tally = {"original": 0, "mossformer2": 0, "deepfilter3": 0, "same": 0}
    by_kind = {}
    rows = []
    for k in key:
        a = answers.get(str(k["n"]))
        if a is None:
            continue
        choice = "same" if a == "same" else k["order"][int(a) - 1]
        choice = "original" if choice == "noisy" else choice
        tally[choice] += 1
        by_kind.setdefault(k["kind"], {"original": 0, "mossformer2": 0, "deepfilter3": 0, "same": 0})[choice] += 1
        rows.append({**k, "choice": choice})
    write_json(out / "page-results.json", {"tally": tally, "by_kind": by_kind, "rows": rows})
    print(json.dumps({"tally": tally, "by_kind": by_kind}, indent=1))


if __name__ == "__main__":
    stage, out = sys.argv[1], Path(sys.argv[2])
    out.mkdir(parents=True, exist_ok=True)
    {"synthetic": stage_synthetic, "real": stage_real, "page": stage_page, "score": stage_score}[stage](out)
