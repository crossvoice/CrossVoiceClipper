"""Adds slice L2's interface text to the catalogs (D10): the Desktop's notices of 122 A, the new error and event
codes, and the web client's own text (the web catalogs are generated from these files with the same keys, D141).

Run from the repository root: python -I tools/localization/l2_strings.py
Keys already present are left as they are. Running it again changes nothing. The file is UTF-8 on purpose: localized text never
goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- errors and events (typed codes)
    "Error.host.data_in_use.Title": ("CrossVoice Clipper is already open", "CrossVoice Clipper ya está abierto"),
    "Error.host.data_in_use.Help": ("Only one can be open at a time with your library. Use the one that is open, or close it first.",
                                    "Solo puede haber uno abierto a la vez con tu biblioteca. Usa el que está abierto, o ciérralo antes."),
    "Error.files.not_found.Title": ("That folder does not exist", "Esa carpeta no existe"),
    "Error.files.not_found.Help": ("Check the path, or create the folder.", "Revisa la ruta o crea la carpeta."),
    "Error.files.access_denied.Title": ("This folder cannot be opened", "No se puede abrir esta carpeta"),
    "Error.files.access_denied.Help": ("The system does not let Clipper see it. Choose another folder.",
                                       "El sistema no deja que Clipper la vea. Elige otra carpeta."),
    "Error.files.name_invalid.Title": ("That name is not allowed for a folder", "Ese nombre no vale para una carpeta"),
    "Error.files.name_invalid.Help": ("Folder names follow Windows' rules on every computer: none of \\ / : * ? \" < > |, and no name such as CON or NUL.",
                                      "Los nombres de carpeta siguen las reglas de Windows en todos los equipos: sin \\ / : * ? \" < > | y sin nombres como CON o NUL."),
    "Error.files.exists.Title": ("There is already a folder or file with that name", "Ya hay una carpeta o un archivo con ese nombre"),
    "Error.files.exists.Help": ("Choose another name.", "Elige otro nombre."),
    "Error.files.failed.Title": ("The folder could not be created or opened", "No se pudo crear o abrir la carpeta"),
    "Error.files.failed.Help": ("The details are in the diagnostics.", "Los detalles están en el diagnóstico."),
    "Event.files.folder_created": ("Folder created", "Carpeta creada"),
    "Event.host.idle_stopped": ("Clipper closed by itself after {minutes} minutes with no browser tab open and no work running",
                                "Clipper se cerró solo tras {minutes} minutos sin ninguna pestaña del navegador abierta ni trabajo en marcha"),

    # ---------------------------------------------------------------- 122 A: already open in the other client (Windows)
    "Instance.Desktop.Title": ("CrossVoice Clipper is already open in the desktop app", "CrossVoice Clipper ya está abierto en la app de escritorio"),
    "Instance.Desktop.Text": ("Only one can be open at a time with your library. Go on in the desktop app, or close it and open the browser version again.",
                              "Solo puede haber uno abierto a la vez con tu biblioteca. Sigue en la app de escritorio, o ciérrala y vuelve a abrir la versión del navegador."),
    "Instance.Desktop.Go": ("Go to the desktop app", "Ir a la app de escritorio"),
    "Instance.Web.Title": ("CrossVoice Clipper is open in the browser", "CrossVoice Clipper está abierto en el navegador"),
    "Instance.Web.Text": ("Only one can be open at a time with your library. Go on in the browser, or close it there and open the desktop app again.",
                          "Solo puede haber uno abierto a la vez con tu biblioteca. Sigue en el navegador, o ciérralo allí y vuelve a abrir la app de escritorio."),
    "Instance.Web.Open": ("Open in the browser", "Abrir en el navegador"),

    # ---------------------------------------------------------------- the web client's shell (123 A, D148)
    "Web.Reconnect.Title": ("Reconnecting to CrossVoice Clipper…", "Reconectando con CrossVoice Clipper…"),
    "Web.Reconnect.Text": ("This tab lost its connection; the work goes on on the computer.",
                           "Se perdió la conexión con esta pestaña; el trabajo sigue en el equipo."),
    "Web.Closed.Title": ("CrossVoice Clipper has closed", "CrossVoice Clipper se ha cerrado"),
    "Web.Closed.Text": ("It closed because no tab was open and no work was running, or because the computer shut down. Your projects are safe.",
                        "Se cerró porque no quedaba ninguna pestaña abierta ni trabajo en marcha, o porque se apagó el equipo. Tus proyectos están a salvo."),
    "Web.Closed.Hint": ("To go on, open it again the way you opened it (its shortcut or its launcher). This tab no longer works: you can close it.",
                        "Para seguir, ábrelo otra vez como lo abriste (su acceso directo o su lanzador). Esta pestaña ya no sirve: puedes cerrarla."),
    "Web.Closed.Retry": ("Try again", "Volver a intentar"),
    "FirstStart.Language.BrowserHint": ("Taken from the browser. The change applies at once.", "Tomado del navegador. El cambio se aplica al momento."),
    "Common.OpenInFileManager": ("Open in the file manager", "Abrir en el gestor de archivos"),
    # Texts with a Linux form (review of L2): a folder path with «/», and what Windows decides that Linux does not.
    "Common.LibraryFolder.Linux": ("Library/{folder}", "Biblioteca/{folder}"),
    "Error.recycle_bin.too_large.Linux.Help": ("It would be deleted permanently. Confirm the permanent delete if that is what you want.",
                                               "Se eliminaría para siempre. Confirma la eliminación definitiva si es lo que quieres."),
    "Error.recycle_bin.unavailable.Linux.Help": ("This disk has no Trash Clipper can use, so the folder would be deleted permanently. Confirm the permanent delete if that is what you want.",
                                                 "Este disco no tiene una Papelera que Clipper pueda usar, así que la carpeta se eliminaría para siempre. Confirma la eliminación definitiva si es lo que quieres."),
    "Error.project.rename_blocked.Linux.Help": ("The system does not allow renaming its folder (check that you can write in the library folder). The project keeps its name.",
                                                "El sistema no deja renombrar su carpeta (comprueba que puedes escribir en la carpeta de la biblioteca). El proyecto conserva su nombre."),
    # Deleting a project on Linux, where it goes to the freedesktop.org Trash (L1).
    "Delete.Consequence.Linux": ("Its folder will go to the Trash with everything in it. You can get it back from there until you empty it.",
                                 "Su carpeta irá a la Papelera con todo lo que contiene. Podrás recuperarla desde allí mientras no la vacíes."),
    "Delete.Permanent.Unavailable.Linux": ("This disk has no Trash Clipper can use. If you continue, the folder will be deleted for good and cannot be recovered.",
                                           "Este disco no tiene una Papelera que Clipper pueda usar. Si continúas, la carpeta se eliminará para siempre y no se podrá recuperar."),

    # ---------------------------------------------------------------- 121 A: the folder browser (sheet 124)
    "Web.Files.Places": ("Places", "Lugares"),
    "Web.Files.Drives": ("Drives", "Unidades"),
    "Web.Files.Devices": ("Devices", "Dispositivos"),
    "Web.Files.Place.Home": ("Home", "Carpeta personal"),
    "Web.Files.Place.Desktop": ("Desktop", "Escritorio"),
    "Web.Files.Place.Documents": ("Documents", "Documentos"),
    "Web.Files.Place.Downloads": ("Downloads", "Descargas"),
    "Web.Files.Place.Videos": ("Videos", "Vídeos"),
    "Web.Files.Place.Music": ("Music", "Música"),
    "Web.Files.Root": ("System", "Sistema"),
    "Web.Files.Drive": ("Drive {drive}", "Disco {drive}"),
    "Web.Files.Column.Name": ("Name", "Nombre"),
    "Web.Files.Column.Modified": ("Modified", "Modificado"),
    "Web.Files.Column.Size": ("Size", "Tamaño"),
    "Web.Files.Folders.One": ("1 folder", "1 carpeta"),
    "Web.Files.Folders.Other": ("{count} folders", "{count} carpetas"),
    "Web.Files.Empty": ("empty", "vacía"),
    "Web.Files.Back": ("Back", "Atrás"),
    "Web.Files.Up": ("Parent folder", "Carpeta superior"),
    "Web.Files.NewFolderName": ("Folder name", "Nombre de la carpeta"),
    "Web.Files.Create": ("Create", "Crear"),
    "Web.Files.Path": ("Folder", "Carpeta"),
    "Web.Files.File": ("File", "Archivo"),
    "Web.Files.Choose": ("Choose this folder", "Elegir esta carpeta"),
    "Web.Files.CreateIt": ("Create it", "Crearla"),
    "Web.Files.OnlyExtensions": ("Only folders and {extensions} files are shown", "Solo se ven carpetas y archivos {extensions}"),
    "Web.Files.Nothing": ("There are no folders here.", "Aquí no hay carpetas."),
    "Web.Files.NothingFiles": ("There are no folders or {extensions} files here.", "Aquí no hay carpetas ni archivos {extensions}."),
}


# Keys written earlier in L2 whose text changed (review of L2): replaced in place.
CHANGED = ["Web.Closed.Hint"]


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    for key in CHANGED:
        value = escape(TEXT[key][index])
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
