"""S5 measurement helper: per-AudioSet-label flag rates by class, from cache/sound-scores.json.

Usage: python research/s5-extraction/label_table.py .local/evidence/s5-20261119/sounds [threshold]
Writes sounds-label-table.json next to the scores and prints a compact table.
"""

import json
import sys
from pathlib import Path

out = Path(sys.argv[1])
threshold = float(sys.argv[2]) if len(sys.argv) > 2 else 0.1
rows = json.loads((out / "cache" / "sound-scores.json").read_text(encoding="utf-8"))
classes = ["laugh", "fixture-laugh", "cry", "scream", "sigh", "groan-pain", "panic", "fear-other", "anger",
           "breath", "surprise-gasp", "disgust", "sniffle", "pleasure", "excited", "neutral-nonspeech",
           "disappointment", "asvp-speech", "fixture-speech"]
labels = sorted(rows[0]["labels"])
table = {}
for label in labels:
    table[label] = {}
    for name in classes:
        values = [r["labels"][label] for r in rows if r["class"] == name]
        if values:
            table[label][name] = round(sum(v >= threshold for v in values) / len(values), 2)
(out / f"sounds-label-table-{threshold}.json").write_text(json.dumps(table, indent=1), encoding="utf-8")
short = {"fixture-laugh": "fxL", "groan-pain": "groan", "fear-other": "fearO", "surprise-gasp": "gasp",
         "neutral-nonspeech": "neutr", "disappointment": "disap", "asvp-speech": "aspch", "fixture-speech": "fxSp"}
print(f"{'label':28}" + "".join(f"{short.get(c, c)[:5]:>6}" for c in classes))
for label in labels:
    print(f"{label[:28]:28}" + "".join(f"{table[label].get(c, 0):6.2f}" for c in classes))
