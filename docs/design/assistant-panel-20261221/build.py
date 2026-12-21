"""Generate the mockups of the assistant, a panel on the right of every page, as HTML; render.ps1 makes the PNGs.

Screens: how it opens and closes (194), its width changed with the mouse (195), how it acts (196), a template from a pasted list asked in
the chat (197), the permission menu (198), other states (199) and what it may do (200). The shell helpers are copied from the M5
generator; the pages behind the panel are read from the M4 and M6 sheets, which must be built first. Pages share clipper.css and the
approved s0.css to s10.css, at 2048 x 1152. Interface copy is Spanish (my language). The project, its counts and times are illustrative.
"""

import re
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
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "download": '<path d="M12 3v12M7 10l5 5 5-5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "chevd": '<path d="M6 9l6 6 6-6"/>',
    "chevr": '<path d="M9 6l6 6-6 6"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "film": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 5v14M17 5v14M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "link": '<path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1"/><path d="M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1"/>',
    "pause": '<path d="M9 5v14M15 5v14"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "library": '<path d="M4 4h4v16H4zM10 4h4v16h-4z"/><path d="M16.5 4.6l3.8-1 3.2 15.4-3.8 1z"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8, fill="none"):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="{fill}" '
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


def sidebar(active):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in NAV)
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a>{ic("alert")}Incidencias</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


