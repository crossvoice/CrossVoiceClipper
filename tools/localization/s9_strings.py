"""Adds slice S9's interface text to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/s9_strings.py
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
    # ---------------------------------------------------------------- errors and events (typed codes)
    "Error.clip.disk_full.Title": ("There is no space on {drive} to save the clip", "No hay espacio en {drive} para guardar el clip"),
    "Error.clip.disk_full.Help": ("Free some space and try again. Nothing changed.", "Libera espacio y vuelve a intentarlo. Nada ha cambiado."),
    "Error.desktop.background_failed.Title": ("Something went wrong", "Algo ha fallado"),
    "Error.desktop.background_failed.Help": ("Clipper is still working. The details are in the diagnostics.",
                                             "Clipper sigue funcionando. Los detalles están en el diagnóstico."),
    "Event.retention.done": ("Clean-up in {path}: {edits} edits older than 7 days and {files} files nothing used",
                             "Limpieza en {path}: {edits} ediciones de más de 7 días y {files} archivos que ya no se usaban"),
    "Event.retention.failed": ("The clean-up of {path} did not finish; it is tried again later",
                               "La limpieza de {path} no terminó; se intentará otra vez"),
    "Event.project.restored": ("The project «{name}» got its folder's name back", "El proyecto «{name}» ha recuperado el nombre de su carpeta"),
    "Event.diagnostics.day_full": ("Today's diagnostics reached their limit; what followed today was not written",
                                   "El diagnóstico de hoy llegó a su límite; lo que siguió hoy no se anotó"),
    "Event.library.move_recovered": ("The interrupted library move from {from} to {to} was put right",
                                     "Se arregló el traslado interrumpido de la biblioteca de {from} a {to}"),
    "Event.desktop.playback_failed": ("The audio could not be played", "No se pudo reproducir el audio"),

    # ---------------------------------------------------------------- diagnostics at the action (sheet 93 case 3)
    "Diagnostics.Word": ("diagnostic", "diagnóstico"),
    "Error.SeeDiagnostics": ("View diagnostics", "Ver diagnóstico"),

    # ---------------------------------------------------------------- the Library's editor (sheet 93 case 4)
    "Clips.Edit.RetryReject": ("Retry the rejection", "Reintentar el rechazo"),
    "Clips.Edit.RetryUndo": ("Retry undo", "Reintentar deshacer"),

    # ---------------------------------------------------------------- models (sheet 93 case 6)
    "Models.Llm.RowTextMeasured": ("Classifies and translates the phrases · used {memory} of GPU memory when it loaded",
                                   "Clasifica y traduce las frases · usó {memory} de memoria de GPU al cargarlo"),
    "Models.Llm.MemoryMeasured": ("{size} · measured when it loaded", "{size} · medidos al cargarlo"),

    # ---------------------------------------------------------------- the «Modelo local» box (sheet 93 case 7)
    "ModelConsole.Restored": ("— Answers kept from before Clipper closed —", "— Respuestas guardadas antes de cerrar Clipper —"),
    "ModelConsole.UnknownCategory": ("a category that no longer exists", "una categoría que ya no existe"),

    # ---------------------------------------------------------------- an interrupted library move (sheet 93 cases 1 and 2)
    "Projects.Recovery.Undone.Title": ("The library move was interrupted", "El traslado de la biblioteca se interrumpió"),
    "Projects.Recovery.Undone.Text.One": ("Clipper closed while it was moving the library to {to}. The project already moved went back to {from}: nothing is missing. You can move it again from Settings.",
                                          "Clipper se cerró mientras movía la biblioteca a {to}. Ha devuelto a {from} el proyecto que ya se había movido: no falta nada. Puedes volver a moverla desde Ajustes."),
    "Projects.Recovery.Undone.Text.Other": ("Clipper closed while it was moving the library to {to}. The {count} projects already moved went back to {from}: nothing is missing. You can move it again from Settings.",
                                            "Clipper se cerró mientras movía la biblioteca a {to}. Ha devuelto a {from} los {count} proyectos que ya se habían movido: no falta nada. Puedes volver a moverla desde Ajustes."),
    "Projects.Recovery.Undone.None": ("Clipper closed while it was moving the library to {to}. The library is still in {from}, unchanged. You can move it again from Settings.",
                                      "Clipper se cerró mientras movía la biblioteca a {to}. La biblioteca sigue en {from}, sin cambios. Puedes volver a moverla desde Ajustes."),
    "Projects.Recovery.Finished.Title": ("Library move finished", "Traslado de la biblioteca terminado"),
    "Projects.Recovery.Finished.Text": ("The library was already in {to} when Clipper closed. The old copy in {from} has been removed.",
                                        "La biblioteca ya estaba en {to} cuando Clipper se cerró. Se ha terminado de quitar la copia antigua de {from}."),
    "Projects.Recovery.Dismiss": ("Got it", "Entendido"),

    # ---------------------------------------------------------------- other names that were technical
    "Export.Format.Unknown": ("Unknown format", "Formato desconocido"),

    # ---------------------------------------------------------------- audio tracks (91 A, sheet 92, D129, D131)
    "Sources.Add.Track.Label": ("Audio track", "Pista de audio"),
    "Sources.Add.Track.Chosen": ("{name} · {path}", "{name} · {path}"),
    "Sources.Add.Track.ChosenFiles": ("{count} files · {path}", "{count} archivos · {path}"),
    "Sources.Add.Track.Change": ("Change", "Cambiar"),
    "Sources.Add.Track.LeadOne": ("This file brings {tracks} audio tracks. Choose the one with the voices you want.",
                                  "Este archivo trae {tracks} pistas de audio. Elige la que tenga las voces que quieres."),
    "Sources.Add.Track.LeadSame": ("The {files} files bring the same {tracks} audio tracks. Choose the one with the voices you want.",
                                   "Los {files} archivos traen las mismas {tracks} pistas de audio. Elige la que tenga las voces que quieres."),
    "Sources.Add.Track.LeadLanguages": ("These {files} files bring different tracks. Choose the language: a file without it uses its main track.",
                                        "Estos {files} archivos traen pistas distintas. Elige el idioma: un archivo que no lo traiga usará su pista principal."),
    "Sources.Add.Track.Reading": ("Reading the audio tracks…", "Mirando las pistas de audio…"),
    "Sources.Add.Track.Number": ("Track {number}", "Pista {number}"),
    "Sources.Add.Track.Main": ("main track", "pista principal"),
    "Sources.Add.Track.NoLanguage": ("language not stated", "idioma sin indicar"),
    "Sources.Add.Track.Files": ("{count} of {total} files bring it", "la traen {count} de {total} archivos"),
    "Sources.Add.Track.Listen": ("Listen", "Escuchar"),
    "Sources.Add.Track.Stop": ("Stop", "Parar"),
    "Sources.Add.Track.Later": ("Files that appear in the folder later use the same track. One without it uses its main track, and its row says so.",
                                "Los archivos que aparezcan después en la carpeta usarán la misma pista. Si alguno no la trae, se usará su pista principal y lo verás en su fila."),
    "Sources.Add.Track.OneTrack": ("A file with one track is added without asking.", "Si un archivo trae una sola pista, se añade sin preguntar."),
    "Sources.Track.Mono": ("mono", "mono"),
    "Sources.Track.Stereo": ("stereo", "estéreo"),
    "Sources.Track.Channels": ("{count} channels", "{count} canales"),
    "Sources.Track.Used": ("Audio: {language} · track {number} of {count}", "Audio: {language} · pista {number} de {count}"),
    "Sources.Track.Fallback": ("Main track: it had no {language}", "Pista principal: no traía {language}"),
    "Sources.Track.Unknown": ("track {number}", "pista {number}"),
    "Sources.Track.FallbackNumber": ("Main track: it had no track {number}", "Pista principal: no traía la pista {number}"),
}

# Keys whose text changed: the start failure no longer adds the exception's own text (sheet 93 case 9).
CHANGED_TEXT = {
    "App.StartFailed": ("CrossVoice Clipper could not start.\nThe details are in the diagnostics:\n{folder}",
                        "CrossVoice Clipper no ha podido arrancar.\nLos detalles están en el diagnóstico:\n{folder}"),
}


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    for key, values in CHANGED_TEXT.items():
        value = escape(values[index])
        pattern = re.compile(r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>).*?(</value></data>)', re.S)
        text, count = pattern.subn(lambda m: m.group(1) + value + m.group(2), text)
        assert count == 1, key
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
