"""D316: «Igualar el tono de los clips» in Ajustes → Procesado. Adds its texts to the Desktop's English and Spanish catalogs (D10); the other
languages' entries go in with catalog.py. Its On and Off are the volume's (Settings.Level.On and Settings.Level.Off).

Run from the repository root: python -I tools/localization/d316_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import d307_strings  # noqa: E402

# key: (English, Spanish)
TEXT = {
    "Settings.Tone.Title": ("Even out the tone of clips", "Igualar el tono de los clips"),
    "Settings.Tone.Text": (
        "Clips of the same character sound more alike when they come from different scenes, one thin and another boomy, in the Library and when "
        "exported. It does not remove a room's echo. The original audio does not change: switched off, clips sound again as they were cut.",
        "Los clips de un mismo personaje suenan más parecidos entre sí cuando salen de escenas distintas, unas agudas y otras graves, en la "
        "Biblioteca y al exportarlos. No quita el eco de la sala. El audio original no cambia: al desactivarlo vuelven a sonar como se cortaron."),
}


if __name__ == "__main__":
    d307_strings.TEXT = TEXT
    print("Strings.resx changed:", d307_strings.add("Strings.resx", 0))
    print("Strings.es.resx changed:", d307_strings.add("Strings.es.resx", 1))
