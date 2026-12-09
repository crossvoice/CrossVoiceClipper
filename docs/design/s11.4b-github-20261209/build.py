"""Generate the S11.4b («Informar en GitHub») mockups as HTML; render.ps1 makes the PNGs.

Screens: the window that copies the diagnostics and opens a GitHub issue (121, three alternatives) and what can happen (122). The
shell helpers are copied from the S10 generator; pages share clipper.css, the approved s0.css to s10.css. Interface copy is Spanish
(my language); projects, events and versions are illustrative.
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
VERSION = "0.24.0"
NEWER = "0.11.0"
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
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "chevd": '<path d="M6 9l6 6 6-6"/>',
    "chevr": '<path d="M9 6l6 6-6 6"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "send": '<path d="M21 3L10 14"/><path d="M21 3l-7 18-4-7-7-4z"/>',
    "shield": '<path d="M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z"/><path d="M9 12l2 2 4-4"/>',
    "mail": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M3 7l9 6 9-6"/>',
    "download": '<path d="M12 3v12M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "wrench": '<path d="M14.5 5.5a4 4 0 0 0 5 5L12 18a2.1 2.1 0 0 1-3-3l7.5-7.5"/><path d="M14.5 5.5L17 3l4 4-2.5 2.5"/>',
    "list": '<path d="M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01"/>',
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


NAV = [
    ("projects", "grid", "Proyectos"),
    ("categories", "tag", "Categorías"),
    ("models", "chip", "Modelos"),
    ("exports", "export", "Exportación"),
    ("settings", "sliders", "Ajustes"),
]


def sidebar(active="projects", bottom="issues", bottom_on=False):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in NAV)
    if bottom == "issues":
        low = f'<a class="{"on" if bottom_on else ""}">{ic("alert")}Incidencias<span class="ncount">2</span></a>'
    else:
        low = f'<a class="{"on" if bottom_on else ""}">{ic("report")}Informes</a>'
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav">{low}</nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def page(name, body, *, tip="", status="CrossVoice Clipper · Mandalorian", overlay="", active="projects", bottom="issues",
         bottom_on=False, capnote="", footnote=""):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    right = footnote or f'<span class="right">{status}</span>'
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span>{capnote}</span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(active, bottom, bottom_on)}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:#69DA9B;margin-right:6px">{ic("bulb", "#69DA9B", 13)}</span>{tip}{right}</div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def sheet(name, body):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = (f'<!doctype html><html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>'
            f'<body class="sheet"><div class="board">{body}</div></body></html>')
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def case(n, title, where, stage):
    return (f'<div class="case"><div class="ccap">{n} · {title}<span>{where}</span></div>'
            f'<div class="stage">{stage}</div></div>')


# ================================================================= the project page behind the windows
TABS = [("Resumen", None), ("Fuentes", 2), ("Voces", 4), ("Extracción", None), ("Biblioteca", 174),
        ("Exportación", None), ("Ajustes del proyecto", None)]


def banner(on="Extracción"):
    t = "".join(f'<div class="tab {"on" if lab == on else ""}">{lab}'
                f'{f" <span class=count>{c}</span>" if c is not None else ""}</div>' for lab, c in TABS)
    return f"""<div class="back" style="margin-bottom:10px">← Proyectos</div>
