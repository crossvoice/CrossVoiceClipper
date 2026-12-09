"""Generate the L3.2 (sources in the web client) mockups as HTML; render.ps1 makes the PNGs.

L3.2 copies S3 and S9's accepted screens into the browser: the Sources tab (41 B with S4's 53 A columns), «Añadir fuente» (42 A,
42 C, with S9's 91 A track step) and the preview, range and language panel (43 A). Those are not drawn again. Two choices the
desktop does not settle are drawn: what opening a project means with several tabs (141) and how files are added from a browser,
which gives no paths (142), three alternatives each. Numbering follows L3.1's 131. The shell helpers are copied from the L3.1
generator; pages share clipper.css, the approved s0.css to s10.css, l2.css, l31.css and this folder's l32.css. Interface copy is
Spanish (my language); projects, folders and sizes are illustrative.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s3-sources-20261118/s3.css", "../../s4-voices-20261119/s4.css",
       "../../s5-extraction-20261119/s5.css", "../../s7-library-editing-20261119/s7.css",
       "../../s8-exports-20261120/s8.css", "../../s9-robustness-20261207/s9.css",
       "../../s10-reports-20261207/s10.css", "../../l2-web-20261208/l2.css",
       "../../l3.1-web-20261208/l31.css", "../l32.css"]
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
PORT = "41234"

P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "chevr": '<path d="M9 6l6 6-6 6"/>',
    "chevl": '<path d="M15 6l-6 6 6 6"/>',
    "chevd": '<path d="M6 9l6 6 6-6"/>',
    "up": '<path d="M12 19V5M6 11l6-6 6 6"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "back": '<path d="M19 12H5M11 6l-6 6 6 6"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "film": '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M7 4v16M17 4v16M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "link": '<path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1"/><path d="M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1"/>',
    "home": '<path d="M3 11l9-7 9 7"/><path d="M5 10v10h14V10"/>',
    "doc": '<path d="M6 3h8l4 4v14H6z"/><path d="M14 3v4h4"/>',
    "desktop": '<rect x="3" y="4" width="18" height="12" rx="1.5"/><path d="M8 20h8M12 16v4"/>',
    "download": '<path d="M12 3v12M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "music": '<path d="M9 18V6l11-2v12"/><circle cx="6" cy="18" r="3"/><circle cx="17" cy="16" r="3"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="1.5"/><path d="M5 13l2-8h10l2 8"/><path d="M17 16.5h.01"/>',
    "upload": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "pause": '<path d="M8 5v14M16 5v14"/>',
    "play": '<path d="M7 4l13 8-13 8z"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8, fill="none"):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="{fill}" '
            f'stroke="{color}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round">{P[name]}</svg>')


LOGO = ('<svg width="{s}" height="{s}" viewBox="0 0 36 36" fill="none">'
        '<rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/>'
        '<rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/>'
        '<path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/>'
        '</svg>')


def logo(size=36):
    return LOGO.replace("{s}", str(size))


NAV = [("projects", "grid", "Proyectos"), ("categories", "tag", "Categorías"), ("models", "chip", "Modelos"), ("settings", "sliders", "Ajustes")]


def sidebar(active="projects"):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in NAV)
    return (f'<aside class="sidebar"><div class="brand">{logo()}<div class="word"><div class="name">Cross<em>Voice</em></div>'
            f'<div class="sub">Clipper</div></div></div><nav class="nav">{items}</nav>'
            '<div class="bottom"><div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def browser_frame(inner, path="/", tabs=(("CrossVoice Clipper", True),)):
    strip = "".join(f'<div class="btab {"on" if on else ""}">{logo(14)}<span>{title}</span><span class="x">×</span></div>' for title, on in tabs)
    return (f'<div class="browser"><div class="tabs-strip">{strip}<div class="btab" style="width:40px;justify-content:center">+</div></div>'
            f'<div class="addr"><span>{ic("chevl", "#A7A8AE")}</span><span>{ic("chevr", "#5E5F65")}</span><span>{ic("refresh", "#A7A8AE")}</span>'
            f'<div class="url">{ic("info", "#8A8B92", 13)}<span class="host">127.0.0.1:{PORT}</span><span class="path">{path}</span></div>'
            f'<span>{ic("eye", "#5E5F65")}</span></div>{inner}</div>')


def webapp(body, *, tip, status, active="projects", overlay=""):
    foot = f'<b>Consejo:</b><span style="color:#69DA9B;margin-right:6px">{ic("bulb", "#69DA9B", 13)}</span>{tip}<span class="right">{status}</span>'
    return (f'<div class="webapp"><div class="main">{sidebar(active)}<main class="content" style="position:relative">{body}</main></div>'
            f'<div class="footer">{foot}</div>{overlay}</div>')


def write(name, html_body):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    (OUT / f"{name}.html").write_text(f'<!doctype html><html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>'
                                      f'<body>{html_body}</body></html>', encoding="utf-8")


def btn(text, kind="", icon=None, color=None):
    return f'<span class="btn {kind}">{ic(icon, color or "currentColor") if icon else ""}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def bar(pct, kind=""):
    return f'<div class="bar {kind}"><i style="width:{pct}%"></i></div>'


# ================================================================= illustrative data
TWO_TABS = (("Mandalorian · CrossVoice Clipper", True), ("Escape from Tarkov · CrossVoice Clipper", False))
TWO_TABS_ET = (("Mandalorian · CrossVoice Clipper", False), ("Escape from Tarkov · CrossVoice Clipper", True))


def hero(project="ma", sources=3):
    if project == "ma":
        cover, initials, name, meta = "c-blue", "MA", "Mandalorian", "Creado el 18 nov 2026 · Biblioteca\\Mandalorian · 2,1 GB · Game communication"
    else:
        cover, initials, name, meta = "c-teal", "ET", "Escape from Tarkov", "Creado el 19 nov 2026 · Biblioteca\\Escape from Tarkov · 410 MB · Tarkov PMC"
    tabs = "".join(f'<div class="tab {"on" if label == "Fuentes" else ""}">{label}{cnt}</div>'
                   for label, cnt in [("Resumen", ""), ("Fuentes", f' <span class="count">{sources}</span>'), ("Ajustes del proyecto", "")])
    return f"""<div class="back" style="margin-bottom:12px">{ic("back", "currentColor", 14)} Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover {cover}" style="width:96px;height:96px;font-size:30px">{initials}</div><div><h2 style="font-size:26px">{name}</h2>
