"""Generate the M5 («Duplicate a project») mockups as HTML; render.ps1 makes the PNGs.

Screens: duplicating a project with the parts chosen (185, three alternatives and a sheet with what each part carries; A as
chosen, with the clips as a fourth part), the
copy while it is made (186, two) and confirmed voices that come without their sources (187, two). The shell helpers are copied
from the M2 generator; Proyectos is ProjectsView.xaml's list with 179 A with B, the dialogs follow 32 B's «Crear proyecto»
and Voces is VoicesView.xaml with D250's order. Pages share clipper.css and the approved s0.css to s10.css. Interface copy is
Spanish (my language). The projects, counts, sizes and lines are illustrative.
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
table.stab {{ table-layout:fixed; }}
table.stab th {{ padding:8px 12px; }}
table.stab td {{ padding:7px 12px; height:49px; border-bottom-color:#232328; overflow:hidden; }}
table.stab tr.ep td {{ padding:4px 12px; height:39px; color:{SECONDARY}; }}
table.stab tr.tools td {{ height:47px; }}
.nm {{ font-weight:600; font-size:14px; color:{TEXT}; white-space:nowrap; }}
.watch {{ padding:1px 8px; }}
.cb {{ width:16px; height:16px; border:1.5px solid {SECONDARY}; border-radius:3px; display:inline-block; flex:none; }}
.sel {{ display:inline-flex; align-items:center; gap:8px; width:160px; min-height:30px; padding:3px 10px; border:1px solid var(--border); border-radius:6px; font-size:13px; color:{TEXT}; }}
.sel::after {{ content:"▾"; margin-left:auto; color:{SECONDARY}; font-size:10px; }}
.ibtn {{ width:30px; height:30px; border-radius:6px; display:inline-flex; align-items:center; justify-content:center; color:{TEXT}; flex:none; }}
.ibtn.on {{ background:var(--hover); box-shadow:inset 0 0 0 1px #3d5068; }}
.ibtn.danger {{ border:1px solid #5a3434; color:{ERR}; }}
.fst {{ width:200px; }}
.fst .lbl {{ display:flex; justify-content:space-between; font-size:12px; color:{SECONDARY}; }}
.fst .bar {{ height:4px; margin-top:4px; }}
.dotl {{ display:inline-flex; align-items:center; gap:8px; font-size:12px; color:{SECONDARY}; }}
.dotl i {{ width:7px; height:7px; border-radius:50%; display:inline-block; }}
.addtile {{ padding:16px 16px 14px; }}
.chosen {{ border:1px solid var(--border); border-radius:7px; background:var(--raised); padding:9px 12px; }}
.strip {{ display:flex; align-items:center; gap:16px; padding:8px 10px 8px 14px; border:1px solid var(--border); border-radius:8px; background:var(--raised); margin-bottom:10px; }}
.strip .bar {{ flex:1; background:#34343B; }}
.menu .mi .k {{ color:{MUTED}; font-size:12px; }}
.menu .mi.off {{ color:#6E6D75; }}
.menu .mi.new {{ background:var(--hover); }}
.prow {{ display:grid; grid-template-columns:1fr 100px 90px 80px 120px 140px 140px 96px; align-items:center; height:62px; padding:0 10px; border-bottom:1px solid #1d1d21; font-size:13px; position:relative; }}
.prow.head {{ height:auto; padding:8px 10px; border-bottom:1px solid var(--border); font-size:12px; color:{SECONDARY}; }}
.prow.hover {{ background:#18181B; }}
.prow .act {{ display:flex; justify-content:flex-end; }}
.btn.default {{ box-shadow:0 0 0 2px var(--window), 0 0 0 4px var(--focus); }}
</style>"""


def page(name, body, *, tip, status, active="projects", overlay=""):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}{EXTRA_CSS}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(active)}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:{OK};margin-right:6px">{ic("bulb", OK, 13)}</span>{tip}<span class="right">{status}</span></div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


# ================================================================= illustrative data
# «Futurama» is a watched folder of 158 episodes: 64 h of audio, 8,5 GB of audio copies, about 120 MB of text, voices and
# preparation, 4 characters with 115 confirmed references and 6.842 clips.
ORIGINAL = "Futurama"
COPY = "Futurama (copia)"
AUDIO = "8,5 GB"
CLIPS = "6.842"
EPISODES = "158"

