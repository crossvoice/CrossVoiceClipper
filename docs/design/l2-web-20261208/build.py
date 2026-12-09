"""Generate the L2 (web client foundation) mockups as HTML; render.ps1 makes the PNGs.

Only what the web client adds (ROADMAP L2, D141, D144, D145): the folder browser served by the Host (121, three
alternatives), «already open in the other client» on Windows (122, three alternatives), reconnecting and a closed
Clipper (123, three alternatives in two states each), and what can happen with them (124, 125). The screens the web
client copies (first start, Models, Projects) follow their accepted mockups and are not drawn again. Numbering leaves
111-119 to S11. The shell helpers are copied from the S10 generator; pages share clipper.css, the approved s0.css to
s10.css and this folder's l2.css. Interface copy is Spanish (my language); folders, sizes, ports and projects
are illustrative.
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
       "../../s10-reports-20261207/s10.css", "../l2.css"]
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
ERR = "#FF7772"
PORT = "41234"

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "folderplus": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/><path d="M12 10v6M9 13h6"/>',
    "chevd": '<path d="M6 9l6 6 6-6"/>',
    "chevr": '<path d="M9 6l6 6-6 6"/>',
    "chevl": '<path d="M15 6l-6 6 6 6"/>',
    "up": '<path d="M12 19V5M6 11l6-6 6 6"/>',
    "home": '<path d="M3 11l9-7 9 7"/><path d="M5 10v10h14V10"/>',
    "doc": '<path d="M6 3h8l4 4v14H6z"/><path d="M14 3v4h4"/>',
    "desktop": '<rect x="3" y="4" width="18" height="12" rx="1.5"/><path d="M8 20h8M12 16v4"/>',
    "download": '<path d="M12 3v12M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "film": '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M7 4v16M17 4v16M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "music": '<path d="M9 18V6l11-2v12"/><circle cx="6" cy="18" r="3"/><circle cx="17" cy="16" r="3"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="1.5"/><path d="M5 13l2-8h10l2 8"/><path d="M17 16.5h.01"/>',
    "lock": '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
    "box": '<path d="M3 7l9-4 9 4v10l-9 4-9-4z"/><path d="M3 7l9 4 9-4M12 11v10"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.5 3 14.5 0 18M12 3c-3 3.5-3 14.5 0 18"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "trash": '<path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3"/>',
    "power": '<path d="M12 3v9"/><path d="M6.3 7.5a8 8 0 1 0 11.4 0"/>',
    "plug": '<path d="M9 2v6M15 2v6M7 8h10v4a5 5 0 0 1-10 0z"/><path d="M12 17v5"/>',
    "tabs": '<rect x="3" y="6" width="18" height="14" rx="2"/><path d="M3 10h18M8 6V3h8v3"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8, fill="none"):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="{fill}" '
            f'stroke="{color}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round">'
            f'{P[name]}</svg>')


LOGO = ('<svg width="{s}" height="{s}" viewBox="0 0 36 36" fill="none">'
        '<rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/>'
        '<rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/>'
        '<path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/>'
        '</svg>')


def logo(size=36):
    return LOGO.replace("{s}", str(size))


def brand():
    return (f'<div class="brand">{logo()}<div class="word"><div class="name">Cross<em>Voice</em></div>'
            '<div class="sub">Clipper</div></div></div>')


NAV = [
    ("projects", "grid", "Proyectos"),
    ("models", "chip", "Modelos"),
]


FULL_NAV = [("projects", "grid", "Proyectos"), ("categories", "tag", "Categorías"), ("models", "chip", "Modelos"),
            ("exports", "export", "Exportación"), ("settings", "sliders", "Ajustes")]


def sidebar(active="projects", dim=False, nav=None):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in (nav or NAV))
    return (f'<aside class="sidebar">{brand()}<nav class="nav{" dim" if dim else ""}">{items}</nav>'
            '<div class="bottom"><div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def browser_frame(inner, *, path="/", title="CrossVoice Clipper", extra_tab=""):
    return (f'<div class="browser"><div class="tabs-strip"><div class="btab on">{logo(14)}<span>{title}</span><span class="x">×</span></div>{extra_tab}'
            f'<div class="btab" style="width:40px;justify-content:center">+</div></div>'
            f'<div class="addr"><span>{ic("chevl", "#A7A8AE")}</span><span>{ic("chevr", "#5E5F65")}</span><span>{ic("refresh", "#A7A8AE")}</span>'
            f'<div class="url">{ic("info", "#8A8B92", 13)}<span class="host">127.0.0.1:{PORT}</span><span class="path">{path}</span></div>'
            f'<span>{ic("eye", "#5E5F65")}</span></div>{inner}</div>')


def webapp(body, *, tip="", status="CrossVoice Clipper 0.12.0", active="projects", dim=False, overlay="", footer_class="", footer=None):
    foot = footer if footer is not None else (
        f'<b>Consejo:</b><span style="color:#69DA9B;margin-right:6px">{ic("bulb", "#69DA9B", 13)}</span>{tip}<span class="right">{status}</span>')
    return (f'<div class="webapp"><div class="main">{sidebar(active, dim)}<main class="content" style="position:relative">{body}</main></div>'
            f'<div class="footer {footer_class}">{foot}</div>{overlay}</div>')


def write(name, html_body, body_class=""):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = (f'<!doctype html><html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>'
            f'<body class="{body_class}">{html_body}</body></html>')
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def web_page(name, body, **kw):
    path = kw.pop("path", "/")
    write(name, browser_frame(webapp(body, **kw), path=path))


def sheet(name, body):
    write(name, f'<div class="board">{body}</div>', "sheet")


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def case(n, title, where, stage):
    return (f'<div class="case"><div class="ccap">{n} · {title}<span>{where}</span></div>'
            f'<div class="stage">{stage}</div></div>')


# ================================================================= pages behind the windows
LIBRARY_FULL = "C:\\Users\\Mateo\\Documents\\CrossVoice Clipper\\Biblioteca"


def first_start():
    return f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel" style="width:1000px;padding:30px 34px">
<div class="spread"><div class="eyebrow" style="color:#58A6FF">PRIMER INICIO · PASO 1 DE 2</div><div class="progress-steps"><i class="on"></i><i></i></div></div>
<h1 style="font-size:32px;margin:8px 0 6px">Te damos la bienvenida a CrossVoice Clipper</h1>
<p class="subtitle">Antes de empezar, elige el idioma y dónde se guardan tus proyectos. Puedes cambiar los dos más tarde en Ajustes.</p>
<div style="display:grid;grid-template-columns:300px 1fr;gap:20px 28px;margin-top:26px;align-items:start">
<div class="row" style="align-items:flex-start">{ic("globe", ACCENT, 22)}<div><h3>Idioma</h3><div class="small secondary" style="margin-top:4px">El de la interfaz y el de la traducción de los clips.</div></div></div>
<div><div class="field select" style="width:380px">Español</div><div class="small muted" style="margin-top:6px">Tomado del navegador. El cambio se aplica al momento.</div></div>
<div class="divider" style="grid-column:span 2;margin:4px 0"></div>
<div class="row" style="align-items:flex-start">{ic("folder", ACCENT, 22)}<div><h3>Carpeta de la biblioteca</h3><div class="small secondary" style="margin-top:4px">Cada proyecto tendrá aquí su propia subcarpeta.</div></div></div>
<div><div class="row"><div class="field grow">{LIBRARY_FULL}</div>{btn("Cambiar…", icon="folder")}</div>
<div class="row small" style="margin-top:10px;gap:18px"><span class="row" style="gap:6px">{ic("drive", SECONDARY, 14)}<span class="secondary">Disco C: · 812 GB libres</span></span>{pill("✓ Se puede escribir", "ok")}</div>
<div class="panel raised tight small secondary" style="margin-top:14px">Aquí van las fuentes descargadas, los clips maestros en WAV y su catálogo. Una temporada puede ocupar varios GB: si tienes otro disco con más espacio, elígelo ahora.</div></div></div>
<div class="spread" style="margin-top:26px"><span class="small muted">Después: descarga de modelos</span>{btn("Continuar", "primary", "arrow")}</div></div></div>"""


