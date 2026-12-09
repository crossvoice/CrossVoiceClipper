"""Self-adjusting strictness for one character (my idea after D90), simulated on the S4 fixtures.

A user wants one character X among unknown voices (the other fixture characters). They confirm three
samples of X, then answer the character page's suggestions one by one by the truth: «Es X» makes a
reference, «No» marks «No es de la lista». After every answer the strictness is recomputed and the
whole set is scored. Compared rules for the minimum similarity (the margin stays at 0.10, measured
against the closest «No es de la lista» sample, as the Engine's matcher does):

- fixed   : Normal, 0.35 (D88);
- above   : just above the most similar rejected voice (max negative + 0.02), 0.35 with no rejection;
- youden  : the minimum that best separates held-out references from rejected voices
            (leave-one-out true rate minus false rate), 0.35 with no rejection.

The meter is the share of references recognized when each is held out (the prototype's measure).
CPU only, from `cache/embeddings.npz`; writes `auto-strictness.json` next to the cache.
usage: python -I research/s4-voices/auto_strictness.py <fixtures> <evidence>
"""

import json
import sys
from pathlib import Path

import numpy as np

SEED = 20261119
REPETITIONS = 40
START = 3
# About 30 clips per character: past ~20 answers most of X is labeled and the rates mean little.
ANSWERS = 20
CHECKPOINTS = (0, 3, 5, 10, 15, 20)
NORMAL_MIN, MARGIN, BAND = 0.35, 0.10, 0.10
# D91 after review: the automatic minimum stays within D88's scale (0.25 Muy permisiva to 0.45 Muy estricta).
GRID = np.round(np.arange(0.25, 0.4501, 0.01), 2)


def unit(v):
    return v / np.linalg.norm(v)


def load(fixtures, evidence):
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    flags = json.loads((evidence / "cache" / "embeddings.json").read_text(encoding="utf-8"))
    arrays = np.load(evidence / "cache" / "embeddings.npz")
    character = {c["id"]: c["character"] for c in manifest["clips"]}
    vectors, labels, seconds = [], [], []
    for i, clip in enumerate(flags["clip_ids"]):
        v = arrays["clips"][i].astype("float64")
        if np.isnan(v[0]):
            continue
        vectors.append(unit(v))
        labels.append(character[clip])
        seconds.append(flags["clip_seconds"][i])
    return np.stack(vectors), np.array(labels), np.array(seconds)


def accepted(scores, rival, minimum):
    return (scores >= minimum) & (scores - rival >= MARGIN)


def rival_of(vectors, negatives):
    if len(negatives) == 0:
        return np.full(len(vectors), -1.0)
    return (vectors @ np.stack(negatives).T).max(axis=1)


def loo_scores(refs):
    """Each reference's cosine to the centroid of the others."""
    refs = np.stack(refs)
    total = refs.sum(axis=0)
    out = []
    for r in refs:
        center = unit(total - r)
        out.append(float(r @ center))
    return np.array(out)


def choose(rule, refs, negatives):
    if rule == "fixed" or len(negatives) == 0:
        return NORMAL_MIN
    center = unit(np.stack(refs).sum(axis=0))
    neg = np.stack(negatives) @ center
    if rule == "above":
        return float(np.clip(neg.max() + 0.02, 0.20, 0.65))
    # youden (highest value on a tie) and youden_low (lowest value on a tie); no separation at all
    # (best J <= 0) keeps Normal (review of D91).
    pos = loo_scores(refs)
    values = [((pos >= t).mean() - (neg >= t).mean(), float(t)) for t in GRID]
    best = max(v for v, _ in values)
    if best <= 1e-12:
        return NORMAL_MIN
    tied = [t for v, t in values if abs(v - best) <= 1e-12]
    return min(tied) if rule == "youden_low" else max(tied)


def meter(refs, negatives, minimum):
    """Share of references recognized when each is held out (with the margin against rejections)."""
    if len(refs) < 2:
        return 0.0
    refs_a = np.stack(refs)
    total = refs_a.sum(axis=0)
    hits = 0
    for i, r in enumerate(refs_a):
        center = unit(total - r)
        score = float(r @ center)
        rival = rival_of(r[None, :], negatives)[0]
        hits += score >= minimum and score - rival >= MARGIN
    return hits / len(refs)