<div class="panel hero" style="padding:12px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue" style="width:72px;height:72px;font-size:26px">MA</div><div><h2 style="font-size:24px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 7px">Creado el 18 nov · Biblioteca\\Mandalorian · Game communication · 2,1 GB</div>
<div class="row" style="gap:6px">{pill("2 fuentes")} {pill("Extracción en pausa", "warn")}</div></div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon">{ic("dots")}</span></div></div></div>
<div class="tabs" style="margin:14px 0 14px">{t}</div>"""


def extraction_panel():
    err = (f'<div class="inline-err">{ic("alert", ERR, 16)}<div class="grow"><b style="font-weight:600">No se pudo extraer «S01E03.mkv».</b> '
           f'El modelo local respondió con un error. Los detalles están en el diagnóstico.<div class="row" style="gap:8px;margin-top:8px">'
           f'{btn("Reintentar", "compact")}<span class="grow"></span><span class="diaglink">Ver diagnóstico</span></div></div></div>')
    rows = ""
    for name, state, kind in [("S01E01.mkv", "✓ 41 clips", "ok"), ("S01E02.mkv", "✓ 38 clips", "ok"),
                              ("S01E03.mkv", "Falló", "err"), ("S01E04.mkv", "En cola", "")]:
        rows += f'<tr><td>{name}</td><td>{pill(state, kind)}</td></tr>'
    return (f'<div class="panel" style="padding:16px 20px;height:530px;box-sizing:border-box;display:flex;flex-direction:column;gap:12px">'
            f'<div class="spread"><h3>Extracción</h3>{btn("Reanudar", "compact primary")}</div>{err}'
            f'<table class="compact"><tr><th>Archivo</th><th>Estado</th></tr>{rows}</table></div>')


BEHIND = banner() + extraction_panel()

# ================================================================= the diagnostics events (local, as they are)
EVENTS = [
    ("11:42", "err", "No se pudo extraer «S01E03.mkv»", "extraction.failed"),
    ("11:41", "warn", "No se pudo traducir un clip de «S01E03.mkv»", "extraction.translation_failed"),
    ("11:40", "info", "Se volvió a preguntar al modelo local", "extraction.classification_retried"),
    ("11:31", "info", "Extracción iniciada: Mandalorian", "extraction.started"),
    ("10:05", "warn", "La carpeta «Temporada 2» no está disponible", "source.origin_lost"),
    ("Ayer", "err", "El modelo de lenguaje no cargó", "models.llm_load_failed"),
]
LEVEL = {"err": ("alert", ERR), "warn": ("alert", WARN), "info": ("info", MUTED)}
LOCAL_DETAIL = """Código       extraction.failed
Hora         07/12/2026 11:42:13
Nivel        error
Origen       host
Dato         name = S01E03.mkv
Dato         reason = llm
Detalle      llama-server answered 500: {"error":{"message":
             "…I can bring you in warm, or I can bring you…"}}"""


def event_rows(selected=0):
    out = ""
    for i, (t, lvl, msg, code) in enumerate(EVENTS):
        name, color = LEVEL[lvl]
        out += (f'<div class="item {"on" if i == selected else ""}" style="display:grid;grid-template-columns:40px 20px 1fr auto;gap:8px;align-items:center;padding:6px 10px">'
                f'<span class="small secondary">{t}</span><span style="display:flex">{ic(name, color)}</span>'
                f'<span style="font-size:13px;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">{msg}</span><span class="mono muted">{code}</span></div>')
    return out


def diag_window(*, title="Diagnóstico · CrossVoice Clipper", top="", footer_buttons=None, left=420, top_px=110, w=720, h=640):
    buttons = footer_buttons if footer_buttons is not None else (
        btn("Abrir carpeta de registros", "compact", "folder") + btn("Copiar detalles", "compact", "copy"))
    return f"""<div class="secwin" style="position:absolute;left:{left}px;top:{top_px}px;width:{w}px;height:{h}px;display:flex;flex-direction:column">
