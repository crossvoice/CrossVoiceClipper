"""S5 measurement: attributing a special sound to a character by its voice fingerprint (D96).

S4 recognizes a phrase by the ECAPA fingerprint: the character whose reference centroid it resembles
most, when that cosine reaches the character's minimum (Normal 0.35) and leads the next character by
the margin (0.10). This measures whether the same rule holds for wordless sounds.

  ASVP-ESD  actors with at least 10 speech clips and 8 clips of the target sounds (laugh, cry, scream,
            sigh, groan-pain): 6 speech clips per actor make its references; its sounds and 5 other
            speech clips are attributed. Candidates: the true actor plus 3 others drawn at random
            (a project-sized cast), and all actors at once.
  Tarkov    my two voice-line videos, one boss each: every transcribed utterance makes that
            boss's references; the windows I heard as a special sound are attributed among
            the two bosses and the six fixture characters (Mando, Neenoh, Rexnor, Scav_3, Squire_boy,
            Trump).

-> attribute.json

Usage (Git Bash, repository root, CLIPPER_MODELS set):
  $P -I research/s5-extraction/attribute.py .local/fixtures/s1 .local/evidence/s5-20261119
"""

import json
import random
import sys
from collections import defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "research" / "s4-voices"))
sys.path.insert(0, str(REPO / "src" / "inference"))
sys.path.insert(0, str(HERE))

from sounds import asvp_class  # noqa: E402
from sounds_context import read_16k  # noqa: E402
from voices_lib import Encoder, utterances, write_json  # noqa: E402

ASVP = REPO / ".local" / "datasets" / "asvp-esd-v2" / "extracted" / "ASVP-ESD-Update" / "Audio"
TARKOV = REPO / ".local" / "datasets" / "my-tarkov-voicelines"
TARGETS = {"laugh", "cry", "scream", "sigh", "groan-pain"}
MINIMUM, MARGIN = 0.35, 0.10
SEED = 20261119
SR = 16000


def decide(vector, centroids, names):
    import numpy as np

    sims = np.array([float(vector @ centroids[n]) for n in names])
    order = np.argsort(sims)[::-1]
    best, second = float(sims[order[0]]), (float(sims[order[1]]) if len(order) > 1 else -1.0)
    recognized = bool(best >= MINIMUM and best - second >= MARGIN)
    return names[order[0]], recognized, float(best), float(best - second)


