"""Generate the S3 (sources and acquisition) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S3 needs: the project's Sources tab (41), adding a source (42) and a single
file's preview, range and language (43), plus a sheet of states shared by every alternative.
Numbering continues S2's 31-35. Pages share docs/design/visual-system/clipper.css, the approved
s0.css, s1.css and s2.css and this folder's s3.css. Interface copy is Spanish (my
language); projects, sources, sizes and titles are illustrative.
"""

import math
import random
from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css", "../s3.css"]
VERSION = "0.4.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
ERR = "#FF7772"

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "report": '<circle cx="12" cy="12" r="9"/><path d="M12 7v6M12 16.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8"/><path d="M16 16.5h.5"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.5 3 14.5 0 18M12 3c-3 3.5-3 14.5 0 18"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "link": '<path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1"/><path d="M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1"/>',
    "film": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 5v14M17 5v14M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "music": '<path d="M9 18V5l11-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="17" cy="16" r="3"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "chevd": '<path d="M6 9l6 6 6-6"/>',
    "chevr": '<path d="M9 6l6 6-6 6"/>',
    "download": '<path d="M12 4v11M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>',
    "tool": '<path d="M14.7 6.3a4 4 0 0 0-5.4 5.4L4 17l3 3 5.3-5.3a4 4 0 0 0 5.4-5.4l-2.5 2.5-2.5-.5-.5-2.5z"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8, fill="none"):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="{fill}" '
            f'stroke="{color}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round">'
            f'{P[name]}</svg>')


def brand():
    logo = ('<svg width="36" height="36" viewBox="0 0 36 36" fill="none">'
            '<rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/>'
            '<rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/>'
            '<path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/>'
            '</svg>')
    return (f'<div class="brand">{logo}<div class="word"><div class="name">Cross<em>Voice</em></div>'
            '<div class="sub">Clipper</div></div></div>')


# Global navigation as the S3 candidate would have it: Exportación and Informes stay grey
# until S8 and S10.
NAV = [
    ("projects", "grid", "Proyectos", True),
    ("categories", "tag", "Categorías", True),
    ("models", "chip", "Modelos", True),
    ("exports", "export", "Exportación", False),
    ("settings", "sliders", "Ajustes", True),
]


def sidebar(active="projects"):
    items = ""
    for key, icon, label, built in NAV:
        cls = []
        if key == active:
            cls.append("on")
        if not built:
            cls.append("disabled")
        items += f'<a class="{" ".join(cls)}">{ic(icon)}{label}</a>'
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a class="disabled">{ic("report")}Informes</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def page(name, body, *, tip="", status="CrossVoice Clipper · Mandalorian", overlay=""):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar()}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:#69DA9B;margin-right:6px">{ic("bulb", "#69DA9B", 13)}</span>{tip}<span class="right">{status}</span></div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def sheet(name, body):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = (f'<!doctype html><html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>'
            f'<body class="sheet"><div class="board">{body}</div></body></html>')
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None):
    i = ic(icon) if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def case(n, title, where, stage):
    return (f'<div class="case"><div class="ccap">{n} · {title}<span>{where}</span></div>'
            f'<div class="stage">{stage}</div></div>')


def bar(pct, kind=""):
    return f'<div class="bar {kind}"><i style="width:{pct}%"></i></div>'


