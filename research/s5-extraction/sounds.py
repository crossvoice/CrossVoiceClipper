"""S5 measurement: special-sound detection (D35, D96, D100).

Stages, each its own process:

  select   a seeded, balanced list of labeled clips -> cache/sound-items.json
           - ASVP-ESD v2 non-speech clips by class (laugh, cry, scream, sigh, groan-pain and the
             other non-speech classes as look-alikes), mixed-voice files (suffix 66) left out;
           - ASVP-ESD speech clips (emotional speech, shouting included) as hard negatives;
           - the 180 labeled fixture clips (ordinary game and film speech, five wordless laughs).
  score    GPU: AST (AudioSet) group scores and the laughter ResNet score per clip
           -> cache/sound-scores.json, stage-score.json (times, GPU memory)
  analyze  CPU: per class, the share of clips each group's score flags at a range of thresholds,
           and per group the threshold that keeps speech false positives under 1 % and 3 %
           -> sounds-clip-level.json

The groups and the AudioSet labels that score them (max sigmoid over the group's labels):
  laughter           Laughter, Baby laughter, Giggle, Snicker, Belly laugh, Chuckle/chortle
  screams            Screaming, Yell, Battle cry, Shout, Bellow, Whoop, Children shouting
  screams-strict     Screaming, Battle cry
  cryingWhimpering   Crying/sobbing, Baby cry, Whimper, Wail/moan
  sighsEffort        Sigh, Groan, Grunt, Gasp, Pant

Usage (Git Bash, repository root, no PYTHON*/PIP_* variables):
  export CLIPPER_MODELS='%USERPROFILE%\\CrossVoiceClipper\\.local\\live-s3\\models'
  P=.local/live-s3/models/engine/python/python.exe
  $P -I research/s5-extraction/sounds.py select  .local/fixtures/s1 .local/evidence/s5-20261119/sounds
  $P -I research/s5-extraction/sounds.py score   .local/fixtures/s1 .local/evidence/s5-20261119/sounds
  $P -I research/s5-extraction/sounds.py analyze .local/fixtures/s1 .local/evidence/s5-20261119/sounds
"""

import argparse
import json
import random
import sys
import time
from collections import Counter, defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "research" / "s4-voices"))
sys.path.insert(0, str(REPO / "src" / "inference"))

from voices_lib import GpuMemorySampler, mib, write_json  # noqa: E402

ASVP = REPO / ".local" / "datasets" / "asvp-esd-v2" / "extracted" / "ASVP-ESD-Update" / "Audio"
SEED = 20261119
PER_CLASS = 120
SPEECH = 400
GROUPS = {
    "laughter": ["Laughter", "Baby laughter", "Giggle", "Snicker", "Belly laugh", "Chuckle, chortle"],
    "screams": ["Screaming", "Yell", "Battle cry", "Shout", "Bellow", "Whoop", "Children shouting"],
    "screams-strict": ["Screaming", "Battle cry"],
    "cryingWhimpering": ["Crying, sobbing", "Baby cry, infant cry", "Whimper", "Wail, moan"],
    "sighsEffort": ["Sigh", "Groan", "Grunt", "Gasp", "Pant"],
}
EXPECTED = {"laugh": {"laughter"}, "cry": {"cryingWhimpering"}, "scream": {"screams", "screams-strict"},
            "sigh": {"sighsEffort"}, "groan-pain": {"sighsEffort", "cryingWhimpering"},
            "fixture-laugh": {"laughter"}}
EXTRA_LABELS = sorted({label for labels in GROUPS.values() for label in labels}
                      | {"Speech", "Breathing", "Cough", "Sneeze", "Sniff", "Wheeze", "Snoring", "Humming",
                         "Music", "Male speech, man speaking", "Female speech, woman speaking",
                         "Conversation", "Narration, monologue", "Babbling", "Singing", "Growling"})
SAMPLE_RATE = 16000
MEL_HOP = 186
WINDOW_FRAMES = 44


# ------------------------------------------------------------------ select
def asvp_class(fields):
    """Class of an ASVP-ESD non-speech file from its emotion field and, when present, the
    non-speech sub-code in the tenth field (13 laugh, 14 cry, 16 scream, 24 sigh, 34 sniffle,
    36 panic, 44 suffering)."""
    emotion = fields[2]
    sub = fields[9] if len(fields) > 9 else None
    if emotion == "03":
        return "laugh"
    if emotion == "04":
        return {"24": "sigh", "34": "sniffle", "44": "suffering"}.get(sub, "cry")
    if emotion == "06":
        return {"16": "scream", "36": "panic"}.get(sub, "fear-other")
    return {"01": "sigh", "02": "neutral-nonspeech", "05": "anger", "07": "disgust", "08": "surprise-gasp",
            "09": "excited", "10": "pleasure", "11": "groan-pain", "12": "disappointment", "13": "breath"}[emotion]


