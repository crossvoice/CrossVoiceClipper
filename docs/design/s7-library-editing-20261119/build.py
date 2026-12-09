"""Generate the S7 (editing in the Library) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S7 needs: the Library with the clip editor (71, three alternatives, D106), splitting,
joining and trimming with context (72), a sheet of the editor's states (73), and extracting a whole Library
again or reclassifying its pending clips (74, D22, D109). Numbering continues S5's 61-62. The shell helpers
are copied from the S5 generator; pages share clipper.css, the approved s0.css to s5.css and this folder's
s7.css. Interface copy is Spanish (my language); projects, characters, lines, translations, sizes,
times and counts are illustrative.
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
       "../../s5-extraction-20261119/s5.css", "../s7.css"]
VERSION = "0.7.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
ERR = "#FF7772"
TEXT = "#F4F1EB"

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
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "stop": '<rect x="6" y="6" width="12" height="12" rx="1.5"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "users": '<circle cx="9" cy="8" r="3.5"/><path d="M2.5 20a6.5 6.5 0 0 1 13 0"/><path d="M16 4.5a3.5 3.5 0 0 1 0 7M18 14a6.5 6.5 0 0 1 3.5 6"/>',
    "undo": '<path d="M9 14L4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-3"/>',
    "pause": '<path d="M8 5v14M16 5v14"/>',
    "scissors": '<circle cx="6" cy="7" r="3"/><circle cx="6" cy="17" r="3"/><path d="M8.5 8.5L20 19M8.5 15.5L20 5"/>',
    "join": '<path d="M4 7h6v10H4M20 7h-6v10h6"/><path d="M10 12h4"/>',
    "skip": '<path d="M6 5l9 7-9 7z"/><path d="M18 5v14"/>',
    "chip2": '<rect x="5" y="5" width="14" height="14" rx="2"/><path d="M9 9h6v6H9z"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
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


# Global navigation as the S5 candidate has it: Exportación and Informes stay grey until S8 and S10.
NAV = [
    ("projects", "grid", "Proyectos", True),
    ("categories", "tag", "Categorías", True),
    ("models", "chip", "Modelos", True),
    ("exports", "export", "Exportación", False),
    ("settings", "sliders", "Ajustes", True),
]


def sidebar(active="projects"):
    items = ""
    for key, icon, label, built in NAV:
        cls = []
        if key == active:
            cls.append("on")
        if not built:
            cls.append("disabled")
        items += f'<a class="{" ".join(cls)}">{ic(icon)}{label}</a>'
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a class="disabled">{ic("report")}Informes</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def page(name, body, *, tip="", status="CrossVoice Clipper · Mandalorian", overlay="", active="projects"):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(active)}<main class="content" style="position:relative">{body}</main></div>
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


def case(n, title, where, stage):
    return (f'<div class="case"><div class="ccap">{n} · {title}<span>{where}</span></div>'
            f'<div class="stage">{stage}</div></div>')


def play(size=34):
    return f'<span class="pb" style="width:{size}px;height:{size}px">{ic("play", TEXT, 13, 1.5, TEXT)}</span>'


def okst(text):
    return f'<span class="state-ok">✓ {text}</span>'


def warnst(text):
    return f'<span class="state-warn">● {text}</span>'


# ================================================================= the waveform editor
def wave_edit(width, height, seed, *, total=4.9, ctx=(1.0, 3.9), sel=None, cuts=(), playhead=None,
              context=True, ruler=True, marks=None, joined=None, arrows=False):
    """A clip's waveform: grey context on both sides, the clip in blue between two draggable edges.

    total: seconds shown; ctx: where the original clip starts and ends; sel: the edges as dragged now
    (defaults to ctx); cuts: split marks; joined: (start, end) of a next clip drawn in blue too.
    """
    sel = sel or ctx
    rnd = random.Random(seed)
    step = 4
    n = int(width / step)
    mid = height / 2
    parts = []
    # words: bursts of energy inside the clip and around it
    for i in range(n):
        t = i / n * total
        burst = abs(math.sin(t * 5.1 + seed)) * (0.55 + 0.45 * abs(math.sin(t * 1.7 + seed * 0.3)))
        amp = max(1.2, mid * 0.86 * burst * (0.35 + rnd.random() * 0.65))
        inside = sel[0] <= t <= sel[1] or (joined and joined[0] <= t <= joined[1])
        gap = joined and sel[1] < t < joined[0]
        if gap:
            amp *= 0.25
        if not inside:
            amp *= 0.7
        color = ACCENT if inside else ("#4a5566" if context else "#1f2630")
        if not context and not inside:
            continue
        parts.append(f'<rect x="{i * step:.1f}" y="{mid - amp:.1f}" width="2.4" height="{2 * amp:.1f}" rx="1.1" fill="{color}"/>')
    x0, x1 = sel[0] / total * width, sel[1] / total * width
    shade = f'<rect x="{x0:.1f}" y="0" width="{x1 - x0:.1f}" height="{height}" fill="{ACCENT}" fill-opacity="0.08"/>'
    if joined:
        j0, j1 = joined[0] / total * width, joined[1] / total * width
        shade += f'<rect x="{j0:.1f}" y="0" width="{j1 - j0:.1f}" height="{height}" fill="{ACCENT}" fill-opacity="0.08"/>'
    orig = ""
    if sel != ctx:
        for t in ctx:
            x = t / total * width
            orig += f'<line x1="{x:.1f}" y1="0" x2="{x:.1f}" y2="{height}" stroke="{MUTED}" stroke-width="1" stroke-dasharray="3 4"/>'

    def edge(x):
        return (f'<rect x="{x - 3:.1f}" y="0" width="6" height="{height}" rx="3" fill="{ACCENT}"/>'
                f'<rect x="{x - 0.8:.1f}" y="{mid - 9:.1f}" width="1.6" height="18" rx="0.8" fill="#0A0A08"/>')

    edges = edge(x0) + edge(x1 if not joined else joined[1] / total * width)
    cut = ""
    for c in cuts:
        x = c / total * width
        cut += (f'<line x1="{x:.1f}" y1="0" x2="{x:.1f}" y2="{height}" stroke="{WARN}" stroke-width="2" stroke-dasharray="5 4"/>'
                f'<circle cx="{x:.1f}" cy="10" r="8" fill="{WARN}"/><text x="{x:.1f}" y="13.5" font-size="10" text-anchor="middle" fill="#0A0A08" font-family="Noto Sans" font-weight="700">✂</text>')
    ph = ""
    if playhead is not None:
        x = playhead / total * width
        ph = f'<line x1="{x:.1f}" y1="0" x2="{x:.1f}" y2="{height}" stroke="{TEXT}" stroke-width="1.5"/>'
    lab = ""
    if marks:
        for t, text in marks:
            x = t / total * width
            lab += f'<text x="{x:.1f}" y="{height - 6}" font-size="11" text-anchor="middle" fill="{SECONDARY}" font-family="Noto Sans">{text}</text>'
    svg = (f'<svg width="{width}" height="{height}" viewBox="0 0 {width} {height}">{shade}{"".join(parts)}{orig}{cut}{edges}{ph}{lab}</svg>')
    rul = ""
    if ruler:
        # Ticks in seconds from the clip's original start, aligned on 0.
        stp = 0.5 if total <= 5 else (1.0 if total <= 8 else 2.0)
        ticks = []
        rel = math.ceil(-ctx[0] / stp - 1e-9) * stp
        while rel <= total - ctx[0] + 1e-6:
            pos = (rel + ctx[0]) / total * 100
            label = "<b>0,0</b>" if abs(rel) < 1e-6 else f'{rel:+.1f}'.replace(".", ",")
            ticks.append(f'<span style="left:{pos:.2f}%">{label}</span>')
            rel += stp
        rul = f'<div class="ruler abs">{"".join(ticks)}</div>'
    box = f'<div class="wedit">{svg}{rul}</div>'
    if arrows:
        return (f'<div class="wrow"><span class="ctxb" title="Añadir 5 s antes">‹</span>{box}'
                f'<span class="ctxb" title="Añadir 5 s después">›</span></div>')
    return box


def transport(compact=False, undo=0, join=True, split=True):
    seg = '<div class="seg"><span>Clip</span><span class="on">Con contexto</span></div>'
    u = f'Deshacer ({undo})' if undo else 'Deshacer'
    ukind = "sm" if undo else "sm dis"
    jkind = "sm" if join else "sm dis"
    skind = "sm" if split else "sm dis"
    buttons = (btn("Escuchar", "sm primary", "play") + btn("", "sm", "stop")
               + btn("Dividir aquí", skind, "scissors") + btn("Unir con el siguiente", jkind, "join") + btn(u, ukind, "undo"))
    time = '<span class="time">0,8 / 2,9 s</span>'
    if compact:
        return (f'<div class="edbar">{seg}{time}</div>'
                f'<div class="edbar">{buttons}</div>')
    return f'<div class="edbar">{seg}{buttons}{time}</div>'


def fields(char="Greef Karga", cat="thanks", cat_warn=True, char_warn=False):
    return (f'<div class="edfields"><div><div class="label">Personaje</div><div class="field select{" warnb" if char_warn else ""}">{char}</div></div>'
            f'<div><div class="label">Categoría</div><div class="field select{" warnb" if cat_warn else ""}">{cat}</div></div></div>')


def decided(lines=None):
    lines = lines or [("check", OK, "Voz de Greef Karga"), ("alert", WARN, "Categoría no confirmada"),
                      ("check", OK, "Bordes limpios"), ("check", OK, "Ruido limpiado")]
    items = "".join(f'<span>{ic(i, c, 13)}{t}</span>' for i, c, t in lines)
    return f'<div><div class="label" style="margin-bottom:4px">CÓMO SE DECIDIÓ</div><div class="decided">{items}</div></div>'


def actions(kind="pending", wide=False):
    if kind == "published":
        main = btn("Guardar cambios", "sm primary", "check")
        rest = btn("Rechazar", "sm danger", "x")
    elif kind == "rejected":
        main = btn("Recuperar", "sm primary", "undo")
        rest = ""
    else:
        main = btn("Aprobar y siguiente", "sm primary", "check")
        rest = btn("Saltar", "sm ghost", "skip") + btn("Rechazar", "sm danger", "x")
    return f'<div class="edacts">{main}{rest}</div>'


def ed_head(title="The guild pays on delivery, my friend.", tr="El gremio paga a la entrega, amigo mío.",
            state=None, meta="S01E01 · 04:18–04:21 · 2,9 s · Clasificado por Qwen 3.5 4B", big=False):
    state = state if state is not None else (pill("● Pendiente", "warn") + ' <span class="small secondary">La categoría no está clara</span>')
    fs = 19 if big else 16
    trl = f'<div class="small secondary" style="margin-top:3px">{tr}</div>' if tr else ""
    return (f'<div><div class="row" style="gap:12px;align-items:flex-start">{play()}<div class="grow"><div style="font-weight:600;font-size:{fs}px">«{title}»</div>{trl}'
            f'<div class="small muted" style="margin-top:4px">{meta}</div></div></div>'
            f'<div style="margin-top:8px">{state}</div></div>')


# ================================================================= library data and shell
LIB = [
    ("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", "Mando", "follow", "S01E03 · 12:41", "2,4 s", "ok", "", True),
    ("I can bring you in warm, or I can bring you in cold.", "Puedo llevarte caliente o frío.", "Mando", "intimidate", "S01E01 · 08:02", "3,1 s", "ok", "", False),
    ("The guild pays on delivery, my friend.", "El gremio paga a la entrega, amigo mío.", "Greef Karga", "thanks", "S01E01 · 04:18", "2,9 s", "warn", "La categoría no está clara", False),
    ("Hah!", "", "Mando", "laugh", "S01E02 · 31:10", "0,9 s", "warn", "Sonido: falta saber de quién es", False),
    ("Get down!", "¡Al suelo!", "Cara Dune", "hold", "S01E04 · 19:55", "0,8 s", "ok", "", False),
    ("I'm a Mandalorian. Weapons are part of my religion.", "Soy mandaloriano. Las armas son parte de mi religión.", "Mando", "respect", "S01E02 · 15:37", "3,6 s", "ok", "", True),
    ("We need to move before nightfall.", "Tenemos que irnos antes del anochecer.", "Cara Dune", "retreat", "S01E04 · 21:07", "2,1 s", "warn", "Voz dudosa", False),
    ("Aaargh!", "", "Greef Karga", "scream", "S01E03 · 40:02", "1,3 s", "warn", "Sonido: grupo dudoso", False),
    ("Thank you.", "Gracias.", "Mando", "thanks", "S01E03 · 22:48", "0,7 s", "ok", "", False),
    ("I have spoken.", "He dicho.", "Mando", "no", "S01E01 · 37:20", "1,2 s", "ok", "", False),
]


def tabs_html(tabs_on="Biblioteca", library=171):
    tabs = [("Resumen", None), ("Fuentes", 2), ("Voces", 4), ("Extracción", None), ("Biblioteca", library),
            ("Ajustes del proyecto", None)]
    t = ""
    for label, count in tabs:
        cls = "on" if label == tabs_on else ""
        cnt = f' <span class="count">{count}</span>' if count is not None else ""
        t += f'<div class="tab {cls}">{label}{cnt}</div>'
    return f'<div class="tabs" style="margin:14px 0 14px">{t}</div>'


def banner(actions_html=None):
    actions_html = actions_html if actions_html is not None else ('<span class="btn icon">' + ic("dots") + '</span>')
    state = pill("2 fuentes") + " " + pill("✓ Extracción terminada", "ok")
    return f"""<div class="back" style="margin-bottom:10px">← Proyectos</div>
