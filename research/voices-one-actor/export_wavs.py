"""Exports phrases to listen to from candidates.json: doubtful phrases the classifier makes sure (half per
character, from the original cast's seasons and from the later ones), and phrases where it disagrees with
the Engine. Phrase audio only (50 ms either side), 48 kHz mono WAV.

Usage: python export_wavs.py <project-folder-copy> <evidence-folder> [per-character] [disagreements] [seed]
"""
import csv
import json
import random
import re
import sqlite3
import sys
from pathlib import Path

import soundfile as sf

PAD_MS = 50


def main():
    folder, evidence = Path(sys.argv[1]), Path(sys.argv[2])
    per_char = int(sys.argv[3]) if len(sys.argv) > 3 else 6
    n_dis = int(sys.argv[4]) if len(sys.argv) > 4 else 4
    rng = random.Random(int(sys.argv[5]) if len(sys.argv) > 5 else 20261212)
    data = json.loads((evidence / "candidates.json").read_text(encoding="utf-8"))
    cands = [c for c in data["candidates"] if 1000 <= c["end_ms"] - c["start_ms"] <= 5000]
    db = sqlite3.connect(f"file:{folder / 'clipper-project.db'}?mode=ro", uri=True)
    audio = dict(db.execute("SELECT id, audio_file FROM source_items"))
    late = lambda c: c["episode"][:3] in ("S07", "S08", "S09")
    picks = []
    for char in sorted({c["new"] for c in cands if c["kind"] == "flip"}):
        flips = [c for c in cands if c["kind"] == "flip" and c["new"] == char]
        early = [c for c in flips if not late(c)]
        later = [c for c in flips if late(c)]
        picks += rng.sample(early, per_char - per_char // 3) + rng.sample(later, per_char // 3)
    dis = [c for c in data["candidates"] if c["kind"] == "disagree"]
    chars = [c for c in dis if c["new"] != "other"]
    rest = [c for c in dis if c["new"] == "other" and 1000 <= c["end_ms"] - c["start_ms"] <= 5000]
    picks += chars[:n_dis] + rng.sample(rest, max(0, n_dis - len(chars[:n_dis])))
    out = evidence / "wav"
    out.mkdir(parents=True, exist_ok=True)
    rows = []
    for n, c in enumerate(picks, 1):
        path = folder / audio[c["item"]]
        info = sf.info(str(path))
        start = max(0, int((c["start_ms"] - PAD_MS) * info.samplerate / 1000))
        stop = int((c["end_ms"] + PAD_MS) * info.samplerate / 1000)
        x, sr = sf.read(str(path), start=start, stop=stop, dtype="int16", always_2d=True)
        tag = c["new"].lower() if c["kind"] == "flip" else f"{c['current'].lower()}-to-{c['new'].lower()}"
        name = f"{n:02d}-{c['kind']}-{tag}-{re.sub(r'[^A-Za-z0-9]+', '-', c['episode'])[:28].strip('-')}.wav"
        sf.write(str(out / name), x.mean(axis=1).astype("int16"), sr, subtype="PCM_16")
        ms = c["start_ms"]
        rows.append([name, c["text"], f"{c['episode']} {ms // 60000}:{ms // 1000 % 60:02d}.{ms % 1000:03d}",
                     f"current: {c['current']} (best {c['current_best']}, similarity {c['current_score']}, lead {c['current_lead']})",
                     f"{data['method']}: {c['new']}", c["confidence"]])
    with open(out / "list.tsv", "w", newline="", encoding="utf-8") as fh:
        w = csv.writer(fh, delimiter="\t")
        w.writerow(["file", "text", "episode_time", "current_decision", "new_decision", "confidence"])
        w.writerows(rows)
    print(f"{len(rows)} WAVs in {out}")


if __name__ == "__main__":
    main()
