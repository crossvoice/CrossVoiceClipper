"""D316: how far apart in tone the clips of each character are, and how much an equalizer to the character's usual tone brings them together.

    python measure.py <project folder>

Reads the project's database and masters, and writes nothing. It needs numpy and soundfile. The correction of each clip is worked out on its first
half and measured on the second, so what is left does not count the correction fitting the very words it was made from; the last column, the two
halves of one clip, is what the words alone put between them.
"""

import collections
import json
import sqlite3
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
import soundfile as sf

RATE, FRAME, HOP = 48000, 2048, 512
CENTRES = np.array([100 * 2 ** (k / 3) for k in range(21)])
FREQUENCIES = np.fft.rfftfreq(FRAME, 1 / RATE)
WINDOW = np.hanning(FRAME)


def tone(samples):
    """The bands in dB around their mean (200 Hz to 5 kHz), and the frames of voice: ClipTone.Measure."""
    samples = np.pad(samples, (0, max(0, 2 * FRAME - len(samples))))
    frames = np.lib.stride_tricks.sliding_window_view(samples, FRAME)[::HOP] * WINDOW
    power = np.abs(np.fft.rfft(frames, axis=1)) ** 2
    energy = 10 * np.log10(power[:, (FREQUENCIES > 150) & (FREQUENCIES < 8000)].sum(1) + 1e-12)
    voice = energy > np.percentile(energy, 95) - 20
    mean = power[voice].mean(0)
    bands = np.array([10 * np.log10(mean[(FREQUENCIES >= c / 2 ** (1 / 6)) & (FREQUENCIES < c * 2 ** (1 / 6))].mean() + 1e-14) for c in CENTRES])
    return bands - bands[3:18].mean(), int(voice.sum())


def gains(bands, frames, usual, half_trust=50, limit=12):
    away = np.convolve(np.pad(usual - bands, 1, mode="edge"), [0.25, 0.5, 0.25], "valid") * frames / (frames + half_trust)
    return np.clip(away - away[3:18].mean(), -limit, limit)


def apart(a, b):
    difference = (a - b)[..., :20]
    difference = difference - difference.mean(-1, keepdims=True)
    return np.sqrt((difference ** 2).mean(-1))


def main(project):
    database = sqlite3.connect(f"file:{(project / 'clipper-project.db').as_posix()}?mode=ro", uri=True)
    rows = database.execute("SELECT voice_id, item_id, master_file FROM clips WHERE kind = 'Speech' AND voice_id IS NOT NULL AND state <> 'Rejected' "
                            "AND end_ms - start_ms >= 900 ORDER BY id").fetchall()
    characters = collections.defaultdict(list)

    def read(row):
        samples, _ = sf.read(project / row[2])
        middle = len(samples) // 2
        return row[1], len(samples) >= 2 * RATE, tone(samples), tone(samples[:middle]), tone(samples[middle:])

    with ThreadPoolExecutor(4) as pool:
        for row, clip in zip(rows, pool.map(read, rows)):
            characters[row[0]].append(clip)
    random = np.random.default_rng(1)
    for number, clips in enumerate(sorted(characters.values(), key=len, reverse=True), 1):
        useful = [whole[0] for _, _, whole, _, _ in clips if whole[1] >= 60]
        long = [c for c in clips if c[1]]
        if len(useful) < 5 or len(long) < 20:
            continue
        usual = np.median(useful, axis=0)
        pairs = [(i, j) for i, j in random.integers(len(long), size=(12000, 2)) if long[i][0] != long[j][0]]
        if not pairs:
            continue
        first, second = np.array(pairs).T
        cut = np.array([c[4][0] for c in long])
        evened = cut + np.array([gains(*c[3], usual) for c in long])
        result = {"character": number, "clips": len(clips), "clips of 2 s or more": len(long),
                  "as cut": np.median(apart(cut[first], cut[second])), "evened out": np.median(apart(evened[first], evened[second])),
                  "two halves of one clip": np.median([apart(c[3][0], c[4][0]) for c in long])}
        print(json.dumps({k: round(float(v), 2) if isinstance(v, np.floating) else v for k, v in result.items()}))


if __name__ == "__main__":
    main(Path(sys.argv[1]))
