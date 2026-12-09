"""Builds the synthetic single- and multi-voice sources for the S4 voices measurement.

Labeled clips from the S1 fixtures are concatenated in a shuffled order with 0.5-1.5 s of
silence between them (16 kHz mono PCM 16). Shares are by clip speech duration. The truth
(every clip's span and character) goes to truth.json next to the audio.

With --level-dbfs every clip is first scaled to that RMS level (peak kept below 0.99). The
seed is fixed, so both sets hold the same clips in the same order and differ only in level:
the S1 clips span 25 dB between characters (Mando's median is -39 dBFS, Squire Boy's -14).

Usage (Git Bash, repository root):
  .local/live-s3/models/engine/python/python.exe -I research/s4-voices/make_synthetic.py \
      .local/fixtures/s1 .local/evidence/s4-20261119/measure/synthetic
  .local/live-s3/models/engine/python/python.exe -I research/s4-voices/make_synthetic.py \
      .local/fixtures/s1 .local/evidence/s4-20261119/measure/synthetic-leveled --level-dbfs -26
"""

import argparse
import json
import random
import sys
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

SEED = 20261119
MULTI_SPEECH_SECONDS = 50.0
SPECS = [
    ("single-mando", {"Mando": 1.0}),
    ("single-neenoh", {"Neenoh": 1.0}),
    ("single-scav3", {"Scav_3": 1.0}),
    ("two-rexnor70-squireboy30", {"Rexnor": 0.7, "Squire_boy": 0.3}),
    ("two-trump60-neenoh40", {"Trump": 0.6, "Neenoh": 0.4}),
    ("two-mando80-scav20", {"Mando": 0.8, "Scav_3": 0.2}),
    ("three-squireboy50-rexnor30-trump20", {"Squire_boy": 0.5, "Rexnor": 0.3, "Trump": 0.2}),
    ("three-neenoh60-mando25-rexnor15", {"Neenoh": 0.6, "Mando": 0.25, "Rexnor": 0.15}),
]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("fixtures")
    parser.add_argument("output")
    parser.add_argument("--level-dbfs", type=float, default=None)
    args = parser.parse_args()

    import numpy as np
    import soundfile
    from voices_lib import SAMPLE_RATE, read_audio

    fixtures, output = Path(args.fixtures), Path(args.output)
    output.mkdir(parents=True, exist_ok=True)
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    audio = {clip["id"]: read_audio(fixtures / clip["file"]) for clip in manifest["clips"]}
    if args.level_dbfs is not None:
        for key, samples in audio.items():
            gain = 10 ** (args.level_dbfs / 20) / max(float(np.sqrt(np.mean(samples ** 2))), 1e-9)
            gain = min(gain, 0.99 / max(float(np.abs(samples).max()), 1e-9))
            audio[key] = (samples * gain).astype("float32")
    by_character = {}
    for clip in manifest["clips"]:
        by_character.setdefault(clip["character"], []).append(clip["id"])

    rng = random.Random(SEED)
    truth = {"seed": SEED, "level_dbfs": args.level_dbfs, "files": {}}
    for name, shares in SPECS:
        chosen = []
        for character, share in shares.items():
            pool = sorted(by_character[character])
            rng.shuffle(pool)
            if share >= 1.0:
                chosen += [(character, clip) for clip in pool]
                continue
            target, total = share * MULTI_SPEECH_SECONDS, 0.0
            for clip in pool:
                seconds = len(audio[clip]) / SAMPLE_RATE
                if total >= target or abs(total + seconds - target) > abs(total - target):
                    break
                chosen.append((character, clip))
                total += seconds
        rng.shuffle(chosen)
        pieces, spans, cursor = [np.zeros(int(0.5 * SAMPLE_RATE), dtype="float32")], [], 0.5
        for character, clip in chosen:
            samples = audio[clip]
            spans.append({"start": round(cursor, 3), "end": round(cursor + len(samples) / SAMPLE_RATE, 3),
                          "character": character, "clip": clip})
            pieces.append(samples)
            cursor += len(samples) / SAMPLE_RATE
            gap = rng.uniform(0.5, 1.5)
            pieces.append(np.zeros(int(round(gap * SAMPLE_RATE)), dtype="float32"))
            cursor += int(round(gap * SAMPLE_RATE)) / SAMPLE_RATE
        signal = np.concatenate(pieces)
        soundfile.write(str(output / f"{name}.wav"), signal, SAMPLE_RATE, subtype="PCM_16")
        speech = {}
        for span in spans:
            speech[span["character"]] = speech.get(span["character"], 0.0) + span["end"] - span["start"]
        total = sum(speech.values())
        truth["files"][name] = {
            "file": f"{name}.wav", "seconds": round(len(signal) / SAMPLE_RATE, 2),
            "intended_shares": shares, "clips": len(spans),
            "speech_seconds": {key: round(value, 2) for key, value in speech.items()},
            "actual_shares": {key: round(value / total, 3) for key, value in speech.items()},
            "spans": spans,
        }
        print(f"{name}: {len(spans)} clips, {len(signal) / SAMPLE_RATE:.1f} s, "
              f"shares {truth['files'][name]['actual_shares']}")
    (output / "truth.json").write_text(json.dumps(truth, indent=1), encoding="utf-8")


if __name__ == "__main__":
    main()
