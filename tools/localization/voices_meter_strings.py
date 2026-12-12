"""D230: the voices' learning meter no longer says «aprendido» as if it measured accuracy (Mateo's check of `n2.21`: «Bender · 100 %
learned» while some of Bender's references were Zoidberg's lines). It measures how little the last answers still change what is
recognized: «estable». Updates the existing keys in the Desktop's catalogs; run from the repository root:
python -I tools/localization/voices_meter_strings.py, then `CrossVoiceClipper.Tests --generate-web`.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

TEXT = {
    "Voices.State.RecognizedLearned": ("✓ Recognized · answers {percent} % settled", "✓ Se reconoce · respuestas {percent} % estables"),
    "Voices.Meter.Title": ("How settled {name}'s recognition is", "Cuánto se ha asentado el reconocimiento de {name}"),
    "Voices.Meter.Learned": ("Settled", "Estable"),
    "Voices.Meter.Text": ("The bar is how little your last answers still change what is recognized, not whether the references are right; the strictness adjusts itself to them.",
                          "La barra mide lo poco que cambian ya tus últimas respuestas, no si las referencias son correctas; la exigencia se ajusta sola a ellas."),
    "Voices.Meter.TextManual": ("The bar is how little your last answers still change what is recognized, not whether the references are right; the strictness is set by hand.",
                                "La barra mide lo poco que cambian ya tus últimas respuestas, no si las referencias son correctas; la exigencia la fijas tú."),
}
RETIRED = []


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key in RETIRED:
        text, n = re.subn(r'[ \t]*<data name="' + re.escape(key) + r'"[^>]*>.*?</data>\r?\n', "", text, flags=re.S)
        changed += n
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
