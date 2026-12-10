"""Generate the N1 («Categories before Projects») mockups as HTML; render.ps1 makes the PNGs.

Screens: Categories right after the first start (131, three alternatives), the end of the first start (132, two) and the empty
Projects page (133, three). Every screen has the new side menu: Categorías before Proyectos. The shell helpers are copied from the
S11.4b generator; pages share clipper.css and the approved s0.css to s10.css. Interface copy is Spanish (my language); the templates
are the two built-in ones of a fresh install, with their real category names.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s3-sources-20261118/s3.css", "../../s4-voices-20261119/s4.css",
       "../../s5-extraction-20261119/s5.css", "../../s7-library-editing-20261119/s7.css",
       "../../s8-exports-20261120/s8.css", "../../s9-robustness-20261207/s9.css", "../../s10-reports-20261207/s10.css"]
VERSION = "1.0.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "lock": '<rect x="5" y="11" width="14" height="9" rx="2"/><path d="M8 11V8a4 4 0 0 1 8 0v3"/>',
    "gpu": '<rect x="3" y="7" width="18" height="10" rx="2"/><circle cx="9" cy="12" r="2.2"/><circle cx="15.5" cy="12" r="2.2"/><path d="M6 17v3M18 17v3"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8M17 16.5h.01"/>',
    "trash": '<path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="none" '
            f'stroke="{color}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round">{P[name]}</svg>')


def brand():
    logo = ('<svg width="36" height="36" viewBox="0 0 36 36" fill="none">'
            '<rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/>'
            '<rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/>'
            '<path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/>'
            '</svg>')
    return (f'<div class="brand">{logo}<div class="word"><div class="name">Cross<em>Voice</em></div>'
            '<div class="sub">Clipper</div></div></div>')


# N1: Categorías comes first.
NAV = [
    ("categories", "tag", "Categorías"),
    ("projects", "grid", "Proyectos"),
    ("models", "chip", "Modelos"),
    ("exports", "export", "Exportación"),
    ("settings", "sliders", "Ajustes"),
]


def sidebar(active, dim=False, models_pct=None):
    items = ""
    for key, icon, label in NAV:
        extra = f'<span class="small" style="margin-left:auto;color:{ACCENT}">{models_pct}</span>' if key == "models" and models_pct else ""
        items += f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}{extra}</a>'
    return (f'<aside class="sidebar">{brand()}<nav class="nav{" dim" if dim else ""}">{items}</nav>'
            f'<div class="bottom"><nav class="nav{" dim" if dim else ""}"><a>{ic("alert")}Incidencias</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def page(name, body, *, tip, status, active, dim=False, models_pct=None):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(active, dim, models_pct)}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:{OK};margin-right:6px">{ic("bulb", OK, 13)}</span>{tip}<span class="right">{status}</span></div>
</div></body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


# ================================================================= the built-in templates
GAME = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl", "retreat", "hold", "hello", "follow",
        "battle", "respect", "cry", "scream", "effort"]
SOUND = {"laugh": "sonido", "cry": "sonido", "scream": "sonido", "effort": "sonido"}
SQUIRE = ["Yes", "No", "Sorry", "Thanks", "Hello", "Laugh", "Welcome", "Help", "Confused", "Follow Me", "Attack", "No ammo",
          "Defend", "Reviving", "Revived", "Enemy", "Retreat", "Someone died", "Taunt", "Mock", "Cheers", "Agreement", "Bye", "Sit",
          "Whinging", "Friendly", "Scream", "Effort", "Battlecry"]


def chips(names, selected=None):
    out = ""
    for n in names:
        k = f' <span class="k">· {SOUND[n]}</span>' if n in SOUND else ""
        out += f'<span class="cchip{" sel" if n == selected else ""}">{n}{k}<span style="color:{MUTED};margin-left:2px">×</span></span>'
    return f'<div class="chips">{out}</div>'


def template_list():
    return f"""<div class="panel" style="display:flex;flex-direction:column;gap:6px;padding:16px 14px">
<h3 style="margin:0 0 8px 4px">Plantillas</h3>
<div class="tpl on"><div class="t">Game communication</div><div class="row" style="gap:6px"><span class="tag builtin">De serie</span></div><div class="s">18 categorías · sin proyectos</div></div>
<div class="tpl"><div class="t">Squire Boy</div><div class="row" style="gap:6px"><span class="tag builtin">De serie</span></div><div class="s">29 categorías · sin proyectos</div></div>
<div style="margin-top:auto" class="small muted">Las de serie vienen con Clipper: se editan, pero no se renombran ni se eliminan.</div></div>"""


def editor():
    ex = "".join(f'<div class="row" style="gap:8px;margin-bottom:8px"><span style="color:{ACCENT};font-size:18px">“</span>'
                 f'<div class="field" style="flex:1">{e}</div><span class="muted">×</span></div>'
                 for e in ["Sí, claro.", "Vale, de acuerdo.", "Afirmativo."])
    return f"""<div class="panel" style="padding:16px 20px;flex:1;min-height:0">
