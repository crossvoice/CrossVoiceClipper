"""Generate the S10 (error reports and version notice) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S10 needs (D133-D137): where a report starts, as in Overlay (101, two alternatives) and the
new-version notice (103, three alternatives). The report form (102) and its states (104) were removed with the sending in
S11.4b (D197). Numbering continues S9's 91-93. The shell helpers are copied from the S9 generator; pages share
clipper.css, the approved s0.css to s9.css and this folder's s10.css. Interface copy is Spanish (my language);
projects, files, events, versions and references are illustrative.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s3-sources-20261118/s3.css", "../../s4-voices-20261119/s4.css",
       "../../s5-extraction-20261119/s5.css", "../../s7-library-editing-20261119/s7.css",
       "../../s8-exports-20261120/s8.css", "../../s9-robustness-20261207/s9.css", "../s10.css"]
VERSION = "0.10.0"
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


# ================================================================= 101 where a report starts
def start_a():
    win = diag_window(footer_buttons=btn("Abrir carpeta de registros", "compact", "folder") + btn("Copiar detalles", "compact", "copy")
                      + btn("Enviar informe", "compact primary", "send"))
    tooltip = ('<div class="tooltip" style="left:150px;bottom:118px">Ver incidencias y diagnóstico · 2 errores en los últimos 7 días</div>')
    page("101-inicio-A-incidencias", BEHIND, overlay=win + tooltip, bottom="issues", bottom_on=True,
         tip="«Incidencias» abre el diagnóstico; desde ahí se envía un informe, como en CrossVoice Overlay.")


def start_b():
    top = (f'<div class="spread" style="padding-bottom:8px;border-bottom:1px solid var(--border)"><div><div style="font-weight:600;font-size:15px">¿Algo no funciona o tienes una idea?</div>'
           f'<div class="small secondary">Envía un informe a CrossVoice. Verás todo lo que contiene antes de enviarlo.</div></div>'
           f'<div class="row" style="gap:12px"><span class="linkish small">Informes enviados (2)</span>{btn("Enviar informe", "compact primary", "send")}</div></div>')
    win = diag_window(title="Informes · CrossVoice Clipper", top=top, h=680, top_px=90)
    page("101-inicio-B-informes", BEHIND, overlay=win, bottom="reports", bottom_on=True,
         tip="«Informes» reúne el diagnóstico y el envío de informes en una sola ventana.")


# ================================================================= 103 the new-version notice
PROJECTS_BEHIND = BEHIND


def notice_a():
    cap = f'<span class="capnotice">Hay una nueva versión disponible: {NEWER}<span class="mini">Descargar</span></span>'
    page("103-version-A-titulo", PROJECTS_BEHIND, capnote=cap,
         tip="El aviso aparece junto a la versión, como en CrossVoice Overlay; «Descargar» abre la página de la versión en GitHub.")


def notice_b():
    note = (f'<div class="banner info" style="margin-bottom:12px">{ic("download", ACCENT, 20)}<div class="grow">'
            f'<div class="t">Hay una nueva versión de CrossVoice Clipper: {NEWER}</div>'
            f'<div class="s">Tienes la {VERSION}. Clipper no instala nada por sí mismo: descarga el instalador y ejecútalo cuando quieras. Tus proyectos se conservan.</div></div>'
            f'<div class="row" style="gap:8px">{btn("Descargar", "compact primary", "external")}{btn("Ahora no", "compact")}</div></div>')
    page("103-version-B-aviso", note + PROJECTS_BEHIND,
         tip="«Ahora no» lo oculta hasta el próximo arranque.")


def notice_c():
    foot = (f'<span class="footnotice">{ic("download", ACCENT, 13)}Nueva versión {NEWER}<span class="mini">Descargar</span></span>')
    page("103-version-C-pie", PROJECTS_BEHIND, footnote=foot,
         tip="El aviso ocupa el lugar del estado en la barra inferior hasta que cierras Clipper.")


start_a()
start_b()
notice_a()
notice_b()
notice_c()
print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