def tally(rows):
    n = len(rows)
    if not n:
        return {"n": 0}
    return {"n": n,
            "top1_correct": round(sum(r["top1"] == r["truth"] for r in rows) / n, 3),
            "recognized_correct": round(sum(r["recognized"] and r["top1"] == r["truth"] for r in rows) / n, 3),
            "recognized_wrong": round(sum(r["recognized"] and r["top1"] != r["truth"] for r in rows) / n, 3),
            "not_recognized": round(sum(not r["recognized"] for r in rows) / n, 3),
            "median_best": round(sorted(r["best"] for r in rows)[n // 2], 3)}


def centroid(vectors):
    import numpy as np

    c = np.mean(np.stack(vectors), axis=0)
    return c / max(float(np.linalg.norm(c)), 1e-8)


def asvp(encoder, rng):
    speech, sounds = defaultdict(list), defaultdict(list)
    for path in sorted(ASVP.glob("*/*.wav")):
        f = path.stem.split("-")
        if len(f) < 9 or "66" in f[8:]:
            continue
        if f[1] == "01":
            speech[f[5]].append(path)
        elif f[1] == "02" and asvp_class(f) in TARGETS:
            sounds[f[5]].append((path, asvp_class(f)))
    actors = sorted(a for a in speech if len(speech[a]) >= 10 and len(sounds[a]) >= 8)
    centroids, tests = {}, []
    for actor in actors:
        files = speech[actor][:]
        rng.shuffle(files)
        refs = [v for v in (encoder.encode(read_16k(p)[:10 * SR]) for p in files[:6]) if v is not None]
        if len(refs) < 3:
            continue
        centroids[actor] = centroid(refs)
        for p in files[6:11]:
            v = encoder.encode(read_16k(p)[:10 * SR])
            if v is not None:
                tests.append({"truth": actor, "kind": "speech", "vector": v})
        picked = sounds[actor][:]
        rng.shuffle(picked)
        for p, kind in picked[:10]:
            v = encoder.encode(read_16k(p)[:10 * SR])
            if v is not None:
                tests.append({"truth": actor, "kind": kind, "vector": v})
    names = sorted(centroids)
    results = {"actors": len(names), "by_kind": {}}
    for scope in ("cast_of_4", "all_actors"):
        rows = defaultdict(list)
        for t in tests:
            if t["truth"] not in centroids:
                continue
            cast = [t["truth"]] + rng.sample([n for n in names if n != t["truth"]], 3) if scope == "cast_of_4" else names
            top1, recognized, best, lead = decide(t["vector"], centroids, cast)
            row = {"truth": t["truth"], "top1": top1, "recognized": recognized, "best": best, "lead": lead}
            rows[t["kind"]].append(row)
            if t["kind"] != "speech":
                rows["all_sounds"].append(row)
        results["by_kind"][scope] = {k: tally(v) for k, v in sorted(rows.items())}
    return results


def tarkov(encoder, fixtures, evidence):
    import numpy as np

    check = evidence / "my-check"
    data = json.loads((check / "candidates.json").read_text(encoding="utf-8"))
    items = json.loads((check / "page" / "items.json").read_text(encoding="utf-8"))
    answers = json.loads((check / "page" / "answers.json").read_text(encoding="utf-8"))
    heard = [i for i in items if answers.get(str(i["n"])) in ("laughter", "screams", "cryingWhimpering", "sighsEffort")]
    bosses = {"IpKEf8Mwp04": "BigPipe", "WiWP7_FyfCs": "Birdeye"}
    centroids, audio = {}, {}
    for file, boss in bosses.items():
        audio[file] = read_16k(TARKOV / f"{file}-16k.wav")
        words = [{"word": w["word"], "start": w["start"], "end": w["end"]} for w in data["transcripts"][f"{file}-16k"]]
        test_spans = [(i["start"] - 0.3, i["start"] + 2.3) for i in heard if i["file"] == file]
        refs = []
        for group in utterances(words):
            start, end = group[0]["start"], group[-1]["end"]
            if end - start < 0.4 or any(a < end and b > start for a, b in test_spans):
                continue
            v, unstable = encoder.embed_utterance(audio[file], start, end)
            if v is not None and not unstable:
                refs.append(v)
        centroids[boss] = centroid(refs)
        print(f"{boss}: {len(refs)} reference utterances")
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    by_character = defaultdict(list)
    for clip in manifest["clips"]:
        v = encoder.encode(read_16k(fixtures / clip["file"]))
        if v is not None:
            by_character[clip["character"]].append(v)
    for character, vectors in by_character.items():
        centroids[character] = centroid(vectors)
    names = sorted(centroids)
    rows = []
    for i in heard:
        clip = audio[i["file"]][int(max(0, i["start"] - 0.3) * SR):int((i["start"] + 2.3) * SR)]
        v = encoder.encode(clip)
        if v is None:
            continue
        top1, recognized, best, lead = decide(v, centroids, names)
        rows.append({"n": i["n"], "truth": bosses[i["file"]], "answer": answers[str(i["n"])],
                     "wordless": not i["words"], "top1": top1, "recognized": recognized,
                     "best": round(best, 3), "lead": round(lead, 3)})
    two = []
    for r in rows:
        i = next(x for x in heard if x["n"] == r["n"])
        clip = audio[i["file"]][int(max(0, i["start"] - 0.3) * SR):int((i["start"] + 2.3) * SR)]
        v = encoder.encode(clip)
        top1, recognized, best, lead = decide(v, centroids, ["BigPipe", "Birdeye"])
        two.append({"truth": r["truth"], "top1": top1, "recognized": recognized, "best": best, "lead": lead})
    boss_similarity = float(centroids["BigPipe"] @ centroids["Birdeye"])
    return {"characters": names, "boss_centroid_cosine": round(boss_similarity, 3),
            "eight_characters": tally(rows), "two_bosses": tally(two), "items": rows}


def main():
    import clipper_inference

    fixtures, evidence = Path(sys.argv[1]), Path(sys.argv[2])
    rng = random.Random(SEED)
    encoder = Encoder(clipper_inference.load_voices())
    result = {"rule": {"minimum": MINIMUM, "margin": MARGIN},
              "tarkov": tarkov(encoder, fixtures, evidence), "asvp": asvp(encoder, rng)}
    write_json(evidence / "attribute.json", result)
    print(json.dumps({"tarkov_eight": result["tarkov"]["eight_characters"],
                      "tarkov_two": result["tarkov"]["two_bosses"],
                      "boss_cosine": result["tarkov"]["boss_centroid_cosine"],
                      "asvp": result["asvp"]}, indent=1))


if __name__ == "__main__":
    main()
