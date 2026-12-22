"""Generate the «Ordering the Library» mockups as HTML; render.ps1 makes the PNGs.

Screens: how a click on a column's header orders the Library's table (227, three alternatives), and what every alternative shares
(228): the order without a click, what has no value, «Aprobar y siguiente» in an order that the decision changes, and the order
with the filters. The shell, the Library and its editor are copied from the M4 generator (71 A with D241's reasons, D251's chip and
182 B's grid). Interface copy is Spanish (my language). The project «Patrulla Galáctica», its characters and its clips are made up.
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
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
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
    "up": '<path d="M12 19V5M6 11l6-6 6 6"/>',
    "down": '<path d="M12 5v14M6 13l6 6 6-6"/>',
    "updown": '<path d="M8 9l4-4 4 4M8 15l4 4 4-4"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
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
.gridhead {{ display:flex; align-items:baseline; justify-content:space-between; font-size:12px; color:{SECONDARY}; margin-bottom:6px; }}
.gridhead b {{ color:{TEXT}; font-weight:600; font-size:13px; }}
.cgrid {{ display:grid; grid-template-columns:repeat(4, minmax(0, 1fr)); gap:4px; }}
.cg {{ display:flex; align-items:center; justify-content:space-between; gap:6px; height:25px; padding:0 8px; border-radius:5px; background:var(--raised); font-size:12px; border:1px solid transparent; white-space:nowrap; }}
.cg span {{ overflow:hidden; text-overflow:ellipsis; }}
.cg b {{ font-weight:600; font-variant-numeric:tabular-nums; }}
.cg.empty {{ background:transparent; color:#6E6D75; border-color:#26262b; }}
.cg.empty b {{ font-weight:400; }}
/* the sortable headers */
th.s {{ position:relative; white-space:nowrap; }}
th.s .h {{ display:inline-flex; align-items:center; gap:5px; padding:3px 7px; margin:-3px -7px; border-radius:5px; }}
th.s.hover .h {{ background:var(--hover); color:{TEXT}; }}
th.s.on .h {{ color:{TEXT}; font-weight:600; }}
th.s.onc .h {{ color:{TEXT}; font-weight:600; background:var(--selected-soft); box-shadow:inset 0 0 0 1px #2b5a8a; }}
.tipbox {{ position:absolute; background:var(--raised); border:1px solid var(--border); border-radius:6px; padding:5px 10px; font-size:12px; white-space:nowrap; z-index:8; box-shadow:0 10px 24px rgba(0,0,0,.5); color:{TEXT}; font-weight:400; }}
.orderline {{ display:flex; align-items:center; gap:10px; font-size:13px; color:{SECONDARY}; margin:-2px 0 -2px 2px; }}
.orderline b {{ color:{TEXT}; font-weight:600; }}
.xchip {{ display:inline-flex; align-items:center; gap:6px; padding:3px 10px 3px 8px; border-radius:12px; border:1px solid #2b5a8a; background:var(--selected-soft); color:{TEXT}; }}
.hmenu {{ position:absolute; top:34px; left:-8px; width:250px; z-index:9; }}
.hmenu .mi {{ font-weight:400; color:{TEXT}; }}
.hmenu .mi .ck {{ width:16px; display:inline-flex; }}
.hmenu .cap {{ font-size:11px; color:{MUTED}; letter-spacing:.05em; padding:6px 12px 4px; font-weight:600; }}
tr.moved td {{ background:rgba(105,218,155,.07); }}
tr.gone td {{ opacity:.45; }}
.page-title h1 {{ font-size:22px; }}
.mini {{ display:flex; flex-direction:column; gap:10px; min-height:0; }}
.mini table.compact td {{ padding:6px 10px; }}
.mini .cap2 {{ font-size:13px; color:{SECONDARY}; }}
.mini .cap2 b {{ color:{TEXT}; font-weight:600; }}
.ba {{ display:grid; grid-template-columns:1fr 34px 1fr; gap:6px; align-items:start; }}
.ba .arrowcol {{ display:flex; align-items:center; justify-content:center; height:100%; color:{MUTED}; }}
</style>"""


def page(name, body, *, tip, status="CrossVoice Clipper · Patrulla Galáctica", active="projects", overlay="", size=(2048, 1152)):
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


