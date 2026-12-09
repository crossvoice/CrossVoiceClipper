"""Generate the S1 (model hosting and provisioning) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S1 needs: the global Models page (21), the first-start model step (22)
and the typed problems of this slice (23). Numbering continues S0's 11-18. Pages share
docs/design/visual-system/clipper.css, the approved S0 additions (s0.css) and this folder's
s1.css. Interface copy is Spanish (my language). The screens I chose
(21 A, 22 B/B2, 23 A1/A2, D65) and the states sheet are redrawn with option B's engine, the
model catalog sizes and D66; the screens not kept keep the illustrative data they were
proposed with.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css", "../s1.css"]
VERSION = "0.2.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "report": '<circle cx="12" cy="12" r="9"/><path d="M12 7v6M12 16.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "voice": '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8"/><path d="M16 16.5h.5"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "download": '<path d="M12 3v12M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "gpu": '<rect x="3" y="7" width="18" height="10" rx="2"/><circle cx="9" cy="12" r="2.5"/><circle cx="16" cy="12" r="2.5"/>',
    "spark": '<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/>',
    "pause": '<path d="M9 5v14M15 5v14"/>',
    "fileplus": '<path d="M7 3h7l5 5v13H7z"/><path d="M14 3v5h5"/><path d="M13 11v6M10 14h6"/>',
    "chevron": '<path d="M6 9l6 6 6-6"/>',
    "wifioff": '<path d="M2 8.5a15 15 0 0 1 20 0M5 12a10 10 0 0 1 14 0M8.5 15.5a5 5 0 0 1 7 0"/><path d="M12 19h.01"/><path d="M3 3l18 18"/>',
    "loader": '<path d="M12 3a9 9 0 1 0 9 9"/>',
    "shield": '<path d="M12 3l8 3v6c0 4.5-3.4 8-8 9-4.6-1-8-4.5-8-9V6z"/><path d="M8.5 12l2.5 2.5 4.5-5"/>',
    "engine": '<circle cx="12" cy="12" r="3"/><path d="M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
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


# Global navigation as the S1 candidate would have it: Modelos is now built; Categorías,
# Exportación and Informes stay grey until their slices (S2, S8, S10).
NAV = [
    ("projects", "grid", "Proyectos", True),
    ("categories", "tag", "Categorías", False),
    ("models", "chip", "Modelos", True),
    ("exports", "export", "Exportación", False),
    ("settings", "sliders", "Ajustes", True),
]


def sidebar(active="models", first_start=False, models_progress=None):
    items = ""
    for key, icon, label, built in NAV:
        cls = []
        if key == active:
            cls.append("on")
        if first_start or not built:
            cls.append("disabled")
        extra = ""
        if key == "models" and models_progress is not None:
            extra = (f'<span class="prog">{models_progress} %</span>'
                     f'<span class="mini"><i style="width:{models_progress}%"></i></span>')
        items += f'<a class="{" ".join(cls)}">{ic(icon)}{label}{extra}</a>'
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a class="disabled">{ic("report")}Informes</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def page(name, body, *, side=None, tip="", status="CrossVoice Clipper · Gestión global", overlay=""):
    side = side if side is not None else sidebar()
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{side}<main class="content" style="position:relative">{body}</main></div>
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


def header(eyebrow, title, subtitle, actions=""):
    return (f'<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1>'
            f'<p class="subtitle">{subtitle}</p></div><div class="row" style="margin-top:20px">{actions}</div></div>')


# ================================================================= illustrative data
GPU = "NVIDIA GeForce RTX 5090 · 32 GB"
MODELS_DIR = "C:\\Usuarios\\…\\AppData\\Local\\CrossVoiceClipper\\Modelos"
QWEN_DESC = "Ligero y preciso para clasificar frases cortas y traducirlas."
GEMMA_DESC = "Más grande y más lento; puede acertar más con frases ambiguas."
# Audio models are fixed by the Clipper version (D44): 1,6 + 0,1 + 0,4 = 2,1 GB.
AUDIO = [
    ("wave", "Transcripción", "Convierte el habla en texto con sus tiempos", "1,6 GB"),
    ("voice", "Reconocimiento de voces", "Distingue quién habla", "0,1 GB"),
    ("spark", "Sonidos especiales", "Risas, gritos, llantos y esfuerzos", "0,4 GB"),
]
# First start: the three audio models plus Qwen 3.5 4B (2,6 GB) = 4,7 GB. Disk C: 812 GB free.
TOTAL = "4,7 GB"
FREE = "812 GB"

# Redraw of the chosen screens (21 A, 22 B/B2, 23 A1/A2) after D63-D66. Option B adds the
# Python inference engine to the first-start download: 3,7 + 1,6 + 0,1 + 0,4 + 2,6 = 8,4 GB
# to download (model catalog), about 13 GB on disk once installed. Qwen 3.5 4B uses ≈ 3,3 GB of GPU
# memory, as measured. The screens not kept keep the data they were proposed with.
B_TOTAL = "8,4 GB"
B_ON_DISK = "≈ 13 GB"
B_STORED = "≈ 13 GB"
QWEN_GPU = "≈ 3,3 GB"
ENGINE_DESC = "Ejecuta los modelos en tu tarjeta gráfica · se instala una vez"
QWEN_ROW_DESC = f"Clasifica y traduce las frases · usa {QWEN_GPU} de memoria de GPU"
B_SUBTITLE = ("Clipper trabaja sin conexión: el motor y los modelos se descargan una vez, se comprueban "
              "y se guardan en tu equipo.")
B_HEAD = "<tr><th>Descarga</th><th>Tamaño</th><th>Progreso</th><th>Estado</th></tr>"


def b_totals(free=FREE, free_cls=""):
    return (f'<span>Descarga {B_TOTAL} · ocupa {B_ON_DISK}</span><span class="row" style="gap:6px">{ic("drive", SECONDARY, 14)}'
            f'<span class="{free_cls}">Disco C: · {free} libres</span></span>')


# ================================================================= active model strip (21 A, sheet)
def active_strip(state, margin="22px 0 20px", fixed=False):
    """The hero strip with the active LLM in one of its four states. `fixed` keeps the
    columns aligned when several strips are stacked (the states sheet)."""
    name, sub = "Qwen 3.5 4B · Q4_K_S", "Clasifica y traduce las frases de todos los proyectos"
    cls = "panel hero"
    if state == "idle":
        mem = (f'<div class="spread small"><span class="secondary">Memoria de GPU</span><span class="secondary">○ Sin cargar</span></div>'
               f'<div class="bar" style="margin:7px 0 5px"><i style="width:0%"></i></div>'
               f'<div class="small secondary">Se carga al empezar una extracción</div>')
        actions = btn("Cargar ahora")
    elif state == "loading":
        mem = (f'<div class="spread small"><span class="secondary">Memoria de GPU</span><span class="state-info">● Cargando…</span></div>'
               f'<div class="bar" style="margin:7px 0 5px"><i style="width:65%"></i></div>'
               f'<div class="small secondary">2,1 de 3,3 GB</div>')
        actions = btn("Cancelar")
    elif state == "loaded":
        mem = (f'<div class="spread small"><span class="secondary">Memoria de GPU</span><span class="state-ok">● Cargado</span></div>'
               f'<div class="bar" style="margin:7px 0 5px"><i style="width:10%"></i></div>'
               f'<div class="small secondary">3,3 GB de 32 GB</div>')
        actions = btn("Liberar memoria")
    else:  # failed
        cls = "panel hero err"
        name, sub = "Gemma 4 12B QAT · importado", "Necesita ≈ 9,5 GB de memoria de GPU y hay 6,2 GB libres"
        mem = (f'<div class="spread small"><span class="secondary">Memoria de GPU</span><span class="state-err">✕ No se pudo cargar</span></div>'
               f'<div class="bar err" style="margin:7px 0 5px"><i style="width:0%"></i></div>'
               f'<div class="small secondary">Otras aplicaciones usan el resto</div>')
        actions = btn("Usar Qwen 3.5 4B", "accent-outline") + btn("Reintentar", icon="refresh")
    icon = ic("alert", "#FF7772", 28) if state == "failed" else ic("gpu", ACCENT, 28)
    mem_w = 270 if fixed else 220
    act = 'style="gap:8px;width:340px;justify-content:flex-end"' if fixed else 'style="gap:8px"'
    return f"""<div class="{cls}" style="margin:{margin};padding:14px 18px"><div class="spread">