M5_CSS = f"""<style>
.part {{ display:grid; grid-template-columns:18px 1fr auto; gap:13px; align-items:flex-start; padding:12px 14px; border:1px solid var(--border); border-radius:8px; }}
.part.on {{ border-color:#2b5a8a; background:var(--selected-soft); }}
.part .check {{ margin-top:3px; width:17px; height:17px; }}
.part .t {{ font-weight:600; font-size:14px; }}
.part .n {{ font-size:12px; color:{SECONDARY}; font-weight:400; margin-left:8px; }}
.part .s {{ font-size:12px; color:{SECONDARY}; margin-top:2px; line-height:1.45; }}
.part .r {{ font-size:12px; color:{MUTED}; white-space:nowrap; margin-top:2px; }}
.part.off .t {{ color:{SECONDARY}; }}
.out {{ display:grid; grid-template-columns:18px 1fr; gap:13px; padding:4px 14px; font-size:12px; color:{SECONDARY}; line-height:1.45; }}
.save {{ border:1px solid var(--border); border-radius:8px; background:var(--raised); padding:11px 14px; display:grid; grid-template-columns:1fr 1fr; gap:18px; }}
.modal {{ display:flex; flex-direction:column; gap:14px; padding:24px 26px; }}
.sheet {{ display:grid; grid-template-columns:repeat(4, 1fr); gap:14px; }}
.sheet .panel {{ padding:15px 16px; }}
.sheet h3 {{ display:flex; gap:9px; align-items:center; font-size:15px; margin-bottom:9px; }}
.sheet ul, .rules ul {{ margin:0; padding:0 0 0 16px; font-size:12.5px; line-height:1.5; color:{TEXT}; }}
.sheet li {{ margin-bottom:4px; }}
.sheet li.no {{ color:{SECONDARY}; }}
.sheet .foot {{ font-size:12px; color:{SECONDARY}; line-height:1.45; margin-top:9px; padding-top:9px; border-top:1px solid var(--border); }}
.combo {{ display:grid; grid-template-columns:70px 64px 56px 52px 1fr; font-size:12.5px; align-items:center; padding:7px 4px; border-bottom:1px solid #1d1d21; }}
.combo.head {{ font-size:12px; color:{SECONDARY}; border-bottom:1px solid var(--border); }}
.rule {{ display:grid; grid-template-columns:18px 1fr; gap:10px; font-size:12.5px; line-height:1.45; padding:5px 0; }}
.rule b {{ font-weight:600; }}
.rule span {{ color:{SECONDARY}; }}
.menu.static {{ position:static; box-shadow:none; width:auto; }}
.menu.static .mi {{ padding:6px 9px; font-size:12.5px; }}
.refrow {{ display:grid; grid-template-columns:34px 1fr auto auto; gap:12px; align-items:center; padding:9px 12px; border:1px solid var(--border); border-radius:8px; background:#18181B; }}
.refrow .pb {{ width:34px; height:34px; border-radius:50%; border:1px solid var(--border); display:flex; align-items:center; justify-content:center; background:var(--surface); }}
.refrow .pb.off {{ opacity:.35; }}
</style>"""


def m5_page(name, body, **kw):
    page(name, M5_CSS + body, **kw)


def tick(on=True):
    return f'<span class="check{" on" if on else ""}">{ic("check", ON_ACCENT, 12, 3) if on else ""}</span>'


def part(title, count, text, right="", on=True, extra="", locked=False):
    return (f'<div class="part {"on" if on else "off"}"{' style="opacity:.55"' if locked else ""}>{tick(on)}<div><div class="t">{title}<span class="n">{count}</span></div>'
            f'<div class="s">{text}</div>{extra}</div><div class="r">{right}</div></div>')


def modal(inner, width=700):
    return f'<div class="scrim"><div class="modal" style="width:{width}px">{inner}</div></div>'


def modal_head(eyebrow, title, close=True):
    x = ic("x", SECONDARY, 20) if close else ""
    return (f'<div class="spread" style="align-items:flex-start"><div><div class="eyebrow" style="color:{ACCENT}">{eyebrow}</div>'
            f'<h2 style="font-size:23px;margin-top:2px">{title}</h2></div>{x}</div>')


def name_row(initials, cover, name, hint, focused=True):
    ring = "border-color:var(--focus);box-shadow:0 0 0 3px rgba(145,197,255,.16)" if focused else ""
    return (f'<div class="row" style="gap:14px;align-items:flex-end"><div class="cover md {cover}">{initials}</div><div class="grow">'
            f'<div class="label">Nombre</div><div class="field" style="{ring}">{name}</div>'
            f'<div class="small muted" style="margin-top:5px">{hint}</div></div></div>')


