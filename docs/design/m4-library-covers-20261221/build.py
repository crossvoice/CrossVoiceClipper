"""Generate the M4 («The Library's grid and project covers») mockups as HTML; render.ps1 makes the PNGs.

Screens: the grid of published clips per category under the Library's editor, with the editor's actions moved up (182, three
alternatives), a project's cover (183, three alternatives) and the cover in the exported .cvo (184, two alternatives). The shell
helpers are copied from the M3 generator; the Library is 71 A as LibraryView.xaml draws it with D241's reasons and D251's chip, the
grid is 81 B's, Proyectos is 179 A, and «Editar portada» follows CrossVoice Overlay's own «Editar portada» panel. Pages share
clipper.css and the approved s0.css to s10.css. Interface copy is Spanish (my language). The project, the clips, the counts and the
cover drawings are illustrative.
"""

import math
import random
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
LIME = "#B6F55C"

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "undo": '<path d="M9 14L4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-3"/>',
    "scissors": '<circle cx="6" cy="7" r="3"/><circle cx="6" cy="17" r="3"/><path d="M8.5 8.5L20 18M8.5 15.5L20 6"/>',
    "join": '<path d="M4 7h6v10H4M20 7h-6v10h6"/><path d="M10 12h4"/>',
    "level": '<path d="M4 20V10M9 20V6M14 20v-8M19 20V8"/><path d="M2 4h20" stroke-dasharray="2 2"/>',
    "skip": '<path d="M6 5v14l9-7z"/><path d="M18 5v14"/>',
    "layers": '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
    "pencil": '<path d="M4 20l1-4L16.5 4.5l3 3L8 19z"/><path d="M14.5 6.5l3 3"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "image": '<rect x="3" y="5" width="18" height="14" rx="2"/><circle cx="8.5" cy="10" r="1.6"/><path d="M4 17l5-4 3.5 2.5L16 12l5 4.5"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 6M20 5v6h-6"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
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


NAV = [("categories", "tag", "Categorías"), ("projects", "grid", "Proyectos"), ("models", "chip", "Modelos"),
       ("exports", "export", "Exportación"), ("settings", "sliders", "Ajustes")]


def sidebar(active):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in NAV)
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a>{ic("alert")}Incidencias</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


EXTRA_CSS = f"""<style>
.lvl {{ display:inline-flex; align-items:center; gap:6px; font-size:12px; padding:2px 9px; border-radius:10px; border:1px solid #2b5a8a; color:{ACCENT}; background:var(--selected-soft); white-space:nowrap; }}
.edacts {{ flex-wrap:wrap; }}
/* the grid of published clips (81 B's Voicelines) */
.gridhead {{ display:flex; align-items:baseline; justify-content:space-between; font-size:12px; color:{SECONDARY}; margin-bottom:6px; }}
.gridhead b {{ color:{TEXT}; font-weight:600; font-size:13px; }}
.ovpage.lib {{ padding:7px; border-color:#4a5561; }}
.vgrid.four {{ grid-template-columns:repeat(4, minmax(0, 1fr)); }}
.vline {{ cursor:pointer; white-space:nowrap; }}
.ovpage.lib .vgrid {{ gap:4px; }}
.ovpage.lib .vline {{ padding:0 7px; height:24px; font-size:12px; gap:6px; }}
.vline span:first-child {{ overflow:hidden; text-overflow:ellipsis; }}
.vline.empty {{ opacity:.45; }}
.vline.on {{ border-color:{ACCENT}; background:var(--selected); }}
.vline.hover {{ background:rgba(255,255,255,.07); border-color:#8793A1; }}
.cgrid {{ display:grid; grid-template-columns:repeat(4, minmax(0, 1fr)); gap:4px; }}
.cg {{ display:flex; align-items:center; justify-content:space-between; gap:6px; height:25px; padding:0 8px; border-radius:5px; background:var(--raised); font-size:12px; border:1px solid transparent; white-space:nowrap; }}
.cg span {{ overflow:hidden; text-overflow:ellipsis; }}
.cg b {{ font-weight:600; font-variant-numeric:tabular-nums; }}
.cg.empty {{ background:transparent; color:#6E6D75; border-color:#26262b; }}
.cg.empty b {{ font-weight:400; }}
.cg.on {{ background:var(--selected); border-color:{ACCENT}; }}
.cg.hover {{ border-color:#55545c; }}
.tags {{ display:flex; flex-wrap:wrap; gap:6px; }}
.tags span {{ display:inline-flex; gap:7px; align-items:center; padding:3px 10px; border-radius:11px; border:1px solid #2b5a8a; background:var(--selected-soft); color:{ACCENT}; font-family:Consolas, monospace; font-size:12px; }}
.tags span b {{ color:{TEXT}; font-family:"Noto Sans"; font-weight:600; }}
.tags span.on {{ background:var(--selected); border-color:{ACCENT}; box-shadow:0 0 0 1px {ACCENT}; }}
.tags span.empty {{ border-color:#2a2a2f; background:transparent; color:#6E6D75; }}
.tags span.empty b {{ color:#6E6D75; font-weight:400; }}
/* covers with an image */
.cv {{ position:relative; overflow:hidden; flex:none; background:#0B1016; border-radius:4px; }}
.cv svg.art {{ position:absolute; inset:0; width:100%; height:100%; display:block; }}
.cv .pen {{ position:absolute; right:5px; bottom:5px; width:28px; height:28px; border-radius:7px; background:rgba(10,10,8,.82); border:1px solid {SECONDARY}; display:flex; align-items:center; justify-content:center; }}
.cv.hot {{ box-shadow:0 0 0 2px {ACCENT}; }}
.tipbox {{ position:absolute; background:var(--raised); border:1px solid var(--border); border-radius:6px; padding:5px 10px; font-size:12px; white-space:nowrap; z-index:8; box-shadow:0 10px 24px rgba(0,0,0,.5); }}
.menu .mi .k {{ color:{MUTED}; font-size:12px; }}
.prow {{ display:grid; grid-template-columns:1fr 100px 90px 80px 120px 140px 140px 96px; align-items:center; height:62px; padding:0 10px; border-bottom:1px solid #1d1d21; font-size:13px; position:relative; }}
.prow.head {{ height:auto; padding:8px 10px; border-bottom:1px solid var(--border); font-size:12px; color:{SECONDARY}; }}
.prow.hover {{ background:#18181B; }}
.prow .act {{ display:flex; justify-content:flex-end; }}
.ibtn {{ width:30px; height:30px; border-radius:6px; display:inline-flex; align-items:center; justify-content:center; color:{TEXT}; flex:none; }}
.ibtn.on {{ background:var(--hover); box-shadow:inset 0 0 0 1px #3d5068; }}
.rad {{ width:16px; height:16px; border-radius:50%; border:1.5px solid {SECONDARY}; display:inline-block; flex:none; }}
.rad.on {{ border:4px solid {ACCENT}; }}
.drop {{ border:1.5px dashed {SECONDARY}; border-radius:7px; display:flex; flex-direction:column; align-items:center; justify-content:center; text-align:center; gap:4px; padding:14px; }}
.note {{ position:absolute; font-size:12px; color:{SECONDARY}; }}
</style>"""


