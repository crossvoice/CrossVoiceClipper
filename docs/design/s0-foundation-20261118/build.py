"""Generate the S0 (Foundation) mockups as HTML (rendered to PNG by render.ps1).

Screens that slice S0 needs and the SD mockups did not cover. Numbering continues SD's
01-10. Pages share docs/design/visual-system/clipper.css plus this folder's s0.css.
Interface copy is Spanish (my language); the data is illustrative.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../s0.css"]

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "report": '<circle cx="12" cy="12" r="9"/><path d="M12 7v6M12 16.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "file": '<path d="M7 3h7l5 5v13H7z"/><path d="M14 3v5h5"/>',
    "link": '<path d="M10 14a4 4 0 0 0 6 0l3-3a4 4 0 0 0-6-6l-1 1"/><path d="M14 10a4 4 0 0 0-6 0l-3 3a4 4 0 0 0 6 6l1-1"/>',
    "voice": '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-3.5-3.5"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.5 3 14.5 0 18M12 3c-3 3.5-3 14.5 0 18"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8"/><path d="M16 16.5h.5"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "review": '<path d="M4 6h16M4 12h10M4 18h7"/><path d="M15 17l2 2 4-4"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="none" '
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


GLOBAL_NAV = [
    ("projects", "grid", "Proyectos"),
    ("categories", "tag", "Categorías"),
    ("models", "chip", "Modelos"),
    ("exports", "export", "Exportación"),
    ("settings", "sliders", "Ajustes"),
]


def sidebar(active="projects", dim=False):
    items = "".join(
        f'<a class="{"on" if key == active else ""}">{ic(i)}{label}</a>' for key, i, label in GLOBAL_NAV)
    return (f'<aside class="sidebar">{brand()}<nav class="nav {"dim" if dim else ""}">{items}</nav>'
            f'<div class="bottom"><nav class="nav {"dim" if dim else ""}"><a class="{"on" if active == "reports" else ""}">{ic("report")}Informes</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def page(name, body, *, side=None, tip="", status="CrossVoice Clipper · 3 proyectos", overlay=""):
    side = side if side is not None else sidebar()
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper</span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{side}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:#69DA9B;margin-right:6px">{ic("bulb", "#69DA9B", 13)}</span>{tip}<span class="right">{status}</span></div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None):
    i = ic(icon) if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def header(eyebrow, title, subtitle, actions=""):
    return (f'<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1>'
            f'<p class="subtitle">{subtitle}</p></div><div class="row" style="margin-top:20px">{actions}</div></div>')


LIBRARY = "Documentos\\CrossVoice Clipper\\Biblioteca"
LIBRARY_FULL = "C:\\Usuarios\\…\\Documentos\\CrossVoice Clipper\\Biblioteca"

# ================================================================= shared: projects page in S0
S0_PROJECTS = [
    ("MA", "c-blue", "Mandalorian", "Hace 5 min"),
    ("ET", "c-teal", "Escape from Tarkov", "Hace 20 min"),
    ("CF", "c-amber", "Collinfurze", "Ayer"),
]
HEAD = "<tr><th>Proyecto</th><th>Fuentes</th><th>Voces</th><th>Clips</th><th>Por revisar</th><th>Estado</th><th>Actividad</th></tr>"


def project_row(ini, cls, name, when, *, on=False, hover=False):
    tail = f'<span class="secondary">{when}</span>'
    if hover:
        tail = (f'<div class="spread"><span class="secondary">{when}</span><div class="row" style="gap:4px">'
                f'<span class="btn compact icon" title="Renombrar">{ic("pencil")}</span><span class="btn compact icon" title="Eliminar">{ic("trash", "#FF7772")}</span></div></div>')
    return (f'<tr class="{"on" if on else ""}"><td><div class="row"><div class="cover sm {cls}">{ini}</div>'
            f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">Proyecto vacío</div></div></div></td>'
            f'<td>0</td><td>0</td><td>0</td><td class="muted">—</td><td>{pill("Vacío")}</td><td style="width:190px">{tail}</td></tr>')


def project_rows(selected=0, skip=None, hover=None, first=""):
    out = first
    for i, (ini, cls, name, when) in enumerate(S0_PROJECTS):
        if name == skip:
            continue
        out += project_row(ini, cls, name, when, on=i == selected, hover=i == hover)
    return out


def side_detail(i=0):
    ini, cls, name, _ = S0_PROJECTS[i]
    return f"""<div class="panel" style="display:flex;flex-direction:column;gap:14px"><div class="row" style="gap:14px"><div class="cover md {cls}">{ini}</div>