PROJECTS = [
    ("MA", "c-blue", "Mandalorian", "Game communication", "25", "1", "315", "152", ("Listo", "ok"), "Hace 5 min"),
    ("ET", "c-teal", "Escape from Tarkov", "Squire Boy", "2", "3", "215", "143", ("Extrayendo 40 %", "info"), "Ahora"),
    ("TS", "c-amber", "Thomas Sowell", "Game communication", "4", "1", "40", "0", ("Listo", "ok"), "Ayer"),
]
HEAD = "<tr><th>Proyecto</th><th>Fuentes</th><th>Voces</th><th>Clips</th><th>Por revisar</th><th>Estado</th><th>Actividad</th></tr>"


def projects_page():
    rows = ""
    for i, (ini, cls, name, tpl, src, voices, clips, rev, (st, sk), when) in enumerate(PROJECTS):
        rows += (f'<tr class="{"on" if i == 0 else ""}"><td><div class="row"><div class="cover sm {cls}">{ini}</div>'
                 f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">{tpl}</div></div></div></td>'
                 f'<td>{src}</td><td>{voices}</td><td>{clips}</td><td class="muted">{rev}</td><td>{pill(st, sk)}</td><td class="secondary">{when}</td></tr>')
    side = f"""<div class="panel" style="display:flex;flex-direction:column;gap:14px"><div class="row" style="gap:14px"><div class="cover md c-blue">MA</div>
<div><h3>Mandalorian</h3><div class="small secondary">Game communication</div></div></div>
<div class="panel raised tight"><div class="label">Carpeta en la biblioteca</div><div class="row" style="gap:8px">{ic("folder", ACCENT)}<span>Biblioteca\\Mandalorian</span></div></div>
<div class="kv"><span class="k">Plantilla</span><span>Game communication</span><span class="k">Categorías</span><span>15 de 15</span><span class="k">Creado</span><span>18 nov 2026</span><span class="k">Espacio usado</span><span>2,1 GB</span></div>
<div class="divider" style="margin:4px 0"></div><div class="row">{btn("Abrir proyecto", "accent-outline", "arrow")}{btn("Renombrar", icon="pencil")}</div>
<div style="margin-top:auto" class="spread"><span class="small muted">Doble clic en una fila para abrir.</span>{btn("Eliminar", "compact danger", "trash")}</div></div>"""
    return f"""<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">TU BIBLIOTECA</div><h1>Proyectos</h1>
<p class="subtitle">Convierte vídeos y audios en clips listos para tu soundboard.</p></div><div class="row" style="margin-top:20px">{btn("Crear proyecto", "primary", "plus")}</div></div>
<div class="spread" style="margin:22px 0 14px"><span class="small eyebrow">3 proyectos</span><div class="field placeholder" style="width:260px">{ic("search")}<span style="margin-left:8px">Buscar un proyecto</span></div></div>
<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0">
<div class="panel" style="padding:6px 8px;position:relative"><table>{HEAD}{rows}</table></div>{side}</div>"""


