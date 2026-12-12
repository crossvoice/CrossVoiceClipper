"""The Engine's phrase styles (D234, C#) against this folder's features.py on the same phrases.

Usage: python compare_styles.py <project-db-with-styles> <features.npz> <out.json>

The Engine cuts 16 kHz audio with FFmpeg and features.py resamples the 48 kHz copy with scipy, so values differ a little;
this reports, per value, the correlation and the median absolute difference, and the median pitch's AUC between the two
characters on the answered phrases with each.
"""
import json
import sqlite3
import sys

import numpy as np
from sklearn.metrics import roc_auc_score

NAMES = (["f0_med_st", "f0_p10_st", "f0_p90_st", "f0_range_st", "f0_jump_st", "voiced_frac", "periodicity", "centroid_hz",
          "tilt_db_oct", "hf_ratio"] + [f"mfcc{i}_mean" for i in range(13)] + [f"mfcc{i}_std" for i in range(13)])


def main():
    db = sqlite3.connect(f"file:{sys.argv[1]}?mode=ro", uri=True)
    f = np.load(sys.argv[2])
    idx = {pid: i for i, pid in enumerate(f["ids"])}
    cols = [list(f["names"]).index(n) for n in NAMES]
    X = f["X"]
    ids, engine, python = [], [], []
    for pid, blob in db.execute("SELECT id, style FROM phrases WHERE style IS NOT NULL"):
        if pid not in idx: continue
        ids.append(pid)
        engine.append(np.frombuffer(blob, np.float32))
        python.append(X[idx[pid], cols])
    E, P = np.array(engine, np.float64), np.array(python, np.float64)
    per = {}
    for j, name in enumerate(NAMES):
        ok = ~np.isnan(E[:, j]) & ~np.isnan(P[:, j])
        per[name] = dict(n=int(ok.sum()), corr=round(float(np.corrcoef(E[ok, j], P[ok, j])[0, 1]), 4),
                         median_abs_diff=round(float(np.median(np.abs(E[ok, j] - P[ok, j]))), 4),
                         nan_engine_only=int((np.isnan(E[:, j]) & ~np.isnan(P[:, j])).sum()),
                         nan_python_only=int((~np.isnan(E[:, j]) & np.isnan(P[:, j])).sum()))
    names = dict(db.execute("SELECT id, name FROM voices"))
    labels = [(names[v], np.frombuffer(s, np.float32)) for v, s, k in db.execute(
        "SELECT voice_id, style, kind FROM phrase_labels WHERE style IS NOT NULL AND kind = 'Voice'")]
    chars = sorted({n for n, _ in labels})
    pitch = np.array([s[0] for _, s in labels])
    y = np.array([n == chars[0] for n, _ in labels])
    ok = ~np.isnan(pitch)
    auc = float(roc_auc_score(y[ok], pitch[ok]))
    out = dict(phrases=len(ids), per_value=per, f0_median_auc_references={"between": chars, "auc": round(max(auc, 1 - auc), 3)},
               f0_median_by_character={c: round(float(np.nanmedian(pitch[y == (c == chars[0])])), 2) for c in chars})
    with open(sys.argv[3], "w", encoding="utf-8") as h:
        json.dump(out, h, indent=1)
    print(json.dumps(out, indent=1))


if __name__ == "__main__":
    main()