<div><h3>{name}</h3><div class="small secondary">Proyecto vacío</div></div></div>
<div class="panel raised tight"><div class="label">Carpeta en la biblioteca</div><div class="row" style="gap:8px">{ic("folder", "#58A6FF")}<span>Biblioteca\\{name}</span></div></div>
<div class="kv"><span class="k">Creado</span><span>Hoy, 10:05</span><span class="k">Espacio usado</span><span>24 KB</span></div>
<div class="divider" style="margin:4px 0"></div><div class="row">{btn("Abrir proyecto", "accent-outline", "arrow")}{btn("Renombrar", icon="pencil")}</div>
<div style="margin-top:auto" class="spread"><span class="small muted">Doble clic en una fila para abrir.</span>{btn("Eliminar", "compact danger", "trash")}</div></div>"""


def projects_page(rows, *, side=None, banner="", search=True, count=3):
    side = side or side_detail()
    s = (f'<div class="field placeholder" style="width:260px">{ic("search")}<span style="margin-left:8px">Buscar un proyecto</span></div>'
         if search else "")
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.",
                  btn("Crear proyecto", "primary", "plus"))
    body += banner
    body += f"""<div class="spread" style="margin:22px 0 14px"><span class="small eyebrow">{count} proyectos</span>{s}</div>
<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0">
<div class="panel" style="padding:6px 8px;position:relative"><table>{HEAD}{rows}</table></div>{side}</div>"""
    return body


# ================================================================= 11 First start: language and library
def first_start_a():
    body = f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel" style="width:1000px;padding:30px 34px">
<div class="spread"><div class="eyebrow" style="color:#58A6FF">PRIMER INICIO · PASO 1 DE 3</div><div class="progress-steps"><i class="on"></i><i></i><i></i></div></div>
<h1 style="font-size:32px;margin:8px 0 6px">Te damos la bienvenida a CrossVoice Clipper</h1>
<p class="subtitle">Antes de empezar, elige el idioma y dónde se guardan tus proyectos. Puedes cambiar los dos más tarde en Ajustes.</p>
<div style="display:grid;grid-template-columns:300px 1fr;gap:20px 28px;margin-top:26px;align-items:start">
<div class="row" style="align-items:flex-start">{ic("globe", "#58A6FF", 22)}<div><h3>Idioma</h3><div class="small secondary" style="margin-top:4px">El de la interfaz y el de la traducción de los clips.</div></div></div>
<div><div class="field select" style="width:380px">Español</div><div class="small muted" style="margin-top:6px">Tomado de Windows. El cambio se aplica al momento.</div></div>
<div class="divider" style="grid-column:span 2;margin:4px 0"></div>
<div class="row" style="align-items:flex-start">{ic("folder", "#58A6FF", 22)}<div><h3>Carpeta de la biblioteca</h3><div class="small secondary" style="margin-top:4px">Cada proyecto tendrá aquí su propia subcarpeta.</div></div></div>
<div><div class="row"><div class="field grow">{LIBRARY_FULL}</div>{btn("Cambiar…", icon="folder")}</div>
<div class="row small" style="margin-top:10px;gap:18px"><span class="row" style="gap:6px">{ic("drive", "#B6B4BD", 14)}<span class="secondary">Disco C: · 812 GB libres</span></span>{pill("✓ Se puede escribir", "ok")}</div>
<div class="panel raised tight small secondary" style="margin-top:14px">Aquí van las fuentes descargadas, los clips maestros en WAV y su catálogo. Una temporada puede ocupar varios GB: si tienes otro disco con más espacio, elígelo ahora.</div></div></div>
<div class="spread" style="margin-top:26px"><span class="small muted">Después: descarga de modelos.</span>{btn("Continuar", "primary", "arrow")}</div></div></div>"""
    page("11-primer-inicio-A-un-paso", body, side=sidebar(None, dim=True),
         tip="El menú lateral se activa al terminar el primer inicio.", status="CrossVoice Clipper · Primer inicio")


def first_start_b():
    tile = lambda big, sub, on: (f'<div class="lang-tile {"on" if on else ""}"><div class="spread"><span class="big">{big}</span>'
                                 f'{pill("✓ Elegido", "ok") if on else ""}</div><div class="secondary">{sub}</div></div>')
    body = f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel" style="width:1000px;padding:30px 34px">