# ================================================================= 121 the folder browser served by the Host
DOCS = [("CrossVoice Clipper", "Hoy, 10:05", "3 carpetas"), ("Juegos", "2 dic", "12 carpetas"),
        ("Proyectos de vídeo", "28 nov", "7 carpetas"), ("Streams", "20 nov", "41 carpetas"),
        ("Facturas", "14 oct", "2 carpetas"), ("Plantillas de Office", "3 mar", "vacía"), ("Zoom", "11 ene", "1 carpeta")]


def fb_places(on="Documentos", linux=False):
    if linux:
        groups = [("LUGARES", [("home", "Carpeta personal", ""), ("doc", "Documentos", ""), ("film", "Vídeos", ""),
                               ("download", "Descargas", ""), ("desktop", "Escritorio", "")]),
                  ("DISPOSITIVOS", [("drive", "Sistema  /", "843 GB"), ("drive", "Datos", "1,6 TB")])]
    else:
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


def fb_rows(selected="CrossVoice Clipper", items=DOCS, cols=("Nombre", "Modificado", "")):
    out = f'<div class="r h"><span></span><span>{cols[0]}</span><span>{cols[1]}</span><span>{cols[2]}</span></div>'
    for name, when, meta in items:
        out += (f'<div class="r {"on" if name == selected else ""}">{ic("folder", ACCENT if name == selected else SECONDARY, 16)}'
                f'<span>{name}</span><span class="meta">{when}</span><span class="meta">{meta}</span></div>')
    return out


def crumbs(parts):
    out = ""
    for i, part in enumerate(parts):
        last = i == len(parts) - 1
        out += f'<span class="c {"last" if last else ""}">{part}</span>'
        if not last:
            out += ic("chevr", MUTED, 12)
    return f'<div class="crumbs">{out}</div>'


def fb_footer(path, action="Elegir esta carpeta", facts=None, primary_off=False):
    facts = facts if facts is not None else (
        f'<span class="row" style="gap:6px">{ic("drive", SECONDARY, 14)}Disco C: · 812 GB libres</span>{pill("✓ Se puede escribir", "ok")}')
    return (f'<div class="foot"><div class="row"><span class="small secondary" style="width:64px">Carpeta</span><div class="field grow">{path}</div></div>'
            f'<div class="spread"><div class="facts">{facts}</div><div class="row">{btn("Cancelar")}'
            f'{btn(action, "primary" + (" off" if primary_off else ""), "check")}</div></div></div>')


def explorer_a():
    dialog = f"""<div class="fb" style="width:1000px;height:640px">
<div class="head"><h2>Elegir la carpeta de la biblioteca</h2><span class="secondary">{ic("x", SECONDARY, 18)}</span></div>
<div class="spread" style="padding:0 22px 12px"><div class="row" style="gap:8px"><span class="btn compact icon">{ic("chevl")}</span><span class="btn compact icon">{ic("up")}</span>
{crumbs(["Disco C:", "Users", "Mateo", "Documents"])}</div>{btn("Nueva carpeta", "compact", "folderplus")}</div>
<div style="display:grid;grid-template-columns:210px 1fr;flex:1;min-height:0;border-top:1px solid var(--border)">
<div class="places">{fb_places()}</div><div class="rows">{fb_rows()}</div></div>
{fb_footer("C:\\Users\\Mateo\\Documents\\CrossVoice Clipper")}</div>"""
    web_page("121-explorador-A-lugares", first_start(), active=None, dim=True, overlay=f'<div class="scrim">{dialog}</div>',
             tip="La ventana muestra las carpetas de este equipo; Clipper las lee por ti.", status="CrossVoice Clipper · Primer inicio")


