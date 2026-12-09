"""Changes the text the web client's Exportación tab shares with the Desktop (slice L3.6, D10, D166, D167): CrossVoice
Overlay's Gameplay limit is 10 minutes now, so a .cvo's «Quedan fuera» line about long clips names 10 min instead of S8's 10 s. L3.6
adds no other text: every S8 key is already in both catalogs. The web catalogs are generated from these files with the same keys
(D141).

Run from the repository root: python -I tools/localization/l36_strings.py
Keys whose text is already the new one are left as they are. Running it again changes nothing. The file is UTF-8 on purpose:
localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish) for keys whose text changes (D167).
CHANGED = {
    "Export.Out.Long": ("{n} clips over 10 min: Overlay will ask to trim them after the import",
                        "{n} clips de más de 10 min: Overlay pedirá recortarlos al importar"),
}


def change(file_name, index):
    path = CATALOGS / file_name
    data = path.read_bytes()
    bom = data.startswith(b"\xef\xbb\xbf")
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = data.decode("utf-8-sig")
    changed = 0
    for key, values in CHANGED.items():
        pattern = re.compile(r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>)(.*?)(</value></data>)')
        match = pattern.search(text)
        if match is None:
            raise SystemExit(f"{file_name}: {key} not found")
        value = escape(values[index])
        if match.group(2) == value:
            continue
        text = text[:match.start(2)] + value + text[match.end(2):]
        changed += 1
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return changed


if __name__ == "__main__":
    print("Strings.resx changed:", change("Strings.resx", 0))
    print("Strings.es.resx changed:", change("Strings.es.resx", 1))
