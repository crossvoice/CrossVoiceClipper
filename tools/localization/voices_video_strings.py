"""Adds the interface text of «Vídeo del momento» in Voces (N2, screen 163 A) to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/voices_video_strings.py
A key already present takes the value written here, and the keys in RETIRED are removed (the right-hand panel of 163 A and the
lists of 164 A, replaced by one card at a time, D224). Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- errors and events (typed codes)
    "Error.voice.video_none.Title": ("«{name}» has no video", "«{name}» no tiene vídeo"),
    "Error.voice.video_none.Help": ("It is audio only, so its sound plays instead.", "Es solo audio, así que suena su audio."),
    "Error.voice.video_link.Title": ("A link keeps only its audio", "De un enlace solo se guarda el audio"),
    "Error.voice.video_link.Help": ("Clipper downloads only the sound of a link, so there is no video to show; its audio plays instead.",
                                    "Clipper descarga solo el sonido de un enlace, así que no hay vídeo que mostrar; suena su audio."),
    "Error.voice.video_missing.Title": ("The original of «{name}» can't be found", "No se encuentra el original de «{name}»"),
    "Error.voice.video_missing.Help": ("It was moved, its drive is not connected, or it was uploaded from the browser, which keeps only its audio. Its audio plays instead.",
                                       "Se movió, su unidad no está conectada o se subió desde el navegador, que solo guarda su audio. Suena su audio."),
    "Error.voice.video_failed.Title": ("The video of this moment could not be prepared", "No se pudo preparar el vídeo de este momento"),
    "Error.voice.video_failed.Help": ("FFmpeg could not cut it from the original; the details are in the diagnostics. Its audio plays instead.",
                                      "FFmpeg no pudo cortarlo del original; los detalles están en el diagnóstico. Suena su audio."),
    "Event.voice.moment_cut": ("Video of a moment of {name} prepared ({seconds} s)", "Vídeo de un momento de {name} preparado ({seconds} s)"),

    # ---------------------------------------------------------------- the panel on the right of Voces (163 A)
    "Voices.Moment.Loading": ("Preparing the moment…", "Preparando el momento…"),
    "Voices.Moment.Pause": ("Pause", "Pausa"),
    "Voices.Moment.Play": ("Play", "Reproducir"),
    "Voices.Moment.Open": ("Open in my player", "Abrir en mi reproductor"),
    "Voices.Moment.OpenHint": ("Opens the original file with your system's player, from its start: look for {time}.",
                               "Abre el archivo original con el reproductor de tu sistema, desde el principio: busca {time}."),
    "Voices.Moment.Where": ("{item} · {time}", "{item} · {time}"),
    "Voices.Moment.PlayerFailed": ("This player can't show the video; its audio plays instead.", "Este reproductor no puede mostrar el vídeo; suena su audio."),
    # ---------------------------------------------------------------- «Otras frases de este momento» (164 A)
    "Voices.Moment.Phrases.Play": ("See it in the video", "Verla en el vídeo"),
    # ---------------------------------------------------------------- one card at a time (165 B2, D224)
    "Voices.Deck.Progress.Pool": ("Samples to assign · {position} of {total}", "Muestras por asignar · {position} de {total}"),
    "Voices.Deck.Progress.Voice": ("Suggestions for {name} · {position} of {total}", "Sugerencias de {name} · {position} de {total}"),
    "Voices.Deck.Skip": ("Skip", "Saltar"),
    "Voices.Deck.Previous": ("Previous", "Anterior"),
    "Voices.Deck.Confirm": ("Confirm and next", "Confirmar y siguiente"),
    "Voices.Deck.RepeatSuggestion": ("Repeat the suggestion", "Repetir la sugerencia"),
    "Voices.Deck.RepeatSample": ("Repeat the sample", "Repetir la muestra"),
    "Voices.Deck.Done": ("Done: {quote} → {answer}", "Hecho: {quote} → {answer}"),
    "Voices.Deck.Undo": ("Undo", "Deshacer"),
    "Voices.Deck.Moment": ("This moment · {start}–{end}", "Este momento · {start}–{end}"),
    "Voices.Deck.MomentLoading": ("This moment", "Este momento"),
    "Voices.Deck.MomentCount.One": ("{count} phrase, in order", "{count} frase, en orden"),
    "Voices.Deck.MomentCount.Other": ("{count} phrases, in order", "{count} frases, en orden"),
    "Voices.Deck.Suggestion": ("the suggestion · {time}", "la sugerencia · {time}"),
    "Voices.Deck.Sample": ("the sample · {time}", "la muestra · {time}"),
    "Voices.Deck.Keys": ("Keys 1–{n} answer · Enter confirms and goes on", "Teclas 1–{n} para contestar · Intro confirma y pasa a la siguiente"),
    "Voices.Deck.NeedAnswer": ("Answer it to confirm, or skip it.", "Contéstala para confirmar, o sáltala."),
    "Voices.Deck.EmptyPool": ("No samples left to answer.", "No quedan muestras por contestar."),
    "Voices.Deck.EmptySuggestions": ("No suggestions left for {name} for now. New answers and sources bring more.",
                                     "Por ahora no quedan sugerencias para {name}. Las nuevas respuestas y fuentes traen más."),
}

RETIRED = ['Voices.Moment.Title', 'Voices.Moment.Context', 'Voices.Moment.Empty', 'Voices.Moment.Phrase', 'Voices.Moment.Note', 'Voices.Moment.InVideo', 'Voices.Moment.Repeat', 'Voices.Moment.Phrases.Title', 'Voices.Moment.Phrases.Count.One', 'Voices.Moment.Phrases.Count.Other', 'Voices.Moment.Phrases.Empty', 'Voices.Moment.Phrases.Sample', 'Voices.Moment.Phrases.Answered', 'Voices.Moment.Phrases.Unanswered', 'Voices.Moment.Phrases.Noisy', 'Voices.Pool.More', 'Voices.Suggestion.Rejected', 'Voices.Suggestion.NoisyDone', 'Voices.Suggestion.UnclearDone', 'Voices.Suggestion.Undo']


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
