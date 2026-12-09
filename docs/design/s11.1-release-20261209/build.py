"""Generate the S11.1 (release readiness) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S11.1 needs (D172, D174, D175): the application icon (111, three alternatives), the licenses in the browser
(112, two alternatives), the page for a used launch address (113, two alternatives) and a graphics card below the floor (114, two
alternatives). Numbering continues L3's 141-142 in a new hundred for S11. The shell helpers are copied from the S10 generator; pages
share clipper.css, the approved s0.css to s10.css and this folder's s11.css. Interface copy is Spanish (my language); the
graphics cards, versions and paths are illustrative.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s9-robustness-20261207/s9.css", "../../s10-reports-20261207/s10.css", "../s11.css"]
VERSION = "0.20.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
ERR = "#FF7772"

P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "report": '<circle cx="12" cy="12" r="9"/><path d="M12 7v6M12 16.5v.5"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8M17 16.5h.01"/>',
    "gpu": '<rect x="2" y="6" width="20" height="12" rx="2"/><circle cx="9" cy="12" r="3"/><path d="M15 10h4M15 14h4M6 18v2M18 18v2"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 8v8M19 11v2"/>',
    "download": '<path d="M12 3v12M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "lock": '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8, fill="none"):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="{fill}" '
            f'stroke="{color}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round">'
            f'{P[name]}</svg>')


BRAND_MARK = ('<rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/>'
              '<rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/>'
              '<path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/>')


def brand():
    logo = f'<svg width="36" height="36" viewBox="0 0 36 36" fill="none">{BRAND_MARK}</svg>'
    return (f'<div class="brand">{logo}<div class="word"><div class="name">Cross<em>Voice</em></div>'
            '<div class="sub">Clipper</div></div></div>')


# ---------------------------------------------------------------- 111 the three icon designs (64 x 64)
def icon(kind, size):
    if kind == "A":  # the sidebar's brand mark on a dark tile
        inner = (f'<rect x="0" y="0" width="64" height="64" rx="14" fill="#141416" stroke="#3C3B40" stroke-width="1.5"/>'
                 f'<g transform="translate(5 5) scale(1.5)">{BRAND_MARK}</g>')
    elif kind == "B":  # one blue square with the waveform, drawn thick for small sizes
        bars = "".join(f'<path d="M{x} {32 - h / 2}v{h}" />' for x, h in ((15, 10), (23.5, 24), (32, 36), (40.5, 22), (49, 12)))
        inner = (f'<rect x="2" y="2" width="60" height="60" rx="14" fill="#58A6FF"/>'
                 f'<g stroke="#0A0A08" stroke-width="5.5" stroke-linecap="round" fill="none">{bars}</g>')
    else:  # C: a waveform with a clip marked out of it, on a dark tile
        out = "".join(f'<path d="M{x} {32 - h / 2}v{h}"/>' for x, h in ((9, 8), (55, 10)))
        mid = "".join(f'<path d="M{x} {32 - h / 2}v{h}"/>' for x, h in ((22, 22), (32, 36), (42, 20)))
        inner = (f'<rect x="0" y="0" width="64" height="64" rx="14" fill="#141416" stroke="#3C3B40" stroke-width="1.5"/>'
                 f'<g stroke="#5E5D66" stroke-width="5" stroke-linecap="round" fill="none">{out}</g>'
                 f'<g stroke="#58A6FF" stroke-width="5.5" stroke-linecap="round" fill="none">{mid}</g>'
                 f'<path d="M18 10h-4v44h4M46 10h4v44h-4" stroke="#F4F1EB" stroke-width="3" fill="none" stroke-linejoin="round"/>')
    return f'<svg width="{size}" height="{size}" viewBox="0 0 64 64" fill="none" style="display:block">{inner}</svg>'


NAV = [
    ("projects", "grid", "Proyectos"),
    ("categories", "tag", "Categorías"),
    ("models", "chip", "Modelos"),
    ("exports", "export", "Exportación"),
    ("settings", "sliders", "Ajustes"),
]


def sidebar(active="projects", web=False):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon_, )}{label}</a>' for key, icon_, label in NAV)
    low = f'<a>{ic("alert")}Incidencias</a>'
    ver = f'<div class="small muted" style="margin:10px 0 0 14px">CrossVoice Clipper {VERSION}</div>' if web else ""
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav">{low}</nav>'
            f'<div class="tagline">Tus fuentes.<br>Tus clips.</div>{ver}</div></aside>')


def links():
    return "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)


def page(name, body, *, tip="", active="projects", overlay=""):
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links()}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(active)}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:#69DA9B;margin-right:6px">{ic("bulb", "#69DA9B", 13)}</span>{tip}<span class="right">CrossVoice Clipper</span></div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def browser_page(name, tabs, url, inner):
    strip = "".join(f'<span class="tab {"on" if on else ""}">{fav}<span>{title}</span></span>' for fav, title, on in tabs)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links()}</head>
<body><div class="browser"><div class="chrome"><div class="tabstrip">{strip}</div>
<div class="bar"><span class="nav3">← → ⟳</span><span class="url">{url}</span></div></div>
<div class="page">{inner}</div></div></body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def sheet(name, body):
    html = (f'<!doctype html><html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links()}</head>'
            f'<body class="sheet"><div class="board">{body}</div></body></html>')
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon_=None, color=None):
    i = ic(icon_, color or "currentColor") if icon_ else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def header(eyebrow, title, subtitle):
    return f'<div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1><p class="subtitle">{subtitle}</p></div>'


def row(lead, title, desc, control, pad="12px 18px"):
    return (f'<div class="setting-row" style="padding:{pad}"><span style="display:flex;justify-content:center">{lead}</span><div><div style="font-weight:600">{title}</div>'
            f'<div class="small secondary" style="margin-top:3px">{desc}</div></div><div class="row">{control}</div></div>')


def group(title, rows, note=""):
    n = f'<span class="small secondary" style="letter-spacing:0;font-weight:400;margin-left:8px">{note}</span>' if note else ""
    return (f'<div class="small muted" style="margin:16px 0 7px 2px;letter-spacing:.06em;font-weight:600">{title}{n}</div>'
            f'<div class="panel" style="padding:0">{rows}</div>')


# ================================================================= 111 the application icon
ICON_TEXT = {
    "A": ("La marca", "El logotipo de la barra lateral (dos cuadrados, el azul con la onda) sobre una losa oscura, para que el cuadrado gris "
          "se vea en fondos claros. Es lo que ya se ve dentro de Clipper; a 16 px los dos cuadrados se funden."),
    "B": ("La onda azul", "Solo el cuadrado azul de la marca con la onda, más gruesa. El más legible a 16 y 24 px y el más visible en la barra "
          "de tareas; pierde el cuadrado gris del logotipo."),
    "C": ("El clip", "Una onda con un trozo marcado entre corchetes, en azul: lo que hace Clipper, sacar un clip de un audio. Más propio, "
          "pero nuevo frente al logotipo de la barra lateral, que se cambiaría a juego."),
}


def icon_sheet(kind):
    title, text = ICON_TEXT[kind]
    sizes = "".join(f'<div class="iconcell">{icon(kind, s)}<span>{s} px</span></div>' for s in (48, 32, 24, 16))
    big = (f'<div class="row" style="gap:28px;align-items:flex-end">'
           f'<div class="iconcell">{icon(kind, 200)}<span>256 px (instalador, menú de KDE)</span></div>'
           f'<div style="display:flex;flex-direction:column;gap:14px"><div class="tilebg dark">{sizes}</div><div class="tilebg light">{sizes}</div></div></div>')
    gen = '<span class="gen"></span>'
    taskbar = ('<div class="ctx"><div class="taskbar">' + "".join(f'<span class="slot">{gen}</span>' for _ in range(3))
               + f'<span class="slot on">{icon(kind, 26)}</span>' + "".join(f'<span class="slot">{gen}</span>' for _ in range(2)) + '</div></div>')
    start = ('<div class="ctx"><div class="startmenu">'
             f'<span class="sapp">{gen}Configuración</span><span class="sapp">{icon(kind, 32)}CrossVoice Clipper</span><span class="sapp">{gen}Explorador</span>'
             '</div></div>')
    desk = ('<div class="ctx"><div class="desktopbg">'
            f'<span class="sc"><span class="wrap">{icon(kind, 48)}<span class="arrow">↗</span></span>CrossVoice Clipper</span>'
            f'<span class="sc"><span class="wrap">{icon(kind, 48)}<span class="arrow">↗</span></span>CrossVoice Clipper en el navegador</span>'
            '</div></div>')
    kde = ('<div class="ctx"><div class="kde">'
           f'<div class="item">{gen}<div>Audacity<div class="s">Editor de audio</div></div></div>'
           f'<div class="item on">{icon(kind, 22)}<div>CrossVoice Clipper<div class="s">Clips de voz de tus vídeos</div></div></div>'
           f'<div class="item">{gen}<div>Kdenlive<div class="s">Editor de vídeo</div></div></div></div></div>')
    tabs = ('<div class="ctx"><div class="tabstrip" style="padding-bottom:8px">'
            f'<span class="tab on">{icon(kind, 16)}CrossVoice Clipper</span><span class="tab">{gen}Otra pestaña</span></div></div>')
    cases = (f'<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:16px;margin-top:22px;align-items:start">'
             f'<div class="case"><div class="ccap">Barra de tareas<span>Windows 11</span></div>{taskbar}</div>'
             f'<div class="case"><div class="ccap">Menú Inicio<span>Windows 11</span></div>{start}</div>'
             f'<div class="case"><div class="ccap">Accesos directos<span>escritorio, opcionales (D174)</span></div>{desk}</div>'
             f'<div class="case"><div class="ccap">Menú de aplicaciones<span>Kubuntu (S11.3)</span></div>{kde}</div>'
             f'<div class="case"><div class="ccap">Pestaña del navegador<span>la versión web</span></div>{tabs}</div>'
             f'<div class="case"><div class="ccap">Dentro de Clipper<span>barra lateral, sin cambios</span></div><div class="ctx" style="padding:12px;background:#0A0A08">{brand()}</div></div>'
             f'</div>')
    body = (f'<div class="eyebrow">111 · ICONO DE LA APLICACIÓN · {kind}</div><h1>{kind} · {title}</h1>'
            f'<div class="lead">{text}</div><div style="margin-top:18px">{big}</div>{cases}')
    sheet(f"111-icono-{kind}-{title.lower().replace(' ', '-').replace('ó', 'o')}", body)


# ================================================================= 112 the licenses in the browser
INCLUDED = [("CrossVoice Clipper", VERSION, "Apache-2.0 · NOTICE"), ("Noto Sans", "2.013", "SIL OFL 1.1"), (".NET, ASP.NET Core", "10.0", "MIT"),
            ("SQLite", "3.50", "Dominio público"), ("SharpCompress", "0.50.5", "MIT"), ("Bouncy Castle", "2.7.0", "MIT"),
            ("React", "19.2", "MIT"), ("Código de MossFormer2", "—", "Apache-2.0"), ("Banderas (Flagpedia)", "—", "Dominio público")]
DOWNLOADED = [("Python (python-build-standalone)", "3.12", "PSF-2.0"), ("PyTorch", "2.8.0", "BSD-3-Clause"),
              ("faster-whisper large-v3-turbo", "—", "MIT"), ("SpeechBrain ECAPA", "—", "Apache-2.0"), ("AST (AudioSet)", "—", "BSD-3-Clause"),
              ("MossFormer2_SE_48K", "—", "Apache-2.0"), ("Qwen 3.5 4B", "—", "Apache-2.0"), ("llama.cpp", "b13030", "MIT"),
              ("FFmpeg", "9.0.2", "GPL-3.0"), ("Deno", "2.9.8", "MIT"), ("yt-dlp", "2026.10.26", "Unlicense")]


def settings_behind(lic_text):
    lang = row(ic("globe", ACCENT, 20), "Idioma", "El de la interfaz y el de la traducción de los clips.", '<div class="field select" style="width:220px">Español</div>')
    lib = row(ic("folder", ACCENT, 20), "Carpeta de la biblioteca", "/home/usuario/Documentos/CrossVoice Clipper/Biblioteca", btn("Cambiar carpeta", icon_="folder"))
    diag = row(ic("report", ACCENT, 20), "Diagnóstico", 'Lo que ha fallado, con sus detalles técnicos. Se queda en tu equipo.', btn("Ver diagnóstico", icon_="arrow"))
    lic = row(ic("info", ACCENT, 20), "Licencias", lic_text, '<span class="linkish" style="color:#58A6FF">Ver licencias</span>')
    body = header("GESTIÓN GLOBAL", "Ajustes", "Preferencias que comparten todos tus proyectos.")
    body += f'<div style="width:1080px">{group("GENERAL", lang)}{group("BIBLIOTECA", lib)}{group("AYUDA", diag + lic)}</div>'
    return f'<div class="webapp">{sidebar("settings", web=True)}<main class="content" style="position:relative;flex:1">{body}</main></div>'


LIC_TEXT = "La licencia de CrossVoice Clipper y la de cada componente de otros autores que incluye o descarga."


def licenses_a():
    def table(items):
        rows = "".join(f'<div class="lic"><span class="n">{n}</span><span class="small secondary">{v}</span><span class="small">{l}</span>'
                       f'<span class="linkish small" style="color:#58A6FF">Ver texto</span></div>' for n, v, l in items)
        return f'<div class="panel" style="padding:0">{rows}</div>'
    modal = f"""<div style="position:absolute;inset:0;background:rgba(0,0,0,.6);display:flex;align-items:center;justify-content:center">