<div class="cap"><span>{title}</span><span>×</span></div><div class="body" style="padding:14px 18px;display:flex;flex-direction:column;gap:10px;min-height:0;flex:1">
{top}<div class="row"><span class="chip on">Todo (6)</span><span class="chip">Errores (2)</span><span class="chip">Avisos (2)</span></div>
<div class="list" style="gap:2px">{event_rows(0)}</div>
<div class="label" style="margin:2px 0 0">Detalles técnicos</div><div class="code">{LOCAL_DETAIL}</div>
<div class="spread" style="margin-top:auto"><span class="small muted">Solo en tu equipo · 7 días</span><div class="row">{buttons}</div></div></div></div>"""



def report_window(name_body, *, w=1000, h=760, title="Enviar un informe · CrossVoice Clipper"):
    left = (1600 - w) // 2
    top = max(40, (900 - h) // 2)
    return (f'<div class="scrim"></div><div class="secwin" style="position:absolute;left:{left}px;top:{top}px;width:{w}px;height:{h}px;display:flex;flex-direction:column">'
            f'<div class="cap"><span>{title}</span><span>×</span></div>'
            f'<div class="body" style="padding:20px 24px;display:flex;flex-direction:column;gap:14px;min-height:0;flex:1">{name_body}</div></div>')

def preview_events(open_index=0):
    rows = [
        ("11:42", "err", "No se pudo extraer «<span class='red'>archivo 3</span>»", "extraction.failed"),
        ("11:41", "warn", "No se pudo traducir un clip de «<span class='red'>archivo 3</span>»", "extraction.translation_failed"),
        ("10:05", "warn", "La carpeta «<span class='red'>carpeta 2</span>» no está disponible", "source.origin_lost"),
        ("6 dic", "err", "El modelo de lenguaje no cargó", "models.llm_load_failed"),
    ]
    out = ""
    for i, (t, lvl, msg, code) in enumerate(rows):
        name, color = LEVEL[lvl]
        out += (f'<div class="pv {"on" if i == open_index else ""}"><span class="small secondary">{t}</span><span style="display:flex">{ic(name, color, 15)}</span>'
                f'<span class="m">{msg}</span><span class="mono muted" style="font-size:11px">{code}</span></div>')
        if i == open_index:
            out += ('<div class="code" style="margin:2px 0 6px 66px;white-space:pre-wrap">Hora      07/12/2026 11:42:13 (UTC+1)\n'
                    'Datos     name = <span class="red">archivo 3</span> · reason = llm\n'
                    'Detalle   <span class="cut">[texto del modelo local quitado]</span></div>')
    return out


# ================================================================= S11.4b: «Informar en GitHub»
ISSUES_URL = "github.com/crossvoice/CrossVoiceClipper/issues/new"
PUBLIC = (f'<div class="consent">{ic("info", WARN, 15)}<span>Las incidencias de GitHub son <b style="color:var(--text)">públicas</b>. '
          'Revisa el texto antes de publicarlo.</span></div>')
NEVER_GH = (f'<div class="never">{ic("shield", OK, 15)}<span>Nunca se incluyen audio, transcripciones, textos de clips ni perfiles de voz. '
            'Los nombres de tus proyectos, archivos y personajes y las rutas de tu equipo se sustituyen. Clipper no envía nada: lo publicas tú.</span></div>')
GH_BUTTONS = btn("Cancelar") + btn("Copiar", "", "copy") + btn("Copiar y abrir GitHub", "primary", "external")
DIAG_BUTTONS = (btn("Abrir carpeta de registros", "compact", "folder") + btn("Copiar detalles", "compact", "copy")
                + btn("Informar en GitHub", "compact primary", "external"))

MARKDOWN = """### Diagnostics (CrossVoice Clipper)

- Clipper: {v} · Spanish
- OS: Windows 11 Pro 24H2 (26100)
- GPU: NVIDIA GeForce RTX 5090 · 32 GB · driver 581.57
- Errors and warnings of the last 7 days: 4

**2026-12-07 10:42:13 UTC · error · `extraction.failed`**
«<span class="red">‹archivo 3›</span>» could not be extracted.
Data: name = <span class="red">‹archivo 3›</span> · reason = llm
Detail: <span class="cut">‹a tool's text, left out›</span>

**2026-12-07 10:41:02 UTC · warning · `extraction.translation_failed`**
A clip of «<span class="red">‹archivo 3›</span>» could not be translated.
Data: name = <span class="red">‹archivo 3›</span>

