"""D319: the lines joined inside a scene in the Compositor's inventory. Adds their texts to the Desktop's English and Spanish catalogs (D10); the
other languages' entries go in with catalog.py. How each line is joined is said with D317's texts (Clips.Composed.JoinPause and JoinWord).

Run from the repository root: python -I tools/localization/d319_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import d307_strings  # noqa: E402

# key: (English, Spanish)
TEXT = {
    "Composer.Inventory.UsableJoined": (
        "Only what can be montaged: {whole} whole lines, {runs} runs, {joined} joined",
        "Solo lo que se puede montar: {whole} frases enteras, {runs} tramos, {joined} unidas"),
    "Composer.Inventory.Sort.Joined": ("joined first", "unidas primero"),
    "Composer.Outcome.inventory": ("Added to the Compositor's inventory", "Añadida al inventario del Compositor"),
}

if __name__ == "__main__":
    d307_strings.TEXT = TEXT
    print("Strings.resx changed:", d307_strings.add("Strings.resx", 0))
    print("Strings.es.resx changed:", d307_strings.add("Strings.es.resx", 1))
