"""S5 measurement helper: which AudioSet labels should score each sound group, judged by my
answers on the Tarkov windows (my_check.py). AST scores every window again with all labels, and each
candidate mapping names a group per window; it is compared with what I heard.

Usage (Git Bash, repository root, CLIPPER_MODELS set):
  $P -I research/s5-extraction/group_mapping.py .local/evidence/s5-20261119/my-check
"""

import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "research" / "s4-voices"))
sys.path.insert(0, str(REPO / "src" / "inference"))
sys.path.insert(0, str(HERE))

from sounds_context import read_16k  # noqa: E402
from voices_lib import write_json  # noqa: E402

TARKOV = REPO / ".local" / "datasets" / "my-tarkov-voicelines"
LAUGH = ["Laughter", "Baby laughter", "Giggle", "Snicker", "Belly laugh", "Chuckle, chortle"]
SCREAM = ["Screaming", "Battle cry"]
CRY = ["Crying, sobbing", "Baby cry, infant cry", "Whimper", "Wail, moan"]
MAPPINGS = {
    "M0 groan in effort": {"laughter": LAUGH, "screams": SCREAM, "cryingWhimpering": CRY,
                           "sighsEffort": ["Sigh", "Groan", "Grunt"]},
    "M1 groan in crying": {"laughter": LAUGH, "screams": SCREAM, "cryingWhimpering": CRY + ["Groan"],
                           "sighsEffort": ["Sigh", "Grunt"]},
    "M2 groan and throat clearing in crying": {"laughter": LAUGH, "screams": SCREAM,
                                               "cryingWhimpering": CRY + ["Groan", "Throat clearing"],
                                               "sighsEffort": ["Sigh", "Grunt"]},
}


def main():
    import torch

    import clipper_inference

    check = Path(sys.argv[1])
    items = json.loads((check / "page" / "items.json").read_text(encoding="utf-8"))
    answers = json.loads((check / "page" / "answers.json").read_text(encoding="utf-8"))
    processor, ast = clipper_inference.load_sounds()
    index = {name: int(i) for i, name in ast.config.id2label.items()}
    audio = {}
    rows = []
    for item in items:
        answer = answers.get(str(item["n"]))
        if answer in (None, "unsure"):
            continue
        if item["file"] not in audio:
            audio[item["file"]] = read_16k(TARKOV / f"{item['file']}-16k.wav")
        clip = audio[item["file"]][int(item["start"] * 16000):int((item["start"] + 2) * 16000)]
        inputs = processor([clip], sampling_rate=16000, return_tensors="pt")
        with torch.inference_mode():
            raw = ast(**inputs.to("cuda")).logits.sigmoid()[0].cpu().numpy()
        rows.append({"n": item["n"], "answer": answer, "wordless": not item["words"],
                     "labels": {name: float(raw[i]) for name, i in index.items()}})
    report = {}
    for name, mapping in MAPPINGS.items():
        special = [r for r in rows if r["answer"] != "none"]
        right, flagged_none, details = 0, 0, []
        for r in special:
            scores = {g: max(r["labels"][l] for l in labels) for g, labels in mapping.items()}
            group = max(scores, key=scores.get)
            right += group == r["answer"]
            details.append([r["n"], r["answer"], group, round(scores[group], 3)])
        for r in rows:
            if r["answer"] == "none" and r["wordless"]:
                scores = {g: max(r["labels"][l] for l in labels) for g, labels in mapping.items()}
                flagged_none += max(scores.values()) >= 0.15
        report[name] = {"special_heard": len(special), "group_right": right,
                        "wordless_none_flagged_at_0.15": flagged_none, "details": details}
        print(f"{name}: group right {right}/{len(special)}, wordless 'none' windows flagged {flagged_none}")
    write_json(check / "group-mapping.json", report)


if __name__ == "__main__":
    main()