EXTRA_CSS = f"""<style>
html, body, .app {{ width:2048px; height:1152px; }}
.as-main {{ grid-template-columns:180px minmax(0,1fr) auto; }}
.link {{ color:{ACCENT}; font-size:12.5px; white-space:nowrap; display:inline-flex; align-items:center; gap:5px; }}
code {{ font-family:"Cascadia Mono", Consolas, monospace; font-size:.92em; color:{ACCENT}; }}
.as-panel {{ position:relative; background:var(--surface); border-left:1px solid var(--border); display:flex; flex-direction:column; min-height:0; box-sizing:border-box; }}
.as-grip {{ position:absolute; left:-4px; top:0; bottom:0; width:7px; display:flex; align-items:center; justify-content:center; }}
.as-grip i {{ width:4px; height:46px; border-radius:3px; background:#55545c; }}
.as-grip.on {{ background:linear-gradient(90deg, transparent 2px, var(--accent) 2px, var(--accent) 5px, transparent 5px); }}
.as-grip.on i {{ background:var(--accent); width:7px; }}
.as-cursor {{ position:absolute; left:-46px; top:50%; margin-top:34px; z-index:5; display:flex; flex-direction:column; align-items:center; gap:4px; background:var(--raised); border:1px solid var(--accent); border-radius:8px; padding:7px 12px; font-size:12px; }}
.as-rail {{ width:46px; background:var(--surface); border-left:1px solid var(--border); display:flex; flex-direction:column; align-items:center; gap:12px; padding-top:16px; }}
.as-tab {{ width:34px; height:34px; border-radius:8px; border:1px solid var(--accent); background:var(--selected); display:flex; align-items:center; justify-content:center; }}
.as-vert {{ writing-mode:vertical-rl; font-size:12.5px; color:{SECONDARY}; letter-spacing:.03em; }}
.as-title {{ display:inline-flex; align-items:center; gap:7px; border:1px solid var(--accent); background:var(--selected); border-radius:5px; padding:3px 10px; font-size:12px !important; }}
.as-title em {{ font-style:normal; color:{SECONDARY}; font-size:11px; }}
.as-head {{ display:flex; align-items:center; gap:10px; padding:14px 14px 12px 18px; border-bottom:1px solid var(--border); font-size:15px; }}
.as-ctx {{ display:inline-flex; align-items:center; gap:6px; font-size:12px; color:{SECONDARY}; border:1px solid var(--border); border-radius:12px; padding:2px 9px; }}
.as-head .ib {{ width:28px; height:28px; display:inline-flex; align-items:center; justify-content:center; }}
.as-msgs {{ flex:1; min-height:0; overflow:hidden; padding:16px 18px; display:flex; flex-direction:column; gap:13px; font-size:14px; line-height:1.5; }}
.as-me {{ align-self:flex-end; max-width:86%; background:var(--selected); border:1px solid #2b5a8a; border-radius:12px 12px 3px 12px; padding:9px 13px; }}
.as-att {{ display:flex; align-items:center; gap:8px; margin-top:8px; padding:6px 9px; border-radius:7px; background:#0f2438; font-size:12.5px; color:{SECONDARY}; }}
.as-card {{ border:1px solid var(--border); border-radius:9px; background:var(--raised); padding:12px 14px; display:flex; flex-direction:column; gap:9px; }}
.as-card.as-ask {{ border-color:#2b5a8a; }}
.as-card.as-del {{ border-color:#6b3434; }}
.as-card .ct {{ display:flex; align-items:center; gap:9px; font-size:14px; }}
.cs {{ font-size:12.5px; color:{SECONDARY}; line-height:1.45; }}
.cn {{ font-size:12px; color:{MUTED}; }}
.as-table {{ display:grid; grid-template-columns:1fr 1fr 1fr; gap:5px; }}
.as-table div {{ display:flex; justify-content:space-between; padding:4px 10px; border-radius:5px; background:var(--surface); font-size:12.5px; }}
.as-done {{ display:flex; align-items:center; gap:9px; font-size:13px; border:1px solid #2f5e45; background:#101A15; border-radius:8px; padding:8px 12px; }}
.as-next {{ display:flex; align-items:center; gap:8px; font-size:12.5px; color:{MUTED}; padding-left:4px; }}
.as-step {{ display:flex; align-items:flex-start; gap:11px; padding:8px 0; border-top:1px solid #2c2c31; font-size:13.5px; }}
.as-step .check, .as-step > svg, .as-step .as-spin {{ margin-top:3px; }}
.as-spin {{ width:14px; height:14px; border-radius:50%; border:2px solid #34506e; border-top-color:var(--accent); flex:none; box-sizing:border-box; display:inline-block; }}
.as-wait {{ display:flex; align-items:center; gap:10px; font-size:13px; color:{SECONDARY}; }}
.as-comp {{ position:relative; padding:10px 14px 9px 18px; border-top:1px solid var(--border); }}
.as-box {{ border:1px solid var(--secondary); border-radius:10px; background:var(--window); padding:10px 10px 9px 13px; display:flex; flex-direction:column; gap:10px; }}
.as-text {{ min-height:38px; font-size:14px; }}
.as-mode {{ display:inline-flex; align-items:center; gap:7px; font-size:12.5px; border:1px solid var(--border); border-radius:7px; padding:4px 9px; white-space:nowrap; }}
.as-send {{ width:30px; height:30px; border-radius:8px; background:var(--accent); display:inline-flex; align-items:center; justify-content:center; }}
.as-send.off {{ opacity:.4; }}
.as-send.stop {{ background:var(--raised); border:1px solid var(--border); }}
.as-foot {{ display:flex; align-items:center; gap:6px; font-size:11.5px; color:{MUTED}; margin:7px 0 0 3px; }}
.as-rows {{ border:1px solid var(--border); border-radius:7px; background:var(--surface); }}
.as-row {{ display:grid; grid-template-columns:18px 172px minmax(0,1fr) 14px; gap:10px; align-items:center; padding:6px 11px; border-bottom:1px solid #232328; font-size:13px; }}
.as-row b {{ display:flex; gap:7px; align-items:center; font-weight:600; }}
.as-row .d {{ color:{SECONDARY}; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; font-size:12.5px; }}
.as-more {{ font-size:12px; color:{MUTED}; padding:6px 11px; }}
.as-menu {{ position:absolute; left:18px; bottom:82px; width:390px; background:var(--raised); border:1px solid var(--border); border-radius:10px; padding:8px; box-shadow:0 18px 44px rgba(0,0,0,.65); z-index:4; }}
.as-cap {{ font-size:12px; color:{SECONDARY}; padding:5px 10px; display:flex; justify-content:space-between; }}
.as-cap span {{ color:{MUTED}; }}
.as-pm {{ display:grid; grid-template-columns:20px 1fr 16px; gap:11px; padding:8px 10px; border-radius:7px; font-size:13.5px; line-height:1.4; }}
.as-pm.on {{ background:var(--hover); }}
.as-pm.later {{ opacity:.45; background:transparent; }}
.as-menu .sep {{ height:1px; background:var(--border); margin:7px 4px; }}
.as-mini {{ display:flex; flex-direction:column; gap:10px; min-height:0; }}
.as-mini .as-panel {{ flex:1; border:1px solid var(--border); border-radius:9px; }}
.as-mini .as-grip {{ display:none; }}
.as-can {{ display:flex; flex-direction:column; padding:10px 0; border-top:1px solid #232328; font-size:14px; }}
.as-can span {{ font-size:12.5px; color:{SECONDARY}; margin-top:1px; }}
</style>"""


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