def explorer_b():
    rows = ""
    for name, when, meta in DOCS:
        on = name == "CrossVoice Clipper"
        rows += (f'<div class="r {"on" if on else ""}" style="grid-template-columns:22px 1fr 110px">{ic("folder", ACCENT if on else SECONDARY, 16)}'
                 f'<span>{name}</span><span class="meta" style="text-align:right">{meta}</span></div>')
    chips = "".join(f'<span class="chip {"on" if lab == "Documentos" else ""}">{ic(i, ACCENT if lab == "Documentos" else SECONDARY, 13)}{lab}</span>'
                    for i, lab in [("home", "Mateo"), ("doc", "Documentos"), ("desktop", "Escritorio"), ("film", "Vídeos"),
                                   ("drive", "C:"), ("drive", "D:")])
    dialog = f"""<div class="fb" style="width:760px;height:660px">
<div class="head"><h2>Elegir la carpeta de la biblioteca</h2><span class="secondary">{ic("x", SECONDARY, 18)}</span></div>
<div style="padding:0 22px 12px;display:flex;flex-direction:column;gap:10px">
<div class="row"><span class="btn icon">{ic("up")}</span><div class="field focus grow">C:\\Users\\Mateo\\Documents<span class="caret"></span></div>{btn("Ir")}</div>
<div class="placechips">{chips}</div></div>
<div class="rows" style="border-top:1px solid var(--border);flex:1;min-height:0">{rows}
<div class="newrow">{ic("folderplus", ACCENT)}Nueva carpeta aquí</div></div>
<div class="foot"><div class="spread"><div><div class="small secondary">Se elegirá</div><div style="font-weight:600;margin-top:2px">C:\\Users\\Mateo\\Documents\\CrossVoice Clipper</div>
<div class="facts" style="margin-top:6px"><span class="row" style="gap:6px">{ic("drive", SECONDARY, 14)}Disco C: · 812 GB libres</span>{pill("✓ Se puede escribir", "ok")}</div></div>
<div class="row">{btn("Cancelar")}{btn("Elegir", "primary", "check")}</div></div></div></div>"""
    web_page("121-explorador-B-ruta", first_start(), active=None, dim=True, overlay=f'<div class="scrim">{dialog}</div>',
             tip="Escribe o pega una ruta, o ve entrando en las carpetas.", status="CrossVoice Clipper · Primer inicio")


def explorer_c():
    def col(items, path=None, on=None):
        out = ""
        for name in items:
            cls = "on" if name == on else ("path" if name == path else "")
            color = ACCENT if name in (on, path) else SECONDARY
            out += f'<div class="m {cls}">{ic("folder", color, 15)}<span>{name}</span><span class="chev">{ic("chevr", MUTED, 12)}</span></div>'
        return f'<div class="col">{out}</div>'
    cols = (col(["Disco C:", "Datos D:"], path="Disco C:")
            + col(["Program Files", "ProgramData", "Users", "Windows"], path="Users")
            + col(["Mateo", "Public"], path="Mateo")
            + col(["Desktop", "Documents", "Downloads", "Music", "Pictures", "Videos"], path="Documents")
            + col([d[0] for d in DOCS], on="CrossVoice Clipper"))
    detail = f"""<div style="padding:16px;display:flex;flex-direction:column;gap:10px;border-left:1px solid var(--border)">
<div class="empty-ico" style="width:52px;height:52px">{ic("folder", ACCENT, 26)}</div><h3>CrossVoice Clipper</h3>
<div class="kv" style="grid-template-columns:90px 1fr"><span class="k">Contiene</span><span>3 carpetas</span><span class="k">Modificada</span><span>Hoy, 10:05</span><span class="k">Disco</span><span>C: · 812 GB libres</span></div>
{pill("✓ Se puede escribir", "ok")}</div>"""
    dialog = f"""<div class="fb" style="width:1420px;height:620px">
<div class="head"><h2>Elegir la carpeta de la biblioteca</h2><div class="row">{btn("Nueva carpeta", "compact", "folderplus")}<span class="secondary" style="margin-left:10px">{ic("x", SECONDARY, 18)}</span></div></div>
<div style="display:grid;grid-template-columns:1fr 240px;flex:1;min-height:0;border-top:1px solid var(--border)"><div class="miller">{cols}</div>{detail}</div>
{fb_footer("C:\\Users\\Mateo\\Documents\\CrossVoice Clipper", facts="")}</div>"""
    web_page("121-explorador-C-columnas", first_start(), active=None, dim=True, overlay=f'<div class="scrim">{dialog}</div>',
             tip="Cada columna es una carpeta; la elegida queda a la derecha con sus datos.", status="CrossVoice Clipper · Primer inicio")


# ================================================================= 122 already open in the other client (Windows)
def taskbar(on=()):
    icons = ""
    for key in ["start", "files", "browser", "clipper", "overlay"]:
        mark = logo(20) if key == "clipper" else ic({"start": "grid", "files": "folder", "browser": "globe", "overlay": "box"}[key], "#C9CAD0", 18)
        icons += f'<span class="tb {"on" if key in on else ""}">{mark}</span>'
    return f'<div class="taskbar">{icons}</div>'


