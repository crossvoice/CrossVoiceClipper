"""How much speech goes on after a phrase's stored end (I hear «Good job ki…» instead of «kid»):
for prepared phrases of a project (a copy of its database), the audio from the stored end on is decoded
exactly with FFmpeg and the time until its loudness falls to the room's level is measured.
usage: python -I research/s4-voices/phrase_tails.py <copy of clipper-project.db> <project folder> <ffmpeg> [count]
"""

import sqlite3
import subprocess
import sys
from pathlib import Path

import numpy as np

RATE = 16000
WINDOW = 0.02


def decode(ffmpeg, flac, start, seconds):
    out = subprocess.run([ffmpeg, "-v", "error", "-ss", f"{max(start, 0):.3f}", "-t", f"{seconds:.3f}", "-i", flac,
                          "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(out, dtype="<f4")


def rms(x):
    n = int(RATE * WINDOW)
    frames = len(x) // n
    return np.sqrt((x[: frames * n].reshape(frames, n) ** 2).mean(axis=1) + 1e-12)


def main():
    db, folder, ffmpeg = sys.argv[1], Path(sys.argv[2]), sys.argv[3]
    count = int(sys.argv[4]) if len(sys.argv) > 4 else 60
    c = sqlite3.connect(f"file:{db}?mode=ro", uri=True)
    rows = list(c.execute("""select i.audio_file, f.start_ms, f.end_ms, f.text from phrases f join source_items i on i.id = f.item_id
        where f.sample_rank is not null and f.end_ms - f.start_ms between 800 and 4000 order by random() limit ?""", (count,)))
    tails, heads = [], []
    for audio, start_ms, end_ms, text in rows:
        flac = str(folder / audio)
        start, end = start_ms / 1000, end_ms / 1000
        speech = rms(decode(ffmpeg, flac, start, end - start))
        after = rms(decode(ffmpeg, flac, end, 1.0))
        before = rms(decode(ffmpeg, flac, start - 0.5, 0.5))[::-1]
        if len(speech) == 0 or len(after) == 0:
            continue
        loud = np.percentile(speech, 75)
        floor = min(np.percentile(after, 20), np.percentile(before, 20) if len(before) else 1)
        limit = floor + 0.15 * (loud - floor)
        quiet = np.nonzero(after < limit)[0]
        tails.append((quiet[0] if len(quiet) else len(after)) * WINDOW)
        quiet_b = np.nonzero(before < limit)[0]
        heads.append((quiet_b[0] if len(quiet_b) else len(before)) * WINDOW)
    tails, heads = np.array(tails), np.array(heads)
    print(f"{len(tails)} phrases")
    print(f"speech after the stored end (s): median {np.median(tails):.2f}, p75 {np.percentile(tails, 75):.2f}, p90 {np.percentile(tails, 90):.2f}; "
          f"none in {np.mean(tails == 0):.0%}")
    print(f"speech before the stored start (s): median {np.median(heads):.2f}, p75 {np.percentile(heads, 75):.2f}, p90 {np.percentile(heads, 90):.2f}")
    for pad in (0.15, 0.25, 0.35, 0.5):
        print(f"  a tail of {pad:.2f} s covers {np.mean(tails <= pad):.0%} of the phrases")


if __name__ == "__main__":
    main()