<div class="modal" style="width:1180px;padding:22px 26px">
<div class="spread"><div><div style="font-size:22px;font-weight:600">Licencias</div>
<div class="small secondary" style="margin-top:4px">CrossVoice Clipper es software libre bajo la licencia Apache 2.0. Copyright 2026 CrossVoice.</div></div>{btn("Copiar todo", "compact", "copy")}</div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:18px;margin-top:12px">
<div><div class="small muted" style="margin:4px 0 7px 2px;letter-spacing:.06em;font-weight:600">INCLUIDO EN CLIPPER</div>{table(INCLUDED)}</div>
<div><div class="small muted" style="margin:4px 0 7px 2px;letter-spacing:.06em;font-weight:600">SE DESCARGA AL PRIMER INICIO</div>{table(DOWNLOADED)}</div></div>
<div class="spread" style="margin-top:14px"><span class="small secondary">«Ver texto» muestra la licencia completa aquí mismo. En la aplicación de escritorio, la misma lista en una ventana.</span>{btn("Cerrar", "primary")}</div>
</div></div>"""
    fav = icon("B", 16)
    browser_page("112-licencias-A-dialogo", [(fav, "CrossVoice Clipper", True)], "127.0.0.1:41873/#/settings",
                 settings_behind(LIC_TEXT) + modal)


NOTICE_TEXT = f"""CrossVoice Clipper {VERSION}
Copyright 2026 CrossVoice
Licensed under the Apache License, Version 2.0. The full text is in LICENSE next to this file.

