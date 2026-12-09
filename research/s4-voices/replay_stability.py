"""Variant of replay_meter: also the stability of recognition (how little the last answers changed what is
recognized) and the held-out references passing, to compare candidate meters on my answers."""
import sqlite3, sys
import numpy as np
sys.path.insert(0, __import__("os").path.dirname(__import__("os").path.abspath(__file__)))
from replay_meter import vec, auto_min, MARGIN, BAND

db, name = sys.argv[1], sys.argv[2]
c = sqlite3.connect(f"file:{db}?mode=ro", uri=True)
voice = next(i for i, n in c.execute("select id, name from voices") if n == name)
labels = list(c.execute("select phrase_id, kind, voice_id, embedding, labeled_utc from phrase_labels where embedding is not null order by labeled_utc"))
ids, mat = zip(*[(p, vec(e)) for p, e in c.execute("select id, embedding from phrases where embedding is not null and unstable = 0")])
mat = np.stack(mat)
history = []
print(" n  answer refs  min   recog  doubt  meter  stable(3)  stable(5)  heldout")
for n in range(1, len(labels) + 1):
    done = labels[:n]
    refs_l = [vec(e) for _, k, v, e, _ in done if k == "Voice" and v == voice]
    rej_l = [vec(e) for _, k, _, e, _ in done if k == "Other"]
    if len(refs_l) < 3:
        continue
    refs, rej = np.stack(refs_l), (np.stack(rej_l) if rej_l else np.zeros((0, 192)))
    minimum = auto_min(refs, rej, 0.35)
    center = refs.sum(axis=0); center /= np.linalg.norm(center)
    scores = mat @ center
    rival = (mat @ rej.T).max(axis=1) if len(rej) else np.full(len(mat), -1.0)
    accepted = (scores >= minimum) & (scores - rival >= MARGIN)
    doubtful = ~accepted & (scores >= minimum - BAND)
    acc_set = set(np.nonzero(accepted)[0])
    history.append(acc_set)
    def stable(k):
        if len(history) <= k:
            return float("nan")
        old = history[-1 - k]
        return 1 - len(acc_set ^ old) / max(len(acc_set), 1)
    total = refs.sum(axis=0)
    held = np.array([r @ ((total - r) / np.linalg.norm(total - r)) for r in refs])
    print(f"{n:2d}  {done[-1][1]:6s} {len(refs):4d}  {minimum:.2f}  {accepted.sum():5d}  {doubtful.sum():5d}  {accepted.sum()/max(accepted.sum()+doubtful.sum(),1):.2f}   {stable(3):.2f}       {stable(5):.2f}       {(held >= minimum).mean():.2f}")