**2026-12-07 09:05:40 UTC · warning · `source.origin_lost`**
The folder «<span class="red">‹carpeta 2›</span>» is not available.
Data: path = <span class="red">%USERPROFILE%\\‹carpeta 1›\\‹carpeta 2›</span>

**2026-12-06 18:12:55 UTC · error · `models.llm_load_failed`**
The language model did not load.""".format(v=VERSION)


def gh_window(body, *, w=1000, h=720, title="Informar en GitHub · CrossVoice Clipper"):
    return report_window(body, w=w, h=h, title=title)


def head(text):
    return (f'<div><h2 style="font-size:24px;margin:0">Informar en GitHub</h2><div class="secondary" style="margin-top:4px">{text}</div></div>')


def facts():
    return (f'<div class="kv" style="grid-template-columns:96px 1fr;font-size:12px"><span class="k">Clipper</span><span>{VERSION} · español</span>'
            '<span class="k">Windows</span><span>11 Pro 24H2 (26100)</span><span class="k">Gráfica</span>'
            '<span>NVIDIA GeForce RTX 5090 · 32 GB · controlador 581.57</span></div>')


def gh_a():
    right = (f'<div class="panel" style="padding:14px 16px;display:flex;flex-direction:column;gap:10px;min-width:0;background:var(--surface);flex:1;min-height:0">'
             f'<div class="spread"><h3 style="margin:0">Lo que se copiará</h3><span class="small muted">≈ 2 KB</span></div>{facts()}'
             f'<div class="label" style="margin:4px 0 0">Errores y avisos de los últimos 7 días (4)</div>'
             f'<div style="display:flex;flex-direction:column;gap:2px">{preview_events(0)}</div></div>')
    body = (head("Copia el diagnóstico y ábrelo como una incidencia en GitHub. Allí escribes qué ha pasado.")
            + right + NEVER_GH + PUBLIC + f'<div class="spread"><span></span><div class="row">{GH_BUTTONS}</div></div>')
    page("121-github-A-vista-previa", BEHIND, overlay=gh_window(body, w=960, h=780), bottom_on=True,
         tip="Lo que se copiará, como lo mostraba el formulario: los nombres sustituidos se marcan en azul.")


def gh_b():
    text = (f'<div class="code" style="flex:1;min-height:0;overflow:hidden;white-space:pre-wrap;font-size:12px;line-height:1.55">{MARKDOWN}</div>')
    body = (head("Este es el texto que se copiará, tal cual. Pégalo en la incidencia y escribe arriba qué ha pasado.")
            + f'<div class="spread"><div class="label" style="margin:0">Lo que se copiará · en inglés, para quien lo lea</div><span class="small muted">4 errores y avisos · ≈ 2 KB</span></div>'
            + text + NEVER_GH + PUBLIC + f'<div class="spread"><span></span><div class="row">{GH_BUTTONS}</div></div>')
    page("121-github-B-texto", BEHIND, overlay=gh_window(body, w=960, h=800), bottom_on=True,
         tip="El texto exacto que se pega en GitHub, en Markdown y en inglés.")


def gh_c():
    banner_ok = (f'<div class="consent" style="border-color:#2b5a8a;background:var(--selected-soft)">{ic("check", OK, 15)}<span><b style="color:var(--text)">Diagnóstico copiado.</b> '
                 'Pégalo en la incidencia que se ha abierto en tu navegador. Las incidencias de GitHub son públicas: revisa el texto antes de publicarlo. '
                 '<a>Ver lo copiado</a></span></div>')
    win = diag_window(top=banner_ok, footer_buttons=DIAG_BUTTONS, h=700, top_px=80)
    page("121-github-C-sin-ventana", BEHIND, overlay=win, bottom="issues", bottom_on=True,
         tip="Sin ventana nueva: el botón copia y abre GitHub, y el diagnóstico dice qué se ha copiado.")


def browser_issue():
    return (f'<div class="panel" style="padding:0;overflow:hidden;font-size:12px">'
            f'<div style="padding:7px 12px;border-bottom:1px solid var(--border);color:var(--muted)">{ISSUES_URL}?template=bug_report.yml</div>'
            '<div style="padding:12px 14px;display:flex;flex-direction:column;gap:8px">'
            '<div style="font-weight:600;font-size:14px">Bug report</div>'
            '<div class="label" style="margin:0">Title</div><div class="field placeholder" style="height:26px">[Bug]: </div>'
            '<div class="label" style="margin:0">What happened?</div><div class="textarea" style="height:46px"></div>'
            '<div class="label" style="margin:0">Steps to reproduce</div><div class="textarea" style="height:34px"></div>'
            '<div class="label" style="margin:0">Diagnostics · paste what «Report on GitHub» copied</div>'
            '<div class="code" style="height:44px;font-size:11px">### Diagnostics (CrossVoice Clipper)\n- Clipper: 0.24.0 · Spanish …</div></div></div>')


def states_sheet():
    footer = (f'<div class="spread" style="width:100%"><span class="small muted" style="white-space:nowrap;margin-right:10px">Solo en tu equipo · 7 días</span><div class="row">{DIAG_BUTTONS}</div></div>')
    web = (f'<div class="panel" style="padding:12px 14px;display:flex;flex-direction:column;gap:8px">'
           '<div style="font-size:18px;font-weight:600">Incidencias</div><div class="small secondary">Lo que ha fallado, con sus detalles técnicos. Se queda en tu equipo.</div>'
           f'<div class="list" style="gap:2px">{event_rows(0)}</div>{footer}</div>')
    copied = (f'<div class="row" style="gap:10px">{btn("Copiar", "", "check", OK)}<span class="small secondary">«Copiado»: el botón lo dice dos segundos.</span></div>'
              f'<div class="small secondary" style="margin-top:8px">«Copiar y abrir GitHub»: se copia, se abre la incidencia nueva en el navegador y la ventana se cierra.</div>')
    failed = (f'<div class="consent" style="border-color:#8a4040">{ic("alert", ERR, 15)}<span><b style="color:var(--text)">No se pudo copiar.</b> '
              'Selecciona el texto y cópialo a mano. GitHub no se abre.</span></div>')
    empty = (f'<div class="small">{facts()}</div><div class="small secondary" style="margin-top:8px">Sin errores ni avisos en los últimos 7 días: '
             'se copian solo los datos del equipo, y la incidencia sirve igual para una sugerencia.</div>')
    loading = (f'<div class="row" style="gap:10px"><span class="spin" style="border-color:rgba(255,255,255,.2);border-top-color:var(--accent)"></span>'
               '<span class="secondary">Reuniendo los errores y avisos…</span></div><div class="small muted" style="margin-top:8px">Los botones esperan; si falla, «Reintentar».</div>')
    many = ('<div class="small secondary">GitHub admite unos 65 000 caracteres por incidencia. Si no caben todos, van los más recientes y el texto dice '
            '«The newest 212 of 300 go».</div>')
    cases = (case(1, "Navegador: «Incidencias»", "cliente web", web)
             + case(2, "La incidencia en GitHub", "navegador · plantilla", browser_issue())
             + case(3, "Copiado", "ventana", copied)
             + case(4, "No se pudo copiar", "ventana", failed)
             + case(5, "Nada en el diagnóstico", "ventana", empty)
             + case(6, "Reuniendo el diagnóstico", "ventana", loading)
             + case(7, "Demasiados eventos", "texto copiado", many))
    sheet("122-github-hoja-estados",
          '<div class="eyebrow">S11.4b · INFORMAR EN GITHUB · COMÚN A LAS ALTERNATIVAS</div><h1>Qué puede pasar al informar en GitHub</h1>'
          '<div class="lead">El escritorio y el navegador hacen lo mismo. Clipper no envía nada: copia el diagnóstico con los nombres sustituidos y abre la incidencia (D197).</div>'
          f'<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{cases}</div>')


gh_a()
gh_b()
gh_c()
states_sheet()
print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