<div class="spread"><div class="eyebrow" style="color:#58A6FF">PRIMER INICIO · PASO 1 DE 3</div><div class="row small secondary" style="gap:14px"><span class="state-info">● Idioma</span><span>○ Biblioteca</span></div></div>
<h1 style="font-size:32px;margin:8px 0 0">Elige tu idioma</h1><div style="font-size:22px;color:#95939D;margin:2px 0 8px">Choose your language</div>
<div class="row" style="gap:18px;margin:22px 0 14px;align-items:stretch">
{tile("Español", "La interfaz en español. Los clips se traducen al español.", True)}
{tile("English", "English interface. Clips are translated into English.", False)}</div>
<div class="small muted">Tomado de Windows: español. Puedes cambiarlo más tarde en Ajustes.</div>
<div class="divider" style="margin:22px 0 18px"></div>
<div class="spread"><span class="small secondary">Siguiente: la carpeta de la biblioteca.</span>{btn("Continuar", "primary", "arrow")}</div></div></div>"""
    page("11-primer-inicio-B-idioma-primero", body, side=sidebar(None, dim=True),
         tip="El idioma elegido se aplica en cuanto pulsas una opción.", status="CrossVoice Clipper · Primer inicio")


# ================================================================= 12 Projects with no projects
def empty_a():
    steps = "".join(
        f'<div class="step-card"><span class="n">{n}</span><div class="row" style="gap:8px">{ic(i, "#58A6FF")}<b style="font-weight:600">{t}</b></div>'
        f'<div class="small secondary" style="margin-top:6px">{d}</div></div>'
        for n, i, t, d in [(1, "file", "Fuentes", "Añade vídeos, audios o enlaces de YouTube o Twitch."),
                           (2, "voice", "Voces", "Di quién habla escuchando unas muestras."),
                           (3, "review", "Revisión", "Escucha solo los clips dudosos."),
                           (4, "export", "Exportación", "Llévalos a Overlay o a otra aplicación.")])
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.",
                  btn("Crear proyecto", "primary", "plus"))
    body += f"""<div class="panel" style="flex:1;margin-top:26px;display:flex;align-items:center;justify-content:center">
<div style="width:880px;display:flex;flex-direction:column;align-items:center;text-align:center;gap:12px">
<div class="empty-ico">{ic("grid", "#58A6FF", 30)}</div><h2 style="font-size:28px;margin-top:6px">Crea tu primer proyecto</h2>
<p class="subtitle" style="max-width:640px">Un proyecto reúne las fuentes de una serie, un juego o un creador, y guarda sus clips en su propia carpeta de la biblioteca.</p>
<div class="row" style="gap:12px;margin:14px 0 8px;align-items:stretch;text-align:left;width:100%">{steps}</div>
<div style="margin-top:8px">{btn("Crear proyecto", "primary", "plus")}</div>
<div class="small muted" style="margin-top:6px">Biblioteca: {LIBRARY} · se cambia en Ajustes</div></div></div>"""
    page("12-sin-proyectos-A-guia", body, tip="Puedes crear tantos proyectos como quieras; cada uno tiene su carpeta.",
         status="CrossVoice Clipper · Sin proyectos")


def empty_b():
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.",
                  btn("Crear proyecto", "primary", "plus"))
    body += f"""<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0;margin-top:26px">
<div class="panel" style="padding:6px 8px;display:flex;flex-direction:column"><table>{HEAD}</table>
<div style="flex:1;display:flex;align-items:center;justify-content:center"><div style="width:560px;display:flex;flex-direction:column;gap:12px">
<h2 style="font-size:24px">Todavía no hay proyectos</h2><p class="subtitle">Escribe un nombre para crear el primero. Después podrás añadirle fuentes.</p>
<div class="row" style="margin-top:6px"><div class="field focus grow">Mandalorian<span class="caret"></span></div>{btn("Crear proyecto", "primary", "plus")}</div>
<div class="small muted">Intro para crear · el nombre se puede cambiar después</div></div></div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px"><h3>Tu biblioteca</h3>
<div class="panel raised tight"><div class="row" style="gap:8px;align-items:flex-start">{ic("folder", "#58A6FF")}<span>{LIBRARY}</span></div></div>
<div class="kv"><span class="k">Proyectos</span><span>0</span><span class="k">Espacio usado</span><span>0 KB</span><span class="k">Disco C:</span><span>812 GB libres</span></div>
<div class="bar"><i style="width:55%"></i></div><div class="small muted" style="margin-top:-8px">55 % del disco ocupado</div>
<div class="divider" style="margin:2px 0"></div><div class="row">{btn("Abrir en el Explorador", icon="external")}</div>
<div style="margin-top:auto" class="small muted">La carpeta se cambia en Ajustes.</div></div></div>"""
    page("12-sin-proyectos-B-minimo", body, tip="Cada proyecto se guarda en su propia subcarpeta de la biblioteca.",
         status="CrossVoice Clipper · Sin proyectos")


# ================================================================= 13 Create and rename
def create_a():
    two = project_rows(selected=0, skip="Collinfurze")
    body = projects_page(two, count=2)
    modal = f"""<div class="scrim"><div class="modal" style="width:600px"><div class="spread"><div><div class="eyebrow" style="color:#58A6FF">NUEVO PROYECTO</div>
