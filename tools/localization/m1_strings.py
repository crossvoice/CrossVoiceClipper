"""M1 (D244–D247): Qwen4 35B A3B as the recommended model. The descriptions of the catalog's language models, the notes of 172 A
(slower on this card) and 174 B (short of system memory), «Sugerido para este PC», the first start's lines of 173 A and 174 B, and
the dialog of 175 A. Adds them to the Desktop's catalogs (D10) and removes «Models.Llm.RecommendedText», which only the recommended
card used before each model got its own description.

Run from the repository root: python -I tools/localization/m1_strings.py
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
    # The catalog's models, each with its own description.
    "Models.Llm.Qwen4.Text": ("Precise at classifying short phrases and translating them.",
                              "Preciso para clasificar frases cortas y traducirlas."),
    "Models.Llm.Qwen35.Text": ("Lighter and faster, at the cost of less precise clips.",
                               "Más ligero y más rápido, a cambio de clips menos precisos."),
    # 172 A: a model that does not fit whole on the card.
    "Models.Llm.SlowerOnThisCard": ("It does not fit whole on this card: part of the model will go to system memory and extracting will be about 4 times slower.",
                                    "En esta tarjeta no cabe entero: parte del modelo irá a la memoria del sistema y extraer será unas 4 veces más lento."),
    # 174 B: a model this PC has too little system memory for, and the one suggested in its place.
    "Models.Llm.SystemMemoryShort": ("It needs {need} of system memory and this PC has {have}.",
                                     "Necesita {need} de memoria del sistema y este PC tiene {have}."),
    "Models.Llm.Suggested": ("Suggested for this PC", "Sugerido para este PC"),
    # D247: a model downloaded while the active one keeps working.
    "Models.Llm.ActivatesWhenReady": ("Becomes active when the download ends", "Se activará al terminar la descarga"),
    # 173 A: the first start on a card the recommended model does not fit whole.
    "FirstStart.Models.PreferSpeed": ("Rather have speed? {name} ({size}) fits whole on this card, at the cost of less precise clips.",
                                      "¿Prefieres velocidad? {name} ({size}) cabe entero en esta tarjeta, a cambio de clips menos precisos."),
    "FirstStart.Models.DownloadInstead": ("Download {name} instead", "Descargar {name} en su lugar"),
    # 174 B: the first start on a PC short of system memory.
    "FirstStart.Models.NotDownloaded": ("Not downloaded", "No se descarga"),
    "FirstStart.Models.DownloadAnyway": ("Download it anyway", "Descargarlo igualmente"),
    # 175 A: the dialog after an update with the 4B active.
    "Models.Offer.Title": ("There is a new recommended model", "Hay un modelo recomendado nuevo"),
    "Models.Offer.Subtitle": ("{recommended} publishes half as many wrong clips as {active}.",
                              "{recommended} publica la mitad de clips equivocados que {active}."),
    "Models.Offer.Now": ("Now", "Ahora"),
    "Models.Offer.NowValue": ("{name} · your active model", "{name} · tu modelo activo"),
    "Models.Offer.Recommended": ("Recommended", "Recomendado"),
    "Models.Offer.RecommendedValue": ("{name} · {size} download", "{name} · descarga de {size}"),
    "Models.Offer.Meanwhile": ("While it downloads", "Mientras se descarga"),
    "Models.Offer.MeanwhileValue": ("You keep {name}; the new one becomes active when it finishes.",
                                    "Sigues con {name}; el nuevo se activa al terminar."),
    "Models.Offer.Card": ("Your card", "Tu tarjeta"),
    "Models.Offer.Footer": ("You can change it whenever you like in Models.", "Puedes cambiarlo cuando quieras en Modelos."),
    "Models.Offer.Later": ("Not now", "Ahora no"),
}

# Keys no screen uses any more.
REMOVED = ["Models.Llm.RecommendedText"]


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key in REMOVED:
        pattern = r'[ \t]*<data name="' + re.escape(key) + r'" xml:space="preserve"><value>.*?</value></data>\r?\n'
        text, count = re.subn(pattern, "", text, flags=re.S)
        changed += count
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
    print("Strings.resx changed:", add("Strings.resx", 0))
    print("Strings.es.resx changed:", add("Strings.es.resx", 1))
