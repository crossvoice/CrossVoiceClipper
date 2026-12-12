"""Adds D226's interface text («Volver a extraer toda la Biblioteca…» for one character) to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/reextract_voice_strings.py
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
    "Clips.Reextract.Who": ("Whose clips", "De quién"),
    "Clips.Reextract.WhoAll": ("Every character", "Todos los personajes"),
    "Clips.Reextract.WhoOne": ("{name} ({count} clips)", "{name} ({count} clips)"),
    "Clips.Reextract.ModelVoice": ("{name}'s lines are extracted again in every source with the active model, {model}. The other characters are not touched.",
                                   "Se extraen otra vez las frases de {name} en todas las fuentes con el modelo activo, {model}. Los demás personajes no se tocan."),
    "Clips.Reextract.KeepVoiceText": ("{kept} of {name}'s clips stay: {approved} approved or edited and {rejected} rejected. Their {auto} automatic ones are made again ({published} published by themselves and {pending} pending), with the lines now recognized as theirs.",
                                      "Se quedan {kept} clips de {name}: {approved} aprobados o editados y {rejected} rechazados. Se rehacen sus {auto} automáticos ({published} publicados solos y {pending} pendientes), con las frases que ahora se reconocen como suyas."),
    "Clips.Reextract.KeepVoiceNone": ("You haven't reviewed any of {name}'s clips yet: their {total} clips are made again, with the lines now recognized as theirs.",
                                      "Todavía no has revisado ningún clip de {name}: se rehacen sus {total} clips, con las frases que ahora se reconocen como suyas."),
    "Clips.Reextract.WipeVoice": ("Deleting everything is only for every character.", "Borrar todo es solo para todos los personajes."),
    "Event.clip.library_reextracted_voice": ("A character's clips are being extracted again in the whole Library",
                                             "Se vuelven a extraer los clips de un personaje en toda la Biblioteca"),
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