def wave(width, height, seed, sel=None, playhead=None, ticks=None):
    rnd = random.Random(seed)
    bars, n = [], max(40, width // 4)
    for i in range(n):
        x = i * width / n
        env = 0.25 + 0.75 * abs(math.sin(i / n * 9.1 + seed))
        h = max(2, height * 0.42 * env * (0.35 + rnd.random() * 0.65))
        inside = sel is None or (sel[0] <= x / width <= sel[1])
        c = ACCENT if inside else "#3C4B5E"
        bars.append(f'<rect x="{x:.1f}" y="{height / 2 - h:.1f}" width="{max(1.5, width / n * 0.55):.1f}" height="{2 * h:.1f}" rx="1" fill="{c}"/>')
    extra = ""
    if sel:
        a, b = sel[0] * width, sel[1] * width
        extra += f'<rect x="{a:.1f}" y="0" width="{b - a:.1f}" height="{height}" fill="#58A6FF" opacity=".10"/>'
        for x in (a, b):
            extra += f'<rect x="{x - 2:.1f}" y="0" width="4" height="{height}" rx="2" fill="#58A6FF"/>'
            extra += f'<rect x="{x - 5:.1f}" y="{height / 2 - 11:.1f}" width="10" height="22" rx="3" fill="#58A6FF"/>'
    if playhead is not None:
        extra += f'<line x1="{playhead * width:.1f}" y1="0" x2="{playhead * width:.1f}" y2="{height}" stroke="#F4F1EB" stroke-width="2"/>'
    labels = ""
    if ticks:
        labels = '<div class="spread small muted" style="padding:4px 8px 6px">' + "".join(f"<span>{t}</span>" for t in ticks) + "</div>"
    return (f'<div class="wave"><svg width="100%" height="{height}" viewBox="0 0 {width} {height}" preserveAspectRatio="none">'
            f'{"".join(bars)}{extra}</svg>{labels}</div>')


# ================================================================= illustrative data
# Mandalorian (Game communication v1): a watched folder «Temporada 1» where a ninth episode
# has just appeared, a video file and a YouTube trailer still downloading. Escape from Tarkov
# (Tarkov PMC v1): the YouTube link of the acceptance project (D49), Russian, whose detected
# language is doubtful, plus a recording of my own raid.
EPISODES = [("S01E01", "39:12"), ("S01E02", "32:44"), ("S01E03", "38:05"), ("S01E04", "41:30"),
            ("S01E05", "36:58"), ("S01E06", "37:21"), ("S01E07", "34:49"), ("S01E08", "41:41"),
            ("S01E09", "39:03")]
FOLDER_PATH = "D:\\Series\\The Mandalorian\\Temporada 1"
TARKOV_TITLE = "All Scav voice lines (Russian)"
TARKOV_URL = "youtube.com/watch?v=Qx7bR2…"


def ready():
    return pill("✓ Lista para preparar", "ok")


def ep_state(code):
    if code == "S01E08":
        return f'<span class="row" style="gap:7px"><span class="dotc"></span><span class="secondary">Detectando idioma…</span></span>'
    if code == "S01E09":
        return (f'<div style="width:190px"><div class="row small" style="gap:7px;justify-content:space-between">'
                f'<span class="secondary">Copiando audio</span><span class="tnum secondary">42 %</span></div>{bar(42)}</div>')
    return ready()


def project_banner(project="ma", tabs_on="Fuentes", sources=3, size="150 MB"):
    if project == "ma":
        cover, initials, name = "c-blue", "MA", "Mandalorian"
        meta = "Creado hoy · Biblioteca\\Mandalorian · Game communication versión 1 · 1,1 GB"
    else:
        cover, initials, name = "c-teal", "ET", "Escape from Tarkov"
        meta = f"Creado hoy · Biblioteca\\Escape from Tarkov · Tarkov PMC versión 1 · {size}" if sources else \
            "Creado hoy · Biblioteca\\Escape from Tarkov · Tarkov PMC versión 1 · 60 KB"
    state = pill(f"{sources} fuente{'s' if sources != 1 else ''}") if sources else pill("Vacío")
    tabs = [("Resumen", True, None), ("Fuentes", True, sources or None), ("Voces", False, None), ("Extracción", False, None),
            ("Revisión", False, None), ("Biblioteca", False, None), ("Ajustes del proyecto", True, None)]
    t = ""
    for label, built, count in tabs:
        cls = "on" if label == tabs_on else ("" if built else "disabled")
        cnt = f' <span class="count">{count}</span>' if count else ""
        t += f'<div class="tab {cls}">{label}{cnt}</div>'
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover {cover}">{initials}</div><div><h2 style="font-size:26px">{name}</h2>
<div class="small secondary" style="margin:3px 0 8px">{meta}</div>{state}</div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon">{ic("dots")}</span></div></div></div>
<div class="tabs" style="margin:16px 0 16px">{t}</div>"""


def src_item(icon, title, sub, state, on=False):
    return (f'<div class="src{" on" if on else ""}"><div class="box">{ic(icon, ACCENT if on else SECONDARY, 18)}</div>'
            f'<div class="grow" style="min-width:0"><div class="t">{title}</div><div class="s">{sub}</div>{state}</div></div>')


def st(kind, text):
    return f'<div class="st"><span class="dotc {kind}"></span>{text}</div>'


def st_bar(text, pct):
    return (f'<div class="st" style="justify-content:space-between"><span class="row" style="gap:7px"><span class="dotc"></span>{text}</span>'
            f'<span class="tnum">{pct} %</span></div>{bar(pct)}')


def ma_list(selected="folder"):
    items = (src_item("folder", "Temporada 1", "Carpeta · 9 episodios · 5 h 41 min", st("", "Copiando 1 episodio nuevo"), selected == "folder")
             + src_item("film", "Detrás de las cámaras", "Archivo de vídeo · 24 min", st("ok", "Lista para preparar"), selected == "file")
             + src_item("link", "Season 3 Official Trailer", "Enlace de YouTube · 2 min", st_bar("Descargando el audio", 63), selected == "link"))
    return items


def list_panel(items, hint=True, add=True):
    tip = (f'<div class="panel raised tight small secondary" style="line-height:1.45">Arrastra aquí archivos o carpetas, o pega un enlace con '
           f'<span class="kbd">Ctrl</span> <span class="kbd">V</span>. Clipper guarda una copia del audio en el proyecto.</div>') if hint else ""
    return (f'<div class="panel" style="display:flex;flex-direction:column;gap:4px;padding:16px;min-height:0">'
            f'<div class="spread" style="margin-bottom:8px"><h3>Fuentes</h3>{btn("Añadir", "compact", "plus") if add else ""}</div>'
            f'{items}<div class="grow"></div>{tip}</div>')


def folder_detail():
    rows = ""
    for code, dur in EPISODES:
        lang = '<span class="muted">—</span>' if code in ("S01E08", "S01E09") else "Inglés"
        new = ' <span class="tag mine" style="margin-left:6px">nuevo</span>' if code == "S01E09" else ""
        rows += f'<tr><td><span style="font-weight:600">{code}</span>{new}</td><td class="tnum">{dur}</td><td>{lang}</td><td>{ep_state(code)}</td></tr>'
    return f"""<div class="panel" style="padding:18px 20px;display:flex;flex-direction:column;gap:12px;min-height:0">
<div class="spread" style="align-items:flex-start"><div><h2 style="font-size:24px">Temporada 1</h2>
<div class="small secondary" style="margin-top:3px">Carpeta · {FOLDER_PATH} · 9 episodios · 5 h 41 min</div></div>
<div class="row" style="gap:10px"><span class="watch">{ic("eye", OK, 13)}Vigilando la carpeta</span>{pill("7 de 9 listos", "ok")}{btn("Quitar fuente", "compact danger")}</div></div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:16px;align-items:end">
<div><div class="label">Idioma del audio</div><div class="field select">Inglés · detectado en 7 de 9 episodios</div></div>
<div class="small secondary" style="padding-bottom:10px;line-height:1.45">{ic("volume", SECONDARY, 14)} Audio copiado al proyecto: 1,0 GB, sin pérdida. Puedes mover o borrar los originales.</div></div>
<table class="compact"><tr><th>Episodio</th><th>Duración</th><th>Idioma</th><th>Estado</th></tr>{rows}</table></div>"""


# ================================================================= 41 Sources tab
def sources_a():
    body = project_banner("ma")
    body += (f'<div style="display:grid;grid-template-columns:370px 1fr;gap:16px;height:566px">'
             f'{list_panel(ma_list("folder"))}{folder_detail()}</div>')
    page("41-fuentes-A-lista-detalle", body,
         tip="Clipper guarda una copia del audio: puedes mover o borrar los archivos originales sin perder nada.")


def sources_b():
    body = project_banner("ma")
    head = (f'<div class="spread" style="margin-bottom:10px"><div class="row" style="gap:14px"><h3>3 fuentes</h3>'
            f'<span class="small secondary">6 h 07 min · 1,1 GB de audio en el proyecto</span></div>'
            f'<div class="row" style="gap:10px"><span class="small muted">Arrastra aquí archivos o carpetas, o pega un enlace</span>{btn("Añadir fuente", "compact primary", "plus")}</div></div>')
    rows = (f'<tr class="sel"><td><span class="row" style="gap:10px">{ic("chevd", SECONDARY, 14)}{ic("folder", ACCENT, 17)}<b style="font-weight:600">Temporada 1</b></span></td>'
            f'<td><span class="row" style="gap:8px">Carpeta <span class="watch" style="padding:1px 8px">{ic("eye", OK, 12)}vigilada</span></span></td><td class="tnum">5 h 41 min</td>'
            f'<td><span class="cell-select">Inglés</span></td><td>{pill("7 de 9 listos", "ok")}</td><td>{ic("dots", SECONDARY)}</td></tr>')
    for code, dur in EPISODES:
        lang = '<span class="muted">—</span>' if code in ("S01E08", "S01E09") else "Inglés"
        new = ' <span class="tag mine" style="margin-left:6px">nuevo</span>' if code == "S01E09" else ""
        rows += f'<tr class="child"><td>{code}{new}</td><td>Episodio</td><td class="tnum">{dur}</td><td>{lang}</td><td>{ep_state(code)}</td><td></td></tr>'
    rows += (f'<tr><td><span class="row" style="gap:10px">{ic("chevr", SECONDARY, 14)}{ic("film", SECONDARY, 17)}<b style="font-weight:600">Detrás de las cámaras</b></span></td>'
             f'<td>Archivo de vídeo</td><td class="tnum">24 min</td><td><span class="cell-select">Inglés</span></td><td>{ready()}</td><td>{ic("dots", SECONDARY)}</td></tr>')
    rows += (f'<tr><td><span class="row" style="gap:10px">{ic("chevr", SECONDARY, 14)}{ic("link", SECONDARY, 17)}<b style="font-weight:600">Season 3 Official Trailer</b></span></td>'
             f'<td>Enlace de YouTube</td><td class="tnum">2 min</td><td><span class="muted">—</span></td>'
             f'<td><div style="width:190px"><div class="row small" style="gap:7px;justify-content:space-between"><span class="secondary">Descargando el audio</span><span class="tnum secondary">63 %</span></div>{bar(63)}</div></td><td>{ic("dots", SECONDARY)}</td></tr>')
    body += (f'<div class="panel" style="padding:16px 20px;height:566px;box-sizing:border-box">{head}'
             f'<table class="compact"><tr><th style="width:30%">Fuente</th><th>Tipo</th><th>Duración</th><th>Idioma</th><th>Estado</th><th style="width:30px"></th></tr>{rows}</table></div>')
    page("41-fuentes-B-tabla", body,
         tip="Haz clic en un archivo o un enlace para escucharlo, elegir un tramo o cambiar el idioma.")


# ================================================================= 42 Add a source
def tarkov_list(selected=True, extra=True):
    items = src_item("link", TARKOV_TITLE, "Enlace de YouTube · 18:42", st("warn", "Comprueba el idioma"), selected)
    if extra:
        items += src_item("film", "Raid en Customs", "Archivo de vídeo · 31 min", st("ok", "Lista para preparar"))
    return items


def add_dialog():
    tiles = (f'<div class="addtile">{ic("film", SECONDARY, 22)}<div class="t">Archivos</div><div class="s">Vídeo o audio. Cada archivo es una fuente.</div></div>'
             f'<div class="addtile">{ic("folder", SECONDARY, 22)}<div class="t">Carpeta</div><div class="s">Sus vídeos y audios, también los que aparezcan después.</div></div>'
             f'<div class="addtile on">{ic("link", ACCENT, 22)}<div class="t">Enlace</div><div class="s">Un vídeo de YouTube o Twitch.</div></div>')
    card = (f'<div class="linkcard"><div class="thumb">{ic("play", "#F4F1EB", 26, 1.5, "#F4F1EB")}<span class="dur">18:42</span></div>'
            f'<div class="grow"><div style="font-weight:600;font-size:15px">{TARKOV_TITLE}</div>'
            f'<div class="small secondary" style="margin-top:3px">YouTube · canal de ejemplo · subido hace 2 años</div>'
            f'<div class="row small" style="gap:7px;margin-top:10px">{ic("check", OK, 14)}<span>Se descargará solo el audio, unos 18 MB.</span></div></div></div>')
    return f"""<div class="scrim"><div class="modal" style="width:760px;display:flex;flex-direction:column;gap:16px">
<div class="spread"><h2 style="font-size:24px">Añadir fuente</h2>{ic("x", SECONDARY, 18)}</div>
<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:12px">{tiles}</div>
<div><div class="label">Enlace</div><div class="field focus">https://www.{TARKOV_URL}<span class="caret"></span></div></div>
{card}
<div class="spread"><span class="small muted">También puedes arrastrar archivos o carpetas a la página.</span>
<div class="row">{btn("Cancelar")}{btn("Añadir fuente", "primary")}</div></div></div></div>"""


def add_a():
    body = project_banner("et", sources=1, size="92 MB")
    body += (f'<div style="display:grid;grid-template-columns:370px 1fr;gap:16px;height:566px">'
             f'{list_panel(src_item("film", "Raid en Customs", "Archivo de vídeo · 31 min", st("ok", "Lista para preparar")))}'
             f'<div class="panel"></div></div>')
    page("42-anadir-A-dialogo", body, overlay=add_dialog(), status="CrossVoice Clipper · Escape from Tarkov",
         tip="Las listas de reproducción y los directos no se aceptan: añade los vídeos uno a uno.")


def add_band(checking=False):
    status = (f'<div class="row small" style="gap:7px;margin-top:6px"><span class="dotc"></span><span class="secondary">Comprobando el enlace…</span></div>' if checking else
              f'<div class="row small" style="gap:7px;margin-top:6px">{ic("check", OK, 14)}<span>Vídeo de YouTube · 18:42 · «{TARKOV_TITLE}» · solo el audio, unos 18 MB</span></div>')
    return f"""<div style="display:grid;grid-template-columns:1fr 1fr;gap:16px;margin-bottom:14px">
<div class="drop">{ic("download", ACCENT, 24)}<div class="grow"><div style="font-weight:600">Arrastra aquí archivos o una carpeta</div>
<div class="small secondary" style="margin-top:2px">Vídeo o audio. Una carpeta se vigila mientras Clipper está abierto.</div></div>
<div class="row" style="gap:8px">{btn("Elegir archivos…", "compact")}{btn("Elegir carpeta…", "compact")}</div></div>
<div class="panel" style="padding:12px 14px"><div class="row" style="gap:10px"><div class="field focus grow" style="min-height:38px;padding:7px 12px">{ic("link", SECONDARY, 15)}&nbsp; https://www.{TARKOV_URL}<span class="caret"></span></div>{btn("Añadir enlace", "compact primary")}</div>
{status}</div></div>"""


def add_b():
    body = project_banner("et", sources=1, size="92 MB")
    body += add_band()
    body += (f'<div style="display:grid;grid-template-columns:370px 1fr;gap:16px;height:466px">'
             f'{list_panel(src_item("film", "Raid en Customs", "Archivo de vídeo · 31 min", st("ok", "Lista para preparar"), True), hint=False, add=False)}'
             f'<div class="panel" style="padding:18px 20px;display:flex;flex-direction:column;gap:14px"><div class="spread" style="align-items:flex-start"><div><h2 style="font-size:24px">Raid en Customs</h2>'
             f'<div class="small secondary" style="margin-top:3px">Archivo de vídeo · E:\\Grabaciones\\Tarkov\\customs-0412.mp4 · 31 min · audio en el proyecto: 92 MB</div></div>'
             f'<div class="row" style="gap:10px">{ready()}{btn("Quitar fuente", "compact danger")}</div></div>'
             f'<div style="display:grid;grid-template-columns:330px 1fr;gap:14px;align-items:end"><div><div class="label">Idioma del audio</div><div class="field select">Inglés · detectado</div></div>'
             f'<div class="row" style="gap:12px;padding-bottom:6px"><div class="label" style="margin:0">Tramo</div><span class="seg"><span class="on">Todo el contenido</span><span>Solo un tramo</span></span></div></div>'
             f'{wave(900, 96, 3, ticks=["0:00", "5:00", "10:00", "15:00", "20:00", "25:00", "31:04"])}</div></div>')
    page("42-anadir-B-barra", body, status="CrossVoice Clipper · Escape from Tarkov",
         tip="Pegar un enlace con Ctrl+V en cualquier parte de Fuentes lo pone en el campo del enlace.")


def add_empty():
    body = project_banner("et", sources=0)
    body += f"""<div class="panel" style="height:566px;box-sizing:border-box;display:flex;align-items:center;justify-content:center">
<div style="width:760px;display:flex;flex-direction:column;align-items:center;gap:14px;text-align:center">
<div class="empty-ico">{ic("wave", ACCENT, 30)}</div><h2 style="font-size:26px">Añade la primera fuente</h2>
<div class="secondary" style="max-width:560px;line-height:1.5">Un archivo de vídeo o audio, una carpeta o un enlace de YouTube o Twitch. Clipper copia solo el audio al proyecto y detecta el idioma.</div>
<div class="drop hot" style="width:100%;justify-content:center;padding:26px 18px;flex-direction:column;gap:12px">{ic("download", ACCENT, 26)}<div style="font-weight:600">Arrastra aquí archivos o una carpeta</div>
<div class="row" style="gap:10px">{btn("Elegir archivos…")}{btn("Elegir carpeta…")}{btn("Pegar un enlace", "accent-outline", "link")}</div></div>
<div class="small muted">Las listas de reproducción, los directos y los vídeos protegidos no se pueden añadir.</div></div></div>"""
    page("42-anadir-C-sin-fuentes", body, status="CrossVoice Clipper · Escape from Tarkov",
         tip="La preparación de las voces llegará después; de momento las fuentes quedan listas para ella.")


# ================================================================= 43 Preview, range and language of one file
def language_block():
    return f"""<div style="display:grid;grid-template-columns:330px 1fr;gap:14px;align-items:end">
<div><div class="label">Idioma del audio</div><div class="field select" style="border-color:{WARN}">Ruso · poco seguro</div></div>
<div class="inline warn" style="padding:8px 12px">{ic("alert", WARN, 16)}<div class="grow"><div class="t">Comprueba el idioma</div><div class="s">En 3 de 5 trozos repartidos por el audio se oye ruso, y en 2, inglés. Escucha un poco y confírmalo o cámbialo.</div></div>{btn("Es ruso", "compact accent-outline", "check")}</div></div>"""


def file_head():
    return f"""<div class="spread" style="align-items:flex-start"><div><h2 style="font-size:24px">{TARKOV_TITLE}</h2>
<div class="small secondary" style="margin-top:3px">Enlace de YouTube · {TARKOV_URL} · descargado hoy · 18:42 · audio en el proyecto: 55 MB</div></div>
<div class="row" style="gap:10px">{ready()}{btn("Quitar fuente", "compact danger")}</div></div>"""


def range_choice():
    return (f'<div class="spread"><div class="row" style="gap:12px"><div class="label" style="margin:0">Tramo</div>'
            f'<span class="seg"><span>Todo el contenido</span><span class="on">Solo un tramo</span></span></div>'
            f'<span class="small secondary">Se usarán <b style="font-weight:600;color:#F4F1EB">16 min 25 s</b> de 18 min 42 s</span></div>')


def preview_a():
    body = project_banner("et", sources=2)
    detail = f"""<div class="panel" style="padding:18px 20px;display:flex;flex-direction:column;gap:14px;min-height:0">{file_head()}{language_block()}
{range_choice()}
{wave(900, 118, 7, sel=(0.058, 0.936), playhead=0.33, ticks=["0:00", "3:00", "6:00", "9:00", "12:00", "15:00", "18:42"])}
<div class="spread"><div class="row" style="gap:12px"><span class="playbtn">{ic("play", "#0A0A08", 18, 1.5, "#0A0A08")}</span><span class="tnum" style="font-weight:600">06:12</span><span class="tnum secondary">/ 18:42</span></div>
<div class="row" style="gap:10px"><span class="small secondary">Desde</span><div class="field tnum" style="width:110px;min-height:36px;padding:6px 10px">00:01:05</div>
<span class="small secondary">hasta</span><div class="field tnum" style="width:110px;min-height:36px;padding:6px 10px">00:17:30</div></div></div>
<div class="small muted">Arrastra los bordes azules para elegir el tramo. La barra espaciadora reproduce y pausa.</div></div>"""
    body += (f'<div style="display:grid;grid-template-columns:370px 1fr;gap:16px;height:566px">'
             f'{list_panel(tarkov_list())}{detail}</div>')
    page("43-tramo-A-onda", body, status="CrossVoice Clipper · Escape from Tarkov",
         tip="Un tramo deja fuera la intro y los créditos. Solo afecta a esta fuente.")


def preview_b():
    body = project_banner("et", sources=2)
    detail = f"""<div class="panel" style="padding:18px 20px;display:flex;flex-direction:column;gap:16px;min-height:0">{file_head()}{language_block()}
{range_choice()}
<div class="panel raised" style="padding:18px 18px;display:flex;flex-direction:column;gap:16px">
<div class="row" style="gap:16px"><span class="playbtn">{ic("play", "#0A0A08", 18, 1.5, "#0A0A08")}</span>
<div class="scrub"><div class="rng" style="left:5.8%;width:87.8%"></div><div class="mk" style="left:5.8%"></div><div class="mk" style="left:93.6%"></div><div class="pos" style="left:33%"></div></div>
<span class="tnum" style="font-weight:600">06:12</span><span class="tnum secondary">/ 18:42</span></div>
<div class="spread"><div class="row" style="gap:10px">{btn("Marcar el inicio aquí", "compact", "chevr")}{btn("Marcar el final aquí", "compact", "chevr")}{btn("Quitar tramo", "compact ghost", "x")}</div>
<div class="row" style="gap:10px"><span class="small secondary">Desde</span><div class="field tnum" style="width:110px;min-height:36px;padding:6px 10px">00:01:05</div>
<span class="small secondary">hasta</span><div class="field tnum" style="width:110px;min-height:36px;padding:6px 10px">00:17:30</div></div></div></div>
<div class="small muted">Escucha, para donde empieza lo que te interesa y pulsa «Marcar el inicio aquí»; igual con el final.</div></div>"""
    body += (f'<div style="display:grid;grid-template-columns:370px 1fr;gap:16px;height:566px">'
             f'{list_panel(tarkov_list())}{detail}</div>')
    page("43-tramo-B-reproductor", body, status="CrossVoice Clipper · Escape from Tarkov",
         tip="Un tramo deja fuera la intro y los créditos. Solo afecta a esta fuente.")


# ================================================================= 41 sheet of states (A and B)
def states_sheet():
    downloading = (src_item("link", "Season 3 Official Trailer", "Enlace de YouTube · 2 min", st_bar("Descargando el audio · 1,6 de 2,5 MB", 63))
                   + f'<div class="row" style="justify-content:flex-end">{btn("Cancelar descarga", "compact")}</div>')
    refused = f"""<div class="field invalid" style="min-height:36px;padding:6px 10px">https://www.youtube.com/playlist?list=PL9…<span class="caret"></span></div>
<div class="inline err" style="padding:7px 10px">{ic("alert", ERR, 16)}<div><div class="t">Es una lista de reproducción</div><div class="s">Añade los vídeos uno a uno.</div></div></div>
<div class="small muted" style="line-height:1.5">Otros motivos: un directo («añádelo cuando termine y quede grabado»), un vídeo protegido o privado, o una web que no es YouTube ni Twitch.</div>"""
    duplicate = f"""<div class="inline info" style="padding:8px 10px">{ic("copy", ACCENT, 16)}<div><div class="t">Este audio ya está en el proyecto</div><div class="s">«S01E03 copia.mkv» es el mismo que S01E03, de «Temporada 1». No se añade otra vez.</div></div></div>
<div class="small muted" style="line-height:1.5">Se reconoce por el contenido, no por el nombre ni la carpeta: renombrar o mover un archivo no lo duplica.</div>"""
    waiting = (src_item("film", "Detrás de las cámaras", "Archivo de vídeo · 24 min", st("idle", "El idioma se detectará cuando terminen los modelos"))
               + f'<div class="row" style="justify-content:flex-end"><span class="link">Ver Modelos</span></div>')
    missing = f"""<div class="row" style="gap:10px"><b style="font-weight:600">Temporada 1</b><span class="watch off">{ic("eye", WARN, 13)}Carpeta no disponible</span></div>
<div class="small secondary" style="line-height:1.5">No se encuentra {FOLDER_PATH}. Los 9 episodios ya copiados siguen listos. Clipper vuelve a vigilarla cuando aparezca.</div>"""
    unreadable = f"""<table class="compact"><tr><td style="font-weight:600">Extras.mkv</td><td class="tnum">—</td><td>{pill("Sin audio", "err")}</td></tr></table>
<div class="small secondary" style="line-height:1.5">Este archivo no tiene pista de audio o está dañado. El resto de la carpeta sigue.</div>
<div class="row" style="justify-content:flex-end">{btn("Quitar este archivo", "compact")}</div>"""
    nospace = f"""<div class="banner err" style="padding:10px 12px">{ic("drive", ERR, 20)}<div class="grow"><div class="t" style="font-size:14px">No hay espacio en D: para copiar el audio</div>
<div class="s">Hacen falta 1,0 GB y quedan 300 MB. Libera espacio o cambia la carpeta de la biblioteca en Ajustes; la copia sigue sola.</div></div></div>"""
    remove = f"""<div class="secwin" style="width:100%"><div class="cap"><span>Quitar fuente</span><span>×</span></div><div class="body" style="display:flex;flex-direction:column;gap:10px;padding:14px 16px">
<b style="font-weight:600;font-size:15px">¿Quitar «Temporada 1»?</b>
<div class="small secondary" style="line-height:1.45">Su copia del audio (1,0 GB) va a la Papelera de reciclaje. Tus archivos originales no se tocan.</div>
<div class="row" style="justify-content:flex-end">{btn("Cancelar", "compact focus")}{btn("Quitar fuente", "compact danger-fill")}</div></div></div>"""
    tools = f"""<div class="spread"><div class="row" style="gap:10px">{ic("tool", ACCENT, 18)}<div><b style="font-weight:600">Herramientas de audio y enlaces</b>
<div class="small secondary">FFmpeg y Deno, fijas · yt-dlp se actualiza solo · 150 MB</div></div></div>{pill("✓ Al día", "ok")}</div>
<div class="small muted" style="line-height:1.5">En la página Modelos, junto al motor. yt-dlp se comprobó hoy; si falla un enlace, Clipper busca una versión nueva antes de dar el error.</div>"""
    body = f"""<div class="eyebrow">41 · FUENTES · ESTADOS COMUNES A A Y B</div><h1>Lo que puede pasarle a una fuente</h1>
<div class="lead">Cada fuente pasa por «Descargando» (solo enlaces), «Copiando audio» y «Detectando idioma» hasta «Lista para preparar». Un problema se muestra en la fuente o en el archivo afectado
y nunca para a las demás fuentes. Se dibujan con el estilo de A; en B van en la fila de la tabla.</div>
<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{case(1, "Descargando un enlace", "solo el audio, se puede cancelar", downloading)}
{case(2, "Enlace no aceptado", "el motivo en el campo", refused)}
{case(3, "El mismo audio dos veces", "identidad por contenido", duplicate)}
{case(4, "Modelos sin terminar", "el idioma espera", waiting)}
{case(5, "Carpeta vigilada no disponible", "lo copiado sigue", missing)}
{case(6, "Un archivo sin audio", "el resto sigue", unreadable)}
{case(7, "Sin espacio para copiar", "aviso en la página", nospace)}
{case(8, "Quitar una fuente", "Cancelar por defecto", remove)}
{case(9, "Herramientas", "en Modelos, D77", tools)}</div>"""
    sheet("41-fuentes-hoja-estados", body)


for build in (sources_a, sources_b, states_sheet, add_a, add_b, add_empty, preview_a, preview_b):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