<h2 style="font-size:26px;margin-top:6px">Crear proyecto</h2></div>{ic("x", size=20)}</div>
<div class="row" style="gap:18px;margin:22px 0 6px;align-items:flex-end"><div class="cover md c-amber">CF</div>
<div class="grow"><div class="label">Nombre</div><div class="field focus">Collinfurze<span class="caret"></span></div></div></div>
<div class="small muted" style="margin-left:82px">La portada se genera con las iniciales; podrás cambiar el nombre cuando quieras.</div>
<div class="panel raised tight" style="margin:18px 0 0"><div class="label">Se guardará en</div><div class="row" style="gap:8px">{ic("folder", "#58A6FF")}<span>{LIBRARY}\\<b style="font-weight:600">Collinfurze</b></span></div></div>
<div class="spread" style="margin-top:22px"><span class="small muted">Intro para crear · Esc para cancelar</span><div class="row">{btn("Cancelar")}{btn("Crear proyecto", "primary", "check")}</div></div></div></div>"""
    page("13-crear-A-dialogo", body, overlay=modal, tip="El mismo diálogo sirve para renombrar: F2 sobre un proyecto.",
         status="CrossVoice Clipper · 2 proyectos")


def create_b():
    new_row = f"""<tr class="on"><td colspan="7"><div class="row" style="align-items:flex-start;gap:12px"><div class="cover sm c-blue" style="opacity:.55">MA</div>
<div style="width:520px"><div class="field invalid">Mandalorian<span class="caret"></span></div>
<div class="small state-err" style="margin-top:6px">Ya hay un proyecto con este nombre. Elige otro, por ejemplo «Mandalorian 2».</div></div>
<span class="btn compact icon" style="margin-top:4px;opacity:.5">{ic("check")}</span><span class="btn compact icon" style="margin-top:4px">{ic("x")}</span>
<span class="small muted" style="margin:12px 0 0 8px">Intro para crear · Esc para cancelar</span></div></td></tr>"""
    rows = project_rows(selected=None, hover=2, first=new_row)
    side = f"""<div class="panel" style="display:flex;flex-direction:column;gap:14px"><div class="row" style="gap:14px"><div class="cover md c-blue" style="opacity:.55">MA</div>
<div><h3>Nuevo proyecto</h3><div class="small secondary">Escribe el nombre en la lista</div></div></div>
<div class="panel raised tight small secondary">Crear y renombrar se hacen en la propia fila: «Crear proyecto» añade una fila nueva, y F2 o el lápiz renombran la seleccionada.</div>
<div class="kv"><span class="k">Se guardará en</span><span class="state-err">Elige un nombre que no exista</span></div></div>"""
    body = projects_page(rows, side=side)
    page("13-crear-B-en-la-lista", body, tip="Pasa el ratón por una fila para ver Renombrar y Eliminar.")


# ================================================================= 14 Delete
def delete_a():
    body = projects_page(project_rows(selected=2), side=side_detail(2))
    dialog = f"""<div class="scrim light"><div class="secwin" style="width:540px"><div class="cap"><span>Eliminar proyecto</span><span>×</span></div><div class="body">