def page(name, body, *, tip, status="CrossVoice Clipper · Mandalorian", active="projects", overlay="", size=(1600, 900)):
    w, h = size
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    fit = f"<style>html, body, .app {{ width:{w}px; height:{h}px; }}</style>"
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><meta name="canvas" content="{w}x{h}"><title>{name}</title>{links}{EXTRA_CSS}{fit}</head>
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


def play(size=30):
    return f'<span class="pb" style="width:{size}px;height:{size}px">{ic("play", TEXT, 13, 1.5, TEXT)}</span>'


def toggle(on):
    return f'<span class="toggle{"" if on else " off"}"></span>'


# ================================================================= illustrative covers, drawn here
def art(kind, view="0 0 320 180", fit="xMidYMid slice"):
    """A drawing standing for the image chosen as a cover: a desert with two suns, a green vortex, a forest at dusk."""
    rnd = random.Random(kind)
    if kind == "desert":
        stars = "".join(f'<circle cx="{rnd.uniform(0, 320):.0f}" cy="{rnd.uniform(0, 60):.0f}" r="{rnd.uniform(.4, 1.1):.1f}" fill="#fff" opacity=".7"/>' for _ in range(26))
        inner = (f'<defs><linearGradient id="d1" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1B1838"/><stop offset=".45" stop-color="#8B3F5E"/>'
                 f'<stop offset=".75" stop-color="#F0894A"/><stop offset="1" stop-color="#F9C46B"/></linearGradient></defs>'
                 f'<rect width="320" height="180" fill="url(#d1)"/>{stars}<circle cx="196" cy="92" r="21" fill="#FFE3A3"/><circle cx="236" cy="110" r="11" fill="#FFC27A"/>'
                 f'<path d="M0 132 Q70 104 150 128 T320 116 V180 H0Z" fill="#7A3B33"/><path d="M0 150 Q90 126 190 150 T320 142 V180 H0Z" fill="#4A2328"/>'
                 f'<path d="M150 150 l3 -30 q-1 -14 11 -14 q12 0 11 14 l4 30z" fill="#14121B"/><path d="M155 113 q0 -14 9 -14 q9 0 9 14 v6 h-18z" fill="#1E1B28"/>'
                 f'<path d="M157 110 h14 v3 h-5 v7 h-4 v-7 h-5z" fill="#58606E"/><path d="M175 122 l16 26 h-15z" fill="#14121B"/>'
                 f'<path d="M0 166 Q120 150 320 166 V180 H0Z" fill="#241318"/>')
    elif kind == "vortex":
        rings = "".join(f'<ellipse cx="160" cy="92" rx="{78 - i * 11}" ry="{70 - i * 10}" fill="none" stroke="{"#C9FF6B" if i % 2 else "#5BD43F"}" stroke-width="{6 - i * .6:.1f}" '
                        f'stroke-dasharray="{60 - i * 6} {14 + i * 3}" transform="rotate({i * 37} 160 92)"/>' for i in range(7))
        inner = (f'<rect width="320" height="180" fill="#0E1B22"/><path d="M0 140 H320 V180 H0Z" fill="#1A2B31"/>'
                 f'<ellipse cx="160" cy="92" rx="82" ry="74" fill="#1F7A2B"/><ellipse cx="160" cy="92" rx="66" ry="60" fill="#3FB936"/>{rings}'
                 f'<circle cx="160" cy="92" r="9" fill="#F0FFC4"/>')
    else:  # forest
        trees = "".join(f'<path d="M{x:.0f} {168 - h:.0f} l{w:.0f} {h:.0f} h-{2 * w:.0f}z" fill="{c}"/>' for x, h, w, c in
                        [(rnd.uniform(0, 320), rnd.uniform(60, 120), rnd.uniform(14, 26), rnd.choice(["#16241F", "#1C2E27", "#101B17"])) for _ in range(26)])
        inner = (f'<defs><linearGradient id="f1" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#53636B"/><stop offset="1" stop-color="#B8B39A"/></linearGradient></defs>'
                 f'<rect width="320" height="180" fill="url(#f1)"/>{trees}<path d="M0 158 H320 V180 H0Z" fill="#0C1412"/>')
    return f'<svg class="art" viewBox="{view}" preserveAspectRatio="{fit}">{inner}</svg>'


