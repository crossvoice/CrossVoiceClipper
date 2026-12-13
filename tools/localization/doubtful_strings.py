"""D240: a clip that waits for review is «dudoso» («doubtful»), not «pendiente» («pending»), everywhere in the interface; «Cobertura»
also shows each cell's doubtful real clips. Rewrites those texts in the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/doubtful_strings.py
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
    "Event.extraction.item_done": ("Source extracted: {name} ({published} published, {pending} doubtful)",
                                   "Fuente extraída: {name} ({published} publicados, {pending} dudosos)"),
    "Extraction.Noise.OffText": ("Clips with music or noise behind them will stay doubtful. It is turned on in Project settings.",
                                 "Los clips con música o ruido detrás quedarán como dudosos. Se activa en Ajustes del proyecto."),
    "Extraction.Explain.Pending": ("doubtful", "dudosos"),
    "Extraction.Row.Pending.One": ("1 doubtful", "1 dudoso"),
    "Extraction.Row.Pending.Other": ("{count} doubtful", "{count} dudosos"),
    "Clips.Filter.Pending": ("Doubtful {count}", "Dudosos {count}"),
    "Clips.State.Pending": ("● Doubtful", "● Dudoso"),
    "Clips.Empty.Text": ("Clips appear here when the extraction publishes them or leaves them doubtful.",
                         "Los clips aparecen aquí cuando la extracción los publica o los deja como dudosos."),
    "Extraction.Row.ReextractTooltip": ("Replaces its doubtful clips and keeps the published ones.",
                                        "Sustituye sus clips dudosos y conserva los publicados."),
    "Event.clip.reclassify_requested": ("Reclassification of doubtful clips requested", "Se pidió reclasificar los dudosos"),
    "Event.clip.reclassify_done": ("Doubtful clips reclassified", "Dudosos reclasificados"),
    "Clips.Menu.Reclassify": ("Reclassify the doubtful clips…", "Reclasificar los dudosos…"),
    "Clips.Notice.Recovered": ("Clip recovered: it is doubtful again.", "Clip recuperado: vuelve a estar dudoso."),
    "Clips.Due.Model": ("{count} doubtful clips were classified with {models}. The active model is {active}.",
                        "{count} dudosos se clasificaron con {models}. El modelo activo es {active}."),
    "Clips.Due.Category": ("{count} doubtful clips were classified with an older text of {categories}.",
                           "{count} dudosos se clasificaron con un texto anterior de {categories}."),
    "Clips.Reclassify.Question": ("Reclassify {count} doubtful clips?", "¿Reclasificar {count} dudosos?"),
    "Clips.Reclassify.Model": (
        "They were classified with {models}. They are classified again with {active}, with the same edges and character. The ones confirmed publish by themselves; the rest stay doubtful with their new reason. The ones you reviewed are not touched.",
        "Se clasificaron con {models}. Se vuelven a clasificar con {active}, con sus mismos bordes y personaje. Los que se confirmen se publican solos; los demás siguen dudosos con su nuevo motivo. Los que revisaste no se tocan."),
    "Clips.Reclassify.Category": (
        "Their category's text changed. They are classified again with {active}, with the same edges and character. The ones confirmed publish by themselves; the rest stay doubtful. The ones you reviewed are not touched.",
        "El texto de su categoría cambió. Se vuelven a clasificar con {active}, con sus mismos bordes y personaje. Los que se confirmen se publican solos; los demás siguen dudosos. Los que revisaste no se tocan."),
    "Clips.Reextract.KeepText": (
        "{kept} clips stay: {approved} approved or edited and {rejected} rejected. The {auto} automatic ones are made again ({published} published by themselves and {pending} doubtful).",
        "Se quedan {kept} clips: {approved} aprobados o editados y {rejected} rechazados. Se rehacen los {auto} automáticos ({published} publicados solos y {pending} dudosos)."),
    "Clips.Reextract.KeepVoiceText": (
        "{kept} of {name}'s clips stay: {approved} approved or edited and {rejected} rejected. Their {auto} automatic ones are made again ({published} published by themselves and {pending} doubtful), with the lines now recognized as theirs.",
        "Se quedan {kept} clips de {name}: {approved} aprobados o editados y {rejected} rechazados. Se rehacen sus {auto} automáticos ({published} publicados solos y {pending} dudosos), con las frases que ahora se reconocen como suyas."),
    "Export.Out.Pending": ("{n} doubtful clips stay out: only published clips are exported",
                           "{n} dudosos quedan fuera: solo se exportan los publicados"),
    "Export.Blocked.NoClipsOf": ("{name} has no published clips: {pending} doubtful wait for review in the Library.",
                                 "{name} no tiene clips publicados: {pending} dudosos esperan revisión en la Biblioteca."),
    "Settings.Composition.Text": (
        "Composes lines for each character and category when extraction ends; they reach the Library as doubtful. Each project can change it.",
        "Compone frases para cada personaje y categoría al terminar la extracción; llegan a la Biblioteca como dudosas. Cada proyecto puede cambiarlo."),
    "Project.Composition.Text": (
        "Composes lines for each character and category when extraction ends; they reach the Library as doubtful.",
        "Compone frases para cada personaje y categoría al terminar la extracción; llegan a la Biblioteca como dudosas."),
    "Extraction.Tile.ComposedNote": ("Arrive doubtful", "Llegan como dudosas"),
    "Extraction.Composition.Footnote": (
        "Composed lines are made at the end, from the inventory of the whole project, and reach the Library as doubtful.",
        "Las frases compuestas se hacen al final, con el inventario de todo el proyecto, y llegan a la Biblioteca como dudosas."),
    "Clips.Coverage.Legend": ("Real clips · +doubtful · +doubtful composed", "Clips reales · +dudosos · +compuestas dudosas"),
    "Clips.Coverage.Counts": ("{real} real · {doubtful} doubtful · {composed} composed", "{real} reales · {doubtful} dudosos · {composed} compuestas"),
    "Clips.Coverage.Note": (
        "Each cell: the character's published real clips in that category, its doubtful real clips and its doubtful composed lines. Click one to see them.",
        "Cada celda: los clips reales publicados del personaje en esa categoría, sus clips reales dudosos y sus frases compuestas dudosas. Pulsa una para verlas."),
    "Composer.Footnote": ("«To the Library» saves it as doubtful and without a category: you choose it when publishing it.",
                          "«A la Biblioteca» la guarda como dudosa y sin categoría: la eliges al publicarla."),
    "Composer.Saved": ("Sent to the Library, doubtful", "Enviada a la Biblioteca, como dudosa"),
    "Composer.Editor.SavedPending": ("Saved as doubtful and without a category", "Se guarda como dudosa y sin categoría"),
    "Tip.Composer.Library": ("Composed lines arrive doubtful; they are approved or rejected like any clip.",
                             "Las compuestas llegan como dudosas; se aprueban o rechazan como cualquier clip."),
    "Event.composer.restarted": ("{count} doubtful composed lines removed to compose them again",
                                 "Se quitaron {count} frases compuestas dudosas para componerlas de nuevo"),
    "Composer.Recompose.Text.One": (
        "The doubtful line of automatic composition is removed and others are composed. Approved and rejected lines, and the ones you sent from the Compositor, stay. Real clips are not touched.",
        "Se quita la frase compuesta dudosa de la composición automática y se componen otras. Las aprobadas, las rechazadas y las que enviaste desde el Compositor se quedan. Los clips reales no se tocan."),
    "Composer.Recompose.Text.Other": (
        "The {count} doubtful lines of automatic composition are removed and others are composed. Approved and rejected lines, and the ones you sent from the Compositor, stay. Real clips are not touched.",
        "Se quitan las {count} frases compuestas dudosas de la composición automática y se componen otras. Las aprobadas, las rechazadas y las que enviaste desde el Compositor se quedan. Los clips reales no se tocan."),
    "Extraction.Composition.RecomposeAll": ("Every character ({count} doubtful)", "Todos los personajes ({count} dudosas)"),
    "Extraction.Composition.RecomposeOne": ("{name} ({count} doubtful)", "{name} ({count} dudosas)"),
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