def dialog(left, top, width, title, text, buttons, *, note="", icon="info", icon_color=ACCENT, cap="CrossVoice Clipper"):
    return f"""<div class="dlg" style="left:{left}px;top:{top}px;width:{width}px"><div class="cap"><span class="row" style="gap:8px">{logo(16)}{cap}</span><span>×</span></div>
<div class="body"><div class="row" style="align-items:flex-start;gap:14px">{ic(icon, icon_color, 26)}<div class="grow"><div class="title">{title}</div>
<div class="secondary" style="margin-top:6px;line-height:1.45">{text}</div></div></div>{note}
<div class="row" style="justify-content:flex-end;margin-top:6px">{buttons}</div></div></div>"""


def case_caption(left, top, n, title, sub):
    return f'<div class="casecap" style="left:{left}px;top:{top}px;width:720px"><b>{n} · {title}</b><br>{sub}</div>'


def open_a():
    c1 = dialog(60, 200, 700, "CrossVoice Clipper ya está abierto en la app de escritorio",
                "Solo puede haber uno abierto a la vez con tu biblioteca. Sigue en la app de escritorio, o ciérrala y vuelve a abrir la versión del navegador.",
                btn("Cerrar") + btn("Ir a la app de escritorio", "primary", "external"))
    c2 = dialog(840, 200, 700, "CrossVoice Clipper está abierto en el navegador",
                "Solo puede haber uno abierto a la vez con tu biblioteca. Sigue en el navegador, o ciérralo allí y vuelve a abrir la app de escritorio.",
                btn("Cerrar") + btn("Abrir en el navegador", "primary", "external"))
    body = (case_caption(60, 120, "1", "Abres la versión del navegador", "con la app de escritorio ya abierta")
            + case_caption(840, 120, "2", "Abres la app de escritorio", "con la versión del navegador ya abierta")
            + c1 + c2 + taskbar(("clipper",)))
    write("122-abierto-A-avisar", f'<div class="desk">{body}</div>')


def open_b():
    note1 = f'<div class="panel raised tight small secondary">«Cerrar y abrir aquí» cierra la app de escritorio y abre Clipper en el navegador, con todo como estaba.</div>'
    c1 = dialog(60, 170, 700, "CrossVoice Clipper ya está abierto en la app de escritorio",
                "Solo puede haber uno abierto a la vez con tu biblioteca.",
                btn("Ir a la app de escritorio", icon="external") + btn("Cerrar la app y abrir aquí", "primary", "arrow"), note=note1)
    c2 = dialog(840, 170, 700, "CrossVoice Clipper está abierto en el navegador",
                "Solo puede haber uno abierto a la vez con tu biblioteca.",
                btn("Abrir en el navegador", icon="external") + btn("Cerrar el del navegador y abrir aquí", "primary", "arrow"))
    busy = dialog(840, 520, 700, "La versión del navegador está trabajando",
                  "Está descargando los modelos (45 %). Si la cierras, la descarga se pausa y sigue cuando abras aquí la app de escritorio.",
                  btn("Volver") + btn("Cerrarla y abrir aquí", "primary"), icon="alert", icon_color=WARN)
    body = (case_caption(60, 100, "1", "Abres la versión del navegador", "con la app de escritorio ya abierta")
            + case_caption(840, 100, "2", "Abres la app de escritorio", "con la versión del navegador ya abierta; abajo, si está trabajando")
            + c1 + c2 + busy + taskbar(("clipper",)))
    write("122-abierto-B-cambiar", f'<div class="desk">{body}</div>')


def mini_desktop_app(left, top, width, height):
    scale = width / 1600
    inner = f"""<div style="width:1600px;height:900px;transform:scale({scale});transform-origin:0 0;background:var(--window)">
<div class="app"><div class="titlebar"><span>CrossVoice Clipper<span class="capver">0.12.0</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(nav=FULL_NAV)}<main class="content">{projects_page()}</main></div><div class="footer"><b>Consejo:</b>Doble clic en un proyecto para abrirlo.</div></div></div>"""
    return f'<div class="mini-window" style="left:{left}px;top:{top}px;width:{width}px;height:{height}px">{inner}</div>'


def mini_browser(left, top, width, height):
    scale = width / 1600
    inner = f'<div style="width:1600px;height:900px;transform:scale({scale});transform-origin:0 0">{browser_frame(webapp(projects_page(), tip="Doble clic en un proyecto para abrirlo."))}</div>'
    return f'<div class="mini-window" style="left:{left}px;top:{top}px;width:{width}px;height:{height}px">{inner}</div>'


def open_c():
    w, h = 720, 405
    toast1 = (f'<div class="toast" style="position:absolute;left:{60 + w // 2}px;top:{190 + h - 70}px;bottom:auto;font-size:13px">'
              f'{ic("info", ACCENT)}<span>Clipper ya estaba abierto aquí, en la app de escritorio.</span></div>')
    toast2 = (f'<div class="toast" style="position:absolute;left:{840 + w // 2}px;top:{190 + h - 70}px;bottom:auto;font-size:13px">'
              f'{ic("info", ACCENT)}<span>Clipper ya estaba abierto en el navegador.</span></div>')
    body = (case_caption(60, 110, "1", "Abres la versión del navegador", "con la app de escritorio abierta: la ventana pasa al frente, sin preguntar")
            + case_caption(840, 110, "2", "Abres la app de escritorio", "con la versión del navegador abierta: se abre una pestaña con ella, sin preguntar")
            + mini_desktop_app(60, 190, w, h) + mini_browser(840, 190, w, h) + toast1 + toast2
            + '<div class="casecap" style="left:60px;top:640px;width:1480px">Para cambiar de una a otra, se cierra la abierta y se abre la otra. En Linux solo existe la versión del navegador: abrirla otra vez abre otra pestaña.</div>'
            + taskbar(("clipper", "browser")))
    write("122-abierto-C-ir-al-abierto", f'<div class="desk">{body}</div>')


