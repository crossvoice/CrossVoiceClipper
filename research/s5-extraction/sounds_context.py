"""S5 measurement: special-sound detection inside real audio (D35, D96, D100).

Clip-level scores (sounds.py) say whether AST recognizes a sound alone. Here the sounds are inserted
into the five real fixture excerpts (15 minutes of films, a stream and a game) at known times, and
AST scans the audio in sliding windows, as preparation would.

Stages, each its own process:

  mix       CPU: three mixtures per excerpt, 12 events each (180 in all), drawn from the ASVP-ESD
            classes laugh, cry, scream, sigh and groan-pain, plus look-alikes (breath, surprise-gasp,
            sniffle, disgust). Half fall in pauses, half over speech (the S4 utterance spans). An
            event longer than 3 s keeps its loudest 3 s. Its level is the excerpt's speech level
            plus a random -6..+3 dB. -> mix/*.wav, mix/truth.json
  detect    GPU: AST over every mixture and plain excerpt, in windows of 1, 2 and 3 s moved by half
            a window; per window the four groups' scores and the Speech score
            -> cache/context-windows.npz, stage-detect.json (seconds per audio minute, GPU memory)
  evaluate  CPU: per window size, group and threshold: recall (in pauses and over speech), the
            share found under the wrong group, false alarms per minute on the plain excerpts, and
            edge errors -> sounds-context.json

Groups (max sigmoid over their AudioSet labels), refined after the clip-level table:
  laughter          Laughter, Baby laughter, Giggle, Snicker, Belly laugh, Chuckle/chortle
  screams           Screaming, Battle cry
  cryingWhimpering  Crying/sobbing, Baby cry, Whimper, Wail/moan
  sighsEffort       Sigh, Groan, Grunt

A detection is the run of consecutive windows at or above the threshold, from the first window's
start to the last window's end. It finds an event when it overlaps it by at least 0.2 s.

Usage (Git Bash, repository root, no PYTHON*/PIP_* variables, CLIPPER_MODELS set):
  P=.local/live-s3/models/engine/python/python.exe
  $P -I research/s5-extraction/sounds_context.py mix      .local/fixtures/s1 .local/evidence/s5-20261119/sounds
  $P -I research/s5-extraction/sounds_context.py detect   .local/fixtures/s1 .local/evidence/s5-20261119/sounds
  $P -I research/s5-extraction/sounds_context.py evaluate .local/fixtures/s1 .local/evidence/s5-20261119/sounds
"""

import argparse
import json
import random
import sys
import time
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "research" / "s4-voices"))
sys.path.insert(0, str(REPO / "src" / "inference"))

from voices_lib import GpuMemorySampler, mib, write_json  # noqa: E402

S4_TRANSCRIPTS = REPO / ".local" / "evidence" / "s4-20261119" / "measure" / "cache" / "transcripts.json"
EXCERPTS = ["futurama-s01e01", "rickmorty-s01e01", "neenoh-stream", "squireboy-battlecries", "tarkov-scav"]
SEED = 20261119
SAMPLE_RATE = 16000
GROUPS = {
    "laughter": ["Laughter", "Baby laughter", "Giggle", "Snicker", "Belly laugh", "Chuckle, chortle"],
    "screams": ["Screaming", "Battle cry"],
    "cryingWhimpering": ["Crying, sobbing", "Baby cry, infant cry", "Whimper", "Wail, moan"],
    "sighsEffort": ["Sigh", "Groan", "Grunt"],
}
TARGET = {"laugh": "laughter", "cry": "cryingWhimpering", "scream": "screams", "sigh": "sighsEffort",
          "groan-pain": "sighsEffort"}
LOOKALIKES = ["breath", "surprise-gasp", "sniffle", "disgust"]
WINDOWS = [1.0, 2.0, 3.0]
THRESHOLDS = [0.05, 0.1, 0.15, 0.2, 0.3, 0.4, 0.5, 0.6]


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


def rms(x):
    import numpy as np

    return float(np.sqrt(np.mean(np.square(x, dtype="float64")) + 1e-12))


def loudest(audio, seconds=3.0):
    import numpy as np

    n = int(seconds * SAMPLE_RATE)
    if len(audio) <= n:
        return audio
    frame = SAMPLE_RATE // 20
    energy = np.convolve(np.square(audio), np.ones(n), mode="valid")[::frame]
    start = int(np.argmax(energy)) * frame
    return audio[start:start + n]