<div class="row" style="align-items:flex-start;gap:14px"><span style="margin-top:2px">{ic("trash", "#FF7772", 22)}</span><div>
<div style="font-weight:600;font-size:16px">¿Eliminar el proyecto «Collinfurze»?</div>
<div style="margin:8px 0 14px;color:#F4F1EB">Su carpeta se moverá a la Papelera de reciclaje de Windows con todo lo que contiene. Podrás recuperarla desde allí mientras no la vacíes.</div>
<div class="panel raised tight"><div class="row" style="gap:8px">{ic("folder", "#B6B4BD")}<span>Biblioteca\\Collinfurze</span><span class="grow"></span><span class="small secondary">24 KB · 0 fuentes · 0 clips</span></div></div>
<div class="small muted" style="margin-top:10px">Los archivos que exportaste fuera de la biblioteca no se tocan.</div></div></div>
<div class="row" style="justify-content:flex-end;margin-top:20px">{btn("Cancelar", "focus")}{btn("Mover a la Papelera", "danger-fill", "trash")}</div></div></div></div>"""
    page("14-eliminar-A-confirmacion", body, overlay=dialog, tip="Cancelar es el botón por defecto: Intro no elimina nada.")


def delete_b():
    rows = project_rows(selected=0, skip="Collinfurze")
    body = projects_page(rows, count=2)
    toast = f"""<div class="toast"><span>{ic("trash", "#B6B4BD")}</span><div><div style="font-weight:600">Se eliminó «Collinfurze»</div>
<div class="small secondary">Su carpeta está en la Papelera de reciclaje.</div></div>{btn("Deshacer", "compact accent-outline", "refresh")}<span class="muted">{ic("x")}</span>
<i class="timer" style="width:62%"></i></div>"""
    page("14-eliminar-B-deshacer", body, overlay=toast, tip="Sin pregunta previa: tienes 10 segundos para deshacer, y después la Papelera.",
         status="CrossVoice Clipper · 2 proyectos")


# ================================================================= 15 Settings
def about_rows():
    return '<div class="kv"><span class="k">Versión</span><span>0.1 · candidato local</span><span class="k">Licencias</span><span class="state-info">Ver licencias de terceros</span></div>'


def settings_a(name="15-ajustes-A-tarjetas", overlay="", tip="Los ajustes valen para todos los proyectos."):
    body = header("GESTIÓN GLOBAL", "Ajustes", "Preferencias que comparten todos tus proyectos.")
    body += f"""<div style="display:grid;grid-template-columns:1fr 1fr;gap:18px;margin-top:24px;align-items:start">
<div class="panel" style="display:flex;flex-direction:column;gap:12px"><div class="row">{ic("globe", "#58A6FF", 20)}<h2>Idioma</h2></div>
<div class="field select">Español</div><div class="small secondary">El de la interfaz y el de la traducción de los clips. El cambio se aplica al momento.</div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:12px;grid-row:span 2"><div class="row">{ic("folder", "#58A6FF", 20)}<h2>Biblioteca</h2></div>
<div><div class="label">Carpeta</div><div class="field readonly">{LIBRARY_FULL}</div></div>
<div class="kv" style="margin-top:4px"><span class="k">Proyectos</span><span>3</span><span class="k">Espacio usado</span><span>72 KB</span><span class="k">Disco C:</span><span>812 GB libres</span></div>
<div class="small secondary">Cada proyecto se guarda en su propia subcarpeta: fuentes descargadas, clips maestros en WAV y su catálogo.</div>
<div class="row" style="margin-top:4px">{btn("Abrir en el Explorador", icon="external")}{btn("Cambiar carpeta…", icon="folder")}</div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:12px"><div class="row">{ic("report", "#58A6FF", 20)}<h2>Diagnóstico</h2></div>
<div class="small secondary">Si algo falla, Clipper lo anota con sus detalles técnicos. Todo se queda en tu equipo.</div>
<div class="row">{btn("Ver diagnóstico", icon="arrow")}<span class="small state-warn">● 2 errores hoy</span></div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:12px"><div class="row">{ic("info", "#58A6FF", 20)}<h2>Acerca de</h2></div>{about_rows()}</div></div>"""
    page(name, body, side=sidebar("settings"), overlay=overlay, tip=tip, status="CrossVoice Clipper · Gestión global")