P["chat"] = '<path d="M4 5h16v11H11l-5 4v-4H4z"/><path d="M8 10.5h.01M12 10.5h.01M16 10.5h.01"/>'
P["send"] = '<path d="M12 19V5M6 11l6-6 6 6"/>'
P["hand"] = '<path d="M8 12V5.5a1.5 1.5 0 0 1 3 0V11M11 10.5v-6a1.5 1.5 0 0 1 3 0V11M14 11V6a1.5 1.5 0 0 1 3 0v8a6 6 0 0 1-6 6c-3 0-4.4-1.6-5.6-4L4 13.2a1.4 1.4 0 0 1 2.4-1.4L8 14"/>'
P["shield"] = '<path d="M12 3l8 3v6c0 5-3.4 8-8 9-4.6-1-8-4-8-9V6z"/><path d="M8.5 12l2.5 2.5 4.5-5"/>'
P["off"] = '<circle cx="12" cy="12" r="9"/><path d="M5.6 5.6l12.8 12.8"/>'
P["undo"] = '<path d="M8 5L4 9l4 4"/><path d="M4 9h10a5 5 0 0 1 0 10h-3"/>'
P["list"] = '<path d="M9 6h11M9 12h11M9 18h11"/><path d="M4.5 6h.01M4.5 12h.01M4.5 18h.01"/>'
P["clock"] = '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>'
P["book"] = '<path d="M5 4h11a3 3 0 0 1 3 3v13H8a3 3 0 0 1-3-3z"/><path d="M5 17a3 3 0 0 1 3-3h11"/>'
P["resize"] = '<path d="M4 12h16M8 8l-4 4 4 4M16 8l4 4-4 4"/>'

MODEL = "Qwen4-35B-A3B"
HERE_DESIGN = HERE.parent
WIDTH = 460


# ================================================================= pages already drawn, behind the panel
def foreign(path):
    """The styles and the main content of a page of an earlier sheet."""
    html = (HERE_DESIGN / path).read_text(encoding="utf-8")
    styles = "".join(re.findall(r"<style>.*?</style>", html, re.S))
    main = re.search(r'<main class="content"[^>]*>(.*)</main>', html, re.S).group(1)
    return styles + re.sub(r"<style>.*?</style>", "", main, flags=re.S)


LIBRARY = foreign("m4-library-covers-20261221/html/182-cuadricula-B-compacta-aparte.html")
SUMMARY = foreign("m4-library-covers-20261221/html/183-portada-A4-en-el-proyecto.html")
# Two more sources, still to extract.
SUMMARY = re.sub(r'<span class="pill ok">[^<]*Extracción terminada[^<]*</span>', pill("2 fuentes sin extraer", "warn"), SUMMARY).replace("2 fuentes<", "4 fuentes<").replace('Fuentes <span class="count">2', 'Fuentes <span class="count">4')
DRAFT = foreign("m6-templates-model-20261221/html/191-borrador-A-tarjetas.html")
CATEGORIES = re.sub(r'<span class="btn accent-outline">.*?</span>', "", foreign("m6-templates-model-20261221/html/188-empezar-A-boton-aparte.html"), count=1, flags=re.S)


# ================================================================= the panel
def head(context="Mandalorian", close=True):
    c = f'<span class="as-ctx">{ic("folder" if context else "grid", SECONDARY, 13)}{context or "Todo Clipper"}</span>'
    return (f'<div class="as-head">{ic("chat", ACCENT, 19)}<b>Asistente</b>{c}<span class="grow"></span><span class="ib">{ic("plus", SECONDARY, 17)}</span>'
            f'<span class="ib">{ic("chevr", SECONDARY, 17)}</span></div>')


def me(text):
    return f'<div class="as-me">{text}</div>'


def it(text):
    return f'<div class="as-it">{text}</div>'


def card(inner, cls=""):
    return f'<div class="as-card {cls}">{inner}</div>'