<div class="spread"><div><div class="eyebrow">CATEGORÍA</div><h3 style="margin-top:2px">yes</h3></div>
<div class="row"><span class="small muted">Se guarda al escribir</span>{btn("Quitar de la plantilla", "compact", "trash")}</div></div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:22px;margin-top:10px">
<div><div class="label">Nombre</div><div class="field">yes</div><div class="label" style="margin-top:12px">Tipo</div>
<div class="seg"><span class="on">Frase</span><span>Sonido especial</span><span>Frase o sonido</span></div></div>
<div><div class="spread"><div class="label">Ejemplos</div><span class="small" style="color:{ACCENT}">+ Añadir ejemplo</span></div>{ex}</div></div></div>"""


def categories_body(*, strip=False, project_button=False):
    header_buttons = btn("Nueva plantilla", "primary", "plus", "#0A0A08")
    tpl_buttons = btn("Duplicar", "compact", "copy") + '<span class="btn compact icon">' + ic("dots") + '</span>'
    if project_button:
        tpl_buttons = btn("Crear proyecto con esta plantilla", "compact accent-outline", "plus") + tpl_buttons
    top = ""
    if strip:
        top = f"""<div class="panel raised" style="margin-top:16px;padding:14px 18px;border-color:#2b5a8a;display:flex;align-items:center;gap:14px">
{ic("info", ACCENT, 20)}<div class="grow"><b style="font-weight:600">Empieza por aquí.</b> <span class="secondary">Cada proyecto parte de una plantilla: revisa
o ajusta la que vayas a usar. Después crea tu primer proyecto con ella.</span></div>{btn("Crear el primer proyecto", "primary", "arrow", "#0A0A08")}</div>"""
    return f"""<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">GESTIÓN GLOBAL</div><h1>Categorías y plantillas</h1>