# ================================================================= made-up data
# Kept in the order the Library shows today: the newest extraction first, each file's clips in their time order.
# text, translation, character ("" for none), category ("" for none), state (ok, warn, rej), reason, reviewed, sound group (for clips without words)
VEGA, RUIZ, BIX, KAEL = "Capitana Vega", "Doc Ruiz", "Bix", "Kael"
CLIPS = [
    ("Stay behind me and keep quiet.", "Quédate detrás de mí y no hagas ruido.", KAEL, "follow", "ok", "", False, ""),
    ("We hold this corridor until dawn.", "Aguantamos este pasillo hasta el amanecer.", VEGA, "hold", "ok", "", False, ""),
    ("Thanks, I owe you one.", "Gracias, te debo una.", BIX, "thanks", "ok", "", True, ""),
    ("", "", RUIZ, "scream", "warn", "Sonido que no se publica solo", False, "Grito"),
    ("Absolutely not.", "Ni hablar.", VEGA, "no", "ok", "", False, ""),
    ("", "", BIX, "laugh", "ok", "", False, "Risa"),
    ("Move, move, move!", "¡Vamos, vamos, vamos!", KAEL, "follow", "warn", "La categoría no está clara", False, ""),
    ("Over here, quickly!", "¡Aquí, rápido!", RUIZ, "help", "ok", "", False, ""),
    ("You picked the wrong ship.", "Te has equivocado de nave.", KAEL, "intimidate", "ok", "", True, ""),
    ("", "", "", "effort", "warn", "Sonido: falta saber de quién es", False, "Suspiro o esfuerzo"),
    ("Yes, captain.", "Sí, capitana.", BIX, "yes", "ok", "", True, ""),
    ("Easy now, nobody has to get hurt.", "Tranquilo, nadie tiene que salir herido.", RUIZ, "friendly", "warn", "La categoría no está clara", False, ""),
    ("Sorry, that was my fault.", "Perdón, ha sido culpa mía.", BIX, "", "warn", "Sin categoría", False, ""),
    ("Back to the shuttle!", "¡Volved a la lanzadera!", VEGA, "retreat", "ok", "", False, ""),
]
# The reasons in the order of «Todos los motivos» (ClipReasons).
REASONS = ["Voz dudosa", "La categoría no está clara", "Sin categoría", "Bordes dudosos", "Transcripción dudosa", "Ruido de fondo sin limpiar",
           "Demasiado largo", "Sonido: falta saber de quién es", "Sonido que no se publica solo"]
COUNTS = "Todos 14", "Publicados 9", "Dudosos 5", "Rechazados 1"
CATS = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendly", "retreat", "hold", "hello", "follow", "battle",
        "respect", "cry", "scream", "effort"]
GRID = {"yes": 1, "no": 1, "help": 1, "intimidate": 1, "laugh": 1, "thanks": 1, "retreat": 1, "hold": 1, "follow": 1}


def plain(text):
    return "".join(c for c in text.lower() if c.isalnum() or c == " ").strip()


# The rules every alternative shares: the key of each column, what has no value goes last in both directions, ties keep the order above.
def key(column, clip):
    text, _, char, cat, state, reason, reviewed, group = clip
    if column == "clip":
        return (0, plain(text)) if text else (1, plain(group))
    if column == "char":
        return (0, char.lower()) if char else None
    if column == "cat":
        return (0, cat) if cat else None
    rank = {"warn": 0, "ok": 1, "rej": 2}[state]
    return (rank, REASONS.index(reason) if reason else 0)


def ordered(clips, column=None, down=False):
    if column is None:
        return list(clips)
    valued = [c for c in clips if key(column, c) is not None]
    empty = [c for c in clips if key(column, c) is None]
    valued.sort(key=lambda c: key(column, c), reverse=down)
    if down:  # a stable descending order keeps ties in the order above
        groups = {}
        for c in clips:
            if key(column, c) is not None:
                groups.setdefault(key(column, c), []).append(c)
        valued = [c for k in sorted(groups, reverse=True) for c in groups[k]]
    return valued + empty