<div class="row" style="gap:14px">{icon}<div><div class="small secondary">MODELO DE LENGUAJE ACTIVO</div><h3>{name}</h3>
<div class="small secondary" style="margin-top:2px">{sub}</div></div></div>
<div class="row" style="gap:30px"><div><div class="small secondary">Tarjeta gráfica</div><div>{GPU}</div></div>
<div style="width:{mem_w}px;white-space:nowrap">{mem}</div><div class="row" {act}>{actions}</div></div></div></div>"""


# ================================================================= 21 Models page
def models_a():
    body = header("GESTIÓN GLOBAL", "Modelos",
                  "Con ellos Clipper transcribe, reconoce las voces y clasifica los clips. Valen para todos los proyectos.")
    body += active_strip("loaded")
    qwen = f"""<div class="card on" style="flex-direction:column;gap:9px">
<div class="spread"><div class="row">{ic("chip", ACCENT, 22)}<h3>Qwen 3.5 4B</h3></div>{pill("Recomendado", "info")}</div>
<div class="small secondary">{QWEN_DESC}</div>
<div class="spread small"><span class="secondary">Archivo</span><span>2,6 GB</span></div>
<div class="spread small"><span class="secondary">Memoria de GPU</span><span>{QWEN_GPU}</span></div>
<div class="row" style="margin-top:auto;min-height:32px">{pill("✓ Activo", "ok")}<span class="small secondary">Comprobado</span></div></div>"""
    imported = f"""<div class="card" style="flex-direction:column;gap:9px">
<div class="row">{ic("chip", SECONDARY, 22)}<h3>Gemma 4 12B QAT · importado</h3></div>
<div class="row" style="gap:10px">{pill("No probado por CrossVoice", "warn")}<span class="small secondary">Desde D:\\IA\\Modelos</span></div>
<div class="spread small"><span class="secondary">Archivo</span><span>6,5 GB</span></div>
<div class="spread small"><span class="secondary">Memoria de GPU</span><span>≈ 9,5 GB</span></div>
<div class="row" style="margin-top:auto">{btn("Usar", "compact accent-outline", "check")}{btn("Quitar", "compact danger", "trash")}</div></div>"""
    imp = f"""<div class="tile-dashed"><div class="row">{ic("fileplus", SECONDARY, 22)}<h3>¿Ya tienes otro modelo?</h3></div>
<div class="small secondary">Usa un modelo de lenguaje que ya esté en tu equipo. El equipo de CrossVoice no lo ha probado, así que los resultados pueden variar.</div>
<div style="margin-top:4px">{btn("Importar modelo…", "compact", "fileplus")}</div></div>"""
    body += f"""<div class="spread" style="margin-bottom:12px"><h2>Modelo de lenguaje</h2><span class="small secondary">Se usa uno a la vez · el equipo de CrossVoice recomienda los que ha probado</span></div>
<div style="display:grid;grid-template-columns:repeat(3,1fr);gap:16px">{qwen}{imported}{imp}</div>"""
    included = [("engine", "Motor de los modelos", "Ejecuta los modelos en tu tarjeta gráfica", "3,7 GB")] + AUDIO
    tiles = "".join(
        f'<div class="panel raised tight"><div class="spread"><div class="row">{ic(i, ACCENT)}<b style="font-weight:600">{t}</b></div><span class="small">{s}</span></div>'
        f'<div class="small secondary" style="margin-top:4px">{d}</div><div class="small state-ok" style="margin-top:8px">✓ Verificado</div></div>'
        for i, t, d, s in included)
    body += f"""<div class="panel" style="margin-top:18px;padding:14px 18px"><div class="spread"><div><h3>Incluido con esta versión de Clipper</h3>
<div class="small secondary" style="margin-top:2px">El motor y los modelos de audio llegan y se actualizan con cada versión de CrossVoice Clipper; no hace falta elegirlos. Tamaños de descarga.</div></div>{pill("✓ 4 verificados", "ok")}</div>
<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:14px;margin-top:12px">{tiles}</div></div>"""
    body += f"""<div class="panel tight" style="margin-top:16px;padding:9px 14px"><div class="spread"><div class="row" style="gap:10px">{ic("folder", ACCENT)}
<span class="small secondary">Se guardan en</span><span style="font-size:13px">{MODELS_DIR}</span></div>
<div class="row" style="gap:16px"><span class="small secondary">Ocupan {B_STORED} · disco C: con {FREE} libres</span>{btn("Abrir en el Explorador", "compact", "external")}</div></div></div>"""
    page("21-modelos-A-tarjetas", body,
         tip="Cambiar de modelo no reclasifica nada solo: los clips pendientes quedan marcados con su modelo.")


