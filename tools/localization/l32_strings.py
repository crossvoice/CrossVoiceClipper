"""Adds slice L3.2's web text to the catalogs (D10): what the browser adds to S3 and S9's sources, the uploads of
dropped files (D157) and the banner of a project another tab took (D156). The web catalogs are generated from these files with the
same keys (D141).

Run from the repository root: python -I tools/localization/l32_strings.py
Keys already present are left as they are. Running it again changes nothing. The file is UTF-8 on purpose: localized text never
goes through a shell's code page.
"""

from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- 141 A: a project another tab took (D156)
    "Web.Project.Waiting.Title": ("Clipper is working on «{name}», open in another tab", "Clipper está trabajando en «{name}», abierto en otra pestaña"),
    "Web.Project.Waiting.TitleNone": ("This project is waiting", "Este proyecto está en espera"),
    "Web.Project.Waiting.Text": ("{project} is waiting: its sources are copied and prepared when it works here again.",
                                 "{project} ha pasado a esperar: sus fuentes se copian y se preparan cuando vuelva a trabajar aquí."),
    "Web.Project.WorkHere": ("Work here", "Trabajar aquí"),

    # ---------------------------------------------------------------- Fuentes in the browser (D157, D158)
    "Web.Sources.Header.Drop": ("Drop files here, or paste a link", "Arrastra aquí archivos, o pega un enlace"),
    "Web.Sources.Empty.Drop": ("Drop files here", "Arrastra aquí archivos"),
    "Web.Sources.Add.DropHint": ("You can also drop files on the page.", "También puedes arrastrar archivos a la página."),
    "Web.Sources.AddChosen": ("Add", "Añadir"),
    "Web.Sources.Uploading": ("Uploading", "Subiendo"),
    "Web.Sources.UploadFailed": ("Could not be uploaded", "No se pudo subir"),
    "Web.Sources.Uploaded": ("uploaded from the browser", "subido desde el navegador"),
    "Web.Sources.DropFolder": ("The browser does not say where a dropped folder is: add it with «Add source» › Folder.",
                               "El navegador no dice dónde está una carpeta que arrastras: añádela con «Añadir fuente» › Carpeta."),
    "Web.Sources.Remove.Text.Linux": ("Its audio copy ({size}) goes to the Trash. Your original files are not touched.",
                                      "Su copia del audio ({size}) va a la Papelera. Tus archivos originales no se tocan."),
    "Web.Files.Chosen.One": ("{count} file chosen · {size}", "{count} archivo elegido · {size}"),
    "Web.Files.Chosen.Other": ("{count} files chosen · {size}", "{count} archivos elegidos · {size}"),
    "Web.Files.ManyHint": ("Ctrl or Shift to choose several; only video and audio are listed", "Ctrl o Mayús para elegir varios; solo se ven vídeos y audios"),
    "Web.Files.NothingMedia": ("There are no folders, videos or audio files here.", "Aquí no hay carpetas, vídeos ni audios."),
}


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    raw = path.read_bytes()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    for key, values in TEXT.items():
        if f'name="{key}"' in text:
            continue
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{escape(values[index])}</value></data>')
    if lines:
        position = text.rindex("</root>")
        text = text[:position] + newline.join(lines) + newline + text[position:]
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines)


if __name__ == "__main__":
    print("Strings.resx added:", add("Strings.resx", 0))
    print("Strings.es.resx added:", add("Strings.es.resx", 1))