# ================================================================= the project shell (ProjectView.xaml)
def tabs_html(on):
    tabs = [("Resumen", None), ("Fuentes", 3), ("Voces", 4), ("Extracción", None), ("Biblioteca", 14), ("Compositor", None),
            ("Exportación", None), ("Ajustes del proyecto", None)]
    t = ""
    for label, count in tabs:
        cnt = f' <span class="count">{count}</span>' if count is not None else ""
        t += f'<div class="tab {"on" if label == on else ""}">{label}{cnt}</div>'
    return f'<div class="tabs" style="margin:16px 0 18px">{t}</div>'


def banner(on):
    state = pill("3 fuentes", "info") + " " + pill("✓ Extracción terminada · 3 fuentes", "ok")
    cov = '<div class="cover c-violet">PG</div>'
    dots = f'<span class="btn icon">{ic("dots", sw=2.6)}</span>'
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px;position:relative;overflow:visible"><div class="spread"><div class="row" style="gap:18px">
{cov}<div><h2 style="font-size:27px">Patrulla Galáctica</h2>
<div class="small secondary" style="margin:3px 0 8px">Creado el 2 dic · Biblioteca\\Patrulla Galáctica · Game communication · 0,9 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{btn("Ver en la Biblioteca", "primary", "arrow", ON_ACCENT)}{dots}</div></div></div>
{tabs_html(on)}"""


# ================================================================= the Library (71 A as LibraryView.xaml draws it)
def lib_filters(who="Todos los personajes", cat="Todas las categorías", state=0):
    seg1 = '<div class="seg"><span class="on">Clips</span><span>Cobertura</span></div>'
    seg2 = '<div class="seg">' + "".join(f'<span{" class=on" if i == state else ""}>{t}</span>' for i, t in enumerate(COUNTS)) + '</div>'

    def sel(text, chosen=False):
        edge = f";border-color:{ACCENT};color:{TEXT}" if chosen else ""
        return f'<div class="field select" style="min-height:36px;padding:5px 10px;white-space:nowrap;flex:1;min-width:0;overflow:hidden{edge}">{text}</div>'
    search = f'<div class="search" style="flex:2;min-width:0;height:36px">{ic("search", MUTED, 14)}Buscar en el texto o la traducción</div>'
    lists = sel(who, who != "Todos los personajes") + sel(cat, cat != "Todas las categorías") + sel("Frases y sonidos") + sel("Todos los motivos")
    return (f'<div style="display:flex;flex-direction:column;gap:10px"><div class="row" style="gap:10px">{seg1}{seg2}</div>'
            f'<div class="row" style="gap:10px">{search}{lists}</div></div>')


def state_cell(state, reason, reviewed):
    if state == "ok":
        rev = f' <span style="color:{ACCENT};font-size:12px">· revisado</span>' if reviewed else ""
        return f'<span class="state-ok">✓ Publicado</span>{rev}'
    if state == "rej":
        return f'<span class="muted">Rechazado</span>'
    return f'<span class="state-warn">● Dudoso</span><div class="small secondary" style="margin-top:2px">{reason}</div>'


HEADS = [("clip", "Clip"), ("char", "Personaje"), ("cat", "Categoría"), ("state", "Estado")]


def head_cell(column, label, sort, hover, extra, menu_style):
    """One header: the column sorted shows its arrow; a header under the pointer shows ↕ and its tooltip."""
    col, down = sort if sort else (None, False)
    cls = "s"
    arrow = ""
    if column == col:
        cls += " onc" if menu_style else " on"
        arrow = ic("down" if down else "up", ACCENT, 14, 2.2)
    elif column == hover:
        cls += " hover"
        arrow = ic("updown", SECONDARY, 13, 2)
    if menu_style and column == hover and column != col:
        arrow = ic("updown", SECONDARY, 13, 2)
    inside = extra.get(column, "")
    return f'<th class="{cls}"><span class="h">{label}{arrow}</span>{inside}</th>'


def clip_title(clip, under=True):
    text, tr, *_rest = clip
    group = clip[7]
    if text:
        return f'<div style="font-weight:600">«{text}»</div>' + (f'<div class="small secondary">{tr}</div>' if under else "")
    return f'<div style="font-weight:600">{group}</div>' + ('<div class="small muted">Sin palabras</div>' if under else "")


def lib_table(clips, on, sort=None, hover=None, extra=None, menu_style=False, marks=None, small=False, cols=("clip", "char", "cat", "state"), under=True):
    extra = extra or {}
    marks = marks or {}
    heads = "".join(head_cell(c, l, sort, hover, extra, menu_style) for c, l in HEADS if c in cols)
    out = f'<tr><th style="width:44px"></th>{heads}</tr>'
    for i, clip in enumerate(clips):
        text, tr, char, cat, state, reason, reviewed, group = clip
        cls = []
        if i == on:
            cls.append("on")
        if i in marks:
            cls.append(marks[i])
        cl = f' class="{" ".join(cls)}"' if cls else ""
        who = char or f'<span class="muted">—</span>'
        chip = f'<span class="catchip">{cat}</span>' if cat else '<span class="small muted">Sin categoría</span>'
        cells = {"clip": f'<td>{clip_title(clip, under)}</td>',
                 "char": f'<td style="width:{150 if small else 170}px">{who}</td>',
                 "cat": f'<td style="width:{130 if small else 150}px">{chip}</td>',
                 "state": f'<td style="width:{(200 if len(cols) < 4 else 220) if small else 280}px;white-space:nowrap">{state_cell(state, reason, reviewed)}</td>'}
        out += f'<tr{cl}><td style="width:44px">{play(28 if small else 30)}</td>' + "".join(cells[c] for c in cols) + '</tr>'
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
    text, tr, char, cat, state, reason, reviewed, group = clip
    title = f"«{text}»" if text else group
    trl = f'<div class="small secondary" style="margin-top:3px">{tr}</div>' if tr else '<div class="small muted" style="margin-top:3px">Sin palabras</div>'
    st = (pill("✓ Publicado", "ok") + ' <span class="small secondary">Pasó todas las comprobaciones</span>' if state == "ok"
          else pill("● Dudoso", "warn") + f' <span class="small secondary">{reason}</span>')
    lvl = f'<span class="lvl">{ic("level", ACCENT, 13)}Volumen igualado · +9 dB</span>'
    return (f'<div><div class="row" style="gap:12px;align-items:flex-start">{play(34)}<div class="grow"><div style="font-weight:600;font-size:16px">{title}</div>{trl}'
            f'<div class="small muted" style="margin-top:4px">T1E04.mkv · 08:12–08:14 · 1,9 s · Clasificado por Qwen4 35B A3B</div></div></div>'
            f'<div class="row" style="gap:8px;margin-top:10px">{st}{lvl}</div></div>')


def transport():
    seg = '<div class="seg"><span class="on">Clip</span><span>Con contexto</span></div>'
    buttons = (btn("Escuchar", "sm primary", "play", ON_ACCENT) + btn("Dividir aquí", "sm dis", "scissors")
               + btn("Unir con el siguiente", "sm dis", "join") + btn("Deshacer", "sm dis", "undo"))
    return f'<div class="edbar">{seg}<span class="time">0,0 / 1,9 s</span></div><div class="edbar">{buttons}</div>'


def fields(char, cat):
    return (f'<div class="edfields"><div><div class="label">Personaje</div><div class="field select">{char or "Elige un personaje"}</div></div>'
            f'<div><div class="label">Categoría</div><div class="field select">{cat or "Elige una categoría"}</div></div></div>')


def actions(state):
    if state == "ok":
        return f'<div class="edacts">{btn("Guardar cambios", "sm primary dis", "check")}{btn("Rechazar", "sm danger", "x")}</div>'
    return (f'<div class="edacts">{btn("Aprobar y siguiente", "sm primary", "check", ON_ACCENT)}{btn("Saltar", "sm", "skip")}'
            f'{btn("Rechazar", "sm danger", "x")}</div>')


def decided(clip):
    char, cat, state = clip[2], clip[3], clip[4]
    lines = [("check", OK, f"Voz de {char} reconocida"),
             ("check", OK, f"Categoría «{cat}» confirmada") if state == "ok" else ("alert", WARN, f"Categoría: la comprobación no confirmó «{cat}»"),
             ("check", OK, "Bordes limpios"), ("check", OK, "Transcripción segura")]
    items = "".join(f'<span>{ic(i, c, 13)}{t}</span>' for i, c, t in lines)
    return f'<div><div class="label" style="margin-bottom:4px">CÓMO SE DECIDIÓ</div><div class="decided">{items}</div></div>'


def grid_b(counts, who):
    cells = ""
    for c in CATS:
        n = counts.get(c, 0)
        cells += f'<div class="cg{"" if n else " empty"}"><span>{c}</span><b>{n or "—"}</b></div>'
    total = sum(counts.values())
    return f'<div><div class="gridhead"><b>Publicados por categoría</b><span>{who} · {total}</span></div><div class="cgrid">{cells}</div></div>'


def library_body(table, clip, *, filters=None, above=""):
    left = (f'<div class="panel" style="padding:12px 14px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px;position:relative">'
            f'{filters or lib_filters()}{above}{table}</div>')
    editor = f'{ed_head(clip)}{wave(540, 92, 7, .86)}{transport()}{fields(clip[2], clip[3])}{actions(clip[4])}{decided(clip)}'
    column = "display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden"
    right = (f'<div style="display:flex;flex-direction:column;gap:12px;min-height:0"><div class="panel" style="padding:16px 18px;flex:1;{column}">{editor}</div>'
             f'<div class="panel" style="padding:12px 18px 14px">{grid_b(GRID, "Todos los personajes")}</div></div>')
    return banner("Biblioteca") + f'<div style="display:grid;grid-template-columns:1fr 600px;gap:16px;flex:1;min-height:0">{left}{right}</div>'


def tip_at(text, left, top=30):
    return f'<div class="tipbox" style="left:{left}px;top:{top}px">{text}</div>'


CYCLE = "Un clic ordena de la A a la Z; otro, de la Z a la A; un tercero vuelve a «Más recientes primero»."


# ================================================================= 227 · ordering by a header
def screen_227():
    # A: an arrow in the header; three clicks: A → Z, Z → A, back to the order without a click. Remembered per project.
    rows = ordered(CLIPS, "char")
    on = 0
    extra = {"cat": tip_at("Ordenar por categoría", -6)}
    page("227-orden-A1-flecha-tres-clics", library_body(lib_table(rows, on, sort=("char", False), hover="cat", extra=extra), rows[on]),
         tip=CYCLE)
    rows = ordered(CLIPS, "state")
    on = 0
    extra = {"state": tip_at("Publicados primero", -6)}
    page("227-orden-A2-estado-dudosos-primero", library_body(lib_table(rows, on, sort=("state", False), hover=None, extra=extra), rows[on]),
         tip="Por estado, los dudosos van primero, juntos por su motivo en el orden de «Todos los motivos»; luego los publicados.")
    # B: two clicks (A → Z and Z → A) and a line above the table that says the order, with «Quitar el orden».
    rows = ordered(CLIPS, "char", down=True)
    on = 0
    line = (f'<div class="orderline"><span class="xchip">{ic("down", ACCENT, 13, 2.2)}<span>Ordenado por <b>personaje</b>, de la Z a la A</span>'
            f'<span style="margin-left:4px;display:inline-flex">{ic("x", SECONDARY, 13, 2.2)}</span></span>'
            f'<span>El aspa vuelve a «Más recientes primero».</span></div>')
    page("227-orden-B-dos-clics-y-su-linea", library_body(lib_table(rows, on, sort=("char", True)), rows[on], above=line),
         tip="Un clic en la cabecera ordena de la A a la Z; otro, de la Z a la A. El aspa de la línea quita el orden.")
    # C: a click opens a short menu under the header, with the orders that column has.
    rows = ordered(CLIPS, "cat")
    on = 1

    def mi(text, checked=False, hover=False, icon=None):
        ck = ic("check", ACCENT, 14, 2.4) if checked else (ic(icon, SECONDARY, 14) if icon else "")
        return f'<div class="mi{" hover" if hover else ""}"><span class="ck">{ck}</span>{text}</div>'
    menu = (f'<div class="menu hmenu"><div class="cap">ORDENAR POR CATEGORÍA</div>{mi("De la A a la Z", True)}{mi("De la Z a la A", hover=True)}'
            f'{mi("Como en la plantilla")}<div class="sep"></div>{mi("Más recientes primero", icon="clock")}</div>')
    page("227-orden-C-menu-en-la-cabecera", library_body(lib_table(rows, on, sort=("cat", False), extra={"cat": menu}, menu_style=True), rows[on]),
         tip="Cada cabecera tiene sus órdenes: Personaje, «Como en Voces»; Clip, «Por fuente y tiempo»; Estado, «Dudosos primero».")


# ================================================================= 228 · common to every alternative
def compact_filters():
    def sel(text, chosen=False):
        edge = f";border-color:{ACCENT};color:{TEXT}" if chosen else ""
        return f'<div class="field select" style="min-height:34px;padding:5px 10px;white-space:nowrap;flex:1;min-width:0;overflow:hidden{edge}">{text}</div>'
    search = f'<div class="search" style="flex:1.3;min-width:0;height:34px">{ic("search", MUTED, 14)}Buscar en el texto o la traducción</div>'
    return f'<div class="row" style="gap:10px">{search}{sel(KAEL, True)}{sel("Todas las categorías")}</div>'


def mini(title, caption, content):
    return (f'<div class="panel mini" style="padding:14px 16px"><h2 class="section-title">{title}</h2>'
            f'<div class="cap2">{caption}</div>{content}</div>')


def screen_228():
    default = mini("Sin ningún clic: «Más recientes primero»",
                   "Como hasta ahora: lo último extraído arriba, cada archivo en el orden en que se dice, y las frases compuestas al final. "
                   "Ninguna cabecera lleva flecha.",
                   lib_table(CLIPS[:5], 0, small=True))
    down = ordered(CLIPS, "char", down=True)
    empty = mini("Lo que no tiene valor va al final",
                 "En los dos sentidos: un clip sin personaje («—»), sin categoría o retirada de la plantilla, y los sonidos sin palabras "
                 "(después de los que tienen texto, por su nombre). Aquí, <b>Personaje de la Z a la A</b>.",
                 lib_table(down[-5:], -1, sort=("char", True), small=True))
    # «Aprobar y siguiente» with the table ordered by state: the approved clip goes to its place, and the clip that was below it is chosen.
    some = [CLIPS[i] for i in (0, 3, 4, 6, 11)]
    before = ordered(some, "state")
    approved = before[0]
    now = approved[:4] + ("ok", "", True, approved[7])
    after = ordered([now if c is approved else c for c in some], "state")
    two = ("clip", "state")
    ba = (f'<div class="ba"><div><div class="cap2" style="margin-bottom:4px">Al pulsar «Aprobar y siguiente»</div>{lib_table(before, 0, sort=("state", False), small=True, cols=two, under=False)}</div>'
          f'<div class="arrowcol">{ic("arrow", MUTED, 22)}</div>'
          f'<div><div class="cap2" style="margin-bottom:4px">Después</div>{lib_table(after, 0, sort=("state", False), small=True, cols=two, under=False, marks={after.index(now): "moved"})}</div></div>')
    approve = mini("«Aprobar y siguiente», ordenado por Estado",
                   "El clip aprobado pasa a su sitio entre los publicados, y se elige el que estaba debajo de él al pulsar, "
                   "no el que queda debajo de su sitio nuevo. Lo mismo con «Saltar», y al cambiar la categoría ordenando por Categoría.",
                   ba)
    mando = [c for c in CLIPS if c[2] == KAEL]
    filt = mini("Con los filtros y la búsqueda",
                "El orden se aplica a lo que muestran los filtros, y se queda al cambiarlos, al buscar o al pulsar una celda de "
                "«Publicados por categoría». Aquí, <b>Kael</b> por <b>Categoría de la A a la Z</b>.",
                compact_filters() + lib_table(ordered(mando, "cat"), 0, sort=("cat", False), small=True))
    body = ('<div class="page-title"><h1>228 · Común: el orden sin clic, lo que no tiene valor, «Aprobar y siguiente» y los filtros</h1></div>'
            '<div style="display:grid;grid-template-columns:1fr 1fr;grid-template-rows:auto auto;gap:14px;flex:1;min-height:0;align-content:start">'
            + default + empty + approve + filt + '</div>')
    page("228-comun", f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>',
         tip="Con muchos clips, ordenar no se nota: la lista ya está entera en Clipper.")


for build in (screen_227, screen_228):
    build()