# The square framing chosen in 183 A2: the figure and the suns.
SQUARE = "110 28 144 144"


def cover(size, kind=None, ini="MA", cls="c-teal", extra="", klass=""):
    if kind:
        return f'<div class="cv {klass}" style="width:{size}px;height:{size}px">{art(kind, SQUARE if kind == "desert" else "70 0 180 180")}{extra}</div>'
    small = " sm" if size <= 40 else (" md" if size <= 64 else "")
    return f'<div class="cover{small} {cls}">{ini}</div>'


# ================================================================= illustrative data
CATS = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendly", "retreat", "hold", "hello", "follow", "battle",
        "respect", "cry", "scream", "effort"]
MANDO = {"yes": 9, "no": 6, "help": 4, "intimidate": 11, "thanks": 7, "follow": 12, "hold": 5, "laugh": 3, "respect": 8, "retreat": 6,
         "hello": 5, "friendly": 4, "battle": 6, "sorry": 2, "insult": 3, "scream": 2, "effort": 3}
OTHERS = {"yes": 3, "no": 2, "help": 1, "intimidate": 3, "thanks": 5, "follow": 4, "hold": 6, "laugh": 2, "respect": 2, "retreat": 1,
          "hello": 1, "battle": 2}
ALL = {c: MANDO.get(c, 0) + OTHERS.get(c, 0) for c in CATS}
CLIPS = [
    # text, translation, character, category, state, reason
    ("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", "Mando", "follow", "ok", ""),
    ("I can bring you in warm, or I can bring you in cold.", "Puedo llevarte caliente o frío.", "Mando", "intimidate", "ok", ""),
    ("The guild pays on delivery, my friend.", "El gremio paga a la entrega, amigo mío.", "Greef Karga", "thanks", "ok", ""),
    ("Get down!", "¡Al suelo!", "Cara Dune", "hold", "ok", ""),
    ("Hah!", "", "Mando", "laugh", "ok", ""),
    ("Aaargh!", "", "Greef Karga", "scream", "warn", "El grupo del sonido no está claro"),
    ("Mm.", "", "Mando", "effort", "warn", "Falta saber de quién es"),
    ("This is the way.", "Este es el camino.", "Mando", "yes", "ok", ""),
    ("You have my word.", "Tienes mi palabra.", "Greef Karga", "yes", "ok", ""),
    ("I'm not leaving without him.", "No me voy sin él.", "Mando", "no", "ok", ""),
    ("Hold the line!", "¡Aguantad!", "Cara Dune", "hold", "ok", ""),
]
FOLLOW = [
    ("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", "Mando", "follow", "ok", ""),
    ("Come with me if you want to live here.", "Ven conmigo si quieres vivir aquí.", "Mando", "follow", "warn", "La categoría no está clara"),
    ("On me.", "Conmigo.", "Mando", "follow", "ok", ""),
    ("Keep up.", "Seguidme el paso.", "Mando", "follow", "ok", ""),
    ("Follow the river to the camp.", "Sigue el río hasta el campamento.", "Mando", "follow", "warn", "La categoría no está clara"),
]


# ================================================================= the project shell (ProjectView.xaml)
def tabs_html(on):
    tabs = [("Resumen", None), ("Fuentes", 2), ("Voces", 4), ("Extracción", None), ("Biblioteca", 171), ("Compositor", None),
            ("Exportación", None), ("Ajustes del proyecto", None)]
    t = ""
    for label, count in tabs:
        cnt = f' <span class="count">{count}</span>' if count is not None else ""
        t += f'<div class="tab {"on" if label == on else ""}">{label}{cnt}</div>'
    return f'<div class="tabs" style="margin:16px 0 18px">{t}</div>'


