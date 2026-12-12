"""Style features for every phrase of a Clipper project copy (CPU only).

Usage: python features.py <project-folder-copy> <out.npz> [workers]

For each phrase with a voice fingerprint, from the project's prepared FLAC (phrase times are from its
start, preparation range unused): pitch (YIN), periodicity, spectral centroid and tilt, MFCC means and
spreads, and speaking rate from the transcript's word times. Never writes to the project.
"""
import json
import sqlite3
import sys
import time
from multiprocessing import Pool
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.fft import dct, rfft, irfft
from scipy.signal import resample_poly

SR = 16000
FRAME = 640          # 40 ms
HOP = 160            # 10 ms
FMIN, FMAX = 60.0, 600.0
N_MELS, N_MFCC = 40, 13

FEATURE_NAMES = (
    ["f0_med_st", "f0_p10_st", "f0_p90_st", "f0_range_st", "f0_jump_st", "voiced_frac", "periodicity",
     "centroid_hz", "tilt_db_oct", "hf_ratio", "rms_db", "words_per_s", "syll_per_s", "mean_word_s"]
    + [f"mfcc{i}_mean" for i in range(N_MFCC)] + [f"mfcc{i}_std" for i in range(N_MFCC)]
)


def mel_filterbank(n_fft=FRAME, sr=SR, n_mels=N_MELS):
    def hz2mel(f): return 2595 * np.log10(1 + f / 700)
    def mel2hz(m): return 700 * (10 ** (m / 2595) - 1)
    mels = np.linspace(hz2mel(60), hz2mel(7600), n_mels + 2)
    bins = np.floor((n_fft + 1) * mel2hz(mels) / sr).astype(int)
    fb = np.zeros((n_mels, n_fft // 2 + 1))
    for m in range(1, n_mels + 1):
        a, b, c = bins[m - 1], bins[m], bins[m + 1]
        for k in range(a, b): fb[m - 1, k] = (k - a) / max(b - a, 1)
        for k in range(b, c): fb[m - 1, k] = (c - k) / max(c - b, 1)
    return fb


MEL = mel_filterbank()
FREQS = np.fft.rfftfreq(FRAME, 1 / SR)
WINDOW = np.hanning(FRAME)


def frames_of(x):
    if len(x) < FRAME: x = np.pad(x, (0, FRAME - len(x)))
    n = 1 + (len(x) - FRAME) // HOP
    idx = np.arange(FRAME)[None, :] + HOP * np.arange(n)[:, None]
    return x[idx]


def yin(frames):
    """Per frame: f0 (Hz, nan when unvoiced) and the CMNDF minimum (low = periodic)."""
    w = FRAME // 2
    lag_min, lag_max = int(SR / FMAX), int(SR / FMIN)
    f = frames - frames.mean(axis=1, keepdims=True)
    # d(tau) = sum_{j<w} (x_j - x_{j+tau})^2 = sum x_j^2 + sum x_{j+tau}^2 - 2 sum x_j x_{j+tau}
    acf = irfft(rfft(f, n=2 * FRAME, axis=1) * np.conj(rfft(f[:, :w], n=2 * FRAME, axis=1)), axis=1)[:, :w + 1]
    sqp = np.concatenate([np.zeros((len(f), 1)), np.cumsum(f ** 2, axis=1)], axis=1)
    taus = np.arange(w + 1)
    energy0 = sqp[:, w][:, None]
    e_shift = sqp[:, taus + w] - sqp[:, taus]
    d = energy0 + e_shift - 2 * acf
    d[:, 0] = 0
    cum = np.cumsum(d[:, 1:], axis=1) / np.arange(1, w + 1)
    cmndf = np.ones_like(d)
    cmndf[:, 1:] = d[:, 1:] / np.maximum(cum, 1e-12)
    seg = cmndf[:, lag_min:lag_max]
    f0 = np.full(len(frames), np.nan)
    best = seg.min(axis=1)
    for i in range(len(frames)):
        below = np.where(seg[i] < 0.15)[0]
        if len(below):
            k = below[0]
            while k + 1 < seg.shape[1] and seg[i, k + 1] < seg[i, k]: k += 1
        else:
            k = int(np.argmin(seg[i]))
        if seg[i, k] < 0.35:
            t = k + lag_min
            if 1 <= t < cmndf.shape[1] - 1:
                a, b, c = cmndf[i, t - 1], cmndf[i, t], cmndf[i, t + 1]
                den = a - 2 * b + c
                t = t + (0.5 * (a - c) / den if abs(den) > 1e-12 else 0)
            f0[i] = SR / t
    return f0, best


def syllables(text):
    import re
    count = 0
    for word in re.findall(r"[a-zA-Z']+", text):
        groups = re.findall(r"[aeiouy]+", word.lower())
        n = len(groups)
        if word.lower().endswith("e") and n > 1: n -= 1
        count += max(n, 1)
    return count


def phrase_features(x, words, text, dur_s):
    fr = frames_of(x)
    rms = np.sqrt((fr ** 2).mean(axis=1) + 1e-12)
    loud = rms > max(np.percentile(rms, 90) * 0.1, 1e-4)
    f0, best = yin(fr)
    voiced = loud & ~np.isnan(f0)
    st = 12 * np.log2(f0[voiced] / 100.0) if voiced.any() else np.array([np.nan])
    if voiced.sum() >= 3:
        med, p10, p90 = np.median(st), np.percentile(st, 10), np.percentile(st, 90)
        consecutive = voiced[1:] & voiced[:-1]
        jumps = np.abs(np.diff(12 * np.log2(np.where(np.isnan(f0), 100, f0) / 100.0)))[consecutive]
        jump = float(np.median(jumps)) if len(jumps) else np.nan
    else:
        med = p10 = p90 = jump = np.nan
    per = float(1 - np.median(best[loud])) if loud.any() else np.nan
    spec = np.abs(rfft(fr * WINDOW, axis=1)) ** 2
    s = spec[loud] if loud.sum() >= 3 else spec
    p = s.sum(axis=0) + 1e-12
    centroid = float((FREQS * p).sum() / p.sum())
    band = (FREQS >= 100) & (FREQS <= 5000)
    tilt = float(np.polyfit(np.log2(FREQS[band]), 10 * np.log10(p[band]), 1)[0])
    hf = float(p[FREQS >= 3000].sum() / p.sum())
    mel = np.log(s @ MEL.T + 1e-10)
    mfcc = dct(mel, type=2, axis=1, norm="ortho")[:, :N_MFCC]
    n_words = len(words) if words else len(text.split())
    if words:
        span = (words[-1]["endMs"] - words[0]["startMs"]) / 1000.0
        mean_word = float(np.mean([(w["endMs"] - w["startMs"]) / 1000.0 for w in words]))
    else:
        span, mean_word = dur_s, np.nan
    span = max(span, 0.2)
    return np.concatenate([[med, p10, p90, p90 - p10, jump, voiced.mean(), per, centroid, tilt, hf,
                            20 * np.log10(np.median(rms[loud]) if loud.any() else 1e-6),
                            n_words / span, syllables(text) / span, mean_word],
                           mfcc.mean(axis=0), mfcc.std(axis=0)]).astype(np.float32)


def work(args):
    flac, rows = args
    t0 = time.perf_counter()
    audio, sr = sf.read(flac, dtype="float32", always_2d=True)
    audio = audio.mean(axis=1)
    if sr != SR:
        from math import gcd
        g = gcd(sr, SR)
        audio = resample_poly(audio, SR // g, sr // g).astype(np.float32)
    decode = time.perf_counter() - t0
    out = []
    for pid, start, end, text, words in rows:
        x = audio[int(start * SR / 1000): int(end * SR / 1000)]
        if len(x) < FRAME: out.append((pid, np.full(len(FEATURE_NAMES), np.nan, np.float32))); continue
        w = json.loads(words) if words else None
        out.append((pid, phrase_features(x.astype(np.float64), w, text, (end - start) / 1000.0)))
    return out, decode, time.perf_counter() - t0 - decode


def main():
    folder, target = Path(sys.argv[1]), sys.argv[2]
    workers = int(sys.argv[3]) if len(sys.argv) > 3 else 6
    db = sqlite3.connect(f"file:{folder / 'clipper-project.db'}?mode=ro", uri=True)
    items = dict(db.execute("SELECT id, audio_file FROM source_items WHERE audio_file IS NOT NULL"))
    rows = {}
    for pid, item, s, e, text, words in db.execute(
            "SELECT id, item_id, start_ms, end_ms, text, words FROM phrases WHERE embedding IS NOT NULL"):
        rows.setdefault(item, []).append((pid, s, e, text, words))
    jobs = [(str(folder / items[i]), r) for i, r in rows.items() if i in items]
    t0 = time.perf_counter()
    ids, feats, decode, compute = [], [], 0.0, 0.0
    with Pool(workers) as pool:
        for n, (out, d, c) in enumerate(pool.imap_unordered(work, jobs), 1):
            decode += d; compute += c
            for pid, f in out: ids.append(pid); feats.append(f)
            print(f"{n}/{len(jobs)} items, {len(ids)} phrases, {time.perf_counter() - t0:.0f} s", flush=True)
    np.savez_compressed(target, ids=np.array(ids), X=np.stack(feats), names=np.array(FEATURE_NAMES),
                        cpu_decode_s=decode, cpu_features_s=compute, wall_s=time.perf_counter() - t0, workers=workers)


if __name__ == "__main__":
    main()