def models_b():
    body = header("GESTIÓN GLOBAL", "Modelos",
                  "Con ellos Clipper transcribe, reconoce las voces y clasifica los clips. Valen para todos los proyectos.")
    llm_rows = f"""<tr class="group"><td colspan="4">MODELO DE LENGUAJE · SE USA UNO A LA VEZ</td></tr>
<tr class="on"><td><div class="row">{ic("chip", ACCENT, 18)}<div><div style="font-weight:600;font-size:14px">Qwen 3.5 4B · Q4_K_S</div><div class="small secondary">Recomendado · ligero y preciso</div></div></div></td>
<td class="num">2,6 GB</td><td class="num">≈ 4,8 GB</td><td>{pill("● Activo · cargando", "info")}</td></tr>
<tr><td><div class="row">{ic("chip", ACCENT, 18)}<div><div style="font-weight:600;font-size:14px">Gemma 4 12B QAT</div><div class="small state-warn">Más pesado · más lento</div></div></div></td>
<td class="num">6,5 GB</td><td class="num">≈ 9,5 GB</td><td>{btn("Descargar", "compact", "download")}</td></tr>"""
    audio_rows = "".join(
        f'<tr><td><div class="row">{ic(i, ACCENT, 18)}<div><div style="font-weight:600;font-size:14px">{t}</div><div class="small secondary">{d}</div></div></div></td>'
        f'<td class="num">{s}</td><td class="muted">—</td><td>{pill("✓ Verificado", "ok")}</td></tr>'
        for i, t, d, s in AUDIO)
    head = "<tr><th>Modelo</th><th>Archivo</th><th>Memoria de GPU</th><th style='width:190px'>Estado</th></tr>"
    left = f"""<div class="panel" style="padding:6px 8px;display:flex;flex-direction:column"><table>{head}{llm_rows}
<tr class="group"><td colspan="4">MODELOS DE AUDIO · LOS FIJA ESTA VERSIÓN DE CLIPPER</td></tr>{audio_rows}</table>
<div class="small muted" style="margin:auto 10px 8px">4 de 5 modelos en el equipo · 4,7 GB. Los modelos de audio se actualizan con Clipper.</div></div>"""
    side = f"""<div class="panel" style="display:flex;flex-direction:column;gap:13px">
<div class="row" style="gap:12px"><div class="mtile">{ic("chip", ACCENT, 24)}</div><div><h3>Qwen 3.5 4B · Q4_K_S</h3>
<div class="row" style="gap:6px;margin-top:5px">{pill("Recomendado", "info")}{pill("✓ Activo", "ok")}</div></div></div>
<div class="small secondary">Clasifica y traduce las frases de todos los proyectos. {QWEN_DESC}</div>
<div class="kv"><span class="k">Archivo</span><span>2,6 GB · <span class="state-ok">✓ comprobado</span></span><span class="k">Memoria de GPU</span><span>≈ 4,8 GB</span>
<span class="k">Tarjeta gráfica</span><span>{GPU}</span></div>
<div class="panel raised tight"><div class="spread small"><span class="state-info">● Cargando en la tarjeta gráfica…</span><span class="secondary">3,1 de 4,8 GB</span></div>
<div class="bar" style="margin:8px 0 10px"><i style="width:65%"></i></div><div class="row">{btn("Cancelar", "compact")}<span class="small muted">Cuando termine, podrás liberar la memoria.</span></div></div>
<div class="divider" style="margin:2px 0"></div>
<div><div class="label">Carpeta de modelos</div><div class="panel raised tight"><div class="row" style="gap:8px;align-items:flex-start">{ic("folder", ACCENT)}<span style="font-size:13px;overflow-wrap:anywhere">{MODELS_DIR}</span></div></div></div>
<div class="kv"><span class="k">En el equipo</span><span>4,7 GB</span><span class="k">Disco C:</span><span>{FREE} libres</span></div>
<div class="row" style="margin-top:auto">{btn("Abrir en el Explorador", icon="external")}</div></div>"""
    body += f"""<div style="display:grid;grid-template-columns:1fr 390px;gap:18px;flex:1;min-height:0;margin-top:24px">{left}{side}</div>"""
    page("21-modelos-B-lista-y-detalle", body,
         tip="Selecciona un modelo para ver su detalle; el activo se carga en la tarjeta gráfica cuando hace falta.")


def models_c():
    def row(lead, title, desc, control):
        return (f'<div class="setting-row"><span style="display:flex;justify-content:center">{lead}</span><div><div style="font-weight:600">{title}</div>'
                f'<div class="small secondary" style="margin-top:3px">{desc}</div></div><div class="row">{control}</div></div>')

    def group(title, rows, note=""):
        n = f'<span class="small secondary" style="letter-spacing:0;font-weight:400;margin-left:8px">{note}</span>' if note else ""
        return (f'<div class="small muted" style="margin:18px 0 8px 2px;letter-spacing:.06em;font-weight:600">{title}{n}</div>'
                f'<div class="panel" style="padding:0">{rows}</div>')

    body = header("GESTIÓN GLOBAL", "Modelos",
                  "Con ellos Clipper transcribe, reconoce las voces y clasifica los clips. Valen para todos los proyectos.")
    llm = (row('<span class="rdot on"></span>', f'Qwen 3.5 4B · Q4_K_S &nbsp;{pill("Recomendado", "info")}',
               f"2,6 GB · usa ≈ 4,8 GB de memoria de GPU · {QWEN_DESC.lower()}", pill("✓ Activo", "ok"))
           + row('<span class="rdot"></span>', f'Gemma 4 12B QAT &nbsp;{pill("Más pesado", "warn")}',
                 f"6,5 GB · usa ≈ 9,5 GB de memoria de GPU · {GEMMA_DESC.lower()}", btn("Descargar y usar", icon="download"))
           + row(ic("gpu", ACCENT, 20), 'En la tarjeta gráfica: <span class="secondary" style="font-weight:400">○ Sin cargar</span>',
                 f'Se carga al empezar una extracción · {GPU} · <span class="state-ok">compatible</span>',
                 btn("Cargar ahora")))
    audio = row(ic("wave", ACCENT, 20), "Transcripción, reconocimiento de voces y sonidos especiales",
                "Los fija esta versión de Clipper y se actualizan con ella · 2,1 GB",
                pill("✓ 3 verificados", "ok") + btn("Comprobar de nuevo", icon="refresh"))
    store = (row(ic("folder", ACCENT, 20), "Carpeta de modelos", MODELS_DIR, btn("Abrir en el Explorador", icon="external"))
             + row(ic("drive", ACCENT, 20), "Espacio", f"4,7 GB en modelos · disco C: con {FREE} libres", ""))
    body += f"""<div style="width:1000px;margin-top:6px">
{group("MODELO DE LENGUAJE", llm, "· elige uno; el elegido se descarga si hace falta y pasa a ser el activo")}
{group("MODELOS DE AUDIO", audio)}
{group("ALMACENAMIENTO", store)}</div>"""
    page("21-modelos-C-filas", body,
         tip="Al elegir otro modelo, los clips pendientes conservan el modelo que los clasificó.")


