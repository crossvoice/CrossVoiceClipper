"""D314: Voces says when a character has enough answers, at the foot of its page and in the list. Adds the texts to the Desktop's English and Spanish
catalogs (D10), and takes out of every language's catalog the ones they replace; the other languages' entries go in with catalog.py.

Run from the repository root: python -I tools/localization/d314_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import catalog  # noqa: E402
import d307_strings  # noqa: E402

# key: (English, Spanish)
TEXT = {
    # ---- the box at the foot of a character's page (264 A, 265)
    "Voices.Enough.Missing.One": ("{name} needs {count} more reference", "A {name} le falta {count} referencia"),
    "Voices.Enough.Missing.Other": ("{name} needs {count} more references", "A {name} le faltan {count} referencias"),
    "Voices.Enough.MissingText": ("With {min}, Clipper starts to recognize their voice.", "Con {min}, Clipper empieza a reconocer su voz."),
    "Voices.Enough.More": ("Keep going: {count} of {total} references", "Sigue: {count} de {total} referencias"),
    "Voices.Enough.MoreText": (
        "Look for different phrases: calm, shouting, whispering, from afar.",
        "Busca frases distintas: tranquilo, gritando, susurrando, de lejos."),
    "Voices.Enough.Almost": ("Keep going: still learning", "Sigue: aún está aprendiendo"),
    "Voices.Enough.AlmostText": (
        "Your last answers still change {changed} of every 100 of their phrases. It will be enough at {limit} or fewer, or with {many} references.",
        "Tus últimas respuestas aún cambian {changed} de cada 100 frases suyas. Bastará con {limit} o menos, o con {many} referencias."),
    "Voices.Enough.Done": ("You can stop with {name}", "Ya puedes parar con {name}"),
    "Voices.Enough.SettledText": (
        "Your last answers hardly change what is recognized.",
        "Tus últimas respuestas ya casi no cambian lo que se reconoce."),
    "Voices.Enough.ManyText": (
        "With {count} references, a few more hardly change what is recognized.",
        "Con {count} referencias, unas pocas más apenas cambian lo que se reconoce."),
    "Voices.Enough.NothingText": ("There is nothing of theirs left to answer.", "No queda nada suyo por contestar."),
    "Voices.Enough.AloneText": (
        "To refine it further, confirm {count} phrases of another character: Clipper learns to tell them apart.",
        "Si quieres afinar más, confirma {count} frases de otro personaje: Clipper aprende a distinguirlos."),
    "Voices.Enough.All": ("You can extract now", "Ya puedes extraer"),
    "Voices.Enough.AllText.One": ("Your {count} character is ready.", "Tu {count} personaje está listo."),
    "Voices.Enough.AllText.Other": ("Your {count} characters are ready.", "Tus {count} personajes están listos."),
    "Voices.Enough.Next": ("Continue with {name}", "Seguir con {name}"),
    # The doubtful ones are no work left in Voces.
    "Voices.Count.Doubtful.One": (
        "Another doubtful one is decided in the Library, not here.",
        "Otra dudosa la decides en la Biblioteca, no aquí."),
    "Voices.Count.Doubtful.Other": (
        "Another {count} doubtful ones are decided in the Library, not here.",
        "Otras {count} dudosas las decides en la Biblioteca, no aquí."),
    # ---- the bar: how far the answers are from enough, which answering never takes down
    "Voices.Meter.Title": ("Your progress with {name}", "Tu avance con {name}"),
    "Voices.Meter.Text": (
        "It fills up with your answers; once it is full, you can stop. Confirming more never takes it down. The strictness adjusts itself to your answers.",
        "Se llena con tus respuestas; cuando está llena, ya puedes parar. Confirmar más nunca la baja. La exigencia se ajusta sola a lo que contestas."),
    "Voices.Meter.TextManual": (
        "It fills up with your answers; once it is full, you can stop. Confirming more never takes it down. The strictness is set by hand.",
        "Se llena con tus respuestas; cuando está llena, ya puedes parar. Confirmar más nunca la baja. La exigencia la fijas tú."),
    # ---- Extracción's list, which draws the same bar (D315)
    "Extraction.Before.Text": (
        "The better Clipper knows each voice, the more clips publish by themselves. The progress bar in Voices tells you when a voice is ready.",
        "Cuanto mejor conozca Clipper cada voz, más clips se publican solos. La barra de avance de Voces te dice cuándo una voz está lista."),
    "Extraction.Voice.Learning": ("Progress {percent} %", "Avance {percent} %"),
    # ---- the list on the left (264 C)
    "Voices.State.Enough": ("✓ Needs no more", "✓ No necesita más"),
    "Voices.State.Next": ("→ Continue here", "→ Sigue por aquí"),
    "Voices.Ready.One": ("{ready} of {count} character ready", "{ready} de {count} personaje listo"),
    "Voices.Ready.Other": ("{ready} of {count} characters ready", "{ready} de {count} personajes listos"),
    "Voices.Ready.All": ("You can extract now.", "Ya puedes extraer."),
    "Voices.Ready.MissingName": (
        "You can extract now, but {name} is not recognized yet.",
        "Puedes extraer ya, pero a {name} aún no se le reconoce."),
    "Voices.Ready.Missing.One": (
        "You can extract now, but {count} character is not recognized yet.",
        "Puedes extraer ya, pero a {count} personaje aún no se le reconoce."),
    "Voices.Ready.Missing.Other": (
        "You can extract now, but {count} characters are not recognized yet.",
        "Puedes extraer ya, pero a {count} personajes aún no se les reconoce."),
    "Voices.Ready.Others": (
        "You can extract now; the others still improve with more answers.",
        "Puedes extraer ya; los demás aún mejoran con más respuestas."),
    # ---- the character's page: what it asks for is now 10
    "Voices.Character.Text.Recognized": (
        "Their voice is recognized; 10 or more varied references work better. Suggestions learn from every answer: confirming one makes it a "
        "reference, and «No» says it is not this character.",
        "Ya se reconoce su voz; con 10 referencias variadas o más, mejor. Las sugerencias aprenden de cada respuesta: confirmar una la convierte en "
        "referencia, y «No» indica que no es este personaje."),
    "Voices.Character.Text.NeedsMore.One": (
        "{count} more reference and their voice is recognized; 10 or more varied ones work better. Until then, their phrases are not recognized or "
        "extracted as theirs.",
        "Le falta {count} referencia para que se reconozca su voz; con 10 variadas o más, mejor. Mientras le falte, sus frases no se reconocen ni se "
        "extraen como suyas."),
    "Voices.Character.Text.NeedsMore.Other": (
        "{count} more references and their voice is recognized; 10 or more varied ones work better. Until then, their phrases are not recognized or "
        "extracted as theirs.",
        "Le faltan {count} referencias para que se reconozca su voz; con 10 variadas o más, mejor. Mientras le falten, sus frases no se reconocen ni "
        "se extraen como suyas."),
    "Voices.Character.Text.None": (
        "Assign them at least {min} samples in «Samples to assign»; 10 or more varied references work better.",
        "Asígnale al menos {min} muestras en «Muestras por asignar»; con 10 referencias variadas o más, mejor."),
}

# What the box, the bar and the steps say in their place. With the forms of every language.
REMOVED = ("Voices.Entry.Missing", "Voices.Step.Automatic", "Voices.Meter.Decided", "Voices.Meter.DecidedShort", "Voices.Meter.StillLearning",
           "Voices.State.RecognizedLearned", "Extraction.Voice.StillLearning")


def is_removed(key):
    return any(key == name or key.startswith(name + ".") for name in REMOVED)


def remove():
    gone = 0
    for path in sorted(catalog.CATALOGS.glob("Strings*.resx")):
        raw = path.read_bytes()
        text = raw.decode("utf-8")
        kept = re.sub(r'[ \t]*<data name="([^"]+)" xml:space="preserve"><value>.*?</value></data>\r?\n',
                      lambda m: "" if is_removed(m.group(1)) else m.group(0), text, flags=re.S)
        if kept != text:
            gone += 1
            path.write_bytes(kept.encode("utf-8"))
    state = catalog.load_state()
    if any(is_removed(key) for entries in state.values() for key in entries):
        catalog.save_state({language: {k: v for k, v in entries.items() if not is_removed(k)} for language, entries in state.items()})
    return gone


if __name__ == "__main__":
    d307_strings.TEXT = TEXT
    print("Strings.resx changed:", d307_strings.add("Strings.resx", 0))
    print("Strings.es.resx changed:", d307_strings.add("Strings.es.resx", 1))
    print("catalogs with texts taken out:", remove())
