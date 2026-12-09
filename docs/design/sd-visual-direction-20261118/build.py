"""Generate the SD visual-direction mockups as HTML (rendered to PNG by render.ps1).

Each screen has alternatives A/B. All pages share docs/design/visual-system/clipper.css.
Interface copy is Spanish (my language); the data is illustrative.
"""

import random
from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = "../../visual-system/clipper.css"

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
    "play": '<path d="M7 5v14l12-7z"/>',
    "pause": '<path d="M8 5v14M16 5v14"/>',
    "stop": '<rect x="6" y="6" width="12" height="12" rx="1"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "scissors": '<circle cx="6" cy="7" r="3"/><circle cx="6" cy="17" r="3"/><path d="M8.5 8.5L20 19M8.5 15.5L20 5"/>',
    "join": '<path d="M4 12h6M14 12h6M10 8l4 4-4 4"/>',
    "undo": '<path d="M9 14L4 9l5-5"/><path d="M4 9h11a5 5 0 0 1 0 10h-3"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-3.5-3.5"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "download": '<path d="M12 3v12M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "gpu": '<rect x="3" y="7" width="18" height="10" rx="2"/><circle cx="9" cy="12" r="2.5"/><circle cx="16" cy="12" r="2.5"/>',
    "layers": '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
    "sparkle": '<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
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


def sidebar(active="projects"):
    items = "".join(
        f'<a class="{"on" if key == active else ""}">{ic(i)}{label}</a>' for key, i, label in GLOBAL_NAV)
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a>{ic("report")}Informes</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


STEP_ICON = {"ok": ("check", "#69DA9B"), "warn": ("clock", "#E7BF70"), "info": ("sparkle", "#58A6FF"), "todo": ("arrow", "#95939D")}


def project_sidebar(active, steps):
    rows = ""
    for key, label, status, kind in steps:
        name, color = STEP_ICON[kind]
        rows += (f'<a class="{"on" if key == active else ""}" style="align-items:flex-start">'
                 f'<span style="margin-top:2px">{ic(name, color)}</span><span><div>{label}</div>'
                 f'<div class="small" style="color:{color};margin-top:2px">{status}</div></span></a>')
    globals_ = "".join(f'<a>{ic(i)}{label}</a>' for key, i, label in GLOBAL_NAV if key != "projects")
    return (f'<aside class="sidebar">{brand()}<div class="back" style="margin:0 0 14px 6px">← Proyectos</div>'
            '<div class="row" style="margin:0 0 14px 6px"><div class="cover sm c-blue">MA</div>'
            '<div><div style="font-weight:600">Mandalorian</div><div class="small secondary">Squire Boy · v1</div></div></div>'
            f'<nav class="nav">{rows}</nav><div class="nav"><div class="group">APLICACIÓN</div>{globals_}</div>'
            f'<div class="bottom"><nav class="nav"><a>{ic("report")}Informes</a></nav></div></aside>')


