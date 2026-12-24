"""I1 (D287): the catalogs of the languages a language model translates, as CrossVoice Overlay keeps its own.

The English catalog (Strings.resx) and the Spanish one (Strings.es.resx) are written by hand and are the source. Every other language's catalog
(Strings.<code>.resx) is made from them, with a record per entry in translation-state.json beside the catalogs: the hash of its source (the
English and the Spanish together, so a change to either makes the translation stale), the hash of the translation itself (so a later hand edit is
noticed), its status and how it was checked. Statuses are Overlay's: needs-review, ai-reviewed (written and checked for meaning by a language
model), context-reviewed (a second, separate read of warnings, deletions, limits, permissions and privacy texts), native-reviewed (only with a
name and a date; no tool ever raises a status by itself).

    python -I tools/localization/catalog.py contexts                       # where each key shows, from the sources (contexts.json)
    python -I tools/localization/catalog.py export-work --language de --out <new dir> [--size 300] [--prefix Settings.]
    python -I tools/localization/catalog.py apply --input <response.json>
    python -I tools/localization/catalog.py validate [--release] [--out <report.json>]

A response is {"language": "de", "entries": {"<key>": {"text": "…", "sourceHash": "…", "status": "ai-reviewed", "check": "…"}}}. It is
checked whole before anything is written: the source hash must be the current one, and the text must keep the English's placeholders, the
protected words and the language's script. Unchanged entries are never written again. validate lists, per language, the missing, stale,
unrecorded, edited and unchecked entries; with --release any of them fails, so a release never ships a language as complete with one.
The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import sys
from pathlib import Path
from xml.etree import ElementTree
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"
STATE = CATALOGS / "translation-state.json"
CONTEXTS = CATALOGS / "contexts.json"
GLOSSARY = Path(__file__).resolve().parent / "glossary.json"
STATUSES = ("needs-review", "ai-reviewed", "context-reviewed", "native-reviewed")
FORMS = (".Zero", ".One", ".Two", ".Few", ".Many", ".Other")
PROTECTED = ("CrossVoice", "Clipper", "Overlay", ".cvo", "GitHub", "YouTube", "Twitch", "NVIDIA", "GB", "MB")
PLACEHOLDER = re.compile(r"\{[A-Za-z]+\}")

# The roster's plural forms, as Languages.Roster in the Engine (CLDR, as Overlay's languages.json).
PLURALS = {
    "en": "one,other", "es": "one,many,other", "fr": "one,many,other", "de": "one,other", "it": "one,many,other", "pt-BR": "one,many,other",
    "pt-PT": "one,many,other", "nl": "one,other", "pl": "one,few,many,other", "cs": "one,few,other", "sk": "one,few,other", "hu": "one,other",
    "ro": "one,few,other", "sv": "one,other", "da": "one,other", "nb-NO": "one,other", "fi": "one,other", "el": "one,other",
    "uk": "one,few,many,other", "ja": "other", "ko": "other", "zh-Hans": "other", "zh-Hant": "other", "hi": "one,other", "th": "other",
    "vi": "other", "id": "other", "tr": "one,other", "ar": "zero,one,two,few,many,other", "ru": "one,few,many,other",
}
NAMES = {"de": "German", "fr": "French", "it": "Italian", "pt-BR": "Portuguese (Brazil)", "pt-PT": "Portuguese (Portugal)", "nl": "Dutch",
         "pl": "Polish", "cs": "Czech", "sk": "Slovak", "hu": "Hungarian", "ro": "Romanian", "sv": "Swedish", "da": "Danish", "nb-NO": "Norwegian Bokmål",
         "fi": "Finnish", "el": "Greek", "uk": "Ukrainian", "ja": "Japanese", "ko": "Korean", "zh-Hans": "Chinese (Simplified)",
         "zh-Hant": "Chinese (Traditional)", "hi": "Hindi", "th": "Thai", "vi": "Vietnamese", "id": "Indonesian", "tr": "Turkish", "ar": "Arabic", "ru": "Russian"}


def read(path: Path) -> dict[str, str]:
    """A catalog's entries in its order."""
    root = ElementTree.parse(path).getroot()
    return {d.get("name"): (d.findtext("value") or "") for d in root.findall("data")}


