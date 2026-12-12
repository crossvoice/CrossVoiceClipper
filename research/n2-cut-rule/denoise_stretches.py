"""The cut rule under music (experiment, 2026-12-12): denoises the stretches of a project copy's files around each phrase of the
measured characters with MossFormer2_SE_48K, as Clipper cleans a clip, and writes each file's peaks (one byte per 10 ms, S3's
formula) with the cleaned stretches laid over the copy's own peaks: <evidence>/cleaned/<item>.peaks.

Usage: python denoise_stretches.py <models store> <evidence folder>  (reads <evidence>/stretches.json from «--live-cut-rule»).
Run with the store's Python; it uses the GPU."""

import json
import os
import sys
import time
from pathlib import Path

import numpy as np
import soundfile

store, evidence = Path(sys.argv[1]), Path(sys.argv[2])
os.environ["CLIPPER_MODELS"] = str(store)
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "src" / "inference"))
import clipper_inference as ci  # noqa: E402

RATE, FRAME, PAD, MAX_STRETCH = 48000, 480, 0, 60_000
stretches = json.loads((evidence / "stretches.json").read_text(encoding="utf-8"))
by_item = {}
for s in stretches:
    by_item.setdefault((s["item"], s["flac"]), []).append((s["fromMs"] // 10 * 10, s["toMs"] // 10 * 10))
out = evidence / "cleaned"
out.mkdir(exist_ok=True)
model = ci.use_model("denoise")
started, seconds_audio, done = time.perf_counter(), 0.0, 0
for (item, flac), spans in sorted(by_item.items()):
    target = out / f"{item}.peaks"
    if target.exists():
        continue
    peaks = np.fromfile(Path(flac).with_suffix(".peaks"), dtype=np.uint8).copy()
    spans.sort()
    merged = []
    for a, b in spans:
        if merged and a <= merged[-1][1] and b - merged[-1][0] <= MAX_STRETCH:
            merged[-1][1] = max(merged[-1][1], b)
        else:
            merged.append([a, b])
    with soundfile.SoundFile(flac) as f:
        assert f.samplerate == RATE, f"{flac}: {f.samplerate} Hz"
        for a, b in merged:
            f.seek(a * RATE // 1000)
            audio = f.read(int((b - a) * RATE // 1000), dtype="float32", always_2d=True)
            audio = audio[:, 0] if audio.shape[1] == 1 else audio.mean(axis=1)
            if len(audio) < RATE // 10:
                continue
            clean = ci.enhance_48k(model, audio)
            seconds_audio += len(audio) / RATE
            pcm = np.clip(np.round(clean * 32767), -32768, 32767).astype(np.int32)
            n = len(pcm) // FRAME
            mag = np.abs(pcm[: n * FRAME]).reshape(n, FRAME).max(axis=1)
            mag = np.minimum(mag, 32767)
            values = np.minimum(255, mag * 255 // 32767).astype(np.uint8)
            first = a // 10
            last = min(len(peaks), first + n)
            peaks[first:last] = values[: last - first]
    peaks.tofile(target)
    done += 1
    print(f"{done}/{len(by_item)} {item}: {len(merged)} stretches, {seconds_audio:0.0f} s of audio in {time.perf_counter() - started:0.0f} s", flush=True)
print(f"done: {seconds_audio:0.0f} s of audio denoised in {time.perf_counter() - started:0.0f} s")