FOOT_HINT = '<span class="small muted">Intro para confirmar · Esc para cancelar</span>'


def foot(buttons, left=FOOT_HINT):
    return f'<div class="spread" style="margin-top:2px">{left}<div class="row">{buttons}</div></div>'


def save_box(folder, disk, note):
    return (f'<div class="save"><div><div class="small secondary">Se guardará en</div><div class="row" style="gap:8px;margin-top:3px;font-size:13px">'
            f'{ic("folder", ACCENT, 15)}Biblioteca\\{folder}</div></div>'
            f'<div><div class="small secondary">Ocupará</div><div class="row" style="gap:8px;margin-top:3px;font-size:13px">{ic("drive", SECONDARY, 15)}'
            f'<span>{disk}<span class="muted small" style="margin-left:7px">{note}</span></span></div></div></div>')


SOURCES_COUNT = f"1 carpeta vigilada · {EPISODES} archivos · 64 h"
VOICES_COUNT = "4 personajes · 115 referencias"
SETTINGS_COUNT = "Game communication · 16 de 18 categorías"


# ================================================================= Proyectos behind (ProjectsView.xaml with 179 A with B)
PROJECTS = [("FU", "c-amber", ORIGINAL, 1, 4, CLIPS, "214", "Hace 1 h"),
            ("RM", "c-violet", "Rick and Mory", 1, 4, "4.120", "312", "Ayer"),
            ("MA", "c-blue", "Mandalorian", 2, 4, "171", "12", "Hace 3 días"),
            ("ET", "c-teal", "Escape from Tarkov", 5, 9, "642", "58", "Hace 6 días"),
            ("CF", "c-amber", "Collinfurze", 1, 2, "37", "—", "Hace 9 días")]


def projects_body(hover=None, overlay_in="", copying=False):
    rows = ""
    entries = list(PROJECTS)
    for ini, cls, name, src, voices, clips, review, when in entries:
        n = f"{src} fuente{'s' if src != 1 else ''}"
        bin_ = f'<span class="ibtn danger" style="margin-right:6px">{ic("trash", ERR, 15)}</span>' if name == hover else ""
        more = f'<span class="ibtn{" on" if name == hover else ""}">{ic("dots", TEXT, 16, 2.6)}</span>'
        rows += (f'<div class="prow{" hover" if name == hover else ""}"><div class="row"><div class="cover sm {cls}">{ini}</div>'
                 f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">{n}</div></div></div>'
                 f'<span>{src}</span><span>{voices}</span><span>{clips}</span><span class="muted">{review}</span><span>{pill(n, "info")}</span>'
                 f'<span class="secondary">{when}</span><span class="act">{bin_}{more}</span></div>')
        if copying and name == ORIGINAL:
            rows += (f'<div class="prow" style="background:var(--selected-soft)"><div class="row"><div class="cover sm c-teal" style="opacity:.55">FU</div>'
                     f'<div><div style="font-weight:600;font-size:14px;color:{SECONDARY}">{COPY}</div><div class="small secondary">Fuentes, ajustes y voces de «{ORIGINAL}»</div></div></div>'
                     f'<div style="grid-column:2 / 7;padding-right:26px"><div class="spread small"><span style="color:{ACCENT}">● Duplicando</span>'
                     f'<span class="secondary">Audio de las fuentes · 98 de {EPISODES} archivos · 5,3 de {AUDIO}</span></div>'
                     f'<div class="bar" style="margin-top:7px;background:#34343B"><i style="width:62%"></i></div></div>'
                     f'<span class="secondary">Ahora</span><span class="act">{btn("Cancelar", "compact")}</span></div>')
    head = ('<div class="prow head"><span>Proyecto</span><span>Fuentes</span><span>Voces</span><span>Clips</span><span>Por revisar</span>'
            '<span>Estado</span><span>Actividad</span><span></span></div>')
    return f"""<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">TU BIBLIOTECA</div><h1>Proyectos</h1>
<p class="subtitle">Convierte vídeos y audios en clips listos para tu soundboard.</p></div>
<div class="row" style="margin-top:20px">{btn("Crear proyecto", "primary", "plus", ON_ACCENT)}</div></div>
<div class="spread" style="margin:22px 0 14px"><span class="small eyebrow">5 proyectos</span>
<div class="field placeholder" style="width:260px">{ic("search")}<span style="margin-left:8px">Buscar un proyecto</span></div></div>
<div class="panel" style="padding:6px 8px;flex:1;min-height:0;position:relative">{head}{rows}{overlay_in}</div>"""