def models_states():
    states = [
        ("idle", "Sin cargar", "Descargado y comprobado, pero no ocupa memoria de GPU. Se carga solo al empezar una extracción, o con «Cargar ahora»."),
        ("loading", "Cargando", "Pasa a la tarjeta gráfica; tarda unos segundos. «Cancelar» lo deja sin cargar."),
        ("loaded", "Cargado", "Listo para clasificar. «Liberar memoria» devuelve la memoria de GPU, por ejemplo antes de jugar; se vuelve a cargar cuando haga falta."),
        ("failed", "No se pudo cargar", "Error en la acción de cargar (patrón de S0): dice por qué y propone el modelo recomendado, más ligero. El detalle técnico va al diagnóstico."),
    ]
    strips = "".join(
        f'<div><div class="state-cap"><b>{t}</b><span>{d}</span></div>{active_strip(s, margin="0", fixed=True)}</div>' for s, t, d in states)
    body = f"""<div class="eyebrow">21 · MODELOS · PARA LAS TRES ALTERNATIVAS</div><h1>Los cuatro estados del modelo de lenguaje activo</h1>
<div class="lead">El mismo modelo pasa por estos estados. Se dibujan con la franja de 21 A; 21 B los muestra en su panel lateral y 21 C en la fila «En la tarjeta gráfica».
Decidido (D66): el modelo se carga al empezar una extracción o con «Cargar ahora», y sigue cargado hasta «Liberar memoria» o hasta cerrar Clipper.</div>
<div class="states">{strips}</div>"""
    sheet("21-modelos-estados-del-modelo-activo", body)


# ================================================================= 22 First-start model step
def first_start(inner, subtitle="Clipper trabaja sin conexión: estos modelos se descargan una vez, se comprueban y se guardan en tu equipo.",
                pad="30px 34px"):
    return f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel" style="width:1000px;padding:{pad}">
<div class="spread"><div class="eyebrow" style="color:#58A6FF">PRIMER INICIO · PASO 2 DE 2</div><div class="progress-steps"><i class="on"></i><i class="on"></i></div></div>
<h1 style="font-size:32px;margin:8px 0 6px">Descarga los modelos</h1>
<p class="subtitle">{subtitle}</p>
{inner}</div></div>"""


def gpu_line(free=FREE, free_cls="", gpu=GPU, gpu_state='<span class="state-ok">compatible</span>', gpu_icon=ACCENT, totals=None):
    if totals is None:
        totals = (f'<span>Total {TOTAL}</span><span class="row" style="gap:6px">{ic("drive", SECONDARY, 14)}'
                  f'<span class="{free_cls}">Disco C: · {free} libres</span></span>')
    return (f'<div class="spread" style="margin:20px 0 8px"><div class="row">{ic("gpu", gpu_icon, 22)}<span>{gpu} · {gpu_state}</span></div>'
            f'<div class="row small secondary" style="gap:16px">{totals}</div></div>')


# Moment 1: the audio models are verified one after the other, special sounds is at 72 %
# (0,29 of 0,4 GB) and Qwen waits. Downloaded 1,6 + 0,1 + 0,29 = 2,0 of 4,7 GB = 42 %.
STEP_ROWS = [
    ("wave", "Transcripción", "Convierte el habla en texto con sus tiempos", "1,6 GB", 100, "ok", "✓ Verificado"),
    ("voice", "Reconocimiento de voces", "Distingue quién habla", "0,1 GB", 100, "ok", "✓ Verificado"),
    ("spark", "Sonidos especiales", "Risas, gritos, llantos y esfuerzos", "0,4 GB", 72, "info", "● Descargando 72 %"),
    ("chip", "Qwen 3.5 4B · recomendado", "Clasifica y traduce las frases · usa ≈ 4,8 GB de memoria de GPU", "2,6 GB", 0, "", "En espera"),
]


def step_row(icon, title, desc, size, pct, kind, state, *, bar_kind=None, state_html=None, flat=False):
    bk = bar_kind if bar_kind is not None else ("ok" if kind == "ok" else "")
    st = state_html if state_html is not None else (pill(state, kind) if kind else f'<span class="secondary small">{state}</span>')
    return (f'<tr class="{"flat" if flat else ""}"><td><div class="row">{ic(icon, ACCENT)}<span style="font-weight:600">{title}</span></div>'
            f'<div class="small secondary" style="margin-left:26px">{desc}</div></td><td class="num">{size}</td>'
            f'<td style="width:240px"><div class="bar {bk}"><i style="width:{pct}%"></i></div></td><td style="width:200px">{st}</td></tr>')


STEP_HEAD = "<tr><th>Modelo</th><th>Tamaño</th><th>Progreso</th><th>Estado</th></tr>"


def step_table(rows_html, head=STEP_HEAD, cls=""):
    c = f' class="{cls}"' if cls else ""
    return f'<table{c}>{head}{rows_html}</table>'


def total_line(done="2,0", pct=42, left="quedan unos 3 min", extra="", total=TOTAL):
    return (f'<div class="spread small" style="margin-top:12px"><span class="secondary">Descargado {done} de {total} · {pct} % · {left}</span>{extra}</div>')


# 22 B moment: the engine is verified and transcription is at 25 % (0,4 of 1,6 GB).
# Downloaded 3,7 + 0,4 = 4,1 of 8,4 GB = 49 %.
B_STEP_ROWS = [
    ("engine", "Motor de los modelos", ENGINE_DESC, "3,7 GB", 100, "ok", "✓ Verificado"),
    ("wave", "Transcripción", "Convierte el habla en texto con sus tiempos", "1,6 GB", 25, "info", "● Descargando 25 %"),
    ("voice", "Reconocimiento de voces", "Distingue quién habla", "0,1 GB", 0, "", "En espera"),
    ("spark", "Sonidos especiales", "Risas, gritos, llantos y esfuerzos", "0,4 GB", 0, "", "En espera"),
    ("chip", "Qwen 3.5 4B · recomendado", QWEN_ROW_DESC, "2,6 GB", 0, "", "En espera"),
]


def download_a():
    rows = "".join(step_row(*r) for r in STEP_ROWS)
    inner = gpu_line() + step_table(rows) + total_line()
    inner += f"""<div class="spread" style="margin-top:22px"><span class="small muted" style="max-width:520px">«Continuar» se activa cuando los cuatro modelos estén comprobados. Si cierras Clipper, la descarga sigue donde se quedó al volver.</span>