def ask_card(title, text, action, note, icon="hand"):
    return card(f'<div class="ct">{ic(icon, ACCENT, 17)}<b>{title}</b></div><div class="cs">{text}</div><div class="cn">{note}</div>'
                f'<div class="row" style="justify-content:flex-end;gap:8px">{btn("Cancelar", "compact")}{btn(action, "compact primary")}</div>', "as-ask")


def done_line(text, undo=True):
    u = f'<span class="link">{ic("undo", ACCENT, 13)}Deshacer</span>' if undo else ""
    return f'<div class="as-done">{ic("check", OK, 15, 2.4)}<span class="grow">{text}</span>{u}</div>'


def mode_button(icon="hand", label="Preguntar cada vez", color=ACCENT):
    return f'<span class="as-mode">{ic(icon, color, 14)}{label}{ic("chevd", SECONDARY, 12, 2.2)}</span>'


def composer(text="", mode="", busy=False, over="", model=f"{MODEL}, en tu equipo. Puede equivocarse."):
    t = f'{text}<span style="color:{ACCENT}">|</span>' if text else f'<span style="color:{MUTED}">Pregunta algo o pide que lo haga…</span>'
    send = f'<span class="as-send stop">{ic("x", TEXT, 14, 2.4)}</span>' if busy else f'<span class="as-send{"" if text else " off"}">{ic("send", ON_ACCENT, 16, 2.4)}</span>'
    return (f'<div class="as-comp">{over}<div class="as-box"><div class="as-text">{t}</div><div class="row" style="gap:8px">{mode or mode_button()}<span class="grow"></span>{send}</div></div>'
            f'<div class="as-foot">{ic("chip", MUTED, 12)}{model}</div></div>')


def panel(messages, *, context="Mandalorian", comp="", width=WIDTH, drag=False):
    grip = f'<div class="as-grip{" on" if drag else ""}"><i></i></div>'
    cursor = f'<div class="as-cursor">{ic("resize", TEXT, 20, 2.2)}<span>{width} px</span></div>' if drag else ""
    return f'<aside class="as-panel" style="width:{width}px">{grip}{cursor}{head(context)}<div class="as-msgs">{messages}</div>{comp or composer()}</aside>'


RAIL = f'<aside class="as-rail"><span class="as-tab">{ic("chat", TEXT, 19)}</span><span class="as-vert">Asistente</span></aside>'


def shell(name, body, side="", *, active="projects", status="CrossVoice Clipper · Mandalorian", tip="Ctrl + J abre y cierra el asistente en cualquier página.", title_button=""):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    main = f'<main class="content" style="position:relative">{body}</main>'
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls">{title_button}<span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main as-main">{sidebar(active)}{main}{side}</div>
<div class="footer"><b>Consejo:</b><span style="color:{OK};margin-right:6px">{ic("bulb", OK, 13)}</span>{tip}<span class="right">{status}</span></div>
</div>{EXTRA_CSS}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def table(rows):
    return '<div class="as-table">' + "".join(f'<div><span>{a}</span><b>{b}</b></div>' for a, b in rows) + "</div>"


MISSING = (me("¿Qué le falta a Mando?")
           + it("Mando tiene 96 clips publicados en 17 de las 18 categorías. No tiene ninguno de <code>cry</code>, y estas van justas:")
           + card(table([("cry", "—"), ("sorry", "2"), ("scream", "2"), ("laugh", "3"), ("insult", "3"), ("effort", "3")])
                  + f'<div class="cn">Contado por Clipper en este proyecto.</div><div class="row" style="gap:16px"><span class="link">Ver los dudosos de Mando · 23</span><span class="link">Cobertura</span></div>')
           + it("Tiene 23 clips dudosos: si apruebas los buenos, algunas suben sin extraer más."))

# ================================================================= 194 · how it opens and closes
shell("194-abrir-A1-pestana-cerrado", LIBRARY, RAIL)
shell("194-abrir-A2-abierto", LIBRARY, panel(MISSING))
TITLE = f'<span class="as-title">{ic("chat", TEXT, 14)}Asistente<em>Ctrl + J</em></span>'
shell("194-abrir-B-boton-arriba-cerrado", LIBRARY, "", title_button=TITLE)

