"""Adds the text the web client's Extraction tab needs and the Desktop catalogs lack (slice L3.4, D10, D162): the
project's extraction pill in a tab whose project waits for another tab (D156), which the Desktop never shows. The web catalogs are
generated from these files with the same keys (D141).

Run from the repository root: python -I tools/localization/l34_strings.py
Keys already present are left as they are. Running it again changes nothing. The file is UTF-8 on purpose: localized text never
goes through a shell's code page.
"""

from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- D162 point 4: the queue of a project that waits (D156)
    "Web.Extraction.Pill.Waiting": ("● Waiting · {done} of {total}", "● En espera · {done} de {total}"),
}


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    for key, values in TEXT.items():
        if f'name="{key}"' in text:
            continue
        value = escape(values[index])
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
    if lines:
        marker = "</root>"
        position = text.rindex(marker)
        text = text[:position] + newline.join(lines) + newline + text[position:]
    bom = path.read_bytes().startswith(b"\xef\xbb\xbf")
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines)


if __name__ == "__main__":
    print("Strings.resx added:", add("Strings.resx", 0))
    print("Strings.es.resx added:", add("Strings.es.resx", 1))