# ================================================================= 123 reconnecting and a closed Clipper
def closed_text():
    return ("Se cerró porque no quedaba ninguna pestaña abierta ni trabajo en marcha, o porque se cerró el equipo. "
            "Tus proyectos están a salvo.")


def reconnect_a1():
    body = (f'<div class="reconnect" style="margin-bottom:16px"><span class="spinner"></span><div class="grow"><b style="font-weight:600">Reconectando con CrossVoice Clipper…</b>'
            f'<span class="secondary"> Se perdió la conexión con esta pestaña; el trabajo sigue en el equipo.</span></div></div>'
            f'<div class="inert" style="display:flex;flex-direction:column;flex:1;min-height:0">{projects_page()}</div>')
    web_page("123-reconexion-A1-aviso", body, tip="Mientras reconecta, la página no responde a clics.")


def reconnect_a2():
    card = f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel closed-card">
<div class="empty-ico">{ic("power", ACCENT, 28)}</div><h1 style="font-size:30px;margin:18px 0 8px">CrossVoice Clipper se ha cerrado</h1>
<p class="subtitle" style="line-height:1.5">{closed_text()}</p>
<div class="panel raised tight small secondary" style="margin-top:18px">Para seguir, ábrelo otra vez desde el menú de aplicaciones o su acceso directo. Esta pestaña ya no sirve: puedes cerrarla.</div>
<div class="row" style="margin-top:20px">{btn("Volver a intentar", icon="refresh")}</div></div></div>"""
    web_page("123-reconexion-A2-cerrado", card, tip="«Volver a intentar» comprueba si Clipper sigue abierto en esta dirección.")


def load_screen(title, text, extra=""):
    return f"""<div class="loadscreen">{logo(64)}<div class="big">{title}</div><div class="secondary" style="max-width:640px;text-align:center;line-height:1.5">{text}</div>
{extra}</div>"""


def reconnect_b1():
    overlay = load_screen("Reconectando…", "Se perdió la conexión con esta pestaña. El trabajo sigue en el equipo; en cuanto vuelva, verás todo como está ahora.",
                          '<div class="dots"><i class="on"></i><i class="on"></i><i></i></div>')
    web_page("123-reconexion-B1-pantalla", projects_page(), overlay=overlay, tip="La pantalla de carga tapa la página mientras reconecta.")


def reconnect_b2():
    overlay = load_screen("CrossVoice Clipper se ha cerrado", closed_text() + " Ábrelo otra vez desde el menú de aplicaciones o su acceso directo.",
                          f'<div class="row" style="margin-top:6px">{btn("Volver a intentar", icon="refresh")}</div>')
    web_page("123-reconexion-B2-cerrado", projects_page(), overlay=overlay, tip="La misma pantalla dice que Clipper se cerró.")


def reconnect_c1():
    body = f'<div style="display:flex;flex-direction:column;flex:1;min-height:0">{projects_page()}</div>'
    footer = (f'<span class="spinner" style="margin-right:10px;width:13px;height:13px"></span><b>Sin conexión con CrossVoice Clipper.</b>'
              f'Reconectando… Mientras tanto no se puede cambiar nada.<span class="right">CrossVoice Clipper 0.12.0</span>')
    web_page("123-reconexion-C1-pie", body.replace('class="btn primary"', 'class="btn primary off"'), footer=footer, footer_class="warnbar")


def reconnect_c2():
    modal = f"""<div class="scrim"><div class="modal" style="width:640px"><div class="row" style="align-items:flex-start;gap:14px">{ic("power", ACCENT, 26)}
