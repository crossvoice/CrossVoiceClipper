"""Render REVIEW.md from builtin-templates.draft.json for my review (D43).

Run from this folder: python -I render_review.py
The JSON is the source; REVIEW.md is generated and never edited by hand.
"""

import json
from pathlib import Path

HERE = Path(__file__).parent
DATA = json.loads((HERE / "builtin-templates.draft.json").read_text(encoding="utf-8"))

TYPE = {"speech": "phrase", "sound": "special sound", "speechOrSound": "phrase or special sound"}
SOUND = {"laughter": "laughter", "screams": "screams", "cryingWhimpering": "crying and whimpering",
         "sighsEffort": "sighs and effort sounds"}


def kind(c):
    text = TYPE[c["type"]]
    if c["soundGroups"]:
        text += " (" + ", ".join(SOUND[g] for g in c["soundGroups"]) + ")"
    return text


def block(c):
    ex_es = " · ".join(f"«{e}»" for e in c["examples"]["es"])
    ex_en = " · ".join(f"“{e}”" for e in c["examples"]["en"])
    lines = [
        f"#### {c['name']} · {kind(c)}",
        "",
        f"- **ES:** {c['definition']['es']}",
        f"  - *Ejemplos:* {ex_es}",
        f"  - *No incluye:* {c['exclude']['es']}",
        f"- **EN:** {c['definition']['en']}",
        f"  - *Examples:* {ex_en}",
        f"  - *Not included:* {c['exclude']['en']}",
        f"- *Basis:* `{c['basis']}`",
    ]
    if c.get("notes"):
        lines.append(f"- **Open point:** {c['notes']}")
    return "\n".join(lines) + "\n"


out = [
    "# Built-in template definitions (D43, D70, D71)",
    "",
    "Generated from [builtin-templates.draft.json](builtin-templates.draft.json) by `render_review.py`;",
    "edit the JSON, never this file. Drafted on 2026-11-18 from the prototype's 50 category",
    "suggestions and the definitions I used in the prototype's Collinfurze project.",
    "",
    "- Category names are export identifiers and are not translated (D26, D28).",
    "- Each definition, its three examples and its exclusion exist in Spanish and English; the",
    "  interface shows its own language (D10).",
    "- Types follow D35: phrase, special sound, or phrase or special sound, with the sound groups",
    "  laughter, screams, crying and whimpering, and sighs and effort sounds.",
    "- No built-in category uses the sighs and effort group.",
    "- Exclusions describe what does not belong without naming other categories, since a project",
    "  can switch categories off and a copy can rename or remove them.",
    "- The suggestions' search aliases are not carried over: S2 has no suggestion search.",
    "- The Squire Boy group «Independent» stands for the Profile's independent slot (D28).",
    "",
    "**State:** settled (D43, D70), with the preferred option on every open",
    "point; the sound categories `cry`, `scream`, `effort`, `Scream` and `Effort` were added by",
    "D71. `tools/categories/build_builtin.py` turns the JSON into the Engine's built-in templates.",
    "",
]
notes = [f"- **{t['name']} · {c['name']}:** {c['notes']}" for t in DATA["templates"] for c in t["categories"] if c.get("notes")]
if notes:
    out += ["## Open points", ""] + notes + [""]
for t in DATA["templates"]:
    out.append(f"## {t['name']} · {len(t['categories'])} categories")
    out.append("")
    groups = {g["id"]: g["name"] for g in t["groups"]}
    current = None
    for c in t["categories"]:
        if c["group"] != current and c["group"] is not None:
            current = c["group"]
            out.append(f"### {groups[current]}")
            out.append("")
        out.append(block(c))
(HERE / "REVIEW.md").write_text("\n".join(out), encoding="utf-8")
print("REVIEW.md written")
