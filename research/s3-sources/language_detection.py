"""S3 measurement: per-source language detection from several pieces (D18, S1 finding 7).

For every S1 excerpt, detect the language with faster-whisper large-v3-turbo (the product's
model and library) on N pieces spread over the audio, and compare three rules:

- first: the first 30 s only (what failed on the Tarkov excerpt in S1, option A);
- majority: the language most pieces agree on, «doubtful» when fewer than `--sure` pieces agree;
- weighted: the sum of each piece's probabilities, per language.

Usage (Git Bash, repository root):
  .local/venvs/s1b/Scripts/python.exe -I research/s3-sources/language_detection.py \
      .local/fixtures/s1 .local/models/s1/asr-ct2 .local/evidence/s3-20261118/language-detection.json
"""

import argparse
import json
import sys
import time
from collections import Counter, defaultdict
from pathlib import Path


def pieces(total_seconds, count, length):
    """Start times of `count` windows of `length` s centered on evenly spread points."""
    if total_seconds <= length:
        return [0.0]
    starts = []
    for index in range(count):
        center = total_seconds * (index + 0.5) / count
        start = min(max(0.0, center - length / 2), total_seconds - length)
        starts.append(round(start, 2))
    return starts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("fixtures")
    parser.add_argument("model")
    parser.add_argument("output")
    parser.add_argument("--pieces", type=int, default=5)
    parser.add_argument("--length", type=float, default=30.0)
    parser.add_argument("--sure", type=int, default=4)
    args = parser.parse_args()

    import numpy as np
    import soundfile
    from faster_whisper import WhisperModel

    # faster-whisper 1.2.1's decode_audio passes `metadata_errors` to av.open, which av 19.0.2
    # (the pinned wheel) no longer accepts; the product hands the process decoded 16 kHz audio.
    def decode_audio(path, sampling_rate):
        data, rate = soundfile.read(path, dtype="float32", always_2d=True)
        if rate != sampling_rate:
            raise ValueError(f"{path}: {rate} Hz, expected {sampling_rate}")
        return data.mean(axis=1)

    fixtures = Path(args.fixtures)
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    excerpts = manifest["excerpts"] if isinstance(manifest, dict) and "excerpts" in manifest else manifest
    started = time.perf_counter()
    model = WhisperModel(args.model, device="cuda", compute_type="float16", local_files_only=True)
    load_seconds = time.perf_counter() - started
    results = []
    for excerpt in excerpts:
        path = fixtures / excerpt["file"]
        audio = decode_audio(str(path), sampling_rate=16000)
        total = len(audio) / 16000
        rows = []
        for start in [0.0] + pieces(total, args.pieces, args.length):
            chunk = audio[int(start * 16000): int((start + args.length) * 16000)]
            began = time.perf_counter()
            try:
                language, probability, ranked = model.detect_language(audio=chunk, vad_filter=True)
                top = [(code, round(float(p), 3)) for code, p in ranked[:3]]
            except Exception as error:  # a piece without speech: VAD leaves nothing
                language, probability, top = None, 0.0, [f"{type(error).__name__}: {error}"]
            rows.append({"start": start, "language": language, "probability": round(float(probability), 3),
                         "top": top, "seconds": round(time.perf_counter() - began, 3)})
        first, spread = rows[0], rows[1:]
        votes = Counter(r["language"] for r in spread if r["language"])
        majority, agree = votes.most_common(1)[0] if votes else (None, 0)
        weights = defaultdict(float)
        for r in spread:
            for code, p in (r["top"] if isinstance(r["top"][0], tuple) else []):
                weights[code] += p
        weighted = max(weights, key=weights.get) if weights else None
        results.append({
            "id": excerpt["id"], "expected": excerpt.get("language"), "seconds": round(total, 1),
            "first": first["language"], "first_probability": first["probability"],
            "majority": majority, "agreeing": agree, "pieces": len(spread),
            "doubtful": agree < args.sure, "weighted": weighted,
            "rows": rows,
        })
        print(f'{excerpt["id"]:24} expected={excerpt.get("language")} first={first["language"]}({first["probability"]}) '
              f'majority={majority} {agree}/{len(spread)} weighted={weighted}', file=sys.stderr)
    out = Path(args.output)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps({"model": args.model, "load_seconds": round(load_seconds, 2), "pieces": args.pieces,
                               "length": args.length, "sure": args.sure, "results": results}, indent=1), encoding="utf-8")


if __name__ == "__main__":
    main()
