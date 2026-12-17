"""Generate the M1 («Qwen4 as the recommended model») mockups as HTML; render.ps1 makes the PNGs.

Screens: the recommended model on a card it does not fit whole (172, three alternatives on the Models page), the first start's
download on that PC (173, two), a PC with less than 32 GB of system memory in Models and the first start (174, two, each drawn on
both pages) and the notice after an update with Qwen 3.5 4B active (175, three). The shell helpers are copied from the S1, N1 and
N2 generators; the Models page is 21 A with 23 A's banners, the first start is 22 B, as the 1.1.0 Desktop shows them (the tools
and noise reduction among the included models, step 2 of 3). Pages share clipper.css and the approved s0.css to s10.css.
Interface copy is Spanish (my language). The PCs, projects, times and free space are illustrative; the models' sizes and
GPU memory are D244's.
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
VERSION = "1.1.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
ERR = "#FF7772"
TEXT = "#F4F1EB"
ON_ACCENT = "#0A0A08"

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
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8"/><path d="M16 16.5h.5"/>',
    "gpu": '<rect x="3" y="7" width="18" height="10" rx="2"/><circle cx="9" cy="12" r="2.5"/><circle cx="16" cy="12" r="2.5"/>',
    "ram": '<rect x="3" y="7" width="18" height="9" rx="1.5"/><path d="M7 10v3M11 10v3M15 10v3M5 16v3M9 16v3M13 16v3M17 16v3M19 16v3"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "download": '<path d="M12 3v12M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "fileplus": '<path d="M7 3h7l5 5v13H7z"/><path d="M14 3v5h5"/><path d="M13 11v6M10 14h6"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "sparkle": '<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/><path d="M19 16l.8 2.2L22 19l-2.2.8L19 22l-.8-2.2L16 19l2.2-.8z"/>',
    # As the Desktop's Icons.cs: the engine, the tools and the included audio models.
    "engine": '<circle cx="12" cy="12" r="3"/><path d="M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1"/>',
    "tool": '<path d="M14.7 6.3a4 4 0 0 0-5.4 5.4L4 17l3 3 5.3-5.3a4 4 0 0 0 5.4-5.4l-2.5 2.5-2.5-.5-.5-2.5z"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "voice": '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    "spark": '<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/>',
    "denoise": '<path d="M3 12h2M7 9v6M11 6v12M15 10v4"/><path d="M18.5 3l.9 2.1 2.1.9-2.1.9-.9 2.1-.9-2.1-2.1-.9 2.1-.9z"/>',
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


# N1's side menu: Categorías before Proyectos; «Incidencias» at the bottom (S10).
NAV = [
    ("categories", "tag", "Categorías"),
    ("projects", "grid", "Proyectos"),
    ("models", "chip", "Modelos"),
    ("exports", "export", "Exportación"),
    ("settings", "sliders", "Ajustes"),
]


def sidebar(active, dim=False, models_pct=None, dot=False):
    items = ""
    for key, icon, label in NAV:
        extra = ""
        if key == "models" and models_pct:
            extra = (f'<span class="small" style="margin-left:auto;color:{ACCENT};font-weight:600">{models_pct} %</span>'
                     f'<span class="mini"><i style="width:{models_pct}%"></i></span>')
        if key == "models" and dot:
            extra = '<span class="ndot"></span>'
        items += f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}{extra}</a>'
    return (f'<aside class="sidebar">{brand()}<nav class="nav{" dim" if dim else ""}">{items}</nav>'
            f'<div class="bottom"><nav class="nav{" dim" if dim else ""}"><a>{ic("alert")}Incidencias</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


EXTRA_CSS = f"""<style>
.nav a .ndot {{ margin-left:auto; width:8px; height:8px; border-radius:50%; background:{ACCENT}; box-shadow:0 0 0 3px rgba(88,166,255,.18); }}
.note {{ display:flex; gap:10px; align-items:flex-start; padding:9px 11px; border:1px solid #6b5730; border-radius:7px; background:#1C1810; font-size:12px; color:{SECONDARY}; line-height:1.45; }}
.note.info {{ border-color:#2b5a8a; background:var(--selected-soft); }}
.note b {{ color:{TEXT}; font-weight:600; }}
.band {{ display:flex; align-items:flex-start; justify-content:space-between; gap:18px; margin-top:12px; padding-top:12px; border-top:1px solid #2b5a8a; }}
.choice {{ flex:1; display:flex; gap:12px; padding:13px 15px; border:1px solid var(--border); border-radius:8px; background:var(--surface); align-items:flex-start; min-width:0; }}
.choice.on {{ border-color:var(--accent); background:linear-gradient(160deg, #10243A, #0F1720); }}
.choice .dot {{ width:18px; height:18px; border-radius:50%; border:1.5px solid var(--secondary); flex:none; margin-top:2px; position:relative; }}
.choice.on .dot {{ border-color:var(--accent); }}
.choice.on .dot::after {{ content:""; position:absolute; inset:3.5px; border-radius:50%; background:var(--accent); }}
.choice .ln {{ display:flex; gap:8px; align-items:flex-start; font-size:12px; color:{SECONDARY}; margin-top:6px; line-height:1.4; }}
.choice .ln .ico {{ margin-top:1px; }}
.dimrow td {{ color:{MUTED}; }}
.tiles {{ display:grid; grid-template-columns:repeat(4,1fr); gap:10px 14px; margin-top:10px; }}
.tiles .panel {{ padding:8px 12px; }}
table.tight td {{ padding:5px 10px; }}
table.tight th {{ padding:6px 10px; }}
.banner.side {{ align-items:center; }}
.banner.side .acts {{ display:flex; gap:10px; align-items:center; flex:none; }}
.cmp {{ display:grid; grid-template-columns:150px 1fr; gap:10px 16px; font-size:13px; }}
.cmp .k {{ color:{SECONDARY}; }}
</style>"""


def page(name, body, *, tip, status, active, dim=False, models_pct=None, dot=False, overlay=""):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}{EXTRA_CSS}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(active, dim, models_pct, dot)}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:{OK};margin-right:6px">{ic("bulb", OK, 13)}</span>{tip}<span class="right">{status}</span></div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def header(eyebrow, title, subtitle, actions=""):
    return (f'<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1>'
            f'<p class="subtitle">{subtitle}</p></div><div class="row" style="margin-top:20px">{actions}</div></div>')


# ================================================================= illustrative data
# D244: the recommended Qwen4 (two files, 15.09 + 11.52 GB) and the optional 4B. GPU memory when the model sits whole on the card.
Q4 = "Qwen4 35B A3B"
Q4_QUANT = "UD-IQ2_M"
Q4_FILE = "26,6 GB"
Q4_GPU = "≈ 14,7 GB"
B4 = "Qwen 3.5 4B"
B4_QUANT = "Q4_K_S"
B4_FILE = "2,6 GB"
B4_GPU = "≈ 2,9 GB"
# The friend's PC at Clipper's floor (172, 173, 175) and a PC with 16 GB of system memory (174).
GPU_3070 = "NVIDIA GeForce RTX 3070 · 8 GB"
FREE_3070 = "418 GB"
FREE_16 = "236 GB"
# The included downloads, in decimal GB as D244's figures: 3,7 + 0,2 + 1,6 + 0,1 + 0,3 + 0,2 = 6,1 GB.
# With Qwen4: 32,7 GB to download, ≈ 37 GB on disk; with the 4B: 8,7 GB, ≈ 13 GB; with both: ≈ 40 GB.
INCLUDED = [
    ("engine", "Motor de los modelos", "Ejecuta los modelos en tu tarjeta gráfica", "Ejecuta los modelos en tu tarjeta gráfica · se instala una vez", "3,7 GB"),
    ("tool", "Herramientas", "Copian el audio y descargan enlaces", "Copian el audio de tus fuentes y descargan enlaces · yt-dlp se actualiza solo", "0,2 GB"),
    ("wave", "Transcripción", "Convierte el habla en texto con sus tiempos", "Convierte el habla en texto con sus tiempos", "1,6 GB"),
    ("voice", "Reconocimiento de voces", "Distingue quién habla", "Distingue quién habla", "0,1 GB"),
    ("spark", "Sonidos especiales", "Risas, gritos, llantos y esfuerzos", "Risas, gritos, llantos y esfuerzos", "0,3 GB"),
    ("denoise", "Reducción de ruido", "Limpia la música y el ruido detrás de la voz", "Limpia la música y el ruido detrás de la voz", "0,2 GB"),
]
MODELS_DIR = "C:\\Usuarios\\…\\AppData\\Local\\CrossVoiceClipper\\Modelos"

# New copy of M1 (D244-D246)
Q4_DESC = "Preciso para clasificar frases cortas y traducirlas."
B4_DESC = "Más ligero y más rápido, a cambio de clips menos precisos."
SLOW = "En esta tarjeta no cabe entero: parte del modelo irá a la memoria del sistema y extraer será unas 4 veces más lento."
SLOW_CHIP = "Más lento en esta tarjeta"
RAM_TEXT = ("El modelo recomendado necesita 32 GB de memoria del sistema y este PC tiene 16 GB. "
            "Qwen 3.5 4B funciona con menos memoria, a cambio de clips menos precisos.")
RAM_ROW = "Necesita 32 GB de memoria del sistema y este PC tiene 16 GB."
SUGGESTED = "Sugerido para este PC"
NEW_TITLE = "Hay un modelo recomendado nuevo"
NEW_TEXT = f"{Q4} publica la mitad de clips equivocados que {B4}."


# ================================================================= Models page (21 A, 23 A, as 1.1.0)
def strip(name, *, sub="Clasifica y traduce las frases de todos los proyectos", gpu=GPU_3070, state="loaded",
          used="3,5 GB", total="8 GB", pct=44, mem_note="", mem_w=250, band=""):
    """The active model strip of 21 A in its idle or loaded state; `band` adds a row under it (172 B)."""
    if state == "idle":
        mem = (f'<div class="spread small"><span class="secondary">Memoria de GPU</span><span class="secondary">○ Sin cargar</span></div>'
               f'<div class="bar" style="margin:7px 0 5px"><i style="width:0%"></i></div>'
               f'<div class="small secondary">Se carga al empezar una extracción</div>')
        actions = btn("Cargar ahora")
    else:
        mem = (f'<div class="spread small"><span class="secondary">Memoria de GPU</span><span class="state-ok">● Cargado</span></div>'
               f'<div class="bar" style="margin:7px 0 5px"><i style="width:{pct}%"></i></div>'
               f'<div class="small secondary">{used} de {total}{mem_note}</div>')
        actions = btn("Liberar memoria")
    return f"""<div class="panel hero" style="margin:22px 0 20px;padding:14px 18px"><div class="spread">
<div class="row" style="gap:14px">{ic("gpu", ACCENT, 28)}<div><div class="small secondary">MODELO DE LENGUAJE ACTIVO</div><h3 style="font-size:17px">{name}</h3>
<div class="small secondary" style="margin-top:2px">{sub}</div></div></div>
<div class="row" style="gap:30px"><div><div class="small secondary">Tarjeta gráfica</div><div style="white-space:nowrap">{gpu}</div></div>
<div style="width:{mem_w}px">{mem}</div><div class="row" style="gap:8px">{actions}</div></div></div>{band}</div>"""


def llm_card(title, *, on=False, recommended=False, desc="", file="", gpu="", under_desc="", note="", bottom="", mark=""):
    head_pill = pill("Recomendado", "info") if recommended else mark
    d = f'<div class="small secondary">{desc}</div>' if desc else ""
    return f"""<div class="card{" on" if on else ""}" style="flex-direction:column;gap:9px;position:relative">
<div class="spread"><div class="row">{ic("chip", ACCENT if on or recommended else SECONDARY, 22)}<h3 style="font-size:17px">{title}</h3></div>{head_pill}</div>
{d}{under_desc}
<div class="spread small"><span class="secondary">Archivo</span><span>{file}</span></div>
<div class="spread small"><span class="secondary">Memoria de GPU</span><span>{gpu}</span></div>
{note}<div class="row" style="margin-top:auto;min-height:32px;padding-top:2px">{bottom}</div></div>"""


ACTIVE_BOTTOM = f'{pill("✓ Activo", "ok")}<span class="small secondary">Comprobado</span>'
USE_BOTTOM = btn("Usar", "compact accent-outline", "check") + btn("Quitar", "compact danger", "trash", ERR)
DOWNLOAD_BOTTOM = btn("Descargar y usar", "compact accent-outline", "download")


def import_tile():
    return f"""<div class="tile-dashed"><div class="row">{ic("fileplus", SECONDARY, 22)}<h3 style="font-size:17px">¿Ya tienes otro modelo?</h3></div>
<div class="small secondary">Usa un modelo de lenguaje que ya esté en tu equipo. El equipo de CrossVoice no lo ha probado, así que los resultados pueden variar.</div>
<div style="margin-top:4px">{btn("Importar modelo…", "compact", "fileplus")}</div></div>"""


def llm_section(cards, above=""):
    return (f'{above}<div class="spread" style="margin-bottom:12px"><h2>Modelo de lenguaje</h2><span class="small secondary">Se usa uno a la vez · el equipo de CrossVoice recomienda los que ha probado</span></div>'
            f'<div style="display:grid;grid-template-columns:repeat(3,1fr);gap:16px">{cards}</div>')


def included_panel():
    tiles = "".join(
        f'<div class="panel raised"><div class="spread"><div class="row" style="gap:8px">{ic(i, ACCENT)}<b style="font-weight:600;white-space:nowrap">{t}</b></div><span class="small">{s}</span></div>'
        f'<div class="small secondary" style="margin-top:3px">{d}</div><div class="small state-ok" style="margin-top:5px">✓ Verificado</div></div>'
        for i, t, d, _long, s in INCLUDED)
    return f"""<div class="panel" style="margin-top:16px;padding:12px 18px"><div class="spread"><div><h3 style="font-size:17px">Incluido con esta versión de Clipper</h3>
<div class="small secondary" style="margin-top:2px">El motor y los modelos de audio llegan y se actualizan con cada versión de CrossVoice Clipper; no hace falta elegirlos. Tamaños de descarga.</div></div>{pill("✓ 6 verificados", "ok")}</div>
<div class="tiles">{tiles}</div></div>"""


def storage(used, free):
    return f"""<div class="panel tight" style="margin-top:16px;padding:9px 14px"><div class="spread"><div class="row" style="gap:10px">{ic("folder", ACCENT)}
<span class="small secondary">Se guardan en</span><span style="font-size:13px">{MODELS_DIR}</span></div>
<div class="row" style="gap:16px"><span class="small secondary">Ocupan ≈ {used} · disco C: con {free} libres</span>{btn("Abrir en el Explorador", "compact", "external")}</div></div></div>"""


def models_body(strip_html, section_html, *, top="", used="40 GB", free=FREE_3070, folder=False):
    """The Models page down to the included models. The model folder strip under them is unchanged by M1 and below the
    fold on these screens (the page scrolls), so it is left out; `folder=True` adds it."""
    body = header("GESTIÓN GLOBAL", "Modelos",
                  "Con ellos Clipper transcribe, reconoce las voces y clasifica los clips. Valen para todos los proyectos.")
    body += top + strip_html + section_html + included_panel()
    if folder:
        body += storage(used, free)
    return body


# ================================================================= 172 · the recommended model on a card it does not fit whole
def cards_172(variant):
    note = under_desc = ""
    if variant == "A":
        note = f'<div class="note">{ic("alert", WARN, 16)}<span>{SLOW}</span></div>'
    if variant == "C":
        tip = (f'<div class="tooltip" style="left:-3px;top:31px;white-space:normal;width:418px;line-height:1.45;padding:9px 12px">'
               f'{SLOW}</div>')
        under_desc = f'<div style="position:relative;display:inline-block;align-self:flex-start">{pill(ic("clock", WARN, 13) + SLOW_CHIP, "warn")}{tip}</div>'
    q4 = llm_card(Q4, on=True, recommended=True, desc=Q4_DESC, file=Q4_FILE, gpu=Q4_GPU, under_desc=under_desc, note=note,
                  bottom=ACTIVE_BOTTOM)
    b4 = llm_card(B4, desc=B4_DESC, file=B4_FILE, gpu=B4_GPU, bottom=USE_BOTTOM)
    return q4 + b4 + import_tile()


def screen_172():
    name = f"{Q4} · {Q4_QUANT}"
    page("172-tarjeta-A-nota-en-el-modelo",
         models_body(strip(name), llm_section(cards_172("A"))),
         active="models", status="CrossVoice Clipper · Gestión global",
         tip="Un modelo que no cabe entero en la tarjeta funciona igual: solo tarda más en extraer.")
    band = f"""<div class="band"><div class="row" style="gap:12px;align-items:flex-start">{ic("alert", WARN, 20)}<div>
<div style="font-weight:600">{Q4} no cabe entero en esta tarjeta gráfica</div>
<div class="small secondary" style="margin-top:3px;max-width:880px">Parte del modelo está en la memoria del sistema (≈ 20 GB de 32 GB) y extraer es unas 4 veces más lento.
{B4} cabe entero y es más rápido, a cambio de clips menos precisos.</div></div></div>{btn("Usar " + B4, "compact accent-outline")}</div>"""
    page("172-tarjeta-B-aviso-en-la-tarjeta",
         models_body(strip(name, band=band), llm_section(cards_172("B")), folder=False),
         active="models", status="CrossVoice Clipper · Gestión global",
         tip="El aviso sale solo en una tarjeta donde el modelo activo no cabe entero.")
    page("172-tarjeta-C-etiqueta-y-carga",
         models_body(strip(name, mem_note="<br>parte del modelo, en la memoria del sistema", mem_w=280), llm_section(cards_172("C"))),
         active="models", status="CrossVoice Clipper · Gestión global",
         tip="Pasa el ratón por «Más lento en esta tarjeta» para ver por qué.")


# ================================================================= first start (22 B, step 2 of 3 as 1.1.0)
SUBTITLE = "Clipper trabaja sin conexión: el motor y los modelos se descargan una vez, se comprueban y se guardan en tu equipo."
INFO = ('No hace falta esperar: la descarga continúa mientras usas Clipper, y su progreso se ve en <b style="color:#F4F1EB;font-weight:600">'
        'Modelos</b>, en el menú lateral. Ya puedes crear proyectos; para extraer clips harán falta el motor y los cuatro modelos.')
HEAD = "<tr><th>Descarga</th><th>Tamaño</th><th>Progreso</th><th>Estado</th></tr>"


def first_start(inner, pad="24px 34px"):
    return f"""<div style="display:flex;justify-content:center;align-items:center;flex:1"><div class="panel" style="width:1000px;padding:{pad}">
<div class="spread"><div class="eyebrow" style="color:{ACCENT}">PRIMER INICIO · PASO 2 DE 3</div><div class="progress-steps"><i class="on"></i><i class="on"></i><i></i></div></div>
<h1 style="font-size:32px;margin:8px 0 6px">Descarga los modelos</h1>
<p class="subtitle">{SUBTITLE}</p>
{inner}</div></div>"""


def gpu_line(download, disk, free, gpu=GPU_3070, margin="18px 0 6px"):
    return (f'<div class="spread" style="margin:{margin}"><div class="row">{ic("gpu", ACCENT, 22)}<span>{gpu} · <span class="state-ok">compatible</span></span></div>'
            f'<div class="row small secondary" style="gap:16px"><span>Descarga {download} · ocupa ≈ {disk}</span><span class="row" style="gap:6px">{ic("drive", SECONDARY, 14)}'
            f'<span>Disco C: · {free} libres</span></span></div></div>')


def step_row(icon, title, desc, size, pct, state, *, flat=False, cls="", title_extra=""):
    bar = "ok" if pct == 100 else ""
    if state.startswith("✓"):
        st = pill(state, "ok")
    elif state.startswith("●"):
        st = pill(state, "info")
    else:
        st = f'<span class="secondary small">{state}</span>'
    c = " ".join(x for x in ("flat" if flat else "", cls) if x)
    return (f'<tr class="{c}"><td><div class="row">{ic(icon, ACCENT)}<span style="font-weight:600">{title}</span>{title_extra}</div>'
            f'<div class="small secondary" style="margin-left:26px">{desc}</div></td><td class="num">{size}</td>'
            f'<td style="width:250px"><div class="bar {bar}" style="margin-right:26px"><i style="width:{pct}%"></i></div></td><td style="width:200px">{st}</td></tr>')


# The moment drawn: the engine and the tools are verified, transcription is at 25 % (0,4 of 1,6 GB).
def included_rows():
    states = [(100, "✓ Verificado"), (100, "✓ Verificado"), (25, "● Descargando 25 %"), (0, "En espera"), (0, "En espera"), (0, "En espera")]
    return "".join(step_row(i, t, long, s, pct, st) for (i, t, _d, long, s), (pct, st) in zip(INCLUDED, states))


def progress(done, total, pct, left):
    return f'<div class="small secondary" style="margin-top:10px">Descargado {done} de {total} · {pct} % · {left}</div>'


def info_box(text=INFO, margin="14px"):
    return (f'<div class="panel raised tight" style="margin-top:{margin};padding:10px 14px"><div class="row" style="gap:10px;align-items:flex-start">{ic("info", ACCENT, 18)}'
            f'<div class="small secondary">{text}</div></div></div>')


def bottom(hint="El modelo de lenguaje se puede cambiar más tarde en Modelos."):
    return (f'<div class="spread" style="margin-top:16px"><span class="small muted">{hint}</span>'
            f'<div class="row">{btn("Atrás")}{btn("Continuar", "primary", "arrow", ON_ACCENT)}</div></div>')


Q4_ROW_DESC = f"Clasifica y traduce las frases · usa {Q4_GPU} de memoria de GPU"
B4_ROW_DESC = f"Clasifica y traduce las frases · usa {B4_GPU} de memoria de GPU"


def screen_173():
    # A: the recommended model preselected, the slowness note under it and the 4B offered as an option.
    rows = included_rows() + step_row("chip", f"{Q4} · recomendado", Q4_ROW_DESC, Q4_FILE, 0, "En espera", flat=True)
    rows += f"""<tr class="under"><td colspan="4"><div style="margin-left:26px;display:flex;flex-direction:column;gap:7px;padding-bottom:4px">
<div class="note">{ic("alert", WARN, 16)}<span>{SLOW}</span></div>
<div class="spread"><span class="small secondary">¿Prefieres velocidad? {B4} ({B4_FILE}) cabe entero en esta tarjeta, a cambio de clips menos precisos.</span>
{btn("Descargar " + B4 + " en su lugar", "compact", "download")}</div></div></td></tr>"""
    inner = gpu_line("32,7 GB", "37 GB", FREE_3070) + f'<table class="tight">{HEAD}{rows}</table>'
    inner += progress("4,3", "32,7 GB", 13, "quedan unos 40 min") + info_box() + bottom()
    page("173-primer-inicio-A-recomendado-con-nota", first_start(inner), active="", dim=True,
         status="CrossVoice Clipper · Primer inicio",
         tip="El modelo de lenguaje se descarga el último: hasta entonces puedes cambiarlo aquí.")

    # B: the two models side by side as choices, with their size and speed on this card.
    rows = included_rows()
    choice_q4 = f"""<div class="choice on"><span class="dot"></span><div class="grow">
<div class="spread"><b style="font-weight:600;font-size:15px">{Q4} <span class="secondary" style="font-weight:400;font-size:13px">· {Q4_FILE}</span></b>{pill("Recomendado", "info")}</div>
<div class="ln">{ic("clock", WARN, 14)}<span class="state-warn">Unas 4 veces más lento en esta tarjeta: no cabe entero</span></div>
<div class="ln">{ic("check", OK, 14)}<span>Clips más precisos: publica la mitad de clips equivocados</span></div></div></div>"""
    choice_b4 = f"""<div class="choice"><span class="dot"></span><div class="grow">
<div class="spread"><b style="font-weight:600;font-size:15px">{B4} <span class="secondary" style="font-weight:400;font-size:13px">· {B4_FILE}</span></b><span></span></div>
<div class="ln">{ic("clock", OK, 14)}<span>Rápido en esta tarjeta: cabe entero</span></div>
<div class="ln">{ic("alert", SECONDARY, 14)}<span>Clips menos precisos: más que revisar</span></div></div></div>"""
    inner = gpu_line("32,7 GB", "37 GB", FREE_3070) + f'<table class="tight">{HEAD}{rows}</table>'
    inner += (f'<div class="spread" style="margin:12px 0 8px"><b style="font-weight:600">Modelo de lenguaje · elige uno</b>'
              f'<span class="small secondary">Clasifica y traduce las frases · se descarga el último</span></div>'
              f'<div class="row" style="gap:12px;align-items:stretch">{choice_q4}{choice_b4}</div>')
    inner += progress("4,3", "32,7 GB", 13, "quedan unos 40 min") + info_box(margin="12px") + bottom()
    page("173-primer-inicio-B-dos-opciones", first_start(inner), active="", dim=True,
         status="CrossVoice Clipper · Primer inicio",
         tip="Elegir el otro modelo cambia el total de la descarga al momento.")


# ================================================================= 174 · under 32 GB of system memory
def ram_banner(action):
    return f"""<div class="banner warn side" style="margin:0 0 16px;padding:12px 16px">{ic("ram", WARN, 22)}<div class="grow">
<div class="t">Este PC tiene poca memoria para el modelo recomendado</div><div class="s">{RAM_TEXT}</div></div>
<div class="acts">{action}</div></div>"""


def screen_174():
    # Models: a PC with 16 GB whose active model is still Qwen4 (chosen anyway at the first start); the 4B is not on it.
    name = f"{Q4} · {Q4_QUANT}"
    q4 = llm_card(Q4, on=True, recommended=True, desc=Q4_DESC, file=Q4_FILE, gpu=Q4_GPU, bottom=ACTIVE_BOTTOM)
    b4 = llm_card(B4, desc=B4_DESC, file=B4_FILE, gpu=B4_GPU, bottom=DOWNLOAD_BOTTOM)
    above = ram_banner(f'<span class="small secondary">{B4_FILE}</span>' +
                       btn(f"Descargar y usar {B4}", "compact accent-outline", "download"))
    page("174-memoria-A-aviso-en-modelos",
         models_body(strip(name, state="idle"), llm_section(q4 + b4 + import_tile(), above=above), used="37 GB", free=FREE_16, folder=False),
         active="models", status="CrossVoice Clipper · Gestión global",
         tip="El aviso sale en un PC con menos de 32 GB de memoria del sistema.")

    # B: the recommended card explains it; the 4B carries «Sugerido para este PC».
    q4 = llm_card(Q4, on=True, recommended=True, desc=Q4_DESC, file=Q4_FILE, gpu=Q4_GPU, bottom=ACTIVE_BOTTOM,
                  note=f'<div class="note">{ic("ram", WARN, 16)}<span>{RAM_ROW}</span></div>')
    b4 = llm_card(B4, desc="Funciona con menos memoria, a cambio de clips menos precisos.", file=B4_FILE, gpu=B4_GPU,
                  bottom=DOWNLOAD_BOTTOM, mark=pill(SUGGESTED, "ok"))
    page("174-memoria-B-en-los-modelos",
         models_body(strip(name, state="idle"), llm_section(q4 + b4 + import_tile()), used="37 GB", free=FREE_16),
         active="models", status="CrossVoice Clipper · Gestión global",
         tip="«Sugerido para este PC» depende de la memoria del sistema de cada PC.")

    # First start A: the warning above the list, the 4B preselected.
    rows = included_rows() + step_row("chip", B4, B4_ROW_DESC, B4_FILE, 0, "En espera")
    warn = f"""<div class="banner warn" style="margin:14px 0 0;padding:10px 14px"><span style="margin-top:1px">{ic("ram", WARN, 20)}</span><div class="grow">
<div class="spread"><div class="t" style="font-size:14px">Este PC tiene poca memoria para el modelo recomendado</div>
<span class="link" style="font-size:12px">Descargar el recomendado de todos modos</span></div>
<div class="s" style="font-size:12px">{RAM_TEXT} Clipper descargará {B4}.</div></div></div>"""
    inner = warn + gpu_line("8,7 GB", "13 GB", FREE_16, margin="14px 0 6px") + f'<table class="tight">{HEAD}{rows}</table>'
    inner += progress("4,3", "8,7 GB", 49, "quedan unos 5 min") + info_box(margin="12px") + bottom()
    page("174-memoria-A-aviso-en-el-primer-inicio", first_start(inner), active="", dim=True,
         status="CrossVoice Clipper · Primer inicio",
         tip="Con menos de 32 GB de memoria del sistema, el primer inicio propone Qwen 3.5 4B.")

    # First start B: both language models as rows; the recommended one explains why it is not downloaded.
    rows = included_rows()
    rows += step_row("chip", f"{Q4} · recomendado", f'<span class="state-warn">{RAM_ROW}</span> <span class="link">Descargarlo igualmente</span>',
                     Q4_FILE, 0, "No se descarga", cls="dimrow")
    rows += step_row("chip", B4, B4_ROW_DESC, B4_FILE, 0, "En espera", title_extra=pill(SUGGESTED, "ok"))
    inner = gpu_line("8,7 GB", "13 GB", FREE_16) + f'<table class="tight">{HEAD}{rows}</table>'
    inner += progress("4,3", "8,7 GB", 49, "quedan unos 5 min") + info_box() + bottom()
    page("174-memoria-B-en-el-primer-inicio", first_start(inner), active="", dim=True,
         status="CrossVoice Clipper · Primer inicio",
         tip="«Descargarlo igualmente» cambia el modelo de lenguaje que se descarga.")


# ================================================================= 175 · the notice after an update with the 4B active
PROJECTS = [("MA", "c-blue", "Mandalorian", 2, 4, 171, "12", "Hace 2 h"),
            ("ET", "c-teal", "Escape from Tarkov", 5, 9, 642, "58", "Ayer"),
            ("CF", "c-amber", "Collinfurze", 1, 2, 37, "—", "Hace 6 días")]


def projects_body(banner=""):
    rows = ""
    for ini, cls, name, src, voices, clips, review, when in PROJECTS:
        n = f"{src} fuente{'s' if src != 1 else ''}"
        rows += (f'<tr><td><div class="row"><div class="cover sm {cls}">{ini}</div>'
                 f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">{n}</div></div></div></td>'
                 f'<td>{src}</td><td>{voices}</td><td>{clips}</td><td class="muted">{review}</td><td>{pill(n, "info")}</td>'
                 f'<td class="secondary">{when}</td><td style="width:96px"></td></tr>')
    head = ('<tr><th>Proyecto</th><th style="width:100px">Fuentes</th><th style="width:90px">Voces</th><th style="width:80px">Clips</th>'
            '<th style="width:120px">Por revisar</th><th style="width:140px">Estado</th><th style="width:140px">Actividad</th><th></th></tr>')
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.",
                  btn("Crear proyecto", "primary", "plus", ON_ACCENT))
    body += banner
    body += f"""<div class="spread" style="margin:22px 0 14px"><span class="small eyebrow">3 proyectos</span>
<div class="field placeholder" style="width:260px">{ic("search")}<span style="margin-left:8px">Buscar un proyecto</span></div></div>
<div class="panel" style="padding:6px 8px;flex:1;min-height:0"><table>{head}{rows}</table></div>"""
    return body


SLOW_SHORT = f"En tu {GPU_3070.split(' · ')[0]} no cabe entero: extraer será unas 4 veces más lento."


def new_banner(margin="22px 0 0"):
    return f"""<div class="banner info side" style="margin:{margin};padding:12px 16px">{ic("sparkle", ACCENT, 22)}<div class="grow">
<div class="t">{NEW_TITLE}: {Q4}</div>
<div class="s">Publica la mitad de clips equivocados que {B4}, tu modelo activo. Descarga de {Q4_FILE}; mientras tanto sigues con {B4}.</div>
<div class="row small" style="gap:6px;margin-top:4px;color:{WARN}">{ic("clock", WARN, 14)}{SLOW_SHORT}</div></div>
<div class="acts">{btn("Ahora no", "compact")}{btn("Descargar y usar", "compact primary", "download", ON_ACCENT)}</div></div>"""


def screen_175():
    # A: a dialog when Clipper starts, over the Projects page.
    overlay = f"""<div class="scrim"><div class="modal" style="width:720px;padding:26px 28px">
<div class="spread" style="align-items:flex-start"><div class="row" style="gap:14px;align-items:center">
<span class="mtile">{ic("sparkle", ACCENT, 24)}</span><div><h2 style="font-size:24px">{NEW_TITLE}</h2>
<div class="small secondary" style="margin-top:3px">{NEW_TEXT}</div></div></div>{ic("x", size=20)}</div>
<div class="cmp" style="margin-top:22px">
<span class="k">Ahora</span><span>{B4} · tu modelo activo</span>
<span class="k">Recomendado</span><span><b style="font-weight:600">{Q4}</b> · descarga de {Q4_FILE}</span>
<span class="k">Mientras se descarga</span><span>Sigues con {B4}; el nuevo se activa al terminar.</span>
<span class="k">Tu tarjeta</span><span>{GPU_3070}</span></div>
<div class="note" style="margin-top:16px">{ic("clock", WARN, 16)}<span>{SLOW}</span></div>
<div class="spread" style="margin-top:22px"><span class="small muted">Puedes cambiarlo cuando quieras en Modelos.</span>
<div class="row">{btn("Ahora no")}{btn("Descargar y usar", "primary", "download", ON_ACCENT)}</div></div></div></div>"""
    page("175-aviso-A-dialogo-al-iniciar", projects_body(), overlay=overlay, active="projects",
         status="CrossVoice Clipper · 3 proyectos", tip="El aviso sale una sola vez; «Ahora no» deja Qwen 3.5 4B como modelo activo.")

    # B: a banner at the top of the Projects page.
    page("175-aviso-B-franja-en-proyectos", projects_body(new_banner()), active="projects",
         status="CrossVoice Clipper · 3 proyectos", tip="La franja desaparece con «Descargar y usar» o «Ahora no».")

    # C: only on the Models page, with a dot on «Modelos» in the side menu.
    dot_tip = f'<div class="tooltip" style="left:184px;top:216px">{NEW_TITLE}</div>'
    page("175-aviso-C1-punto-en-modelos", projects_body(), overlay=dot_tip, active="projects", dot=True,
         status="CrossVoice Clipper · 3 proyectos", tip="Un punto en «Modelos» avisa de algo nuevo en esa página.")
    name = f"{B4} · {B4_QUANT}"
    q4 = llm_card(Q4, recommended=True, desc=Q4_DESC, file=Q4_FILE, gpu=Q4_GPU, bottom=DOWNLOAD_BOTTOM)
    b4 = llm_card(B4, on=True, desc=B4_DESC, file=B4_FILE, gpu=B4_GPU, bottom=ACTIVE_BOTTOM)
    page("175-aviso-C2-en-modelos",
         models_body(strip(name, state="idle"), llm_section(q4 + b4 + import_tile()), top=new_banner("20px 0 0"),
                     used="13 GB", folder=False),
         active="models", dot=True, status="CrossVoice Clipper · Gestión global",
         tip="El punto de «Modelos» se va con «Descargar y usar» o «Ahora no».")


for build in (screen_172, screen_173, screen_174, screen_175):
    build()
print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