<div class="small secondary" style="margin:3px 0 8px">{meta}</div>{pill(f"{sources} fuentes", "info")}</div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon">{ic("dots")}</span></div></div></div>
<div class="tabs" style="margin:16px 0 14px">{tabs}</div>"""


def state_wait(text="En espera"):
    return f'<span class="row" style="gap:7px"><span class="dotc idle"></span><span class="secondary">{text}</span></span>'


def state_bar(text, pct):
    return (f'<div style="width:190px"><div class="row small" style="gap:7px;justify-content:space-between">'
            f'<span class="secondary">{text}</span><span class="tnum secondary">{pct} %</span></div>{bar(pct)}</div>')


def ready():
    return pill("✓ Preparada", "ok")


def table(rows, count, meta, extra_head=""):
    head = (f'<div class="spread" style="margin-bottom:10px"><div class="row" style="gap:14px"><h3>{count}</h3>'
            f'<span class="small secondary">{meta}</span></div>'
            f'<div class="row" style="gap:10px">{extra_head}<span class="small muted">Arrastra aquí archivos, o pega un enlace</span>{btn("Añadir fuente", "compact primary", "plus")}</div></div>')
    return (f'<div class="panel" style="padding:16px 20px;flex:1;min-height:0;box-sizing:border-box">{head}'
            f'<table class="compact"><tr><th style="width:30%">Fuente</th><th>Duración</th><th>Idioma</th><th>Voces que se oyen</th><th>Estado</th><th style="width:30px"></th></tr>{rows}</table></div>')


def row(icon, name, dur, lang, voices, state, child=False, chev="chevr", folder_tag=""):
    if child:
        return f'<tr class="child"><td>{name}</td><td class="tnum">{dur}</td><td>{lang}</td><td class="secondary">{voices}</td><td>{state}</td><td></td></tr>'
    return (f'<tr><td><span class="row" style="gap:10px">{ic(chev, SECONDARY, 14)}{ic(icon, ACCENT if icon == "folder" else SECONDARY, 17)}<b style="font-weight:600">{name}</b>{folder_tag}</span></td>'
            f'<td class="tnum">{dur}</td><td>{lang}</td><td class="secondary">{voices}</td><td>{state}</td><td>{ic("dots", SECONDARY)}</td></tr>')


def ma_rows(waiting):
    eps = [("S02E01", "35:10", "Inglés", "Mando · Grogu", ready()), ("S02E02", "42:03", "Inglés", "Mando", ready()),
           ("S02E03", "39:47", '<span class="cell-select">Inglés</span>', "—", state_wait("En espera") if waiting else state_bar("Transcribiendo", 38)),
           ("S02E04", "33:12", '<span class="muted">—</span>', "—", state_wait("En espera") if waiting else state_bar("Copiando audio", 61))]
    out = row("folder", "Temporada 2", "2 h 30 min", '<span class="cell-select">Inglés</span>', "Mando · Grogu",
              pill("2 de 4 preparados", "info"), chev="chevd",
              folder_tag=f' <span class="watch" style="padding:1px 8px">{ic("eye", OK, 12)}vigilada</span>')
    out += "".join(row("", n, d, l, v, s, child=True) for n, d, l, v, s in eps)
    out += row("film", "Detrás de las cámaras", "24 min", '<span class="cell-select">Inglés</span>', "Mando", ready())
    out += row("link", "Season 3 Official Trailer", "2 min", '<span class="muted">—</span>', "—",
               state_wait("En espera") if waiting else state_bar("Descargando el audio", 63))
    return out


def et_rows(waiting):
    out = row("link", "All Scav voice lines (Russian)", "18:42", '<span class="cell-select">Ruso</span>', "Scav", ready())
    out += row("film", "Raid en Customs", "31 min", '<span class="cell-select">Inglés</span>', "PMC · Scav", ready())
    out += row("film", "Raid en Interchange", "28 min", '<span class="muted">—</span>', "—",
               state_wait("En espera") if waiting else state_bar("Copiando audio", 44))
    out += row("film", "Raid en Reserve", "36 min", '<span class="muted">—</span>', "—", state_wait("En espera") if waiting else state_wait("Esperando"))
    return out


def work_banner(title, text, action):
    return (f'<div class="work-banner">{ic("info", ACCENT, 20)}<div class="grow"><div class="t">{title}</div><div class="s">{text}</div></div>'
            f'{btn(action, "primary")}</div>')


def project_page(name, body, tabs, tip, status, overlay=""):
    write(name, browser_frame(webapp(f'<div style="display:flex;flex-direction:column;height:100%">{body}</div>', tip=tip, status=status,
                                     overlay=overlay), "/#/project/…", tabs))


TIP = "Los archivos y enlaces se copian en el proyecto que está trabajando; los demás esperan."


# ================================================================= 141 A · the tab that opens a project takes the work
def open_a():
    body = hero("et", 4) + work_banner(
        "Clipper está trabajando en «Mandalorian», abierto en otra pestaña",
        "Escape from Tarkov ha pasado a esperar: sus fuentes se copian y se preparan cuando vuelve a trabajar aquí.",
        "Trabajar aquí") + table(et_rows(True), "4 fuentes", "1 h 54 min · 410 MB de audio en el proyecto")
    project_page("141-abrir-A-la-ultima-manda", body, TWO_TABS_ET, TIP, "CrossVoice Clipper · Escape from Tarkov (en espera)")


# ================================================================= 141 B · asks first when another tab's project is working
def open_b():
    body = hero("ma", 3) + table(ma_rows(True), "3 fuentes", "2 h 56 min · 1,3 GB de audio en el proyecto")
    dialog = (f'<div class="scrim"><div class="modal" style="width:620px;display:flex;flex-direction:column;gap:14px">'
              f'<div class="spread"><h2 style="font-size:22px">Escape from Tarkov está trabajando</h2>{ic("x", SECONDARY, 18)}</div>'
              f'<div class="secondary" style="line-height:1.55">En otra pestaña, Clipper está copiando 2 fuentes de Escape from Tarkov. '
              f'Si Mandalorian trabaja aquí, Escape from Tarkov espera hasta que vuelvas a él.<br><br>'
              f'También puedes solo mirar Mandalorian: lo que añadas esperará.</div>'
              f'<div class="spread" style="margin-top:6px"><span></span><div class="row">{btn("Solo mirar")}{btn("Trabajar en Mandalorian", "primary")}</div></div></div></div>')
    project_page("141-abrir-B-pregunta", body, TWO_TABS, TIP, "CrossVoice Clipper · Mandalorian", dialog)


# ================================================================= 141 C · the working project keeps it
def open_c():
    body = hero("ma", 3) + work_banner(
        "Solo mirando: Clipper sigue trabajando en «Escape from Tarkov», abierto en otra pestaña",
        "Las fuentes de Mandalorian esperan. Cuando Escape from Tarkov termine o se cierre su pestaña, Mandalorian trabajará solo.",
        "Trabajar aquí") + table(ma_rows(True), "3 fuentes", "2 h 56 min · 1,3 GB de audio en el proyecto")
    project_page("141-abrir-C-el-primero-sigue", body, TWO_TABS, TIP, "CrossVoice Clipper · Mandalorian (solo mirando)")


# ================================================================= 142 adding files from the browser
def fb_places(on="Datos D:"):
    groups = [("LUGARES", [("home", "Mateo", ""), ("desktop", "Escritorio", ""), ("doc", "Documentos", ""),
                           ("download", "Descargas", ""), ("film", "Vídeos", ""), ("music", "Música", "")]),
              ("UNIDADES", [("drive", "Disco C:", "812 GB"), ("drive", "Datos D:", "1,6 TB")])]
    out = ""
    for g, items in groups:
        out += f'<div class="g">{g}</div>'
        for icon, label, free in items:
            out += (f'<div class="p {"on" if label == on else ""}">{ic(icon, ACCENT if label == on else SECONDARY, 15)}{label}'
                    f'{f"<span class=free>{free}</span>" if free else ""}</div>')
    return out


def crumbs(parts):
    out = ""
    for i, part in enumerate(parts):
        last = i == len(parts) - 1
        out += f'<span class="c {"last" if last else ""}">{part}</span>'
        if not last:
            out += ic("chevr", MUTED, 12)
    return f'<div class="crumbs">{out}</div>'


def add_tiles(on):
    def tile(key, icon, title, sub):
        sel = key == on
        return f'<div class="addtile{" on" if sel else ""}">{ic(icon, ACCENT if sel else SECONDARY, 22)}<div class="t">{title}</div><div class="s">{sub}</div></div>'
    return (tile("files", "film", "Archivos", "Vídeo o audio. Cada archivo es una fuente.")
            + tile("folder", "folder", "Carpeta", "Sus vídeos y audios, también los que aparezcan después.")
            + tile("link", "link", "Enlace", "Un vídeo de YouTube o Twitch."))


def add_a():
    files = [("Extras", "folder", "", "", False, True), ("S02E01.mkv", "film", "1,6 GB", "35:10", True, False),
             ("S02E02.mkv", "film", "1,9 GB", "42:03", True, False), ("S02E03.mkv", "film", "1,8 GB", "39:47", True, False),
             ("S02E04.mkv", "film", "1,5 GB", "33:12", False, False), ("notas.txt", None, "", "", False, False)]
    rows = f'<div class="r files h"><span></span><span></span><span>Nombre</span><span>Tamaño</span><span>Modificado</span></div>'
    for name, icon, size, _, checked, is_folder in files:
        if icon is None:
            continue  # only folders and video or audio files are listed
        box = "" if is_folder else f'<span class="ck {"on" if checked else ""}">{ic("check", "#0A0A08", 12, 2.6) if checked else ""}</span>'
        rows += (f'<div class="r files {"on" if checked else ""}"><span>{box}</span>{ic(icon, ACCENT if is_folder or checked else SECONDARY, 16)}'
                 f'<span>{name}</span><span class="meta">{size}</span><span class="meta">{"2 dic" if not is_folder else "—"}</span></div>')
    fb = f"""<div class="fb" style="position:absolute;left:330px;top:130px;width:1000px;height:580px">
