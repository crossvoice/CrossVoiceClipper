"""Adds slice S11.2's text to the catalogs (D10, D182): the diagnostics event of a browser version that handed the data
folder over to the desktop app. The installer's own texts live in tools/release/clipper.iss. The web catalogs are generated from these
files with the same keys (D141).

Run from the repository root: python -I tools/localization/s112_strings.py
Keys already present are left as they are. Running it again changes nothing. The file is UTF-8 on purpose: localized text never
goes through a shell's code page.
"""

from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    "Event.host.handed_over": ("Clipper's browser version closed so the desktop app could open, with no browser tab open",
                               "La versión del navegador se cerró para que se abriera la app de escritorio, sin ninguna pestaña abierta"),
}


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    raw = path.read_bytes()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    for key, values in TEXT.items():
        if f'name="{key}"' in text:
            continue
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{escape(values[index])}</value></data>')
    if lines:
        position = text.rindex("</root>")
        text = text[:position] + newline.join(lines) + newline + text[position:]
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines)


if __name__ == "__main__":
    print("Strings.resx added:", add("Strings.resx", 0))
    print("Strings.es.resx added:", add("Strings.es.resx", 1))