P["copy"] = '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2"/>'
P["mic"] = '<rect x="9" y="3" width="6" height="11" rx="3"/><path d="M5 11a7 7 0 0 0 14 0M12 18v3"/>'
P["clock"] = '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>'
P["people"] = '<circle cx="9" cy="8" r="3.2"/><path d="M3 20a6 6 0 0 1 12 0"/><path d="M16 5.2a3 3 0 0 1 0 5.6M17.5 14.4A6 6 0 0 1 21 20"/>'


def row_menu(style="", static=False, hover=True):
    cls = "menu static" if static else "menu"
    return (f'<div class="{cls}" style="{style}">'
            f'<div class="mi">{ic("arrow")}Abrir<span class="k">Intro</span></div>'
            f'<div class="mi">{ic("pencil")}Renombrar<span class="k">F2</span></div>'
            f'<div class="mi{" hover" if hover else ""}">{ic("copy")}Duplicar…</div>'
            f'<div class="mi">{ic("external")}Abrir carpeta en el Explorador</div><div class="sep"></div>'
            f'<div class="mi danger">{ic("trash", ERR)}Eliminar proyecto…<span class="k" style="color:{ERR};opacity:.75">Supr</span></div></div>')


STATUS = "CrossVoice Clipper · 5 proyectos"


# ================================================================= 185 · duplicating a project
CLIPS_COUNT = f"{CLIPS} clips · 1,6 GB"


def dialog_a(sources=True, settings=True, clips=False):
    """The chosen dialog: the clips are a fourth part, off at first, that needs the other three; the voices need the sources."""
    name, ini, cover = COPY, "FU", "c-teal"
    if settings:
        s = part("Ajustes del proyecto", SETTINGS_COUNT, "Su plantilla con las categorías activadas, la reducción de ruido, el volumen de los clips y la composición.")
    else:
        template = (f'<div class="row" style="margin-top:9px;gap:10px"><span class="small secondary">Plantilla de la copia</span>'
                    f'<span class="sel" style="width:250px">Squire Boy</span></div>')
        s = part("Ajustes del proyecto", SETTINGS_COUNT, "Sin ellos, la copia empieza con los ajustes generales y la plantilla que elijas.", on=False, extra=template)
        name, ini, cover = "Futurama Squire Boy", "FB", "c-blue"
    if not sources:
        name, ini, cover = "Futurama temporadas nuevas", "FN", "c-blue"
    f = part("Fuentes", SOURCES_COUNT, "Con su audio, su idioma y su transcripción: no hay que prepararlas otra vez." if sources
             else "Sin ellas, la copia empieza vacía y añades las tuyas.", on=sources)
    v = part("Voces confirmadas", VOICES_COUNT, "Con tus respuestas y la exigencia de cada personaje: se reconocen desde el principio." if sources
             else "Las voces van con sus fuentes: marca «Fuentes» para llevarlas.", on=sources, locked=not sources)
    if clips:
        c = part("Clips de la Biblioteca", CLIPS_COUNT, "Con tu revisión y las frases del Compositor.")
    elif sources and settings:
        c = part("Clips de la Biblioteca", CLIPS_COUNT, "Sin ellos, la copia empieza sin clips y hace los suyos cuando pulsas «Extraer».", on=False)
    else:
        c = part("Clips de la Biblioteca", CLIPS_COUNT, "Los clips necesitan las fuentes, los ajustes y las voces.", on=False, locked=True)
    size, note = ("1,7 GB más", f"el audio ({AUDIO}) se comparte") if clips else ("120 MB más", f"el audio ({AUDIO}) se comparte") if sources else ("Menos de 1 MB", "")
    return modal(
        modal_head("DUPLICAR PROYECTO", f"Duplicar «{ORIGINAL}»")
        + name_row(ini, cover, name, f"«{ORIGINAL}» no cambia: los dos proyectos siguen por separado.")
        + f'<div style="display:flex;flex-direction:column;gap:8px"><div class="label" style="margin:0">Qué se lleva la copia</div>{f}{s}{v}{c}</div>'
        + save_box(name, size, note)
        + foot(btn("Cancelar") + btn("Duplicar", "primary", "copy", ON_ACCENT)))