<div><h2>CrossVoice Clipper se ha cerrado</h2><p class="secondary" style="line-height:1.5;margin:8px 0 0">{closed_text()} Ábrelo otra vez desde el menú de aplicaciones o su acceso directo.</p></div></div>
<div class="row" style="justify-content:flex-end;margin-top:22px">{btn("Volver a intentar", icon="refresh")}</div></div></div>"""
    footer = '<b>Sin conexión con CrossVoice Clipper.</b>Clipper se ha cerrado.<span class="right">CrossVoice Clipper 0.12.0</span>'
    web_page("123-reconexion-C2-cerrado", projects_page(), overlay=modal, footer=footer, footer_class="warnbar")


# ================================================================= 124 the folder browser: what can happen
def mini_fb(title, top, rows, foot, height=330):
    return (f'<div class="fb" style="width:100%;height:{height}px;box-shadow:none"><div class="head" style="padding:12px 16px 8px"><h3>{title}</h3>'
            f'<span class="secondary">{ic("x", SECONDARY, 14)}</span></div>{top}<div class="rows" style="flex:1;min-height:0;border-top:1px solid var(--border)">{rows}</div>{foot}</div>')


def sheet_124():
    gguf = [("Qwen3.6-35B-A3B-Q4_K_M.gguf", "21,4 GB"), ("Qwen4-35B-A3B-Q4_K_M-00001-of-00002.gguf", "26,0 GB · 2 partes"),
            ("gemma-4-12b-it-Q5_K_M.gguf", "8,9 GB")]
    rows = '<div class="r h" style="grid-template-columns:22px 1fr 160px"><span></span><span>Nombre</span><span>Tamaño</span></div>'
    rows += '<div class="r" style="grid-template-columns:22px 1fr 160px">' + ic("folder", SECONDARY, 15) + '<span>Antiguos</span><span class="meta">2 carpetas</span></div>'
    for i, (name, size) in enumerate(gguf):
        rows += (f'<div class="r {"on" if i == 0 else ""}" style="grid-template-columns:22px 1fr 160px">{ic("box", ACCENT if i == 0 else SECONDARY, 15)}'
                 f'<span>{name}</span><span class="meta">{size}</span></div>')
    c1 = mini_fb("Importar un modelo de lenguaje", crumbs(["Datos D:", "Modelos", "LLM"]).replace('class="crumbs"', 'class="crumbs" style="padding:0 16px 8px"'), rows,
                 f'<div class="foot" style="padding:10px 16px"><div class="spread"><span class="small secondary">Solo se ven carpetas y archivos .gguf</span>'
                 f'<div class="row">{btn("Cancelar", "compact")}{btn("Importar este archivo", "compact primary", "check")}</div></div></div>')
    linux_rows = ""
    for name, meta in [("Clipper", "vacía"), ("Escape from Tarkov", "4 vídeos"), ("Música", "vacía")]:
        on = name == "Clipper"
        linux_rows += (f'<div class="r {"on" if on else ""}" style="grid-template-columns:22px 1fr 90px">{ic("folder", ACCENT if on else SECONDARY, 15)}'
                       f'<span>{name}</span><span class="meta">{meta}</span></div>')
    c2 = (f'<div class="fb" style="width:100%;height:330px;box-shadow:none"><div style="display:grid;grid-template-columns:200px 1fr;flex:1;min-height:0">'
          f'<div class="places">{fb_places("Vídeos", linux=True)}</div><div class="rows">{crumbs(["/", "home", "user", "Vídeos"]).replace("class=\"crumbs\"", "class=\"crumbs\" style=\"padding:8px 14px\"")}{linux_rows}</div></div></div>')
    noperm = (f'<div class="r h"><span></span><span>Nombre</span><span>Modificado</span><span></span></div>'
              f'<div class="r on">{ic("lock", WARN, 15)}<span>System Volume Information</span><span class="meta">—</span><span class="meta"></span></div>'
              f'<div style="padding:12px 16px" class="row">{ic("alert", WARN)}<span class="state-warn small">No se puede abrir esta carpeta: no tienes permiso para verla.</span></div>')
    c3 = mini_fb("Elegir la carpeta de la biblioteca", "", noperm, "", 210)
    typed = (f'<div style="padding:12px 16px;display:flex;flex-direction:column;gap:10px"><div class="field invalid">D:\\Clipper\\Biblioteca</div>'
             f'<div class="row small">{ic("alert", ERR, 14)}<span class="state-err">Esa carpeta no existe.</span><span class="grow"></span>{btn("Crearla", "compact", "folderplus")}</div></div>')
    c4 = mini_fb("Elegir la carpeta de la biblioteca", "", typed, "", 210)
    newf = (f'<div class="r">{ic("folder", SECONDARY, 15)}<span>Juegos</span><span class="meta">2 dic</span><span></span></div>'
            f'<div class="r on">{ic("folderplus", ACCENT, 15)}<div class="field focus" style="min-height:30px;padding:4px 8px">Clipper<span class="caret"></span></div><span></span>'
            f'<span>{btn("Crear", "compact primary")}</span></div>'
            f'<div style="padding:8px 16px" class="small muted">Los nombres siguen las reglas de Windows en todos los equipos.</div>')
    c5 = mini_fb("Nueva carpeta", "", newf, "", 210)
    ro = (f'<div style="padding:12px 16px;display:flex;flex-direction:column;gap:10px"><div class="field">E:\\</div>'
          f'<div class="facts">{ic("drive", SECONDARY, 14)}DVD E: · 0 B libres {pill("✕ No se puede escribir", "err")}</div>'
          f'<div class="row" style="justify-content:flex-end">{btn("Cancelar", "compact")}{btn("Elegir esta carpeta", "compact primary off", "check")}</div></div>')
    c6 = mini_fb("Elegir la carpeta de la biblioteca", "", ro, "", 210)
    body = f"""<div class="eyebrow">L2 · EXPLORADOR DE CARPETAS · HOJA COMPARTIDA</div><h1>Lo que puede pasar al elegir una carpeta o un archivo</h1>