def banner(on, *, cov=None, menu_on=False, inside=""):
    state = pill("2 fuentes", "info") + " " + pill("✓ Extracción terminada · 2 fuentes", "ok")
    cov = cov or cover(96)
    dots = f'<span class="btn icon"{" style=background:var(--hover)" if menu_on else ""}>{ic("dots", sw=2.6)}</span>'
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px;position:relative;overflow:visible"><div class="spread"><div class="row" style="gap:18px">
{cov}<div><h2 style="font-size:27px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 8px">Creado el 19 nov · Biblioteca\\Mandalorian · Game communication · 1,6 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{btn("Ver en la Biblioteca", "primary", "arrow", ON_ACCENT)}{dots}</div></div>{inside}</div>
{tabs_html(on)}"""


# ================================================================= the Library (71 A as LibraryView.xaml draws it)
def lib_filters(who, cat, wide):
    seg1 = '<div class="seg"><span class="on">Clips</span><span>Cobertura</span></div>'
    seg2 = ('<div class="seg"><span class="on">Todos 171</span><span>Publicados 128</span><span>Dudosos 40</span>'
            '<span>Rechazados 3</span></div>')

    def sel(text, chosen=False):
        edge = f";border-color:{ACCENT};color:{TEXT}" if chosen else ""
        return f'<div class="field select" style="min-height:36px;padding:5px 10px;white-space:nowrap;flex:1;min-width:0;overflow:hidden{edge}">{text}</div>'
    search = f'<div class="search" style="flex:{2 if wide else 1.4};min-width:0;height:36px">{ic("search", MUTED, 14)}Buscar en el texto o la traducción</div>'
    lists = sel(who, who != "Todos los personajes") + sel(cat, cat != "Todas las categorías") + sel("Frases y sonidos")
    if wide:
        lists += sel("Todos los motivos")
    return (f'<div style="display:flex;flex-direction:column;gap:10px"><div class="row" style="gap:10px">{seg1}{seg2}</div>'
            f'<div class="row" style="gap:10px">{search}{lists}</div></div>')


def state_cell(state, reason):
    if state == "ok":
        return '<span class="state-ok">✓ Publicado</span>'
    return f'<span class="state-warn">● Dudoso</span><div class="small secondary" style="margin-top:2px">{reason}</div>'


def lib_table(clips, on):
    out = "<tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Estado</th></tr>"
    for i, (text, tr, char, cat, state, reason) in enumerate(clips):
        trl = f'<div class="small secondary">{tr}</div>' if tr else '<div class="small muted">Sin palabras</div>'
        cls = ' class="on"' if i == on else ""
        out += (f'<tr{cls}><td style="width:44px">{play(30)}</td><td><div style="font-weight:600">«{text}»</div>{trl}</td>'
                f'<td>{char}</td><td><span class="catchip">{cat}</span></td><td>{state_cell(state, reason)}</td></tr>')
    return f'<table class="compact">{out}</table>'


def wave(width, height, seed, scale, *, total=2.4):
    rnd = random.Random(seed)
    step = 4
    n = int(width / step)
    mid = height / 2
    parts = []
    for i in range(n):
        t = i / n * total
        burst = abs(math.sin(t * 5.1 + seed)) * (0.55 + 0.45 * abs(math.sin(t * 1.7 + seed * 0.3)))
        amp = max(1.2, mid * 0.92 * scale * burst * (0.35 + rnd.random() * 0.65))
        parts.append(f'<rect x="{i * step:.1f}" y="{mid - amp:.1f}" width="2.4" height="{2 * amp:.1f}" rx="1.1" fill="{ACCENT}"/>')
    ticks = []
    for k in range(0, 12):
        rel = k * 0.5
        if rel > total:
            break
        label = "<b>0</b>" if k == 0 else f'+{rel:.1f}'.replace(".", ",")
        ticks.append(f'<span style="left:{rel / total * 100:.2f}%">{label}</span>')
    svg = f'<svg width="{width}" height="{height}" viewBox="0 0 {width} {height}">{"".join(parts)}</svg>'
    return f'<div class="wedit">{svg}<div class="ruler abs">{"".join(ticks)}</div></div>'


def ed_head(clip):
    text, tr, char, cat, state, reason = clip
    trl = f'<div class="small secondary" style="margin-top:3px">{tr}</div>' if tr else ""
    st = (pill("✓ Publicado", "ok") + ' <span class="small secondary">Pasó todas las comprobaciones</span>' if state == "ok"
          else pill("● Dudoso", "warn") + f' <span class="small secondary">{reason}</span>')
    lvl = f'<span class="lvl">{ic("level", ACCENT, 13)}Volumen igualado · +21 dB</span>'
    return (f'<div><div class="row" style="gap:12px;align-items:flex-start">{play(34)}<div class="grow"><div style="font-weight:600;font-size:16px">«{text}»</div>{trl}'
            f'<div class="small muted" style="margin-top:4px">S01E03.mkv · 12:41–12:43 · 2,4 s · Clasificado por Qwen4 35B A3B</div></div></div>'
            f'<div class="row" style="gap:8px;margin-top:10px">{st}{lvl}</div></div>')


def transport():
    seg = '<div class="seg"><span class="on">Clip</span><span>Con contexto</span></div>'
    buttons = (btn("Escuchar", "sm primary", "play", ON_ACCENT) + btn("Dividir aquí", "sm dis", "scissors")
               + btn("Unir con el siguiente", "sm dis", "join") + btn("Deshacer", "sm dis", "undo"))
    return (f'<div class="edbar">{seg}<span class="time">0,0 / 2,4 s</span></div><div class="edbar">{buttons}</div>')


def fields(char, cat):
    return (f'<div class="edfields"><div><div class="label">Personaje</div><div class="field select">{char}</div></div>'
            f'<div><div class="label">Categoría</div><div class="field select">{cat}</div></div></div>')


def actions(state):
    if state == "ok":
        return f'<div class="edacts">{btn("Guardar cambios", "sm primary dis", "check")}{btn("Rechazar", "sm danger", "x")}</div>'
    return (f'<div class="edacts">{btn("Aprobar y siguiente", "sm primary", "check", ON_ACCENT)}{btn("Saltar", "sm", "skip")}'
            f'{btn("Rechazar", "sm danger", "x")}</div>')


def decided(clip):
    char, cat, state = clip[2], clip[3], clip[4]
    lines = [("check", OK, f"Voz de {char} reconocida"),
             ("check", OK, f"Categoría «{cat}» confirmada") if state == "ok" else ("alert", WARN, f"Categoría: la comprobación no confirmó «{cat}»"),
             ("check", OK, "Bordes limpios"), ("check", OK, "Transcripción segura"), ("check", OK, "Ruido de fondo limpiado")]
    items = "".join(f'<span>{ic(i, c, 13)}{t}</span>' for i, c, t in lines)
    model = ('Modelo: «A request to stay close and follow.»<br>Comprobación: «fits»' if state == "ok"
             else 'Modelo: «Asks the other to come along.»<br>Comprobación: «sounds like a warning, not follow»')
    return (f'<div><div class="label" style="margin-bottom:4px">CÓMO SE DECIDIÓ</div><div class="decided">{items}</div>'
            f'<div class="small secondary" style="margin-top:6px">{model}</div></div>')


# ----------------------------------------------------------------- the grid, three ways
def grid_head(counts, who):
    total = sum(counts.values())
    return f'<div class="gridhead"><b>Publicados por categoría</b><span>{who} · {total}</span></div>'


def grid_a(counts, who, chosen=None, hover=None):
    cells = ""
    for c in CATS:
        n = counts.get(c, 0)
        cls = "vline" + ("" if n else " empty") + (" on" if c == chosen else "") + (" hover" if c == hover else "")
        cells += f'<div class="{cls}"><span>{c}</span><span class="n">{n or "—"}</span></div>'
    return f'<div>{grid_head(counts, who)}<div class="ovpage lib"><div class="vgrid four">{cells}</div></div></div>'


def grid_b(counts, who, chosen=None, hover=None):
    cells = ""
    for c in CATS:
        n = counts.get(c, 0)
        cls = "cg" + ("" if n else " empty") + (" on" if c == chosen else "") + (" hover" if c == hover else "")
        cells += f'<div class="{cls}"><span>{c}</span><b>{n or "—"}</b></div>'
    return f'<div>{grid_head(counts, who)}<div class="cgrid">{cells}</div></div>'


def grid_c(counts, who, chosen=None):
    cells = "".join(f'<span class="{"" if counts.get(c) else "empty"}{" on" if c == chosen else ""}">{c} <b>{counts.get(c) or "—"}</b></span>' for c in CATS)
    return f'<div>{grid_head(counts, who)}<div class="tags">{cells}</div></div>'


def library_body(*, clips, on, who, cat, bottom, split=False, wide=True, cov=None, menu_on=False, inside=""):
    clip = clips[on]
    left = (f'<div class="panel" style="padding:12px 14px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
            f'{lib_filters(who, cat, wide)}{lib_table(clips, on)}</div>')
    editor = (f'{ed_head(clip)}{wave(540, 92, 11, .86)}{transport()}{fields(clip[2], clip[3])}{actions(clip[4])}{decided(clip)}')
    column = "display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden"
    if split:
        right = (f'<div style="display:flex;flex-direction:column;gap:12px;min-height:0"><div class="panel" style="padding:16px 18px;flex:1;{column}">{editor}</div>'
                 f'<div class="panel" style="padding:12px 18px 14px">{bottom}</div></div>')
    else:
        right = f'<div class="panel" style="padding:16px 18px;{column}">{editor}<div style="margin-top:auto">{bottom}</div></div>'
    return (banner("Biblioteca", cov=cov, menu_on=menu_on, inside=inside)
            + f'<div style="display:grid;grid-template-columns:1fr 600px;gap:16px;flex:1;min-height:0">{left}{right}</div>')


BIG = (2048, 1152)
EVERY = "Todos los personajes"
CATEGORIES = "Todas las categorías"


def screen_182():
    # A: Exportación's grid as it is there, in the empty space under the editor.
    page("182-cuadricula-A1-como-en-exportacion", library_body(clips=CLIPS, on=0, who=EVERY, cat=CATEGORIES, bottom=grid_a(ALL, EVERY, hover="hold")),
         size=BIG, tip="Haz clic en una categoría de la cuadrícula para ver solo sus clips.")
    page("182-cuadricula-A2-un-personaje-y-una-categoria",
         library_body(clips=FOLLOW, on=1, who="Mando", cat="follow", bottom=grid_a(MANDO, "Mando", chosen="follow")),
         size=BIG, tip="La cuadrícula sigue al personaje elegido; la categoría se quita en su lista, «Todas las categorías».")
    # B: Clipper's own look, four columns, in a panel of its own that never leaves the screen.
    page("182-cuadricula-B-compacta-aparte", library_body(clips=FOLLOW, on=1, who="Mando", cat="follow", bottom=grid_b(MANDO, "Mando", chosen="follow", hover="hold"), split=True),
         size=BIG, tip="La cuadrícula sigue al personaje elegido; la categoría se quita en su lista, «Todas las categorías».")
    # C: the Library's category chips with their counts.
    page("182-cuadricula-C-etiquetas", library_body(clips=FOLLOW, on=1, who="Mando", cat="follow", bottom=grid_c(MANDO, "Mando", chosen="follow")),
         size=BIG, tip="La cuadrícula sigue al personaje elegido; la categoría se quita en su lista, «Todas las categorías».")


# ================================================================= 183 · a project's cover
def project_menu(style, *, own=True, remove=False, hover="Editar portada…"):
    def mi(icon, text, key="", danger=False):
        color = ERR if danger else "currentColor"
        k = f'<span class="k"{f" style=color:{ERR};opacity:.75" if danger else ""}>{key}</span>' if key else ""
        return f'<div class="mi{" danger" if danger else ""}{" hover" if text == hover else ""}">{ic(icon, color)}{text}{k}</div>'
    items = "" if own else mi("arrow", "Abrir", "Intro")
    items += mi("pencil", "Renombrar", "F2") + (mi("image", "Cambiar portada…") + mi("x", "Quitar portada") if remove else mi("image", "Editar portada…"))
    items += mi("external", "Abrir carpeta en el Explorador") + '<div class="sep"></div>' + mi("trash", "Eliminar proyecto…", "" if own else "Supr", danger=True)
    return f'<div class="menu" style="{style};width:300px">{items}</div>'


def framed(stage=250):
    """The image under the square frame: what stays outside is dimmed, as Overlay's panel clips it."""
    return (f'<div style="width:{stage}px;height:{stage}px;border:1px solid var(--border);border-radius:8px;overflow:hidden;position:relative;background:var(--raised)">'
            f'<div class="cv" style="width:100%;height:100%;border-radius:0">{art("desert", SQUARE)}</div></div>')


