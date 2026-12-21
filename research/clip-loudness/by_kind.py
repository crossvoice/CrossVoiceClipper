"""The loudness of a project's masters split into speech and special sounds, and what each target would do to each.

Reads a Clipper project folder read-only (its database through SQLite's read-only mode and its `clips/*.wav`), measures every
master as measure.py does, and prints per kind the loudness percentiles, the peak to loudness ratio and, per target and boost
limit, how many clips reach the target and the spread left between the 10th and 90th percentiles.

    python research/clip-loudness/by_kind.py <project folder>
"""
import math
import os
import sqlite3
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
import measure  # noqa: E402

TARGETS = [-16, -18, -20, -23]
CAPS = [20, 24, 30]


def main(folder):
    uri = Path(folder, "clipper-project.db").resolve().as_uri() + "?mode=ro"
    db = sqlite3.connect(uri, uri=True)
    rows = db.execute("SELECT master_file, kind FROM clips WHERE master_file IS NOT NULL").fetchall()
    kinds = {os.path.basename(m): k for m, k in rows}
    out = []
    for wav in sorted(Path(folder, "clips").glob("*.wav")):
        if wav.name not in kinds:
            continue
        x, rate = measure.read(str(wav))
        lufs = measure.integrated_lufs(x, rate)
        if lufs is None:
            continue
        peak = 20 * math.log10(max(1e-9, float(np.max(np.abs(x)))))
        out.append((kinds[wav.name], lufs, peak))
    for kind in sorted({k for k, _, _ in out}):
        v = np.array([l for k, l, _ in out if k == kind])
        p = np.array([pk for k, _, pk in out if k == kind])
        print(f"{kind}: {len(v)} clips, LUFS p10/p50/p90 {np.percentile(v, [10, 50, 90]).round(1)}, "
              f"peak to loudness p50/p90 {np.percentile(p - v, [50, 90]).round(1)}")
        for target in TARGETS:
            for cap in CAPS:
                gain = np.minimum(np.minimum(target - v, cap), -1 - p)
                after = v + gain
                reached = int((np.abs(after - target) < 0.05).sum())
                spread = np.percentile(after, 90) - np.percentile(after, 10)
                print(f"  {target} LUFS, up to +{cap} dB: {reached}/{len(v)} reach it, p10-p90 after {spread:.1f} dB")


if __name__ == "__main__":
    main(sys.argv[1])