def sha(text: str) -> str:
    return hashlib.sha256(text.encode("utf-8")).hexdigest()


def families(english: dict[str, str]) -> set[str]:
    return {k[: -len(".Other")] for k in english if k.endswith(".Other") and k[: -len(".Other")] + ".One" in english}


def source_of(key: str, english: dict[str, str], spanish: dict[str, str], fams: set[str]) -> tuple[str, str] | None:
    """The English and Spanish a key is translated from: its own, or for a plural form English lacks (.Few, .Many…) the family's .Other."""
    if key in english:
        return english[key], spanish.get(key, "")
    for form in FORMS:
        if key.endswith(form) and key[: -len(form)] in fams:
            family = key[: -len(form)]
            return english[family + ".Other"], spanish.get(family + ".Other", "")
    return None


def source_hash(en: str, es: str) -> str:
    return sha(en + "\u0000" + es)


def wanted_keys(language: str, english: dict[str, str]) -> list[str]:
    """Every key a language's catalog needs: the English keys, with each plural family's forms as the language has them."""
    fams = families(english)
    forms = ["." + f.capitalize() for f in PLURALS[language].split(",")]
    keys: list[str] = []
    for key in english:
        family = next((key[: -len(f)] for f in FORMS if key.endswith(f) and key[: -len(f)] in fams), None)
        if family is None:
            keys.append(key)
        elif key.endswith(".Other"):
            # The family once, where its .Other is: one form per CLDR form of the language (Japanese has only .Other, Polish four).
            keys.extend(family + f for f in forms if family + f not in keys)
    return keys


def script_ok(text: str, language: str) -> str | None:
    def latin(c: str) -> bool:
        return ord(c) <= 0x024F or 0x1E00 <= ord(c) <= 0x1EFF
    ranges = {
        "el": [(0x0370, 0x03FF), (0x1F00, 0x1FFF)], "ru": [(0x0400, 0x04FF)], "uk": [(0x0400, 0x04FF)],
        # 々 and 〆 (U+3005, U+3006) are letters of Japanese and Chinese too.
        "ja": [(0x3005, 0x3007), (0x3040, 0x30FF), (0x3400, 0x4DBF), (0x4E00, 0x9FFF), (0xFF00, 0xFFEF)],
        "zh-Hans": [(0x3005, 0x3007), (0x3400, 0x4DBF), (0x4E00, 0x9FFF), (0xFF00, 0xFFEF)], "zh-Hant": [(0x3005, 0x3007), (0x3400, 0x4DBF), (0x4E00, 0x9FFF), (0xFF00, 0xFFEF)],
        "ko": [(0xAC00, 0xD7AF), (0x1100, 0x11FF), (0x3130, 0x318F)], "hi": [(0x0900, 0x097F)], "th": [(0x0E00, 0x0E7F)],
        "ar": [(0x0600, 0x06FF), (0x0750, 0x077F), (0xFB50, 0xFDFF), (0xFE70, 0xFEFF)],
    }.get(language, [])
    for c in text:
        if c.isalpha() and not latin(c) and not any(a <= ord(c) <= b for a, b in ranges):
            return c
    return None


def problems_of(key: str, text: str, en: str, language: str) -> list[str]:
    found = []
    if not text.strip():
        found.append("empty")
    # A singular form may write {count} where the English writes «1»: French's, Brazilian Portuguese's and Hindi's «one» also takes 0, and
    # Russian's and Ukrainian's 21, 31…, so a literal «1» would be wrong there.
    extra = {"{count}"} if key.endswith(".One") else set()
    if not set(PLACEHOLDER.findall(en)) <= set(PLACEHOLDER.findall(text)) <= set(PLACEHOLDER.findall(en)) | extra:
        found.append(f"placeholders {sorted(set(PLACEHOLDER.findall(en)))} became {sorted(set(PLACEHOLDER.findall(text)))}")
    for word in PROTECTED:
        if word in en and word not in text:
            found.append(f"«{word}» changed")
    if (other := script_ok(text, language)) is not None:
        found.append(f"«{other}» is not of the language's script")
    if "\ufffd" in text:
        found.append("a replacement character: damaged encoding")
    return found