def cover_dialog():
    preview = (f'<div class="panel" style="background:var(--window);padding:12px 14px"><div class="row" style="gap:14px">{cover(96, "desert")}'
               f'<div><div style="font-weight:600;font-size:23px">Mandalorian</div><div class="small secondary" style="margin-top:3px">2 fuentes · 171 clips</div></div></div></div>')
    left = (f'<div style="width:252px">{framed()}<div class="row" style="margin-top:12px;gap:12px"><span class="small secondary">Zoom</span>'
            f'<div class="slider" style="flex:1"><i style="width:22%"></i><b style="left:calc(22% - 7px)"></b></div></div>'
            f'<div style="margin-top:12px">{btn("Mostrar imagen completa", "compact")}</div></div>')
    right = (f'<div class="grow"><div class="small secondary" style="font-weight:600;margin-bottom:8px">Así se verá</div>{preview}'
             f'<div style="margin-top:12px" class="secondary">mandalorian-poster.jpg · 1920 × 1080</div>'
             f'<div class="small secondary" style="margin-top:4px">Arrastra la imagen para encuadrarla. Usa la rueda del ratón o el control deslizante para hacer zoom.</div>'
             f'<div class="small secondary" style="margin-top:10px">PNG o JPEG, de hasta 16 MB. La imagen original no se modifica.</div>'
             f'<div style="margin-top:14px">{btn("Elegir otra…", "compact", "image")}</div></div>')
    return (f'<div class="scrim"><div class="modal" style="width:780px"><h2 style="font-size:22px">Editar portada</h2><div class="secondary" style="margin:4px 0 16px">Mandalorian</div>'
            f'<div class="panel" style="padding:16px"><div class="row" style="gap:24px;align-items:flex-start">{left}{right}</div></div>'
            f'<div class="spread" style="margin-top:18px">{btn("Quitar portada", "danger", "x")}<div class="row">{btn("Cancelar")}{btn("Guardar portada", "primary", "check", ON_ACCENT)}</div></div></div></div>')