# ================================================================= 195 · resized with the mouse
shell("195-ancho-arrastrando", LIBRARY, panel(MISSING, width=600, drag=True), tip="Arrastra el borde izquierdo del asistente; Clipper recuerda el ancho. Doble clic vuelve al normal.")

# ================================================================= 196 · how it acts
ORDER = me("Activa la reducción de ruido, quita <code>insult</code> de este proyecto y extrae lo que falta")
shell("196-acciones-A-una-a-una", SUMMARY, panel(
    ORDER + it("Son tres cosas. Las hago por orden y te pregunto cada una.") + done_line("Reducción de ruido activada en «Mandalorian»")
    + ask_card("Desactivar <code>insult</code> en «Mandalorian»", "Los 3 clips publicados se quedan en la Biblioteca. Las próximas extracciones no la buscan.", "Desactivar", "Se puede deshacer.")
    + f'<div class="as-next">{ic("clock", MUTED, 14)}Después: extraer lo que falta</div>'))


def step(n, title, text, state="todo"):
    mark = {"todo": f'<span class="check on">{ic("check", ON_ACCENT, 12, 3)}</span>', "done": ic("check", OK, 17, 2.4), "now": '<span class="as-spin"></span>'}[state]
    right = f'<span class="link">{ic("undo", ACCENT, 13)}Deshacer</span>' if state == "done" else f'<span class="link">Parar</span>' if state == "now" else ""
    return f'<div class="as-step">{mark}<div class="grow"><b>{title}</b><div class="cs">{text}</div></div>{right}</div>'


S1 = ("Activar la reducción de ruido", "En «Mandalorian». Se puede deshacer.")
S2 = ("Desactivar <code>insult</code>", "Sus 3 clips publicados se quedan. Se puede deshacer.")
S3 = ("Extraer lo que falta", "2 fuentes, unos 14 min con la gráfica. Se puede parar.")
shell("196-acciones-B1-plan", SUMMARY, panel(
    ORDER + it("Esto es lo que haría. Quita lo que no quieras.")
    + card(f'<div class="ct">{ic("list", ACCENT, 17)}<b>3 pasos</b></div>' + step(1, *S1) + step(2, *S2) + step(3, *S3)
           + f'<div class="row" style="justify-content:flex-end;gap:8px;margin-top:4px">{btn("Cancelar", "compact")}{btn("Hacer los 3", "compact primary")}</div>', "as-ask")))
shell("196-acciones-B2-plan-en-marcha", SUMMARY, panel(
    ORDER + it("Esto es lo que haría. Quita lo que no quieras.")
    + card(f'<div class="ct">{ic("list", ACCENT, 17)}<b>2 de 3 pasos hechos</b></div>' + step(1, "Reducción de ruido activada", "En «Mandalorian»", "done") + step(2, "<code>insult</code> desactivada", "En «Mandalorian»", "done")
           + step(3, "Extrayendo", "S01E02.mkv · 1 de 2 · quedan unos 11 min", "now") + '<div class="bar" style="background:#34343B"><i style="width:22%"></i></div>')
    + it("Puedes cerrar el asistente: la extracción sigue en su banner, como siempre."), comp=composer("¿Cuántos clips nuevos lleva?")))

# ================================================================= 197 · a template from a pasted list, asked in the chat
PASTED = me(f'Crea una plantilla con esto<div class="as-att">{ic("list", SECONDARY, 14)}Texto pegado · 18 líneas<span class="link">Ver</span></div>')
FOUND = it("Salen 18 categorías. Para 10 ya hay una sugerencia de Clipper y he escrito las otras 8. Dos conviene mirarlas.")
ROWS = [("saludo", "Iniciar el contacto con un saludo dirigido a otra persona.", 1, 0), ("gracias", "Expresar gratitud por ayuda, favores o acciones recibidas.", 1, 0),
        ("necesito curación", "Pedir atención médica o curación para uno mismo o para otro.", 1, 0),
        ("recargando", "El hablante avisa de que está recargando o sin munición y no puede disparar un momento.", 1, 0),
        ("enemigo a la vista", "El hablante avisa a los demás de que ve a un enemigo o señala dónde está.", 1, 0),
        ("francotirador", "Avisar de que hay un tirador enemigo a distancia.", 1, 0), ("agruparse", "Pedir a los compañeros que se reúnan en un mismo punto.", 1, 0),
        ("definitiva lista", "El hablante dice que su habilidad más fuerte está cargada y que puede usarla ya.", 1, 0),
        ("definitiva casi lista", "El hablante dice que a su habilidad más fuerte le falta poco para estar cargada.", 1, 1),
        ("cambio de héroe", "El hablante pide a un compañero que cambie de personaje porque el suyo no funciona.", 1, 1),
        ("aliado caído", "Avisar de que un compañero ha muerto o está fuera de combate.", 1, 0), ("eliminación", "Confirmar que un enemigo ha caído.", 1, 0),
        ("racha", "El hablante presume de llevar varias eliminaciones seguidas.", 1, 0)]