<div class="panel hero" style="padding:12px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue" style="width:72px;height:72px;font-size:26px">MA</div><div><h2 style="font-size:24px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 7px">Creado hoy · Biblioteca\\Mandalorian · Game communication · 1,6 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{actions_html}</div></div></div>
{tabs_html()}"""


def state_cell(state, reason, reviewed=False):
    rev = '<span class="rev">· revisado</span>' if reviewed else ""
    if state == "ok":
        return f'<span class="state-ok">✓ Publicado</span>{rev}'
    if state == "rej":
        return f'<span class="state-rej">✕ Rechazado</span>'
    return f'<span class="state-warn">● Pendiente</span><div class="small secondary" style="margin-top:2px">{reason}</div>'


def lib_filters(search_w=230, short=False, two_rows=False):
    seg = ('<div class="seg"><span>Todos 171</span><span>Publicados 128</span><span class="on">Pendientes 43</span><span>Rechazados 3</span></div>'
           if not short else
           '<div class="seg"><span>Todos</span><span>Publicados</span><span class="on">Pendientes 43</span><span>Rechazados</span></div>')
    sel = "min-height:34px;padding:5px 10px"
    search = f'<div class="search" style="width:{search_w}px">{ic("search", MUTED, 14)}Buscar en el texto o la traducción</div>'
    selects = (f'<div class="field select" style="{sel};width:150px">Personajes</div>'
               f'<div class="field select" style="{sel};width:150px">Categorías</div>'
               f'<div class="field select" style="{sel};width:150px">Frases y sonidos</div>')
    if two_rows:
        return (f'<div style="display:flex;flex-direction:column;gap:8px"><div class="row" style="gap:8px">{seg}</div>'
                f'<div class="row" style="gap:8px">{search.replace(f"width:{search_w}px", "flex:1")}{selects}</div></div>')
    return f'<div class="row" style="gap:8px;flex-wrap:nowrap">{seg}{search}{selects}</div>'



def pending_rows():
    # The Pendientes filter, ordered as the source: the chosen clip third.
    rows = [LIB[2], LIB[3], LIB[6], LIB[7],
            ("So be it.", "Que así sea.", "Mando", "yes", "S01E02 · 18:30", "0,9 s", "warn", "La categoría no está clara", False),
            ("Mm.", "", "Mando", "effort", "S01E02 · 19:02", "0,4 s", "warn", "Sonido: falta saber de quién es", False),
            ("Where's the kid?", "¿Dónde está el crío?", "Greef Karga", "help", "S01E03 · 05:44", "1,1 s", "warn", "Voz dudosa", False)]
    return rows


def table(rows, on=0, cols=("play", "clip", "char", "cat", "state"), height=None):
    head = {"play": "<th></th>", "clip": "<th>Clip</th>", "char": "<th>Personaje</th>", "cat": "<th>Categoría</th>",
            "src": "<th>Fuente</th>", "dur": "<th>Duración</th>", "state": "<th>Estado</th>"}
    out = "<tr>" + "".join(head[c] for c in cols) + "</tr>"
    for i, (text, tr, char, cat, src, dur, state, reason, reviewed) in enumerate(rows):
        trl = f'<div class="small secondary">{tr}</div>' if tr else '<div class="small muted">Sin palabras</div>'
        cells = {"play": f'<td style="width:44px">{play(30)}</td>',
                 "clip": f'<td><div style="font-weight:600">«{text}»</div>{trl}</td>',
                 "char": f'<td>{char}</td>', "cat": f'<td><span class="catchip">{cat}</span></td>',
                 "src": f'<td class="small secondary">{src}</td>', "dur": f'<td class="tnum">{dur}</td>',
                 "state": f'<td>{state_cell(state, reason, reviewed)}</td>'}
        cls = ' class="on"' if i == on else ""
        out += f'<tr{cls}>' + "".join(cells[c] for c in cols) + "</tr>"
    return f'<table class="compact">{out}</table>'


# ================================================================= 71 A · the detail becomes the editor
def editor_a():
    body = banner()
    left = (f'<div class="panel" style="padding:12px 14px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
            f'{lib_filters(two_rows=True)}{table(pending_rows(), 0, ("play", "clip", "char", "cat", "state"))}</div>')
    right = (f'<div class="panel" style="padding:16px 18px;display:flex;flex-direction:column;gap:12px;min-height:0">'
             f'{ed_head()}{wave_edit(500, 104, 11, total=12.9, ctx=(5.0, 7.9), arrows=True)}{transport(compact=True)}{fields()}{decided()}'
             f'<div style="margin-top:auto">{actions()}</div></div>')
    body += f'<div style="display:grid;grid-template-columns:1fr 600px;gap:16px;height:566px">{left}{right}</div>'
    page("71-biblioteca-editor-A-panel", body,
         tip="Arrastra los bordes azules para recortar. Con contexto puedes alargar el clip hasta 10 s.")


# ================================================================= 71 B · the editor below, full width
def editor_b():
    body = banner()
    rows = pending_rows()[:4]
    top = (f'<div class="panel" style="padding:10px 14px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:8px">'
           f'{lib_filters(search_w=300)}{table(rows[:3], 0, ("play", "clip", "char", "cat", "src", "dur", "state"))}</div>')
    wave = wave_edit(840, 84, 11, total=12.9, ctx=(5.0, 7.9), arrows=True)
    left = f'<div style="display:flex;flex-direction:column;gap:10px;min-width:0">{wave}{transport()}</div>'
    right = (f'<div style="display:flex;flex-direction:column;gap:10px;min-width:0">{fields()}{decided()}'
             f'<div style="margin-top:auto">{actions()}</div></div>')
    head = (f'<div class="row" style="gap:12px">{play()}<div class="grow"><div class="row" style="gap:10px"><span style="font-weight:600;font-size:16px">«The guild pays on delivery, my friend.»</span>'
            f'{pill("● Pendiente", "warn")}<span class="small secondary">La categoría no está clara</span></div>'
            f'<div class="small secondary" style="margin-top:2px">El gremio paga a la entrega, amigo mío. <span class="muted">· S01E01 · 04:18–04:21 · 2,9 s · Clasificado por Qwen 3.5 4B</span></div></div></div>')
    bottom = (f'<div class="panel" style="padding:14px 18px;display:grid;grid-template-columns:1fr 420px;gap:22px;min-height:0">'
              f'<div style="display:flex;flex-direction:column;gap:10px;min-width:0">{head}{left}</div>{right}</div>')
    body += f'<div style="display:grid;grid-template-rows:236px 1fr;gap:12px;height:566px">{top}{bottom}</div>'
    page("71-biblioteca-editor-B-abajo", body,
         tip="La tabla sigue arriba: elige otro clip y el editor de abajo lo abre.")


# ================================================================= 71 C · list and large editor, like the prototype
def editor_c():
    body = banner()
    items = ""
    for i, (text, tr, char, cat, src, dur, state, reason, reviewed) in enumerate(pending_rows()):
        on = " on" if i == 0 else ""
        trl = f'<div class="tr">{tr}</div>' if tr else ""
        items += (f'<div class="lclip{on}"><div class="spread"><div class="q">«{text}»</div><span class="small secondary tnum">{dur}</span></div>{trl}'
                  f'<div class="m"><span>{char}</span><span class="catchip">{cat}</span><span class="state-warn">{reason}</span></div></div>')
    left = (f'<div class="panel" style="padding:10px 10px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:2px">'
            f'<div class="spread" style="margin:2px 4px 8px"><h3>Pendientes · 43</h3><span class="small secondary">en orden de la fuente</span></div>{items}</div>')
    frag = (f'<div><div class="label">FRAGMENTOS DE ESTE CLIP</div><div class="frag"><span class="n">1</span>'
            f'<div><div style="font-weight:600;font-size:13px">«The guild pays on delivery, my friend.»</div><div class="small secondary">2,9 s</div></div>'
            f'<div class="field select">Greef Karga</div><div class="field select warnb">thanks</div></div></div>')
    right = (f'<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:12px;min-height:0">'
             f'{ed_head(big=True)}{wave_edit(860, 128, 11, total=12.9, ctx=(5.0, 7.9), arrows=True)}{transport()}{frag}{decided()}'
             f'<div style="margin-top:auto">{actions()}</div></div>')
    filt = f'<div style="margin-bottom:12px">{lib_filters(search_w=300)}</div>'
    body += f'{filt}<div style="display:grid;grid-template-columns:400px 1fr;gap:16px;height:520px">{left}{right}</div>'
    page("71-biblioteca-editor-C-lista", body,
         tip="Cada clip es una tarjeta; el editor grande se queda a la derecha mientras recorres la lista.")


# ================================================================= 72 split, join and trim with context
def split_join_sheet():
    trim = (f'<div class="small secondary" style="margin-bottom:2px">«Con contexto» abre 5 s antes y después. Los bordes salieron de su sitio original (líneas grises): el clip empieza 1,2 s antes y termina 0,7 s después.</div>'
            f'{wave_edit(640, 96, 11, total=12.9, ctx=(5.0, 7.9), sel=(3.8, 8.6), playhead=6.0, arrows=True)}'
            f'<div class="edbar"><span class="small">Clip: <b style="font-weight:600">4,8 s</b> <span class="muted">(antes 2,9 s)</span></span>'
            f'<span class="time">‹ › añaden 5 s más, hasta 30 s por lado · el clip, máximo 10 s</span></div>')
    frags = ""
    for n, text, dur, char, cat, warn in ((1, "Hold the line!", "0,9 s", "Cara Dune", "hold", False),
                                          (2, "Hold it!", "0,6 s", "Cara Dune", "hold", False),
                                          (3, "Mando, cover the door.", "1,3 s", "Cara Dune", "Elige una categoría", True)):
        frags += (f'<div class="frag"><span class="n">{n}</span><div><div style="font-weight:600;font-size:13px">«{text}»</div><div class="small secondary">{dur}</div></div>'
                  f'<div class="field select">{char}</div><div class="field select{" warnb" if warn else ""}">{cat}</div></div>')
    split = (f'{wave_edit(680, 96, 5, total=4.8, ctx=(0.5, 4.3), cuts=(1.55, 2.3), marks=((1.0, "1"), (1.92, "2"), (3.3, "3")))}'
             f'<div style="display:flex;flex-direction:column;gap:6px">{frags}</div>'
             f'<div class="edbar">{btn("Guardar los 3 fragmentos", "sm primary", "check")}{btn("Quitar los cortes", "sm", "undo")}'
             f'<span class="time">Cada fragmento lleva sus palabras; la traducción se rehace</span></div>')
    join = (f'{wave_edit(680, 96, 7, total=5.4, ctx=(0.4, 2.2), joined=(2.75, 4.9), marks=((1.3, "este clip"), (3.8, "el siguiente")))}'
            f'<div class="small secondary">«Stay close.» y, 0,6 s después, «Keep your head down.» · los dos de Mando · S01E03</div>'
            f'<div class="edbar">{btn("Unir", "sm primary", "join")}{btn("Cancelar", "sm")}'
            f'<span class="time">Resultado: 4,5 s · Mando · follow</span></div>')
    nojoin = (f'<div class="edbar">{btn("Unir con el siguiente", "sm dis", "join")}</div>'
              f'<div class="small secondary" style="line-height:1.5">No se puede unir cuando el siguiente clip de la misma fuente empieza más de 1,5 s después, '
              f'es de otro personaje o el resultado pasaría de 10 s. Al pasar el ratón se dice cuál de las tres.</div>'
              f'<div class="panel raised tight small" style="color:var(--secondary)">{ic("info", SECONDARY, 14)} El siguiente clip empieza 4,2 s después.</div>')
    body = (f'<div class="eyebrow">72 · EDITOR · COMÚN A A, B Y C</div><h1>Recortar, dividir y unir</h1>'
            f'<div class="lead">El audio sale siempre de la copia del proyecto (D76), no del clip ya cortado: por eso se puede alargar un clip, '
            f'y al guardar se corta otra vez con sus fundidos. Un clip limpiado de ruido se vuelve a limpiar.</div>'
            f'<div class="cases" style="grid-template-columns:1fr 1fr">'
            f'{case(1, "Recortar con contexto", "arrastrar los bordes", trim)}'
            f'{case(2, "Dividir en fragmentos", "cada uno con su personaje y categoría", split)}'
            f'{case(3, "Unir con el siguiente", "misma fuente y personaje", join)}'
            f'{case(4, "Cuando no se puede unir", "botón desactivado con su motivo", nojoin)}</div>')
    sheet("72-recortar-dividir-unir-comun", body)


# ================================================================= 73 sheet of the editor's states
def editor_sheet():
    sound = (ed_head("Hah!", "", pill("● Pendiente", "warn") + ' <span class="small secondary">Sonido: falta saber de quién es</span>',
                     "S01E02 · 31:10 · 0,9 s · Detectado por el modelo de sonidos")
             + fields("Elige de quién es", "laugh", cat_warn=False, char_warn=True)
             + f'<div class="edacts">{btn("Aprobar y siguiente", "sm dis", "check")}<span class="small state-warn">Elige el personaje para aprobarlo</span></div>')
    rejected = (f'<table class="compact"><tr class="rej"><td style="width:40px">{play(28)}</td><td><div style="font-weight:600">«Where\'s the kid?»</div><div class="small">¿Dónde está el crío?</div></td>'
                f'<td>Greef Karga</td><td>{state_cell("rej", "")}</td></tr></table>'
                f'<div class="edacts">{btn("Recuperar", "sm primary", "undo")}<span class="small secondary">Vuelve a Pendientes. Un clip rechazado no se exporta ni vuelve al extraer otra vez.</span></div>')
    undo = (f'<div class="toast" style="position:static;transform:none">{ic("check", OK, 16)}Clip recortado: 2,9 s → 2,4 s{btn("Deshacer", "compact", "undo")}</div>'
            f'<div class="edbar">{btn("Deshacer (3)", "sm", "undo")}<span class="small secondary">Cada cambio guardado se puede deshacer, también otro día.</span></div>')
    failed = (f'<div class="inline-err">{ic("alert", ERR, 16)}<div><b style="font-weight:600">No se pudo guardar el recorte.</b> El disco está lleno. Tus cambios siguen aquí.'
              f'<div class="row" style="margin-top:8px">{btn("Reintentar", "compact")}{btn("Descartar los cambios", "compact")}</div></div></div>'
              f'<div class="small secondary">Puedes elegir otro clip o salir: Clipper pregunta si descartas los cambios, nunca te deja atrapado.</div>')
    oldmodel = (f'<div class="banner info">{ic("refresh", ACCENT, 16)}<div><b>12 pendientes se clasificaron con Qwen 3.5 4B.</b> '
                f'El modelo activo es Qwen3.6-35B-A3B.</div>{btn("Reclasificar", "compact")}</div>'
                f'<div class="small secondary">El clip lo dice en su detalle: «Clasificado con Qwen 3.5 4B · modelo anterior» (D22).</div>')
    redefined = (f'<div class="banner warn">{ic("tag", WARN, 16)}<div><b>Cambiaste la categoría «thanks».</b> '
                 f'6 pendientes se clasificaron con su texto anterior.</div>{btn("Reclasificar", "compact")}</div>'
                 f'<div class="small secondary">Los publicados y los que revisaste no cambian.</div>')
    published = (ed_head("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.",
                         okst("Publicado") + '<span class="rev">· revisado por ti</span>', "S01E03 · 12:41 · 2,4 s · Clasificado por Qwen 3.5 4B")
                 + actions("published")
                 + '<div class="small secondary">Editar un publicado no lo saca de la Biblioteca. Lo que revisas no lo cambia ninguna extracción.</div>')
    search = (f'<div class="search on" style="width:100%">{ic("search", TEXT, 14)}«guild»</div>'
              f'<div class="small secondary">2 clips en Pendientes · 5 en Todos</div>'
              f'<div class="panel raised tight small secondary">Sin resultados en Rechazados. {btn("Buscar en todos", "compact")}</div>')
    cleaned = (wave_edit(420, 64, 3, ruler=False)
               + f'<div class="edbar"><span class="small">{ic("volume", ACCENT, 14)} Limpiado de ruido</span>{btn("Escuchar sin limpiar", "sm")}</div>'
               + '<div class="small secondary">Al guardar un recorte, el clip se limpia otra vez en la tarjeta gráfica (unos segundos).</div>')
    cases = [
        case(1, "Aprobar un sonido sin personaje", "D102", sound),
        case(2, "Rechazados", "D108", rejected),
        case(3, "Deshacer", "copias de cada cambio", undo),
        case(4, "No se pudo guardar", "error en la acción", failed),
        case(5, "Clasificados con otro modelo", "D22", oldmodel),
        case(6, "Una categoría cambió", "D70, D83", redefined),
        case(7, "Editar un clip publicado", "revisado por ti", published),
        case(8, "Buscar", "texto y traducción", search),
        case(9, "Un clip limpiado de ruido", "D99, D103", cleaned),
    ]
    body = (f'<div class="eyebrow">73 · EDITOR · ESTADOS COMUNES A A, B Y C</div><h1>Lo que puede pasar al revisar</h1>'
            f'<div class="lead">Se dibujan con el estilo de A. Todo clip se abre en el mismo editor: pendiente, publicado o rechazado (D106).</div>'
            f'<div class="cases" style="grid-template-columns:repeat(3,minmax(0,1fr))">{"".join(cases)}</div>')
    sheet("73-editor-hoja-estados", body)


# ================================================================= 74 extract a whole Library again, reclassify
def again_sheet():
    menu = (f'<div class="row" style="justify-content:flex-end">{btn("", "icon", "dots")}</div>'
            f'<div class="menu" style="position:static;width:auto">'
            f'<div class="mi">{ic("refresh")}Reclasificar los pendientes…</div>'
            f'<div class="mi hover">{ic("refresh")}Volver a extraer toda la Biblioteca…</div>'
            f'<div class="sep"></div><div class="mi">{ic("folder")}Abrir la carpeta de los clips</div></div>'
            f'<div class="small secondary">En el menú «⋯» del proyecto mientras estás en la Biblioteca. «Volver a extraer» de una sola fuente sigue en Extracción.</div>')
    keep = (f'<div class="choice on"><span class="rd"></span><div><div style="font-weight:600">Conservar lo que revisaste</div>'
            f'<div class="small secondary" style="margin-top:3px;line-height:1.45">Se quedan 33 clips: 30 aprobados o editados y 3 rechazados. Se rehacen los 141 automáticos (98 publicados solos y 43 pendientes).</div></div></div>')
    wipe = (f'<div class="choice danger"><span class="rd"></span><div><div style="font-weight:600">Borrar todo</div>'
            f'<div class="small secondary" style="margin-top:3px;line-height:1.45">Se borran los 174 clips con su audio, también los 33 que revisaste. No se puede deshacer.</div></div></div>')
    dialog = (f'<div class="panel raised" style="padding:18px 20px;display:flex;flex-direction:column;gap:10px">'
              f'<div style="font-weight:600;font-size:17px">¿Volver a extraer toda la Biblioteca de Mandalorian?</div>'
              f'<div class="small secondary">Se extraen otra vez las 9 fuentes con el modelo activo, Qwen3.6-35B-A3B. Unos 26 min.</div>'
              f'{keep}{wipe}<div class="row" style="justify-content:flex-end;margin-top:4px">{btn("Cancelar")}{btn("Volver a extraer", "primary", "refresh")}</div></div>')
    reclass = (f'<div class="panel raised" style="padding:18px 20px;display:flex;flex-direction:column;gap:10px">'
               f'<div style="font-weight:600;font-size:17px">¿Reclasificar 12 pendientes?</div>'
               f'<div class="small secondary" style="line-height:1.5">Se clasificaron con Qwen 3.5 4B. Se vuelven a clasificar con Qwen3.6-35B-A3B, con sus mismos bordes y personaje. '
               f'Los que se confirmen se publican solos; los demás siguen pendientes con su nuevo motivo. Los que revisaste no se tocan.</div>'
               f'<div class="row" style="justify-content:flex-end">{btn("Cancelar")}{btn("Reclasificar", "primary", "refresh")}</div></div>')
    card = (f'<div class="card" style="align-items:center"><div class="cover c-blue md">MA</div><div class="grow"><div style="font-weight:600;font-size:16px">Mandalorian</div>'
            f'<div class="small secondary" style="margin-top:3px">2 fuentes · 4 voces · 171 clips · <span class="state-warn">43 pendientes</span></div></div></div>'
            f'<div class="small secondary" style="margin-top:6px">La tarjeta del proyecto cuenta también las voces.</div>')
    follow = (f'<div class="small secondary" style="line-height:1.5">En Extracción, la lista se desplaza sola para que la fuente en curso y su recuadro «Modelo local» '
              f'sigan a la vista. Si mueves la lista tú, deja de seguirla hasta que vuelvas a la fuente en curso.</div>'
              f'{ep_row_small()}')
    body = (f'<div class="eyebrow">74 · BIBLIOTECA · COMÚN A A, B Y C</div><h1>Volver a extraer, reclasificar y otros cambios</h1>'
            f'<div class="lead">La confirmación ofrece cada vez conservar lo que revisaste o borrarlo todo (D109). Reclasificar solo toca pendientes automáticos (D22).</div>'
            f'<div class="cases" style="grid-template-columns:330px 1fr 1fr">'
            f'<div style="display:flex;flex-direction:column;gap:16px">{case(1, "Dónde está", "menú del proyecto", menu)}</div>'
            f'<div style="display:flex;flex-direction:column;gap:16px">{case(2, "Volver a extraer toda la Biblioteca", "D109", dialog)}</div>'
            f'<div style="display:flex;flex-direction:column;gap:16px">{case(3, "Reclasificar pendientes", "D22", reclass)}'
            f'{case(4, "Voces en la tarjeta del proyecto", "Proyectos", card)}{case(5, "La lista de Extracción sigue la fila activa", "nota de s5.1", follow)}</div></div>')
    sheet("74-volver-a-extraer-comun", body)


def ep_row_small():
    stages = "".join(f'<div class="st {c}"><div class="ln">{f}</div><span>{m} {s}</span></div>'
                     for s, c, m, f in (("Preparar", "done", "✓", ""), ("Clasificar", "cur", "●", '<i style="width:48%"></i>'),
                                        ("Limpiar ruido", "", "○", ""), ("Publicar", "", "○", "")))
    return (f'<div class="panel raised tight eprow sm"><span style="font-weight:600">S01E07</span><div class="stg">{stages}</div>'
            f'<span class="small secondary" style="text-align:right">Clasificando · 48 %</span></div>')


for build in (editor_a, editor_b, editor_c, split_join_sheet, editor_sheet, again_sheet):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