def stage_select(fixtures, out):
    rng = random.Random(SEED)
    by_class, speech = defaultdict(list), []
    for path in sorted(ASVP.glob("*/*.wav")):
        fields = path.stem.split("-")
        if len(fields) < 9 or "66" in fields[8:]:
            continue
        item = {"file": str(path.relative_to(REPO)).replace("\\", "/"), "source": "asvp",
                "actor": fields[5], "noisy": "77" in fields[8:]}
        if fields[1] == "02":
            by_class[asvp_class(fields)].append(item)
        elif fields[1] == "01":
            speech.append({**item, "emotion": fields[2]})
    items = []
    for name, group in sorted(by_class.items()):
        for item in rng.sample(group, min(PER_CLASS, len(group))):
            items.append({**item, "class": name})
    for item in rng.sample(speech, min(SPEECH, len(speech))):
        items.append({**item, "class": "asvp-speech"})
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    for clip in manifest["clips"]:
        items.append({"file": str((fixtures / clip["file"]).resolve().relative_to(REPO)).replace("\\", "/"),
                      "source": "fixture", "actor": clip["character"],
                      "class": "fixture-laugh" if clip["category"] == "laugh" else "fixture-speech"})
    write_json(out / "cache" / "sound-items.json", {"seed": SEED, "items": items})
    print(Counter(i["class"] for i in items))


# ------------------------------------------------------------------ score
def read_16k(path):
    import numpy as np
    import soundfile
    import torch
    from torchaudio.functional import resample

    audio, rate = soundfile.read(str(path), dtype="float32", always_2d=True)
    audio = audio.mean(axis=1).astype("float32")
    if rate != SAMPLE_RATE:
        audio = resample(torch.from_numpy(audio), rate, SAMPLE_RATE).numpy()
    return np.ascontiguousarray(audio)


def laughter_frames(model, mel, audio, device):
    """The prototype's frame probabilities (laughter_model.mel_features plus a 44-frame window
    moved one frame at a time), for a whole clip at once."""
    import torch
    from torchaudio.functional import resample

    with torch.inference_mode():
        x = resample(torch.from_numpy(audio).to(device), SAMPLE_RATE, 8000)
        features = mel(x).T
        reference = 20 * features.max().clamp_min(1e-5).log10()
        features = (20 * features.clamp_min(1e-5).log10() - reference).clamp_min(-80)
        if len(features) < WINDOW_FRAMES:
            features = torch.nn.functional.pad(features, (0, 0, 0, WINDOW_FRAMES - len(features)), value=-80)
        windows = features.unfold(0, WINDOW_FRAMES, 1).permute(0, 2, 1)
        result = [model(windows[i:i + 256, None].contiguous()).flatten() for i in range(0, len(windows), 256)]
        return torch.cat(result).cpu().numpy()


def smoothed_max(probabilities):
    from scipy.ndimage import median_filter, uniform_filter1d

    if len(probabilities) < 5:
        return float(probabilities.max()) if len(probabilities) else 0.0
    return float(uniform_filter1d(median_filter(probabilities, size=5), size=5).max())