DRAFT_ROWS = "".join(f'<div class="as-row"><span class="check on">{ic("check", ON_ACCENT, 12, 3)}</span><b>{n}{ic("alert", WARN, 13) if w else ""}</b><span class="d">{d}</span>{ic("chevr", SECONDARY, 14)}</div>' for n, d, _, w in ROWS)
GLOBAL = dict(active="categories", status="CrossVoice Clipper · Gestión global")
CHANGE = "Junta las dos de la definitiva en una"
shell("197-plantilla-A-en-el-panel", CATEGORIES, panel(
    PASTED + FOUND + card(f'<div class="ct">{ic("tag", ACCENT, 17)}<b>Shooter por equipos</b><span class="tag draft">Borrador</span><span class="grow"></span><span class="small secondary">16 de 18 marcadas</span></div>'
                          + f'<div class="as-rows">{DRAFT_ROWS}<div class="as-more">5 más abajo</div></div><div class="row" style="justify-content:flex-end;gap:8px">{btn("Descartar", "compact")}{btn("Crear plantilla con 16", "compact primary")}</div>', "as-ask"),
    context="", width=720, comp=composer(CHANGE)), **GLOBAL)
shell("197-plantilla-B-en-el-centro", DRAFT, panel(
    PASTED + FOUND + card(f'<div class="ct">{ic("tag", ACCENT, 17)}<b>Shooter por equipos</b><span class="tag draft">Borrador</span></div><div class="cs">Lo tienes abierto en el centro para revisarlo. No es una plantilla hasta que pulses «Crear plantilla».</div>')
    + it("También puedes pedirme los cambios aquí."), context="", comp=composer(CHANGE)), **GLOBAL)


# ================================================================= 198 · the permission menu
def mode(icon, title, text, on=False, later=False):
    return (f'<div class="as-pm{" on" if on else ""}{" later" if later else ""}">{ic(icon, ACCENT if on else TEXT, 17)}<div><b>{title}</b><div class="cs">{text}</div></div>{ic("check", ACCENT, 15, 2.4) if on else ""}</div>')


MENU = ('<div class="as-menu"><div class="as-cap">Acciones en Clipper</div>' + mode("off", "Desactivado", "Solo responde")
        + mode("hand", "Preguntar cada vez", "Confirmas cada acción antes de que se haga", True)
        + mode("shield", "Revisión automática", "Lo que se puede deshacer va solo; el resto te lo pregunta")
        + '<div class="sep"></div><div class="as-cap">Internet, para buscar en wikis<span>Más adelante</span></div>' + mode("off", "Desactivado", "Nada sale de tu equipo", True, True)
        + mode("hand", "Preguntar cada vez", "Revisas cada petición antes de que salga", later=True) + mode("shield", "Revisión automática", "Clipper comprueba cada petición", later=True) + "</div>")
shell("198-permiso", LIBRARY, panel(MISSING, comp=composer(over=MENU)))

# ================================================================= 199 · other states, side by side
def mini(title, messages, comp):
    return f'<div class="as-mini"><h3>{title}</h3>{panel(messages, comp=comp, width=440)}</div>'