def dialog_b():
    def card(title, text, chips, on=False):
        c = "".join(f'<span>{x}</span>' for x in chips)
        return (f'<div class="tcard {"on" if on else ""}" style="flex-direction:row;padding:10px 14px;gap:12px"><span class="dot"></span><div class="grow"><div style="font-weight:600;font-size:14px">{title}</div>'
                f'<div class="small secondary" style="margin-top:2px;line-height:1.45">{text}</div>'
                f'<div class="mini-chips">{c}</div></div></div>')
    return modal(
        modal_head("DUPLICAR PROYECTO", f"Duplicar «{ORIGINAL}»")
        + name_row("FN", "c-blue", "Futurama temporadas nuevas", f"«{ORIGINAL}» no cambia: los dos proyectos siguen por separado.")
        + '<div style="display:flex;flex-direction:column;gap:8px"><div class="label" style="margin:0">¿Para qué quieres la copia?</div>'
        + card("Seguir por otro camino", "Los mismos episodios, categorías y personajes, para probar otra cosa sin tocar el original.",
               ["Fuentes", "Ajustes", "Voces"])
        + card("Los mismos episodios con otra plantilla", "Eliges la plantilla en el paso siguiente; las fuentes y las voces ya vienen listas.",
               ["Fuentes", "Voces"])
        + card("Los mismos personajes en otros episodios", "Sin fuentes: añades las tuyas y Clipper reconoce a los personajes que ya confirmaste.",
               ["Ajustes", "Voces"], on=True)
        + card("Elegir las partes", "Marcas una a una las fuentes, los ajustes y las voces.", ["Tú decides"])
        + '</div>'
        + f'<div class="out">{ic("info", SECONDARY, 16)}<div>Los {CLIPS} clips de la Biblioteca se quedan en «{ORIGINAL}».</div></div>'
        + foot(btn("Cancelar") + btn("Duplicar", "primary", "copy", ON_ACCENT)))


def dialog_c():
    def chip(text, on=True):
        return f'<span class="tchip{"" if on else " off"}"><span class="toggle{"" if on else " off"}"></span>{text}</span>'
    seg = ('<span class="seg" style="align-self:flex-start"><span>Con una plantilla</span><span class="on">A partir de otro proyecto</span></span>')
    source = (f'<div><div class="label">Proyecto de partida</div><div class="field select" style="gap:12px;padding:7px 12px">'
              f'<div class="cover sm c-amber">FU</div><div><div style="font-weight:600;font-size:14px">{ORIGINAL}</div>'
              f'<div class="small secondary">{EPISODES} archivos · 4 personajes · Game communication</div></div></div></div>')
    parts = (f'<div><div class="label">Qué se lleva</div><div class="row" style="gap:8px">{chip("Fuentes")}{chip("Ajustes del proyecto")}{chip("Voces confirmadas")}</div>'
             f'<div class="small secondary" style="margin-top:9px;line-height:1.5">Las fuentes, con su audio y su preparación; los ajustes, con la plantilla y sus categorías; '
             f'las voces, con tus respuestas. Los clips de la Biblioteca se quedan en «{ORIGINAL}».</div></div>')
    return modal(
        modal_head("NUEVO PROYECTO", "Crear proyecto")
        + name_row("FU", "c-teal", COPY, "La portada se genera con las iniciales; podrás cambiar el nombre cuando quieras.")
        + seg + source + parts
        + save_box(COPY, "120 MB más", f"el audio ({AUDIO}) se comparte")
        + foot(btn("Cancelar") + btn("Crear proyecto", "primary", "check", ON_ACCENT)))