PROJECTS = [("R3", "c-violet", None, "Rick and Mory 3", 1, 0, "0", "—", "Hace 1 h"),
            ("RM", "c-amber", "vortex", "Rick and Mory", 1, 4, "4.120", "312", "Ayer"),
            ("MA", "c-teal", "desert", "Mandalorian", 2, 4, "171", "40", "Hace 3 días"),
            ("ET", "c-teal", "forest", "Escape from Tarkov", 5, 9, "642", "58", "Hace 6 días"),
            ("CF", "c-amber", None, "Collinfurze", 1, 2, "37", "—", "Hace 9 días")]


def projects_body(hover, inside=""):
    rows = ""
    for ini, cls, kind, name, src, voices, clips, review, when in PROJECTS:
        n = f"{src} fuente{'s' if src != 1 else ''}"
        dots = f'<span class="ibtn{" on" if name == hover else ""}">{ic("dots", TEXT, 16, 2.6)}</span>'
        rows += (f'<div class="prow{" hover" if name == hover else ""}"><div class="row">{cover(40, kind, ini, cls)}'
                 f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">{n}</div></div></div>'
                 f'<span>{src}</span><span>{voices}</span><span>{clips}</span><span class="muted">{review}</span><span>{pill(n, "info")}</span>'
                 f'<span class="secondary">{when}</span><span class="act">{dots}</span></div>')
    head = ('<div class="prow head"><span>Proyecto</span><span>Fuentes</span><span>Voces</span><span>Clips</span><span>Por revisar</span>'
            '<span>Estado</span><span>Actividad</span><span></span></div>')
    return f"""<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">TU BIBLIOTECA</div><h1>Proyectos</h1>
<p class="subtitle">Convierte vídeos y audios en clips listos para tu soundboard.</p></div>
<div class="row" style="margin-top:20px">{btn("Crear proyecto", "primary", "plus", ON_ACCENT)}</div></div>
<div class="spread" style="margin:22px 0 14px"><span class="small eyebrow">5 proyectos</span>
<div class="field placeholder" style="width:260px">{ic("search")}<span style="margin-left:8px">Buscar un proyecto</span></div></div>
<div class="panel" style="padding:6px 8px;flex:1;min-height:0;position:relative">{head}{rows}{inside}</div>"""