def run(vectors, labels, seconds, target, rule, rng):
    is_x = labels == target
    order = rng.permutation(np.nonzero(is_x)[0])
    refs_idx = list(order[:START])
    neg_idx = []
    labeled = set(refs_idx)
    rows = []
    for step in range(ANSWERS + 1):
        refs = [vectors[i] for i in refs_idx]
        negatives = [vectors[i] for i in neg_idx]
        minimum = choose(rule, refs, negatives)
        center = unit(np.stack(refs).sum(axis=0))
        scores = vectors @ center
        rival = rival_of(vectors, negatives)
        accept = accepted(scores, rival, minimum)
        free = np.array([i not in labeled for i in range(len(vectors))])
        if step in CHECKPOINTS:
            tp = int((accept & is_x & free).sum())
            fp = int((accept & ~is_x & free).sum())
            positives = int((is_x & free).sum())
            rows.append({"answers": step, "min": round(minimum, 3), "references": len(refs_idx), "rejected": len(neg_idx),
                         "precision": tp / max(tp + fp, 1), "recall": tp / max(positives, 1), "false_accepts": fp,
                         "meter": meter(refs, negatives, minimum),
                         # «decided»: of the free phrases that look like X (accepted or doubtful), the share accepted.
                         "decided": float((accept & free).sum() / max(((accept | (scores >= minimum - BAND)) & free).sum(), 1))})
        if step == ANSWERS:
            break
        # The page's suggestions: doubtful first (not accepted, within the band), most alike first; then
        # accepted ones, least alike first. The user answers the first one.
        doubtful = [i for i in np.argsort(-scores) if free[i] and not accept[i] and scores[i] >= minimum - BAND]
        attributed = [i for i in np.argsort(scores) if free[i] and accept[i]]
        queue = doubtful[:6] + attributed[:3]
        if not queue:
            continue
        pick = queue[0]
        labeled.add(pick)
        (refs_idx if is_x[pick] else neg_idx).append(pick)
    return rows


def main():
    fixtures, evidence = Path(sys.argv[1]), Path(sys.argv[2])
    vectors, labels, seconds = load(fixtures, evidence)
    characters = sorted(set(labels))
    rng = np.random.default_rng(SEED)
    result = {"characters": characters, "clips": len(labels), "repetitions": REPETITIONS, "seed": SEED, "rules": {}}
    for rule in ("fixed", "above", "youden", "youden_low"):
        table = {}
        for target in characters:
            for _ in range(REPETITIONS):
                for row in run(vectors, labels, seconds, target, rule, np.random.default_rng(rng.integers(1 << 31))):
                    table.setdefault(row["answers"], []).append(row)
        summary = {}
        for answers, rows in sorted(table.items()):
            summary[str(answers)] = {key: round(float(np.mean([r[key] for r in rows])), 3)
                                     for key in ("min", "references", "rejected", "precision", "recall", "false_accepts", "meter", "decided")}
            summary[str(answers)]["recall_p10"] = round(float(np.percentile([r["recall"] for r in rows], 10)), 3)
            summary[str(answers)]["precision_p10"] = round(float(np.percentile([r["precision"] for r in rows], 10)), 3)
        meters = np.array([r["meter"] for rows in table.values() for r in rows])
        recalls = np.array([r["recall"] for rows in table.values() for r in rows])
        decided = np.array([r["decided"] for rows in table.values() for r in rows])
        summary["meter_vs_recall_correlation"] = round(float(np.corrcoef(meters, recalls)[0, 1]), 3)
        summary["decided_vs_recall_correlation"] = round(float(np.corrcoef(decided, recalls)[0, 1]), 3)
        result["rules"][rule] = summary
    (evidence / "auto-strictness.json").write_text(json.dumps(result, indent=1), encoding="utf-8")
    for rule, summary in result["rules"].items():
        print(f"\n{rule}   (meter vs recall r = {summary['meter_vs_recall_correlation']}, decided vs recall r = {summary['decided_vs_recall_correlation']})")
        print("answers  min    refs  rej   precision  p10    recall  p10    false  meter  decided")
        for answers in map(str, CHECKPOINTS):
            s = summary[answers]
            print(f"{answers:>7}  {s['min']:.3f}  {s['references']:4.1f}  {s['rejected']:4.1f}  {s['precision']:.3f}     {s['precision_p10']:.3f}  "
                  f"{s['recall']:.3f}   {s['recall_p10']:.3f}  {s['false_accepts']:5.2f}  {s['meter']:.3f}  {s['decided']:.3f}")


if __name__ == "__main__":
    main()
