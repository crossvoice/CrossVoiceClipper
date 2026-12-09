"""Replays a character's answers in order (a copy of a project database) with the Engine's rules as of
D91–D94: the automatic minimum (Youden within D88's scale), recognition of the unlabeled phrases
(centroid of the references, margin against «No es de la lista»), the decided share, and the learning
bar (what recognition gives the character by itself now that it also gave it before the last 5 answers).
usage: python -I research/s4-voices/replay_learning.py <copy of clipper-project.db> <character> [settings_min] [settings_margin]
"""

import sqlite3
import sys

import numpy as np

BAND, LOW, HIGH, LAST = 0.10, 0.25, 0.45, 5


def vec(blob):
    v = np.frombuffer(blob, dtype="<f4").astype("float64")
    return v / np.linalg.norm(v)


def auto_min(refs, rejected, fallback):
    if len(refs) < 2 or len(rejected) == 0:
        return fallback
    total = refs.sum(axis=0)
    held = np.array([r @ ((total - r) / np.linalg.norm(total - r)) for r in refs])
    against = rejected @ (total / np.linalg.norm(total))
    best, chosen = -9.0, fallback
    for step in range(int(LOW * 100), int(HIGH * 100) + 1):
        t = step / 100
        value = (held >= t).mean() - (against >= t).mean()
        if value >= best - 1e-12:
            best, chosen = max(best, value), t
    return fallback if best <= 1e-12 else chosen


def recognize(labels, voice, ids, mat, settings_min, margin):
    refs = [vec(e) for _, k, v, e in labels if k == "Voice" and v == voice]
    rej = [vec(e) for _, k, _, e in labels if k == "Other"]
    if len(refs) < 3:
        return None
    refs, rej = np.stack(refs), (np.stack(rej) if rej else np.zeros((0, mat.shape[1])))
    minimum = auto_min(refs, rej, settings_min)
    center = refs.sum(axis=0)
    center /= np.linalg.norm(center)
    labeled = {p for p, *_ in labels}
    free = np.array([i not in labeled for i in ids])
    scores = mat @ center
    rival = (mat @ rej.T).max(axis=1) if len(rej) else np.full(len(mat), -1.0)
    accepted = free & (scores >= minimum) & (scores - rival >= margin)
    doubtful = free & ~accepted & (scores >= minimum - BAND)
    return {"min": minimum, "refs": len(refs), "rej": len(rej), "accepted": set(np.nonzero(accepted)[0]),
            "doubtful": int(doubtful.sum())}


def main():
    db, name = sys.argv[1], sys.argv[2]
    settings_min = float(sys.argv[3]) if len(sys.argv) > 3 else 0.35
    margin = float(sys.argv[4]) if len(sys.argv) > 4 else 0.10
    c = sqlite3.connect(f"file:{db}?mode=ro", uri=True)
    voice = next(i for i, n in c.execute("select id, name from voices") if n == name)
    labels = list(c.execute("select phrase_id, kind, voice_id, embedding from phrase_labels where embedding is not null order by labeled_utc"))
    rows = list(c.execute("select id, embedding from phrases where embedding is not null"))
    ids = [r[0] for r in rows]
    mat = np.stack([vec(r[1]) for r in rows])
    noisy = sum(1 for _, k, v, _ in labels if k == "Noisy" and v == voice)
    print(f"{name}: {len(labels)} answers ({noisy} «con ruido»), {len(ids)} phrases")
    print(" n  answer  refs rej  min   recognized doubtful decided learning")
    for n in range(1, len(labels) + 1):
        now = recognize(labels[:n], voice, ids, mat, settings_min, margin)
        if now is None:
            continue
        before = recognize(labels[: n - LAST], voice, ids, mat, settings_min, margin) if n >= LAST else None
        acc = len(now["accepted"])
        decided = acc / max(acc + now["doubtful"], 1) if acc + now["doubtful"] else 1.0
        if before is None or acc == 0:
            learning = "aprendiendo"
        else:
            changed = len(now["accepted"] ^ before["accepted"])
            learning = f"{max(0.0, 1 - changed / acc):.2f}"
        print(f"{n:2d}  {labels[n - 1][1]:6s}  {now['refs']:4d} {now['rej']:3d}  {now['min']:.2f}  {acc:10d} {now['doubtful']:8d}  {decided:5.2f}  {learning}")


if __name__ == "__main__":
    main()