<div class="row">{btn("Atrás")}{btn("Continuar", "primary disabled", "arrow")}</div></div>"""
    page("22-descarga-A-espera", first_start(inner), side=sidebar(None, first_start=True),
         tip="Si se corta la conexión, la descarga continúa donde se quedó.", status="CrossVoice Clipper · Primer inicio")


def download_b():
    rows = "".join(step_row(*r) for r in B_STEP_ROWS)
    inner = gpu_line(totals=b_totals()) + step_table(rows, B_HEAD) + total_line("4,1", 49, "quedan unos 6 min", total=B_TOTAL)
    inner += f"""<div class="panel raised tight" style="margin-top:16px"><div class="row" style="gap:10px;align-items:flex-start">{ic("info", ACCENT, 18)}
<div class="small secondary">No hace falta esperar: la descarga continúa mientras usas Clipper, y su progreso se ve en <b style="color:#F4F1EB;font-weight:600">Modelos</b>, en el menú lateral.
Ya puedes crear proyectos; para extraer clips harán falta el motor y los cuatro modelos.</div></div></div>
<div class="spread" style="margin-top:20px"><span class="small muted">El modelo de lenguaje se puede cambiar más tarde en Modelos.</span>
<div class="row">{btn("Atrás")}{btn("Continuar", "primary", "arrow")}</div></div>"""
    page("22-descarga-B-segundo-plano", first_start(inner, B_SUBTITLE, pad="26px 34px"), side=sidebar(None, first_start=True),
         tip="Si se corta la conexión, la descarga continúa donde se quedó.", status="CrossVoice Clipper · Primer inicio")


def download_b2():
    """After «Continuar» in 22 B: the projects page with no projects (12 B, D59) while the
    download goes on. Moment 2: transcription at 1,1 of 1,6 GB; 3,7 + 1,1 = 4,8 of 8,4 GB = 57 %."""
    head = "<tr><th>Proyecto</th><th>Fuentes</th><th>Voces</th><th>Clips</th><th>Por revisar</th><th>Estado</th><th>Actividad</th></tr>"
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.")
    body += f"""<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0;margin-top:26px">
<div class="panel" style="padding:6px 8px;display:flex;flex-direction:column"><table>{head}</table>
<div style="flex:1;display:flex;align-items:center;justify-content:center"><div style="width:560px;display:flex;flex-direction:column;gap:12px">
<h2 style="font-size:24px">Todavía no hay proyectos</h2><p class="subtitle">Escribe un nombre para crear el primero. Después podrás añadirle fuentes.</p>
<div class="row" style="margin-top:6px"><div class="field focus grow">Mandalorian<span class="caret"></span></div>{btn("Crear proyecto", "primary", "plus")}</div>
<div class="small muted">Intro para crear · el nombre se puede cambiar después</div>
<div class="inline info" style="margin-top:10px">{ic("download", ACCENT, 18)}<div><div class="t">El motor y los modelos se están descargando · 57 %</div>
<div class="s">Ya puedes crear proyectos y añadirles fuentes. Para extraer clips hará falta que terminen.</div></div></div></div></div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px"><h3>Tu biblioteca</h3>
<div class="panel raised tight"><div class="row" style="gap:8px;align-items:flex-start">{ic("folder", ACCENT)}<span>Documentos\\CrossVoice Clipper\\Biblioteca</span></div></div>
<div class="kv"><span class="k">Proyectos</span><span>0</span><span class="k">Espacio usado</span><span>0 KB</span><span class="k">Disco C:</span><span>{FREE} libres</span></div>
<div class="divider" style="margin:2px 0"></div><div class="row">{btn("Abrir en el Explorador", icon="external")}</div>
<div style="margin-top:auto" class="small muted">La carpeta se cambia en Ajustes.</div></div></div>"""
    callout = """<div class="tooltip" style="left:184px;top:234px">Descargando el motor y los modelos · 4,8 de 8,4 GB · quedan unos 5 min</div>"""
    page("22-descarga-B2-proyectos-mientras-descarga", body, side=sidebar("projects", models_progress=57), overlay=callout,
         tip="El progreso de la descarga se ve en «Modelos», en el menú lateral.",
         status="CrossVoice Clipper · Descargando modelos 57 %")


def download_c():
    inner = gpu_line()
    inner += f"""<div class="panel raised" style="padding:18px 20px;margin-top:8px">
