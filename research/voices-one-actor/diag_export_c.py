"""Listening sample of the phrases option C′ makes sure and A + B leaves doubtful (from `--live-voice-replay-export`).

Usage: python diag_export_c.py <c-only.tsv> <clipper-project.db> <project-folder-with-sources> <out-dir> [ab]
With «ab», the input is `--live-voice-replay-export-ab`'s: A + B's character and probability, and n2.24's state.
Draws 16 (8 per character, seed 20261212), 1–5 s preferred, at most one per file, spread over seasons; cuts each from the copied FLAC
(only read) with 100 ms each side; writes list.tsv and counts.txt.
"""
import csv
import os
import random
import re
import sqlite3
import subprocess
import sys
sys.stdout.reconfigure(encoding="utf-8")
from collections import Counter, defaultdict

tsv, db_path, project, out = sys.argv[1:5]
MODE = sys.argv[5] if len(sys.argv) > 5 else "c"
AB = MODE in ("ab", "a2")
WHO, OTHER = {"ab": ("A + B", "n2.24"), "a2": ("A′ + B", "B")}.get(MODE, ("C′", "A + B"))
FFMPEG = "C:/ffmpeg/bin/ffmpeg.exe"
NEAR_MS = 60_000

db = sqlite3.connect(f"file:{db_path}?mode=ro", uri=True)
items = {i: (name, audio) for i, name, audio in db.execute("select id, name, audio_file from source_items")}
# «None» answers: «No es de la lista» without a suggestion's character, plus the one on Morty's suggestion (no character confirmed).
nones = defaultdict(list)
for item, start in db.execute("select item_id, start_ms from phrase_labels where kind = 'Other'"):
    nones[item].append(start)


def episode(name):
    m = re.search(r"S(\d\d)E(\d\d)", name, re.I)
    return f"S{m.group(1)}E{m.group(2)}".upper() if m else "Extra"


rows = list(csv.DictReader(open(tsv, encoding="utf-8-sig"), delimiter="\t"))
for r in rows:
    r["episode"] = episode(items[r["item"]][0])
    r["start"], r["end"] = int(r["start_ms"]), int(r["end_ms"])
    r["near_none"] = any(abs(r["start"] - s) <= NEAR_MS for s in nones.get(r["item"], []))

counts = []
by_char = Counter(r["c_character"] for r in rows)
counts.append(f"{WHO}-only phrases (sure for {WHO}, {'doubtful or undecided' if AB else 'doubtful'} for {OTHER}): {len(rows)}; " + ", ".join(f"{k} {v}" for k, v in sorted(by_char.items())))
for ch in sorted(by_char):
    sub = [r for r in rows if r["c_character"] == ch]
    s0108 = sum(r["episode"] == "S01E08" for r in sub)
    near = sum(r["near_none"] for r in sub)
    either = sum(r["episode"] == "S01E08" or r["near_none"] for r in sub)
    counts.append(f"  {ch}: in S01E08 {s0108}; within 60 s of a «No es de la lista» answer in the same file {near}; either {either}")
counts.append("  by season: " + ", ".join(f"{k} {v}" for k, v in sorted(Counter(r['episode'][:3] for r in rows).items())))
for ch in sorted(by_char):
    probs = [float(r["c_probability"]) for r in rows if r["c_character"] == ch and r["c_probability"] != "NaN"]
    counts.append(f"  {ch}: probability under 0.90 {sum(p < 0.90 for p in probs)}, 0.90 or above {sum(p >= 0.90 for p in probs)}")
if AB:
    for ch in sorted(by_char):
        sub = [r for r in rows if r["c_character"] == ch]
        counts.append(f"  {ch}: made sure by recognition ({'A′' if MODE == 'a2' else 'A'}) {sum(r['via'] == 'recognition' for r in sub)}, by the classifier at 0.80 {sum(r['via'] == 'classifier' for r in sub)}"
                      f"; classifier ones under 0.90 {sum(r['via'] == 'classifier' and float(r['c_probability']) < 0.90 for r in sub)}, 0.90 or above {sum(r['via'] == 'classifier' and float(r['c_probability']) >= 0.90 for r in sub)}")
    counts.append(f"  {OTHER} state: " + ", ".join(f"{k} {v}" for k, v in sorted(Counter(r["ab_doubtful_for"] for r in rows).items())))
counts.append("  of 1–5 s: " + ", ".join(f"{ch} {sum(1 for r in rows if r['c_character'] == ch and 1000 <= r['end'] - r['start'] <= 5000)}" for ch in sorted(by_char)))

rng = random.Random(20261212)
chosen = []
for ch in ("Morty", "Rick"):
    pool = [r for r in rows if r["c_character"] == ch and 1000 <= r["end"] - r["start"] <= 5000]
    rng.shuffle(pool)
    # Round-robin over seasons, at most one per file.
    by_season = defaultdict(list)
    for r in pool:
        by_season[r["episode"][:3]].append(r)
    seasons = sorted(by_season)
    rng.shuffle(seasons)
    files, picked = set(), []
    while len(picked) < 8 and any(by_season.values()):
        for s in seasons:
            while by_season[s]:
                r = by_season[s].pop()
                if r["item"] in files:
                    continue
                files.add(r["item"])
                picked.append(r)
                break
            if len(picked) == 8:
                break
    chosen += picked
chosen.sort(key=lambda r: (r["episode"], r["start"]))

os.makedirs(out, exist_ok=True)
with open(os.path.join(out, "list.tsv"), "w", encoding="utf-8", newline="") as f:
    w = csv.writer(f, delimiter="\t")
    w.writerow(["file", "text", "episode", "time", "duration_s", ("a2b_character" if MODE == "a2" else "ab_character") if AB else "c_character", ("a2b_probability" if MODE == "a2" else "ab_probability") if AB else "c_probability", ("b_state" if MODE == "a2" else "n224_state") if AB else "ab_state", "old_similarity", "old_lead", "s01e08_or_near_none"] + (["via"] if AB else []))
    for n, r in enumerate(chosen, 1):
        t = r["start"] / 1000
        stamp = f"{int(t // 60):02d}.{int(t % 60):02d}"
        name = f"{n:02d}-{r['c_character']}-{r['episode']}-{stamp}.wav"
        flac = os.path.join(project, items[r["item"]][1])
        begin = max(0, r["start"] - 100) / 1000
        length = (r["end"] + 100) / 1000 - begin
        subprocess.run([FFMPEG, "-v", "error", "-y", "-ss", f"{begin:.3f}", "-t", f"{length:.3f}", "-i", flac, "-ac", "1", os.path.join(out, name)], check=True)
        w.writerow([name, r["text"], r["episode"], f"{int(t // 60)}:{t % 60:04.1f}", f"{(r['end'] - r['start']) / 1000:.2f}", r["c_character"], r["c_probability"],
                    r["ab_doubtful_for"] if AB else f"doubtful for {r['ab_doubtful_for']}", r["best_similarity"], r["lead"], "yes" if r["episode"] == "S01E08" or r["near_none"] else "no"] + ([r["via"]] if AB else []))
with open(os.path.join(out, "counts.txt"), "w", encoding="utf-8") as f:
    f.write("\n".join(counts) + "\n")
print("\n".join(counts))
print(f"{len(chosen)} WAVs:", Counter(r["c_character"] for r in chosen), sorted(Counter(r["episode"][:3] for r in chosen).items()))