<p class="subtitle">Define una vez qué buscar y úsalo en todos tus proyectos.</p></div><div class="row" style="margin-top:20px">{header_buttons}</div></div>
{top}
<div style="display:grid;grid-template-columns:270px 1fr;gap:16px;margin-top:18px;flex:1;min-height:0">
{template_list()}
<div style="display:flex;flex-direction:column;gap:14px;min-height:0">
<div class="panel" style="padding:16px 20px"><div class="spread"><div><h2>Game communication</h2>
<div class="small secondary" style="margin-top:4px">Viene con Clipper · Ningún proyecto la usa</div></div><div class="row" style="gap:8px">{tpl_buttons}</div></div>
<div class="row" style="margin:14px 0 12px;gap:10px"><div class="field" style="flex:1;color:{MUTED}">{ic("search", MUTED)} Buscar categoría…</div>
<span class="small secondary">18 categorías</span>{btn("Añadir categoría", "compact", "plus")}</div>{chips(GAME, "yes")}</div>
{editor()}</div></div>"""


# ================================================================= 131 · Categories after the first start
page("131-categorias-A-franja", categories_body(strip=True), active="categories", models_pct="34 %",
     tip="La franja desaparece en cuanto existe el primer proyecto.", status="CrossVoice Clipper · Gestión global")
page("131-categorias-B-boton", categories_body(project_button=True), active="categories", models_pct="34 %",
     tip="«Crear proyecto con esta plantilla» abre Proyectos con la plantilla ya elegida.", status="CrossVoice Clipper · Gestión global")
page("131-categorias-C-sin-cambios", categories_body(), active="categories", models_pct="34 %",
     tip="Las de serie se pueden editar; tus cambios llegan a todos los proyectos que las usan.", status="CrossVoice Clipper · Gestión global")


# ================================================================= 132 · the end of the first start
ROWS = [("chip", "Motor", "Python, PyTorch y CUDA", "2,9 GB", 100, "Instalado", "ok"),
        ("export", "Herramientas", "FFmpeg, yt-dlp y Deno", "160 MB", 100, "Instalado", "ok"),
        ("chip", "Transcripción", "faster-whisper large-v3", "3,1 GB", 41, "41 %", ""),
        ("chip", "Separación de voz", "MDX y Silero VAD", "220 MB", 0, "En cola", ""),
        ("chip", "Huella de voz", "ECAPA-TDNN", "90 MB", 0, "En cola", ""),
        ("chip", "Modelo de lenguaje", "Qwen 3.5 4B · recomendado", "2,7 GB", 0, "En cola", "")]


def download_rows():
    out = ""
    for icon, title, desc, size, pct, state, kind in ROWS:
        st = pill(state, kind) if kind else f'<span class="small secondary">{state}</span>'
        out += (f'<div style="display:grid;grid-template-columns:1fr 90px 200px 110px;gap:12px;align-items:center;padding:9px 0;'
                f'border-top:1px solid var(--border)"><div><div class="row">{ic(icon, ACCENT)}<b style="font-weight:600">{title}</b></div>'
                f'<div class="small secondary" style="margin-left:24px">{desc}</div></div><span style="font-size:13px">{size}</span>'
                f'<div class="bar {"ok" if pct == 100 else ""}"><i style="width:{pct}%"></i></div><div>{st}</div></div>')
    return out


def steps(n, of):
    return '<div class="progress-steps">' + "".join(f'<i class="{"on" if i < n else ""}"></i>' for i in range(of)) + '</div>'


def first_start_models(eyebrow, n, of, hint, info):
    return f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel" style="width:1000px;padding:26px 34px">
<div class="spread"><div class="eyebrow" style="color:{ACCENT}">{eyebrow}</div>{steps(n, of)}</div>
<h1 style="font-size:32px;margin:8px 0 6px">Descarga los modelos</h1>
<p class="subtitle">Clipper trabaja sin conexión: el motor y los modelos se descargan una vez, se comprueban y se guardan en tu equipo.</p>
<div class="spread" style="margin:18px 0 8px"><div class="row">{ic("gpu", OK, 22)}<span>NVIDIA GeForce RTX 5090 · <span style="color:{OK}">compatible</span></span></div>
<div class="row small secondary"><span style="margin-right:16px">9,2 GB en total</span>{ic("drive", SECONDARY, 14)}<span>C: · 812 GB libres</span></div></div>
<div style="display:grid;grid-template-columns:1fr 90px 200px 110px;gap:12px" class="small secondary"><span>Descarga</span><span>Tamaño</span><span>Progreso</span><span>Estado</span></div>
{download_rows()}
<div class="panel raised row" style="margin-top:14px;padding:12px 14px;gap:10px">{ic("info", ACCENT, 18)}<div class="small secondary">{info}</div></div>
<div class="spread" style="margin-top:20px"><span class="small muted">{hint}</span>
<div class="row">{btn("Atrás")}{btn("Continuar", "primary", "arrow", "#0A0A08")}</div></div></div></div>"""


INFO_A = ('No hace falta esperar: la descarga continúa mientras usas Clipper, y su progreso se ve en <b style="color:#F4F1EB;font-weight:600">'
          'Modelos</b>, en el menú lateral. Ahora empieza por las categorías: cada proyecto parte de una plantilla. Para extraer clips harán '
          'falta el motor y los cuatro modelos.')
page("132-primer-inicio-A-dos-pasos",
     first_start_models("PRIMER INICIO · PASO 2 DE 2", 2, 2, "Siguiente: las categorías y sus plantillas", INFO_A),
     active="", dim=True, tip="«Continuar» abre Categorías; el primer proyecto se crea después.", status="CrossVoice Clipper · Primer inicio")


def tcard(name, count, groups, names, on):
    mini = "".join(f"<span>{n}</span>" for n in names[:12]) + f"<span>+{len(names) - 12}</span>"
    return (f'<div class="tcard{" on" if on else ""}" style="flex:1"><span class="dot"></span><div class="grow"><div class="spread">'
            f'<b style="font-weight:600;font-size:15px">{name}</b><span class="tag builtin">{ic("lock", SECONDARY, 11)}De serie</span></div>'
            f'<div class="small secondary" style="margin-top:2px">{count} categorías · {groups}</div><div class="mini-chips">{mini}</div></div></div>')