<div class="spread"><div class="row" style="gap:12px">{ic("download", ACCENT, 24)}<div><div style="font-weight:600;font-size:16px">Descargando 4 modelos</div>
<div class="small secondary">Transcripción, reconocimiento de voces, sonidos especiales y Qwen 3.5 4B (recomendado)</div></div></div>
<div style="font-size:26px;font-weight:700">42 %</div></div>
<div class="bar thick" style="margin:14px 0 8px"><i style="width:42%"></i></div>
<div class="spread small"><span class="secondary">2,0 de {TOTAL} · quedan unos 3 min</span><span class="secondary">2 de 4 comprobados</span></div>
<div class="divider"></div>
<div class="spread"><div class="row small" style="gap:18px"><span class="state-ok">✓ Transcripción</span><span class="state-ok">✓ Voces</span>
<span class="state-info">● Sonidos especiales 72 %</span><span class="muted">○ Qwen 3.5 4B</span></div>
<span class="row link" style="gap:4px;font-size:13px">Ver detalle {ic("chevron", ACCENT, 14)}</span></div></div>
<div class="small muted" style="margin-top:12px">Qwen 3.5 4B usará ≈ 4,8 GB de memoria de GPU al clasificar. Puedes cambiarlo más tarde en Modelos.</div>
<div class="spread" style="margin-top:24px"><span class="small muted" style="max-width:520px">«Continuar» se activa cuando los cuatro modelos estén comprobados. Si cierras Clipper, la descarga sigue donde se quedó al volver.</span>
<div class="row">{btn("Atrás")}{btn("Continuar", "primary disabled", "arrow")}</div></div>"""
    page("22-descarga-C-progreso-total", first_start(inner), side=sidebar(None, first_start=True),
         tip="«Ver detalle» muestra cada modelo con su tamaño y su comprobación.", status="CrossVoice Clipper · Primer inicio")


# ================================================================= 23 Problems
# Moment 3 (in context): the three audio models were downloaded; special sounds failed its
# check and was deleted; Qwen stopped at 1,1 of 2,6 GB when the connection dropped.
# Downloaded and kept: 1,6 + 0,1 + 1,1 = 2,8 of 4,7 GB = 60 %.
def problem_rows(inline):
    rows = step_row(*STEP_ROWS[0]) + step_row(*STEP_ROWS[1])
    sounds_state = (f'<div class="row" style="gap:8px"><span class="pill err">✕ No pasó la comprobación</span></div>' if not inline
                    else f'<span class="pill err">✕ No pasó la comprobación</span>')
    qwen_state = '<span class="pill warn">⏸ En pausa · sin conexión</span>'
    if not inline:
        rows += step_row("spark", "Sonidos especiales", '<span class="state-err">El archivo no era correcto y se ha borrado</span>', "0,4 GB", 0, "err", "",
                         bar_kind="err", state_html=f'<div class="row" style="gap:6px">{pill("✕ Falló", "err")}{btn("Reintentar", "compact", "refresh")}</div>')
        rows += step_row("chip", "Qwen 3.5 4B · recomendado", "Clasifica y traduce las frases · usa ≈ 4,8 GB de memoria de GPU", "2,6 GB", 42, "warn", "",
                         bar_kind="warn", state_html=qwen_state)
        return rows
    rows += step_row("spark", "Sonidos especiales", "Risas, gritos, llantos y esfuerzos", "0,4 GB", 0, "err", "",
                     bar_kind="err", state_html=sounds_state, flat=True)
    rows += f"""<tr class="under"><td colspan="4"><div class="inline err" style="margin-left:26px">{ic("alert", "#FF7772", 18)}<div class="grow">
<div class="t">El archivo descargado no es correcto y se ha borrado</div><div class="s">Vuelve a descargarlo. Si se repite, el diagnóstico tiene los detalles.</div></div>
{btn("Reintentar", "compact", "refresh")}<span class="link" style="align-self:center">Detalles</span></div></td></tr>"""
    rows += step_row("chip", "Qwen 3.5 4B · recomendado", "Clasifica y traduce las frases · usa ≈ 4,8 GB de memoria de GPU", "2,6 GB", 42, "warn", "",
                     bar_kind="warn", state_html=qwen_state, flat=True)
    rows += f"""<tr class="under"><td colspan="4"><div class="inline warn" style="margin-left:26px">{ic("wifioff", "#E7BF70", 18)}<div class="grow">
<div class="t">Se ha perdido la conexión</div><div class="s">La descarga seguirá sola donde se quedó (1,1 de 2,6 GB) en cuanto vuelva. Reintento automático en 20 s.</div></div>
{btn("Reintentar ahora", "compact", "refresh")}</div></td></tr>"""
    return rows


# 23 A1 moment, redrawn on 22 B (D65): the engine, transcription and voices are verified;
# special sounds failed its check and was deleted; Qwen stopped at 1,1 of 2,6 GB when the
# connection dropped. Kept 3,7 + 1,6 + 0,1 + 1,1 = 6,5 of 8,4 GB = 77 %.
def problem_rows_a():
    rows = step_row(*B_STEP_ROWS[0])
    rows += step_row("wave", "Transcripción", "Convierte el habla en texto con sus tiempos", "1,6 GB", 100, "ok", "✓ Verificado")
    rows += step_row("voice", "Reconocimiento de voces", "Distingue quién habla", "0,1 GB", 100, "ok", "✓ Verificado")
    rows += step_row("spark", "Sonidos especiales", '<span class="state-err">El archivo no era correcto y se ha borrado</span>', "0,4 GB", 0, "err", "",
                     bar_kind="err", state_html=f'<div class="row" style="gap:6px">{pill("✕ Falló", "err")}{btn("Reintentar", "compact", "refresh")}</div>')
    rows += step_row("chip", "Qwen 3.5 4B · recomendado", QWEN_ROW_DESC, "2,6 GB", 42, "warn", "",
                     bar_kind="warn", state_html='<span class="pill warn">⏸ En pausa · sin conexión</span>')
    return rows


def problems_a1():
    banner = f"""<div class="banner warn" style="margin:14px 0 0"><span style="margin-top:1px">{ic("wifioff", "#E7BF70", 22)}</span><div class="grow">
<div class="t">Se ha perdido la conexión</div><div class="s">La descarga seguirá sola donde se quedó en cuanto vuelva la conexión. Reintento automático en 20 s.</div>
<div class="row" style="margin-top:10px">{btn("Reintentar ahora", "compact", "refresh")}<span class="link" style="margin-left:6px">Ver en el diagnóstico</span></div></div></div>"""
    inner = banner + gpu_line(totals=b_totals()) + step_table(problem_rows_a(), B_HEAD, "compact")
    inner += total_line("6,5", 77, "en pausa", total=B_TOTAL)
    inner += f"""<div class="spread" style="margin-top:16px"><span class="small muted">Puedes continuar: la descarga seguirá en segundo plano cuando vuelva la conexión.</span>
<div class="row">{btn("Atrás")}{btn("Continuar", "primary", "arrow")}</div></div>"""
    page("23-problemas-A1-aviso-y-estado", first_start(inner, B_SUBTITLE, pad="24px 34px"), side=sidebar(None, first_start=True),
         tip="Un aviso arriba es un problema de toda la descarga; un estado rojo en una fila, de ese modelo.",
         status="CrossVoice Clipper · Primer inicio")


def problems_b1():
    inner = gpu_line() + step_table(problem_rows(True))
    inner += total_line("2,8", 60, "en pausa")
    inner += f"""<div class="spread" style="margin-top:18px"><span class="small muted">«Continuar» se activa cuando los cuatro modelos estén comprobados.</span>
