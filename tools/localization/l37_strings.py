"""Adds slice L3.7's web text to the catalogs (D10, D170): the report form names the OS the Host runs on, and on Linux
that row reads «Linux» instead of «Windows»; the footer's Recycle Bin tip has a Linux form now that the browser shows every tip. Every
other S9 and S10 text is already in both catalogs. The web catalogs are generated from these files with the same keys (D141).

Run from the repository root: python -I tools/localization/l37_strings.py
Keys already present are left as they are. Running it again changes nothing. The file is UTF-8 on purpose: localized text never
goes through a shell's code page.
"""

from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    "Report.Linux": ("Linux", "Linux"),
    "Tip.3.Linux": ("Deleted projects go to the Trash.", "Los proyectos eliminados van a la Papelera."),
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
