"""D307: a character with few references is looked for where their name is said. Adds the texts to the Desktop's English and Spanish catalogs (D10); the
other languages' entries go in with catalog.py.

Run from the repository root: python -I tools/localization/d307_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
import sys
from pathlib import Path
from xml.sax.saxutils import escape

sys.path.insert(0, str(Path(__file__).resolve().parent))
import catalog  # noqa: E402

# key: (English, Spanish)
TEXT = {
    # ---- the character's page (261 A, 262)
    "Voices.Named.Title": ("Look where their name is said", "Buscar donde dicen su nombre"),
    "Voices.Named.Text": (
        "{names}: said {times} in {files}. First, the voice that comes back most near the name.",
        "Dicen {names} {times} en {files}. Primero, la voz que más se repite cerca de su nombre."),
    "Voices.Named.Times.One": ("{count} time", "{count} vez"),
    "Voices.Named.Times.Other": ("{count} times", "{count} veces"),
    "Voices.Named.Nobody": (
        "Nobody says {names} in the prepared files. Try a nickname or a surname, or look for the character in «Samples to assign».",
        "Nadie dice {names} en los archivos preparados. Prueba con un mote o un apellido, o busca al personaje en «Muestras por asignar»."),
    "Voices.Named.OffRecognized": (
        "Off: their voice is recognized now, and their suggestions come from it. You can turn it on again.",
        "Apagado: su voz ya se reconoce, y sus sugerencias salen de ella. Puedes volver a encenderlo."),
    "Voices.Named.OffByHand": (
        "Off: their suggestions come only from the samples you assign them.",
        "Apagado: sus sugerencias salen solo de las muestras que le asignes."),
    "Voices.Named.LookedFor": ("Looking for:", "Se busca:"),
    "Voices.Named.Change": ("Change", "Cambiar"),
    "Voices.Named.Add": ("Another name", "Otro nombre"),
    "Voices.Named.Remove": ("Remove {name}", "Quitar {name}"),
    "Voices.Named.Hint": (
        "By default, their name without titles: “Mr. Zorn” looks for “Zorn”. A nickname or a surname works too.",
        "De serie, su nombre sin tratamientos: «Señor Zorn» busca «Zorn». Un mote o un apellido también valen."),
    "Voices.Named.ShowSamples": ("See the samples", "Ver las muestras"),
    # ---- its suggestions
    "Voices.Named.RepeatsFiles.One": ("Voice repeated in {count} file", "Voz repetida en {count} archivo"),
    "Voices.Named.RepeatsFiles.Other": ("Voice repeated in {count} files", "Voz repetida en {count} archivos"),
    "Voices.Named.RepeatsMoments.One": ("Voice repeated in {count} moment", "Voz repetida en {count} momento"),
    "Voices.Named.RepeatsMoments.Other": ("Voice repeated in {count} moments", "Voz repetida en {count} momentos"),
    "Voices.Named.Near": ("Near their name", "Cerca de su nombre"),
    "Voices.Named.Here": ("their name is said here", "aquí dicen su nombre"),
    "Voices.Named.Said": ("Their name is said at {time}: {quote}", "Dicen su nombre en {time}: {quote}"),
    # ---- the list on the left, and what a character without references needs
    "Voices.Named.State": ("● Looking where their name is said", "● Se busca donde dicen su nombre"),
    "Voices.Character.Text.NoneNamed": (
        "Confirm {min} of their phrases and Clipper will recognize their voice in the whole project.",
        "Confirma {min} frases suyas y Clipper reconocerá su voz en todo el proyecto."),
    "Tip.Voices.Named": (
        "With 3 references a character's voice is recognized, and the search for their name turns itself off.",
        "Con 3 referencias ya se reconoce la voz de un personaje, y la búsqueda por su nombre se apaga sola."),
}


def add(file_name, index):
    path = catalog.CATALOGS / file_name
    # Bytes, not read_text: universal newlines would change the catalogs' own line ends.
    raw = path.read_bytes()
    text = raw.decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key, values in TEXT.items():
        value = escape(values[index])
        match = re.search(r'<data name="' + re.escape(key) + r'" xml:space="preserve"><value>(.*?)</value></data>', text, flags=re.S)
        if match is None:
            lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
        elif match.group(1) != value:
            text = text[:match.start(1)] + value + text[match.end(1):]
            changed += 1
    if lines:
        position = text.rindex("</root>")
        text = text[:position] + newline.join(lines) + newline + text[position:]
    path.write_bytes((b"\xef\xbb\xbf" if raw.startswith(b"\xef\xbb\xbf") else b"") + text.encode("utf-8"))
    return len(lines) + changed


if __name__ == "__main__":
    print("Strings.resx changed:", add("Strings.resx", 0))
    print("Strings.es.resx changed:", add("Strings.es.resx", 1))
