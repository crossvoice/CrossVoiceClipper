"""N2 measurement: are faster-whisper's word times precise enough to cut single words?

Research, not product code. Uses the S1 fixture clips (copies of approved prototype clips of six characters, in
`.local/fixtures/s1`), never a project database. Transcription runs with Clipper's own settings (`clipper_inference.transcribe`:
batched large-v3-turbo with its VAD, beam 5, word timestamps, no conditioning on earlier text).

Two tests, both written to `<out>/word-times.json` with a summary on stdout:

1. **Known boundaries.** Per character, every clip is trimmed to its speech (10 ms frames above -35 dB of the clip's peak) and the
   clips are joined into one long file, alternately touching (no gap) and 300 ms apart, so each join is a word boundary whose time is
   known to the sample. The long file is transcribed once, as Clipper transcribes a source, and at each join the end of the last word
   before it and the start of the first word after it are compared with the join.
2. **Cut and listen again.** Every word of those long transcriptions is cut out at its own times, with 0, 40 and 80 ms of margin on
   each side, and transcribed again alone. A cut whose transcript is exactly the word is clean; one with more words took audio from
   its neighbours; one with another word or nothing lost part of the word (or Whisper invented something).
"""

import argparse
import json
import os
import re
import statistics
import sys
import time
from collections import defaultdict
from pathlib import Path

import numpy as np

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "src" / "inference"))
SR = 16000
FRAME = 160  # 10 ms
GAPS = [0.0, 0.3]
MARGINS = [0.0, 0.04, 0.08]


def read(path):
    import soundfile

    audio, rate = soundfile.read(str(path), dtype="float32", always_2d=True)
    if rate != SR:
        raise ValueError(f"{path}: {rate} Hz")
    return audio.mean(axis=1).astype("float32")


def speech_bounds(audio):
    """First and last 10 ms frame whose RMS is within 35 dB of the clip's loudest frame."""
    n = len(audio) // FRAME
    if n == 0:
        return 0, len(audio)
    rms = np.sqrt(np.mean(audio[: n * FRAME].reshape(n, FRAME) ** 2, axis=1) + 1e-12)
    db = 20 * np.log10(rms)
    on = np.where(db >= db.max() - 35)[0]
    return int(on[0]) * FRAME, int(on[-1] + 1) * FRAME


def snap(audio, t, reach=0.08):
    """The time of the quietest 10 ms frame within «reach» of t: where a cut would go if it followed the audio."""
    a, b = max(0, int((t - reach) * SR)), min(len(audio), int((t + reach) * SR))
    n = (b - a) // FRAME
    if n < 1:
        return t
    rms = np.sqrt(np.mean(audio[a:a + n * FRAME].reshape(n, FRAME) ** 2, axis=1))
    return (a + int(np.argmin(rms)) * FRAME + FRAME / 2) / SR


def norm(text):
    return re.sub(r"[^\w']+", " ", text.lower().replace("’", "'")).split()


def words_of(runner, audio, language):
    segments, _ = runner.transcribe(audio, language=language, task="transcribe", batch_size=8, beam_size=5,
                                    word_timestamps=True, vad_filter=True, condition_on_previous_text=False)
    return [{"start": float(w.start), "end": float(w.end), "word": w.word, "p": float(w.probability)}
            for s in segments for w in (s.words or []) if w.word.strip()]