NOTICE
  CrossVoice Clipper
  Copyright 2026 CrossVoice
  This product includes software developed as part of CrossVoice Clipper.

THIRD-PARTY NOTICES · included with CrossVoice Clipper

Noto Sans
  Copyright 2022 The Noto Project Authors. Licensed under the SIL Open Font License,
  Version 1.1. The full license is in NotoSans-OFL.txt next to this file.

SQLite
  Public domain. https://www.sqlite.org/copyright.html

.NET, ASP.NET Core and WPF
  Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.

React and React DOM 19.2
  Copyright (c) Meta Platforms, Inc. and affiliates. Licensed under the MIT License.

THIRD-PARTY NOTICES · downloaded at first start

FFmpeg 9.0.2 (gyan.dev build on Windows, BtbN build on Linux)
  Licensed under the GNU General Public License, version 3. Source: https://ffmpeg.org
…"""


def licenses_b():
    fav = icon("B", 16)
    inner = f'<div class="plain" style="background:#141416;color:#E6E3DD">{NOTICE_TEXT}</div>'
    browser_page("112-licencias-B-pestana", [(fav, "CrossVoice Clipper", False), (fav, "Licencias · CrossVoice Clipper", True)],
                 "127.0.0.1:41873/licenses", inner)


# ================================================================= 113 a used launch address
def launch_a():
    inner = ('<div class="bare"><h2 style="margin:0 0 14px">CrossVoice Clipper</h2>'
             '<p>Esta pestaña no puede abrir CrossVoice Clipper: la dirección de inicio solo vale una vez y durante un minuto.</p>'
             '<p>Para abrir otra pestaña, usa el acceso directo «CrossVoice Clipper en el navegador» en Windows, o CrossVoice Clipper en el menú de aplicaciones en Linux.</p></div>')
    browser_page("113-direccion-A-texto", [('<span class="gen"></span>', "CrossVoice Clipper", True)],
                 "127.0.0.1:41873/launch?code=…", inner)


def launch_b():
    inner = f"""<div style="background:var(--window);height:100%;padding-top:1px"><div class="launchcard">