def sheet_185():
    def col(icon, color, title, items, footer):
        li = "".join(f"<li>{i}</li>" for i in items)
        return f'<div class="panel"><h3>{ic(icon, color, 18)}{title}</h3><ul>{li}</ul><div class="foot">{footer}</div></div>'
    cols = (col("film", ACCENT, "Fuentes",
                ["Archivos, carpetas y enlaces, con su nombre y su orden", "El audio de cada archivo, su recorte y su pista", "El idioma, detectado o elegido por ti",
                 "La transcripción, las huellas de voz y los sonidos", "Los archivos que excluiste"],
                "Una carpeta vigilada sigue vigilada en los dos: un episodio nuevo entra en cada proyecto cuando lo abres.")
            + col("sliders", ACCENT, "Ajustes del proyecto",
                  ["La plantilla y qué categorías están activadas", "La reducción de ruido", "«Igualar el volumen de los clips»", "La composición de frases"],
                  "Sin ellos, eliges la plantilla de la copia y lo demás sigue los Ajustes generales.")
            + col("people", ACCENT, "Voces confirmadas",
                  ["Los personajes y su exigencia", "Las referencias, también las «con ruido»", "«No es de la lista» y las demás respuestas",
                   "«Todo el audio es de X»"],
                  "Van con sus fuentes: sin «Fuentes» no se pueden marcar.")
            + col("library", ACCENT, "Clips de la Biblioteca",
                  ["Los clips publicados, dudosos y rechazados, con tu revisión", "Las frases del Compositor", "Qué archivos están ya extraídos"],
                  "Sin marcar de entrada; necesitan las otras tres partes. Nunca se copian las exportaciones ni su numeración."))

    def combo(a, b, c, d, text):
        def m(v):
            return ic("check", OK, 15, 2.4) if v else f'<span class="muted">—</span>'
        return f'<div class="combo"><span style="padding-left:14px">{m(a)}</span><span style="padding-left:12px">{m(b)}</span><span style="padding-left:10px">{m(c)}</span><span style="padding-left:8px">{m(d)}</span><span>{text}</span></div>'
    combos = ('<div class="panel" style="padding:14px 16px"><h3 style="font-size:15px;margin-bottom:6px">Para qué sirve cada combinación</h3>'
              '<div class="combo head"><span>Fuentes</span><span>Ajustes</span><span>Voces</span><span>Clips</span><span>La copia sirve para</span></div>'
              + combo(1, 1, 1, 0, "Probar otra cosa con lo mismo")
              + combo(1, 0, 1, 0, "Los mismos episodios con otra plantilla")
              + combo(1, 1, 0, 0, "Empezar de cero con las voces")
              + combo(0, 1, 0, 0, "Un proyecto vacío con los mismos ajustes")
              + combo(1, 1, 1, 1, "Una copia completa antes de un cambio grande")
              + '</div>')

    def rule(icon, title, text):
        return f'<div class="rule">{ic(icon, ACCENT, 16)}<div><b>{title}</b> <span>{text}</span></div></div>'
    rules = ('<div class="panel" style="padding:14px 16px"><h3 style="font-size:15px;margin-bottom:4px">Cómo se comporta</h3>'
             + rule("pencil", "Nombre.", f"«{COPY}»; si ya existe, «Futurama (copia 2)». Lo puedes cambiar antes.")
             + rule("drive", "Disco.", "En el mismo disco los dos proyectos comparten el audio, así que no ocupa el doble; borrar uno no toca el del otro. Si el disco no lo permite, se copia entero y el diálogo dice cuánto.")
             + rule("play", "Si el original está trabajando,", "sigue. La copia se lleva lo que está hecho en ese momento; lo que falte lo hace ella al abrirla.")
             + rule("clock", "Tiempo.", "Unos segundos con el audio compartido; con copia entera, lo que tarde el disco, con «Cancelar».")
             + '</div>')
    where = (f'<div class="panel" style="padding:14px 16px"><h3 style="font-size:15px;margin-bottom:8px">Dónde está</h3>'
             f'{row_menu("", static=True)}<div class="small secondary" style="margin-top:9px;line-height:1.45">En «⋯» y en el clic derecho de cada fila de Proyectos, y en el «⋯» del proyecto abierto.</div></div>')
    return (f'<div class="eyebrow">DUPLICAR UN PROYECTO</div><h1 style="font-size:30px;margin:2px 0 12px">Qué lleva cada parte</h1>'
            f'<div class="sheet">{cols}</div>'
            f'<div style="display:grid;grid-template-columns:450px 1fr 300px;gap:14px;margin-top:14px;flex:1;min-height:0">{combos}{rules}{where}</div>')


