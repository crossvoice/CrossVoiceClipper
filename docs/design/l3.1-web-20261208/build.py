"""Generate the L3.1 (categories, templates and settings in the web client) mockups as HTML; render.ps1 makes the PNGs.

L3.1 copies S2's accepted screens into the browser: Categories (31 A as D73, D74 and D83 left it), «Ajustes del proyecto»
(33 B with D82's «Cambiar plantilla») and Settings (15 B with 35 B). Those are not drawn again. The one screen choice the
desktop does not settle is how the browser opens a project while only S2's tab exists there (131, three alternatives).
Numbering follows L2's 121-125. The shell helpers are copied from the L2 generator; pages share clipper.css, the approved
s0.css to s10.css, l2.css and this folder's l31.css. Interface copy is Spanish (my language); projects, folders and
sizes are illustrative.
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
       "../../s10-reports-20261207/s10.css", "../../l2-web-20261208/l2.css", "../l31.css"]
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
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
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "back": '<path d="M19 12H5M11 6l-6 6 6 6"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "trash": '<path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "layers": '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "lock": '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="none" '
            f'stroke="{color}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round">{P[name]}</svg>')


LOGO = ('<svg width="{s}" height="{s}" viewBox="0 0 36 36" fill="none">'
        '<rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/>'
        '<rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/>'
        '<path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/>'
        '</svg>')


def logo(size=36):
    return LOGO.replace("{s}", str(size))


# L3.1's sidebar: Categorías and Ajustes join; Exportación (L3.6) and Incidencias (L3.7) are not shown yet (D148 point 9).
NAV = [("projects", "grid", "Proyectos"), ("categories", "tag", "Categorías"), ("models", "chip", "Modelos"), ("settings", "sliders", "Ajustes")]


def sidebar(active="projects"):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in NAV)
    return (f'<aside class="sidebar"><div class="brand">{logo()}<div class="word"><div class="name">Cross<em>Voice</em></div>'
            f'<div class="sub">Clipper</div></div></div><nav class="nav">{items}</nav>'
            '<div class="bottom"><div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def browser_frame(inner, path="/"):
    return (f'<div class="browser"><div class="tabs-strip"><div class="btab on">{logo(14)}<span>CrossVoice Clipper</span><span class="x">×</span></div>'
            f'<div class="btab" style="width:40px;justify-content:center">+</div></div>'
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


def toggle(on=True):
    return f'<span class="toggle{"" if on else " off"}"></span>'


# ================================================================= illustrative data
GAME = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl", "retreat", "hold", "hello", "follow",
        "battle", "respect", "cry", "scream", "effort"]
SUFFIX = {"laugh": "sonido", "cry": "sonido", "scream": "sonido", "effort": "sonido", "battle": "frase o sonido"}
OFF = {"insult", "intimidate", "hold"}
TIP = "Las categorías que busca este proyecto se eligen en Ajustes del proyecto; las de la plantilla, en Categorías."
STATUS = "CrossVoice Clipper · Mandalorian"


def switches():
    chips = ""
    for n in GAME:
        k = f' <span class="k">· {SUFFIX[n]}</span>' if n in SUFFIX else ""
        chips += f'<span class="tchip {"off" if n in OFF else ""}">{toggle(n not in OFF)}{n}{k}</span>'
    return f'<div class="chips">{chips}</div>'


def grp(title, content):
    return (f'<div class="small muted" style="margin:0 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div>'
            f'<div class="panel" style="padding:12px 16px">{content}</div>')


def project_settings(max_width=1180):
    tpl = (f'<div class="spread"><div class="row" style="gap:12px">{ic("layers", ACCENT, 20)}<div><div style="font-weight:600">Game communication</div>'
           f'<div class="small secondary" style="margin-top:2px">El proyecto sigue la plantilla tal como está en Categorías.</div></div></div>'
           f'{btn("Cambiar plantilla", "compact", "layers")}</div>')
    cats = (f'<div class="spread" style="margin-bottom:6px"><span class="small secondary"><b style="font-weight:600;color:#F4F1EB">15 de 18 activas</b> · pasa el ratón por una categoría para ver qué busca</span>'
            f'{btn("Activar todas", "compact")}</div>{switches()}')
    audio = (f'<div class="spread"><div class="row" style="gap:12px">{ic("volume", ACCENT, 20)}<div><div style="font-weight:600">Reducción de ruido de fondo</div>'
             f'<div class="small secondary" style="margin-top:2px">Limpia la música y los ruidos detrás de la voz en este proyecto.</div></div></div>'
             f'<div class="field select" style="width:320px">Como en Ajustes (activada)</div></div>')
    return (f'<div style="display:flex;flex-direction:column;gap:12px;max-width:{max_width}px">'
            f'<div>{grp("PLANTILLA", tpl)}</div><div>{grp("CATEGORÍAS", cats)}</div><div>{grp("AUDIO", audio)}</div></div>')


def hero():
    return f"""<div class="back" style="margin-bottom:12px">{ic("back", "currentColor", 14)} Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue" style="width:96px;height:96px;font-size:30px">MA</div><div><h2 style="font-size:26px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 8px">Creado el 18 nov 2026 · Biblioteca\\Mandalorian · 2,1 GB · Game communication</div>{pill("25 fuentes", "info")}</div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon">{ic("dots")}</span></div></div></div>"""


def tabs(items, on):
    out = ""
    for label, state in items:
        cls = "on" if label == on else ("disabled" if state == "later" else "")
        lock = f'<span class="soon">{ic("lock", "#5E5D64", 12)}</span>' if state == "later" else ""
        out += f'<div class="tab {cls}">{label}{lock}</div>'
    return f'<div class="tabs" style="margin:16px 0 18px">{out}</div>'


def page_131(name, body, overlay="", active="projects"):
    write(name, browser_frame(webapp(body, tip=TIP, status=STATUS, active=active, overlay=overlay), "/#/proyecto"))


# ================================================================= 131 A · the tabs it has
def open_a():
    body = hero() + tabs([("Resumen", "now"), ("Ajustes del proyecto", "now")], "Ajustes del proyecto") + project_settings()
    body += ('<div class="note-l31">Cada parte del navegador añade su pestaña en su sitio: Fuentes y Voces entre Resumen y Ajustes del proyecto, '
             'luego Extracción, Biblioteca y Exportación. Resumen muestra la carpeta, las fechas y el espacio, sin los botones de pasos que aún no hay.</div>')
    page_131("131-proyecto-A-pestanas-que-hay", body)


# ================================================================= 131 B · every tab, the later ones disabled
def open_b():
    items = [("Resumen", "now"), ("Fuentes", "later"), ("Voces", "later"), ("Extracción", "later"), ("Biblioteca", "later"),
             ("Exportación", "later"), ("Ajustes del proyecto", "now")]
    body = hero() + tabs(items, "Ajustes del proyecto") + project_settings()
    body += ('<div class="tip-l31" style="left:440px;top:268px">Llega en una próxima versión del navegador.<br>'
             '<span class="muted">Mientras, usa la app de escritorio en Windows.</span></div>')
    page_131("131-proyecto-B-todas-las-pestanas", body)


# ================================================================= 131 C · no project page yet: a dialog from Projects
def open_c():
    rows = ""
    data = [("MA", "c-blue", "Mandalorian", "25 fuentes", "25", "1", "315", "152", "Hace 5 min", True),
            ("ET", "c-teal", "Escape from Tarkov", "2 fuentes", "2", "3", "215", "143", "Ayer", False),
            ("TS", "c-amber", "Thomas Sowell", "4 fuentes", "4", "1", "40", "—", "2 dic", False)]
    for ini, cls, name, sub, src, voices, clips, rev, when, on in data:
        rows += (f'<tr class="{"on" if on else ""}"><td><div class="row"><div class="cover sm {cls}">{ini}</div>'
                 f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">{sub}</div></div></div></td>'
                 f'<td>{src}</td><td>{voices}</td><td>{clips}</td><td class="muted">{rev}</td><td>{pill(sub, "info")}</td><td class="secondary">{when}</td></tr>')
    head = "<tr><th>Proyecto</th><th>Fuentes</th><th>Voces</th><th>Clips</th><th>Por revisar</th><th>Estado</th><th>Actividad</th></tr>"
    side = f"""<div class="panel" style="display:flex;flex-direction:column;gap:14px"><div class="row" style="gap:14px"><div class="cover md c-blue">MA</div>
