"""Adds slice S8's interface text to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/s8_strings.py
Keys already present are left as they are, except the ones in CHANGED, whose text is replaced. Running it again changes
nothing. The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- errors (typed codes)
    "Error.export.profile_not_found.Title": ("The export profile no longer exists", "El perfil de exportación ya no existe"),
    "Error.export.profile_not_found.Help": ("It may have been deleted. The list has been updated.", "Puede que se haya eliminado. La lista se ha actualizado."),
    "Error.export.profile_name_empty.Title": ("The profile needs a name", "El perfil necesita un nombre"),
    "Error.export.profile_name_empty.Help": ("Write a name for the profile.", "Escribe un nombre para el perfil."),
    "Error.export.profile_name_too_long.Title": ("The name is too long", "El nombre es demasiado largo"),
    "Error.export.profile_name_too_long.Help": ("Use at most {max} characters.", "Usa como máximo {max} caracteres."),
    "Error.export.profile_name_taken.Title": ("That name is already used", "Ese nombre ya se usa"),
    "Error.export.profile_name_taken.Help": ("Another profile is called «{name}» or exports to a folder with the same name. Choose another name.",
                                             "Otro perfil se llama «{name}» o exporta a una carpeta con el mismo nombre. Elige otro nombre."),
    "Error.export.profile_read_only.Title": ("Built-in profiles can't be changed", "Los perfiles de serie no se pueden cambiar"),
    "Error.export.profile_read_only.Help": ("Duplicate it to change its format or quality.", "Duplícalo para cambiar el formato o la calidad."),
    "Error.export.profile_invalid.Title": ("That profile can't be saved", "Ese perfil no se puede guardar"),
    "Error.export.profile_invalid.Help": ("Check its format, quality and sample rate.", "Revisa su formato, calidad y frecuencia."),
    "Error.export.folder_unavailable.Title": ("The export folder isn't available", "La carpeta de exportación no está disponible"),
    "Error.export.folder_unavailable.Help": ("Clipper can't create or write «{path}». Connect its drive or choose another folder. Nothing changed.",
                                             "Clipper no puede crear ni escribir «{path}». Conecta su unidad o elige otra carpeta. Nada cambió."),
    "Error.export.blocked.Title": ("This export can't start", "Esta exportación no puede empezar"),
    "Error.export.blocked.Help": ("Check that the character has published clips and that no other export is running.",
                                  "Comprueba que el personaje tiene clips publicados y que no hay otra exportación en marcha."),
    "Error.export.name_taken.Title": ("A file you added has the name of a clip", "Un archivo tuyo tiene el nombre de un clip"),
    "Error.export.name_taken.Help": ("«{name}» was not written by Clipper, so it is never replaced. Move or rename it and export again. Nothing changed.",
                                     "«{name}» no lo escribió Clipper, así que nunca se reemplaza. Muévelo o renómbralo y vuelve a exportar. Nada cambió."),
    "Error.export.disk_full.Title": ("The disk is full", "El disco está lleno"),
    "Error.export.disk_full.Help": ("Free some space or choose an export folder on another drive. Nothing changed.",
                                    "Libera espacio o elige una carpeta de exportación en otra unidad. Nada cambió."),
    "Error.export.failed.Title": ("The export couldn't be written", "No se pudo escribir la exportación"),
    "Error.export.failed.Help": ("Nothing in the destination changed; the details are in the diagnostics.",
                                 "Nada cambió en el destino; los detalles están en los diagnósticos."),
    "Error.export.profile_name_invalid.Title": ("Windows can't use that name", "Windows no puede usar ese nombre"),
    "Error.export.profile_name_invalid.Help": ("«{name}» is reserved for devices (like CON or NUL). Choose another name.",
                                               "«{name}» está reservado para dispositivos (como CON o NUL). Elige otro nombre."),
    "Error.export.folder_in_library.Title": ("The export folder can't be in the library", "La carpeta de exportación no puede estar en la Biblioteca"),
    "Error.export.folder_in_library.Help": ("Exports would mix with the projects. Choose a folder outside the library.",
                                            "Las exportaciones se mezclarían con los proyectos. Elige una carpeta fuera de la Biblioteca."),
    "Error.export.file_in_use.Title": ("A file of the export is open in another program", "Un archivo de la exportación está abierto en otro programa"),
    "Error.export.file_in_use.Help": ("Close «{name}» (for example in Excel or a player) and export again. Nothing changed.",
                                      "Cierra «{name}» (por ejemplo en Excel o en un reproductor) y vuelve a exportar. Nada cambió."),
    "Error.export.incomplete.Title": ("The export stopped halfway", "La exportación se detuvo a medias"),
    "Error.export.incomplete.Help": ("Export again to finish the folder. Files Clipper didn't write were not touched; the details are in the diagnostics.",
                                     "Vuelve a exportar para terminar la carpeta. Los archivos que no escribió Clipper no se tocaron; los detalles están en los diagnósticos."),
    "Error.export.tools_missing.Title": ("FFmpeg isn't installed yet", "FFmpeg aún no está instalado"),
    "Error.export.tools_missing.Help": ("It comes with the models: finish their download in Models and export again. A WAV 48 kHz export works without it.",
                                        "Llega con los modelos: termina su descarga en Modelos y vuelve a exportar. Una exportación WAV 48 kHz funciona sin él."),

    # ---------------------------------------------------------------- diagnostics events
    "Event.export.done": ("Export finished", "Exportación terminada"),
    "Event.export.cancelled": ("Export cancelled", "Exportación cancelada"),
    "Event.export.profile_created": ("Export profile created", "Perfil de exportación creado"),
    "Event.export.profile_changed": ("Export profile changed", "Perfil de exportación cambiado"),
    "Event.export.profile_deleted": ("Export profile deleted", "Perfil de exportación eliminado"),
    "Event.export.folder_changed": ("Export folder changed", "Carpeta de exportación cambiada"),
    "Event.export.file_untouched": ("A file changed outside Clipper was left as it is", "Se dejó como estaba un archivo cambiado fuera de Clipper"),

    # ---------------------------------------------------------------- project tab and settings
    "Project.Tab.Export": ("Export", "Exportación"),
    "Settings.Exports.Title": ("Export folder", "Carpeta de exportación"),
    "Settings.Exports.Text": ("Inside, a folder per project and another per profile. Changing it doesn't move what was exported.",
                              "Dentro, una carpeta por proyecto y otra por perfil. Cambiarla no mueve lo ya exportado."),
    "Settings.Exports.Default": ("The default folder; it is created with the first export. Inside, a folder per project and another per profile.",
                                 "La carpeta por defecto; se crea con la primera exportación. Dentro, una carpeta por proyecto y otra por perfil."),
    "Settings.Exports.Change": ("Change…", "Cambiar…"),

    # ---------------------------------------------------------------- profiles and formats
    "Export.Target.Folder": ("Audio folder", "Carpeta de audio"),
    "Export.Target.Cvo": ("CrossVoice Overlay (.cvo)", "CrossVoice Overlay (.cvo)"),
    "Export.Quality.Lossless": ("Lossless", "Sin pérdida"),
    "Export.Quality.Overlay": ("Overlay's parameters", "Parámetros de Overlay"),
    "Export.Quality.Kbps": ("{n} kbps", "{n} kbps"),
    "Export.Mono": ("mono", "mono"),
    "Export.Profile.CvoSummary": (".cvo · one character · Opus like Overlay", ".cvo · un personaje · Opus como Overlay"),
    "Export.Profile.FolderSummary": ("Audio folder · {format} · {quality} · {rate}", "Carpeta de audio · {format} · {quality} · {rate}"),
    "Export.Profile.CvoFormat": ("Opus · Overlay's parameters · 48 kHz mono", "Opus · Parámetros de Overlay · 48 kHz mono"),
    "Export.Profile.BuiltIn": ("Built-in", "De serie"),
    "Export.Profile.Yours": ("Yours", "Tuyo"),
    "Export.Format.wav": ("WAV", "WAV"),
    "Export.Format.wav.Text": ("Lossless", "Sin pérdida"),
    "Export.Format.flac": ("FLAC", "FLAC"),
    "Export.Format.flac.Text": ("Lossless, smaller", "Sin pérdida, más pequeño"),
    "Export.Format.opus": ("Opus", "Opus"),
    "Export.Format.opus.Text": ("Light, ideal for voice", "Ligero, ideal para voz"),
    "Export.Format.mp3": ("MP3", "MP3"),
    "Export.Format.mp3.Text": ("Works everywhere", "Compatible con todo"),
    "Export.Format.vorbis": ("OGG Vorbis", "OGG Vorbis"),
    "Export.Format.vorbis.Text": ("Games and engines", "Juegos y motores"),
    "Export.Format.aac": ("AAC (.m4a)", "AAC (.m4a)"),
    "Export.Format.aac.Text": ("Apple and phones", "Apple y móviles"),

    # ---------------------------------------------------------------- the profiles page (82 B)
    "Export.Profiles.Eyebrow": ("GLOBAL MANAGEMENT", "GESTIÓN GLOBAL"),
    "Export.Profiles.Title": ("Export profiles", "Perfiles de exportación"),
    "Export.Profiles.Subtitle": ("How your clips go out to Overlay or other applications. They are saved in {folder}",
                                 "Cómo salen tus clips hacia Overlay u otras aplicaciones. Se guardan en {folder}"),
    "Export.Profiles.ChangeInSettings": ("Change in Settings", "Cambiar en Ajustes"),
    "Export.Profiles.New": ("New profile", "Nuevo perfil"),
    "Export.Profiles.Column.Profile": ("Profile", "Perfil"),
    "Export.Profiles.Column.Target": ("Target", "Destino"),
    "Export.Profiles.Column.Format": ("Format and quality", "Formato y calidad"),
    "Export.Profiles.Column.LastUse": ("Last use", "Último uso"),
    "Export.Profiles.Edit": ("Edit", "Editar"),
    "Export.Profiles.Duplicate": ("Duplicate", "Duplicar"),
    "Export.Profiles.Note": ("Built-in profiles can't be edited: duplicate them to change the format or the quality. File names are always Character_categoryN_text, and audio folders always get their catalog in JSON and CSV.",
                             "Los perfiles de serie no se editan: duplícalos para cambiar el formato o la calidad. Los nombres de archivo son siempre Personaje_categoríaN_texto, y las carpetas de audio llevan siempre su catálogo en JSON y CSV."),

    # ---------------------------------------------------------------- the profile dialog
    "Export.Edit.New.Caption": ("New export profile", "Nuevo perfil de exportación"),
    "Export.Edit.Duplicate.Caption": ("Duplicate export profile", "Duplicar perfil de exportación"),
    "Export.Edit.Edit.Caption": ("Edit export profile", "Editar perfil de exportación"),
    "Export.Edit.CopyName": ("{name} copy", "{name} copia"),
    "Export.Edit.Name": ("Name", "Nombre"),
    "Export.Edit.Target": ("Target", "Destino"),
    "Export.Edit.Format": ("Format", "Formato"),
    "Export.Edit.Quality": ("Quality", "Calidad"),
    "Export.Edit.Rate": ("Sample rate", "Frecuencia"),
    "Export.Edit.Channels": ("Channels", "Canales"),
    "Export.Edit.Mono": ("Mono, like the clips", "Mono, como los clips"),
    "Export.Edit.CvoNote": ("A .cvo always holds one character on one page, in the Classic style, with Overlay's own Opus. Shortcuts and appearance are completed in Overlay.",
                            "Un .cvo lleva siempre un personaje en una página, con el estilo Classic y el Opus de Overlay. Los atajos y la apariencia se completan en Overlay."),
    "Export.Edit.Names": ("File names", "Nombres de archivo"),
    "Export.Edit.NamesText": ("Character_categoryN_text{ext} · for example Mando_follow3_stay_close{ext}", "Personaje_categoríaN_texto{ext} · por ejemplo Mando_follow3_stay_close{ext}"),
    "Export.Edit.NamesCvo": ("Character.cvo; each variant is named like its file: Mando_follow3_stay_close", "Personaje.cvo; cada variante se llama como su archivo: Mando_follow3_stay_close"),
    "Export.Edit.Catalog": ("Catalog", "Catálogo"),
    "Export.Edit.CatalogText": ("Always JSON and CSV: file, character, category, text, translation, source, start and end, duration, approval, model, date and fingerprint.",
                                "Siempre JSON y CSV: archivo, personaje, categoría, texto, traducción, fuente, inicio y fin, duración, aprobación, modelo, fecha y huella."),
    "Export.Edit.Create": ("Create", "Crear"),
    "Export.Edit.Save": ("Save", "Guardar"),
    "Export.Edit.Delete": ("Delete", "Eliminar"),
    "Export.Delete.Caption": ("Delete export profile", "Eliminar perfil de exportación"),
    "Export.Delete.Question": ("Delete «{name}»?", "¿Eliminar «{name}»?"),
    "Export.Delete.Consequence": ("The folders it exported stay where they are.", "Las carpetas que exportó se quedan donde están."),

    # ---------------------------------------------------------------- the Export tab (81 B)
    "Export.Profile": ("Export profile", "Perfil de exportación"),
    "Export.Character": ("Character", "Personaje"),
    "Export.Characters": ("Characters", "Personajes"),
    "Export.AllCharacters": ("every character", "todos los personajes"),
    "Export.AllCharacters.Count": ("Every character · {n} published", "Todos los personajes · {n} publicados"),
    "Export.CharacterOption": ("{name} · {n} published", "{name} · {n} publicados"),
    "Export.Destination": ("Destination", "Destino"),
    "Export.Folder.Change": ("Change", "Cambiar"),
    "Export.Folder.Pick": ("Choose the export folder", "Elige la carpeta de exportación"),
    "Export.FolderNote": ("The export folder is chosen in Settings and serves every project.", "La carpeta de exportación se elige en Ajustes y sirve para todos los proyectos."),
    "Export.Preview.Title": ("What will be generated", "Lo que se generará"),
    "Export.Page.Meta": ("Page 1 of 1 · Classic", "Página 1 de 1 · Classic"),
    "Export.Page.Note": ("Each category is a voiceline and its clips are its variants; an empty voiceline can be filled in Overlay. Overlay decides how they play.",
                         "Cada categoría es una voiceline y sus clips, sus variantes; una voiceline vacía se puede llenar en Overlay. Overlay decide cómo se reproducen."),
    "Export.Generated": ("Will be generated", "Se generará"),
    "Export.Generated.Cvo": ("{file} · 1 page · {voicelines} voicelines · {variants} variants", "{file} · 1 página · {voicelines} voicelines · {variants} variantes"),
    "Export.Generated.CvoText": ("Opus like Overlay · Classic style · no shortcuts", "Opus como Overlay · estilo Classic · sin atajos"),
    "Export.Generated.Folder": ("{files} · {format}", "{files} · {format}"),
    "Export.Generated.FolderText": ("{quality} · {rate} mono, with catalog.json and catalog.csv", "{quality} · {rate} mono, con catalog.json y catalog.csv"),
    "Export.Files.One": ("1 file", "1 archivo"),
    "Export.Files.Other": ("{count} files", "{count} archivos"),
    "Export.Folder.First": ("A folder exported for the first time. Exporting again later keeps it equal to the Library: each clip keeps its name and number.",
                            "Una carpeta que se exporta por primera vez. Si vuelves a exportar, queda igual que la Biblioteca: cada clip conserva su nombre y número."),
    "Export.Out.Title": ("STAYS OUT OR EMPTY", "QUEDA FUERA O VACÍO"),
    "Export.Out.Empty": ("{n} empty voicelines ({names}…) to fill in Overlay", "{n} voicelines vacías ({names}…) para llenar en Overlay"),
    "Export.Out.Long": ("{n} clips over 10 s: Overlay will ask to trim them after the import", "{n} clips de más de 10 s: Overlay pedirá recortarlos al importar"),
    "Export.Out.Pending": ("{n} pending clips stay out: only published clips are exported", "{n} pendientes quedan fuera: solo se exportan los publicados"),
    "Export.Out.Categories": ("{n} published clips of categories switched off or removed stay out", "{n} clips publicados de categorías desactivadas o quitadas quedan fuera"),
    "Export.Sync.Title": ("Compared with what you exported {when}", "Comparado con lo que exportaste {when}"),
    "Export.Sync.Added": ("new clips", "clips nuevos"),
    "Export.Sync.Changed": ("clips you edited, written again with the same number", "clips que editaste: se reescriben con su mismo número"),
    "Export.Sync.Removed": ("no longer published: they go to the Recycle Bin", "ya no están publicados: van a la Papelera"),
    "Export.Sync.Same": ("stay the same", "siguen igual"),
    "Export.Sync.Untouched": ("changed outside Clipper: left as they are", "cambiados fuera de Clipper: se dejan como están"),
    "Export.Sync.Note": ("Files Clipper didn't write are never touched.", "Los archivos que no escribió Clipper no se tocan nunca."),
    "Export.Action": ("Export", "Exportar"),
    "Export.Action.Cvo": ("Export {file}", "Exportar {file}"),
    "Export.Action.Folder": ("Export {files}", "Exportar {files}"),
    "Export.OpenFolder": ("Open the folder", "Abrir la carpeta"),
    "Export.CopyPath": ("Copy path", "Copiar ruta"),
    "Export.Retry": ("Retry", "Reintentar"),
    "Export.Replaces.Cvo": ("Replaces the {file} of {when}", "Reemplaza el {file} de {when}"),
    "Export.Replaces.Folder": ("Updates the folder exported {when}", "Actualiza la carpeta exportada {when}"),
    "Export.Blocked.NoClips": ("There are no published clips to export.", "No hay clips publicados que exportar."),
    "Export.Blocked.NoClipsOf": ("{name} has no published clips: {pending} wait for review in the Library.",
                                 "{name} no tiene clips publicados: {pending} esperan revisión en la Biblioteca."),
    "Export.Blocked.NoCharacter": ("A .cvo needs a character: the project has none yet.", "Un .cvo necesita un personaje: el proyecto aún no tiene."),
    "Export.Blocked.Exporting": ("Another export is running; this one can start when it ends.", "Hay otra exportación en marcha; esta podrá empezar cuando termine."),
    "Export.Blocked.Profile": ("That profile no longer exists.", "Ese perfil ya no existe."),
    "Export.Blocked.Names": ("A file of another character would get the same name: rename a character or a category, or export every character.",
                             "Un archivo de otro personaje tendría el mismo nombre: renombra un personaje o una categoría, o exporta todos los personajes."),
    "Export.Running.Title": ("Exporting {name}", "Exportando {name}"),
    "Export.Running.Count": ("{done} of {total}", "{done} de {total}"),
    "Export.Running.Opus": ("Encoding in Opus", "Codificando en Opus"),
    "Export.Running.Files": ("Writing the files", "Escribiendo los archivos"),
    "Export.Running.Cancel": ("Cancelling leaves the folder as it was: new files are written apart and put in place at the end.",
                              "Cancelar deja la carpeta como estaba: lo nuevo se escribe aparte y se cambia al terminar."),
    "Export.Done.Title": ("{name} ready", "{name} listo"),
    "Export.Done.Cvo": ("{voicelines} voicelines · {variants} variants · {size}", "{voicelines} voicelines · {variants} variantes · {size}"),
    "Export.Done.Folder": ("{files} · {size}", "{files} · {size}"),
    "Export.Done.Sync": ("{added} new · {changed} written again · {removed} to the Recycle Bin · {same} the same",
                         "{added} nuevos · {changed} reescritos · {removed} a la Papelera · {same} igual"),
    "Export.Done.CvoHint": ("In Overlay, import the file: it appears as a new Profile and opens in the Workspace so you can add shortcuts and appearance. Importing it again creates another Profile; it doesn't update the previous one.",
                            "En Overlay, importa el archivo: aparece como un Profile nuevo y se abre en el Workspace para que le pongas atajos y apariencia. Si lo importas otra vez, Overlay crea otro Profile; no actualiza el anterior."),
    "Export.Cancelled": ("Export cancelled: the destination is as it was.", "Exportación cancelada: el destino está como estaba."),
    "Export.History.Title": ("PREVIOUS EXPORTS", "EXPORTACIONES ANTERIORES"),
    "Export.History.Cvo": ("{profile} · {name}.cvo", "{profile} · {name}.cvo"),
    "Export.History.Folder": ("{profile} · {who}", "{profile} · {who}"),
    "Export.History.CvoResult": ("{voicelines} voicelines · {variants} variants", "{voicelines} voicelines · {variants} variantes"),

    # ---------------------------------------------------------------- tips
    "Tip.16": ("A .cvo holds one character; for another character, export another .cvo.", "El .cvo lleva un personaje; para otro personaje, exporta otro .cvo."),
}

# Keys whose text changed after they were added: their value is replaced (the .cvo row's capital, after the first render).
CHANGED: list[str] = ["Export.Profile.CvoFormat"]


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    for key in CHANGED:
        value = escape(TEXT[key][index])
        pattern = re.compile(r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>).*?(</value></data>)')
        text = pattern.sub(lambda m: m.group(1) + value + m.group(2), text)
    lines = []
    for key, values in TEXT.items():
        if f'name="{key}"' in text:
            continue
        value = escape(values[index])
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
    if lines:
        marker = "</root>"
        position = text.rindex(marker)
        text = text[:position] + newline.join(lines) + newline + text[position:]
    bom = path.read_bytes().startswith(b"\xef\xbb\xbf")
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines)


if __name__ == "__main__":
    print("Strings.resx added:", add("Strings.resx", 0))
    print("Strings.es.resx added:", add("Strings.es.resx", 1))