def page(name, body, *, side=None, tip="Pulsa en una fila para escucharla; la tecla Espacio repite la última escucha.",
         status="CrossVoice Clipper · Ningún proyecto en extracción", overlay=""):
    side = side or sidebar()
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title><link rel="stylesheet" href="{CSS}"></head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper</span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{side}<main class="content">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:#69DA9B;margin-right:6px">{ic("bulb", "#69DA9B", 13)}</span>{tip}<span class="right">{status}</span></div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None):
    i = ic(icon) if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def wave(width, height, seed, sel=None, ctx=None, color="#58A6FF", handles=True, ticks=None, cut=None):
    rnd = random.Random(seed)
    bars, n = [], max(40, width // 4)
    for i in range(n):
        x = i * width / n
        env = 0.25 + 0.75 * abs(__import__("math").sin(i / n * 7.3 + seed))
        h = max(2, height * 0.42 * env * (0.35 + rnd.random() * 0.65))
        inside = sel is None or (sel[0] <= x / width <= sel[1])
        c = color if inside else "#3C4B5E"
        bars.append(f'<rect x="{x:.1f}" y="{height / 2 - h:.1f}" width="{max(1.5, width / n * 0.55):.1f}" height="{2 * h:.1f}" rx="1" fill="{c}"/>')
    extra = ""
    if sel:
        a, b = sel[0] * width, sel[1] * width
        extra += f'<rect x="{a:.1f}" y="0" width="{b - a:.1f}" height="{height}" fill="#58A6FF" opacity=".10"/>'
        if handles:
            for x in (a, b):
                extra += f'<rect x="{x - 2:.1f}" y="0" width="4" height="{height}" rx="2" fill="#58A6FF"/>'
                extra += f'<rect x="{x - 5:.1f}" y="{height / 2 - 11:.1f}" width="10" height="22" rx="3" fill="#58A6FF"/>'
    if cut:
        extra += f'<line x1="{cut * width:.1f}" y1="0" x2="{cut * width:.1f}" y2="{height}" stroke="#F4F1EB" stroke-dasharray="4 4" stroke-width="1.5"/>'
    labels = ""
    if ticks:
        labels = '<div class="spread small muted" style="padding:4px 8px 6px">' + "".join(f"<span>{t}</span>" for t in ticks) + "</div>"
    return (f'<div class="wave"><svg width="100%" height="{height}" viewBox="0 0 {width} {height}" preserveAspectRatio="none">'
            f'{"".join(bars)}{extra}</svg>{labels}</div>')


def header(eyebrow, title, subtitle, actions=""):
    return (f'<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1>'
            f'<p class="subtitle">{subtitle}</p></div><div class="row" style="margin-top:20px">{actions}</div></div>')


def project_banner(state="Revisión pendiente", kind="warn", actions=None, sources=2):
    actions = actions or (btn("Ajustes del proyecto", icon="sliders") + btn("Exportar", "primary", "export"))
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue">MA</div><div><h2 style="font-size:26px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 8px">Plantilla Squire Boy · versión 1 · 23 de 27 categorías activas · {sources} fuentes · 4 voces</div>
{pill("● " + state, kind)}</div></div><div class="row">{actions}</div></div></div>"""


def project_tabs(active, sources=2):
    tabs = [("summary", "Resumen", ""), ("sources", "Fuentes", str(sources)), ("voices", "Voces", "4"),
            ("extraction", "Extracción", ""), ("review", "Revisión", "59"), ("library", "Biblioteca", "83")]
    out = ""
    for key, label, count in tabs:
        c = f'<span class="count {"warn" if key == "review" else ""}">{count}</span>' if count else ""
        out += f'<div class="tab {"on" if key == active else ""}">{label}{c}</div>'
    return f'<div class="tabs" style="margin:16px 0 18px">{out}</div>'


PROJECT_STEPS = [
    ("summary", "Resumen", "Siguiente: revisar", "info"),
    ("sources", "Fuentes", "2 fuentes preparadas", "ok"),
    ("voices", "Voces", "3 de 4 confirmadas", "warn"),
    ("extraction", "Extracción", "8 de 8 episodios", "ok"),
    ("review", "Revisión", "59 pendientes", "warn"),
    ("library", "Biblioteca", "83 clips", "ok"),
]

# ================================================================= 01 Projects
CARDS = [
    ("MA", "c-blue", "Mandalorian", "2 fuentes · 4 voces · 83 clips", pill("● 59 por revisar", "warn"), "Plantilla Squire Boy"),
    ("ET", "c-teal", "Escape from Tarkov", "1 enlace · 1 voz · 41 clips", pill("● Extrayendo 2 de 3", "info"), "Plantilla Game communication"),
    ("CF", "c-amber", "Collinfurze", "1 enlace · 1 voz · 12 clips", pill("● Listo para exportar", "ok"), "Plantilla Game communication"),
    ("CS", "c-violet", "Chivalry · Squire Boy", "3 archivos · 1 voz · 0 clips", pill("● Confirma la voz", "warn"), "Plantilla Squire Boy"),
]


def projects_a():
    cards = ""
    for i, (ini, cls, name, meta, state, tpl) in enumerate(CARDS):
        cards += f"""<div class="card {"on" if i == 0 else ""}" style="flex-direction:column;gap:12px">
<div class="row" style="gap:16px;align-items:flex-start"><div class="cover {cls}">{ini}</div><div class="grow">
<div style="font-size:22px;font-weight:600">{name}</div><div class="small secondary" style="margin:4px 0 2px">{meta}</div>
<div class="small muted" style="margin-bottom:10px">{tpl}</div>{state}</div></div>
<div class="spread small" style="padding-top:8px;border-top:1px solid #222"><span>Abrir proyecto</span>{ic("arrow")}</div></div>"""
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.",
                  btn("Importar biblioteca", icon="download") + btn("Crear proyecto", "primary", "plus"))
    body += f"""<div class="spread" style="margin:22px 0 16px"><div class="row"><span class="small eyebrow" style="margin-right:6px">4 proyectos</span>
<span class="chip on">Todos (4)</span><span class="chip">Con pendientes (2)</span><span class="chip">Extrayendo (1)</span><span class="chip">Listos (1)</span></div>
<div class="field placeholder" style="width:260px">{ic("search")}<span style="margin-left:8px">Buscar un proyecto</span></div></div>
<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:16px">{cards}</div>
<div style="margin-top:auto" class="small secondary">Abre un proyecto para añadir fuentes, confirmar voces, revisar y exportar.</div>"""
    page("01-proyectos-A-tarjetas", body, tip="Doble clic en el nombre de un proyecto para renombrarlo.")


def projects_b():
    rows = ""
    data = [
        ("MA", "c-blue", "Mandalorian", "Squire Boy", "2", "4", "83", '<span class="state-warn">59</span>', pill("● Revisión pendiente", "warn"), "Hace 2 h"),
        ("ET", "c-teal", "Escape from Tarkov", "Game communication", "1", "1", "41", '<span class="state-warn">12</span>', pill("● Extrayendo 2 de 3", "info"), "Ahora"),
        ("CF", "c-amber", "Collinfurze", "Game communication", "1", "1", "12", "0", pill("● Listo para exportar", "ok"), "Ayer"),
        ("CS", "c-violet", "Chivalry · Squire Boy", "Squire Boy", "3", "1", "0", "—", pill("● Confirma la voz", "warn"), "Hace 3 días"),
    ]
    for i, (ini, cls, name, tpl, s, v, c, p, st, when) in enumerate(data):
        rows += (f'<tr class="{"on" if i == 0 else ""}"><td><div class="row"><div class="cover sm {cls}">{ini}</div>'
                 f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">{tpl}</div></div></div></td>'
                 f'<td>{s}</td><td>{v}</td><td>{c}</td><td>{p}</td><td>{st}</td><td class="secondary">{when}</td></tr>')
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.",
                  btn("Importar biblioteca", icon="download") + btn("Crear proyecto", "primary", "plus"))
    body += f"""<div class="spread" style="margin:22px 0 14px"><div class="row"><span class="chip on">Todos (4)</span><span class="chip">Con pendientes (2)</span><span class="chip">Extrayendo (1)</span></div>
<div class="field placeholder" style="width:260px">{ic("search")}<span style="margin-left:8px">Buscar un proyecto</span></div></div>
<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0">
<div class="panel" style="padding:6px 8px"><table><tr><th>Proyecto</th><th>Fuentes</th><th>Voces</th><th>Clips</th><th>Por revisar</th><th>Estado</th><th>Actividad</th></tr>{rows}</table></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px"><div class="row" style="gap:14px"><div class="cover md c-blue">MA</div><div><h3>Mandalorian</h3><div class="small secondary">Plantilla Squire Boy · v1</div></div></div>
<div class="panel raised tight"><div class="label">Siguiente paso</div><div style="font-weight:600;margin-bottom:10px">Revisa 59 clips dudosos</div>{btn("Ir a revisión", "primary", "arrow")}</div>
<div><div class="spread small"><span class="secondary">Episodios extraídos</span><span>8 de 8</span></div><div class="bar ok" style="margin-top:6px"><i style="width:100%"></i></div></div>
<div><div class="spread small"><span class="secondary">Voces confirmadas</span><span>3 de 4</span></div><div class="bar" style="margin-top:6px"><i style="width:75%"></i></div></div>
<div class="divider"></div><div class="row">{btn("Abrir proyecto", "accent-outline", "arrow")}{btn("Exportar", icon="export")}</div></div></div>"""
    page("01-proyectos-B-lista", body, tip="Selecciona un proyecto para ver su siguiente paso sin abrirlo.")


# ================================================================= 02 Project overview / navigation
def overview_cards():
    return f"""<div style="display:grid;grid-template-columns:1.25fr 1fr 1fr;gap:16px">
<div class="panel" style="grid-row:span 2;display:flex;flex-direction:column;gap:14px">
<div class="label" style="margin:0">SIGUIENTE PASO</div><h2>Revisa 59 clips dudosos</h2>
<p class="subtitle">El resto se publicó automáticamente: superó los controles de voz, categoría, límites y fondo.</p>
<div class="row">{btn("Empezar revisión", "primary", "arrow")}{btn("Ver biblioteca")}</div>
<div class="divider"></div><div class="small secondary">Por qué están en revisión</div>
<div class="spread small"><span>Voz dudosa</span><span>31</span></div><div class="bar"><i style="width:52%"></i></div>
<div class="spread small"><span>Categoría dudosa</span><span>18</span></div><div class="bar"><i style="width:31%"></i></div>
<div class="spread small"><span>Ruido de fondo</span><span>10</span></div><div class="bar"><i style="width:17%"></i></div></div>
<div class="panel"><div class="spread"><h3>Fuentes</h3>{pill("✓ Preparadas", "ok")}</div><div style="font-size:30px;font-weight:700;margin:10px 0 2px">2</div>
<div class="small secondary">Temporada 1 · 8 episodios<br>Detrás de las cámaras · 1 archivo</div></div>
<div class="panel"><div class="spread"><h3>Voces</h3>{pill("3 de 4", "warn")}</div><div style="font-size:30px;font-weight:700;margin:10px 0 2px">4</div>
<div class="small secondary">Mando, Grogu, Greef Karga<br><span class="state-warn">Cara Dune · faltan muestras</span></div></div>
<div class="panel"><div class="spread"><h3>Biblioteca</h3>{pill("83 clips", "info")}</div><div style="font-size:30px;font-weight:700;margin:10px 0 2px">83</div>
<div class="small secondary">61 frases · 22 sonidos especiales</div></div>
<div class="panel"><div class="spread"><h3>Exportación</h3>{pill("✓ Hace 1 día", "ok")}</div><div style="margin:12px 0 4px;font-weight:600">Mando · CrossVoice Overlay</div>
<div class="small secondary">18 comandos · 47 variantes</div></div></div>"""


def overview_a():
    body = project_banner() + project_tabs("summary") + overview_cards()
    page("02-proyecto-A-pestanas", body, tip="Las pestañas siguen el orden de trabajo: fuentes, voces, extracción, revisión y biblioteca.",
         status="CrossVoice Clipper · Mandalorian")


def overview_b():
    body = f"""<div class="spread"><div><div class="eyebrow">PROYECTO</div><h1>Mandalorian</h1>
<p class="subtitle">Plantilla Squire Boy · versión 1 · 23 de 27 categorías activas</p></div>
<div class="row" style="margin-top:20px">{btn("Ajustes del proyecto", icon="sliders")}{btn("Exportar", "primary", "export")}</div></div>
<div style="height:20px"></div>{overview_cards()}"""
    page("02-proyecto-B-barra-lateral", body, side=project_sidebar("summary", PROJECT_STEPS),
         tip="La barra lateral muestra el estado de cada paso del proyecto abierto.", status="CrossVoice Clipper · Mandalorian")


# ================================================================= 03 Sources
def sources_a():
    eps = "".join(
        f'<tr><td>S01E0{i}</td><td class="secondary">{d}</td><td>Inglés</td><td>{pill("✓ Preparado", "ok")}</td></tr>'
        for i, d in [(1, "39:12"), (2, "32:44"), (3, "38:05"), (4, "41:30"), (5, "36:58"), (6, "37:21"), (7, "34:49"), (8, "41:41")])
    body = project_banner("Revisión pendiente") + project_tabs("sources")
    body += f"""<div style="display:grid;grid-template-columns:330px 1fr;gap:18px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px"><div class="spread"><h3>Fuentes</h3>{btn("Añadir", "compact", "plus")}</div>
<div class="list"><div class="item on"><div class="row">{ic("folder", "#58A6FF")}<div class="grow"><div class="t">Temporada 1</div><div class="s">Carpeta · 8 episodios · 5 h 02 min</div></div></div></div>
<div class="item"><div class="row">{ic("file")}<div class="grow"><div class="t">Detrás de las cámaras</div><div class="s">Archivo de vídeo · 24 min</div></div></div></div></div>
<div style="margin-top:auto" class="panel raised tight small secondary">Añade archivos, carpetas o enlaces sueltos de YouTube o Twitch. La preparación empieza sola.</div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px;min-height:0"><div class="spread"><div><h2>Temporada 1</h2><div class="small secondary">Carpeta local · 8 episodios · 5 h 02 min</div></div>
<div class="row">{pill("✓ 8 de 8 preparados", "ok")}{btn("Quitar fuente", "compact danger")}</div></div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:14px"><div><div class="label">Idioma del audio</div><div class="field select">Inglés · detectado automáticamente</div></div>
<div><div class="label">Tramo</div><div class="field select">Todo el contenido</div></div></div>
<table class="compact"><tr><th>Episodio</th><th>Duración</th><th>Idioma</th><th>Preparación</th></tr>{eps}</table></div></div>"""
    page("03-fuentes-A-lista-detalle", body, tip="Si el idioma detectado es incorrecto, cámbialo y la fuente se prepara de nuevo.",
         status="CrossVoice Clipper · Mandalorian")


def sources_b():
    tile = lambda i, t, s, on=False: (f'<div class="panel {"raised" if on else ""}" style="flex:1;display:flex;gap:14px;align-items:center;'
                                      f'{"border-color:#58A6FF" if on else ""}">{ic(i, "#58A6FF", 26)}<div><div style="font-weight:600">{t}</div>'
                                      f'<div class="small secondary">{s}</div></div></div>')
    rows = "".join(
        f'<tr><td><div class="row">{ic(i)}<span style="font-weight:600">{n}</span></div></td><td class="secondary">{k}</td><td>{lang}</td>'
        f'<td class="secondary">{d}</td><td style="width:220px"><div class="bar {"ok" if p == 100 else ""}"><i style="width:{p}%"></i></div></td><td>{st}</td></tr>'
        for i, n, k, lang, d, p, st in [
            ("folder", "Temporada 1", "Carpeta · 8 episodios", "Inglés", "5 h 02 min", 100, pill("✓ Preparada", "ok")),
            ("file", "Detrás de las cámaras", "Archivo de vídeo", "Inglés", "24 min", 100, pill("✓ Preparada", "ok")),
            ("link", "Entrevista al reparto", "Enlace de YouTube", "Inglés", "18 min", 46, pill("● Descargando 46 %", "info")),
        ])
    body = project_banner("Preparando fuentes", "info", sources=3) + project_tabs("sources", sources=3)
    body += f"""<h3 style="margin-bottom:10px">Añadir una fuente</h3><div class="row" style="gap:14px;align-items:stretch">
{tile("file", "Archivo de audio o vídeo", "MP4, MKV, WAV, MP3…")}{tile("folder", "Carpeta", "Todos sus archivos, por ejemplo una temporada")}{tile("link", "Enlace", "Un vídeo de YouTube o Twitch", True)}</div>
<div class="row" style="margin:12px 0 22px"><div class="field grow" style="border-color:#58A6FF">https://www.youtube.com/watch?v=…</div>{btn("Añadir enlace", "primary", "plus")}</div>
<div class="panel" style="padding:6px 8px"><table><tr><th>Fuente</th><th>Tipo</th><th>Idioma</th><th>Duración</th><th>Preparación</th><th>Estado</th></tr>{rows}</table></div>"""
    page("03-fuentes-B-tabla", body, tip="Las listas, los directos y el contenido con DRM no se pueden añadir.", status="CrossVoice Clipper · Mandalorian")


# ================================================================= 04 Voices
def voices_a():
    voices = [("Mando", "6 referencias · umbral 0,50", "ok", "✓ Confirmada"), ("Grogu", "4 referencias · umbral 0,60", "ok", "✓ Confirmada"),
              ("Greef Karga", "5 referencias · umbral 0,60", "ok", "✓ Confirmada"), ("Cara Dune", "2 de 4 muestras", "warn", "● Faltan muestras")]
    lst = "".join(f'<div class="item {"on" if n == "Cara Dune" else ""}"><div class="row" style="align-items:flex-start">'
                  f'<span style="margin-top:2px">{ic("voice")}</span><div><div class="t">{n}</div>'
                  f'<div class="s">{d}</div><div class="small state-{k}" style="margin-top:3px">{s}</div></div></div></div>' for n, d, k, s in voices)
    samples = ""
    for i, (txt, ep, t) in enumerate([("We need to move before nightfall.", "S01E04", "12:41"), ("Stay behind me.", "S01E04", "15:02"),
                                      ("That was too close.", "S01E05", "07:19"), ("I can handle myself.", "S01E06", "22:47")]):
        decided = i < 2
        samples += f"""<div class="panel raised tight" style="display:grid;grid-template-columns:40px 1fr 240px 200px;gap:14px;align-items:center">
<span class="btn compact" style="justify-content:center">{ic("play")}</span><div><div style="font-weight:600">«{txt}»</div><div class="small secondary">{ep} · {t}</div></div>
{wave(240, 34, i + 3, handles=False)}<div class="row" style="justify-content:flex-end">{(pill("✓ Es Cara Dune", "ok") if decided else btn("Es Cara Dune", "compact accent-outline", "check") + btn("No", "compact", "x"))}</div></div>"""
    body = project_banner("Voces por confirmar", "warn") + project_tabs("voices")
    body += f"""<div style="display:grid;grid-template-columns:320px 1fr;gap:18px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px"><div class="spread"><h3>Personajes</h3>{btn("Añadir", "compact", "plus")}</div><div class="list">{lst}</div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:12px"><div class="spread"><div><h2>Cara Dune</h2><div class="small secondary">Escucha cada muestra y confirma si es su voz. Solo lo que confirmas se usa como referencia.</div></div>{pill("2 de 4", "warn")}</div>
{samples}<div class="divider" style="margin:6px 0"></div>
<div style="display:grid;grid-template-columns:1fr 280px;gap:18px;align-items:center"><div><div class="spread small"><span>Umbral de reconocimiento</span><span>0,60 · valor por defecto</span></div>
<div class="slider" style="margin-top:12px"><i style="width:60%"></i><b style="left:59%"></b></div></div><div class="row" style="justify-content:flex-end">{btn("Buscar más muestras", icon="search")}</div></div></div></div>"""
    page("04-voces-A-personajes", body, tip="Un umbral más bajo encuentra más frases, pero envía más clips a revisión.", status="CrossVoice Clipper · Mandalorian")


def voices_b():
    samples = "".join(
        f"""<div class="panel raised tight" style="display:grid;grid-template-columns:40px 1fr 300px;gap:14px;align-items:center">
<span class="btn compact" style="justify-content:center">{ic("play")}</span><div><div style="font-weight:600">«{t}»</div><div class="small secondary">{w}</div></div>{wave(300, 34, s, handles=False)}</div>"""
        for t, w, s in [("Hey, over here!", "02:14", 11), ("Get moving, now.", "05:51", 12), ("I'm out of here.", "09:03", 13)])
    body = f"""<div class="back" style="margin-bottom:12px">← Proyectos</div><div class="panel hero" style="padding:14px 18px"><div class="row" style="gap:18px"><div class="cover c-teal">ET</div>
<div><h2 style="font-size:26px">Escape from Tarkov</h2><div class="small secondary" style="margin:3px 0 8px">Plantilla Game communication · 1 enlace · 1 voz</div>{pill("● Confirma la voz", "warn")}</div></div></div>
<div class="tabs" style="margin:16px 0 18px"><div class="tab">Resumen</div><div class="tab">Fuentes<span class="count">1</span></div><div class="tab on">Voces<span class="count">1</span></div><div class="tab">Extracción</div><div class="tab">Revisión</div><div class="tab">Biblioteca</div></div>
<div style="display:flex;justify-content:center"><div class="panel" style="width:880px;padding:28px 32px;display:flex;flex-direction:column;gap:16px">
<div class="eyebrow" style="color:#58A6FF">UNA PREGUNTA</div><h1 style="font-size:32px;margin:0">¿Todo el audio de esta fuente es de SCAV?</h1>
<p class="subtitle">Escucha estas tres muestras. Si todas son la misma voz, no hace falta confirmar más: Clipper usará esta fuente como referencia de SCAV.</p>
{samples}<div class="row" style="margin-top:6px">{btn("Sí, todo es de SCAV", "primary", "check")}{btn("No, hay varias voces")}</div>
<div class="small muted">Si eliges «No», confirmarás muestras de cada personaje.</div></div></div>"""
    page("04-voces-B-una-pregunta", body, tip="Para fuentes de una sola voz basta con una respuesta.", status="CrossVoice Clipper · Escape from Tarkov")


# ================================================================= 05 Extraction
def extraction_a():
    q = [("S01E01", "ok", "✓ Terminado", "12 publicados · 7 a revisión", 100), ("S01E02", "ok", "✓ Terminado", "9 publicados · 6 a revisión", 100),
         ("S01E03", "info", "● Clasificando frases", "Paso 4 de 6", 62)] + [(f"S01E0{i}", "", "En cola", "", 0) for i in range(4, 9)]
    rows = "".join(
        f'<tr class="{"on" if k == "info" else ""}"><td style="font-weight:600">{e}</td><td><span class="state-{k}">{s}</span><div class="small secondary">{d}</div></td>'
        f'<td style="width:300px"><div class="bar {"ok" if p == 100 else ""}"><i style="width:{p}%"></i></div></td></tr>' for e, k, s, d, p in q)
    body = project_banner("Extrayendo", "info", btn("Pausar", icon="pause") + btn("Cancelar", "danger", "x")) + project_tabs("extraction")
    body += f"""<div style="display:grid;grid-template-columns:1fr 380px;gap:18px;flex:1;min-height:0">
<div class="panel" style="padding:12px 14px"><div class="spread" style="margin-bottom:6px"><h3>Cola de extracción</h3><span class="small secondary">2 de 8 episodios · quedan unos 35 min</span></div>
<table class="compact"><tr><th>Episodio</th><th>Estado</th><th>Progreso</th></tr>{rows}</table></div>
<div style="display:flex;flex-direction:column;gap:14px"><div class="panel"><div class="label">AHORA</div><h3>S01E03 · Clasificando frases</h3>
<div class="small secondary" style="margin:6px 0 12px">Asignando cada frase a una categoría de la plantilla.</div><div class="bar"><i style="width:62%"></i></div>
<div class="spread small secondary" style="margin-top:8px"><span>412 de 664 frases</span><span>62 %</span></div></div>
<div class="panel"><div class="label">EQUIPO</div><div class="row">{ic("chip", "#58A6FF")}<span>Qwen 3.5 4B · cargado</span></div>
<div class="spread small" style="margin-top:12px"><span class="secondary">Memoria de la GPU</span><span>5,1 de 32 GB</span></div><div class="bar" style="margin-top:6px"><i style="width:16%"></i></div></div>
<div class="panel tight"><div class="spread"><span class="secondary">Detalles técnicos</span><span class="small muted">Mostrar ▸</span></div></div></div></div>"""
    page("05-extraccion-A-cola", body, tip="Pausar conserva lo terminado; al reanudar sigue donde se quedó.", status="CrossVoice Clipper · Extrayendo Mandalorian")


def extraction_b():
    stages = ["Adquirir", "Preparar", "Detectar", "Clasificar", "Traducir", "Publicar"]

    def line(ep, done, cur, note):
        cells = ""
        for i, s in enumerate(stages):
            if i < done:
                c, mark = "#69DA9B", "✓"
            elif i == cur:
                c, mark = "#58A6FF", "●"
            else:
                c, mark = "#3C3B40", "○"
            cells += f'<div style="flex:1;text-align:center"><div style="height:4px;background:{c};border-radius:2px;margin-bottom:8px"></div><span class="small" style="color:{c}">{mark} {s}</span></div>'
        return f'<div class="panel raised tight" style="display:grid;grid-template-columns:120px 1fr 200px;gap:16px;align-items:center"><span style="font-weight:600">{ep}</span><div class="row" style="gap:6px">{cells}</div><span class="small secondary" style="text-align:right">{note}</span></div>'

    body = project_banner("Extrayendo", "info", btn("Pausar", icon="pause") + btn("Cancelar", "danger", "x")) + project_tabs("extraction")
    body += f"""<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:14px;margin-bottom:16px">
<div class="panel tight"><div class="label">EPISODIOS</div><div style="font-size:26px;font-weight:700">2 de 8</div></div>
<div class="panel tight"><div class="label">PUBLICADOS AUTOMÁTICAMENTE</div><div style="font-size:26px;font-weight:700" class="state-ok">21</div></div>
<div class="panel tight"><div class="label">A REVISIÓN</div><div style="font-size:26px;font-weight:700" class="state-warn">13</div></div>
<div class="panel tight"><div class="label">TIEMPO RESTANTE</div><div style="font-size:26px;font-weight:700">35 min</div></div></div>
<div style="display:flex;flex-direction:column;gap:10px">{line("S01E01", 6, -1, "12 publicados · 7 a revisión")}{line("S01E02", 6, -1, "9 publicados · 6 a revisión")}
{line("S01E03", 3, 3, "Clasificando · 62 %")}{line("S01E04", 0, -1, "En cola")}{line("S01E05", 0, -1, "En cola")}
<div class="small muted" style="padding-left:12px">S01E06, S01E07 y S01E08 · en cola</div></div>"""
    page("05-extraccion-B-etapas", body, tip="Cada episodio pasa por seis etapas; las terminadas no se repiten.", status="CrossVoice Clipper · Extrayendo Mandalorian")


# ================================================================= 06 Review
REVIEW_ITEMS = [("Stay behind me.", "Cara Dune · Defend", "Voz dudosa", "1,2 s"), ("Move, move!", "Mando · Attack", "Categoría dudosa", "0,9 s"),
                ("Ha, not bad.", "Greef Karga · Laugh", "Sonido especial", "1,6 s"), ("We're not alone.", "Mando · Enemy", "Ruido de fondo", "1,4 s"),
                ("Thank you, friend.", "Greef Karga · Thanks", "Voz dudosa", "1,1 s"), ("Get down!", "Cara Dune · Defend", "Categoría dudosa", "0,7 s")]


def review_editor(width_wave=980, wave_height=150):
    return f"""<div class="spread"><div><h2>«Stay behind me.»</h2><div class="small secondary" style="margin-top:4px">Cara Dune · Defend · S01E04 · 15:02 · 1,2 s</div>
<div class="small state-info" style="margin-top:6px">Traducción: «Quédate detrás de mí.»</div></div>{pill("● Voz dudosa: 0,48 de 0,50", "warn")}</div>
<div class="row" style="margin:14px 0 8px"><span class="chip on">Clip</span><span class="chip">Con contexto</span><span class="grow"></span><span class="small muted">Arrastra los bordes para recortar · pulsa para marcar un corte</span></div>
{wave(width_wave, wave_height, 21, sel=(0.22, 0.74), ticks=["0,0 s", "0,4 s", "0,8 s", "1,2 s", "1,6 s"])}
<div class="row" style="margin:12px 0 16px">{btn("Escuchar", "primary", "play")}{btn("", "", "stop")}{btn("Dividir aquí", icon="scissors")}{btn("Unir con el siguiente", icon="join")}{btn("Deshacer", icon="undo")}</div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:14px"><div><div class="label">Personaje</div><div class="field select">Cara Dune</div></div>
<div><div class="label">Categoría</div><div class="field select">Defend</div></div></div>"""


def review_a():
    items = "".join(f'<div class="item {"on" if i == 0 else ""}"><div class="spread"><div class="t">«{t}»</div><span class="small secondary">{d}</span></div>'
                    f'<div class="s">{w}</div><div class="small state-warn" style="margin-top:3px">{r}</div></div>' for i, (t, w, r, d) in enumerate(REVIEW_ITEMS))
    body = project_banner("Revisión pendiente") + project_tabs("review")
    body += f"""<div style="display:grid;grid-template-columns:360px 1fr;gap:18px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0"><div class="spread"><h3>Pendientes</h3><span class="small secondary">59</span></div>
<div class="row"><span class="chip on">Todos</span><span class="chip">Voz</span><span class="chip">Categoría</span><span class="chip">Fondo</span></div><div class="list">{items}</div></div>
<div class="panel" style="display:flex;flex-direction:column">{review_editor()}
<div class="spread" style="margin-top:auto;padding-top:14px;border-top:1px solid #222"><span class="small secondary">Los cambios se guardan solos.</span>
<div class="row">{btn("Saltar")}{btn("Rechazar", "danger", "x")}{btn("Aprobar y siguiente", "primary", "check")}</div></div></div></div>"""
    page("06-revision-A-lista-editor", body, tip="Rechazar no borra nada: el clip queda en descartados.", status="CrossVoice Clipper · Mandalorian")


def review_b():
    nxt = "".join(f'<span class="chip"><b style="font-weight:600">«{t}»</b><span class="secondary">{w}</span><span class="state-warn">{r}</span></span>'
                  for t, w, r, d in REVIEW_ITEMS[1:4])
    body = project_banner("Revisión pendiente") + project_tabs("review")
    body += f"""<div class="panel" style="padding:16px 18px">{review_editor(1300, 110)}
<div class="spread" style="margin-top:14px;padding-top:12px;border-top:1px solid #222"><span class="small secondary">Clip 1 de 59 · los cambios se guardan solos</span>
<div class="row">{btn("Saltar")}{btn("Rechazar", "danger", "x")}{btn("Aprobar y siguiente", "primary", "check")}</div></div></div>
<div class="panel tight" style="margin-top:12px"><div class="row"><span class="small secondary" style="margin-right:4px">Siguientes</span>{nxt}<span class="grow"></span><span class="small muted">y 55 más</span></div></div>"""
    page("06-revision-B-editor-amplio", body, tip="El editor ocupa todo el ancho: los bordes se ajustan con más precisión.", status="CrossVoice Clipper · Mandalorian")


# ================================================================= 07 Library and export
LIB = [("Stay close.", "Mando", "Follow Me", "1,0 s"), ("Get down!", "Cara Dune", "Defend", "0,7 s"), ("Ha, not bad.", "Greef Karga", "Laugh", "1,6 s"),
       ("Thank you, friend.", "Greef Karga", "Thanks", "1,1 s"), ("Move, move!", "Mando", "Attack", "0,9 s"), ("We're not alone.", "Mando", "Enemy", "1,4 s"),
       ("(risa)", "Grogu", "Laugh", "0,8 s"), ("Yes.", "Mando", "Yes", "0,5 s")]


def library_list(n=8, wide=False):
    return "".join(
        f'<tr class="{"on" if i == 0 else ""}"><td><span class="btn compact" style="min-height:26px;padding:2px 8px">{ic("play", size=12)}</span></td>'
        f'<td style="font-weight:600">{t if t[0] == "(" else f"«{t}»"}</td><td class="secondary">{w}</td><td>{c}</td><td class="secondary">{d}</td>'
        + (f'<td>{pill("Habla" if t[0] != "(" else "Sonido", "info" if t[0] != "(" else "")}</td>' if wide else "") + "</tr>"
        for i, (t, w, c, d) in enumerate(LIB[:n]))


def library_filters():
    return f"""<div class="row" style="margin-bottom:12px"><div class="field placeholder grow">{ic("search")}<span style="margin-left:8px">Buscar por texto o traducción</span></div>
<div class="field select" style="width:200px">Todos los personajes</div><div class="field select" style="width:220px">Todas las categorías (23)</div></div>"""


def library_a():
    body = project_banner("Listo para exportar", "ok", btn("Ajustes del proyecto", icon="sliders")) + project_tabs("library")
    body += f"""<div style="display:grid;grid-template-columns:1fr 380px;gap:18px;flex:1;min-height:0"><div class="panel" style="padding:14px">{library_filters()}
<table><tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Duración</th></tr>{library_list()}</table></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px"><h3>Exportar</h3><div><div class="label">Perfil de exportación</div><div class="field select">CrossVoice Overlay (.cvo)</div></div>
<div><div class="label">Personaje</div><div class="field select">Mando</div></div>
<div class="panel raised tight"><div class="small secondary">Se generará</div><div style="font-weight:600;margin:4px 0">1 página · 18 comandos · 47 variantes</div>
<div class="small muted">Audio en Opus. Atajos y apariencia se completan en Overlay.</div></div>
<div><div class="label">Destino</div><div class="field">Documentos\\CrossVoice Clipper\\Exportaciones</div></div>
<div style="margin-top:auto">{btn("Exportar Mando.cvo", "primary", "export")}</div></div></div>"""
    page("07-biblioteca-A-panel-exportar", body, tip="El .cvo lleva un personaje; para otro personaje, exporta otro .cvo.", status="CrossVoice Clipper · Mandalorian")


def library_b():
    body = project_banner("Listo para exportar", "ok") + project_tabs("library")
    body += f"""<div class="panel" style="padding:14px">{library_filters()}<table><tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Duración</th><th>Tipo</th></tr>{library_list(6, True)}</table></div>"""
    profiles = "".join(
        f'<div class="panel {"raised" if on else ""} tight" style="{"border-color:#58A6FF" if on else ""};display:flex;gap:12px;align-items:center">{ic(i, "#58A6FF", 22)}'
        f'<div><div style="font-weight:600">{n}</div><div class="small secondary">{d}</div></div></div>'
        for i, n, d, on in [("layers", "CrossVoice Overlay", ".cvo · audio Opus · un personaje", True), ("wave", "WAV 48 kHz", "Sin pérdida · con catálogo", False),
                            ("wave", "FLAC", "Sin pérdida, más ligero · con catálogo", False), ("wave", "Opus / OGG", "Ligero · con catálogo", False)])
    modal = f"""<div class="scrim"><div class="modal"><div class="spread"><div><div class="eyebrow" style="color:#58A6FF">EXPORTAR · PASO 1 DE 3</div><h2 style="font-size:26px;margin-top:6px">Elige un perfil</h2></div>{ic("x", size=20)}</div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin:18px 0">{profiles}</div>
<div class="row small secondary" style="gap:18px"><span class="state-info">● Perfil</span><span>○ Personaje</span><span>○ Destino</span></div>
<div class="spread" style="margin-top:18px"><span class="small muted">Los nombres de archivo siguen el patrón Personaje_categoríaN_texto.</span><div class="row">{btn("Cancelar")}{btn("Siguiente", "primary", "arrow")}</div></div></div></div>"""
    page("07-biblioteca-B-asistente", body, overlay=modal, tip="Exportar no cambia tus clips: se copian y convierten.", status="CrossVoice Clipper · Mandalorian")


# ================================================================= 08 Categories and templates
SQUIRE = [("PERSONAL", ["Yes", "No", "Sorry", "Thanks", "Hello", "Laugh", "Welcome", "Help", "Confused"]),
          ("TACTICAL", ["Follow Me", "Attack", "No ammo", "Defend", "Reviving", "Revived", "Enemy", "Retreat", "Someone died"]),
          ("EMOTE", ["Taunt", "Mock", "Cheers", "Agreement", "Bye", "Sit", "Whinging", "Friendly"]), ("INDEPENDIENTE", ["Battlecry"])]
SPECIAL = {"Laugh", "Whinging", "Battlecry"}


def categories_a():
    groups = ""
    for g, cats in SQUIRE:
        chips = "".join(f'<span class="chip {"on" if c == "Laugh" else ""}" style="margin:0 6px 6px 0">{c}{" · sonido" if c in SPECIAL else ""}</span>' for c in cats)
        groups += f'<div class="small muted" style="margin:10px 0 6px;letter-spacing:.06em">{g}</div><div>{chips}</div>'
    body = header("GESTIÓN GLOBAL", "Categorías y plantillas", "Define qué buscar una vez y úsalo en todos tus proyectos.",
                  btn("Nueva categoría", icon="plus") + btn("Nueva plantilla", "primary", "plus"))
    body += f"""<div style="display:grid;grid-template-columns:260px 1fr 420px;gap:18px;margin-top:22px;flex:1;min-height:0">
<div class="panel"><h3 style="margin-bottom:10px">Plantillas</h3><div class="list">
<div class="item"><div class="t">Game communication</div><div class="s">Versión 1 · 15 categorías · 2 proyectos</div></div>
<div class="item on"><div class="t">Squire Boy</div><div class="s">Versión 2 en edición · 27 categorías · 2 proyectos</div></div></div></div>
<div class="panel"><div class="spread"><h3>Squire Boy</h3>{pill("Versión 2 · borrador", "info")}</div><div class="small secondary" style="margin-top:4px">Los proyectos siguen en la versión 1 hasta que decidas actualizarlos.</div>{groups}</div>
<div class="panel" style="display:flex;flex-direction:column;gap:12px"><div class="spread"><h3>Laugh</h3><div class="row small"><span class="toggle"></span>Activa</div></div>
<div><div class="label">Tipo</div><div class="row"><span class="chip">Frase</span><span class="chip on">Sonido especial · risa</span></div></div>
<div><div class="label">Definición</div><div class="field" style="align-items:flex-start;min-height:70px">Risa espontánea o burlona del personaje, sin palabras que cambien su sentido.</div></div>
<div><div class="label">Ejemplos</div><div class="small secondary">Carcajada · risa corta · risa nerviosa</div></div>
<div><div class="label">Excluir</div><div class="small secondary">Frases que solo dicen «ja» como palabra; risas de fondo de otras personas.</div></div>
<div style="margin-top:auto" class="row">{btn("Descartar cambios")}{btn("Publicar versión 2", "primary")}</div></div></div>"""
    page("08-categorias-A-plantillas", body, side=sidebar("categories"),
         tip="Publicar una versión no cambia ningún proyecto hasta que lo actualices.", status="CrossVoice Clipper · Gestión global")


def categories_b():
    cats = [("Yes", "Frase", "GC, SB", "4"), ("Laugh", "Sonido · risa", "GC, SB", "4"), ("Battlecry", "Sonido · grito", "SB", "2"),
            ("Whinging", "Sonido · quejido", "SB", "2"), ("Follow Me", "Frase", "SB", "2"), ("insult", "Frase", "GC", "2"), ("Defend", "Frase", "SB", "2")]
    rows = "".join(f'<tr class="{"on" if n == "Battlecry" else ""}"><td style="font-weight:600">{n}</td><td>{pill(t, "" if t == "Frase" else "info")}</td><td class="secondary">{u}</td><td>{p}</td></tr>' for n, t, u, p in cats)
    checks = "".join(f'<div class="row small" style="margin:6px 0"><span style="width:16px;height:16px;border:1px solid {"#58A6FF" if on else "#95939D"};border-radius:3px;display:inline-flex;align-items:center;justify-content:center">{ic("check", "#F4F1EB", 12) if on else ""}</span>{n}</div>'
                     for n, on in [("Yes", True), ("No", True), ("Laugh", True), ("Battlecry", True), ("insult", False), ("intimidate", False), ("Whinging", True), ("Defend", True)])
    body = header("GESTIÓN GLOBAL", "Categorías y plantillas", "Un catálogo único de categorías; las plantillas eligen cuáles usar.",
                  btn("Nueva categoría", "primary", "plus"))
    body += f"""<div class="tabs" style="margin:18px 0 16px"><div class="tab on">Catálogo<span class="count">41</span></div><div class="tab">Plantillas<span class="count">2</span></div></div>
<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0"><div class="panel" style="padding:8px 10px">
<div class="row" style="margin:4px 4px 10px"><div class="field placeholder grow">{ic("search")}<span style="margin-left:8px">Buscar una categoría</span></div><span class="chip on">Todas</span><span class="chip">Frases</span><span class="chip">Sonidos</span></div>
<table><tr><th>Categoría</th><th>Tipo</th><th>En plantillas</th><th>Proyectos</th></tr>{rows}</table></div>
<div class="panel"><h3>Battlecry</h3><div class="small secondary" style="margin:4px 0 12px">Grito de batalla antes de atacar o al cargar.</div><div class="label">Plantillas que la incluyen</div>
<div class="panel raised tight"><div style="font-weight:600;margin-bottom:6px">Squire Boy</div>{checks}</div></div></div>"""
    page("08-categorias-B-catalogo", body, side=sidebar("categories"), tip="GC: Game communication · SB: Squire Boy.", status="CrossVoice Clipper · Gestión global")


# ================================================================= 09 Models
def models_a():
    def card(name, tag, desc, size, gpu, state, on=False):
        return f"""<div class="card {"on" if on else ""}" style="flex-direction:column;gap:10px"><div class="spread"><div class="row">{ic("chip", "#58A6FF", 22)}<h3>{name}</h3></div>{tag}</div>
<div class="small secondary">{desc}</div><div class="spread small"><span class="secondary">Archivo</span><span>{size}</span></div><div class="spread small"><span class="secondary">Memoria de GPU</span><span>{gpu}</span></div>
<div class="row" style="margin-top:4px">{state}</div></div>"""
    body = header("GESTIÓN GLOBAL", "Modelos", "Un modelo para clasificar y traducir, compartido por todos los proyectos.", btn("Importar modelo", icon="download"))
    body += f"""<div class="panel hero" style="margin:22px 0 18px;padding:14px 18px"><div class="spread"><div class="row" style="gap:14px">{ic("gpu", "#58A6FF", 28)}<div><div class="small secondary">MODELO ACTIVO</div><h3>Qwen 3.5 4B · Q4_K_S</h3></div></div>
<div class="row" style="gap:28px"><div><div class="small secondary">GPU</div><div>NVIDIA RTX 5090 · 32 GB</div></div><div><div class="small secondary">En memoria</div><div class="state-ok">● Cargado · 4,8 GB</div></div>{btn("Liberar memoria")}</div></div></div>
<div class="spread" style="margin-bottom:12px"><h2>Recomendados</h2><span class="small secondary">Probados por el equipo de CrossVoice</span></div>
<div style="display:grid;grid-template-columns:repeat(3,1fr);gap:16px">
{card("Qwen 3.5 4B", pill("Recomendado", "info"), "Ligero y preciso para clasificar frases cortas y traducirlas.", "2,4 GB", "≈ 4,8 GB", pill("✓ Activo", "ok"), True)}
{card("Gemma 4 12B QAT", pill("Alternativa", ""), "Más grande; útil si las frases son ambiguas.", "6,5 GB", "≈ 9,5 GB", btn("Descargar", "compact", "download"))}
{card("GLM 4.7 Flash", pill("Exigente", "warn"), "Necesita una GPU con mucha memoria.", "22,9 GB", "≈ 28,4 GB", btn("Descargar", "compact", "download"))}</div>
<div class="panel tight" style="margin-top:18px"><div class="spread"><span><b>Modelos de audio</b> <span class="secondary small">· transcripción, voces y sonidos, incluidos con esta versión de Clipper</span></span>{pill("✓ Instalados", "ok")}</div></div>"""
    page("09-modelos-A-recomendados", body, side=sidebar("models"), tip="Cambiar de modelo no reclasifica nada solo: los pendientes quedan marcados.", status="CrossVoice Clipper · Gestión global")


def models_b():
    rows = "".join(
        f'<tr><td><div class="row">{ic(i, "#58A6FF")}<span style="font-weight:600">{n}</span></div><div class="small secondary">{d}</div></td><td>{s}</td><td style="width:260px"><div class="bar {"ok" if p == 100 else ""}"><i style="width:{p}%"></i></div></td><td>{st}</td></tr>'
        for i, n, d, s, p, st in [
            ("wave", "Transcripción", "Convierte el habla en texto con tiempos", "1,6 GB", 100, pill("✓ Verificado", "ok")),
            ("voice", "Reconocimiento de voces", "Distingue quién habla", "0,1 GB", 100, pill("✓ Verificado", "ok")),
            ("sparkle", "Sonidos especiales", "Risas, gritos, llantos y esfuerzos", "0,4 GB", 72, pill("● Descargando 72 %", "info")),
            ("chip", "Qwen 3.5 4B · recomendado", "Clasifica y traduce las frases", "2,4 GB", 0, '<span class="secondary small">En espera</span>')])
    body = f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel" style="width:1060px;padding:28px 32px">
<div class="eyebrow" style="color:#58A6FF">PRIMER INICIO · PASO 2 DE 3</div><h1 style="font-size:32px;margin:6px 0">Descarga los modelos</h1>
<p class="subtitle">Clipper trabaja sin conexión: estos modelos se descargan una vez, se comprueban y se guardan en tu equipo.</p>
<div class="spread" style="margin:20px 0 10px"><div class="row">{ic("gpu", "#58A6FF", 22)}<span>NVIDIA RTX 5090 · 32 GB · compatible</span></div><span class="small secondary">Total 4,5 GB · espacio libre 812 GB</span></div>
<table><tr><th>Modelo</th><th>Tamaño</th><th>Progreso</th><th>Estado</th></tr>{rows}</table>
<div class="spread" style="margin-top:20px"><span class="small muted">Puedes cambiar de modelo de clasificación más tarde en Modelos.</span><div class="row">{btn("Atrás")}{btn("Continuar", "primary", "arrow")}</div></div></div></div>"""
    page("09-modelos-B-asistente", body, side=sidebar("models"), tip="Si se corta la conexión, la descarga continúa donde se quedó.", status="CrossVoice Clipper · Primer inicio")


# ================================================================= 10 Export profiles
def export_profiles():
    lst = "".join(f'<div class="item {"on" if n == "Opus / OGG" else ""}"><div class="spread"><div class="t">{n}</div>{pill("De serie", "")}</div><div class="s">{d}</div></div>'
                  for n, d in [("CrossVoice Overlay", ".cvo · audio Opus"), ("WAV 48 kHz", "Sin pérdida · mono"), ("FLAC", "Sin pérdida · mono"), ("Opus / OGG", "Ligero · parámetros de Overlay")])
    body = header("GESTIÓN GLOBAL", "Perfiles de exportación", "Cómo salen tus clips hacia Overlay u otras aplicaciones.", btn("Nuevo perfil", "primary", "plus"))
    body += f"""<div style="display:grid;grid-template-columns:340px 1fr;gap:18px;margin-top:22px;flex:1;min-height:0"><div class="panel"><div class="list">{lst}</div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px"><div class="spread"><h2>Opus / OGG</h2>{btn("Duplicar para personalizar", icon="layers")}</div>
<div class="small secondary">Perfil de serie: no se puede editar. Duplica para cambiar el formato o la calidad.</div>
<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:14px"><div><div class="label">Destino</div><div class="field">Carpeta de audio</div></div><div><div class="label">Formato</div><div class="field">Opus (.ogg)</div></div><div><div class="label">Calidad</div><div class="field">La misma que Overlay</div></div></div>
<div><div class="label">Nombres de archivo</div><div class="field">Personaje_categoríaN_texto.ogg · por ejemplo Mando_follow21_stay_close.ogg</div></div>
<div><div class="label">Catálogo</div><div class="row"><span class="chip on">JSON</span><span class="chip on">CSV</span></div><div class="small muted" style="margin-top:8px">Archivo, personaje, categoría, texto, traducción, fuente, inicio y fin, duración, aprobación, modelo, fecha y huella.</div></div></div></div>"""
    page("10-perfiles-exportacion-A", body, side=sidebar("exports"), tip="Los perfiles sirven para todos los proyectos.", status="CrossVoice Clipper · Gestión global")


for build in (projects_a, projects_b, overview_a, overview_b, sources_a, sources_b, voices_a, voices_b, extraction_a, extraction_b,
              review_a, review_b, library_a, library_b, categories_a, categories_b, models_a, models_b, export_profiles):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