def screen_185():
    m5_page("185-duplicar-A1-menu", projects_body(hover=ORIGINAL, overlay_in=row_menu("right:14px;top:104px;width:300px")), status=STATUS,
            tip="«Duplicar…» crea otro proyecto con las partes que elijas del original.")
    m5_page("185-duplicar-A2-por-partes", projects_body(), overlay=dialog_a(), status=STATUS,
            tip="Quita la marca de lo que no quieras en la copia.")
    m5_page("185-duplicar-A3-sin-los-ajustes", projects_body(), overlay=dialog_a(settings=False), status=STATUS,
            tip="Los mismos episodios con otra plantilla: sin transcribir nada otra vez.")
    m5_page("185-duplicar-A4-con-la-biblioteca", projects_body(), overlay=dialog_a(clips=True), status=STATUS,
            tip="Con los clips, la copia es una copia completa del proyecto.")
    m5_page("185-duplicar-A5-sin-las-fuentes", projects_body(), overlay=dialog_a(sources=False), status=STATUS,
            tip="Sin las fuentes, la copia lleva solo los ajustes del proyecto.")
    m5_page("185-duplicar-B-para-que", projects_body(), overlay=dialog_b(), status=STATUS,
            tip="Cada opción se lleva las partes que hacen falta.")
    m5_page("185-duplicar-C-en-crear-proyecto", projects_body(), overlay=dialog_c(), status=STATUS,
            tip="Un proyecto nuevo puede empezar con una plantilla o a partir de otro.")
    m5_page("185-que-lleva-cada-parte", sheet_185(), status=STATUS,
            tip="Sin los clips, la copia hace los suyos cuando pulsas «Extraer».")


# ================================================================= 186 · while it copies, and when it ends
def screen_186():
    info = (f'<div class="out" style="padding:0 2px">{ic("info", SECONDARY, 16)}<div>El disco D: no puede compartir el audio entre proyectos, así que se copia entero ({AUDIO}). '
            f'«{ORIGINAL}» sigue como estaba; si cancelas, no queda nada de la copia.</div></div>')
    running = modal(
        modal_head("DUPLICAR PROYECTO", f"Duplicando «{ORIGINAL}»", close=False)
        + f'<div class="row" style="gap:14px"><div class="cover md c-teal" style="opacity:.6">FU</div><div class="grow"><div style="font-weight:600;font-size:15px">{COPY}</div>'
          f'<div class="small secondary" style="margin-top:2px">Fuentes, ajustes y voces confirmadas</div></div></div>'
        + f'<div><div class="spread" style="font-size:13px;margin-bottom:8px"><span>Copiando el audio de las fuentes</span><span class="secondary">62 %</span></div>'
          f'<div class="bar"><i style="width:62%"></i></div>'
          f'<div class="small secondary" style="margin-top:8px">98 de {EPISODES} archivos · 5,3 de {AUDIO}</div></div>'
        + info + foot(btn("Cancelar"), left="<span></span>"), width=600)
    m5_page("186-copiando-A1-en-el-dialogo", projects_body(), overlay=running, status=STATUS,
            tip="Con el audio compartido, este paso dura unos segundos.")

    def line(text):
        return f'<div class="row" style="gap:10px;font-size:13px">{ic("check", OK, 15, 2.4)}<span>{text}</span></div>'
    done = modal(
        modal_head("DUPLICAR PROYECTO", f"«{COPY}» está lista")
        + f'<div style="display:flex;flex-direction:column;gap:9px">{line(f"{EPISODES} archivos con su idioma y su transcripción")}'
          f'{line("Plantilla Game communication, con 16 de 18 categorías")}{line("4 personajes que ya se reconocen")}</div>'
        + f'<div class="out" style="padding:0 2px">{ic("info", SECONDARY, 16)}<div>Todavía no tiene clips: ábrela y pulsa «Extraer» cuando quieras los suyos. '
          f'Al abrirla, «{ORIGINAL}» deja de trabajar, porque Clipper trabaja en un proyecto cada vez.</div></div>'
        + foot(btn("Cerrar") + btn("Abrir la copia", "primary", "arrow", ON_ACCENT), left="<span></span>"), width=600)
    m5_page("186-copiando-A2-lista", projects_body(), overlay=done, status=STATUS,
            tip="«Cerrar» te deja donde estabas; la copia queda en Proyectos.")

    m5_page("186-copiando-B-en-la-lista", projects_body(copying=True), status="CrossVoice Clipper · Duplicando 62 %",
            tip="Puedes seguir usando Clipper mientras se duplica un proyecto.")


# ================================================================= 187 · confirmed voices without their sources (VoicesView.xaml)
TABS = ["Resumen", "Fuentes", "Voces", "Extracción", "Biblioteca", "Compositor", "Exportación", "Ajustes del proyecto"]
NEW = "Futurama temporadas nuevas"


def voices_page(rows, strip):
    t = "".join(f'<div class="tab {"on" if x == "Voces" else ""}">{x}</div>' for x in TABS)
    banner = f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue">FN</div><div><h2 style="font-size:26px">{NEW}</h2>