def ast_scores(processor, model, audio, device, label_index):
    """Max over 10 s windows (one window for a clip up to 10.24 s) of each group's score."""
    import torch

    step = 10 * SAMPLE_RATE
    pieces = [audio[i:i + step] for i in range(0, max(len(audio), 1), step)] or [audio]
    pieces = [p for p in pieces if len(p) >= SAMPLE_RATE // 4] or [audio]
    inputs = processor(pieces, sampling_rate=SAMPLE_RATE, return_tensors="pt")
    with torch.inference_mode():
        scores = model(**inputs.to(device)).logits.sigmoid().max(dim=0).values.cpu().numpy()
    return {group: float(max(scores[label_index[label]] for label in labels)) for group, labels in GROUPS.items()}, scores


def stage_score(fixtures, out):
    import numpy as np
    import torch
    from torchaudio.transforms import MelSpectrogram

    import clipper_inference

    items = json.loads((out / "cache" / "sound-items.json").read_text(encoding="utf-8"))["items"]
    sampler = GpuMemorySampler(0.05)
    torch.cuda.init()
    sampler.start()
    started = time.perf_counter()
    processor, ast = clipper_inference.load_sounds()
    laughter = clipper_inference.load_laughter()
    load_seconds = time.perf_counter() - started
    device = "cuda"
    mel = MelSpectrogram(sample_rate=8000, n_fft=2048, hop_length=MEL_HOP, n_mels=128, norm="slaney",
                         mel_scale="slaney", pad_mode="reflect").to(device)
    label_index = {name: int(i) for i, name in ast.config.id2label.items()}
    results, audio_seconds = [], 0.0
    ast_time = laugh_time = 0.0
    top_labels = []
    for item in items:
        audio = read_16k(REPO / item["file"])
        audio_seconds += len(audio) / SAMPLE_RATE
        at = time.perf_counter()
        groups, raw = ast_scores(processor, ast, audio, device, label_index)
        torch.cuda.synchronize()
        ast_time += time.perf_counter() - at
        at = time.perf_counter()
        frames = laughter_frames(laughter, mel, audio, device)
        laugh_time += time.perf_counter() - at
        top = np.argsort(raw)[::-1][:3]
        results.append({"file": item["file"], "class": item["class"], "seconds": round(len(audio) / SAMPLE_RATE, 2),
                        "ast": {k: round(v, 4) for k, v in groups.items()},
                        "laughter_resnet": round(smoothed_max(frames), 4),
                        "labels": {name: round(float(raw[label_index[name]]), 4) for name in EXTRA_LABELS},
                        "top": [[ast.config.id2label[int(i)], round(float(raw[i]), 3)] for i in top]})
    stage = {"items": len(items), "audio_seconds": round(audio_seconds, 1), "load_seconds": round(load_seconds, 2),
             "ast_seconds": round(ast_time, 2), "laughter_seconds": round(laugh_time, 2),
             "peak_process_dedicated_mib": mib(sampler.peak(started))}
    sampler.stop()
    write_json(out / "cache" / "sound-scores.json", results)
    write_json(out / "stage-score.json", stage)
    print(stage)


# ------------------------------------------------------------------ analyze
THRESHOLDS = [0.02, 0.05, 0.1, 0.15, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9]


def scores_of(row, group):
    return row["laughter_resnet"] if group == "laughter-resnet" else row["ast"][group]


def stage_analyze(fixtures, out):
    rows = json.loads((out / "cache" / "sound-scores.json").read_text(encoding="utf-8"))
    groups = list(GROUPS) + ["laughter-resnet"]
    classes = sorted({r["class"] for r in rows})
    flag_rate = {}
    for group in groups:
        table = {}
        for name in classes:
            values = [scores_of(r, group) for r in rows if r["class"] == name]
            table[name] = {"n": len(values), **{str(t): round(sum(v >= t for v in values) / len(values), 3)
                                                  for t in THRESHOLDS}}
        flag_rate[group] = table
    speech = [r for r in rows if r["class"] in ("asvp-speech", "fixture-speech")]
    operating = {}
    for group in groups:
        values = sorted((scores_of(r, group) for r in speech), reverse=True)
        expected_classes = [c for c, gs in EXPECTED.items()
                            if (group in gs) or (group == "laughter-resnet" and "laughter" in gs)]
        points = {}
        for limit in (0.01, 0.03):
            threshold = values[int(limit * len(values))] + 1e-6 if values else 1.0
            recall = {}
            for name in expected_classes:
                v = [scores_of(r, group) for r in rows if r["class"] == name]
                if v:
                    recall[name] = round(sum(x >= threshold for x in v) / len(v), 3)
            points[f"speech_fp_{int(limit * 100)}pct"] = {"threshold": round(threshold, 4), "recall": recall}
        operating[group] = points
    confusion = {}
    for name in classes:
        members = [r for r in rows if r["class"] == name]
        best = Counter()
        for r in members:
            g = max(("laughter", "screams-strict", "screams", "cryingWhimpering", "sighsEffort"),
                    key=lambda k: r["ast"][k])
            best[g if r["ast"][g] >= 0.1 else "none"] += 1
        confusion[name] = dict(best)
    write_json(out / "sounds-clip-level.json", {"flag_rate": flag_rate, "operating_points": operating,
                                                "top_group_at_0.1": confusion})
    for group, points in operating.items():
        print(group, json.dumps(points))
    print("top group per class (AST >= 0.1):")
    for name, c in confusion.items():
        print(f"  {name}: {c}")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("stage", choices=["select", "score", "analyze"])
    parser.add_argument("fixtures", type=Path)
    parser.add_argument("out", type=Path)
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    {"select": stage_select, "score": stage_score, "analyze": stage_analyze}[args.stage](args.fixtures, args.out)


if __name__ == "__main__":
    main()
