"""S5 measurement: special-sound candidates in real sources, for my check (D100).

For each 16 kHz WAV given: AST in 2 s windows moved by 1 s (the four groups of sounds_context.py
and the Speech score), the S4 transcription with word times, and the laughter ResNet frames. A
candidate is a run of windows whose best group reaches 0.05; its words are the transcribed words
inside it. Candidates are cut from the matching 48 kHz WAV (same name with -48k) with 0.3 s on each
side, for listening -> <out>/candidates.json and <out>/clips/*.wav

Usage (Git Bash, repository root, CLIPPER_MODELS set):
  $P -I research/s5-extraction/scan_real.py <out> <wav16k> [<wav16k> ...]
"""

import json
import sys
import time
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "research" / "s4-voices"))
sys.path.insert(0, str(REPO / "src" / "inference"))
sys.path.insert(0, str(HERE))

from sounds_context import GROUPS, read_16k  # noqa: E402
from voices_lib import write_json  # noqa: E402

SAMPLE_RATE = 16000
WINDOW, HOP = 2.0, 1.0
FLOOR = 0.05


def words_of(runner, audio):
    segments, info = runner.transcribe(audio, language=None, multilingual=True, task="transcribe", batch_size=8,
                                       beam_size=5, word_timestamps=True, vad_filter=True,
                                       condition_on_previous_text=False)
    words = []
    for segment in segments:
        for w in segment.words or []:
            words.append({"word": w.word.strip(), "start": round(w.start, 2), "end": round(w.end, 2),
                          "p": round(w.probability, 3)})
    return words, info.language


def main():
    import numpy as np
    import soundfile
    import torch

    import clipper_inference

    out = Path(sys.argv[1])
    files = [Path(p) for p in sys.argv[2:]]
    (out / "clips").mkdir(parents=True, exist_ok=True)
    _, runner = clipper_inference.load_transcription()
    transcripts = {f.stem: words_of(runner, read_16k(f)) for f in files}
    del runner
    torch.cuda.empty_cache()
    processor, ast = clipper_inference.load_sounds()
    label_index = {name: int(i) for i, name in ast.config.id2label.items()}
    groups = list(GROUPS)
    sets = [[label_index[l] for l in GROUPS[g]] for g in groups]
    speech_index = label_index["Speech"]
    candidates, windows = [], {}
    for f in files:
        audio = read_16k(f)
        size, hop = int(WINDOW * SAMPLE_RATE), int(HOP * SAMPLE_RATE)
        starts = list(range(0, max(len(audio) - size, 0) + 1, hop))
        rows, tops = [], []
        at = time.perf_counter()
        for b in range(0, len(starts), 32):
            pieces = [audio[s:s + size] for s in starts[b:b + 32]]
            inputs = processor(pieces, sampling_rate=SAMPLE_RATE, return_tensors="pt")
            with torch.inference_mode():
                raw = ast(**inputs.to("cuda")).logits.sigmoid()
            groups_scores = torch.stack([raw[:, ix].max(dim=1).values for ix in sets], dim=1)
            rows.append(torch.cat([groups_scores, raw[:, speech_index:speech_index + 1]], dim=1).cpu().numpy())
            for r in raw.cpu().numpy():
                top = np.argsort(r)[::-1][:3]
                tops.append([[ast.config.id2label[int(i)], round(float(r[i]), 2)] for i in top])
        scores = np.concatenate(rows)
        seconds = time.perf_counter() - at
        best = scores[:, :4].max(axis=1)
        words, language = transcripts[f.stem]
        windows[f.stem.replace("-16k", "")] = [{"start": i * HOP, "scores": [round(float(v), 4) for v in scores[i]],
                                                "top": tops[i]} for i in range(len(scores))]
        run = None
        runs = []
        for i, value in enumerate(best):
            if value >= FLOOR:
                run = [i, i] if run is None else [run[0], i]
            elif run is not None:
                runs.append(run)
                run = None
        if run is not None:
            runs.append(run)
        wide = soundfile.read(str(f.with_name(f.stem.replace("-16k", "-48k") + ".wav")), dtype="int16")[0]
        for first, last in runs:
            start, end = first * HOP, last * HOP + WINDOW
            part = scores[first:last + 1]
            group_scores = {g: round(float(part[:, k].max()), 3) for k, g in enumerate(groups)}
            group = max(group_scores, key=group_scores.get)
            inside = [w for w in words if w["end"] > start and w["start"] < end]
            peak = first + int(np.argmax(part[:, :4].max(axis=1)))
            name = f"{f.stem.replace('-16k', '')}_{start:06.1f}.wav"
            a, b = int(max(0, start - 0.3) * 48000), int(min(len(wide) / 48000, end + 0.3) * 48000)
            soundfile.write(str(out / "clips" / name), wide[a:b], 48000, subtype="PCM_16")
            candidates.append({"id": name[:-4], "file": f.stem.replace("-16k", ""), "start": start, "end": end,
                               "group": group, "scores": group_scores,
                               "speech": round(float(part[:, 4].max()), 3),
                               "words": " ".join(w["word"] for w in inside), "top_labels": tops[peak],
                               "clip": f"clips/{name}"})
        print(f"{f.name}: {len(runs)} candidates, AST {seconds:.1f} s for {len(audio) / SAMPLE_RATE:.0f} s, "
              f"language {language}", flush=True)
    write_json(out / "windows.json", {"window": WINDOW, "hop": HOP, "columns": groups + ["Speech"],
                                      "files": windows})
    write_json(out / "candidates.json", {"window": WINDOW, "hop": HOP, "floor": FLOOR, "candidates": candidates,
                                         "transcripts": {k: v[0] for k, v in transcripts.items()}})


if __name__ == "__main__":
    main()