def summary():
    """The «Resumen» tab, as ProjectView.xaml draws it."""
    empty = (f'<div style="width:62px;height:62px;border-radius:50%;border:1px solid var(--border);background:var(--raised);display:flex;align-items:center;justify-content:center;margin:0 auto">'
             f'{ic("folder", ACCENT, 30)}</div><div style="font-size:26px;font-weight:600;margin-top:18px">2 fuentes</div>'
             f'<div class="secondary" style="margin-top:12px">Clipper las prepara solo. Lo siguiente es decir quién habla, en «Voces».</div>'
             f'<div class="row" style="justify-content:center;margin-top:18px">{btn("Ver fuentes", "accent-outline", "arrow")}{btn("Ver voces", "accent-outline", "arrow")}</div>')

    def fact(k, v):
        return f'<div style="display:grid;grid-template-columns:140px 1fr;font-size:13px;margin-bottom:8px"><span class="secondary">{k}</span><span>{v}</span></div>'
    details = (f'<h3 style="margin-bottom:14px">Detalles</h3><div class="panel raised" style="padding:12px 14px"><div class="label">Carpeta</div>'
               f'<div class="row">{ic("folder", ACCENT)}Biblioteca\\Mandalorian</div></div><div style="margin-top:14px">{fact("Creado", "19 nov 2026")}{fact("Abierto", "Hoy, 12:10")}{fact("Ocupa", "1,6 GB")}</div>'
               f'<div class="divider"></div>{btn("Abrir en el Explorador", "", "external")}')
    return (f'<div style="display:grid;grid-template-columns:1fr 380px;gap:18px;flex:1;min-height:0"><div class="panel" style="display:flex;align-items:center;justify-content:center;text-align:center">'
            f'<div>{empty}</div></div><div class="panel">{details}</div></div>')


def settings_cover():
    def grp(title, content):
        return (f'<div class="small muted" style="margin:0 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div><div class="panel" style="padding:0">{content}</div>')

    def line(icon, title, text, control):
        return (f'<div class="spread" style="padding:11px 16px"><div class="row" style="gap:12px">{ic(icon, ACCENT, 20)}<div><div style="font-weight:600">{title}</div>'
                f'<div class="small secondary" style="margin-top:2px">{text}</div></div></div>{control}</div>')
    cov = (f'<div class="row" style="gap:18px;padding:14px 16px;background:var(--selected-soft);box-shadow:inset 3px 0 0 var(--accent);border-radius:8px">{cover(96, "desert")}'
           f'<div class="grow"><div style="font-weight:600">Imagen del proyecto</div><div class="small secondary" style="margin:2px 0 10px">Se ve en Proyectos y en la cabecera del proyecto, recortada en cuadrado por el centro. '
           f'También puedes soltar aquí una imagen PNG o JPEG.</div><div class="row">{btn("Cambiar imagen…", "compact", "image")}{btn("Quitar", "compact", "x")}</div></div></div>')
    tpl = line("layers", "Game communication", "Las categorías de este proyecto salen de esta plantilla y siguen sus cambios", btn("Cambiar plantilla", "compact", "layers"))
    kind = {"laugh": "sonido", "cry": "sonido", "scream": "sonido", "effort": "sonido", "battle": "frase o sonido"}
    chips = "".join(f'<span class="tchip">{toggle(True)}{n}{f" <span class=k>· {kind[n]}</span>" if n in kind else ""}</span>' for n in CATS)
    cats = (f'<div style="padding:12px 16px"><div class="spread" style="margin-bottom:8px"><span class="small secondary"><b style="font-weight:600;color:{TEXT}">18 de 18 activas</b> · pasa el ratón '
            f'por una categoría para ver qué busca</span>{btn("Activar todas", "compact dis")}</div><div class="chips">{chips}</div></div>')
    noise = line("volume", "Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz.", '<div class="field select" style="width:320px">Como en Ajustes (activada)</div>')
    return (f'<div style="display:flex;flex-direction:column;gap:12px;max-width:1180px"><div>{grp("PORTADA", cov)}</div><div>{grp("PLANTILLA", tpl)}</div>'
            f'<div>{grp("CATEGORÍAS", cats)}</div><div>{grp("AUDIO", noise)}</div></div>')


PEN = f'<span class="pen">{ic("pencil", TEXT, 14)}</span>'


def screen_183():
    # A: Overlay's way. The pencil on the banner's cover, «Editar portada…» in both «⋯» menus, and a panel that frames the image.
    hot = cover(96, None).replace('<div class="cover c-teal">MA</div>',
                                  f'<div class="cover c-teal" style="position:relative;box-shadow:0 0 0 2px {ACCENT}">MA<span class="pen" style="position:absolute;right:5px;bottom:5px;width:28px;height:28px;'
                                  f'border-radius:7px;background:rgba(10,10,8,.82);border:1px solid {SECONDARY};display:flex;align-items:center;justify-content:center">{ic("pencil", TEXT, 14)}</span></div>')
    inside = '<div class="tipbox" style="left:18px;top:118px">Editar portada</div>' + project_menu("right:18px;top:80px")
    page("183-portada-A1-donde-se-cambia", banner("Resumen", cov=hot, menu_on=True, inside=inside) + summary(),
         tip="Ponle una portada a tu proyecto: pasa el ratón por sus iniciales o usa «Editar portada…» en «⋯».")
    page("183-portada-A2-editar-portada", banner("Resumen") + summary(), overlay=cover_dialog(),
         tip="Suelta una imagen en la ventana o pégala con Ctrl+V.")
    page("183-portada-A3-en-proyectos", projects_body("Mandalorian", project_menu("right:14px;top:218px", own=False)), status="CrossVoice Clipper · 5 proyectos",
         tip="«⋯» abre las acciones de un proyecto sin abrirlo.")
    page("183-portada-A4-en-el-proyecto", banner("Resumen", cov=cover(96, "desert")) + summary(),
         tip="Un proyecto sin portada sigue mostrando sus iniciales.")
    # B: no panel. The image is picked in Windows' dialog and cut square by its center.
    inside = project_menu("right:18px;top:80px", remove=True, hover="Cambiar portada…")
    page("183-portada-B-directa", banner("Resumen", cov=cover(96, "desert", extra=PEN, klass="hot"), menu_on=True, inside=inside) + summary(),
         tip="La imagen se recorta en cuadrado por el centro.")
    # C: a group of «Ajustes del proyecto».
    page("183-portada-C-en-ajustes-del-proyecto", banner("Ajustes del proyecto", cov=cover(96, "desert")) + settings_cover(),
         tip="La portada se ve en Proyectos y en la cabecera del proyecto.")


