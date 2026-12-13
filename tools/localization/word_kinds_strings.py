"""D242: the Compositor's loose words grouped by kind (171 A with colours). Adds the texts to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/word_kinds_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    "Composer.Kinds.noun": ("Nouns", "Nombres"),
    "Composer.Kinds.verb": ("Verbs", "Verbos"),
    "Composer.Kinds.adjective": ("Adjectives", "Adjetivos"),
    "Composer.Kinds.pronoun": ("Pronouns", "Pronombres"),
    "Composer.Kinds.other": ("Others", "Otras"),
    "Composer.Kinds.fluent": ("Only in fluent speech", "Solo en habla seguida"),
    # D237: a suggestion's «No» counts against that character only, not as «none of the list».
    "Voices.Character.Text.Recognized": ("Their voice is recognized; 5 or more varied references work better. Suggestions learn from every answer: confirming one makes it a reference, and «No» says it is not this character.",
                                         "Ya se reconoce su voz; con 5 referencias variadas o más, mejor. Las sugerencias aprenden de cada respuesta: confirmar una la convierte en referencia, y «No» indica que no es este personaje."),
    "Composer.Kinds.Tagging": ("Sorting the words by kind with the local model…", "Ordenando las palabras por tipo con el modelo local…"),
    "Composer.Kinds.Later": ("The words are sorted by kind when nothing is being extracted.", "Las palabras se ordenan por tipo cuando no se esté extrayendo."),
}


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key, values in TEXT.items():
        value = escape(values[index])
        if f'name="{key}"' in text:
            pattern = r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>)(.*?)(</value></data>)'
            match = re.search(pattern, text, flags=re.S)
            if match and match.group(2) != value:
                text = text[:match.start(2)] + value + text[match.end(2):]
                changed += 1
            continue
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
    if lines:
        marker = "</root>"
        position = text.rindex(marker)
        text = text[:position] + newline.join(lines) + newline + text[position:]
    bom = path.read_bytes().startswith(b"\xef\xbb\xbf")
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines) + changed


if __name__ == "__main__":
    print("Strings.resx added:", add("Strings.resx", 0))
    print("Strings.es.resx added:", add("Strings.es.resx", 1))
