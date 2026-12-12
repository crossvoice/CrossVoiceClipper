"""Which style features and how many answers the per-project classifier needs before the Engine uses it.

Usage: python minimum.py <project-folder-copy> <features.npz> <evidence-folder>

On the labels of the copy (held out by episode, as evaluate.py): (1) the style set: the full 39 features against smaller
sets; (2) the product rule (the Engine decides as now; a phrase it leaves doubtful takes the classifier's character when the
classifier is sure; «none» never rejects) with the references per character cut to N, to choose the minimum. Reads the copy
only; writes <evidence>/minimum.json.
"""
import json
import sqlite3
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from evaluate import Classifier, Engine, STYLE, choose_tau  # noqa: E402

SETS = {
    "embedding": [],
    "full (39)": STYLE + [f"mfcc{i}_mean" for i in range(13)] + [f"mfcc{i}_std" for i in range(13)],
    "no rate (36)": [s for s in STYLE if s not in ("words_per_s", "syll_per_s", "mean_word_s")]
                    + [f"mfcc{i}_mean" for i in range(13)] + [f"mfcc{i}_std" for i in range(13)],
    "pitch+spectrum (10)": ["f0_med_st", "f0_p10_st", "f0_p90_st", "f0_range_st", "f0_jump_st", "voiced_frac", "periodicity",
                            "centroid_hz", "tilt_db_oct", "hf_ratio"],
    "pitch+spectrum+mfcc means (23)": ["f0_med_st", "f0_p10_st", "f0_p90_st", "f0_range_st", "f0_jump_st", "voiced_frac",
                                       "periodicity", "centroid_hz", "tilt_db_oct", "hf_ratio"] + [f"mfcc{i}_mean" for i in range(13)],
    "pitch (4)": ["f0_med_st", "f0_p10_st", "f0_p90_st", "f0_range_st"],
}


def fit(X, y, groups, C=0.3):
    """The classifier on everything given, with its threshold from an inner leave-one-episode-out."""
    pred, conf = np.empty(len(y), dtype=object), np.zeros(len(y))
    for g in np.unique(groups):
        tr, te = groups != g, groups == g
        if len(set(y[tr])) < 2:
            pred[te], conf[te] = "other", 0
            continue
        m = Classifier(C).fit(X[tr], y[tr])
        p = m.proba(X[te])
        pred[te], conf[te] = m.classes[p.argmax(1)], p.max(1)
    return Classifier(C).fit(X, y), choose_tau(y, pred, conf)


def held_out(emb, sty, y, groups, is_ref, chars, keep, fallback_min=0.35, margin=0.10):
    """Leave-one-episode-out: the Engine now, the classifier alone, and the product rule, on the held-out labels."""
    X = np.hstack([emb, sty]) if sty.shape[1] else emb
    out = {k: np.empty(len(y), dtype=object) for k in ("engine", "classifier", "rule")}
    taus = []
    for g in np.unique(groups):
        tr, te = (groups != g) & keep, groups == g
        refs = {c: [emb[i] for i in np.where(tr & is_ref & (y == c))[0]] for c in chars}
        eng = Engine(refs, emb[tr & (y == "other")], fallback_min, margin)
        if len(eng.voices) == 0:
            for k in out: out[k][te] = "undecided"
            continue
        dec, best_id, best, lead, doubtful = eng.match(emb[te])
        engine = np.where(dec == "", "undecided", dec)
        model, tau = fit(X[tr], y[tr], groups[tr])
        taus.append(tau)
        p = model.proba(X[te])
        pred, conf = model.classes[p.argmax(1)], p.max(1)
        clf = np.where(conf >= tau, pred, "undecided")
        rule = engine.copy()
        flip = (engine == "undecided") & doubtful & np.isin(clf, chars)
        rule[flip] = clf[flip]
        out["engine"][te], out["classifier"][te], out["rule"][te] = engine, clf, rule
    rm = y != "other"
    res = {}
    for k, pred in out.items():
        decided = rm & np.isin(pred, chars)
        res[k] = dict(decided=int(decided.sum()), of=int(rm.sum()), coverage=round(float(decided.sum() / rm.sum()), 3),
                      correct=int((rm & (pred == y)).sum()), wrong_character=int((decided & (pred != y)).sum()),
                      other_taken_as_character=int(((~rm) & np.isin(pred, chars)).sum()))
    res["tau_range"] = [min(taus), max(taus)] if taus else None
    return res


def main():
    folder, feats_path, evidence = Path(sys.argv[1]), sys.argv[2], Path(sys.argv[3])
    db = sqlite3.connect(f"file:{folder / 'clipper-project.db'}?mode=ro", uri=True)
    names = dict(db.execute("SELECT id, name FROM voices"))
    f = np.load(feats_path)
    fidx = {pid: i for i, pid in enumerate(f["ids"])}
    fnames = list(f["names"])
    rows = []
    for pid, item, kind, voice, blob in db.execute("SELECT phrase_id, item_id, kind, voice_id, embedding FROM phrase_labels"):
        if blob is None or kind == "Mixed": continue
        rows.append((pid, item, kind, names[voice] if kind in ("Voice", "Noisy") else "other", np.frombuffer(blob, np.float32).astype(np.float64)))
    y = np.array([r[3] for r in rows], dtype=object)
    emb = np.stack([r[4] for r in rows])
    groups = np.array([r[1] for r in rows])
    is_ref = np.array([r[2] == "Voice" for r in rows])
    chars = sorted(set(y) - {"other"})

    def style(cols):
        idx = [fnames.index(c) for c in cols]
        return np.stack([f["X"][fidx[r[0]], idx].astype(np.float64) if r[0] in fidx else np.full(len(idx), np.nan) for r in rows]) \
            if idx else np.zeros((len(rows), 0))

    results = {"labels": {c: int((y == c).sum()) for c in chars + ["other"]}, "sets": {}, "minimum": {}}
    everything = np.ones(len(y), bool)
    for name, cols in SETS.items():
        results["sets"][name] = held_out(emb, style(cols), y, groups, is_ref, chars, everything)
        print(name, json.dumps(results["sets"][name]), flush=True)

    chosen = sys.argv[4] if len(sys.argv) > 4 else "pitch+spectrum (10)"
    sty = style(SETS[chosen])
    results["minimum_set"] = chosen
    rng_seeds = [1, 2, 3, 4, 5]
    for n in (3, 5, 8, 10, 15, 20, 30):
        runs = []
        for seed in rng_seeds:
            rng = np.random.default_rng(seed)
            keep = np.zeros(len(y), bool)
            for c in chars + ["other"]:
                idx = np.where(y == c)[0]
                keep[rng.choice(idx, size=min(n, len(idx)), replace=False)] = True
            runs.append(held_out(emb, sty, y, groups, is_ref, chars, keep))
        agg = {}
        for k in ("engine", "classifier", "rule"):
            agg[k] = {m: round(float(np.mean([r[k][m] for r in runs])), 3) for m in ("coverage", "correct", "wrong_character", "other_taken_as_character")}
            agg[k]["wrong_character_max"] = int(max(r[k]["wrong_character"] for r in runs))
        results["minimum"][str(n)] = agg
        print(n, json.dumps(agg), flush=True)
    evidence.mkdir(parents=True, exist_ok=True)
    (evidence / "minimum.json").write_text(json.dumps(results, indent=1), encoding="utf-8")


if __name__ == "__main__":
    main()
