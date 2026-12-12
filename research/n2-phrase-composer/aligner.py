"""N2 measurement (D216): does a forced aligner place word edges where faster-whisper does not?

Research, not product code. Same material and method as `word_times.py` (the S1 fixture clips joined per character, alternately
touching and 300 ms apart, so each join is a word boundary known to the sample), transcribed with Clipper's own settings; then each
Whisper segment's words are aligned again to its audio with torchaudio's MMS forced aligner (`torchaudio.pipelines.MMS_FA`, CTC,
multilingual on romanized text, with its «star» token at both ends for the context's audio; the weights, about 1.2 GB, download once into torch's cache), and at each join the aligner's end of the
word before and start of the word after are compared with the join, beside Whisper's own times. Results in `<out>/aligner.json`.
"""

import argparse
import json
import time
from collections import defaultdict
from pathlib import Path

import sys

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import word_times as wt  # noqa: E402

CYRILLIC = dict(zip("абвгдеёжзийклмнопрстуфхцчшщъыьэюя",
                    ["a", "b", "v", "g", "d", "e", "e", "zh", "z", "i", "i", "k", "l", "m", "n", "o", "p", "r", "s", "t", "u", "f", "kh",
                     "ts", "ch", "sh", "shch", "", "y", "", "e", "iu", "ia"]))


