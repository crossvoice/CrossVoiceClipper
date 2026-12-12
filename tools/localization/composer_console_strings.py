"""Adds D229's interface text (the Compositor's live console while a request runs, 168 A) to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/composer_console_strings.py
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
    "Composer.Live.Title": ("Local model · live", "Modelo local · en directo"),
    "Composer.Live.Note": ("the model's reasons, in English", "las razones del modelo, en inglés"),
    "Composer.Live.Writing": ("Writing round {round}", "Escribiendo la ronda {round}"),
    "Composer.Live.Reviewing": ("Reviewing round {round}", "Revisando la ronda {round}"),
    "Composer.Live.Counts": ("Round {round} of {rounds} · {time} · {good} of {wanted} good", "Ronda {round} de {rounds} · {time} · {good} de {wanted} buenas"),
    "Composer.Live.Round": ("Round {round} · asking for {count} lines…", "Ronda {round} · pidiendo {count} frases…"),
    "Composer.Live.Idea": ("idea: {text}", "idea: {text}"),
    "Composer.Live.Line": ("«{line}» → {outcome}", "«{line}» → {outcome}"),
    "Composer.Live.Out": ("left out: {reason}", "fuera: {reason}"),
    "Composer.Live.InReview": ("being reviewed…", "en revisión…"),
    "Composer.Live.Score": ("review {score}/10 · «{review}»", "revisión {score}/10 · «{review}»"),
    "Composer.Live.ScoreOnly": ("review {score}/10", "revisión {score}/10"),
    # D232: the grounded composer's stages and the part its review says fails.
    "Composer.Live.Preparing": ("Preparing {voice}'s material…", "Preparando el material de {voice}…"),
    "Composer.Live.Ideas": ("Writing the ideas · round {round}", "Escribiendo las ideas · ronda {round}"),
    "Composer.Live.Lines": ("Building the lines · round {round}", "Montando las frases · ronda {round}"),
    "Composer.Live.ScorePart": ("review {score}/10 · {part} · «{review}»", "revisión {score}/10 · {part} · «{review}»"),
    "Composer.Live.Part.situation": ("the situation fails", "falla la situación"),
    "Composer.Live.Part.escalation": ("the escalation fails", "falla la escalada"),
    "Composer.Live.Part.turn": ("the turn fails", "falla el giro"),
    "Composer.Live.Part.sense": ("it makes no sense", "no tiene sentido"),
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