def stats(values):
    if not values:
        return {}
    a = np.abs(np.array(values))
    return {"n": len(values), "median_ms": round(float(np.median(values)) * 1000), "mean_abs_ms": round(float(a.mean()) * 1000),
            "p90_abs_ms": round(float(np.percentile(a, 90)) * 1000),
            "within_20ms": round(float((a <= 0.02).mean()), 3), "within_50ms": round(float((a <= 0.05).mean()), 3),
            "within_100ms": round(float((a <= 0.1).mean()), 3)}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("fixtures", type=Path)
    ap.add_argument("out", type=Path)
    args = ap.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)

    import clipper_inference

    model, runner = clipper_inference.load_transcription()
    manifest = json.loads((args.fixtures / "manifest.json").read_text(encoding="utf-8"))
    by_char = defaultdict(list)
    for clip in manifest["clips"]:
        by_char[clip["character"]].append(clip)

    started = time.perf_counter()
    joins, long_words = [], {}
    for character, clips in sorted(by_char.items()):
        language = clips[0]["language"]
        pieces, truths, t = [np.zeros(int(0.5 * SR), "float32")], [], 0.5
        for i, clip in enumerate(sorted(clips, key=lambda c: c["id"])):
            audio = read(args.fixtures / clip["file"])
            a, b = speech_bounds(audio)
            seg = audio[a:b]
            if i:
                gap = GAPS[i % 2]
                pieces.append(np.zeros(int(gap * SR), "float32"))
                truths.append({"join": t + gap / 2, "left_end": t, "right_start": t + gap, "gap": gap,
                               "left": norm(clip_prev["text"])[-1:], "right": norm(clip["text"])[:1]})
                t += gap
            pieces.append(seg)
            t += len(seg) / SR
            clip_prev = clip
        pieces.append(np.zeros(int(0.5 * SR), "float32"))
        joined = np.concatenate(pieces)
        words = words_of(runner, joined, language)
        long_words[character] = {"language": language, "seconds": round(len(joined) / SR, 2), "words": words}
        for truth in truths:
            left = [w for w in words if (w["start"] + w["end"]) / 2 < truth["join"]]
            right = [w for w in words if (w["start"] + w["end"]) / 2 >= truth["join"]]
            if not left or not right:
                continue
            matched = norm(left[-1]["word"]) == truth["left"] and norm(right[0]["word"]) == truth["right"]
            joins.append({"character": character, "gap": truth["gap"], "matched": matched,
                          "end_error": left[-1]["end"] - truth["left_end"],
                          "start_error": right[0]["start"] - truth["right_start"],
                          "end_error_snapped": snap(joined, left[-1]["end"]) - truth["left_end"],
                          "start_error_snapped": snap(joined, right[0]["start"]) - truth["right_start"],
                          "left_word": left[-1]["word"], "right_word": right[0]["word"]})
        np.save(args.out / f"joined-{character}.npy", joined)
    print(f"long transcriptions: {time.perf_counter() - started:.0f} s", flush=True)

    # Cut and listen again: plain (not batched) transcription of each cut, without VAD or timestamps.
    cuts = []
    for character, info in long_words.items():
        joined = np.load(args.out / f"joined-{character}.npy")
        words = info["words"]
        for i, w in enumerate(words):
            target = norm(w["word"])
            if len(target) != 1:
                continue
            inner = 0 < i < len(words) - 1 and words[i - 1]["end"] > w["start"] - 0.15 and words[i + 1]["start"] < w["end"] + 0.15
            for margin in MARGINS:
                a = max(0, int((w["start"] - margin) * SR))
                b = min(len(joined), int((w["end"] + margin) * SR))
                if b - a < int(0.05 * SR):
                    continue
                cut = np.concatenate([np.zeros(int(0.2 * SR), "float32"), joined[a:b], np.zeros(int(0.2 * SR), "float32")])
                segments, _ = model.transcribe(cut, language=info["language"], beam_size=5, vad_filter=False,
                                               condition_on_previous_text=False, without_timestamps=True)
                heard = norm(" ".join(s.text for s in segments))
                if heard == target:
                    outcome = "clean"
                elif target[0] in heard and len(heard) > 1:
                    outcome = "bleed"
                else:
                    outcome = "lost"
                cuts.append({"character": character, "word": target[0], "margin": margin, "inner": inner,
                             "length": round(w["end"] - w["start"], 3), "p": round(w["p"], 3), "heard": " ".join(heard),
                             "outcome": outcome})
    print(f"cuts: {len(cuts)} in {time.perf_counter() - started:.0f} s total", flush=True)

    summary = {"joins": {}, "cuts": {}, "word_gaps": {}}
    for gap in GAPS:
        for only_matched in (False, True):
            sel = [j for j in joins if j["gap"] == gap and (j["matched"] or not only_matched)]
            key = f"gap {int(gap * 1000)} ms" + (", words matched" if only_matched else ", all")
            summary["joins"][key] = {k: stats([j[k] for j in sel]) for k in
                                     ("end_error", "start_error", "end_error_snapped", "start_error_snapped")}
    for margin in MARGINS:
        for inner in (True, False):
            sel = [c for c in cuts if c["margin"] == margin and c["inner"] == inner]
            if sel:
                counts = {k: round(sum(c["outcome"] == k for c in sel) / len(sel), 3) for k in ("clean", "bleed", "lost")}
                summary["cuts"][f"margin {int(margin * 1000)} ms, {'inside speech' if inner else 'next to a pause'}"] = {"n": len(sel), **counts}
    gaps = [b["start"] - a["end"] for info in long_words.values() for a, b in zip(info["words"], info["words"][1:])]
    lengths = [w["end"] - w["start"] for info in long_words.values() for w in info["words"]]
    summary["word_gaps"] = {"pairs": len(gaps), "touching": round(sum(abs(g) < 0.001 for g in gaps) / len(gaps), 3),
                            "median_word_ms": round(statistics.median(lengths) * 1000)}
    (args.out / "word-times.json").write_text(json.dumps({"summary": summary, "joins": joins, "cuts": cuts,
                                                          "transcripts": long_words}, ensure_ascii=False, indent=1), encoding="utf-8")
    for f in args.out.glob("joined-*.npy"):
        f.unlink()
    print(json.dumps(summary, indent=1, ensure_ascii=False))


if __name__ == "__main__":
    main()