def settings_b():
    def row(icon, title, desc, control):
        return (f'<div class="setting-row"><span>{ic(icon, "#58A6FF", 20)}</span><div><div style="font-weight:600">{title}</div>'
                f'<div class="small secondary" style="margin-top:3px">{desc}</div></div><div class="row">{control}</div></div>')

    def group(title, rows):
        return f'<div class="small muted" style="margin:18px 0 8px 2px;letter-spacing:.06em;font-weight:600">{title}</div><div class="panel" style="padding:0">{rows}</div>'

    body = header("GESTIÓN GLOBAL", "Ajustes", "Preferencias que comparten todos tus proyectos.")
    body += f"""<div style="width:980px;margin-top:6px">
{group("GENERAL", row("globe", "Idioma", "El de la interfaz y el de la traducción de los clips.", '<div class="field select" style="width:240px">Español</div>'))}
{group("BIBLIOTECA", row("folder", "Carpeta de la biblioteca", LIBRARY_FULL, btn("Cambiar…", icon="folder"))
       + row("drive", "Espacio", "3 proyectos · 72 KB usados · disco C: con 812 GB libres", btn("Abrir en el Explorador", icon="external")))}
{group("AYUDA", row("report", "Diagnóstico", 'Lo que ha fallado, con sus detalles técnicos. Se queda en tu equipo. <span class="state-warn">● 2 errores hoy</span>', btn("Ver diagnóstico", icon="arrow"))
       + row("info", "Versión", "CrossVoice Clipper 0.1 · candidato local", '<span class="small state-info">Licencias de terceros</span>'))}</div>"""
    page("15-ajustes-B-lista", body, side=sidebar("settings"), tip="Los ajustes valen para todos los proyectos.",
         status="CrossVoice Clipper · Gestión global")


def settings_c():
    modal = f"""<div class="scrim"><div class="modal" style="width:720px"><div class="spread"><div><div class="eyebrow" style="color:#58A6FF">BIBLIOTECA</div>
<h2 style="font-size:26px;margin-top:6px">Cambiar la carpeta de la biblioteca</h2></div>{ic("x", size=20)}</div>
<div style="margin-top:18px"><div class="label">Nueva carpeta</div><div class="row"><div class="field grow">D:\\CrossVoice Clipper\\Biblioteca</div>{btn("Elegir…", icon="folder")}</div>
<div class="row small" style="margin-top:8px;gap:14px">{pill("✓ Se puede escribir", "ok")}<span class="secondary">Disco D: · 1,6 TB libres · carpeta vacía</span></div></div>
<div class="label" style="margin-top:18px">¿Qué hacemos con tus 3 proyectos?</div>
<div style="display:flex;flex-direction:column;gap:10px">
<div class="radio on"><span class="dot"></span><div><div style="font-weight:600">Moverlos a la nueva carpeta</div><div class="small secondary" style="margin-top:3px">Se copian, se comprueban y solo entonces se quitan de la carpeta actual. 72 KB.</div></div></div>
<div class="radio"><span class="dot"></span><div><div style="font-weight:600">Dejarlos donde están y usar la nueva carpeta tal cual</div><div class="small secondary" style="margin-top:3px">Verás los proyectos que ya tenga esa carpeta. Los actuales siguen en {LIBRARY} y puedes volver a ella cuando quieras.</div></div></div></div>
<div class="spread" style="margin-top:22px"><span class="small muted">No se puede cambiar mientras un proyecto esté extrayendo.</span><div class="row">{btn("Cancelar")}{btn("Mover y cambiar", "primary", "arrow")}</div></div></div></div>"""
    settings_a("15-ajustes-C-cambiar-carpeta", overlay=modal, tip="Mover la biblioteca no reprocesa nada: las rutas son relativas a la carpeta.")


# ================================================================= 16 Errors and diagnostics
EVENTS = [
    ("10:42", "err", "No se encuentra la carpeta de la biblioteca", "library.root_unavailable"),
    ("10:41", "info", "Se inició el motor de Clipper", "host.started"),
    ("10:31", "warn", "El motor se cerró de forma inesperada y se reinició", "host.restarted"),
    ("10:12", "err", "No se pudo renombrar «Mandalorian»", "project.rename_blocked"),
    ("10:05", "info", "Proyecto creado: Collinfurze", "project.created"),
    ("10:00", "info", "Biblioteca abierta con 3 proyectos", "library.opened"),
]
LEVEL = {"err": ("alert", "#FF7772"), "warn": ("alert", "#E7BF70"), "info": ("info", "#95939D")}