STEP3 = f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel" style="width:1000px;padding:26px 34px">
<div class="spread"><div class="eyebrow" style="color:{ACCENT}">PRIMER INICIO · PASO 3 DE 3</div>{steps(3, 3)}</div>
<h1 style="font-size:32px;margin:8px 0 6px">Qué buscar</h1>
<p class="subtitle">Cada proyecto parte de una plantilla de categorías: qué frases y sonidos busca Clipper en tus fuentes. Elige con cuál empezar;
podrás ajustarla, crear las tuyas y cambiar la de cada proyecto.</p>
<div style="display:flex;gap:14px;margin-top:20px">
{tcard("Game communication", 18, "llamadas cortas de juego, risas, gritos y esfuerzo", GAME, True)}
{tcard("Squire Boy", 29, "los comandos del Profile Squire Boy de CrossVoice Overlay", SQUIRE, False)}</div>
<div class="panel raised row" style="margin-top:16px;padding:12px 14px;gap:10px">{ic("info", ACCENT, 18)}<div class="small secondary">
«Continuar» abre <b style="color:#F4F1EB;font-weight:600">Categorías</b> con esta plantilla. La descarga de los modelos sigue mientras tanto.</div></div>
<div class="spread" style="margin-top:22px"><span class="small muted">Siguiente: Categorías, y después tu primer proyecto</span>
<div class="row">{btn("Atrás")}{btn("Continuar", "primary", "arrow", "#0A0A08")}</div></div></div></div>"""
page("132-primer-inicio-B-tercer-paso", STEP3, active="", dim=True,
     tip="Los pasos 1 y 2 pasan a decir «paso N de 3».", status="CrossVoice Clipper · Primer inicio")


# ================================================================= 133 · the empty Projects page
def projects_body(*, text, label_extra="", select="Game communication", under="", library_note=True):
    return f"""<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">TU BIBLIOTECA</div><h1>Proyectos</h1>
<p class="subtitle">Convierte vídeos y audios en clips listos para tu soundboard.</p></div><div class="row" style="margin-top:20px"></div></div>
<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0;margin-top:26px">
<div class="panel" style="padding:6px 8px;display:flex;flex-direction:column"><table><tr><th>Proyecto</th><th>Plantilla</th><th>Fuentes</th><th>Clips</th><th>Estado</th><th>Actividad</th></tr></table>
<div style="flex:1;display:flex;align-items:center;justify-content:center"><div style="width:640px;display:flex;flex-direction:column;gap:12px">
<h2 style="font-size:24px">Todavía no hay proyectos</h2><p class="subtitle">{text}</p>
<div style="display:grid;grid-template-columns:1fr 1.25fr auto;gap:10px;margin-top:6px;align-items:end">
<div><div class="label">Nombre</div><div class="field focus">Mandalorian<span class="caret"></span></div></div>
<div><div class="spread"><div class="label">Plantilla</div>{label_extra}</div><div class="field select" style="white-space:nowrap">{select}</div></div>{btn("Crear proyecto", "primary", "plus", "#0A0A08")}</div>
<div class="small muted">Intro para crear · el nombre y las categorías activas se pueden cambiar después</div>{under}</div></div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px"><h3>Tu biblioteca</h3>
<div class="panel raised tight"><div class="row" style="gap:8px;align-items:flex-start">{ic("folder", ACCENT)}<span>Documentos\\CrossVoice Clipper\\Biblioteca</span></div></div>
<div class="kv"><span class="k">Proyectos</span><span>0</span><span class="k">Espacio usado</span><span>0 KB</span><span class="k">Disco C:</span><span>812 GB libres</span></div>
<div class="divider" style="margin:2px 0"></div><div class="row">{btn("Abrir en el Explorador", "", "external")}</div>
{'<div style="margin-top:auto" class="small muted">Las plantillas se gestionan en Categorías.</div>' if library_note else ''}</div></div>"""


TEXT_NEW = "Cada proyecto parte de una plantilla de Categorías. Escribe un nombre y elige la plantilla; después podrás añadirle fuentes."
LINK = f'<span class="small" style="color:{ACCENT}">{{}}</span>'
page("133-sin-proyectos-A-linea",
     projects_body(text=TEXT_NEW, library_note=False,
                   under=f'<div class="row small" style="gap:6px;margin-top:4px;color:{ACCENT}">{ic("tag", ACCENT, 14)}Ver las plantillas en Categorías</div>'),
     active="projects", tip="El enlace abre Categorías con la plantilla elegida.", status="CrossVoice Clipper · Sin proyectos")
page("133-sin-proyectos-B-junto-a-la-plantilla",
     projects_body(text=TEXT_NEW, library_note=False, label_extra=LINK.format("Ver en Categorías"),
                   select='Game communication <span class="muted" style="margin-left:6px">· 18</span>'),
     active="projects", tip="La lista muestra cuántas categorías tiene cada plantilla.", status="CrossVoice Clipper · Sin proyectos")
page("133-sin-proyectos-C-como-ahora",
     projects_body(text="Escribe un nombre y elige qué categorías buscar. Después podrás añadirle fuentes."),
     active="projects", tip="Sin proyectos hay una sola forma de crear el primero, con su plantilla.", status="CrossVoice Clipper · Sin proyectos")

print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