<p class="lead">El navegador no da rutas del equipo, así que Clipper (el Host) lee las carpetas y el cliente web las muestra. Sirve igual con cualquiera de las tres alternativas de 121.</p>
<div class="cases" style="grid-template-columns:repeat(3,minmax(0,1fr));grid-template-rows:auto auto">
{case("1", "Importar un modelo", "Modelos · Importar modelo…", c1)}
{case("2", "En Linux", "Kubuntu: carpeta personal y dispositivos", c2)}
{case("3", "Sin permiso", "una carpeta que el sistema no deja ver", c3)}
{case("4", "Una ruta que no existe", "escrita o pegada", c4)}
{case("5", "Nueva carpeta", "en la carpeta abierta", c5)}
{case("6", "No se puede escribir", "biblioteca o exportación", c6)}</div>"""
    sheet("124-explorador-hoja-estados", body)


# ================================================================= 125 the web client's life: what can happen
def sheet_125():
    def frame(content, h=200):
        return f'<div style="background:var(--surface);border:1px solid var(--border);border-radius:8px;height:{h}px;padding:14px 16px;display:flex;flex-direction:column;gap:10px">{content}</div>'
    c1 = frame(f'<div class="row">{ic("tabs", ACCENT, 22)}<b style="font-weight:600">Se abre otra pestaña con el mismo Clipper</b></div>'
               f'<div class="small secondary" style="line-height:1.5">Abrir otra vez la versión del navegador (menú, acceso directo) no arranca otro Clipper: abre una pestaña nueva del que ya está abierto. Todas las pestañas ven lo mismo al momento.</div>')
    c2 = frame(f'<div class="row">{ic("download", ACCENT, 22)}<b style="font-weight:600">El trabajo sigue sin pestañas</b></div>'
               f'<div class="small secondary" style="line-height:1.5">Cerrar la pestaña, minimizar el navegador o bloquear la sesión no para nada (D144): la descarga, la extracción o la exportación siguen en el equipo. Al volver, la página muestra cómo van.</div>')
    c3 = frame(f'<div class="row">{ic("power", ACCENT, 22)}<b style="font-weight:600">Se cierra solo cuando ya no hace falta</b></div>'
               f'<div class="small secondary" style="line-height:1.5">Sin ninguna pestaña abierta y sin trabajo en marcha durante 5 minutos, Clipper se cierra solo y deja libre la memoria de la tarjeta gráfica. Una pestaña que vuelve después ve «CrossVoice Clipper se ha cerrado» (123).</div>')
    c4 = frame(f'<div class="row">{ic("lock", ACCENT, 22)}<b style="font-weight:600">La dirección de inicio sirve una vez</b></div>'
               f'<div class="small secondary" style="line-height:1.5">El acceso directo abre una dirección con un código de un solo uso, válido 60 segundos. Después la pestaña sigue funcionando y se puede recargar; copiar la dirección a otro navegador no da acceso.</div>')
    c5 = frame(f'<div class="row">{ic("external", ACCENT, 22)}<b style="font-weight:600">«Abrir en el Explorador» abre la carpeta</b></div>'
               f'<div class="small secondary" style="line-height:1.5">En el mismo equipo, Clipper abre la carpeta en el gestor de archivos del sistema: el Explorador en Windows, Dolphin u otro en Linux. En Linux el botón dice «Abrir en el gestor de archivos».</div>')
    c6 = frame(f'<div class="row">{ic("globe", ACCENT, 22)}<b style="font-weight:600">Solo en este equipo</b></div>'
               f'<div class="small secondary" style="line-height:1.5">La versión del navegador solo se abre en el mismo equipo (127.0.0.1, D145). Otros equipos y el móvil quedan para más adelante.</div>')
    body = f"""<div class="eyebrow">L2 · LA VERSIÓN DEL NAVEGADOR · HOJA COMPARTIDA</div><h1>Lo que puede pasar con la versión del navegador</h1>
<p class="lead">Comportamiento propuesto para el lanzador, las pestañas y el cierre automático (D144, D145). Sirve con cualquier alternativa de 122 y 123.</p>
<div class="cases" style="grid-template-columns:repeat(3,minmax(0,1fr))">
{case("1", "Abrirla otra vez", "Windows y Linux", c1)}
{case("2", "Cerrar la pestaña con trabajo", "descarga, extracción, exportación", c2)}
{case("3", "Cierre automático", "sin pestañas ni trabajo", c3)}
{case("4", "La dirección de inicio", "seguridad del puerto local", c4)}
{case("5", "Abrir una carpeta", "Proyectos, biblioteca", c5)}
{case("6", "Solo este equipo", "D145", c6)}</div>"""
    sheet("125-navegador-hoja-estados", body)


for build in [explorer_a, explorer_b, explorer_c, open_a, open_b, open_c, reconnect_a1, reconnect_a2, reconnect_b1, reconnect_b2,
              reconnect_c1, reconnect_c2, sheet_124, sheet_125]:
    build()
print("written:", len(list(OUT.glob("*.html"))))