<div><h3>Mandalorian</h3><div class="small secondary">25 fuentes</div></div></div>
<div class="kv"><span class="k">Plantilla</span><span>Game communication</span><span class="k">Categorías</span><span>15 de 18</span></div>
<div class="divider" style="margin:4px 0"></div><div class="row">{btn("Ajustes del proyecto", "accent-outline", "sliders")}{btn("Renombrar", icon="pencil")}</div>
<div style="margin-top:auto" class="spread"><span></span>{btn("Eliminar", "compact danger", "trash")}</div></div>"""
    body = f"""<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">TU BIBLIOTECA</div><h1>Proyectos</h1>
<p class="subtitle">Convierte vídeos y audios en clips listos para tu soundboard.</p></div><div class="row" style="margin-top:20px">{btn("Crear proyecto", "primary", "plus")}</div></div>
<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0;margin-top:22px">
<div class="panel" style="padding:6px 8px"><table>{head}{rows}</table></div>{side}</div>"""
    dialog = (f'<div class="scrim"></div><div class="dlg-l31"><div class="spread"><div><div class="eyebrow" style="color:{ACCENT}">MANDALORIAN</div>'
              f'<h2 style="font-size:22px;margin-top:4px">Ajustes del proyecto</h2></div><span class="btn icon">{ic("x")}</span></div>'
              f'<div style="margin-top:16px">{project_settings(1000)}</div>'
              f'<div class="spread" style="margin-top:16px"><span class="small muted">Los cambios se guardan al momento.</span>{btn("Cerrar")}</div></div>')
    write("131-proyecto-C-dialogo-en-proyectos", browser_frame(webapp(body, tip=TIP, status="CrossVoice Clipper · 3 proyectos", overlay=dialog), "/"))


for build in [open_a, open_b, open_c]:
    build()
print("written:", len(list(OUT.glob("*.html"))))