def load_state() -> dict:
    """The record of every entry, by language and key: {"sourceHash", "translationHash", "status", "by", "check"[, "readBy"]}. In the file, what
    entries have in common (all but the two hashes) is written once, in «checks», and each entry names it by its place there (D309)."""
    if not STATE.exists():
        return {}
    data = json.loads(STATE.read_text(encoding="utf-8"))
    checks = data["checks"]
    return {language: {key: {"sourceHash": source, "translationHash": translation, **checks[place]} for key, (source, translation, place) in entries.items()}
            for language, entries in data["languages"].items()}


def save_state(state: dict) -> None:
    # A check keeps its place for good, so a change of a few entries changes a few lines.
    checks = json.loads(STATE.read_text(encoding="utf-8"))["checks"] if STATE.exists() else []
    places = {json.dumps(c, sort_keys=True): i for i, c in enumerate(checks)}
    languages = []
    for language, entries in sorted(state.items()):
        lines = []
        for key, record in sorted(entries.items()):
            check = {k: v for k, v in record.items() if k not in ("sourceHash", "translationHash")}
            place = places.setdefault(json.dumps(check, sort_keys=True), len(checks))
            if place == len(checks):
                checks.append(check)
            lines.append(f'  {json.dumps(key)}: {json.dumps([record["sourceHash"], record["translationHash"], place])}')
        languages.append(f" {json.dumps(language)}: {{\n" + ",\n".join(lines) + "\n }")
    shared = ",\n".join("  " + json.dumps(c, ensure_ascii=False) for c in checks)
    STATE.write_text('{\n "checks": [\n' + shared + '\n ],\n "languages": {\n' + ",\n".join(languages) + "\n }\n}\n", encoding="utf-8", newline="\n")


def write_catalog(language: str, entries: dict[str, str], english: dict[str, str]) -> None:
    """Strings.<code>.resx in the English catalog's order, one line per entry, as the other two are written."""
    order = {k: i for i, k in enumerate(wanted_keys(language, english))}
    header = (CATALOGS / "Strings.es.resx").read_text(encoding="utf-8")
    head = header[: header.index("  <!--")]
    lines = [head.rstrip("\n"),
             f"  <!-- {NAMES.get(language, language)} catalog, translated by a language model from Strings.resx and Strings.es.resx with "
             f"tools/localization/catalog.py; each entry's record and check are in translation-state.json (D287). -->"]
    for key in sorted(entries, key=lambda k: order.get(k, len(order))):
        lines.append(f'  <data name="{escape(key, {chr(34): "&quot;"})}" xml:space="preserve"><value>{escape(entries[key])}</value></data>')
    lines.append("</root>")
    (CATALOGS / f"Strings.{language}.resx").write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")


def where_used() -> dict[str, list[str]]:
    """Each key's files in both clients and the Engine: a translator's context of where a text shows."""
    english = read(CATALOGS / "Strings.resx")
    sources = []
    for folder, patterns in ((ROOT / "src" / "CrossVoiceClipper.Desktop", ("*.xaml", "*.cs")), (ROOT / "src" / "CrossVoiceClipper.Web" / "src", ("*.tsx", "*.ts")),
                             (ROOT / "src" / "CrossVoiceClipper.Engine", ("*.cs",))):
        for pattern in patterns:
            for f in folder.rglob(pattern):
                if any(part in ("bin", "obj", "generated", "node_modules") for part in f.parts):
                    continue
                sources.append((f.name, f.read_text(encoding="utf-8", errors="replace")))
    used: dict[str, list[str]] = {}
    prefixes = {k.rsplit(".", 1)[0] for k in english}
    for key in english:
        base = key
        for form in FORMS:
            if key.endswith(form):
                base = key[: -len(form)]
        names = sorted({name for name, text in sources if base in text})
        if not names:
            # A key built at run time (Event.{code}, Lang.{code}, Error.{code}.Title): its prefix's files.
            parent = base.rsplit(".", 1)[0]
            names = sorted({name for name, text in sources if f'"{parent}.' in text or f"`{parent}." in text})[:6]
        used[key] = names[:8]
    return used