def event_rows(selected, compact=False):
    out = ""
    for i, (t, lvl, msg, code) in enumerate(EVENTS):
        name, color = LEVEL[lvl]
        if compact:
            out += (f'<div class="item {"on" if i == selected else ""}" style="display:grid;grid-template-columns:40px 20px 1fr auto;gap:8px;align-items:center;padding:6px 10px">'
                    f'<span class="small secondary">{t}</span><span style="display:flex">{ic(name, color)}</span>'
                    f'<span style="font-size:13px;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">{msg}</span><span class="mono muted">{code}</span></div>')
            continue
        out += (f'<div class="item {"on" if i == selected else ""}" style="display:grid;grid-template-columns:44px 20px 1fr;gap:8px;align-items:start">'
                f'<span class="small secondary" style="margin-top:2px">{t}</span><span style="margin-top:2px">{ic(name, color)}</span>'
                f'<div><div class="t" style="font-size:13px">{msg}</div><div class="mono muted" style="margin-top:2px">{code}</div></div></div>')
    return out


def diagnostics_a():
    banner = f"""<div class="banner err" style="margin-top:20px"><span style="margin-top:1px">{ic("alert", "#FF7772", 22)}</span><div class="grow">
<div class="t">No se encuentra la carpeta de la biblioteca</div><div class="s">D:\\CrossVoice Clipper\\Biblioteca no está disponible. Si está en un disco externo, conéctalo y pulsa Reintentar.</div>
<div class="row" style="margin-top:12px">{btn("Reintentar", "compact", "refresh")}{btn("Elegir otra carpeta…", "compact", "folder")}<span class="small state-info" style="margin-left:6px">Ver en el diagnóstico</span></div></div></div>"""
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.",
                  '<span class="btn primary" style="opacity:.45">' + ic("plus") + 'Crear proyecto</span>')
    body += banner
    body += f"""<div class="panel" style="flex:1;margin-top:18px;display:flex;flex-direction:column;justify-content:center;padding:6px 60px;gap:8px">
<h2>Tus proyectos están a salvo</h2><div class="secondary" style="max-width:520px">Aparecerán aquí cuando la carpeta vuelva a estar disponible. Clipper no ha cambiado nada en ella.</div></div>"""
    details = """Código       library.root_unavailable
Hora         18/11/2026 10:42:07
Componente   Host · almacenamiento
Ruta         D:\\CrossVoice Clipper\\Biblioteca
Detalle      DirectoryNotFoundException"""
    win = f"""<div class="secwin" style="position:absolute;right:40px;top:322px;width:680px;height:530px;display:flex;flex-direction:column">
<div class="cap"><span>Diagnóstico · CrossVoice Clipper</span><span>×</span></div><div class="body" style="padding:14px 18px;display:flex;flex-direction:column;gap:10px;min-height:0;flex:1">
<div class="row"><span class="chip on">Todo (6)</span><span class="chip">Errores (2)</span><span class="chip">Avisos (1)</span></div>
<div class="list" style="gap:2px">{event_rows(0, compact=True)}</div>
<div class="label" style="margin:2px 0 0">Detalles técnicos</div><div class="code">{details}</div>
<div class="spread" style="margin-top:auto"><span class="small muted">Solo en tu equipo · 7 días</span><div class="row">{btn("Abrir carpeta de registros", "compact", "folder")}{btn("Copiar detalles", "compact", "copy")}</div></div></div></div>"""
    page("16-errores-A-aviso-y-ventana", body, overlay=win,
         tip="Un aviso rojo en la página indica un problema que impide seguir; la ventana de diagnóstico guarda el detalle.",
         status="CrossVoice Clipper · Biblioteca no disponible")


def diagnostics_b():
    details = """Código       project.rename_blocked
Hora         18/11/2026 10:12:31
Componente   Host · almacenamiento
Carpeta      Biblioteca\\Mandalorian
Detalle      IOException: The process cannot access the file
             because it is being used by another process.
Sesión       host 4f2c · desktop 91ab"""
    body = header("AYUDA", "Informes", "Lo que ha pasado en Clipper. Se guarda solo en tu equipo.",
                  btn("Abrir carpeta de registros", icon="folder"))
    body += f"""<div style="display:grid;grid-template-columns:520px 1fr;gap:18px;flex:1;min-height:0;margin-top:22px">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0"><div class="spread"><h3>Diagnóstico</h3><span class="small secondary">Hoy</span></div>
<div class="row"><span class="chip on">Todo (6)</span><span class="chip">Errores (2)</span><span class="chip">Avisos (1)</span></div>
<div class="list" style="gap:2px">{event_rows(3)}</div>
<div style="margin-top:auto" class="small muted">Se guardan los últimos 7 días.</div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px;min-height:0"><div class="spread"><div class="row">{pill("● Error", "err")}<span class="small secondary">Hoy, 10:12</span></div>{btn("Copiar detalles", "compact", "copy")}</div>
<h2 style="font-size:24px">No se pudo renombrar «Mandalorian»</h2>
<div><div class="label">Qué ha pasado</div><div>Otro programa tiene abierto un archivo de la carpeta del proyecto, y Windows no deja cambiarle el nombre. El proyecto conserva su nombre anterior.</div></div>
<div><div class="label">Qué puedes hacer</div><div>Cierra los archivos de esa carpeta (por ejemplo, un vídeo abierto en un reproductor) y vuelve a intentarlo.</div>
<div class="row" style="margin-top:10px">{btn("Abrir la carpeta", "compact", "external")}{btn("Volver a intentarlo", "compact accent-outline", "refresh")}</div></div>
<div><div class="label">Detalles técnicos</div><div class="code">{details}</div></div></div></div>"""
    page("16-errores-B-pagina-informes", body, side=sidebar("reports"),
         tip="Copiar detalles copia el texto técnico para enviarlo a quien te ayude; Clipper no lo envía solo.",
         status="CrossVoice Clipper · Informes")