<div class="row">{btn("Atrás")}{btn("Continuar", "primary disabled", "arrow")}</div></div>"""
    page("23-problemas-B1-en-la-fila", first_start(inner), side=sidebar(None, first_start=True),
         tip="Cada problema aparece debajo de lo que afecta, con lo que puedes hacer.",
         status="CrossVoice Clipper · Primer inicio")


DIAG = [
    ("10:24", "err", "No se pudo cargar Gemma 4 12B QAT", "models.llm_load_failed"),
    ("10:23", "err", "No hay una tarjeta gráfica compatible", "models.gpu_unavailable"),
    ("10:21", "err", "Sonidos especiales no pasó la comprobación", "models.verification_failed"),
    ("10:19", "warn", "Descarga en pausa: sin conexión", "models.download_interrupted"),
    ("10:02", "err", "No hay espacio para los modelos en C:", "models.disk_space_insufficient"),
]
# 23 A2 (redrawn): the same events, with the disk-space message for option B's engine and models.
DIAG_A = DIAG[:4] + [("10:02", "err", "No hay espacio en C: para el motor y los modelos", "models.disk_space_insufficient")]
LEVEL = {"err": ("alert", "#FF7772"), "warn": ("alert", "#E7BF70"), "info": ("info", "#95939D")}


def diag_case(rows=DIAG):
    items = ""
    for i, (t, lvl, msg, code) in enumerate(rows):
        name, color = LEVEL[lvl]
        items += (f'<div class="item {"on" if i == 2 else ""}" style="display:grid;grid-template-columns:38px 18px 1fr auto;gap:8px;align-items:center;padding:4px 8px">'
                  f'<span class="small secondary">{t}</span><span style="display:flex">{ic(name, color, 14)}</span>'
                  f'<span style="font-size:12px;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">{msg}</span><span class="mono muted">{code}</span></div>')
    details = ("Código     models.verification_failed\n"
               "Modelo     sonidos-especiales · Clipper 0.2.0\n"
               "Esperado   SHA-256 4f1c…9a2e · obtenido b07d…13c5")
    return (f'<div class="case"><div class="ccap">6 · Diagnóstico<span>los cinco casos, con su código y detalles técnicos (D58)</span></div>'
            f'<div class="secwin" style="flex:1;display:flex;flex-direction:column;box-shadow:none"><div class="cap" style="height:28px"><span>Diagnóstico · CrossVoice Clipper</span><span>×</span></div>'
            f'<div style="padding:8px 10px;display:flex;flex-direction:column;gap:6px"><div class="list" style="gap:1px">{items}</div>'
            f'<div class="code" style="padding:6px 10px;line-height:1.45">{details}</div></div></div></div>')


def case(n, title, where, stage):
    return (f'<div class="case"><div class="ccap">{n} · {title}<span>{where}</span></div>'
            f'<div class="stage">{stage}</div></div>')


def mini_row(icon, title, size, pct, bar_kind, state_html, sub=""):
    s = f'<div class="small state-err" style="margin-left:26px;white-space:nowrap">{sub}</div>' if sub else ""
    return (f'<div style="display:grid;grid-template-columns:minmax(0,1fr) 56px 100px 230px;gap:12px;align-items:center;padding:6px 4px;border-top:1px solid #1d1d21">'
            f'<div><div class="row">{ic(icon, ACCENT)}<span style="font-weight:600;font-size:13px">{title}</span></div>{s}</div><span class="small">{size}</span>'
            f'<div class="bar {bar_kind}"><i style="width:{pct}%"></i></div><div class="row" style="gap:6px">{state_html}</div></div>')


def mini_card_gemma(extra):
    return (f'<div class="card" style="flex-direction:column;gap:6px;padding:10px 12px"><div class="spread"><div class="row">{ic("chip", ACCENT, 18)}'
            f'<b style="font-weight:600">Gemma 4 12B QAT</b><span class="small secondary">6,5 GB · ≈ 9,5 GB de memoria de GPU</span></div>{pill("Más pesado", "warn")}</div>{extra}</div>')


def problems_a2():
    space = (f'<div class="banner err" style="padding:10px 12px">{ic("alert", "#FF7772", 20)}<div class="grow"><div class="t" style="font-size:14px">No hay espacio suficiente en el disco C:</div>'
             f'<div class="s">Clipper necesita {B_ON_DISK} una vez instalado y quedan 3,1 GB libres. Libera al menos 10 GB y pulsa Reintentar.</div>'
             f'<div class="row" style="margin-top:8px">{btn("Reintentar", "compact", "refresh")}<span class="link">Ver en el diagnóstico</span></div></div></div>'
             + mini_row("engine", "Motor de los modelos", "3,7 GB", 0, "", '<span class="secondary small">En espera</span>'))
    conn = (f'<div class="banner warn" style="padding:10px 12px">{ic("wifioff", "#E7BF70", 20)}<div class="grow"><div class="t" style="font-size:14px">Se ha perdido la conexión</div>'
            f'<div class="s">La descarga seguirá sola donde se quedó en cuanto vuelva. Reintento automático en 20 s.</div>'
            f'<div class="row" style="margin-top:8px">{btn("Reintentar ahora", "compact", "refresh")}</div></div></div>'
            + mini_row("chip", "Qwen 3.5 4B", "2,6 GB", 42, "warn", '<span class="pill warn">⏸ En pausa · 1,1 de 2,6 GB</span>'))
    verify = (mini_row("spark", "Sonidos especiales", "0,4 GB", 0, "err", f'{pill("✕ Falló", "err")}{btn("Reintentar", "compact", "refresh")}',
                       sub="El archivo no era correcto y se ha borrado")
)
    gpu = (f'<div class="banner err" style="padding:10px 12px">{ic("gpu", "#FF7772", 20)}<div class="grow"><div class="t" style="font-size:14px">Clipper necesita una tarjeta gráfica compatible</div>'
           f'<div class="s">Necesita una NVIDIA GeForce RTX 3070 o superior. Si ya tienes una, instala o actualiza su controlador y reinicia Clipper.</div></div></div>'
           f'<div class="row small" style="gap:8px;padding:2px 4px">{ic("gpu", "#FF7772")}<span>Adaptador de pantalla básico de Microsoft · <span class="state-err">no compatible</span></span></div>')
    load = (f'<div class="panel hero err" style="padding:10px 12px"><div class="spread"><div class="row" style="gap:10px">{ic("alert", "#FF7772", 22)}<div>'
            f'<div class="small secondary">MODELO DE LENGUAJE ACTIVO</div><b style="font-weight:600">Gemma 4 12B QAT · importado · <span class="state-err">✕ No se pudo cargar</span></b>'
            f'<div class="small secondary">Necesita ≈ 9,5 GB de memoria de GPU y hay 6,2 GB libres.</div></div></div>'
            f'<div class="row" style="gap:8px">{btn("Usar Qwen 3.5 4B", "compact accent-outline")}{btn("Reintentar", "compact", "refresh")}</div></div></div>'
            f'<div class="small muted" style="padding:0 4px">El modelo recomendado, Qwen 3.5 4B, usa {QWEN_GPU}.</div>')
    body = f"""<div class="eyebrow">23 · PROBLEMAS · ALTERNATIVA A</div><h1>A · Aviso en la página y estado en la fila</h1>
