"""M7.4 (D270): repeated sources. What Fuentes says of a file that repeats another, the assistant's figures and cards about them, and the diagnostics' line.
Adds them to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/m74_strings.py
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
    # ---------------------------------------------------------------- diagnostics
    "Event.source.repeats_compared": ("What is said in {files} files compared: {pairs} pairs repeat", "Comparado lo que se dice en {files} archivos: {pairs} parejas se repiten"),
    # ---------------------------------------------------------------- Fuentes (214 A)
    "Sources.Filter.Repeats": ("Repeated {count}", "Repetidos {count}"),
    "Sources.Select.LeftOver": ("Select the ones left over", "Elegir los que sobran"),
    "Sources.Repeats.Notice.One": ("● {count} left over: it repeats what another file says", "● {count} sobra: repite lo que se dice en otro archivo"),
    "Sources.Repeats.Notice.Other": ("● {count} left over: they repeat what other files say", "● {count} sobran: repiten lo que se dice en otro archivo"),
    "Sources.Repeat.Same": ("The same as “{name}” · {percent} %", "Lo mismo que «{name}» · {percent} %"),
    "Sources.Repeat.Inside": ("Inside “{name}” · {percent} %", "Está dentro de «{name}» · {percent} %"),
    "Sources.Repeat.Holds": ("Holds “{name}”", "Contiene «{name}»"),
    "Sources.Repeat.Stays": ("this one stays", "se queda este"),
    "Sources.Repeat.LeftOver": ("Left over", "Sobra"),
    "Sources.Repeat.LeftOver.Tooltip": ("It says what “{name}” says, and that one stays. Excluding it deletes nothing.", "Dice lo que se dice en «{name}», que se queda. Excluirlo no borra nada."),
    "Sources.Repeats.Comparing": ("Comparing what is said in the files…", "Comparando lo que se dice en los archivos…"),
    "Sources.Menu.Exclude": ("Exclude from the project…", "Excluir del proyecto…"),
    "Sources.Menu.Include": ("Include again", "Incluir de nuevo"),
    "Sources.ExcludeFile.Question": ("Exclude “{name}” from the project?", "¿Excluir «{name}» del proyecto?"),
    "Sources.ExcludeFile.Text": ("Clipper stops using it: it is not prepared or extracted, and its voice does not count. Its phrases and clips are kept. “Include again”, in its “⋯”, brings it back.",
                                "Clipper deja de usarlo: no se prepara ni se extrae, y su voz no cuenta. Sus frases y sus clips se quedan. «Incluir de nuevo», en su «⋯», lo devuelve."),
    # ---------------------------------------------------------------- the assistant's figures
    "Assistant.Figure.Repeats": ("{files} repeat another · {left} left over", "{files} repiten a otro · sobran {left}"),
    "Assistant.Figure.Repeats.None": ("None of the {files} compared repeats another", "Ninguno de los {files} comparados repite a otro"),
    "Assistant.Figure.Repeat.Pair": ("“{a}” and “{b}”", "«{a}» y «{b}»"),
    "Assistant.Figure.Repeat.In": ("“{a}” in “{b}”", "«{a}» en «{b}»"),
    "Assistant.Figure.Repeat.Same": ("{percent} % · the same", "{percent} % · el mismo"),
    "Assistant.Figure.Repeat.Inside": ("{percent} % · inside", "{percent} % · dentro"),
    "Assistant.Figure.Repeat.Parts": ("{percent} % · parts", "{percent} % · partes"),
    "Assistant.Figure.NotCompared": ("Not compared: nothing transcribed yet", "Sin comparar: nada transcrito aún"),
    "Assistant.See.Repeats": ("See the repeated files in Sources", "Ver los repetidos en Fuentes"),
    # ---------------------------------------------------------------- the assistant's card (215 A, 216)
    "Assistant.Do.ExcludeRepeats.Title.One": ("Exclude 1 file from the project", "Excluir 1 archivo del proyecto"),
    "Assistant.Do.ExcludeRepeats.Title.Other": ("Exclude {count} files from the project", "Excluir {count} archivos del proyecto"),
    "Assistant.Do.ExcludeRepeats.Detail": ("Clipper chose which copy stays: the one with the most published clips, or else the one that says the most.",
                                           "Clipper ha elegido qué copia se queda: la que tiene más clips publicados, y si no, la que dice más."),
    "Assistant.Do.Exclude.Detail": ("An excluded file is no longer prepared or extracted; its phrases and its clips stay, in the Library and in exports.",
                                    "Un archivo excluido ya no se prepara ni se extrae; sus frases y sus clips se quedan, en la Biblioteca y en las exportaciones."),
    "Assistant.Do.ExcludeRepeats.Same": ("the same as “{name}” · {percent} %", "lo mismo que «{name}» · {percent} %"),
    "Assistant.Do.ExcludeRepeats.Inside": ("inside “{name}” · {percent} %", "dentro de «{name}» · {percent} %"),
    "Assistant.Do.ExcludeRepeats.Done.One": ("1 file excluded from the project: {names}. Its clips stay in the Library", "1 archivo excluido del proyecto: {names}. Sus clips se quedan en la Biblioteca"),
    "Assistant.Do.ExcludeRepeats.Done.Other": ("{count} files excluded from the project: {names}. Their clips stay in the Library",
                                               "{count} archivos excluidos del proyecto: {names}. Sus clips se quedan en la Biblioteca"),
    "Assistant.Button.Exclude": ("Exclude", "Excluir"),
    "Assistant.Card.Marked": ("{marked} of {total} marked", "{marked} de {total} marcados"),
    "Assistant.Refuse.NoRepeats": ("No file is left over: none repeats another, or the ones that do are already excluded.", "No sobra ningún archivo: ninguno repite a otro, o los que lo hacen ya están excluidos."),
    "Assistant.Refuse.NotCompared": ("I cannot compare the files yet: none is transcribed.", "Aún no puedo comparar los archivos: ninguno está transcrito."),
    "Assistant.Repeats.NotCompared.One": ("I could not compare 1 file: nothing in it is transcribed yet. Another dubbing of the same episode is not found either, since it says other words.",
                                          "No he podido comparar 1 archivo: aún no tiene nada transcrito. Otro doblaje del mismo capítulo tampoco se encuentra, porque dice otras palabras."),
    "Assistant.Repeats.NotCompared.Other": ("I could not compare {count} files: nothing in them is transcribed yet. Another dubbing of the same episode is not found either, since it says other words.",
                                            "No he podido comparar {count} archivos: aún no tienen nada transcrito. Otro doblaje del mismo capítulo tampoco se encuentra, porque dice otras palabras."),
    "Assistant.Repeats.Dubbing": ("Another dubbing of the same episode is not found: it says other words.", "Otro doblaje del mismo capítulo no se encuentra: dice otras palabras."),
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
    print("Strings.resx changed:", add("Strings.resx", 0))
    print("Strings.es.resx changed:", add("Strings.es.resx", 1))