# ------------------------------------------------------------------ mix
def stage_mix(fixtures, out):
    import numpy as np
    import soundfile

    rng = random.Random(SEED)
    items = json.loads((out / "cache" / "sound-items.json").read_text(encoding="utf-8"))["items"]
    pools = defaultdict(list)
    for item in items:
        if item["class"] in TARGET or item["class"] in LOOKALIKES:
            pools[item["class"]].append(item)
    for pool in pools.values():
        rng.shuffle(pool)
    transcripts = json.loads(S4_TRANSCRIPTS.read_text(encoding="utf-8"))
    order = list(TARGET) * 2 + LOOKALIKES[:2]  # 12 events: 2 per target class, 2 look-alikes
    taken = defaultdict(int)
    (out / "mix").mkdir(parents=True, exist_ok=True)
    truth = {"seed": SEED, "files": {}}
    for name in EXCERPTS:
        base = read_16k(fixtures / "excerpts" / f"{name}.wav")
        speech = [(u["start"], u["end"]) for u in transcripts[name]["utterances"]]
        speech_audio = np.concatenate([base[int(a * SAMPLE_RATE):int(b * SAMPLE_RATE)] for a, b in speech]) \
            if speech else base
        level = rms(speech_audio)
        for copy in range(3):
            mixed = base.copy()
            events, busy = [], []
            kinds = order[:10] + [LOOKALIKES[(copy * 2) % 4], LOOKALIKES[(copy * 2 + 1) % 4]]
            rng.shuffle(kinds)
            for index, kind in enumerate(kinds):
                pool = pools[kind]
                item = pool[taken[kind] % len(pool)]
                taken[kind] += 1
                sound = loudest(read_16k(REPO / item["file"]))
                length = len(sound) / SAMPLE_RATE
                want_gap = index % 2 == 0
                for _ in range(400):
                    start = rng.uniform(1.0, len(base) / SAMPLE_RATE - length - 1.0)
                    end = start + length
                    over = any(a < end + 0.3 and b > start - 0.3 for a, b in speech)
                    clash = any(a < end + 1.0 and b > start - 1.0 for a, b in busy)
                    if not clash and over != want_gap:
                        break
                gain = level * 10 ** (rng.uniform(-6, 3) / 20) / max(rms(sound), 1e-6)
                at = int(start * SAMPLE_RATE)
                mixed[at:at + len(sound)] += sound * gain
                busy.append((start, end))
                events.append({"kind": kind, "group": TARGET.get(kind), "start": round(start, 3),
                               "end": round(end, 3), "over_speech": over, "file": item["file"]})
            peak = float(np.max(np.abs(mixed)))
            if peak > 0.99:
                mixed *= 0.99 / peak
            file = f"{name}__mix{copy}.wav"
            soundfile.write(str(out / "mix" / file), mixed, SAMPLE_RATE, subtype="PCM_16")
            truth["files"][file] = {"excerpt": name, "events": sorted(events, key=lambda e: e["start"])}
    write_json(out / "mix" / "truth.json", truth)
    n = sum(len(f["events"]) for f in truth["files"].values())
    print(f"{len(truth['files'])} mixtures, {n} events")


# ------------------------------------------------------------------ detect
def stage_detect(fixtures, out):
    import numpy as np
    import torch

    import clipper_inference

    truth = json.loads((out / "mix" / "truth.json").read_text(encoding="utf-8"))
    files = [(name, fixtures / "excerpts" / f"{name}.wav") for name in EXCERPTS]
    files += [(file, out / "mix" / file) for file in truth["files"]]
    sampler = GpuMemorySampler(0.05)
    torch.cuda.init()
    sampler.start()
    started = time.perf_counter()
    processor, ast = clipper_inference.load_sounds()
    load_seconds = time.perf_counter() - started
    label_index = {name: int(i) for i, name in ast.config.id2label.items()}
    columns = list(GROUPS) + ["Speech"]
    index_sets = [[label_index[l] for l in labels] for labels in GROUPS.values()] + [[label_index["Speech"]]]
    arrays, timing = {}, {}
    audio_minutes = 0.0
    for window in WINDOWS:
        seconds = 0.0
        for name, path in files:
            audio = read_16k(path)
            if window == WINDOWS[0]:
                audio_minutes += len(audio) / SAMPLE_RATE / 60
            size, hop = int(window * SAMPLE_RATE), int(window * SAMPLE_RATE / 2)
            starts = list(range(0, max(len(audio) - size, 0) + 1, hop))
            at = time.perf_counter()
            scores = []
            for b in range(0, len(starts), 32):
                pieces = [audio[s:s + size] for s in starts[b:b + 32]]
                inputs = processor(pieces, sampling_rate=SAMPLE_RATE, return_tensors="pt")
                with torch.inference_mode():
                    raw = ast(**inputs.to("cuda")).logits.sigmoid()
                scores.append(torch.stack([raw[:, ix].max(dim=1).values for ix in index_sets], dim=1).cpu().numpy())
            torch.cuda.synchronize()
            seconds += time.perf_counter() - at
            arrays[f"{window}|{name}"] = np.concatenate(scores)
        timing[str(window)] = {"seconds": round(seconds, 2), "seconds_per_audio_minute": round(seconds / audio_minutes, 3)}
    np.savez_compressed(out / "cache" / "context-windows.npz", **arrays)
    stage = {"columns": columns, "audio_minutes": round(audio_minutes, 2), "load_seconds": round(load_seconds, 2),
             "windows": timing, "peak_process_dedicated_mib": mib(sampler.peak(started))}
    sampler.stop()
    write_json(out / "stage-detect.json", stage)
    print(stage)