<div class="lead">El patrón de S0 (16 A, D58): lo que afecta a toda la descarga o a todo Clipper sale como aviso arriba de la página (rojo si impide seguir, amarillo si Clipper sigue trabajando);
lo que afecta a un modelo cambia el estado de su fila o de su franja, con su acción. Los detalles técnicos van a la ventana de diagnóstico.</div>
<div class="cases">{case(1, "Sin espacio en el disco", "primer inicio o Modelos · aviso rojo", space)}
{case(2, "Se perdió la conexión", "durante una descarga · aviso amarillo", conn)}
{case(3, "La comprobación falló", "un modelo · estado rojo y la razón en su fila", verify)}
{case(4, "Sin tarjeta gráfica compatible", "primer inicio y Modelos · aviso rojo (D61)", gpu)}
{case(5, "El modelo de lenguaje no carga", "Modelos · franja del modelo activo", load)}
{diag_case(DIAG_A)}</div>"""
    sheet("23-problemas-A2-los-cinco-casos", body)


def problems_b2():
    space = (f'<div class="spread small" style="padding:0 4px"><span class="secondary">Total {TOTAL}</span><span class="row" style="gap:6px">{ic("drive", "#FF7772", 14)}<span class="state-err">Disco C: · 3,1 GB libres</span></span></div>'
             f'<div class="inline err">{ic("alert", "#FF7772", 18)}<div class="grow"><div class="t">Falta espacio para los modelos</div>'
             f'<div class="s">Ocupan {TOTAL} y en el disco C: quedan 3,1 GB. Libera al menos 1,6 GB y vuelve a intentarlo.</div></div>'
             f'{btn("Reintentar", "compact", "refresh")}<span class="link" style="align-self:center">Detalles</span></div>')
    conn = (mini_row("chip", "Qwen 3.5 4B", "2,6 GB", 42, "warn", '<span class="pill warn">⏸ En pausa · sin conexión</span>')
            + f'<div class="inline warn">{ic("wifioff", "#E7BF70", 18)}<div class="grow"><div class="t">Se ha perdido la conexión</div>'
              f'<div class="s">Seguirá sola donde se quedó (1,1 de 2,6 GB) en cuanto vuelva. Reintento en 20 s.</div></div>{btn("Reintentar ahora", "compact", "refresh")}</div>')
    verify = (mini_row("spark", "Sonidos especiales", "0,4 GB", 0, "err", '<span class="pill err">✕ No pasó la comprobación</span>')
              + f'<div class="inline err">{ic("alert", "#FF7772", 18)}<div class="grow"><div class="t">El archivo descargado no es correcto y se ha borrado</div>'
                f'<div class="s">Vuelve a descargarlo. Si se repite, el diagnóstico tiene los detalles.</div></div>{btn("Reintentar", "compact", "refresh")}<span class="link" style="align-self:center">Detalles</span></div>')
    gpu = (f'<div class="row" style="gap:8px;padding:0 4px">{ic("gpu", "#FF7772", 20)}<span>Adaptador de pantalla básico de Microsoft · <span class="state-err">no compatible</span></span></div>'
           f'<div class="inline err">{ic("alert", "#FF7772", 18)}<div class="grow"><div class="t">Clipper necesita una tarjeta gráfica compatible</div>'
           f'<div class="s">Necesita una NVIDIA GeForce RTX 3070 o superior. Si ya tienes una, instala o actualiza su controlador y reinicia Clipper.</div></div></div>')
    load = mini_card_gemma(
        f'<div class="inline err" style="margin-top:2px">{ic("alert", "#FF7772", 18)}<div class="grow"><div class="t">No cabe en la memoria de la tarjeta gráfica</div>'
        f'<div class="s">Necesita ≈ 9,5 GB y hay 6,2 GB libres. Cierra otras aplicaciones, como un juego, o usa el recomendado (≈ 4,8 GB).</div>'
        f'<div class="row" style="margin-top:8px">{btn("Usar Qwen 3.5 4B", "compact accent-outline")}{btn("Reintentar", "compact", "refresh")}</div></div></div>')
    body = f"""<div class="eyebrow">23 · PROBLEMAS · ALTERNATIVA B</div><h1>B · Cada problema en su sitio, sin avisos de página</h1>
<div class="lead">Cada problema se explica justo debajo de lo que afecta: la cifra de espacio, la línea de la tarjeta gráfica, la fila que descarga o la tarjeta del modelo. Sin avisos arriba de la página.
Más texto en el sitio y nada que buscar; los detalles técnicos siguen en la ventana de diagnóstico (D58).</div>
<div class="cases">{case(1, "Sin espacio en el disco", "primer inicio o Modelos · bajo la cifra de espacio", space)}
{case(2, "Se perdió la conexión", "durante una descarga · bajo la fila", conn)}
{case(3, "La comprobación falló", "un modelo · bajo su fila", verify)}
{case(4, "Sin tarjeta gráfica compatible", "primer inicio y Modelos · en la línea de la tarjeta (D61)", gpu)}
{case(5, "El modelo de lenguaje no carga", "Modelos · dentro de la tarjeta del modelo", load)}
{diag_case()}</div>"""
    sheet("23-problemas-B2-los-cinco-casos", body)


for build in (models_a, models_b, models_c, models_states, download_a, download_b, download_b2, download_c,
              problems_a1, problems_a2, problems_b1, problems_b2):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
