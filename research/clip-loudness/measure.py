"""How far the loudness of clips spreads, and what levelling them to one target would do.

Reads mono PCM16 WAV files (any rate) and reports, per file: the integrated loudness of ITU-R BS.1770-4
(K-weighted, 400 ms blocks with 75 % overlap, absolute gate -70 LUFS, relative gate -10 LU, the same
measurement CrossVoice Overlay's «Normalizar volumen» uses), the sample peak, and the gain each target
would apply with a peak ceiling of -1 dBFS and a boost limit. Then a summary per group (the folder above
the file, or the whole set) and per target.

    python research/clip-loudness/measure.py <name> <glob> [<name> <glob> ...] --out <file.json>

Only reads the files; writes nothing but the JSON summary.
"""
import glob
import json
import math
import os
import sys
import wave

import numpy as np

TARGETS = [-16.0, -18.0, -20.0, -23.0]
PEAK_CEILING_DB = -1.0
BOOST_LIMITS = [12.0, 20.0]


def k_weighting(rate):
    """The two BS.1770-4 biquads (high shelf, then RLB high-pass) for any rate, by the bilinear design
    the standard's 48 kHz coefficients come from."""
    # Stage 1: high shelf.
    f0, gain_db, q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    k = math.tan(math.pi * f0 / rate)
    vh = 10 ** (gain_db / 20)
    vb = vh ** 0.4996667741545416
    a0 = 1 + k / q + k * k
    b = [(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0]
    a = [1.0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]
    # Stage 2: high-pass.
    f0, q = 38.13547087602444, 0.5003270373238773
    k = math.tan(math.pi * f0 / rate)
    a0 = 1 + k / q + k * k
    b2 = [1.0, -2.0, 1.0]
    a2 = [1.0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]
    return (b, a), (b2, a2)


def biquad(x, b, a):
    y = np.zeros_like(x)
    s1 = s2 = 0.0
    b0, b1, b2 = b
    _, a1, a2 = a
    for i, v in enumerate(x):
        out = b0 * v + s1
        s1 = b1 * v - a1 * out + s2
        s2 = b2 * v - a2 * out
        y[i] = out
    return y


def read(path):
    with wave.open(path, "rb") as w:
        if w.getsampwidth() != 2:
            raise ValueError(f"{path}: not 16-bit")
        rate = w.getframerate()
        channels = w.getnchannels()
        data = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768.0
    if channels > 1:
        data = data.reshape(-1, channels).mean(axis=1)
    return data, rate


def integrated_lufs(x, rate):
    (b1, a1), (b2, a2) = k_weighting(rate)
    z = biquad(biquad(x, b1, a1), b2, a2)
    block = int(round(0.4 * rate))
    step = int(round(0.1 * rate))
    if len(z) < block:
        powers = [float(np.mean(z * z))] if len(z) else []
    else:
        powers = [float(np.mean(z[i:i + block] ** 2)) for i in range(0, len(z) - block + 1, step)]
    lufs = lambda p: -0.691 + 10 * math.log10(p)
    kept = [p for p in powers if p > 0 and lufs(p) > -70]
    if not kept:
        return None
    threshold = lufs(sum(kept) / len(kept)) - 10
    kept = [p for p in kept if lufs(p) > threshold]
    return lufs(sum(kept) / len(kept)) if kept else None


def percentile(values, q):
    return float(np.percentile(values, q)) if values else None


def summary(rows):
    loud = [r["lufs"] for r in rows if r["lufs"] is not None]
    out = {
        "clips": len(rows),
        "silent": len(rows) - len(loud),
        "lufs": {k: round(percentile(loud, q), 1) for k, q in [("min", 0), ("p10", 10), ("median", 50), ("p90", 90), ("max", 100)]} if loud else None,
        "spread_p10_p90_db": round(percentile(loud, 90) - percentile(loud, 10), 1) if loud else None,
        "spread_min_max_db": round(max(loud) - min(loud), 1) if loud else None,
        # Peak to loudness ratio: how far above its loudness a clip's sample peak sits. A target of T LUFS reaches every
        # clip whose ratio is at most -1 - T without passing the -1 dBFS ceiling.
        "peak_to_loudness_db": {k: round(percentile(plr, q), 1) for k, q in [("p10", 10), ("median", 50), ("p90", 90), ("max", 100)]}
        if (plr := [r["peak_db"] - r["lufs"] for r in rows if r["lufs"] is not None]) else None,
        "boost_to_16_db": {k: round(percentile([-16 - x for x in loud], q), 1) for k, q in [("p10", 10), ("median", 50), ("p90", 90)]} if loud else None,
        "targets": {},
    }
    for target in TARGETS:
        for limit in BOOST_LIMITS:
            reached = limited_by_peak = limited_by_boost = 0
            after = []
            for r in rows:
                if r["lufs"] is None:
                    continue
                wanted = target - r["lufs"]
                gain = min(wanted, limit)
                boost_limited = wanted > limit
                headroom = PEAK_CEILING_DB - r["peak_db"]
                peak_limited = gain > headroom
                if peak_limited:
                    gain = headroom
                limited_by_peak += peak_limited
                limited_by_boost += boost_limited and not peak_limited
                reached += not peak_limited and not boost_limited
                after.append(r["lufs"] + gain)
            out["targets"][f"{target:g} LUFS, boost <= {limit:g} dB"] = {
                "reached": reached,
                "limited_by_peak": limited_by_peak,
                "limited_by_boost": limited_by_boost,
                "after_p10_p90_db": round(percentile(after, 90) - percentile(after, 10), 1) if after else None,
                "after_min_max_db": round(max(after) - min(after), 1) if after else None,
                "after_median": round(percentile(after, 50), 1) if after else None,
            }
    return out


def main(argv):
    out_path = None
    if "--out" in argv:
        i = argv.index("--out")
        out_path = argv[i + 1]
        argv = argv[:i] + argv[i + 2:]
    sets = {}
    for name, pattern in zip(argv[0::2], argv[1::2]):
        rows = []
        for path in sorted(glob.glob(pattern)):
            x, rate = read(path)
            peak = float(np.max(np.abs(x))) if len(x) else 0.0
            rows.append({
                "file": os.path.basename(path),
                "group": os.path.basename(os.path.dirname(path)),
                "seconds": round(len(x) / rate, 2),
                "rate": rate,
                "lufs": integrated_lufs(x, rate),
                "peak_db": 20 * math.log10(peak) if peak > 0 else -120.0,
            })
        groups = {}
        for r in rows:
            groups.setdefault(r["group"], []).append(r)
        sets[name] = {
            "pattern": pattern,
            "all": summary(rows),
            "groups": {g: {"clips": len(v), "lufs_median": round(percentile([r["lufs"] for r in v if r["lufs"] is not None], 50), 1),
                           "spread_min_max_db": round(max(r["lufs"] for r in v if r["lufs"] is not None) - min(r["lufs"] for r in v if r["lufs"] is not None), 1)}
                       for g, v in sorted(groups.items())} if len(groups) > 1 else None,
        }
    text = json.dumps(sets, indent=1)
    print(text)
    if out_path:
        with open(out_path, "w", encoding="utf-8") as f:
            f.write(text + "\n")


if __name__ == "__main__":
    main(sys.argv[1:])
