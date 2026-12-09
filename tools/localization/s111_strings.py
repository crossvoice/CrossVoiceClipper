"""Adds slice S11.1's text to the catalogs (D10, D174–D176): a graphics card below the floor warned (114 A), the licenses
window and dialog (112 A), and the page of a used launch address (113 B). Ajustes' licenses row is renamed «Licencias», with a text that
names Clipper's own license. The web catalogs, which the Host's launch page also reads, are generated from these files with the same
keys (D141).

Run from the repository root: python -I tools/localization/s111_strings.py
New keys are added; the changed keys listed in CHANGED are rewritten. Running it again changes nothing. The file is UTF-8 on purpose:
localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    "Models.Gpu.BelowFloor": ("below the minimum", "por debajo del mínimo"),
    "Models.Gpu.BelowFloorBanner.Title": ("Your graphics card is below the minimum", "Tu tarjeta gráfica está por debajo del mínimo"),
    "Models.Gpu.BelowFloorBanner.Text": (
        "Clipper is designed for an NVIDIA GeForce RTX 3070 or better. With yours it may be slower or run out of GPU memory; you can "
        "download the models and try. If something fails, you will see it in the diagnostics.",
        "Clipper está pensado para una NVIDIA GeForce RTX 3070 o superior. Con la tuya puede ir más lento o quedarse sin memoria de GPU; "
        "puedes descargar los modelos y probar. Si algo falla, lo verás en el diagnóstico."),
    "Licenses.Caption": ("Licenses · CrossVoice Clipper", "Licencias · CrossVoice Clipper"),
    "Licenses.Title": ("Licenses", "Licencias"),
    "Licenses.Subtitle": ("CrossVoice Clipper is free software under the {license} license. Copyright 2026 CrossVoice.",
                          "CrossVoice Clipper es software libre bajo la licencia {license}. Copyright 2026 CrossVoice."),
    "Licenses.Included": ("Included with Clipper", "Incluido en Clipper"),
    "Licenses.Downloaded": ("Downloaded at first start", "Se descarga al primer inicio"),
    "Licenses.ViewText": ("View text", "Ver texto"),
    "Licenses.Back": ("All licenses", "Todas las licencias"),
    "Licenses.CopyAll": ("Copy all", "Copiar todo"),
    "Licenses.CopyFailed": ("Could not copy: another program is using the clipboard. Try again.",
                            "No se pudo copiar: otro programa está usando el portapapeles. Vuelve a intentarlo."),
    "Launch.Used.Title": ("Open Clipper from its shortcut", "Abre Clipper desde su acceso directo"),
    "Launch.Used.Reason": ("This launch address has already been used, has expired or was opened in another browser.",
                           "Esta dirección de inicio ya se ha usado, ha caducado o se abrió en otro navegador."),
    "Launch.Used.Text": (
        "For security, each launch address works once and for one minute. CrossVoice Clipper is still open: go back to the tab where "
        "you were using it, or open a new one like this:",
        "Por seguridad, cada dirección de inicio sirve una sola vez y durante un minuto. CrossVoice Clipper sigue abierto: puedes volver a "
        "la pestaña donde lo usabas, o abrir una nueva así:"),
    "Launch.Used.Windows": ("Windows:", "Windows:"),
    "Launch.Used.WindowsText": ("the CrossVoice Clipper browser shortcut, in the Start menu or on the desktop.",
                                "el acceso directo de CrossVoice Clipper en el navegador, en el menú Inicio o en el escritorio."),
    "Launch.Used.Linux": ("Linux:", "Linux:"),
    "Launch.Used.LinuxText": ("CrossVoice Clipper in the applications menu.", "CrossVoice Clipper en el menú de aplicaciones."),
    "Launch.Used.Local": ("Clipper only answers this computer (127.0.0.1).", "Clipper solo responde a este equipo (127.0.0.1)."),
}

# Existing keys whose text changes with S11.1 (112 A: the row names Clipper's own license too; D174: a refused card is one the engine
# cannot run, so the help no longer asks for an RTX 3070). Licenses.Upstream is rewritten from its first wording, which said every
# downloaded component brings its license file (review of S11.1).
CHANGED = {
    "Licenses.Upstream": ("Its license is at {url}", "Su licencia está en {url}"),
    "Error.models.gpu_unavailable.Help": (
        "It needs an NVIDIA graphics card from the GeForce GTX 16 or RTX 20 series onward; an RTX 3070 or newer is recommended. If you "
        "have one, install or update its driver and restart Clipper.",
        "Necesita una tarjeta gráfica NVIDIA de la serie GeForce GTX 16 o RTX 20 en adelante; se recomienda una RTX 3070 o superior. Si "
        "ya tienes una, instala o actualiza su controlador y reinicia Clipper."),
    "Settings.Licenses.Title": ("Licenses", "Licencias"),
    "Settings.Licenses.Text": ("CrossVoice Clipper's license and those of the components of other authors it includes or downloads.",
                               "La licencia de CrossVoice Clipper y la de cada componente de otros autores que incluye o descarga."),
}


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    raw = path.read_bytes()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    changed = 0
    for key, values in CHANGED.items():
        pattern = re.compile(r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>)(.*?)(</value></data>)', re.S)
        match = pattern.search(text)
        if match is None:
            raise SystemExit(f"{file_name}: {key} not found")
        if match.group(2) != escape(values[index]):
            text = text[:match.start(2)] + escape(values[index]) + text[match.end(2):]
            changed += 1
    lines = []
    for key, values in TEXT.items():
        if f'name="{key}"' in text:
            continue
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{escape(values[index])}</value></data>')
    if lines:
        position = text.rindex("</root>")
        text = text[:position] + newline.join(lines) + newline + text[position:]
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines), changed


if __name__ == "__main__":
    print("Strings.resx added, changed:", add("Strings.resx", 0))
    print("Strings.es.resx added, changed:", add("Strings.es.resx", 1))
