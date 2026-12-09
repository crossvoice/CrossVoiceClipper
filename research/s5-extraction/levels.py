"""S5 measurement: does a level step before transcription recover much quieter voices? (S4 open item)

S4 saw voices much quieter than the others lost by transcription. Here 24 synthetic dialogues alternate
fixture clips of two characters with pauses of 0.3-0.8 s; one character is 12 or 20 dB quieter. The
16 kHz file goes to transcription (S4's call: batched large-v3-turbo with its VAD) as it is and after an
FFmpeg level step, as preparation could add it to its existing FFmpeg cut:

  none        as it is
  dynaudnorm  FFmpeg's dynamic normalizer (150 ms frames, 15-frame window, gain up to 20x)
  speechnorm  FFmpeg's speech normalizer (expansion up to 12.5x)

Per clip, the share of its words (from the clip transcribed alone) found among the words transcribed in
its span. -> levels.json

Usage (Git Bash, repository root, CLIPPER_MODELS set):
  $P -I research/s5-extraction/levels.py .local/fixtures/s1 .local/evidence/s5-20261119
"""

import json
import random
import re
import subprocess
import sys
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "research" / "s4-voices"))
sys.path.insert(0, str(REPO / "src" / "inference"))

from voices_lib import read_audio, write_json  # noqa: E402

FFMPEG = REPO / ".local" / "live-s3" / "models" / "tools" / "ffmpeg" / "ffmpeg.exe"
SEED = 20261119
SR = 16000
FILTERS = {"none": None, "dynaudnorm": "dynaudnorm=f=150:g=15:m=20", "speechnorm": "speechnorm=e=12.5:r=0.0001:l=1"}


def apply_filter(audio, spec):
    import numpy as np

    if spec is None:
        return audio
    args = [str(FFMPEG), "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-af", spec,
            "-f", "f32le", "-ar", str(SR), "-ac", "1", "-"]
    data = subprocess.run(args, input=audio.astype("float32").tobytes(), capture_output=True, check=True).stdout
    return np.frombuffer(data, dtype="float32").copy()


def words(text):
    return re.findall(r"[a-z0-9а-яё']+", text.lower())


def main():
    import numpy as np

    import clipper_inference

    fixtures, evidence = Path(sys.argv[1]), Path(sys.argv[2])
    rng = random.Random(SEED)
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    texts = json.loads((evidence / "classify" / "cache" / "clip-transcripts.json").read_text(encoding="utf-8"))
    by_character = defaultdict(list)
    for clip in manifest["clips"]:
        if clip["language"] == "en" and len(words(texts[clip["id"]]["text"])) >= 3:
            by_character[clip["character"]].append(clip)
    characters = sorted(c for c in by_character if len(by_character[c]) >= 12)
    dialogues = []
    for n in range(24):
        loud, quiet = rng.sample(characters, 2)
        drop = 12 if n % 2 == 0 else 20
        a, b = rng.sample(by_character[loud], 6), rng.sample(by_character[quiet], 6)
        pieces, spans, t = [], [], 0.0
        for i in range(12):
            clip = (a if i % 2 == 0 else b)[i // 2]
            audio = read_audio(fixtures / clip["file"])
            if i % 2 == 1:
                audio = audio * 10 ** (-drop / 20)
            gap = np.zeros(int(rng.uniform(0.3, 0.8) * SR), dtype="float32")
            spans.append({"start": t, "end": t + len(audio) / SR, "quiet": i % 2 == 1,
                          "reference": words(texts[clip["id"]]["text"])})
            pieces += [audio, gap]
            t += (len(audio) + len(gap)) / SR
        dialogues.append({"drop": drop, "audio": np.concatenate(pieces), "spans": spans})
    _, runner = clipper_inference.load_transcription()
    result = {}
    for name, spec in FILTERS.items():
        recall = defaultdict(list)
        for d in dialogues:
            audio = apply_filter(d["audio"], spec)
            segments, _ = runner.transcribe(audio, language="en", task="transcribe", batch_size=8, beam_size=5,
                                            word_timestamps=True, vad_filter=True, condition_on_previous_text=False)
            heard = [(w.start, w.end, w.word) for s in segments for w in (s.words or [])]
            for span in d["spans"]:
                found = words(" ".join(w for s, e, w in heard if e > span["start"] - 0.2 and s < span["end"] + 0.2))
                ref = span["reference"]
                pool = list(found)
                hit = 0
                for w in ref:
                    if w in pool:
                        pool.remove(w)
                        hit += 1
                key = ("quiet" if span["quiet"] else "loud") + f"_{d['drop']}dB"
                recall[key].append(hit / len(ref))
        result[name] = {k: {"clips": len(v), "word_recall": round(float(np.mean(v)), 3),
                            "clips_lost": sum(x < 0.2 for x in v)} for k, v in sorted(recall.items())}
        print(name, json.dumps(result[name]))
    write_json(evidence / "levels.json", {"filters": FILTERS, "characters": characters, "result": result})


if __name__ == "__main__":
    main()
