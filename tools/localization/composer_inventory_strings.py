"""Adds D233's interface text (the Compositor's inventory as 169 A: «Frases» and «Palabras», and «Usar» on a missing word) to the
Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/composer_inventory_strings.py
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
    "Composer.Inventory.Usable": ("Only what can be montaged: {whole} whole lines, {runs} runs",
                                  "Solo lo que se puede montar: {whole} frases enteras, {runs} tramos"),
    "Composer.Inventory.PhrasesTab": ("Lines {count}", "Frases {count}"),
    "Composer.Inventory.WordsTab": ("Words {count}", "Palabras {count}"),
    "Composer.Inventory.SearchPhrases": ("Search the lines", "Buscar en las frases"),
    "Composer.Inventory.SearchWords": ("Search the words", "Buscar en las palabras"),
    "Composer.Inventory.Sort": ("Sort:", "Ordenar:"),
    "Composer.Inventory.Sort.Shortest": ("shortest first", "más cortas primero"),
    "Composer.Inventory.Sort.Longest": ("longest", "más largas"),
    "Composer.Inventory.Sort.Alphabetical": ("A–Z", "A–Z"),
    "Composer.Inventory.Insert": ("Add to the line", "Añadir a la frase"),
    "Composer.Inventory.ShowFluent.One": ("Also show the {count} word it said only in fluent speech",
                                          "Mostrar también la {count} palabra que solo dijo en habla seguida"),
    "Composer.Inventory.ShowFluent.Other": ("Also show the {count} words it said only in fluent speech",
                                            "Mostrar también las {count} palabras que solo dijo en habla seguida"),
    "Composer.Inventory.NoMatch": ("Nothing matches the search.", "Nada coincide con la búsqueda."),
    "Composer.Editor.SwapsHelp": ("It did say it inside these runs. «Use» swaps «{words}» for the whole run:",
                                  "Sí la dijo dentro de estos tramos. «Usar» cambia «{words}» por el tramo entero:"),
    "Tip.Composer.Inventory": ("The inventory shows only what can be montaged: lines or words, with ▶ and + to add them to the line.",
                               "El inventario enseña solo lo que se puede montar: frases o palabras, con ▶ y + para añadirlas a la frase."),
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
