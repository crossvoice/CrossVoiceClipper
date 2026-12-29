"""D322: «Solo volver a cortar» in the dialog that extracts a whole Library again. Adds its texts to the Desktop's English and Spanish catalogs (D10);
the other languages' entries go in with catalog.py.

Run from the repository root: python -I tools/localization/d322_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import d307_strings  # noqa: E402

# key: (English, Spanish)
TEXT = {
    "Clips.Reextract.Recut": ("Only cut again", "Solo volver a cortar"),
    "Clips.Reextract.RecutText": (
        "The clips keep their text, their category and your decision. The ones you cut by hand, the rejected ones and the composed ones don't change. "
        "The cut they have now is not kept.",
        "Los clips se quedan con su texto, su categoría y tu decisión. Los que cortaste a mano, los rechazados y los compuestos no cambian. "
        "El corte que tienen ahora no se guarda."),
    "Clips.Reextract.RecutModel": (
        "Nothing is extracted again and the language model is not used: only where each clip starts and ends changes.",
        "No se extrae nada otra vez ni se usa el modelo de lenguaje: solo cambia dónde empieza y dónde acaba cada clip."),
    "Clips.Reextract.RecutAction": ("Cut again", "Volver a cortar"),
    "Event.clip.library_recut": ("A Library's clips are being cut again", "Se vuelven a cortar los clips de una Biblioteca"),
    "Event.clip.recut": ("Clips cut again: {name} ({changed} of {clips} changed)", "Clips vueltos a cortar: {name} (cambian {changed} de {clips})"),
}

if __name__ == "__main__":
    d307_strings.TEXT = TEXT
    print("Strings.resx changed:", d307_strings.add("Strings.resx", 0))
    print("Strings.es.resx changed:", d307_strings.add("Strings.es.resx", 1))