def romanize(word):
    """A word as MMS_FA's dictionary takes it: lowercase a–z and the apostrophe (Cyrillic transliterated)."""
    out = []
    for c in word.lower().replace("’", "'"):
        c = CYRILLIC.get(c, c)
        out.append("".join(ch for ch in c if "a" <= ch <= "z" or ch == "'"))
    return "".join(out)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("fixtures", type=Path)
    ap.add_argument("out", type=Path)
    ap.add_argument("--model", choices=["mms", "en"], default="mms", help="MMS_FA (multilingual) or WAV2VEC2_ASR_BASE_960H (English only, as WhisperX)")
    args = ap.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)

    import torch
    import torchaudio
    import clipper_inference

    device = "cuda" if torch.cuda.is_available() else "cpu"
    if args.model == "mms":
        bundle = torchaudio.pipelines.MMS_FA
        aligner_model = bundle.get_model(with_star=True).to(device).eval()
        tokenizer, aligner = bundle.get_tokenizer(), bundle.get_aligner()
    else:
        bundle = torchaudio.pipelines.WAV2VEC2_ASR_BASE_960H
        aligner_model = bundle.get_model().to(device).eval()
        labels = bundle.get_labels()
        index = {c: i for i, c in enumerate(labels)}

        def align_en(emission, words):
            """Each word's (start, end) frames with the English CTC model: letters joined by «|», blank 0."""
            targets = []
            for k, w in enumerate(words):
                if k:
                    targets.append(index["|"])
                targets.extend(index[c] for c in w.upper() if c in index and c != "|")
            log = torch.log_softmax(emission, dim=-1)
            path, _ = torchaudio.functional.forced_align(log, torch.tensor([targets], device=log.device), blank=0)
            path = path[0].tolist()
            # Walk the path: frames emitting a target token, mapped back to the token index in order.
            spans, t_index, prev = [], -1, 0
            frames_of = defaultdict(list)
            for f, tok in enumerate(path):
                if tok != 0 and (tok != prev or prev == 0):
                    t_index += 1
                if tok != 0:
                    frames_of[t_index].append(f)
                prev = tok
            # Token positions of each word.
            pos, out = 0, []
            for k, w in enumerate(words):
                if k:
                    pos += 1
                n = sum(1 for c in w.upper() if c in index and c != "|")
                fr = [f for i in range(pos, pos + n) for f in frames_of.get(i, [])]
                out.append((min(fr), max(fr) + 1) if fr else None)
                pos += n
            return out
    _, runner = clipper_inference.load_transcription()

    manifest = json.loads((args.fixtures / "manifest.json").read_text(encoding="utf-8"))
    by_char = defaultdict(list)
    for clip in manifest["clips"]:
        by_char[clip["character"]].append(clip)

    started = time.perf_counter()
    joins = []
    transcripts = {}
    align_seconds = 0.0
    for character, clips in sorted(by_char.items()):
        language = clips[0]["language"]
        pieces, truths, t = [np.zeros(int(0.5 * wt.SR), "float32")], [], 0.5
        prev = None
        for i, clip in enumerate(sorted(clips, key=lambda c: c["id"])):
            audio = wt.read(args.fixtures / clip["file"])
            a, b = wt.speech_bounds(audio)
            seg = audio[a:b]
            if i:
                gap = wt.GAPS[i % 2]
                pieces.append(np.zeros(int(gap * wt.SR), "float32"))
                truths.append({"join": t + gap / 2, "left_end": t, "right_start": t + gap, "gap": gap,
                               "left": wt.norm(prev["text"])[-1:], "right": wt.norm(clip["text"])[:1]})
                t += gap
            pieces.append(seg)
            t += len(seg) / wt.SR
            prev = clip
        pieces.append(np.zeros(int(0.5 * wt.SR), "float32"))
        joined = np.concatenate(pieces)

        segments, _ = runner.transcribe(joined, language=language, task="transcribe", batch_size=8, beam_size=5,
                                        word_timestamps=True, vad_filter=True, condition_on_previous_text=False)
        words = []
        for s in segments:
            ws = [w for w in (s.words or []) if w.word.strip()]
            if not ws:
                continue
            # The phrase's audio with a little context, as Clipper would align one phrase.
            a = max(0.0, ws[0].start - 0.3)
            b = min(len(joined) / wt.SR, ws[-1].end + 0.3)
            chunk = torch.from_numpy(joined[int(a * wt.SR):int(b * wt.SR)]).unsqueeze(0).to(device)
            romanized = [romanize(w.word) for w in ws]
            keep = [k for k, r in enumerate(romanized) if r]
            aligned = {}
            if keep:
                t0 = time.perf_counter()
                with torch.inference_mode():
                    emission, _ = aligner_model(chunk)
                    if args.model == "mms":
                        # «*» at both ends takes the context's audio, so the first and last words are not stretched over it.
                        spans = aligner(emission[0], tokenizer(["*"] + [romanized[k] for k in keep] + ["*"]))[1:-1]
                        frames = [(sp[0].start, sp[-1].end) for sp in spans]
                    else:
                        frames = align_en(emission, [romanized[k] for k in keep])
                align_seconds += time.perf_counter() - t0
                ratio = chunk.size(1) / emission.size(1) / wt.SR
                for k, fr in zip(keep, frames):
                    if fr is not None:
                        aligned[k] = (a + fr[0] * ratio, a + fr[1] * ratio)
            for k, w in enumerate(ws):
                al = aligned.get(k)
                words.append({"word": w.word, "start": float(w.start), "end": float(w.end),
                              "astart": al[0] if al else None, "aend": al[1] if al else None})

        for truth in truths:
            left = [w for w in words if (w["start"] + w["end"]) / 2 < truth["join"]]
            right = [w for w in words if (w["start"] + w["end"]) / 2 >= truth["join"]]
            if not left or not right or left[-1]["aend"] is None or right[0]["astart"] is None:
                continue
            matched = wt.norm(left[-1]["word"]) == truth["left"] and wt.norm(right[0]["word"]) == truth["right"]
            joins.append({"character": character, "gap": truth["gap"], "matched": matched,
                          "whisper_end_error": left[-1]["end"] - truth["left_end"],
                          "whisper_start_error": right[0]["start"] - truth["right_start"],
                          "aligner_end_error": left[-1]["aend"] - truth["left_end"],
                          "aligner_start_error": right[0]["astart"] - truth["right_start"],
                          "left_word": left[-1]["word"], "right_word": right[0]["word"]})
        transcripts[character] = {"truths": truths, "words": words}
        print(f"{character}: {len(truths)} joins, {len(words)} words", flush=True)

    summary = {"aligner_seconds": round(align_seconds, 1), "total_seconds": round(time.perf_counter() - started), "joins": {}}
    for gap in wt.GAPS:
        for only_matched in (False, True):
            sel = [j for j in joins if j["gap"] == gap and (j["matched"] or not only_matched)]
            key = f"gap {int(gap * 1000)} ms" + (", words matched" if only_matched else ", all")
            summary["joins"][key] = {k: wt.stats([j[k] for j in sel]) for k in
                                     ("whisper_end_error", "whisper_start_error", "aligner_end_error", "aligner_start_error")}
    (args.out / "aligner.json").write_text(json.dumps({"summary": summary, "joins": joins, "transcripts": transcripts}, ensure_ascii=False, indent=1), encoding="utf-8")
    print(json.dumps(summary, indent=1, ensure_ascii=False))


if __name__ == "__main__":
    main()
