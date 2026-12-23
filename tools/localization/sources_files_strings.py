"""D299: a file's bin, «⋯» and right click in Fuentes, the selection's actions in the menus, what removing a whole folder loses, and the repeated files
in pairs. The bar under the files is gone, and so are its texts.
Adds and drops them in the Desktop's catalogs (D10): the English and the Spanish here, and the dropped keys in every language's with their records.
The other languages' new entries go in with catalog.py.

Run from the repository root: python -I tools/localization/sources_files_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
import sys
from pathlib import Path
from xml.sax.saxutils import escape

sys.path.insert(0, str(Path(__file__).resolve().parent))
import catalog  # noqa: E402

# key: (English, Spanish)
TEXT = {
    "Sources.Menu.KeepSelected": ("Keep the selected ones and stop telling me ({count})", "Mantener los seleccionados y no avisar más ({count})"),
    "Sources.Menu.ExcludeSelected": ("Exclude the selected ones ({count})…", "Excluir los seleccionados ({count})…"),
    "Sources.Menu.IncludeSelected": ("Include the selected ones again ({count})", "Incluir de nuevo los seleccionados ({count})"),
    "Sources.Menu.RemoveSelected": ("Remove the selected ones ({count})…", "Quitar los seleccionados ({count})…"),
    "Sources.Menu.RemoveFolder": ("Remove the whole folder…", "Quitar la carpeta entera…"),
    "Sources.Repeat.Kept": ("Stays", "Se queda"),
    "Sources.Select.LeftOver.Hint": ("The box selects the ones left over; one of each stays", "La casilla marca los que sobran; se queda uno de cada"),
    "Sources.Remove.FolderQuestion": ("Remove the whole folder “{name}”?", "¿Quitar la carpeta entera «{name}»?"),
    "Sources.Remove.FolderLost": (
        "All its files leave the project ({files}), with their phrases ({phrases}) and their clips ({clips}, published: {published}). This "
        "cannot be undone.",
        "Salen del proyecto todos sus archivos ({files}), con sus frases ({phrases}) y sus clips ({clips}, publicados: {published}). No se puede "
        "deshacer."),
    "Sources.Remove.Lost": (
        "Its phrases ({phrases}) and its clips ({clips}, published: {published}) are deleted too. This cannot be undone.",
        "También se borran sus frases ({phrases}) y sus clips ({clips}, publicados: {published}). No se puede deshacer."),
}

DROPPED = ("Sources.Bulk.Counts", "Sources.Bulk.Help", "Sources.Bulk.Exclude", "Sources.Bulk.Include", "Sources.Repeat.Stays")


def add(file_name, index):
    path = catalog.CATALOGS / file_name
    # Bytes, not read_text: universal newlines would change the catalogs' own line ends.
    raw = path.read_bytes()
    text = raw.decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key, values in TEXT.items():
        value = escape(values[index])
        match = re.search(r'<data name="' + re.escape(key) + r'" xml:space="preserve"><value>(.*?)</value></data>', text, flags=re.S)
        if match is None:
            lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
        elif match.group(1) != value:
            text = text[:match.start(1)] + value + text[match.end(1):]
            changed += 1
    if lines:
        position = text.rindex("</root>")
        text = text[:position] + newline.join(lines) + newline + text[position:]
    path.write_bytes((b"\xef\xbb\xbf" if raw.startswith(b"\xef\xbb\xbf") else b"") + text.encode("utf-8"))
    return len(lines) + changed


def drop():
    gone = 0
    for path in sorted(catalog.CATALOGS.glob("Strings*.resx")):
        text = path.read_bytes().decode("utf-8")
        for key in DROPPED:
            text, n = re.subn(r'  <data name="' + re.escape(key) + r'" xml:space="preserve"><value>.*?</value></data>\r?\n', "", text, flags=re.S)
            gone += n
        path.write_bytes(text.encode("utf-8"))
    state = catalog.load_state()
    records = sum(1 for entries in state.values() for key in DROPPED if entries.pop(key, None) is not None)
    if records:
        catalog.save_state(state)
    return gone, records


if __name__ == "__main__":
    print("Strings.resx changed:", add("Strings.resx", 0))
    print("Strings.es.resx changed:", add("Strings.es.resx", 1))
    print("dropped, entries and records:", drop())