def contexts() -> None:
    CONTEXTS.write_text(json.dumps(where_used(), ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    print("written:", CONTEXTS)


def export_work(language: str, out: Path, size: int, prefixes: list[str]) -> None:
    if language in ("en", "es") or language not in PLURALS:
        sys.exit(f"{language}: not a language to translate")
    english = read(CATALOGS / "Strings.resx")
    spanish = read(CATALOGS / "Strings.es.resx")
    fams = families(english)
    path = CATALOGS / f"Strings.{language}.resx"
    current = read(path) if path.exists() else {}
    state = load_state().get(language, {})
    places = json.loads(CONTEXTS.read_text(encoding="utf-8")) if CONTEXTS.exists() else {}
    glossary = json.loads(GLOSSARY.read_text(encoding="utf-8")) if GLOSSARY.exists() else {}
    work = []
    for key in wanted_keys(language, english):
        if prefixes and not any(key.startswith(p) for p in prefixes):
            continue
        en, es = source_of(key, english, spanish, fams)
        h = source_hash(en, es)
        record = state.get(key)
        if key in current and record and record.get("sourceHash") == h and record.get("translationHash") == sha(current[key]) and record.get("status") != "needs-review":
            continue
        family = next((key[: -len(f)] for f in FORMS if key.endswith(f) and key[: -len(f)] in fams), None)
        form = key[len(family):] if family else None
        work.append({"key": key, "en": en, "es": es, "sourceHash": h, "where": places.get(key, []),
                     **({"pluralForm": form[1:].lower(), "englishOne": english.get(family + ".One", "")} if family else {}),
                     **({"current": current[key]} if key in current else {})})
    if out.exists() and any(out.iterdir()):
        sys.exit(f"{out}: not empty; a plan is never written over")
    out.mkdir(parents=True, exist_ok=True)
    batches = [work[i:i + size] for i in range(0, len(work), size)]
    manifest = []
    for n, batch in enumerate(batches, 1):
        name = f"{language}-{n:03d}.json"
        body = {"language": language, "languageName": NAMES[language], "pluralForms": PLURALS[language].split(","), "glossary": glossary,
                "entries": batch}
        text = json.dumps(body, ensure_ascii=False, indent=1)
        (out / name).write_text(text + "\n", encoding="utf-8", newline="\n")
        manifest.append({"file": name, "entries": len(batch), "sha256": sha(text)})
    (out / "manifest.json").write_text(json.dumps({"language": language, "entries": len(work), "batches": manifest}, indent=1) + "\n",
                                        encoding="utf-8", newline="\n")
    print(f"{language}: {len(work)} entries in {len(batches)} batches → {out}")


def apply(path: Path) -> None:
    response = json.loads(path.read_text(encoding="utf-8"))
    language = response["language"]
    english = read(CATALOGS / "Strings.resx")
    spanish = read(CATALOGS / "Strings.es.resx")
    fams = families(english)
    wanted = set(wanted_keys(language, english))
    errors = []
    for key, entry in response["entries"].items():
        if key not in wanted:
            errors.append(f"{key}: not a key of the catalog")
            continue
        en, es = source_of(key, english, spanish, fams)
        if entry.get("sourceHash") != source_hash(en, es):
            errors.append(f"{key}: an older source")
        if entry.get("status") not in STATUSES:
            errors.append(f"{key}: status {entry.get('status')!r}")
        if entry.get("status") == "native-reviewed" and not entry.get("readBy"):
            errors.append(f"{key}: native-reviewed without who read it")
        errors.extend(f"{key}: {p}" for p in problems_of(key, entry.get("text", ""), en, language))
    if errors:
        print("\n".join(errors[:60]) + (f"\n… {len(errors)} problems" if len(errors) > 60 else ""))
        sys.exit(1)
    catalog_path = CATALOGS / f"Strings.{language}.resx"
    catalog = read(catalog_path) if catalog_path.exists() else {}
    state = load_state()
    records = state.setdefault(language, {})
    changed = 0
    for key, entry in response["entries"].items():
        text = entry["text"]
        if catalog.get(key) == text and records.get(key, {}).get("sourceHash") == entry["sourceHash"] and records.get(key, {}).get("status") == entry["status"]:
            continue
        catalog[key] = text
        records[key] = {"sourceHash": entry["sourceHash"], "translationHash": sha(text), "status": entry["status"],
                        "by": entry.get("by", "language model, during development"), "check": entry.get("check", ""),
                        **({"readBy": entry["readBy"]} if entry.get("readBy") else {})}
        changed += 1
    write_catalog(language, catalog, english)
    save_state(state)
    print(f"{language}: {changed} entries written, {len(response['entries']) - changed} unchanged")


def validate(release: bool, out: Path | None) -> int:
    english = read(CATALOGS / "Strings.resx")
    spanish = read(CATALOGS / "Strings.es.resx")
    fams = families(english)
    state = load_state()
    report = {}
    failed = False
    for path in sorted(CATALOGS.glob("Strings.*.resx")):
        language = path.name[len("Strings."):-len(".resx")]
        if language == "es":
            continue
        catalog = read(path)
        records = state.get(language, {})
        wanted = wanted_keys(language, english)
        missing = [k for k in wanted if k not in catalog]
        extra = [k for k in catalog if k not in set(wanted)]
        stale, unrecorded, edited, unchecked, invalid = [], [], [], [], []
        for key, text in catalog.items():
            if key in extra:
                continue
            en, es = source_of(key, english, spanish, fams)
            record = records.get(key)
            if record is None:
                unrecorded.append(key)
                continue
            if record.get("sourceHash") != source_hash(en, es):
                stale.append(key)
            if record.get("translationHash") != sha(text):
                edited.append(key)
            if record.get("status") == "needs-review":
                unchecked.append(key)
            if problems_of(key, text, en, language):
                invalid.append(key)
        statuses = {}
        for record in records.values():
            statuses[record.get("status")] = statuses.get(record.get("status"), 0) + 1
        entry = {"entries": len(catalog), "wanted": len(wanted), "missing": missing, "extra": extra, "stale": stale, "unrecorded": unrecorded,
                 "edited": edited, "needsReview": unchecked, "invalid": invalid, "statuses": statuses}
        report[language] = entry
        bad = {k: len(v) for k, v in entry.items() if isinstance(v, list) and v}
        if bad:
            print(f"{language}: " + ", ".join(f"{k} {n}" for k, n in bad.items()))
        else:
            print(f"{language}: complete, {len(catalog)} entries, {statuses}")
        if release and (bad or extra):
            failed = True
    if out:
        out.write_text(json.dumps(report, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    return 1 if failed else 0


def main() -> int:
    parser = argparse.ArgumentParser()
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("contexts")
    e = sub.add_parser("export-work")
    e.add_argument("--language", required=True)
    e.add_argument("--out", required=True, type=Path)
    e.add_argument("--size", type=int, default=300)
    e.add_argument("--prefix", action="append", default=[])
    a = sub.add_parser("apply")
    a.add_argument("--input", required=True, type=Path)
    v = sub.add_parser("validate")
    v.add_argument("--release", action="store_true")
    v.add_argument("--out", type=Path)
    args = parser.parse_args()
    if args.command == "contexts":
        contexts()
    elif args.command == "export-work":
        export_work(args.language, args.out, args.size, args.prefix)
    elif args.command == "apply":
        apply(args.input)
    else:
        return validate(args.release, args.out)
    return 0


if __name__ == "__main__":
    sys.exit(main())
