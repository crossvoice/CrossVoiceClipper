"""D317: automatic composition joins sentences of one scene; and D318: «Quitar el eco de la sala» in Ajustes → Procesado. Adds and corrects
their texts in the Desktop's English and Spanish catalogs (D10); the other languages' entries go in with catalog.py. The echo option's On and
Off are the volume's (Settings.Level.On and Settings.Level.Off).

Run from the repository root: python -I tools/localization/d317_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import d307_strings  # noqa: E402

# key: (English, Spanish)
TEXT = {
    # D317: composition
    "Settings.Composition.Text": (
        "When extraction ends, joins sentences each character says in one same scene into new lines for its categories; they reach the Library as "
        "doubtful. Each project can change it.",
        "Al terminar la extracción, une frases que cada personaje dice en una misma escena y hace otras nuevas para sus categorías; llegan a la "
        "Biblioteca como dudosas. Cada proyecto puede cambiarlo."),
    "Project.Composition.Text": (
        "When extraction ends, joins sentences each character says in one same scene into new lines for its categories; they reach the Library as "
        "doubtful.",
        "Al terminar la extracción, une frases que cada personaje dice en una misma escena y hace otras nuevas para sus categorías; llegan a la "
        "Biblioteca como dudosas."),
    "Clips.Composed.JoinPause": ("joined with a pause", "unida con una pausa"),
    "Clips.Composed.JoinWord": ("joined inside «{word}»", "unida dentro de «{word}»"),
    "Composer.Outcome.reads": ("Reads as one line", "Se lee como una sola frase"),
    "Composer.Outcome.fits": ("Fits this category", "Encaja en esta categoría"),
    "Composer.Outcome.noCategory": ("Fits none of the categories", "No encaja en ninguna categoría"),
    "Composer.Outcome.noisy": ("Too much noise behind the voice", "Demasiado ruido detrás de la voz"),
    "Composer.Outcome.join": ("The join would be heard", "Se notaría la unión"),
    "Composer.Outcome.heard": ("Listened to again, it does not say this", "Al volver a oírla, no dice esto"),
    # D318: the room's echo
    "Settings.Echo.Title": ("Remove the room's echo from clips", "Quitar el eco de la sala en los clips"),
    "Settings.Echo.Text": (
        "Clips cut from now on sound drier, as if recorded up close, so those from different places sound more alike. The ones you already have do "
        "not change. The first time, it downloads a 118 MB model.",
        "Los clips que se corten a partir de ahora suenan más secos, como grabados de cerca, y así se parecen más los de sitios distintos. Los que "
        "ya tienes no cambian. La primera vez descarga un modelo de 118 MB."),
    "Settings.Echo.Waiting": (
        "Its model is not on this PC yet. Until it is, clips are cut with their echo. The download is in Models.",
        "Su modelo aún no está en este PC. Hasta que esté, los clips se cortan con su eco. La descarga está en Modelos."),
    "Models.Echo.Name": ("Room echo", "Eco de la sala"),
    "Models.Echo.Text": ("Takes the room's echo out of the clips", "Quita el eco de la sala en los clips"),
}

GONE = ["Composer.Outcome.notFit"]


def remove(folder: Path) -> int:
    count = 0
    for path in sorted(folder.glob("Strings*.resx")):
        raw = path.read_bytes().decode("utf-8")
        new = raw
        for key in GONE:
            new = re.sub(r'[ \t]*<data name="' + re.escape(key) + r'"[^>]*>.*?</data>\r?\n', "", new, flags=re.S)
        if new != raw:
            path.write_bytes(new.encode("utf-8"))
            count += 1
    return count


if __name__ == "__main__":
    d307_strings.TEXT = TEXT
    print("Strings.resx changed:", d307_strings.add("Strings.resx", 0))
    print("Strings.es.resx changed:", d307_strings.add("Strings.es.resx", 1))
    print("catalogs without the old keys:", remove(Path("src/CrossVoiceClipper.Desktop/Localization")))