# ================================================================= 17 Empty project opened
def project_banner(menu=False):
    m = ""
    if menu:
        m = f"""<div class="menu" style="right:50px;top:146px"><div class="mi hover">{ic("pencil")}Renombrar<span class="k kbd">F2</span></div>
<div class="mi">{ic("external")}Abrir carpeta en el Explorador</div><div class="sep"></div><div class="mi danger">{ic("trash", "#FF7772")}Eliminar proyecto…</div></div>"""
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue">MA</div><div><h2 style="font-size:26px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 8px">Creado hoy · Biblioteca\\Mandalorian · 24 KB</div>{pill("Vacío")}</div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon {"accent-outline" if menu else ""}">{ic("dots")}</span></div></div></div>{m}"""


def empty_project_panel(extra=""):
    return f"""<div style="display:grid;grid-template-columns:1fr 380px;gap:18px;flex:1;min-height:0">
<div class="panel" style="display:flex;align-items:center;justify-content:center"><div style="width:620px;display:flex;flex-direction:column;align-items:center;text-align:center;gap:12px">
<div class="empty-ico">{ic("folder", "#58A6FF", 30)}</div><h2 style="font-size:26px;margin-top:6px">Este proyecto todavía está vacío</h2>
<p class="subtitle">Cuando tenga fuentes, aquí verás su siguiente paso, sus voces y sus clips.</p>{extra}</div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px"><h3>Detalles</h3>
<div class="panel raised tight"><div class="label">Carpeta en la biblioteca</div><div class="row" style="gap:8px">{ic("folder", "#58A6FF")}<span>Biblioteca\\Mandalorian</span></div></div>
<div class="kv"><span class="k">Creado</span><span>Hoy, 10:05</span><span class="k">Abierto</span><span>Hoy, 10:44</span><span class="k">Espacio usado</span><span>24 KB</span></div>
<div class="divider" style="margin:2px 0"></div><div class="row">{btn("Abrir en el Explorador", icon="external")}</div></div></div>"""


def project_a():
    body = project_banner(menu=True)
    body += '<div class="tabs" style="margin:16px 0 18px"><div class="tab on">Resumen</div></div>'
    body += empty_project_panel()
    page("17-proyecto-vacio-A-solo-lo-disponible", body, tip="Cada versión de Clipper añade las pestañas que ya funcionan.",
         status="CrossVoice Clipper · Mandalorian")


def project_b():
    tabs = '<div class="tab on">Resumen</div>' + "".join(f'<div class="tab disabled">{t}</div>' for t in ["Fuentes", "Voces", "Extracción", "Revisión", "Biblioteca"])
    body = project_banner()
    body += f'<div style="position:relative"><div class="tabs" style="margin:16px 0 18px">{tabs}</div>'
    body += '<div class="tooltip" style="left:108px;top:58px">Llega en una próxima versión de Clipper</div></div>'
    body += empty_project_panel('<div class="small muted" style="margin-top:4px">Las pestañas en gris se activan en próximas versiones.</div>')
    page("17-proyecto-vacio-B-todo-visible", body, tip="Las pestañas siguen el orden de trabajo, aunque aún no estén activas.",
         status="CrossVoice Clipper · Mandalorian")


for build in (first_start_a, first_start_b, empty_a, empty_b, create_a, create_b, delete_a, delete_b,
              settings_a, settings_b, settings_c, diagnostics_a, diagnostics_b, project_a, project_b):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
