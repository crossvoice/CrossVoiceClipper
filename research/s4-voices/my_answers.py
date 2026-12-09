"""My own answers on one series (Mandalorian, candidate s4.2), as a check of the self-adjusting
strictness of D91: references of a character are the positives, «No es de la lista» the negatives.
Reads a copy of a project database (never the live one) and prints, for the fixed Normal and the
automatic rule, how many held-out references pass and how many rejected voices would be accepted,
and the meter («decided») over the project's phrases.
usage: python -I research/s4-voices/my_answers.py <copy of clipper-project.db> [character]
"""

import sqlite3
import sys

import numpy as np

NORMAL, MARGIN, BAND = 0.35, 0.10, 0.10


def vec(blob):
    v = np.frombuffer(blob, dtype="<f4").astype("float64")
    return v / np.linalg.norm(v)


def main():
    db, name = sys.argv[1], (sys.argv[2] if len(sys.argv) > 2 else None)
    c = sqlite3.connect(f"file:{db}?mode=ro", uri=True)
    voices = dict(c.execute("select id, name from voices"))
    voice_id = next(i for i, n in voices.items() if name is None or n == name)
    labels = list(c.execute("select phrase_id, kind, voice_id, embedding from phrase_labels where embedding is not null"))
    pos = np.stack([vec(e) for _, k, v, e in labels if k == "Voice" and v == voice_id])
    neg = np.stack([vec(e) for _, k, v, e in labels if k == "Other"]) if any(k == "Other" for _, k, _, _ in labels) else np.zeros((0, 192))
    labeled = {p for p, *_ in labels}
    phrases = [(p, vec(e)) for p, e in c.execute("select id, embedding from phrases where embedding is not null and unstable = 0") if p not in labeled]
    free = np.stack([v for _, v in phrases])
    center = pos.sum(axis=0)
    center /= np.linalg.norm(center)
    loo = np.array([float(r @ ((pos.sum(axis=0) - r) / np.linalg.norm(pos.sum(axis=0) - r))) for r in pos])
    neg_scores = neg @ center if len(neg) else np.array([])
    auto = float(np.clip(neg_scores.max() + 0.02, 0.20, 0.65)) if len(neg) else NORMAL
    print(f"{voices[voice_id]}: {len(pos)} references, {len(neg)} «No es de la lista», {len(free)} unlabeled phrases")
    print(f"held-out references: median {np.median(loo):.3f}, p10 {np.percentile(loo, 10):.3f}; rejected voices: max {neg_scores.max() if len(neg) else float('nan'):.3f}, median {np.median(neg_scores) if len(neg) else float('nan'):.3f}")
    scores = free @ center
    rival = (free @ neg.T).max(axis=1) if len(neg) else np.full(len(free), -1.0)
    grid = np.round(np.arange(0.25, 0.4501, 0.01), 2)
    youden = youden_low = NORMAL
    if len(neg):
        values = [((loo >= t).mean() - (neg_scores >= t).mean(), float(t)) for t in grid]
        best = max(v for v, _ in values)
        if best > 1e-12:
            tied = [t for v, t in values if abs(v - best) < 1e-12]
            youden, youden_low = max(tied), min(tied)
    held = float(np.clip(np.percentile(loo, 10) - 0.02, 0.25, 0.45))
    for label, minimum in (("Normal", NORMAL), ("above", auto), ("youden", youden), ("youden low", youden_low), ("held p10", held)):
        accepted = (scores >= minimum) & (scores - rival >= MARGIN)
        doubtful = ~accepted & (scores >= minimum - BAND)
        loo_pass = (loo >= minimum).mean()
        neg_pass = (neg_scores >= minimum).mean() if len(neg) else float("nan")
        print(f"{label:9s} min {minimum:.3f}: held-out references passing {loo_pass:.2f}, rejected voices passing {neg_pass:.2f}; "
              f"project: {accepted.sum()} recognized, {doubtful.sum()} doubtful, meter {accepted.sum() / max(accepted.sum() + doubtful.sum(), 1):.2f}")


if __name__ == "__main__":
    main()
