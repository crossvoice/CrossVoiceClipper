"""Build the Engine's built-in category templates from my accepted definitions.

Source: docs/crossvoice-clipper/reports/s2-category-definitions/builtin-templates.draft.json
(accepted by me, D43, D70, D71). Output, embedded in the Engine:
src/CrossVoiceClipper.Engine/Infrastructure/Categories/builtin-templates.json

Each template carries an explicit version. A Clipper release that changes a built-in
template's categories raises that template's version here (D21, D70): the Engine publishes it
on start, and projects then show that a new version exists. Run from the repository root:

    python -I tools/categories/build_builtin.py
"""

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "docs" / "crossvoice-clipper" / "reports" / "s2-category-definitions" / "builtin-templates.draft.json"
TARGET = ROOT / "src" / "CrossVoiceClipper.Engine" / "Infrastructure" / "Categories" / "builtin-templates.json"

# Version of each built-in template in this Clipper release. 2 (I2): the texts in every language Clipper ships, shown on screen.
VERSIONS = {"game-communication": 2, "squire-boy": 2}

# Spanish and English first, as they were; the others in the source's order (CrossVoice Overlay's).
FIRST = ("es", "en")


def main():
    data = json.loads(SOURCE.read_text(encoding="utf-8"))
    templates = []
    for template in data["templates"]:
        groups = {g["id"]: g["name"] for g in template["groups"]}
        categories = []
        for c in template["categories"]:
            categories.append({
                "id": c["id"],
                "name": c["name"],
                "group": groups[c["group"]] if c["group"] else None,
                "kind": c["type"],
                "soundGroups": c["soundGroups"],
                "texts": {
                    lang: {
                        "definition": c["definition"][lang],
                        "examples": c["examples"][lang],
                        "exclude": c["exclude"][lang],
                    }
                    for lang in FIRST + tuple(l for l in c["definition"] if l not in FIRST)
                },
            })
        templates.append({
            "id": template["id"],
            "name": template["name"],
            "version": VERSIONS[template["id"]],
            "categories": categories,
        })
    out = {"schemaVersion": 1, "templates": templates}
    TARGET.parent.mkdir(parents=True, exist_ok=True)
    TARGET.write_bytes((json.dumps(out, ensure_ascii=False, indent=1) + "\n").encode("utf-8"))
    print(f"{TARGET.relative_to(ROOT)}: " + ", ".join(f"{t['name']} v{t['version']} ({len(t['categories'])})" for t in templates))


if __name__ == "__main__":
    main()
