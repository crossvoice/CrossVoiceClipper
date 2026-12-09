"""Replays a character's answers in the order they were given (a copy of a project database) and prints,
after each one, the automatic minimum (D91: Youden between held-out references and «No es de la
lista», within D88's scale, Settings' minimum without separation), the recognized and doubtful phrases
and the meter, as the Engine computes them. Answers «con ruido» and «No está claro» count as labeled.
usage: python -I research/s4-voices/replay_meter.py <copy of clipper-project.db> <character> [settings_min]
"""

import sqlite3
import sys

import numpy as np

MARGIN, BAND, LOW, HIGH = 0.10, 0.10, 0.25, 0.45


def vec(blob):
    v = np.frombuffer(blob, dtype="<f4").astype("float64")
    return v / np.linalg.norm(v)


def auto_min(refs, rejected, fallback):
    if len(refs) < 2 or len(rejected) == 0:
        return fallback
    total = refs.sum(axis=0)
    held = np.array([r @ ((total - r) / np.linalg.norm(total - r)) for r in refs])
    center = total / np.linalg.norm(total)
    against = rejected @ center
    best, chosen = -9.0, fallback
    for step in range(int(LOW * 100), int(HIGH * 100) + 1):
        t = step / 100
        value = (held >= t).mean() - (against >= t).mean()
        if value >= best - 1e-12:
            best, chosen = max(best, value), t
    return fallback if best <= 1e-12 else chosen


def main():
    db, name = sys.argv[1], sys.argv[2]
    fallback = float(sys.argv[3]) if len(sys.argv) > 3 else 0.35
    c = sqlite3.connect(f"file:{db}?mode=ro", uri=True)
    voice = next(i for i, n in c.execute("select id, name from voices") if n == name)
    labels = list(c.execute("select phrase_id, kind, voice_id, embedding, labeled_utc from phrase_labels where embedding is not null order by labeled_utc"))
    phrases = {p: vec(e) for p, e in c.execute("select id, embedding from phrases where embedding is not null and unstable = 0")}
    print(f"{name}: {len(labels)} answers, {len(phrases)} phrases")
    print(" n  answer  refs rej   min    recognized doubtful meter")
    for n in range(1, len(labels) + 1):
        done = labels[:n]
        refs = np.stack([vec(e) for _, k, v, e, _ in done if k == "Voice" and v == voice]) if any(k == "Voice" and v == voice for _, k, v, _, _ in done) else np.zeros((0, 192))
        rej = np.stack([vec(e) for _, k, _, e, _ in done if k == "Other"]) if any(k == "Other" for _, k, _, _, _ in done) else np.zeros((0, 192))
        if len(refs) < 3:
            continue
        minimum = auto_min(refs, rej, fallback)
        center = refs.sum(axis=0)
        center /= np.linalg.norm(center)
        labeled = {p for p, *_ in done}
        free = np.stack([v for p, v in phrases.items() if p not in labeled])
        scores = free @ center
        rival = (free @ rej.T).max(axis=1) if len(rej) else np.full(len(free), -1.0)
        accepted = (scores >= minimum) & (scores - rival >= MARGIN)
        doubtful = ~accepted & (scores >= minimum - BAND)
        meter = accepted.sum() / max(accepted.sum() + doubtful.sum(), 1)
        kind = done[-1][1]
        print(f"{n:2d}  {kind:6s}  {len(refs):4d} {len(rej):3d}  {minimum:.2f}  {accepted.sum():10d} {doubtful.sum():8d} {meter:5.2f}")


if __name__ == "__main__":
    main()