<div class="small secondary" style="margin:3px 0 8px">Creado hoy · Biblioteca\\{NEW} · Game communication · 1,4 MB</div>
<div class="row" style="gap:8px">{pill("Sin fuentes")}{pill("4 personajes", "info")}</div></div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon">{ic("dots")}</span></div></div></div>
<div class="tabs" style="margin:16px 0 16px">{t}</div>"""

    def who(ini, name, line, on=False):
        return (f'<div class="who{" on" if on else ""}"><div class="av">{ini}</div><div><div class="t">{name}</div><div class="s">{line}</div>'
                f'<div class="st state-ok">✓ Se reconoce</div></div></div>')
    left = (f'<div class="panel tight" style="width:274px;flex:none"><div class="spread" style="padding:2px 4px 6px"><h3 style="font-size:18px">Voces</h3>{btn("Añadir personaje", "compact", "plus")}</div>'
            f'<div class="gcap4" style="margin-top:8px">PERSONAJES</div>'
            + who("BE", "Bender", "47 referencias · exigencia automática", on=True) + who("FR", "Fry", "31 referencias · exigencia automática")
            + who("LE", "Leela", "22 referencias · exigencia automática") + who("ZO", "Zoiberg", "15 referencias · exigencia automática")
            + f'<div class="gcap4">POR CONFIRMAR</div><div class="who"><div class="av unk">{ic("wave", MUTED, 15)}</div><div><div class="t">Muestras por asignar</div>'
              f'<div class="s">Aparecen al preparar la primera fuente</div></div></div></div>')
    right = (f'<div class="panel" style="flex:1;min-width:0;display:flex;flex-direction:column;gap:12px;overflow:hidden">'
             f'<div class="spread"><div class="row" style="gap:12px"><h2>Bender</h2>{pill("✓ 47 referencias", "ok")}</div><span class="btn icon">{ic("dots")}</span></div>'
             f'<div class="secondary" style="font-size:13px;line-height:1.5">Ya se reconoce su voz con las referencias que confirmaste en «{ORIGINAL}». Añade fuentes en la pestaña Fuentes: '
             f'sus frases salen reconocidas y aquí verás sugerencias.</div>{strip}'
             f'<div class="row" style="gap:10px;margin-top:2px"><span style="font-weight:600">47 referencias</span><span class="link" style="font-size:13px;color:{ACCENT}">Ocultar</span></div>'
             f'<div style="display:flex;flex-direction:column;gap:8px">{rows}</div></div>')
    return f'{banner}<div class="row" style="flex:1;min-height:0;gap:16px;align-items:stretch">{left}{right}</div>'


REFS = [("«Not my problem.»", "S01E03.mkv · 4:12 · 1,8 s"), ("«Hey, who took my chair?»", "S02E05.mkv · 11:47 · 1,1 s"),
        ("«I could do this all day, but I won't.»", "S02E11.mkv · 7:30 · 2,3 s"), ("«Wake me up when it is over.»", "S03E02.mkv · 18:05 · 1,4 s")]


def ref_rows(sound):
    out = ""
    for q, meta in REFS:
        play = f'<div class="pb{"" if sound else " off"}">{ic("play", TEXT, 13, 1.6, TEXT)}</div>'
        out += (f'<div class="refrow">{play}<div><div style="font-weight:600;font-size:14px">{q}</div>'
                f'<div class="small secondary" style="margin-top:2px">{meta} · de «{ORIGINAL}»</div></div>{pill("✓ Referencia", "ok")}'
                f'<span class="link" style="font-size:13px;color:{ACCENT}">Quitar</span></div>')
    return out


def screen_187():
    strip = (f'<div class="banner info" style="padding:11px 14px;gap:11px">{ic("info", ACCENT, 18)}<div class="secondary" style="font-size:13px;line-height:1.45">'
             f'Estas referencias sirven para reconocer a Bender, pero su audio está en «{ORIGINAL}»: escúchalas allí.</div></div>')
    m5_page("187-voces-sin-fuentes-A-sin-audio", voices_page(ref_rows(False), strip), status=f"CrossVoice Clipper · {NEW}",
            tip="Cada referencia guarda su texto y su huella de voz, no su audio.")
    m5_page("187-voces-sin-fuentes-B-con-su-audio", voices_page(ref_rows(True), ""), status=f"CrossVoice Clipper · {NEW}",
            tip="La copia guarda un trozo de audio de cada referencia, unos 20 MB en total.")


for build in (screen_185, screen_186, screen_187):
    build()
print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