<div class="row" style="gap:14px">{icon("B", 44)}<div><div style="font-size:22px;font-weight:600">Abre Clipper desde su acceso directo</div>
<div class="small secondary" style="margin-top:3px">Esta dirección de inicio ya se ha usado o ha caducado.</div></div></div>
<div class="small secondary" style="margin:16px 0 14px;line-height:1.55">Por seguridad, cada dirección de inicio sirve una sola vez y durante un minuto. CrossVoice Clipper sigue abierto: puedes volver a la pestaña donde lo usabas, o abrir una nueva así:</div>
<div class="steps"><span class="k">1</span><span><b style="color:var(--text);font-weight:600">Windows:</b> el acceso directo «CrossVoice Clipper en el navegador», en el menú Inicio o en el escritorio.</span>
<span class="k">2</span><span><b style="color:var(--text);font-weight:600">Linux:</b> CrossVoice Clipper en el menú de aplicaciones.</span></div>
<div class="row small muted" style="gap:8px;margin-top:18px">{ic("lock", MUTED, 14)}Clipper solo responde a este equipo (127.0.0.1).</div>
</div></div>"""
    browser_page("113-direccion-B-tarjeta", [(icon("B", 16), "CrossVoice Clipper", True)], "127.0.0.1:41873/launch?code=…", inner)


# ================================================================= 114 a graphics card below the floor (D174)
GPU_LOW = "NVIDIA GeForce RTX 2070 · 8 GB"


def models_page(name, banner, gpu_state, gpu_icon, load_btn, tip, overlay=""):
    body = header("GESTIÓN GLOBAL", "Modelos", "Con ellos Clipper transcribe, reconoce las voces y clasifica los clips. Valen para todos los proyectos.")
    llm = (row('<span class="rdot on"></span>', f'Qwen 3.5 4B · Q4_K_S &nbsp;{pill("Recomendado", "info")}',
               "2,6 GB · usa ≈ 4,8 GB de memoria de GPU · rápido y ligero", pill("✓ Activo", "ok"))
           + row(ic("gpu", gpu_icon, 20), 'En la tarjeta gráfica: <span class="secondary" style="font-weight:400">○ Sin cargar</span>',
                 f'Se carga al empezar una extracción · {GPU_LOW} · {gpu_state}', load_btn))
    audio = row(ic("wave", ACCENT, 20), "Transcripción, reconocimiento de voces y sonidos especiales",
                "Los fija esta versión de Clipper y se actualizan con ella · 2,1 GB", pill("✓ 3 verificados", "ok"))
    store = row(ic("drive", ACCENT, 20), "Espacio", "4,7 GB en modelos · disco C: con 812 GB libres", "")
    body += f'<div style="width:1040px;margin-top:4px">{banner}{group("MODELO DE LENGUAJE", llm)}{group("MODELOS DE AUDIO", audio)}{group("ALMACENAMIENTO", store)}</div>'
    page(name, body, tip=tip, active="models", overlay=overlay)


def gpu_a():
    banner = (f'<div class="banner warn" style="margin:6px 0 4px">{ic("alert", WARN, 20)}<div class="grow">'
              f'<div class="t">Tu tarjeta gráfica está por debajo del mínimo</div>'
              f'<div class="s">Clipper está pensado para una NVIDIA GeForce RTX 3070 o superior. Con la tuya puede ir más lento o quedarse sin memoria de GPU; '
              f'puedes descargar los modelos y probar. Si algo falla, lo verás en el diagnóstico.</div></div></div>')
    models_page("114-gpu-A-aviso", banner, '<span class="state-warn" style="color:#E7BF70">por debajo del mínimo</span>', WARN, btn("Cargar ahora"),
                "El aviso no se puede cerrar: sigue a la vista mientras la tarjeta esté por debajo del mínimo. En el primer inicio sale el mismo aviso y la descarga empieza igual.")


def gpu_b():
    banner = (f'<div class="banner err" style="margin:6px 0 4px">{ic("gpu", ERR, 20)}<div class="grow">'
              f'<div class="t">Tu tarjeta gráfica está por debajo del mínimo</div>'
              f'<div class="s">Clipper está pensado para una NVIDIA GeForce RTX 3070 o superior. Puedes probar con la tuya, pero puede ir más lento o quedarse sin memoria de GPU.</div></div>'
              f'{btn("Probar de todos modos", "compact")}</div>')
    models_page("114-gpu-B-probar", banner, '<span class="state-err">por debajo del mínimo</span>', ERR,
                '<span class="btn" style="opacity:.45">Cargar ahora</span>',
                "Hasta pulsar «Probar de todos modos» todo queda bloqueado como hoy; después, el aviso pasa a ámbar (como en A) y Clipper lo recuerda.")


for kind in "ABC":
    icon_sheet(kind)
licenses_a()
licenses_b()
launch_a()
launch_b()
gpu_a()
gpu_b()
print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
