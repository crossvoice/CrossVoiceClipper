"""Adds D235's interface text (170 C: a folder's files that left it, the filter, the selection and its bar, and «Quitar del
proyecto» with its choice) to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/sources_gone_strings.py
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
    "Sources.Gone.Notice.One": ("● {count} no longer in the folder", "● {count} ya no está en la carpeta"),
    "Sources.Gone.Notice.Other": ("● {count} no longer in the folder", "● {count} ya no están en la carpeta"),
    "Sources.Filter.Label": ("Show the episodes", "Mostrar los episodios"),
    "Sources.Filter.All": ("All {count}", "Todos {count}"),
    "Sources.Filter.InFolder": ("In the folder {count}", "En la carpeta {count}"),
    "Sources.Filter.Gone": ("No longer there {count}", "Ya no están {count}"),
    "Sources.Filter.Excluded": ("Excluded {count}", "Excluidos {count}"),
    "Sources.Filter.Empty": ("No episode here.", "Ningún episodio aquí."),
    "Sources.Select.All": ("Select every episode shown", "Seleccionar todos los episodios mostrados"),
    "Sources.Select.Item": ("Select {name}", "Seleccionar {name}"),
    "Sources.Select.Hint": ("Shift+click selects a range", "Mayús+clic selecciona un intervalo"),
    "Sources.Item.Gone": ("No longer in the folder", "Ya no está en la carpeta"),
    "Sources.Item.Excluded": ("Excluded", "Excluido"),
    "Sources.Bulk.Selected.One": ("{count} selected", "{count} seleccionado"),
    "Sources.Bulk.Selected.Other": ("{count} selected", "{count} seleccionados"),
    "Sources.Bulk.Counts": ("{phrases} phrases · {clips} clips · {composed} composed", "{phrases} frases · {clips} clips · {composed} compuestas"),
    "Sources.Bulk.Keep": ("Keep and stop telling me", "Mantener y no avisar más"),
    "Sources.Bulk.Exclude": ("Exclude from the project…", "Excluir del proyecto…"),
    "Sources.Bulk.Include": ("Include again", "Incluir de nuevo"),
    "Sources.Bulk.Remove": ("Remove from the project…", "Quitar del proyecto…"),
    "Sources.Bulk.Help": (
        "Exclude: they stop being used and are not copied again if they come back to the folder; their phrases and clips are kept. "
        "Remove: deletes them from the project.",
        "Excluir: deja de usarlos y no los vuelve a copiar si vuelven a la carpeta; sus frases y clips se guardan. "
        "Quitar: los borra del proyecto."),
    "Sources.Exclude.Caption": ("Exclude from the project", "Excluir del proyecto"),
    "Sources.Exclude.Question.One": ("Exclude {count} episode from the project?", "¿Excluir {count} episodio del proyecto?"),
    "Sources.Exclude.Question.Other": ("Exclude {count} episodes from the project?", "¿Excluir {count} episodios del proyecto?"),
    "Sources.Exclude.Text": (
        "Clipper stops using them: they are not prepared or extracted, their voices do not count, and they are not copied again if "
        "they come back to the folder. Their phrases and clips are kept, and you can include them again.",
        "Clipper deja de usarlos: no se preparan ni se extraen, sus voces no cuentan y no se vuelven a copiar si vuelven a la carpeta. "
        "Sus frases y clips se guardan, y puedes incluirlos de nuevo."),
    "Sources.Exclude.Action": ("Exclude", "Excluir"),
    "Sources.RemoveItems.Caption": ("Remove from the project", "Quitar del proyecto"),
    "Sources.RemoveItems.GoneTitle.One": ("{count} episode is no longer in the folder", "{count} episodio ya no está en la carpeta"),
    "Sources.RemoveItems.GoneTitle.Other": ("{count} episodes are no longer in the folder", "{count} episodios ya no están en la carpeta"),
    "Sources.RemoveItems.Title.One": ("Remove {count} episode from the project?", "¿Quitar {count} episodio del proyecto?"),
    "Sources.RemoveItems.Title.Other": ("Remove {count} episodes from the project?", "¿Quitar {count} episodios del proyecto?"),
    "Sources.RemoveItems.Range": ("{first}–{last}", "{first}–{last}"),
    "Sources.RemoveItems.GoneText.One": (
        "{names} left «{source}». Clipper still keeps its audio. It has {phrases} phrases, {clips} clips ({published} published) "
        "and {composed} composed lines with pieces of it.",
        "{names} salió de «{source}». Clipper aún guarda su audio. Tiene {phrases} frases, {clips} clips ({published} publicados) "
        "y {composed} frases compuestas con piezas suyas."),
    "Sources.RemoveItems.GoneText.Other": (
        "{names} left «{source}». Clipper still keeps their audio. They have {phrases} phrases, {clips} clips ({published} published) "
        "and {composed} composed lines with pieces of theirs.",
        "{names} salieron de «{source}». Clipper aún guarda su audio. Tienen {phrases} frases, {clips} clips ({published} publicados) "
        "y {composed} frases compuestas con piezas suyas."),
    "Sources.RemoveItems.Text.One": (
        "{names}, of «{source}». It has {phrases} phrases, {clips} clips ({published} published) and {composed} composed lines with pieces of it.",
        "{names}, de «{source}». Tiene {phrases} frases, {clips} clips ({published} publicados) y {composed} frases compuestas con piezas suyas."),
    "Sources.RemoveItems.Text.Other": (
        "{names}, of «{source}». They have {phrases} phrases, {clips} clips ({published} published) and {composed} composed lines with pieces "
        "of theirs.",
        "{names}, de «{source}». Tienen {phrases} frases, {clips} clips ({published} publicados) y {composed} frases compuestas con piezas "
        "suyas."),
    "Sources.RemoveItems.Counting": ("Counting what they hold…", "Contando lo que tienen…"),
    "Sources.RemoveItems.Keep.One": ("Keep it in the project", "Mantenerlo en el proyecto"),
    "Sources.RemoveItems.Keep.Other": ("Keep them in the project", "Mantenerlos en el proyecto"),
    "Sources.RemoveItems.KeepGoneText": (
        "They stay as they are. They are marked as out of the folder and I will not ask you again.",
        "Siguen como hasta ahora. Se marcan como fuera de la carpeta y no te lo vuelvo a preguntar."),
    "Sources.RemoveItems.KeepText": ("They stay as they are.", "Siguen como hasta ahora."),
    "Sources.RemoveItems.Remove.One": ("Remove it from the project", "Quitarlo del proyecto"),
    "Sources.RemoveItems.Remove.Other": ("Remove them from the project", "Quitarlos del proyecto"),
    "Sources.RemoveItems.RemoveText": (
        "Their audio copy, their phrases and their clips, published ones too, are deleted, and so are the composed lines that use "
        "their pieces. Your voice references from other episodes do not change. This cannot be undone.",
        "Se borran su copia de audio, sus frases y sus clips, también los publicados, y las compuestas que usan sus piezas. Tus "
        "referencias de voz de otros episodios no cambian. No se puede deshacer."),
    "Sources.RemoveItems.Apply": ("Apply", "Aplicar"),
    "Event.source.items_gone": ("{count} files are no longer in the watched folder «{source}»",
                                "{count} archivos ya no están en la carpeta vigilada «{source}»"),
    "Event.source.items_kept": ("{count} files of «{name}» no longer in the folder kept without a notice",
                                "{count} archivos de «{name}» que ya no están en la carpeta se mantienen sin aviso"),
    "Event.source.items_excluded": ("{count} files of «{name}» excluded from the project", "{count} archivos de «{name}» excluidos del proyecto"),
    "Event.source.items_included": ("{count} files of «{name}» included again", "{count} archivos de «{name}» incluidos de nuevo"),
    "Event.source.items_removed": ("{count} files of «{name}» removed from the project, with {composed} composed lines",
                                   "{count} archivos de «{name}» quitados del proyecto, con {composed} frases compuestas"),
    "Tip.Sources.Gone": ("A «No longer there» filter and multiple selection: keep, exclude or remove several at once.",
                         "Un filtro «Ya no están» y la selección múltiple: mantener, excluir o quitar varios a la vez."),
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