# ================================================================= 184 · the cover in the .cvo (81 B)
def export_body(*, switch):
    profiles = [("CrossVoice Overlay", ".cvo · un personaje · Opus como Overlay", True), ("WAV 48 kHz", "Carpeta de audio · WAV · Sin pérdida · 48 kHz", False),
                ("FLAC", "Carpeta de audio · FLAC · Sin pérdida · 48 kHz", False), ("Opus / OGG", "Carpeta de audio · Opus · Parámetros de Overlay · 48 kHz", False)]
    cards = "".join(f'<div class="panel raised" style="padding:9px 12px;margin-bottom:8px;{"border-color:var(--accent);background:var(--selected-soft)" if on else ""}">'
                    f'<div class="row" style="gap:10px"><span class="rad{" on" if on else ""}"></span><div><div style="font-weight:600">{n}</div>'
                    f'<div class="small secondary">{d}</div></div></div></div>' for n, d, on in profiles)
    left = (f'<div class="panel" style="padding:14px;display:flex;flex-direction:column"><div class="small secondary" style="margin-bottom:8px">Perfil de exportación</div>'
            f'{cards}<div style="margin-top:auto"><div class="small secondary" style="margin-bottom:6px">Personaje</div>'
            f'<div class="field select">Mando · 96 publicados</div><div class="small secondary" style="margin:12px 0 6px">Destino</div>'
            f'<div class="row" style="gap:8px"><div class="field" style="flex:1;min-width:0;white-space:nowrap;overflow:hidden">{ic("folder", SECONDARY, 14)}&nbsp; Exportaciones\\Mandalorian\\Cross…</div>{btn("Cambiar")}</div></div></div>')
    cells = "".join(f'<div class="vline{"" if MANDO.get(c) else " empty"}"><span>{c}</span><span class="n">{MANDO.get(c) or "—"}</span></div>' for c in CATS)
    overlay_card = (f'<div class="small secondary" style="margin:14px 0 6px">Así se verá en Overlay</div><div style="background:#0B1016;border:1px solid var(--border);border-radius:8px;height:112px;display:grid;'
                    f'grid-template-columns:.38fr .62fr;align-items:center;overflow:hidden"><div style="padding:10px"><div class="cv" style="width:88px;height:88px;border-radius:7px">{art("desert", SQUARE)}</div></div>'
                    f'<div style="font-weight:600;font-size:17px;line-height:1.25;padding-right:10px">Mando · Mandalorian</div></div>')
    if switch:
        note = (f'<div class="spread" style="margin-top:12px;padding:10px 12px;border:1px solid #2b5a8a;border-radius:7px;background:var(--selected-soft)"><div><div style="font-weight:600;font-size:13px">Incluir la portada</div>'
                f'<div class="small secondary">La del proyecto, en cada .cvo</div></div>{toggle(True)}</div>')
    else:
        note = f'<div class="row small secondary" style="margin-top:12px;gap:8px;align-items:flex-start">{ic("image", ACCENT, 15)}<span>Con la portada del proyecto. En Overlay puedes cambiarla o quitarla.</span></div>'
    side = (f'<div style="width:270px;flex:none"><div class="panel raised" style="padding:12px 14px"><div class="small secondary">Se generará</div>'
            f'<div style="font-weight:600;font-size:17px;margin-top:4px">Mando.cvo · 1 página · 18 voicelines · 96 variantes</div>'
            f'<div class="small secondary" style="margin-top:6px">Opus como Overlay · estilo Classic · sin atajos</div></div>{note}{overlay_card}</div>')
    right = (f'<div class="panel" style="padding:14px 16px;display:flex;flex-direction:column;gap:12px"><b style="font-size:16px;font-weight:600">Lo que se generará</b>'
             f'<div class="row" style="gap:16px;align-items:flex-start"><div class="grow"><div class="ovpage"><div class="ph"><b>Mando</b><span>Página 1 de 1 · Classic</span></div>'
             f'<div class="vgrid three">{cells}</div></div><div class="small secondary" style="margin-top:8px">Cada categoría es una voiceline y sus clips, sus variantes; una voiceline vacía se puede llenar en Overlay.</div></div>{side}</div>'
             f'<div style="margin-top:auto" class="row">{btn("Exportar Mando.cvo", "primary", "export", ON_ACCENT)}{btn("Abrir la carpeta", "", "folder")}</div></div>')
    return banner("Exportación", cov=cover(96, "desert")) + f'<div style="display:grid;grid-template-columns:380px 1fr;gap:16px;flex:1;min-height:0">{left}{right}</div>'


def screen_184():
    page("184-cvo-A-con-la-portada", export_body(switch=False), tip="El .cvo lleva la portada del proyecto; en Overlay puedes cambiarla o quitarla.")
    page("184-cvo-B-con-interruptor", export_body(switch=True), tip="«Incluir la portada» decide si los .cvo de este proyecto llevan su imagen.")


for build in (screen_182, screen_183, screen_184):
    build()