# ------------------------------------------------------------------ evaluate
def detections(scores, window, threshold):
    hop = window / 2
    result, run = [], None
    for i, value in enumerate(scores):
        if value >= threshold:
            run = [i, i, value] if run is None else [run[0], i, max(run[2], value)]
        elif run is not None:
            result.append((run[0] * hop, run[1] * hop + window, run[2]))
            run = None
    if run is not None:
        result.append((run[0] * hop, run[1] * hop + window, run[2]))
    return result


def overlap(a, b):
    return min(a[1], b[1]) - max(a[0], b[0])


def stage_evaluate(fixtures, out):
    import numpy as np

    truth = json.loads((out / "mix" / "truth.json").read_text(encoding="utf-8"))
    arrays = np.load(out / "cache" / "context-windows.npz")
    groups = list(GROUPS)
    plain_minutes = 15.0
    report = {}
    for window in WINDOWS:
        per = {}
        for g_index, group in enumerate(groups):
            rows = {}
            for threshold in THRESHOLDS:
                plain = []
                for name in EXCERPTS:
                    plain += [(name, d) for d in detections(arrays[f"{window}|{name}"][:, g_index], window, threshold)]
                found = {"gap": [0, 0], "speech": [0, 0]}
                lookalike_hits, starts, ends = [0, 0], [], []
                for file, info in truth["files"].items():
                    dets = detections(arrays[f"{window}|{file}"][:, g_index], window, threshold)
                    for event in info["events"]:
                        span = (event["start"], event["end"])
                        hit = [d for d in dets if overlap(d, span) >= 0.2]
                        if event["group"] == group:
                            key = "speech" if event["over_speech"] else "gap"
                            found[key][1] += 1
                            if hit:
                                found[key][0] += 1
                                starts.append(abs(hit[0][0] - span[0]))
                                ends.append(abs(hit[-1][1] - span[1]))
                        elif event["group"] is None:
                            lookalike_hits[1] += 1
                            lookalike_hits[0] += bool(hit)
                wrong = 0
                others = [e for f in truth["files"].values() for e in f["events"] if e["group"] not in (None, group)]
                for file, info in truth["files"].items():
                    dets = detections(arrays[f"{window}|{file}"][:, g_index], window, threshold)
                    for event in info["events"]:
                        if event["group"] not in (None, group):
                            wrong += any(overlap(d, (event["start"], event["end"])) >= 0.2 for d in dets)
                total = found["gap"][1] + found["speech"][1]
                rows[str(threshold)] = {
                    "recall": round((found["gap"][0] + found["speech"][0]) / total, 3) if total else None,
                    "recall_in_pauses": round(found["gap"][0] / found["gap"][1], 3) if found["gap"][1] else None,
                    "recall_over_speech": round(found["speech"][0] / found["speech"][1], 3) if found["speech"][1] else None,
                    "events": total,
                    "other_groups_flagged": round(wrong / len(others), 3) if others else None,
                    "lookalikes_flagged": round(lookalike_hits[0] / lookalike_hits[1], 3) if lookalike_hits[1] else None,
                    "plain_detections_per_minute": round(len(plain) / plain_minutes, 2),
                    "plain_detections": [[n, round(d[0], 1), round(d[1], 1), round(float(d[2]), 3)] for n, d in plain][:40],
                    "edge_error_median_s": [round(float(np.median(starts)), 2) if starts else None,
                                            round(float(np.median(ends)), 2) if ends else None],
                }
            per[group] = rows
        report[str(window)] = per
    write_json(out / "sounds-context.json", report)
    for window, per in report.items():
        print(f"== window {window} s")
        for group, rows in per.items():
            line = []
            for threshold, r in rows.items():
                line.append(f"{threshold}: R{r['recall']} P{r['recall_in_pauses']}/S{r['recall_over_speech']} "
                            f"x{r['other_groups_flagged']} L{r['lookalikes_flagged']} fa{r['plain_detections_per_minute']}")
            print(f"  {group}:")
            for l in line:
                print("    " + l)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("stage", choices=["mix", "detect", "evaluate"])
    parser.add_argument("fixtures", type=Path)
    parser.add_argument("out", type=Path)
    args = parser.parse_args()
    {"mix": stage_mix, "detect": stage_detect, "evaluate": stage_evaluate}[args.stage](args.fixtures, args.out)


if __name__ == "__main__":
    main()