GUIDE = card(f'<div class="ct">{ic("book", ACCENT, 17)}<b>En la guía</b></div><span class="link">Voces › Corregir a quién pertenece una frase</span><span class="link">La Biblioteca › Cambiar el personaje de un clip</span><span class="link">Voces › Añadir más muestras</span>')
WHO = me("Confunde a dos personajes, ¿qué hago?")
STATES = (mini("El modelo se está cargando", WHO + GUIDE + f'<div class="as-wait"><span class="as-spin"></span>Cargando el modelo… 6 s<span class="grow"></span><span class="link">Cancelar</span></div>', composer(busy=True))
          + mini("Hay una extracción en marcha", WHO + GUIDE + f'<div class="as-wait"><span class="as-spin"></span>Esperando a la extracción, unos segundos<span class="grow"></span><span class="link">Cancelar</span></div>', composer(busy=True))
          + mini("Sin modelo de lenguaje", WHO + GUIDE + it("Sin el modelo de lenguaje solo puedo buscar en la guía.") + card(f'<div class="ct">{ic("download", WARN, 17)}<b>Falta el modelo</b></div><div class="cs">Es el mismo que usa «Extraer».</div><div class="row" style="justify-content:flex-end">{btn("Ir a Modelos", "compact")}</div>'), composer(model="Sin modelo de lenguaje."))
          + mini("Borrar", me("Borra el proyecto Mandalorian") + it("Esto es lo que se borraría. También con «Revisión automática» te lo pregunto.")
                 + card(f'<div class="ct">{ic("trash", ERR, 17)}<b>Eliminar «Mandalorian»</b></div><div class="cs">2 fuentes, 4 voces con sus muestras y 171 clips, 128 publicados. Ocupa 1,6 GB y va entero a la Papelera de reciclaje.</div>'
                        f'<div class="row" style="justify-content:flex-end;gap:8px">{btn("Cancelar", "compact")}{btn("Eliminar proyecto", "compact danger", "trash")}</div>', "as-del"), composer()))
shell("199-otros-estados", f'<h1 style="font-size:30px;margin:0 0 14px">Otros estados del asistente</h1><div style="display:grid;grid-template-columns:repeat(4,440px);gap:12px;flex:1;min-height:0">{STATES}</div>', "")


# ================================================================= 200 · what it may do
def column(icon, color, title, note, items):
    return (f'<div class="panel" style="padding:20px 22px"><div class="row">{ic(icon, color, 20)}<h2>{title}</h2></div><div class="secondary" style="margin:6px 0 14px;font-size:13px">{note}</div>'
            + "".join(f'<div class="as-can"><b>{a}</b><span>{b}</span></div>' for a, b in items) + "</div>")


shell("200-que-puede-hacer", '<div class="eyebrow">EL ALCANCE</div><h1>Qué puede hacer el asistente</h1><p class="subtitle">Todo lo que puedes hacer tú en Clipper. Con «Preguntar cada vez», te lo pregunta todo antes.</p>'
      '<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:16px;margin-top:20px">'
      + column("undo", OK, "Se puede deshacer", "En «Revisión automática» van solas y muestran «Deshacer».", [
          ("Activar o desactivar categorías", "en el proyecto abierto"), ("Cambiar ajustes del proyecto", "ruido, volumen, composición, plantilla"),
          ("Pausar y reanudar", "extracción y preparación"), ("Crear un proyecto o una plantilla", "también desde una lista pegada"),
          ("Añadir una categoría a una plantilla", "dice a cuántos proyectos llega"), ("Abrir y filtrar", "«enséñame los dudosos de Mando»: no cambia nada")])
      + column("hand", ACCENT, "Siempre te pregunta", "Gastan tiempo, o deciden algo que se decide oyendo.", [
          ("Extraer, componer y exportar", "con los recuentos y el tiempo a la vista"), ("Añadir fuentes", "carpetas y archivos que tú eliges"), ("Volver a clasificar dudosos", "dice cuántos cambian"),
          ("Aprobar, rechazar o cambiar clips", "los que tú le digas, con la lista delante"), ("Decir quién habla en Voces", "la frase y el personaje que tú le digas"),
          ("Cambiar modelos, carpeta o idioma", "con lo que ocupa o tarda")])
      + column("trash", ERR, "Siempre te pregunta, y borra", "La tarjeta dice qué se pierde y si va a la Papelera. Nunca va dentro de un «Hacer los 3».", [
          ("Eliminar un proyecto", "va a la Papelera de reciclaje"), ("Quitar una fuente", "con sus frases y sus clips"), ("Eliminar un personaje", "con sus muestras"),
          ("Eliminar una plantilla o una categoría", "dice a qué proyectos afecta"), ("Quitar un modelo", "hay que volver a descargarlo"), ("Rehacer toda la Biblioteca", "descarta los clips hechos")]) + "</div>", "",
      status="CrossVoice Clipper")