<div class="head"><h2>Elegir archivos de vídeo o audio</h2><span class="secondary">{ic("x", SECONDARY, 18)}</span></div>
<div class="spread" style="padding:0 22px 12px"><div class="row" style="gap:8px"><span class="btn compact icon">{ic("chevl")}</span><span class="btn compact icon">{ic("up")}</span>
{crumbs(["Datos D:", "Series", "The Mandalorian", "Temporada 2"])}</div></div>
<div style="display:grid;grid-template-columns:210px 1fr;flex:1;min-height:0;border-top:1px solid var(--border)">
<div class="places">{fb_places()}</div><div class="rows">{rows}</div></div>
<div class="foot"><div class="spread"><div class="facts"><span>3 archivos elegidos · 5,3 GB</span><span class="muted">Ctrl o Mayús para elegir varios</span></div>
<div class="row">{btn("Cancelar")}{btn("Añadir 3 archivos", "primary", "check")}</div></div></div></div>"""
    add = (f'<div class="modal" style="position:absolute;left:280px;top:100px;width:760px;display:flex;flex-direction:column;gap:16px;opacity:.55">'
           f'<div class="spread"><h2 style="font-size:24px">Añadir fuente</h2>{ic("x", SECONDARY, 18)}</div>'
           f'<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:12px">{add_tiles("files")}</div></div>')
    cap = ('<div class="caption-l32" style="left:330px;top:722px;width:1000px">Archivos y Carpeta abren esta ventana de Clipper, con las '
           'carpetas y los vídeos de este equipo. Arrastrar archivos desde el explorador a la página los sube al proyecto, con su barra.</div>')
    body = hero("ma", 3) + table(ma_rows(False), "3 fuentes", "2 h 56 min · 1,3 GB de audio en el proyecto")
    project_page("142-anadir-A-explorador-y-subir", body, (("Mandalorian · CrossVoice Clipper", True),), TIP,
                 "CrossVoice Clipper · Mandalorian", f'<div class="scrim">{fb}{cap}</div>')


def add_b():
    zone = (f'<div class="dropzone">{ic("alert", WARN, 34)}<div class="t">El navegador no dice dónde están los archivos que arrastras</div>'
            f'<div class="s">Usa «Añadir fuente» › Archivos o Carpeta: Clipper los busca en este equipo y guarda una copia del audio, '
            f'como en la app de escritorio. Los enlaces sí se pueden pegar.</div></div>')
    body = hero("ma", 3) + table(ma_rows(False), "3 fuentes", "2 h 56 min · 1,3 GB de audio en el proyecto") + zone
    project_page("142-anadir-B-solo-explorador", body, (("Mandalorian · CrossVoice Clipper", True),), TIP, "CrossVoice Clipper · Mandalorian")


def add_c():
    ups = [("S02E01.mkv", "1,6 GB", 100), ("S02E02.mkv", "1,9 GB", 58), ("S02E03.mkv", "1,8 GB", 0)]
    rows = ""
    for name, size, pct in ups:
        state = pill("✓ Subido", "ok") if pct == 100 else (f'<div>{bar(pct)}</div>' if pct else '<span class="secondary small">En cola</span>')
        rows += f'<div class="uprow">{ic("film", SECONDARY, 16)}<span>{name}</span><span>{state}</span><span class="meta small secondary">{size}</span></div>'
    dialog = (f'<div class="scrim"><div class="modal" style="width:760px;display:flex;flex-direction:column;gap:16px">'
              f'<div class="spread"><h2 style="font-size:24px">Añadir fuente</h2>{ic("x", SECONDARY, 18)}</div>'
              f'<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:12px">{add_tiles("files")}</div>'
              f'<div><div class="spread"><div class="label">Subiendo 3 archivos al proyecto</div><span class="small secondary tnum">2,7 de 5,3 GB</span></div>{rows}</div>'
              f'<div class="small secondary" style="line-height:1.5">{ic("info", SECONDARY, 14)} Archivos usa la ventana del navegador y sube una copia: '
              f'Clipper no sabe dónde están los originales, así que su fila no abre su carpeta. Carpeta sigue usando la ventana de Clipper para vigilarla.</div>'
              f'<div class="spread"><span class="small muted">También puedes arrastrar archivos a la página.</span>'
              f'<div class="row">{btn("Cancelar subida")}{btn("Añadir fuente", "primary off")}</div></div></div></div>')
    body = hero("ma", 3) + table(ma_rows(False), "3 fuentes", "2 h 56 min · 1,3 GB de audio en el proyecto")
    project_page("142-anadir-C-subir-con-el-navegador", body, (("Mandalorian · CrossVoice Clipper", True),), TIP,
                 "CrossVoice Clipper · Mandalorian", dialog)


for build in [open_a, open_b, open_c, add_a, add_b, add_c]:
    build()
print("written:", len(list(OUT.glob("*.html"))))
