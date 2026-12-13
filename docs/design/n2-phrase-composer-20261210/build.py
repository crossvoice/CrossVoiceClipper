"""Generate the N2 («Phrase composer») mockups as HTML; render.ps1 makes the PNGs.

Screens: where the composer lives and how a typed line becomes pieces (151, three alternatives), how the pieces of a montage
are shown and adjusted (152, two), how a composed clip is kept apart from real lines (153, two) and the local model's proposals
of phase 2 (154, two). A second round (155-157) draws composition during extraction, and a third (158-161) the details the
chosen screens leave out: the line editor, approving a line without a category, the first-use notice and the settings. A fourth
(162) drags a piece's edges on a waveform instead of the buttons of `n2.8`. The shell helpers are copied from the S7 and N1 generators; pages share clipper.css and the approved
s0.css to s10.css. Interface copy is Spanish (my language); the project, the lines, the episodes, times and counts are
illustrative, the words are Mando's lines in the S1 fixtures.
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
VERSION = "1.0.1"
ACCENT = "#58A6FF"
TEAL = "#4FD1C5"
VIOLET = "#B9A8FF"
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
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "stop": '<rect x="6" y="6" width="12" height="12" rx="1.5"/>',
    "undo": '<path d="M9 14L4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-3"/>',
    "scissors": '<circle cx="6" cy="7" r="3"/><circle cx="6" cy="17" r="3"/><path d="M8.5 8.5L20 18M8.5 15.5L20 6"/>',
    "join": '<path d="M4 7h6v10H4M20 7h-6v10h6"/><path d="M10 12h4"/>',
    "sparkle": '<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/><path d="M19 16l.8 2.2L22 19l-2.2.8L19 22l-.8-2.2L16 19l2.2-.8z"/>',
    "puzzle": '<path d="M10 4a2 2 0 1 1 4 0v2h4v4h-2a2 2 0 1 0 0 4h2v4h-4v-2a2 2 0 1 0-4 0v2H6v-4h2a2 2 0 1 0 0-4H6V6h4z"/>',
    "save": '<path d="M5 4h11l3 3v13H5z"/><path d="M8 4v5h7V4M8 20v-6h8v6"/>',
    "chev": '<path d="M9 6l6 6-6 6"/>',
    "chevl": '<path d="M15 6l-6 6 6 6"/>',
    "film": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 5v14M17 5v14M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "shuffle": '<path d="M4 7h3l10 10h3M4 17h3l3-3M14 10l3-3h3"/><path d="M18 5l2 2-2 2M18 15l2 2-2 2"/>',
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


def sidebar(active="projects"):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in NAV)
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a>{ic("alert")}Incidencias</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


EXTRA_CSS = f"""<style>
.w {{ display:inline-block; padding:1px 3px; margin:0 1px; border-bottom:3px solid; border-radius:2px; }}
.w.a {{ border-color:{ACCENT}; }} .w.b {{ border-color:{TEAL}; }}
.w.miss {{ color:{ERR}; border-bottom:2px dashed {ERR}; }}
.lineinput {{ font-size:20px; line-height:1.6; padding:6px 16px; border:1px solid var(--secondary); border-radius:8px; background:var(--surface); }}
.comp {{ display:inline-flex; align-items:center; gap:5px; font-size:12px; padding:1px 8px; border-radius:10px; border:1px solid #5b4fa0; color:{VIOLET}; white-space:nowrap; }}
.piece {{ display:grid; grid-template-columns:22px 1fr auto; gap:10px; align-items:center; padding:5px 10px; border:1px solid var(--border); border-radius:7px; background:var(--raised); }}
.piece .n {{ width:22px; height:22px; border-radius:50%; font-size:11px; display:inline-flex; align-items:center; justify-content:center; color:#0A0A08; font-weight:700; }}
.vocab span {{ display:inline-block; margin:0 6px 6px 0; padding:2px 8px; border:1px solid var(--border); border-radius:6px; font-size:13px; }}
.vocab span i {{ font-style:normal; color:{MUTED}; font-size:11px; margin-left:4px; }}
.take {{ display:inline-flex; align-items:center; gap:6px; font-size:12px; color:{SECONDARY}; }}
.take b {{ color:{TEXT}; font-weight:600; }}
.nudge {{ display:inline-flex; border:1px solid var(--border); border-radius:6px; overflow:hidden; font-size:12px; }}
.nudge span {{ padding:3px 8px; color:{SECONDARY}; }} .nudge span + span {{ border-left:1px solid var(--border); }}
.proposal {{ padding:12px 14px; border:1px solid var(--border); border-radius:8px; background:var(--raised); display:flex; flex-direction:column; gap:8px; }}
.proposal.on {{ border-color:{ACCENT}; background:var(--selected-soft); }}
.ghost {{ color:{MUTED}; }}
.modal .pb {{ border-radius:50%; border:1px solid var(--border); display:inline-flex; align-items:center; justify-content:center; background:var(--surface); flex:none; }}
</style>"""


def page(name, body, *, tip, status="CrossVoice Clipper · Mandalorian", overlay="", active="projects"):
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


def play(size=30):
    return f'<span class="pb" style="width:{size}px;height:{size}px">{ic("play", TEXT, 13, 1.5, TEXT)}</span>'


def comp(text="Compuesta"):
    return f'<span class="comp">{ic("puzzle", VIOLET, 12)}{text}</span>'


# ================================================================= the project shell
def tabs_html(on="Biblioteca", composer=False, library=171):
    tabs = [("Resumen", None), ("Fuentes", 2), ("Voces", 4), ("Extracción", None), ("Biblioteca", library)]
    if composer:
        tabs.append(("Compositor", 3))
    tabs += [("Exportación", None), ("Ajustes del proyecto", None)]
    t = ""
    for label, count in tabs:
        cnt = f' <span class="count">{count}</span>' if count is not None else ""
        t += f'<div class="tab {"on" if label == on else ""}">{label}{cnt}</div>'
    return f'<div class="tabs" style="margin:10px 0 12px">{t}</div>'


def banner(on="Biblioteca", composer=False, library=171):
    state = pill("2 fuentes") + " " + pill("✓ Extracción terminada", "ok")
    return f"""<div class="back" style="margin-bottom:8px">← Proyectos</div>
<div class="panel hero" style="padding:10px 18px"><div class="spread"><div class="row" style="gap:16px">
<div class="cover c-blue" style="width:58px;height:58px;font-size:22px">MA</div><div><h2 style="font-size:22px">Mandalorian</h2>
<div class="small secondary" style="margin:2px 0 5px">Creado el 19 nov · Biblioteca\\Mandalorian · Game communication · 1,6 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row"><span class="btn icon">{ic("dots")}</span></div></div></div>
{tabs_html(on, composer, library)}"""


# ================================================================= the line and its pieces
# The typed line, cut into the longest runs of words Mando said in approved clips.
PIECES = [
    ("Don't worry", "S01E05 · 12:41", "«Don't worry about it.»", 0.62, 4),
    ("I can pay handsomely", "S01E03 · 22:07", "«…and I can pay handsomely.»", 1.18, 1),
    ("for", "S01E04 · 31:55", "«…I'll come back for you.»", 0.21, 9),
    ("the little one", "S01E08 · 08:13", "«I need someone to protect the little one.»", 0.74, 2),
]


def line_words(missing=None):
    out = ""
    for i, (words, *_rest) in enumerate(PIECES):
        cls = "a" if i % 2 == 0 else "b"
        if missing and words == "the little one":
            out += '<span class="w a">the</span> <span class="w miss">cookies</span>'
            continue
        out += f'<span class="w {cls}">{words}</span>' + ("," if i == 0 else "") + " "
    return out.rstrip() + "."


def montage_svg(width, height, seed=3, highlight=None, joins=True, labels=True, missing=False, pieces=None):
    pcs = pieces or PIECES
    """The montage as one waveform: each piece in its own color, the joins marked."""
    total = sum(p[3] for p in pcs) + 0.06 * (len(pcs) - 1)
    rnd = random.Random(seed)
    step = 4
    mid = height / 2 - (8 if labels else 0)
    parts, t, marks, lab = [], 0.0, [], ""
    bounds = []
    for k, piece in enumerate(pcs):
        bounds.append((t, t + piece[3]))
        t += piece[3] + 0.06
    for i in range(int(width / step)):
        x = i * step
        tt = x / width * total
        k = next((j for j, (a, b) in enumerate(bounds) if a <= tt <= b), None)
        if k is None or (missing and k == len(pcs) - 1):
            continue
        a, b = bounds[k]
        env = math.sin(math.pi * (tt - a) / (b - a)) ** 0.5
        amp = max(1.2, mid * 0.85 * env * (0.35 + rnd.random() * 0.65) * (0.6 + 0.4 * abs(math.sin(tt * 9 + k))))
        color = ACCENT if k % 2 == 0 else TEAL
        op = "0.35" if highlight is not None and k != highlight else "1"
        parts.append(f'<rect x="{x}" y="{mid - amp:.1f}" width="2.4" height="{2 * amp:.1f}" rx="1.1" fill="{color}" fill-opacity="{op}"/>')
    for k, (a, b) in enumerate(bounds):
        xa, xb = a / total * width, b / total * width
        if highlight == k:
            parts.insert(0, f'<rect x="{xa:.1f}" y="0" width="{xb - xa:.1f}" height="{2 * mid}" fill="{ACCENT}" fill-opacity="0.10" rx="4"/>')
            parts.append(f'<rect x="{xa - 3:.1f}" y="0" width="6" height="{2 * mid}" rx="3" fill="{ACCENT}"/>'
                         f'<rect x="{xb - 3:.1f}" y="0" width="6" height="{2 * mid}" rx="3" fill="{ACCENT}"/>')
        if joins and k:
            x = (a - 0.03) / total * width
            marks.append(f'<line x1="{x:.1f}" y1="0" x2="{x:.1f}" y2="{2 * mid}" stroke="{MUTED}" stroke-width="1" stroke-dasharray="3 4"/>')
        if missing and k == len(pcs) - 1:
            parts.append(f'<rect x="{xa:.1f}" y="4" width="{xb - xa:.1f}" height="{2 * mid - 8}" rx="6" fill="{ERR}" fill-opacity="0.06" '
                         f'stroke="{ERR}" stroke-width="1.5" stroke-dasharray="6 5"/>'
                         f'<text x="{(xa + xb) / 2:.1f}" y="{mid + 5}" font-size="13" text-anchor="middle" fill="{ERR}" font-family="Noto Sans">falta «cookies»</text>')
            lab += (f'<text x="{(xa + xb) / 2:.1f}" y="{height - 4}" font-size="12" text-anchor="middle" fill="{ERR}" '
                    f'font-family="Noto Sans">the cookies</text>')
            continue
        if labels:
            lab += (f'<text x="{(xa + xb) / 2:.1f}" y="{height - 4}" font-size="12" text-anchor="middle" fill="{SECONDARY}" '
                    f'font-family="Noto Sans">{pcs[k][0]}</text>')
    return f'<svg width="{width}" height="{height}" viewBox="0 0 {width} {height}">{"".join(parts)}{"".join(marks)}{lab}</svg>'


def montage_box(width=900, height=110, highlight=None, missing=False):
    return f'<div class="wedit" style="padding:10px 12px 6px">{montage_svg(width, height, highlight=highlight, missing=missing)}</div>'


def piece_rows(missing=False):
    out = ""
    for i, (words, src, line, secs, takes) in enumerate(PIECES):
        if missing and i == len(PIECES) - 1:
            out += (f'<div class="piece" style="border-color:#6b3434;border-style:dashed"><span class="n" style="background:{ERR}">!</span>'
                    f'<div><div style="font-weight:600;color:{ERR}">«the cookies»</div><div class="small secondary">«the» está en 24 clips; '
                    f'«cookies» en ninguno. Parecidas que sí dijo: «kid», «crew», «contract».</div></div><span></span></div>')
            continue
        color = ACCENT if i % 2 == 0 else TEAL
        take = f'<span class="take">{ic("chevl", SECONDARY, 13)}toma <b>1</b> de {takes}{ic("chev", SECONDARY, 13)}</span>' if takes > 1 else '<span class="take">una sola toma</span>'
        out += (f'<div class="piece"><span class="n" style="background:{color}">{i + 1}</span>'
                f'<div><div style="font-weight:600">«{words}»</div><div class="small secondary">{src} · de {line}</div></div>'
                f'<div class="row" style="gap:12px">{take}{play(28)}</div></div>')
    return out


def vocab_panel(width=330):
    words = [("about", 3), ("accept", 1), ("armor", 2), ("ask", 1), ("back", 4), ("body", 1), ("buy", 1), ("can", 6), ("come", 5),
             ("contract", 1), ("crew", 1), ("dead", 1), ("don't", 7), ("down", 3), ("droid", 2), ("for", 9), ("force", 1),
             ("handsomely", 1), ("honor", 2), ("hunter", 2), ("I", 31), ("kill", 2), ("kind", 2), ("little", 3), ("luck", 1),
             ("mind", 1), ("moving", 1), ("need", 3), ("one", 4), ("pay", 2), ("pick", 1), ("protect", 1), ("rat", 1),
             ("stay", 2), ("take", 2), ("the", 24), ("way", 3), ("worry", 2), ("you", 19)]
    chips = "".join(f'<span>{w}<i>{n}</i></span>' for w, n in words)
    return f"""<div class="panel" style="width:{width}px;display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div><h3>Palabras de Mando</h3><div class="small secondary" style="margin-top:2px">412 palabras distintas · 118 clips aprobados</div></div>
<div class="search">{ic("search", MUTED, 14)}Buscar una palabra o una frase</div>
<div class="small secondary">Solo de clips aprobados de Mando. El número es cuántas veces la dijo.</div>
<div class="vocab" style="overflow:hidden">{chips}</div></div>"""


def line_panel(missing=False, compact=False):
    status = (f'<div class="row small" style="gap:8px;color:{ERR}">{ic("alert", ERR, 14)}Mando nunca dijo «cookies». Prueba otra palabra '
              f'o búscala en sus palabras.</div>' if missing else
              f'<div class="row small" style="gap:8px;color:{OK}">{ic("check", OK, 14)}4 piezas de 4 clips · 2,8 s · todas las palabras '
              f'son de Mando</div>')
    return f"""<div class="label">Frase</div><div class="lineinput">{line_words(missing)}<span class="caret"></span></div>
<div style="margin-top:8px">{status}</div>"""


def char_cat_row():
    return f"""<div class="row" style="gap:12px;align-items:flex-end">
<div style="width:240px"><div class="label">Personaje</div><div class="field select">Mando</div></div>
<div style="width:240px"><div class="label">Categoría</div><div class="field select">friendl</div></div>
<div class="grow"></div>{btn("Escuchar", "primary", "play", "#0A0A08")}{btn("Guardar como clip compuesto", "accent-outline", "save")}</div>"""


# ================================================================= 151 · where the composer lives
def composer_tab():
    body = banner("Compositor", composer=True)
    body += f"""<div style="display:flex;gap:16px;flex:1;min-height:0">
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="spread"><div><h3>Componer una frase</h3><div class="small secondary" style="margin-top:2px">Escribe una frase: Clipper la monta con los trozos más largos
que Mando dijo de verdad.</div></div>{comp("Se guarda como compuesta")}</div>
{line_panel()}
{montage_box(860, 84)}
<div style="display:flex;flex-direction:column;gap:6px">{piece_rows()}</div>
<div style="margin-top:auto">{char_cat_row()}</div></div>
{vocab_panel(330)}</div>"""
    page("151-donde-A-pestana", body, tip="Las piezas salen de clips aprobados de Mando; una palabra que nunca dijo se marca en rojo.")


def library_rows(selected_composed=False):
    rows = [("The guild pays on delivery, my friend.", "Greef Karga", "thanks", False, "✓ Publicado"),
            ("Don't worry, I can pay handsomely for the little one.", "Mando", "friendl", True, "✓ Publicado"),
            ("We need to move before nightfall.", "Cara Dune", "retreat", False, "● Pendiente"),
            ("So be it.", "Mando", "yes", False, "● Pendiente"),
            ("Stay down, you little womp rat.", "Mando", "insult", True, "✓ Publicado"),
            ("Where's the kid?", "Greef Karga", "help", False, "● Pendiente")]
    out = '<tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Estado</th></tr>'
    for i, (text, char, cat, composed, st) in enumerate(rows):
        on = ' class="on"' if (selected_composed and i == 1) else ""
        mark = f'<div style="margin-top:3px">{comp()}</div>' if composed else ""
        stc = "state-ok" if st.startswith("✓") else "state-warn"
        out += (f'<tr{on}><td style="width:44px">{play(30)}</td><td><div style="font-weight:600">«{text}»</div>{mark}</td>'
                f'<td>{char}</td><td><span class="catchip">{cat}</span></td><td><span class="{stc}">{st}</span></td></tr>')
    return f'<table class="compact">{out}</table>'


def lib_filters(composed_filter=True):
    extra = '<span>Compuestas 3</span>' if composed_filter else ""
    return (f'<div class="row" style="gap:8px"><div class="seg"><span>Todos 174</span><span>Publicados 131</span><span>Pendientes 43</span>'
            f'<span>Rechazados 3</span>{extra}</div></div>')


def library_composer():
    body = banner("Biblioteca", library=174)
    body += f"""<div style="display:grid;grid-template-columns:1fr 690px;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
{lib_filters()}<div class="spread"><div class="search" style="width:330px">{ic("search", MUTED, 14)}Buscar en el texto o la traducción</div>{btn("Componer una frase", "compact accent-outline", "puzzle")}</div>{library_rows()}</div>
<div class="panel" style="display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="spread"><h3>Componer una frase</h3><span class="btn compact ghost">{ic("x")}</span></div>
{line_panel()}
{montage_box(640, 80)}
<div style="display:flex;flex-direction:column;gap:6px">{piece_rows()}</div>
<div class="row" style="gap:10px;margin-top:auto;align-items:flex-end">
<div style="width:170px"><div class="label">Personaje</div><div class="field select">Mando</div></div>
<div style="width:170px"><div class="label">Categoría</div><div class="field select">friendl</div></div><div class="grow"></div>
{btn("Escuchar", "primary", "play", "#0A0A08")}{btn("Guardar", "accent-outline", "save")}</div></div></div>"""
    page("151-donde-B-biblioteca", body, tip="«Componer» abre el compositor en el lugar del editor; lo guardado aparece en la lista, marcado.")


def dialog_composer():
    body = banner("Biblioteca")
    body += f"""<div style="display:grid;grid-template-columns:1fr 520px;gap:16px;flex:1;min-height:0;opacity:.35">
<div class="panel">{lib_filters(False)}<div style="margin-top:10px">{library_rows()}</div></div><div class="panel"></div></div>"""
    overlay = f"""<div class="scrim"></div><div class="modal" style="position:absolute;left:280px;top:96px;width:1210px;height:740px;padding:24px 28px;display:flex;flex-direction:column;gap:12px">
<div class="spread"><div><div class="eyebrow">MANDALORIAN · MANDO</div><h2 style="font-size:24px;margin-top:4px">Componer una frase</h2></div>
<div class="row">{comp("Se guarda como compuesta")}<span class="btn compact ghost">{ic("x")}</span></div></div>
<div style="display:flex;gap:16px;flex:1;min-height:0"><div style="flex:1;display:flex;flex-direction:column;gap:12px;min-width:0">
{line_panel(missing=True)}
{montage_box(780, 80, missing=True)}
<div style="display:flex;flex-direction:column;gap:6px">{piece_rows(missing=True)}</div></div>
{vocab_panel(330)}</div>
<div class="spread"><span class="small muted">Se abre desde la Biblioteca o desde un personaje en Voces</span>
<div class="row">{btn("Cancelar")}{btn("Escuchar", "", "play")}{btn("Guardar como clip compuesto", "primary dis", "save", "#0A0A08")}</div></div></div>"""
    page("151-donde-C-ventana", body, overlay=overlay, tip="Una ventana sobre el proyecto: al cerrarla vuelves a donde estabas.")


composer_tab()
library_composer()
dialog_composer()


# ================================================================= 152 · the pieces of a montage
def pieces_strip():
    body = banner("Compositor", composer=True)
    sel = 1
    words, src, line, secs, takes = PIECES[sel]
    pop = f"""<div class="panel raised" style="padding:14px 16px;display:flex;flex-direction:column;gap:10px;border-color:#2b5a8a">
<div class="spread"><div><div class="eyebrow">PIEZA 2 DE 4</div><div style="font-weight:600;font-size:16px;margin-top:2px">«{words}»</div>
<div class="small secondary">{src} · de {line}</div></div><span class="take">{ic("chevl", SECONDARY, 13)}toma <b>1</b> de 1{ic("chev", SECONDARY, 13)}</span></div>
<div class="row" style="gap:18px;flex-wrap:wrap"><div><div class="label">Inicio</div><div class="nudge"><span>−10 ms</span><span>+10 ms</span></div></div>
<div><div class="label">Final</div><div class="nudge"><span>−10 ms</span><span>+10 ms</span></div></div>
<div><div class="label">Pausa antes</div><div class="nudge"><span>0</span><span style="color:{TEXT};background:var(--selected)">60 ms</span><span>150 ms</span><span>300 ms</span></div></div>
<div class="grow"></div>{btn("Escuchar la pieza", "compact", "play")}{btn("Con su frase", "compact", "play")}</div></div>"""
    body += f"""<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:14px;min-height:0;overflow:hidden">
{line_panel()}
<div class="wedit" style="padding:12px 14px 6px">{montage_svg(1240, 116, highlight=sel)}<div class="ruler"><span>0,0 s</span><span>0,5</span><span>1,0</span><span>1,5</span><span>2,0</span><span>2,5</span><span>2,8</span></div></div>
{pop}
<div class="row small secondary" style="gap:8px">{ic("info", ACCENT, 14)}Pulsa una pieza en la onda para ajustarla. Los bordes se mueven de 10 en 10 ms; la frase
original queda igual.</div>
<div style="margin-top:auto">{char_cat_row()}</div></div>"""
    page("152-piezas-A-onda", body, tip="Una sola onda: cada pieza con su color y su unión marcada.")


def pieces_rows():
    body = banner("Compositor", composer=True)
    rows = ""
    for i, (words, src, line, secs, takes) in enumerate(PIECES):
        color = ACCENT if i % 2 == 0 else TEAL
        rnd = random.Random(i + 7)
        bars = "".join(f'<rect x="{x * 4}" y="{20 - h:.1f}" width="2.4" height="{2 * h:.1f}" rx="1" fill="{color}"/>'
                       for x in range(int(70 * secs)) for h in [max(1.5, 16 * math.sin(math.pi * x / (70 * secs)) ** .5 * (0.4 + rnd.random() * .6))])
        ctx = "".join(f'<rect x="{x * 4}" y="{20 - h:.1f}" width="2.4" height="{2 * h:.1f}" rx="1" fill="#4a5566"/>'
                      for x in range(12) for h in [max(1.5, 10 * rnd.random())])
        wave = (f'<svg width="380" height="40" viewBox="0 0 380 40"><g>{ctx}</g><g transform="translate(52,0)">{bars}</g>'
                f'<g transform="translate({52 + int(70 * secs) * 4 + 4},0)">{ctx}</g></svg>')
        take = f'<span class="take">{ic("chevl", SECONDARY, 13)}toma <b>1</b> de {takes}{ic("chev", SECONDARY, 13)}</span>' if takes > 1 else '<span class="take" style="color:#6d6b75">una sola toma</span>'
        on = "border-color:#2b5a8a;background:var(--selected-soft);" if i == 2 else ""
        rows += f"""<div class="piece" style="{on}grid-template-columns:22px 360px 1fr auto"><span class="n" style="background:{color}">{i + 1}</span>
<div><div style="font-weight:600">«{words}»</div><div class="small secondary" style="white-space:nowrap;overflow:hidden;text-overflow:ellipsis">{src} · de {line}</div></div>
<div class="wedit" style="padding:2px 8px">{wave}</div>
<div class="row" style="gap:12px">{take}<div class="nudge"><span>borde −</span><span>borde +</span></div>{play(28)}</div></div>"""
    body += f"""<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
{line_panel()}
<div class="spread"><h3>Piezas</h3><div class="row small secondary" style="gap:16px"><span>Pausa entre piezas</span>
<div class="nudge"><span>0</span><span style="color:{TEXT};background:var(--selected)">60 ms</span><span>150 ms</span></div></div></div>
<div style="display:flex;flex-direction:column;gap:8px">{rows}</div>
<div class="row small secondary" style="gap:8px">{ic("info", ACCENT, 14)}«for» tiene 9 tomas: Clipper elige primero la de tono más parecido a sus vecinas; las flechas
cambian de toma.</div>
<div style="margin-top:auto">{char_cat_row()}</div></div>"""
    page("152-piezas-B-filas", body, tip="Una fila por pieza, con su onda, su toma y sus bordes.")


pieces_strip()
pieces_rows()


# ================================================================= 153 · a composed clip kept apart
def library_marked():
    body = banner("Biblioteca", library=174)
    detail = f"""<div class="panel" style="display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="row" style="gap:12px;align-items:flex-start">{play(40)}<div><div style="font-weight:600;font-size:18px">«Don't worry, I can pay handsomely for the little one.»</div>
<div class="small secondary" style="margin-top:3px">No te preocupes, puedo pagar generosamente por el pequeño.</div>
<div class="row" style="gap:8px;margin-top:6px">{comp("Frase compuesta · 4 piezas")}<span class="small secondary">Mando · friendl · 2,8 s</span></div></div></div>
{montage_box(620, 76)}
<div class="label" style="margin:0">De dónde sale cada pieza</div>
<div style="display:flex;flex-direction:column;gap:6px">{piece_rows()}</div>
<div class="panel raised row" style="padding:10px 12px;gap:10px">{ic("info", VIOLET, 18)}<div class="small secondary">Mando nunca dijo esta frase entera. Se exporta
con <b style="color:{TEXT};font-weight:600">«composed»</b> en el catálogo y su nombre lleva <b style="color:{TEXT};font-weight:600">_compuesta</b>;
en el <i>.cvo</i> va como una variante más.</div></div>
<div class="row" style="margin-top:auto;gap:10px">{btn("Editar en el compositor", "accent-outline", "puzzle")}{btn("Eliminar", "danger", "x")}</div></div>"""
    body += f"""<div style="display:grid;grid-template-columns:1fr 690px;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div class="row" style="gap:8px"><div class="seg"><span>Todos 174</span><span>Publicados 131</span><span>Pendientes 43</span><span>Rechazados 3</span>
<span class="on">Compuestas 3</span></div></div>{library_rows(selected_composed=True)}</div>{detail}</div>"""
    page("153-aparte-A-biblioteca-marcada", body,
         tip="Las compuestas viven en la Biblioteca, siempre marcadas; el filtro «Compuestas» las separa.")


def composer_own_list():
    body = banner("Compositor", composer=True)
    saved = [("Don't worry, I can pay handsomely for the little one.", "friendl", "2,8 s", True),
             ("Stay down, you little womp rat.", "insult", "1,9 s", True),
             ("Take your pick, I'm a hunter.", "intimidate", "2,1 s", False)]
    rows = "".join(f"""<div class="lclip{' on' if i == 0 else ''}"><div class="q">«{t}»</div><div class="m"><span class="catchip">{c}</span>
<span>{d}</span>{'<span class="state-ok">✓ Se exporta</span>' if e else '<span class="muted">No se exporta</span>'}</div></div>""" for i, (t, c, d, e) in enumerate(saved))
    body += f"""<div style="display:grid;grid-template-columns:400px 1fr;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<div class="spread"><h3>Frases compuestas</h3>{btn("Nueva", "compact accent-outline", "plus")}</div>
<div class="small secondary">Viven solo aquí: la Biblioteca y la extracción no las ven.</div>{rows}
<div class="panel raised" style="margin-top:auto;padding:12px 14px;display:flex;flex-direction:column;gap:8px">
<div class="spread"><b style="font-weight:600">En la exportación</b><span class="toggle"></span></div>
<div class="small secondary">Las marcadas «Se exporta» van con las demás de su categoría. El catálogo las señala como compuestas y su nombre
termina en <b style="color:{TEXT};font-weight:600">_compuesta</b>.</div></div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="spread"><h3>«Don't worry, I can pay handsomely for the little one.»</h3>{comp("4 piezas")}</div>
{line_panel()}
{montage_box(840, 80)}
<div style="display:flex;flex-direction:column;gap:6px">{piece_rows()}</div>
<div style="margin-top:auto">{char_cat_row().replace("Guardar como clip compuesto", "Guardar cambios")}</div></div></div>"""
    page("153-aparte-B-lista-propia", body,
         tip="Las compuestas tienen su propia lista en el Compositor; cada una decide si se exporta.")


library_marked()
composer_own_list()


# ================================================================= 154 · the local model's proposals (phase 2)
PROPOSALS = [
    ("Stay down, you little womp rat.", ["Stay down,", "you little womp rat."]),
    ("Are you out of your mind? Take your pick.", ["Are you out of your mind?", "Take your pick."]),
    ("That would be a great honor, droid. I can't accept.", ["That would be a great honor,", "droid.", "I can't accept."]),
]


def proposal_html(text, pieces, on=False):
    marked = " ".join(f'<span class="w {"a" if i % 2 == 0 else "b"}">{p}</span>' for i, p in enumerate(pieces))
    return f"""<div class="proposal{' on' if on else ''}"><div style="font-size:17px">{marked}</div>
<div class="spread"><span class="small secondary">{len(pieces)} piezas · todas las palabras son de Mando</span>
<div class="row" style="gap:8px">{play(28)}{btn("Usar", "compact accent-outline", "arrow")}</div></div></div>"""


def proposals_cards():
    body = banner("Compositor", composer=True)
    cards = "".join(proposal_html(t, p, i == 0) for i, (t, p) in enumerate(PROPOSALS))
    body += f"""<div style="display:flex;gap:16px;flex:1;min-height:0">
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="seg" style="align-self:flex-start"><span>Escribir la frase</span><span class="on">{ic("sparkle", ACCENT, 14)}Pedir ideas al modelo local</span></div>
<div class="label">Qué quieres que diga</div>
<div class="row" style="gap:10px"><div class="field" style="flex:1;font-size:16px">Un chiste sobre el crío que no para de tocar botones<span class="caret"></span></div>
{btn("Proponer", "primary", "sparkle", "#0A0A08")}</div>
<div class="small secondary">El modelo solo puede usar palabras que Mando dijo, en trozos que existen. Tarda unos segundos; todo pasa en tu equipo.</div>
<div class="spread" style="margin-top:4px"><h3>Propuestas</h3><span class="small secondary">Qwen 3.5 4B · {btn("Otras tres", "compact", "shuffle")}</span></div>
<div style="display:flex;flex-direction:column;gap:8px">{cards}</div>
<div class="small muted" style="margin-top:auto">«Usar» la pasa a «Escribir la frase» con sus piezas, para escucharla, ajustarla y guardarla.</div></div>
{vocab_panel(330)}</div>"""
    page("154-propuestas-A-tarjetas", body, tip="Las propuestas usan solo frases y palabras de clips aprobados del personaje.")


def proposals_inline():
    body = banner("Compositor", composer=True)
    sugg = "".join(f"""<div class="row" style="gap:10px;padding:9px 12px;border-top:1px solid var(--border){';background:var(--selected-soft)' if i == 0 else ''}">
{ic("sparkle", ACCENT, 14)}<span style="font-size:15px">{" ".join(f'<span class="w {"a" if k % 2 == 0 else "b"}">{p}</span>' for k, p in enumerate(ps))}</span>
<span class="grow"></span><span class="small secondary">{len(ps)} piezas</span>{play(26)}</div>""" for i, (t, ps) in enumerate(PROPOSALS))
    body += f"""<div style="display:flex;gap:16px;flex:1;min-height:0">
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:visible">
<div class="spread"><div><h3>Componer una frase</h3><div class="small secondary" style="margin-top:2px">Escribe la frase, o escribe <b style="color:{TEXT};font-weight:600">/</b> y
lo que quieres que diga para que el modelo local proponga.</div></div>{comp("Se guarda como compuesta")}</div>
<div class="label">Frase</div>
<div style="border:1px solid var(--accent);border-radius:8px;background:var(--surface)">
<div style="font-size:20px;padding:10px 16px"><span style="color:{ACCENT}">/</span> un chiste sobre el crío que no para de tocar botones<span class="caret"></span></div>
{sugg}<div class="small muted" style="padding:7px 12px;border-top:1px solid var(--border)">↑ ↓ para elegir · Intro la monta · Qwen 3.5 4B, solo con palabras de Mando</div></div>
<div class="wedit" style="padding:10px 12px 6px;opacity:.4">{montage_svg(860, 90)}</div>
<div style="margin-top:auto">{char_cat_row()}</div></div>
{vocab_panel(330)}</div>"""
    page("154-propuestas-B-en-la-linea", body, tip="Las ideas aparecen bajo la frase, como sugerencias; Intro monta la elegida.")


proposals_cards()
proposals_inline()


# ================================================================= second round (my redesign): composition during extraction
TAB_LIB = 228


def tile(label, value, kind="", note=""):
    cls = f" state-{kind}" if kind else ""
    n = f'<div class="small secondary" style="margin-top:2px">{note}</div>' if note else ""
    return f'<div class="panel tight tile"><div class="label">{label}</div><div class="v{cls}" style="font-size:24px;font-weight:700">{value}</div>{n}</div>'


def stage_track(stages, done, cur=-1, pct=None):
    cells = ""
    for i, st in enumerate(stages):
        cls, mark = ("done", "✓") if i < done else (("cur", "●") if i == cur else ("", "○"))
        fill = f'<i style="width:{pct}%"></i>' if (i == cur and pct is not None) else ""
        cells += f'<div class="st {cls}"><div class="ln">{fill}</div><span>{mark} {st}</span></div>'
    return f'<div class="stg">{cells}</div>'


SRC_STAGES = ["Preparar", "Clasificar", "Limpiar ruido", "Publicar"]
COMP_STAGES = ["Inventario", "Proponer", "Montar", "A la Biblioteca"]


def src_row(code, done, cur, note, pct=None):
    return (f'<div class="panel raised tight eprow"><span style="font-weight:600">{code}</span>{stage_track(SRC_STAGES, done, cur, pct)}'
            f'<span class="small secondary" style="text-align:right">{note}</span></div>')


def extraction_banner():
    state = pill("2 fuentes") + " " + pill("● Componiendo frases", "info")
    return f"""<div class="back" style="margin-bottom:8px">← Proyectos</div>
<div class="panel hero" style="padding:10px 18px"><div class="spread"><div class="row" style="gap:16px">
<div class="cover c-blue" style="width:58px;height:58px;font-size:22px">MA</div><div><h2 style="font-size:22px">Mandalorian</h2>
<div class="small secondary" style="margin:2px 0 5px">Creado el 19 nov · Biblioteca\\Mandalorian · Game communication · 1,6 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{btn("Pausar", "", "stop")}{btn("Cancelar", "danger", "x")}</div></div></div>
{tabs_html("Extracción", True, TAB_LIB)}"""


def extraction_tiles():
    return (f'<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin-bottom:12px">'
            f'{tile("FUENTES EXTRAÍDAS", "9 de 9")}{tile("PUBLICADOS SOLOS", "128", "ok")}'
            f'{tile("PENDIENTES", "43", "warn", "Clips reales en la Biblioteca")}'
            f'<div class="panel tight tile" style="border-color:#5b4fa0"><div class="label" style="color:{VIOLET}">COMPUESTAS</div>'
            f'<div class="v" style="font-size:24px;font-weight:700;color:{VIOLET}">31 de 54</div><div class="small secondary" style="margin-top:2px">Llegan pendientes</div></div></div>')


def sources_done():
    return (src_row("S01E01", 4, -1, "14 publicados · 5 pendientes") + src_row("S01E02", 4, -1, "11 publicados · 6 pendientes")
            + src_row("S01E03", 4, -1, "16 publicados · 6 pendientes") + src_row("S01E04 … S01E09", 4, -1, "87 publicados · 26 pendientes"))


def extraction_composition_row():
    body = extraction_banner() + extraction_tiles()
    comp_row = (f'<div class="panel raised tight eprow" style="border-color:#5b4fa0;background:#16132a"><span style="font-weight:600;color:{VIOLET}">'
                f'{ic("puzzle", VIOLET, 14)} Frases compuestas</span>{stage_track(COMP_STAGES, 2, 2, 57)}'
                f'<span class="small secondary" style="text-align:right">Montando · Mando 12 de 18</span></div>')
    detail = "".join(f'<div class="row small" style="gap:10px;padding:6px 0;border-top:1px solid var(--border)"><b style="width:120px;font-weight:600">{c}</b>'
                     f'<span class="secondary" style="width:260px">{v}</span><div class="bar" style="flex:1"><i style="width:{p}%"></i></div>'
                     f'<span class="secondary" style="width:130px;text-align:right">{t}</span></div>'
                     for c, v, p, t in [("Mando", "412 palabras · 268 tramos cortables", 66, "12 de 18 frases"),
                                        ("Greef Karga", "305 palabras · 190 tramos cortables", 100, "18 de 18 frases"),
                                        ("Cara Dune", "121 palabras · 64 tramos cortables", 5, "1 de 18 frases")])
    body += f"""<div style="display:flex;flex-direction:column;gap:8px">{sources_done()}{comp_row}
<div class="panel" style="padding:10px 16px"><div class="spread" style="margin-bottom:4px"><b style="font-weight:600">Composición por personaje</b>
<span class="small secondary">3 por categoría activa · Qwen 3.5 4B · solo palabras de clips publicados</span></div>{detail}</div></div>
<div class="small secondary" style="margin:8px 0 0 4px">Las frases compuestas se hacen al final, con el inventario de todo el proyecto, y llegan a la Biblioteca como pendientes.</div>"""
    page("155-extraccion-A-fila-final", body, tip="La composición se activa en Ajustes (o en los ajustes del proyecto), como la reducción de ruido.",
         status="CrossVoice Clipper · Extrayendo Mandalorian")


def extraction_composition_side():
    body = extraction_banner() + extraction_tiles()
    chars = ""
    for c, words, cats in [("Mando", "412 palabras", [("yes", 3), ("no", 3), ("help", 2), ("insult", 3), ("sorry", 1), ("thanks", 0)]),
                           ("Greef Karga", "305 palabras", [("yes", 3), ("no", 3), ("help", 3), ("insult", 3), ("sorry", 3), ("thanks", 3)]),
                           ("Cara Dune", "121 palabras", [("yes", 1), ("no", 0), ("help", 0), ("insult", 0), ("sorry", 0), ("thanks", 0)])]:
        cells = "".join(f'<span class="catchip" style="opacity:{1 if n else .35}">{k} {n}/3</span> ' for k, n in cats)
        chars += (f'<div style="padding:8px 0;border-top:1px solid var(--border)"><div class="spread"><b style="font-weight:600">{c}</b>'
                  f'<span class="small secondary">{words}</span></div><div style="margin-top:6px;display:flex;flex-wrap:wrap;gap:5px">{cells}'
                  f'<span class="small muted">+12 categorías</span></div></div>')
    body += f"""<div style="display:grid;grid-template-columns:1fr 520px;gap:14px;flex:1;min-height:0">
<div style="display:flex;flex-direction:column;gap:8px">{sources_done()}
<div class="small secondary" style="margin:4px 0 0 4px">Todas las fuentes extraídas. Las frases compuestas se hacen después, con el inventario de todo el proyecto.</div></div>
<div class="panel" style="border-color:#5b4fa0;display:flex;flex-direction:column;gap:6px;min-height:0;overflow:hidden">
<div class="spread"><h3 style="color:{VIOLET}">{ic("puzzle", VIOLET, 16)} Frases compuestas</h3><span class="small secondary">31 de 54</span></div>
<div class="bar"><i style="width:57%"></i></div>
<div class="small secondary">3 por categoría activa y personaje, con palabras de clips publicados. Llegan a la Biblioteca como pendientes.</div>
{chars}
<div class="small muted" style="margin-top:auto">Se activa en Ajustes o en los ajustes del proyecto, como la reducción de ruido.</div></div></div>"""
    page("155-extraccion-B-panel", body, tip="El panel muestra cuántas frases lleva cada personaje en cada categoría.",
         status="CrossVoice Clipper · Extrayendo Mandalorian")


extraction_composition_row()
extraction_composition_side()


# ================================================================= 156 · composed clips in the Library, pending
def lib_rows_pending():
    rows = [("Stay down, you little womp rat.", "Mando", "insult", "● Pendiente", "Compuesta: escúchala antes de publicarla"),
            ("Don't worry, I can pay handsomely for the little one.", "Mando", "friendl", "● Pendiente", "Compuesta: escúchala antes de publicarla"),
            ("Thanks, that's very kind.", "Mando", "thanks", "● Pendiente", "Compuesta: escúchala antes de publicarla"),
            ("I can't accept. Take your pick.", "Mando", "no", "● Pendiente", "Compuesta: escúchala antes de publicarla"),
            ("That would be a great honor.", "Mando", "respect", "✓ Publicado", ""),
            ("Sorry, I don't speak binary.", "Mando", "sorry", "✓ Publicado", "")]
    out = '<tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Estado</th></tr>'
    for i, (text, char, cat, st, why) in enumerate(rows):
        on = ' class="on"' if i == 1 else ""
        composed = bool(why)
        mark = f'<div style="margin-top:3px">{comp()}</div>' if composed else ""
        stc = "state-ok" if st.startswith("✓") else "state-warn"
        why_html = f'<div class="small secondary" style="margin-top:2px">{why}</div>' if why else ""
        out += (f'<tr{on}><td style="width:44px">{play(30)}</td><td><div style="font-weight:600">«{text}»</div>{mark}</td>'
                f'<td>{char}</td><td><span class="catchip">{cat}</span></td><td><span class="{stc}">{st}</span>{why_html}</td></tr>')
    return f'<table class="compact">{out}</table>'


def composed_detail():
    return f"""<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div class="row" style="gap:12px;align-items:flex-start">{play(40)}<div><div style="font-weight:600;font-size:18px">«Don't worry, I can pay handsomely for the little one.»</div>
<div class="small secondary" style="margin-top:3px">No te preocupes, puedo pagar generosamente por el pequeño.</div>
<div class="row" style="gap:8px;margin-top:6px">{comp("Frase compuesta · 4 piezas")}<span class="state-warn">● Pendiente</span><span class="small secondary">Mando · friendl · 2,8 s · propuesta por Qwen 3.5 4B</span></div></div></div>
{montage_box(620, 72)}
<div style="display:flex;flex-direction:column;gap:6px">{piece_rows()}</div>
<div class="row small secondary" style="gap:8px">{ic("info", VIOLET, 14)}Mando nunca dijo esta frase entera. Al exportarla lleva «composed» en el catálogo y _compuesta en el nombre.</div>
<div class="row" style="margin-top:auto;gap:10px">{btn("Aprobar y siguiente", "primary", "check", "#0A0A08")}{btn("Saltar")}{btn("Rechazar", "danger", "x")}
<span class="grow"></span>{btn("Ajustar en el Compositor", "compact", "puzzle")}</div></div>"""


def library_pending_mixed():
    body = banner("Biblioteca", composer=True, library=TAB_LIB)
    body += f"""<div style="display:grid;grid-template-columns:1fr 690px;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div class="seg"><span>Todos {TAB_LIB}</span><span>Publicados 131</span><span>Pendientes 94</span><span>Rechazados 3</span><span class="on">Compuestas 54</span></div>
{lib_rows_pending()}</div>{composed_detail()}</div>"""
    page("156-biblioteca-A-filtro", body, tip="Las compuestas llegan pendientes; se aprueban o rechazan como cualquier clip.")


def library_coverage():
    body = banner("Biblioteca", composer=True, library=TAB_LIB)
    cats = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl", "retreat", "hold", "hello"]
    data = {"Mando": [(4, 0), (2, 1), (1, 2), (0, 3), (3, 0), (1, 2), (2, 0), (0, 3), (2, 1), (0, 3), (1, 2), (2, 1)],
            "Greef Karga": [(3, 0), (1, 2), (2, 1), (1, 2), (0, 3), (0, 3), (1, 0), (2, 1), (3, 0), (0, 3), (0, 3), (2, 1)],
            "Cara Dune": [(1, 1), (0, 1), (0, 0), (1, 0), (0, 0), (0, 0), (0, 0), (0, 1), (1, 0), (2, 0), (0, 0), (0, 1)]}
    head = "<tr><th>Personaje</th>" + "".join(f'<th style="text-align:center"><span class="catchip">{c}</span></th>' for c in cats) + "</tr>"
    rows = ""
    for ch, cells in data.items():
        tds = ""
        for j, (r, c) in enumerate(cells):
            sel = ' style="background:var(--selected);box-shadow:inset 0 0 0 1px var(--accent);text-align:center"' if (ch == "Mando" and j == 8) else ' style="text-align:center"'
            cc = f' <span style="color:{VIOLET}">+{c}</span>' if c else ""
            tds += f'<td{sel}><b style="font-weight:600">{r}</b>{cc}</td>' if (r or c) else f'<td style="text-align:center;color:#5E5D64">—</td>'
        rows += f"<tr><td style='font-weight:600'>{ch}</td>{tds}</tr>"
    cell_list = "".join(f'<div class="lclip{" on" if i == 1 else ""}"><div class="q">«{t}»</div><div class="m">{comp() if c else ""}'
                        f'<span class="{"state-warn" if c else "state-ok"}">{"● Pendiente" if c else "✓ Publicado"}</span></div></div>'
                        for i, (t, c) in enumerate([("Well, good luck with that.", False), ("Don't worry, I can pay handsomely for the little one.", True),
                                                    ("Don't worry about it.", False)]))
    body += f"""<div style="display:grid;grid-template-columns:1fr 470px;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div class="spread"><div class="seg"><span>Clips</span><span class="on">Cobertura</span></div>
<span class="small secondary">Clips reales · <span style="color:{VIOLET}">+compuestas pendientes</span></span></div>
<table class="compact">{head}{rows}</table>
<div class="small secondary">Cada celda: cuántos clips reales tiene el personaje en esa categoría y cuántas frases compuestas esperan. Pulsa una para verlas.</div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<div class="spread"><h3>Mando · friendl</h3><span class="small secondary">2 reales · 1 compuesta</span></div>{cell_list}
<div style="margin-top:8px">{montage_box(420, 64)}</div>
<div class="row" style="margin-top:auto;gap:8px">{btn("Aprobar", "primary", "check", "#0A0A08")}{btn("Rechazar", "danger", "x")}</div></div></div>"""
    page("156-biblioteca-B-cobertura", body, tip="La vista «Cobertura» muestra qué categorías tiene cada personaje, reales y compuestas.")


library_pending_mixed()
library_coverage()


# ================================================================= 157 · the composer asks the model first
def vocab_panel_cuttable(width=330):
    words = [("about", 1), ("accept", 1), ("armor", 0), ("ask", 0), ("back", 1), ("body", 0), ("buy", 0), ("can", 1), ("come", 1),
             ("contract", 0), ("crew", 1), ("dead", 0), ("don't", 1), ("down", 1), ("droid", 1), ("for", 0), ("force", 0),
             ("handsomely", 1), ("honor", 1), ("hunter", 1), ("I", 1), ("kill", 0), ("kind", 1), ("little", 0), ("luck", 1),
             ("mind", 1), ("need", 0), ("one", 1), ("pay", 0), ("pick", 1), ("protect", 0), ("rat", 1), ("stay", 1), ("take", 0),
             ("the", 0), ("way", 1), ("worry", 0), ("you", 1)]
    chips = "".join(f'<span style="{"" if ok else "border-style:dashed;color:" + MUTED}">{w}</span>' for w, ok in words)
    return f"""<div class="panel" style="width:{width}px;display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div><h3>Inventario de Mando</h3><div class="small secondary" style="margin-top:2px">412 palabras · 268 tramos cortables</div></div>
<div class="search">{ic("search", MUTED, 14)}Buscar una palabra o una frase</div>
<div class="small secondary"><span style="border:1px solid var(--border);border-radius:5px;padding:0 6px">palabra</span> se corta entre pausas ·
<span style="border:1px dashed var(--border);border-radius:5px;padding:0 6px;color:{MUTED}">palabra</span> solo la dijo en habla seguida: aún no se usa</div>
<div class="vocab" style="overflow:hidden">{chips}</div></div>"""


def request_row(with_category=True):
    cat = '<div style="width:190px"><div class="label">Categoría</div><div class="field select">insult</div></div>' if with_category else ""
    return f"""<div class="row" style="gap:10px;align-items:flex-end">
<div style="width:220px"><div class="label">Personaje</div><div class="field select">Mando</div></div>
{cat}
<div class="grow"><div class="label">Qué quieres que diga</div><div class="field" style="font-size:15px">Un chiste sobre el crío que no para de tocar botones<span class="caret"></span></div></div>
{btn("Proponer", "primary", "sparkle", "#0A0A08")}</div>"""


def proposal_card(text, pieces, on=False):
    marked = " ".join(f'<span class="w {"a" if i % 2 == 0 else "b"}">{p}</span>' for i, p in enumerate(pieces))
    return f"""<div class="proposal{' on' if on else ''}"><div style="font-size:17px">{marked}</div>
<div class="spread"><span class="small secondary">{len(pieces)} piezas · todas cortadas entre pausas</span>
<div class="row" style="gap:8px">{play(28)}{btn("Ajustar", "compact", "puzzle")}{btn("A la Biblioteca", "compact accent-outline", "save")}</div></div></div>"""


def composer_cards_first():
    body = banner("Compositor", composer=True, library=TAB_LIB)
    cards = "".join(proposal_card(t, ps, i == 0) for i, (t, ps) in enumerate(PROPOSALS))
    body += f"""<div style="display:flex;gap:16px;flex:1;min-height:0">
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="spread"><div><h3>Pedir frases al modelo local</h3><div class="small secondary" style="margin-top:2px">Propone frases hechas solo de tramos que el personaje dijo.
Todo pasa en tu equipo.</div></div>{comp("Se guardan como compuestas")}</div>
{request_row()}
<div class="spread" style="margin-top:2px"><h3>Propuestas</h3><span class="small secondary">Qwen 3.5 4B · {btn("Otras tres", "compact", "shuffle")}</span></div>
<div style="display:flex;flex-direction:column;gap:8px">{cards}</div>
<div class="spread" style="margin-top:auto"><span class="small muted">«A la Biblioteca» la guarda como pendiente, con la marca «Compuesta».</span>
<span class="small" style="color:{ACCENT}">{ic("pencil" if "pencil" in P else "puzzle", ACCENT, 13)} Escribir yo la frase</span></div></div>
{vocab_panel_cuttable(330)}</div>"""
    page("157-compositor-A-tarjetas", body, tip="Lo principal es pedir; escribir tú la frase queda como enlace secundario.")


def composer_list_detail():
    body = banner("Compositor", composer=True, library=TAB_LIB)
    items = "".join(f"""<div class="lclip{' on' if i == 0 else ''}"><div class="q">«{t}»</div><div class="m"><span>{len(ps)} piezas</span>
<span class="secondary">cortadas entre pausas</span></div></div>""" for i, (t, ps) in enumerate(PROPOSALS))
    rows = ""
    for i, (words, src) in enumerate([("Stay down,", "S01E06 · 14:02 · de «Stay down.»"), ("you little womp rat.", "S01E05 · 33:41 · de «You little womp rat.»")]):
        color = ACCENT if i % 2 == 0 else TEAL
        rows += (f'<div class="piece"><span class="n" style="background:{color}">{i + 1}</span><div><div style="font-weight:600">«{words}»</div>'
                 f'<div class="small secondary">{src}</div></div><div class="row" style="gap:12px"><span class="take">toma <b>1</b> de 2</span>'
                 f'<div class="nudge"><span>borde −</span><span>borde +</span></div>{play(28)}</div></div>')
    body += f"""<div class="panel" style="padding:12px 16px;margin-bottom:12px">{request_row()}</div>
<div style="display:grid;grid-template-columns:420px 1fr;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:6px;min-height:0;overflow:hidden">
<div class="spread"><h3>Propuestas</h3>{btn("Otras tres", "compact", "shuffle")}</div>{items}
<div class="seg" style="margin-top:auto;align-self:flex-start"><span class="on">{ic("sparkle", ACCENT, 13)}Pedir</span><span>Escribir yo</span></div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="spread"><h3>«Stay down, you little womp rat.»</h3>{comp("2 piezas")}</div>
<div class="wedit" style="padding:10px 12px 6px">{montage_svg(860, 80, pieces=[("Stay down,", "", "", 0.7, 2), ("you little womp rat.", "", "", 1.1, 2)])}</div>
<div style="display:flex;flex-direction:column;gap:6px">{rows}</div>
<div class="row" style="margin-top:auto;gap:10px"><span class="grow"></span>{btn("Escuchar", "primary", "play", "#0A0A08")}{btn("A la Biblioteca", "accent-outline", "save")}</div></div></div>"""
    page("157-compositor-B-lista", body, tip="Las propuestas a la izquierda; la elegida, con sus piezas, a la derecha.")


composer_cards_first()
composer_list_detail()


def proposal_card_cat(text, pieces, cat, on=False):
    marked = " ".join(f'<span class="w {"a" if i % 2 == 0 else "b"}">{p}</span>' for i, p in enumerate(pieces))
    return f"""<div class="proposal{' on' if on else ''}"><div style="font-size:17px">{marked}</div>
<div class="spread"><span class="small secondary">{len(pieces)} piezas · todas cortadas entre pausas</span>
<div class="row" style="gap:8px">{play(28)}{btn("Ajustar", "compact", "puzzle")}{btn("A la Biblioteca", "compact accent-outline", "save")}</div></div></div>"""


def composer_c_body():
    """157 C's Compositor tab; 158 B and 160 draw their dialogs over it."""
    body = banner("Compositor", composer=True, library=TAB_LIB)
    cats = ["insult", "intimidate", "no"]
    cards = "".join(proposal_card_cat(t, ps, cats[i], i == 0) for i, (t, ps) in enumerate(PROPOSALS))
    body += f"""<div style="display:flex;gap:16px;flex:1;min-height:0">
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="spread"><div><h3>Pedir frases al modelo local</h3><div class="small secondary" style="margin-top:2px">Propone frases hechas solo de tramos que el personaje dijo.
Todo pasa en tu equipo.</div></div>{comp("Se guardan como compuestas")}</div>
{request_row(with_category=False)}
<div class="spread" style="margin-top:2px"><h3>Propuestas</h3><span class="small secondary">Qwen 3.5 4B · {btn("Otras tres", "compact", "shuffle")}</span></div>
<div style="display:flex;flex-direction:column;gap:8px">{cards}</div>
<div class="spread" style="margin-top:auto"><span class="small muted">«A la Biblioteca» la guarda pendiente y sin categoría: la eliges al publicarla.</span>
<span class="small" style="color:{ACCENT}">{ic("puzzle", ACCENT, 13)} Escribir yo la frase</span></div></div>
{vocab_panel_cuttable(330)}</div>"""
    return body


def composer_cards_no_category():
    page("157-compositor-C-sin-categoria", composer_c_body(), tip="Pides solo lo que quieres que diga; la categoría se elige en la Biblioteca, al publicar.")


composer_cards_no_category()


# ================================================================= third round: details the chosen screens leave out
# Added after every earlier page is written, so 151-157 stay as they were.
P.update({
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "voice": '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.5 3 14.5 0 18M12 3c-3 3.5-3 14.5 0 18"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8"/><path d="M16 16.5h.5"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "report": '<circle cx="12" cy="12" r="9"/><path d="M12 7v6M12 16.5v.5"/>',
    "layers": '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
})
DIM = "#5E5D64"
MONO = 'font-family:"Cascadia Mono",Consolas,monospace;font-size:13px;color:#F4F1EB;background:var(--raised);border:1px solid var(--border);border-radius:5px;padding:1px 7px'

# The line being adjusted: four pieces Mando said between pauses, and a word he did not.
LINE_PIECES = [
    ("Don't worry", "S01E05 · 12:41", "«Don't worry about it.»", 4),
    ("I can pay handsomely", "S01E03 · 22:07", "«…and I can pay handsomely.»", 1),
    ("for", "S01E04 · 31:55", "«…I'll come back for you.»", 9),
    ("the", "S01E02 · 09:57", "«The… the kid stays with me.»", 2),
]
MISSING = "cookies"

# Game communication's speech categories, active in the project (definitions from the built-in template, cut short).
SPEECH_CATS = [("yes", "Dice que sí: afirma, acepta o muestra acuerdo."), ("no", "Se niega, rechaza o muestra desacuerdo."),
               ("help", "Pide ayuda, rescate o protección."), ("insult", "Insulta, provoca o se burla de alguien."),
               ("intimidate", "Amenaza o advierte para asustar o disuadir."), ("sorry", "Pide perdón o se arrepiente."),
               ("thanks", "Da las gracias por una ayuda o un favor."), ("friendl", "Amistad, cariño, tranquilidad o apoyo."),
               ("retreat", "Ordena o anuncia huir o retirarse."), ("hold", "Pide esperar, detenerse o aguantar."),
               ("hello", "Saluda o da la bienvenida."), ("follow", "Pide que lo sigan o lo acompañen."),
               ("battle", "Grito de guerra, arenga u orden de ataque."), ("respect", "Admiración, elogio o respeto.")]


def btn_off(text, icon=None, primary=True):
    """A disabled button; a primary one keeps a faint fill so its place in the row reads."""
    style = "background:#17202c;border-color:#22344a;color:#5E5D64" if primary else "color:#5E5D64;border-color:#2a2a2f"
    i = ic(icon, DIM) if icon else ""
    return f'<span class="btn" style="{style}">{i}{text}</span>'


def take_html(takes):
    if takes > 1:
        return f'<span class="take">{ic("chevl", SECONDARY, 13)}toma <b>1</b> de {takes}{ic("chev", SECONDARY, 13)}</span>'
    return '<span class="take">una sola toma</span>'


def edit_line_words():
    out = ""
    for i, (words, *_rest) in enumerate(LINE_PIECES):
        out += f'<span class="w {"a" if i % 2 == 0 else "b"}">{words}</span>' + ("," if i == 0 else "") + " "
    return out + f'<span class="w miss">{MISSING}</span>.'


def edit_piece_rows():
    out = ""
    for i, (words, src, line, takes) in enumerate(LINE_PIECES):
        color = ACCENT if i % 2 == 0 else TEAL
        out += (f'<div class="piece"><span class="n" style="background:{color}">{i + 1}</span>'
                f'<div><div style="font-weight:600">«{words}»</div><div class="small secondary">{src} · de {line}</div></div>'
                f'<div class="row" style="gap:12px">{take_html(takes)}{play(28)}</div></div>')
    out += (f'<div class="piece" style="border-color:#6b3434;border-style:dashed;background:#1C1213"><span class="n" style="background:{ERR}">!</span>'
            f'<div><div class="row" style="gap:8px;font-weight:600;color:{ERR}">{ic("alert", ERR, 14)}«{MISSING}»: Mando no la dijo entre pausas</div>'
            f'<div class="small secondary">Cámbiala por otra palabra o búscala en el inventario. Mientras esté, la frase no se puede guardar.</div></div>'
            f'<span></span></div>')
    return out


def vocab_panel_line(width=330):
    """157's inventory, with the words of the line being adjusted cuttable."""
    words = [("about", 1), ("accept", 1), ("armor", 0), ("ask", 0), ("back", 1), ("body", 0), ("buy", 0), ("can", 1), ("come", 1),
             ("contract", 0), ("crew", 1), ("dead", 0), ("don't", 1), ("down", 1), ("droid", 1), ("for", 1), ("force", 0),
             ("handsomely", 1), ("honor", 1), ("hunter", 1), ("I", 1), ("kill", 0), ("kind", 1), ("little", 0), ("luck", 1),
             ("mind", 1), ("need", 0), ("one", 1), ("pay", 1), ("pick", 1), ("protect", 0), ("rat", 1), ("stay", 1), ("take", 0),
             ("the", 1), ("way", 1), ("worry", 1), ("you", 1)]
    chips = "".join(f'<span style="{"" if ok else "border-style:dashed;color:" + MUTED}">{w}</span>' for w, ok in words)
    return f"""<div class="panel" style="width:{width}px;display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div><h3>Inventario de Mando</h3><div class="small secondary" style="margin-top:2px">412 palabras · 268 tramos cortables</div></div>
<div class="search">{ic("search", MUTED, 14)}Buscar una palabra o una frase</div>
<div class="small secondary"><span style="border:1px solid var(--border);border-radius:5px;padding:0 6px">palabra</span> se corta entre pausas ·
<span style="border:1px dashed var(--border);border-radius:5px;padding:0 6px;color:{MUTED}">palabra</span> solo la dijo en habla seguida: aún no se usa</div>
<div class="vocab" style="overflow:hidden">{chips}</div></div>"""


def line_editor(head):
    return f"""{head}
<div><div class="label">Frase</div><div class="row" style="gap:10px"><div class="lineinput" style="flex:1">{edit_line_words()}<span class="caret"></span></div>
{btn("Montar", "accent-outline", "puzzle")}</div>
<div class="row small" style="gap:8px;margin-top:8px;color:{ERR}">{ic("alert", ERR, 14)}4 piezas de 4 clips · falta 1 palabra</div></div>
<div class="spread"><h3>Piezas</h3><span class="small secondary">Las flechas cambian de toma; ▶ escucha la pieza sola</span></div>
<div style="display:flex;flex-direction:column;gap:6px">{edit_piece_rows()}</div>
<div class="spread" style="margin-top:auto">{btn("Volver a las propuestas", "ghost", "chevl")}
<div class="row" style="gap:10px"><span class="small muted">Se guarda pendiente y sin categoría</span>{btn("Escuchar", "", "play")}{btn_off("A la Biblioteca", "save")}</div></div>"""


# ================================================================= 158 · «Ajustar» and «Escribir yo la frase»
def composer_adjust_panel():
    body = banner("Compositor", composer=True, library=TAB_LIB)
    head = (f'<div class="spread"><div><h3>Ajustar la frase</h3><div class="small secondary" style="margin-top:2px">Propuesta de Qwen 3.5 4B, '
            f'cambiada a mano. «Montar» la vuelve a cortar en tramos que Mando dijo entre pausas.</div></div>{comp("Se guarda como compuesta")}</div>')
    body += f"""<div style="display:flex;gap:16px;flex:1;min-height:0">
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">{line_editor(head)}</div>
{vocab_panel_line(330)}</div>"""
    page("158-ajustar-A-en-el-panel", body,
         tip="«Ajustar» abre el editor en lugar de las propuestas, con la frase escrita; «Escribir yo la frase» lo abre vacío.")


def composer_adjust_dialog():
    head = (f'<div class="spread"><div><div class="eyebrow">MANDALORIAN · MANDO</div><h2 style="font-size:24px;margin-top:4px">Escribir yo la frase</h2>'
            f'<div class="small secondary" style="margin-top:2px">Clipper la monta con tramos que Mando dijo entre pausas.</div></div>'
            f'<div class="row">{comp("Se guarda como compuesta")}<span class="btn compact ghost">{ic("x")}</span></div></div>')
    overlay = f"""<div class="scrim"><div class="modal" style="width:1260px;height:744px;padding:24px 28px;display:flex;gap:18px">
<div style="flex:1;display:flex;flex-direction:column;gap:12px;min-width:0">{line_editor(head)}</div>
{vocab_panel_line(310)}</div></div>"""
    page("158-ajustar-B-dialogo", composer_c_body(), overlay=overlay,
         tip="El editor se abre en una ventana sobre las propuestas; al volver siguen ahí.")


composer_adjust_panel()
composer_adjust_dialog()


# ================================================================= 159 · approving a composed clip without a category
def lib_rows_nocat():
    rows = [("Don't worry, I can pay handsomely for the little one.", None, "Compuesta: elige su categoría al publicarla"),
            ("Stay down, you little womp rat.", None, "Compuesta: elige su categoría al publicarla"),
            ("Are you out of your mind? Take your pick.", None, "Compuesta: elige su categoría al publicarla"),
            ("Thanks, that's very kind.", "thanks", "Compuesta: escúchala antes de publicarla"),
            ("I can't accept. Take your pick.", "no", "Compuesta: escúchala antes de publicarla"),
            ("That would be a great honor.", "respect", "")]
    out = '<tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Estado</th></tr>'
    for i, (text, cat, why) in enumerate(rows):
        on = ' class="on"' if i == 0 else ""
        mark = f'<div style="margin-top:3px">{comp()}</div>' if why else ""
        st = '<span class="state-warn">● Pendiente</span>' if why else '<span class="state-ok">✓ Publicado</span>'
        why_html = f'<div class="small secondary" style="margin-top:2px">{why}</div>' if why else ""
        cat_html = f'<span class="catchip">{cat}</span>' if cat else f'<span style="color:{MUTED}">—</span>'
        out += (f'<tr{on}><td style="width:44px">{play(30)}</td><td><div style="font-weight:600">«{text}»</div>{mark}</td>'
                f'<td>Mando</td><td>{cat_html}</td><td>{st}{why_html}</td></tr>')
    return f'<table class="compact">{out}</table>'


def composed_detail_nocat(controls):
    return f"""<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div class="row" style="gap:12px;align-items:flex-start">{play(40)}<div><div style="font-weight:600;font-size:18px">«Don't worry, I can pay handsomely for the little one.»</div>
<div class="small secondary" style="margin-top:3px">No te preocupes, puedo pagar generosamente por el pequeño.</div>
<div class="row" style="gap:8px;margin-top:6px">{comp("Frase compuesta · 4 piezas")}<span class="state-warn">● Pendiente</span><span class="small secondary">Mando · sin categoría · 2,8 s · pedida en el Compositor</span></div></div></div>
{montage_box(620, 64)}
<div style="display:flex;flex-direction:column;gap:6px">{piece_rows()}</div>
<div class="row small secondary" style="gap:8px">{ic("info", VIOLET, 14)}Mando nunca dijo esta frase entera. Al exportarla lleva «composed» en el catálogo y _compuesta en el nombre.</div>
{controls}</div>"""


def library_nocat(detail):
    body = banner("Biblioteca", composer=True, library=TAB_LIB)
    body += f"""<div style="display:grid;grid-template-columns:1fr 690px;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div class="seg"><span>Todos {TAB_LIB}</span><span>Publicados 131</span><span>Pendientes 94</span><span>Rechazados 3</span><span class="on">Compuestas 54</span></div>
{lib_rows_nocat()}</div>{detail}</div>"""
    return body


def approve_dialog():
    controls = (f'<div class="row" style="margin-top:auto;gap:10px">{btn("Aprobar y siguiente", "primary", "check", "#0A0A08")}{btn("Saltar")}'
                f'{btn("Rechazar", "danger", "x")}<span class="grow"></span>{btn("Ajustar en el Compositor", "compact", "puzzle")}</div>')
    body = library_nocat(composed_detail_nocat(controls))
    items = "".join(f"""<div class="radio{' on' if name == 'friendl' else ''}" style="padding:8px 12px;gap:10px;align-items:center;min-width:0"><span class="dot" style="margin-top:0"></span>
<div style="min-width:0"><div style="font-weight:600">{name}</div><div class="small secondary" style="white-space:nowrap;overflow:hidden;text-overflow:ellipsis">{d}</div></div></div>"""
                    for name, d in SPEECH_CATS)
    overlay = f"""<div class="scrim"><div class="modal" style="width:720px;padding:24px 26px">
<div class="spread" style="align-items:flex-start"><div><div class="eyebrow" style="color:{VIOLET}">FRASE COMPUESTA · MANDO</div>
<h2 style="font-size:22px;margin-top:6px">¿En qué categoría la publicas?</h2>
<div class="small secondary" style="margin-top:4px">«Don't worry, I can pay handsomely for the little one.» llegó del Compositor sin categoría.
Estas son las categorías de frase activas en el proyecto.</div></div>{ic("x", size=20)}</div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;margin-top:16px">{items}</div>
<div class="spread" style="margin-top:18px"><span class="small muted">Se exporta con las de friendl, marcada como compuesta</span>
<div class="row">{btn("Cancelar")}{btn("Publicar", "primary", "check", "#0A0A08")}</div></div></div></div>"""
    page("159-categoria-A-dialogo", body, overlay=overlay,
         tip="Al aprobar una compuesta sin categoría, Clipper pregunta en cuál publicarla.")


def approve_dropdown():
    controls = (f'<div style="margin-top:auto;display:flex;flex-direction:column;gap:10px">'
                f'<div><div class="label">Categoría</div><div class="row" style="gap:12px"><div class="field select placeholder" style="width:300px">Elige una categoría</div>'
                f'<span class="row small" style="gap:8px;color:{WARN}">{ic("info", WARN, 14)}Llegó del Compositor sin categoría: elígela para aprobarla</span></div></div>'
                f'<div class="row" style="gap:10px">{btn_off("Aprobar y siguiente", "check")}{btn("Saltar")}{btn("Rechazar", "danger", "x")}'
                f'<span class="grow"></span>{btn("Ajustar en el Compositor", "compact", "puzzle")}</div></div>')
    body = library_nocat(composed_detail_nocat(controls))
    page("159-categoria-B-desplegable", body,
         tip="Una compuesta sin categoría muestra «Categoría» sobre los botones; «Aprobar y siguiente» espera a que elijas una.")


approve_dialog()
approve_dropdown()


# ================================================================= 160 · the first-use notice
def first_use_notice():
    def point(title, text):
        return (f'<div class="row" style="gap:12px;align-items:flex-start">{ic("alert", WARN, 18)}<div><div style="font-weight:600">{title}</div>'
                f'<div class="small secondary" style="margin-top:2px">{text}</div></div></div>')

    def mark(label, html):
        return f'<div style="display:flex;flex-direction:column;gap:6px"><span class="small secondary">{label}</span><div>{html}</div></div>'
    overlay = f"""<div class="scrim"><div class="modal" style="width:780px;padding:28px 30px">
<div class="row" style="gap:14px;align-items:center"><span style="width:46px;height:46px;border-radius:10px;background:#1d1838;border:1px solid #5b4fa0;display:inline-flex;align-items:center;justify-content:center;flex:none">{ic("puzzle", VIOLET, 22)}</span>
<div><h2 style="font-size:24px">Antes de componer frases</h2><div class="small secondary" style="margin-top:3px">Una frase compuesta está hecha con trozos reales de una voz, pero la frase entera es nueva.</div></div></div>
<div style="display:flex;flex-direction:column;gap:14px;margin-top:22px">
{point("No son cosas que la persona dijo", "Aunque cada trozo sea suyo, la persona nunca dijo esa frase.")}
{point("No las presentes como reales", "Ni las publiques como si la persona las hubiera dicho.")}
{point("Compartirlas puede ir contra la ley", "Donde la persona tiene derechos sobre su voz, difundir frases que no dijo puede no estar permitido.")}</div>
<div class="panel raised" style="margin-top:20px;padding:14px 16px;border-color:#5b4fa0;background:#16132a">
<div class="row" style="gap:10px">{ic("check", VIOLET, 16)}<b style="font-weight:600">Clipper marca cada frase compuesta</b></div>
<div style="display:grid;grid-template-columns:1fr 1fr 1.2fr;gap:14px;margin-top:12px">
{mark("En la Biblioteca", comp())}{mark("En el catálogo de la exportación", f'<span style="{MONO}">composed</span>')}
{mark("En el nombre del archivo", f'<span style="{MONO}">…_compuesta.wav</span>')}</div>
<div class="small secondary" style="margin-top:12px">Estas marcas no se pueden quitar, ni en Clipper ni en ninguna exportación.</div></div>
<div class="spread" style="margin-top:22px"><span></span>{btn("Entendido", "primary", "check", "#0A0A08")}</div></div></div>"""
    page("160-aviso-primer-uso", composer_c_body(), overlay=overlay,
         tip="El aviso sale una sola vez: al abrir el Compositor por primera vez o al activar la composición automática.")


first_use_notice()


# ================================================================= 161 · the settings
def settings_header(eyebrow, title, subtitle):
    return f'<div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1><p class="subtitle">{subtitle}</p></div>'


def set_row(icon, title, desc, control, new=False):
    style = "padding:11px 18px" + (";background:var(--selected-soft);box-shadow:inset 3px 0 0 var(--accent)" if new else "")
    return (f'<div class="setting-row" style="{style}"><span>{ic(icon, ACCENT, 20)}</span><div><div style="font-weight:600">{title}</div>'
            f'<div class="small secondary" style="margin-top:3px">{desc}</div></div><div class="row">{control}</div></div>')


def set_group(title, rows):
    return (f'<div class="small muted" style="margin:12px 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div>'
            f'<div class="panel" style="padding:0">{rows}</div>')


def toggle(on):
    return f'<span class="toggle{"" if on else " off"}"></span>'


COMPOSE_TEXT = "Compone frases para cada personaje y categoría al terminar la extracción; llegan pendientes a la Biblioteca."


def settings_global():
    body = settings_header("GESTIÓN GLOBAL", "Ajustes", "Preferencias que comparten todos tus proyectos.")
    lang = set_row("globe", "Idioma", "El de la interfaz y el de la traducción de los clips.", '<div class="field select" style="width:240px">Español</div>')
    noise = set_row("volume", "Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz. Cada proyecto puede cambiarlo.",
                    f'<span class="small secondary">Activada</span>{toggle(True)}')
    compose = set_row("puzzle", "Composición automática", COMPOSE_TEXT + " Cada proyecto puede cambiarlo.",
                      f'<span class="small secondary">Desactivada</span>{toggle(False)}', new=True)
    voices = set_row("voice", "Exigencia al reconocer una voz",
                     "Punto de partida de cada voz nueva. Más estricta: menos clips de otra persona, pero se escapan más del personaje.",
                     '<div style="width:440px"><div class="scale"><span>Muy permisiva</span><span>Permisiva</span><span class="on">Normal</span><span>Estricta</span><span>Muy estricta</span></div>'
                     '<div class="small muted" style="margin-top:6px;text-align:right">Normal: parecido mínimo 65 % · ventaja 10 % · <span class="link">Personalizar</span></div></div>')
    duration = set_row("clock", "Duración máxima de un clip", "Ningún clip la supera, ni al extraer ni al recortar. Se aplica a las extracciones nuevas.",
                       '<div style="width:440px"><div class="spread small"><span class="secondary">2 s</span><b style="font-weight:600;font-size:14px">10 s</b><span class="secondary">30 s</span></div>'
                       '<div class="slider" style="margin:9px 0 2px"><i style="width:28.5%"></i><b style="left:calc(28.5% - 7px)"></b></div></div>')
    lib = set_row("folder", "Carpeta de la biblioteca", "C:\\Usuarios\\…\\Documentos\\CrossVoice Clipper\\Biblioteca", btn("Cambiar…", icon="folder"))
    space = set_row("drive", "Espacio", "3 proyectos · 1,9 GB usados · disco C: con 812 GB libres", btn("Abrir en el Explorador", icon="external"))
    exports = set_row("export", "Carpeta de exportación", "C:\\Usuarios\\…\\Documentos\\CrossVoice Clipper\\Exportaciones",
                      btn("Abrir en el Explorador", icon="external") + btn("Cambiar…", icon="folder"))
    help_ = set_row("report", "Diagnóstico", "Lo que ha fallado, con sus detalles técnicos. Se queda en tu equipo.", btn("Ver diagnóstico", icon="arrow"))
    body += (f'<div style="width:980px;margin-top:4px">{set_group("GENERAL", lang)}{set_group("PROCESADO", noise + compose + voices + duration)}'
             f'{set_group("BIBLIOTECA", lib + space + exports)}{set_group("AYUDA", help_)}</div>')
    page("161-ajustes-A-globales", body, active="settings", status="CrossVoice Clipper · Gestión global",
         tip="La composición automática va junto a la reducción de ruido: apagada de serie, y cada proyecto puede cambiarla.")


def settings_project():
    body = banner("Ajustes del proyecto", composer=True, library=TAB_LIB)

    def grp(title, content):
        return (f'<div class="small muted" style="margin:0 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div>'
                f'<div class="panel" style="padding:12px 16px;overflow:visible">{content}</div>')

    def line(icon, title, text, control):
        return (f'<div class="spread"><div class="row" style="gap:12px">{ic(icon, ACCENT, 20)}<div><div style="font-weight:600">{title}</div>'
                f'<div class="small secondary" style="margin-top:2px">{text}</div></div></div>{control}</div>')
    tpl = line("layers", "Game communication · versión 1", "Las categorías de este proyecto salen de esta plantilla y siguen sus cambios",
               btn("Cambiar plantilla", "compact", "layers"))
    names = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl", "retreat", "hold", "hello", "follow",
             "battle", "respect", "cry", "scream", "effort"]
    off = {"cry", "scream"}
    kind = {"laugh": "sonido", "cry": "sonido", "scream": "sonido", "effort": "sonido", "battle": "frase o sonido"}
    chips = "".join(f'<span class="tchip{" off" if n in off else ""}">{toggle(n not in off)}{n}'
                    f'{f" <span class=k>· {kind[n]}</span>" if n in kind else ""}</span>' for n in names)
    cats = (f'<div class="spread" style="margin-bottom:8px"><span class="small secondary"><b style="font-weight:600;color:{TEXT}">16 de 18 activas</b> · pasa el ratón '
            f'por una categoría para ver qué busca</span>{btn("Activar todas", "compact")}</div><div class="chips">{chips}</div>')
    audio = line("volume", "Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz.",
                 '<div class="field select" style="width:320px">Como en Ajustes (activada)</div>')
    options = [("Como en Ajustes (desactivada)", True, False), ("Activada en este proyecto", False, True), ("Desactivada en este proyecto", False, False)]
    opts = "".join(f'<div class="o{" hover" if hv else ""}">{ic("check", ACCENT) if ck else "<span style=width:16px></span>"}'
                   f'<div class="t" style="font-weight:400">{t}</div></div>' for t, ck, hv in options)
    compose_ctl = (f'<div style="position:relative"><div class="field select focus" style="width:320px">Como en Ajustes (desactivada)</div>'
                   f'<div class="dropdown" style="right:0;top:48px;width:320px">{opts}</div></div>')
    compose = line("puzzle", "Composición automática", COMPOSE_TEXT, compose_ctl)
    body += f"""<div style="display:flex;flex-direction:column;gap:12px;max-width:1180px">
<div>{grp("PLANTILLA", tpl)}</div><div>{grp("CATEGORÍAS", cats)}</div><div>{grp("AUDIO", audio)}</div><div>{grp("COMPOSICIÓN", compose)}</div></div>"""
    page("161-ajustes-B-proyecto", body,
         tip="Cada proyecto sigue los Ajustes o fija la composición automática para sí, como la reducción de ruido.")


settings_global()
settings_project()


# ================================================================= 162 · a piece's edges dragged on its waveform (my check of `n2.8`)
EDGE_PIECES = [("Hand it over.", "", "", 0.98, 1), ("or I'll drop you both where you stand.", "", "", 2.23, 1)]


def source_wave(width, height, seed, before, piece, after, color, zoom=1.0, handle=None, ghost=None):
    """A piece in its source: the audio around it dimmed, the piece bright between two handles. Times in seconds."""
    rnd = random.Random(seed)
    total = before + piece + after
    mid = height / 2
    step = 4
    xa, xb = before / total * width, (before + piece) / total * width
    parts = [f'<rect x="{xa:.1f}" y="0" width="{xb - xa:.1f}" height="{height}" fill="{color}" fill-opacity="0.09"/>']
    for i in range(int(width / step)):
        x = i * step
        t = x / width * total
        # Speech before and after the piece (other words of the line), a pause around the edges.
        inside = before <= t <= before + piece
        near = min(abs(t - before), abs(t - before - piece))
        quiet = 0.04 if near < 0.16 and not inside else 1.0
        env = (math.sin(math.pi * (t - before) / piece) ** 0.5) if inside else 0.55 * quiet
        amp = max(1.2, mid * 0.85 * env * (0.35 + rnd.random() * 0.65) * (0.6 + 0.4 * abs(math.sin(t * 9 * zoom))))
        if not inside and quiet < 1:
            amp = 1.2
        fill = color if inside else MUTED
        op = "1" if inside else "0.45"
        parts.append(f'<rect x="{x}" y="{mid - amp:.1f}" width="2.4" height="{2 * amp:.1f}" rx="1.1" fill="{fill}" fill-opacity="{op}"/>')
    if ghost is not None:
        gx = ghost / total * width
        parts.append(f'<line x1="{gx:.1f}" y1="0" x2="{gx:.1f}" y2="{height}" stroke="{TEXT}" stroke-opacity="0.45" stroke-width="1" stroke-dasharray="3 4"/>')
    for k, x in enumerate((xa, xb)):
        on = handle == k
        w = 8 if on else 6
        parts.append(f'<rect x="{x - w / 2:.1f}" y="0" width="{w}" height="{height}" rx="3" fill="{color}"'
                     f'{" stroke=\"#F4F1EB\" stroke-width=\"1.5\"" if on else ""}/>'
                     f'<rect x="{x - 9:.1f}" y="{mid - 11:.1f}" width="18" height="22" rx="5" fill="{color}"/>'
                     f'<line x1="{x - 2:.1f}" y1="{mid - 5:.1f}" x2="{x - 2:.1f}" y2="{mid + 5:.1f}" stroke="#0A0A08" stroke-width="1.4"/>'
                     f'<line x1="{x + 2:.1f}" y1="{mid - 5:.1f}" x2="{x + 2:.1f}" y2="{mid + 5:.1f}" stroke="#0A0A08" stroke-width="1.4"/>')
    return f'<svg width="{width}" height="{height}" viewBox="0 0 {width} {height}" style="display:block">{"".join(parts)}</svg>'


def edge_detail_head():
    return f"""<div class="row" style="gap:12px;align-items:flex-start">{play(40)}<div><div style="font-weight:600;font-size:18px">«Hand it over, or I'll drop you both where you stand.»</div>
<div class="small secondary" style="margin-top:3px">Dámelo, o os tumbo a los dos donde estáis.</div>
<div class="row" style="gap:8px;margin-top:6px">{comp("Frase compuesta · 2 piezas")}<span class="state-warn">● Pendiente</span><span class="small secondary">Mando · intimidate · 3,2 s · propuesta por Qwen4-35B-A3B</span></div></div></div>"""


def edge_piece_head(n, words, src, clean, color, open_=False):
    edges = btn("Bordes", "compact" + (" on" if open_ else ""))
    return (f'<div class="piece"><span class="n" style="background:{color}">{n}</span>'
            f'<div><div style="font-weight:600">«{words}»</div><div class="small secondary">{src}</div></div>'
            f'<div class="row" style="gap:12px"><span class="take" style="text-align:right">una sola toma<br><span class="small muted">Limpia {clean} %</span></span>{edges}{play(28)}</div></div>')


def edge_footer():
    return f"""<div class="row small secondary" style="gap:8px">{ic("info", VIOLET, 14)}Mando nunca dijo esta frase entera. Al exportarla lleva «composed» en el catálogo y _compuesta en el nombre.</div>
<div class="row" style="margin-top:auto;gap:10px">{btn("Aprobar y siguiente", "primary", "check", "#0A0A08")}{btn("Saltar")}{btn("Rechazar", "danger", "x")}
<span class="grow"></span>{btn("Ajustar en el Compositor", "compact", "puzzle")}</div>"""


def edge_page(name, detail, tip):
    body = banner("Biblioteca", composer=True, library=1370)
    body += f"""<div style="display:grid;grid-template-columns:1fr 760px;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div class="seg"><span>Todos 1.370</span><span>Publicados 227</span><span>Pendientes 1.143</span><span>Rechazados 0</span><span class="on">Compuestas 125</span></div>
{lib_rows_pending()}</div>
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">{detail}</div></div>"""
    page(name, body, tip=tip)


def tooltip(x, text, shift="-50%"):
    return (f'<div style="position:absolute;left:{x}px;top:4px;transform:translateX({shift});background:#0A0A08;border:1px solid var(--border);'
            f'border-radius:6px;padding:3px 8px;font-size:12px;white-space:nowrap;color:{TEXT}">{text}</div>')


def edges_on_line():
    """A: the line's own waveform: each piece's edges are handles; dragging one past the piece shows the source's audio there."""
    width, height = 700, 96
    svg = montage_svg(width, height, highlight=0, pieces=EDGE_PIECES)
    wave = (f'<div class="wedit" style="padding:30px 12px 6px;position:relative">{tooltip(214, "Final 16:08.280 · +40 ms")}{svg}'
            f'<div class="ruler"><span>0,0 s</span><span>0,5</span><span>1,0</span><span>1,5</span><span>2,0</span><span>2,5</span><span>3,2</span></div></div>')
    pieces = (edge_piece_head(1, "Hand it over.", "The Mandalorian S02E01 · 16:07 · de «Hand it over…»", 82, ACCENT)
              + edge_piece_head(2, "or I'll drop you both where you stand.", "The Mandalorian S02E06 · 10:37 · de «You fight…»", 61, TEAL))
    hint = (f'<div class="small secondary">Arrastra el inicio o el final de una pieza sobre la onda de la frase; al soltar, se vuelve a montar y suena. '
            f'Hasta 0,5 s hacia cada lado. Doble clic en un borde lo devuelve a su sitio.</div>')
    detail = edge_detail_head() + wave + hint + f'<div style="display:flex;flex-direction:column;gap:6px">{pieces}</div>' + edge_footer()
    edge_page("162-bordes-A-en-la-frase", detail,
              "Los bordes de cada pieza se arrastran en la onda de toda la frase; sin botones.")


def edges_per_piece(zoom):
    """B: «Bordes» opens the piece in its source, with the audio around it, and two handles; C adds a zoom and the keyboard."""
    open_one = edge_piece_head(1, "Hand it over.", "The Mandalorian S02E01 · 16:07 · de «Hand it over…»", 82, ACCENT, open_=True)
    width, height = 690, 76 if zoom else 92
    if zoom:
        wave = source_wave(width, height, 7, 0.18, 0.98, 0.16, ACCENT, zoom=2.2, handle=1, ghost=0.18 + 0.94)
        zoom_ctl = (f'<div class="row" style="gap:6px"><span class="small secondary">Zoom</span><span class="seg" style="padding:2px">'
                    f'<span>1×</span><span>2×</span><span class="on">4×</span><span>8×</span></span></div>')
        ruler = '<div class="ruler"><span>16:07.08</span><span>16:07.40</span><span>16:07.72</span><span>16:08.04</span><span>16:08.36</span></div>'
        keys = (f'<div class="small secondary">En gris, el audio de alrededor. Rueda del ratón: zoom · ← → mueven el borde elegido 10 ms (con Mayús, 50 ms) · '
                f'Doble clic en un borde lo devuelve a su sitio</div>')
        tip_x = (0.18 + 0.98) / (0.18 + 0.98 + 0.16) * width - 6
        tip = tooltip(tip_x, "Final 16:08.280 · +40 ms", "-100%")
    else:
        wave = source_wave(width, height, 7, 0.5, 0.98, 0.5, ACCENT, handle=1, ghost=0.5 + 0.94)
        zoom_ctl = ""
        ruler = '<div class="ruler"><span>16:06.76</span><span>16:07.26</span><span>16:07.76</span><span>16:08.24</span><span>16:08.74</span></div>'
        keys = '<div class="small secondary">En gris, el audio de alrededor en la fuente. Arrastra un tirador; al soltar, la frase se vuelve a montar y suena. Doble clic en un tirador lo devuelve a su sitio.</div>'
        tip_x = (0.5 + 0.98) / (0.5 + 0.98 + 0.5) * width + 10
        tip = tooltip(tip_x, "Final 16:08.280 · +40 ms")
    editor = f"""<div style="margin:-2px 0 0 32px;padding:10px 12px;border:1px solid var(--border);border-top:none;border-radius:0 0 8px 8px;background:#121218;display:flex;flex-direction:column;gap:8px">
<div class="spread"><span class="small secondary">Inicio <b style="font-weight:600;color:{TEXT}">16:07.260</b> · Final <b style="font-weight:600;color:{TEXT}">16:08.280</b> <span style="color:{ACCENT}">(+40 ms)</span></span>
<div class="row" style="gap:8px">{zoom_ctl}{btn("Restablecer", "compact", "undo")}</div></div>
<div class="wedit" style="padding:30px 10px 6px;position:relative">{tip}{wave}{ruler}</div>{keys}</div>"""
    second = edge_piece_head(2, "or I'll drop you both where you stand.", "The Mandalorian S02E06 · 10:37 · de «You fight…»", 61, TEAL)
    line = f'<div class="wedit" style="padding:8px 12px 4px">{montage_svg(700, 52 if zoom else 64, pieces=EDGE_PIECES, labels=True)}</div>'
    detail = edge_detail_head() + line + f'<div style="display:flex;flex-direction:column;gap:6px"><div>{open_one}{editor}</div>{second}</div>' + edge_footer()
    if zoom:
        edge_page("162-bordes-C-pieza-con-zoom", detail,
                  "«Bordes» abre la pieza en su fuente con zoom: la rueda acerca y las flechas mueven el borde de 10 en 10 ms.")
    else:
        edge_page("162-bordes-B-pieza-en-su-fuente", detail,
                  "«Bordes» abre la pieza en su fuente, con el audio de alrededor en gris y dos tiradores.")


edges_on_line()
edges_per_piece(False)
edges_per_piece(True)


# ================================================================= 163 · a video of the moment in Voces (my check of `n2.10`)
def voices_video():
    body = banner("Voces", composer=True, library=196)

    def sugg(text, src, sim, playing=False, kind="Muy parecida"):
        cls = ' style="border-color:var(--accent);background:var(--selected-soft)"' if playing else ""
        pb = (f'<span class="pb" style="width:34px;height:34px;border-color:var(--accent)">{ic("stop", TEXT, 13, 1.5, TEXT)}</span>' if playing else play(34))
        return (f'<div class="panel raised" style="padding:10px 14px"{cls[0:0]}><div class="row" style="gap:12px;align-items:flex-start"{cls}>{pb}<div style="flex:1">'
                f'<div style="font-weight:600">«{text}»</div><div class="small secondary">{src}</div>'
                f'<div class="row" style="gap:8px;margin-top:8px">{pill(kind, "info")}{btn("Es Dr. Evil", "compact", "check")}{btn("Es Dr. Evil, con ruido", "compact")}'
                f'{btn("Dudoso", "compact")}{btn("No", "compact", "x")}</div></div></div></div>')
    rows = (sugg("Okay, no problem.", "Austin Powers International Man of Mystery 1997 · 21:15 · 1,2 s", 0, True)
            + sugg("What now?", "Austin Powers The Spy Who Shagged Me 1999 · 50:29 · 0,9 s", 0)
            + sugg("There's a gas shortage and a flock of seagulls.", "Austin Powers The Spy Who Shagged Me 1999 · 1:24:19 · 2,6 s", 0)
            + sugg("You're not going to put that skin in your mouth, are you?", "Austin Powers in Goldmember 2002 · 41:54 · 2,6 s", 0, kind="Ya es Dr. Evil"))
    frame = (f'<div style="position:relative;width:100%;aspect-ratio:16/9;border-radius:8px;overflow:hidden;'
             f'background:linear-gradient(135deg,#1b2433,#0d1117 60%,#2a1d14);border:1px solid var(--border)">'
             f'<div style="position:absolute;left:38%;top:22%;width:24%;height:62%;border-radius:40% 40% 10% 10%;background:#3b3f4a;opacity:.85"></div>'
             f'<div style="position:absolute;left:44%;top:12%;width:12%;height:22%;border-radius:50%;background:#c9b8a4;opacity:.8"></div>'
             f'<div style="position:absolute;left:0;right:0;bottom:0;padding:6px 10px;background:linear-gradient(transparent,#000a);font-size:13px">Okay, no problem.</div></div>')
    bar = (f'<div style="position:relative;height:6px;border-radius:3px;background:var(--border);margin-top:10px">'
           f'<div style="position:absolute;left:33%;width:22%;top:0;bottom:0;background:{ACCENT};opacity:.35;border-radius:3px"></div>'
           f'<div style="position:absolute;left:0;width:45%;top:0;bottom:0;background:{ACCENT};border-radius:3px"></div></div>'
           f'<div class="spread small secondary" style="margin-top:4px"><span>21:12</span><span style="color:{ACCENT}">la frase 21:15–21:16</span><span>21:19</span></div>')
    side = f"""<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0">
<div class="spread"><h3>Vídeo del momento</h3><span class="small secondary">3 s antes y después</span></div>
{frame}{bar}
<div class="row" style="gap:8px">{btn("Pausa", "primary", "stop", "#0A0A08")}{btn("Repetir la frase", "compact", "undo")}<span class="grow"></span>{btn("Abrir en mi reproductor", "compact", "external")}</div>
<div class="small secondary">Austin Powers International Man of Mystery 1997 · 21:15</div>
<div class="small muted" style="margin-top:auto">Se prepara al pulsar ▶ en una muestra o sugerencia: Clipper corta esos segundos del archivo original con FFmpeg. Una fuente sin vídeo (solo audio) dice que no lo tiene.</div></div>"""
    left = f"""<div class="panel" style="display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<div class="row" style="gap:10px"><h2 style="font-size:22px">Dr. Evil</h2>{pill("✓ 3 referencias", "ok")}</div>
<div class="small secondary">Su voz se reconoce; 5 o más referencias variadas funcionan mejor.</div>{rows}</div>"""
    body += f"""<div style="display:grid;grid-template-columns:250px 1fr 520px;gap:14px;flex:1;min-height:0">
<div class="panel" style="padding:14px"><h3>Voces</h3><div class="small muted" style="margin:12px 0 6px">PERSONAJES</div>
<div class="panel raised tight" style="border-color:var(--accent)"><b style="font-weight:600">Dr. Evil</b><div class="small secondary">3 referencias · exigencia automática</div>
<div class="small" style="color:{OK}">✓ Reconocido · aprendiendo</div></div></div>{left}{side}</div>"""
    page("163-voces-A-video-a-la-derecha", body, tip="▶ en una muestra o sugerencia la enseña en su vídeo, con unos segundos de antes y de después.")


voices_video()


# ================================================================= 164 · the moment's other phrases (my check of `n2.12`)
CTX = [("8:03.7", "Are you ready to get down, get funky with us?", "Slurms MacKenzie", False),
       ("8:06.3", "He'd better be.", "", True),
       ("8:07.3", "That's what we pay him for, right, Slurms?", "", False),
       ("8:10.0", "Right!", "", False)]


def ctx_frame(sub):
    return (f'<div style="position:relative;width:100%;aspect-ratio:16/9;border-radius:8px;overflow:hidden;'
            f'background:linear-gradient(135deg,#3a5a2a,#1d2a14 55%,#5a3a1a);border:1px solid var(--border)">'
            f'<div style="position:absolute;left:22%;top:20%;width:14%;height:66%;border-radius:40% 40% 10% 10%;background:#c9563a;opacity:.85"></div>'
            f'<div style="position:absolute;left:44%;top:26%;width:14%;height:60%;border-radius:40% 40% 10% 10%;background:#8fb0c9;opacity:.85"></div>'
            f'<div style="position:absolute;left:66%;top:22%;width:14%;height:64%;border-radius:40% 40% 10% 10%;background:#6b4a2a;opacity:.85"></div>'
            f'<div style="position:absolute;left:0;right:0;bottom:0;padding:6px 10px;background:linear-gradient(transparent,#000a);font-size:13px">{sub}</div></div>')


def chips(answer=""):
    out = '<span class="small secondary">¿Quién habla?</span>'
    for name in ("Bender", "Zoidberg"):
        on = ' style="border-color:var(--accent);color:var(--accent)"' if answer == name else ""
        out += f'<span class="btn compact"{on}>{name}</span>'
    out += '<span class="btn compact">+ Otro personaje</span><span class="btn compact">No está en la lista</span>'
    return f'<div class="row" style="gap:6px;flex-wrap:wrap;margin-top:6px">{out}</div>'


def moment_rows_list():
    out = ""
    for t, text, who, sample in CTX:
        cls = "border-color:var(--accent);background:var(--selected-soft)" if sample else ""
        tag = f'<span class="small" style="color:{ACCENT}">la muestra</span>' if sample else ""
        body = ('<div class="small secondary" style="margin-top:4px">Contestada arriba: no está en la lista</div>' if sample
                else chips())
        out += (f'<div class="panel raised" style="padding:8px 10px;{cls}"><div class="row" style="gap:10px;align-items:flex-start">{play(28)}'
                f'<div style="flex:1"><div class="spread"><b style="font-weight:600">«{text}»</b>{tag}</div>'
                f'<div class="small secondary">{t}</div>{body}</div></div></div>')
    return out


def voices_moment_page(name, side, tip):
    body = banner("Voces", composer=True, library=196)
    rows = ""
    for text, src, ans in [("Except me.", "Futurama.S02E01 · 15:06 · 0,9 s", "No está en la lista"),
                           ("I'm staying out of this.", "Futurama.S02E02 · 15:45 · 1,2 s", "No está en la lista"),
                           ("He'd better be.", "Futurama.S02E04 · 8:06 · 0,9 s", "No está en la lista"),
                           ("There's mutants down there.", "Futurama.S02E05 · 12:48 · 1,4 s", "")]:
        cur = text == "He'd better be."
        st = ' style="border-color:var(--accent)"' if cur else ""
        chip = "".join(f'<span class="btn compact"{" style=border-color:#E7BF70;color:#E7BF70" if c == ans else ""}>{c}</span>'
                       for c in ("Bender", "Zoidberg", "+ Otro personaje", "No está en la lista", "Varias voces o no está claro"))
        tag = f' · <span style="color:{ACCENT}">En el vídeo</span>' if cur else ""
        rows += (f'<div class="panel raised"{st} style="padding:10px 14px"><div class="row" style="gap:12px;align-items:flex-start">{play(32)}<div>'
                 f'<div style="font-weight:600">«{text}»</div><div class="small secondary">{src}{tag}</div>'
                 f'<div class="row" style="gap:6px;margin-top:8px;flex-wrap:wrap"><span class="small secondary">¿Quién habla?</span>{chip}</div></div></div></div>')
    left = f"""<div class="panel" style="display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<h2 style="font-size:22px">Muestras por asignar</h2><div class="small secondary">68 de 84 · de 59 archivos preparados</div>{rows}</div>"""
    body += f"""<div style="display:grid;grid-template-columns:230px 1fr 560px;gap:14px;flex:1;min-height:0">
<div class="panel" style="padding:14px"><h3>Voces</h3><div class="small muted" style="margin:12px 0 6px">PERSONAJES</div>
<div class="panel raised tight"><b style="font-weight:600">Bender</b><div class="small secondary">Sin referencias todavía</div></div>
<div class="panel raised tight" style="margin-top:6px"><b style="font-weight:600">Zoidberg</b><div class="small secondary">2 referencias · falta 1</div></div></div>
{left}{side}</div>"""
    page(name, body, tip=tip)


def moment_list_side():
    side = f"""<div class="panel" style="display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<div class="spread"><h3>Vídeo del momento</h3><span class="small secondary">3 s antes y después</span></div>
{ctx_frame("«He'd better be.»")}
<div style="position:relative;height:6px;border-radius:3px;background:var(--border)"><div style="position:absolute;left:47%;width:13%;top:0;bottom:0;background:{ACCENT};opacity:.45;border-radius:3px"></div><div style="position:absolute;left:0;width:30%;top:0;bottom:0;background:{ACCENT};border-radius:3px"></div></div>
<div class="row" style="gap:8px">{btn("Pausa", "primary", "stop", "#0A0A08")}{btn("Repetir la frase", "compact", "undo")}<span class="grow"></span>{btn("Abrir en mi reproductor", "compact", "external")}</div>
<div class="spread" style="margin-top:4px"><b style="font-weight:600">Otras frases de este momento</b><span class="small secondary">4 frases · 8:03–8:10</span></div>
<div style="display:flex;flex-direction:column;gap:6px;overflow:hidden">{moment_rows_list()}</div></div>"""
    voices_moment_page("164-voces-A-frases-del-momento", side,
                       "Las frases de esos segundos se pueden asignar ahí mismo: ▶ lleva el vídeo a cada una.")


def moment_bar_side():
    segs = ""
    for left, width, label, sample in [(8, 34, "Are you ready…", False), (47, 13, "He'd better be.", True), (62, 33, "That's what we pay him…", False)]:
        col = ACCENT if sample else TEAL
        segs += (f'<div style="position:absolute;left:{left}%;width:{width}%;top:0;height:22px;border-radius:5px;background:{col};opacity:{.9 if sample else .55};'
                 f'font-size:11px;color:#0A0A08;padding:3px 6px;overflow:hidden;white-space:nowrap">{label}</div>')
    side = f"""<div class="panel" style="display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<div class="spread"><h3>Vídeo del momento</h3><span class="small secondary">3 s antes y después</span></div>
{ctx_frame("«Are you ready to get down, get funky with us?»")}
<div style="position:relative;height:22px;margin-top:4px">{segs}<div style="position:absolute;left:20%;top:-4px;bottom:-4px;width:2px;background:#fff"></div></div>
<div class="spread small secondary"><span>8:03</span><span>las frases del momento: clic para elegir una</span><span>8:10</span></div>
<div class="row" style="gap:8px">{btn("Pausa", "primary", "stop", "#0A0A08")}{btn("Repetir la frase", "compact", "undo")}<span class="grow"></span>{btn("Abrir en mi reproductor", "compact", "external")}</div>
<div class="panel raised" style="padding:10px 12px;border-color:{TEAL}"><div class="spread"><b style="font-weight:600">«Are you ready to get down, get funky with us?»</b><span class="small secondary">8:03.7 · 2,4 s</span></div>
{chips()}</div>
<div class="small muted" style="margin-top:auto">Cada frase de esos segundos es un tramo de la barra; al pulsar uno, el vídeo salta a ella y debajo se contesta quién la dice.</div></div>"""
    voices_moment_page("164-voces-B-frases-en-la-barra", side,
                       "Las frases del momento son tramos de la barra del vídeo; uno elegido se contesta debajo.")


moment_list_side()
moment_bar_side()


# ================================================================= 165 · one sample at a time (my check of `n2.13`)
def answers_row(names=("Bender", "Zoidberg"), big=False, suggestion=False):
    size = "font-size:16px;padding:10px 16px" if big else ""
    if suggestion:
        items = [f"✓ Es {names[0]}", f"Es {names[0]}, con ruido", "No está claro", "✕ No"]
    else:
        items = list(names) + ["+ Otro personaje", "No está en la lista", "Varias voces o no está claro"]
    keys = "1234567"
    out = "".join(f'<span class="btn" style="{size}"><span class="small muted" style="margin-right:6px">{keys[i]}</span>{t}</span>' for i, t in enumerate(items))
    return f'<div class="row" style="gap:8px;flex-wrap:wrap">{out}</div>'


def progress_strip(done, total):
    pct = int(done * 100 / total)
    return (f'<div class="spread small secondary"><span>Sugerencias de Bender · {done} de {total}</span><span>{btn("Saltar", "compact")} {btn("Anterior", "compact", "chevl")}</span></div>'
            f'<div style="height:4px;border-radius:2px;background:var(--border);margin-top:6px"><div style="width:{pct}%;height:4px;border-radius:2px;background:{ACCENT}"></div></div>')


def one_card(text, src):
    return f"""<div class="panel raised" style="padding:22px 24px;border-color:var(--accent)">
<div class="row" style="gap:16px;align-items:flex-start">{play(48)}<div style="flex:1">
<div style="font-weight:600;font-size:22px">«{text}»</div><div class="secondary" style="margin-top:4px">{src}</div>
<div class="row" style="gap:8px;margin-top:6px">{pill("Muy parecida", "info")}</div></div></div>
<div style="margin-top:18px">{answers_row(big=True, suggestion=True)}</div>
<div class="small muted" style="margin-top:12px">Teclas 1–4 para contestar · → saltar · ← anterior. Tras contestar, la siguiente aparece en este mismo sitio.</div></div>"""


def ctx_list(compact=False):
    out = ""
    for t, text, sample in [("14:21.3", "Out of my ways, Kwisatz Hatteraxes.", False), ("14:24.4", "Whoa!", False),
                            ("14:25.2", "Fellas up, coffee jerk.", True)]:
        if sample:
            out += (f'<div class="panel raised tight" style="border-color:var(--accent);padding:8px 10px"><div class="spread"><b style="font-weight:600">«{text}»</b>'
                    f'<span class="small" style="color:{ACCENT}">la muestra · se contesta arriba</span></div><div class="small secondary">{t}</div></div>')
        else:
            names = "".join(f'<span class="btn compact">{n}</span>' for n in ("Bender", "Zoidberg", "+ Otro", "No está", "Varias"))
            out += (f'<div class="panel raised tight" style="padding:8px 10px"><div class="row" style="gap:10px">{play(26)}<div style="flex:1">'
                    f'<div class="spread"><b style="font-weight:600">«{text}»</b><span class="small secondary">{t}</span></div>'
                    f'<div class="row" style="gap:5px;margin-top:6px;flex-wrap:wrap">{names}</div></div></div></div>')
    return out


def voices_one_page(name, center, right, tip, cols="230px 1fr 560px"):
    body = banner("Voces", composer=True, library=196)
    chars = f"""<div class="panel" style="padding:14px"><h3>Voces</h3><div class="small muted" style="margin:12px 0 6px">PERSONAJES</div>
<div class="panel raised tight" style="border-color:var(--accent)"><b style="font-weight:600">Bender</b><div class="small secondary">23 referencias · automática</div><div class="small" style="color:{OK}">✓ Reconocido · 66 %</div></div>
<div class="panel raised tight" style="margin-top:6px"><b style="font-weight:600">Zoidberg</b><div class="small secondary">6 referencias</div></div></div>"""
    body += f'<div style="display:grid;grid-template-columns:{cols};gap:14px;flex:1;min-height:0">{chars}{center}{right}</div>'
    page(name, body, tip=tip)


def voices_one_a():
    center = f"""<div class="panel" style="display:flex;flex-direction:column;gap:14px;min-height:0">
<div class="row" style="gap:10px"><h2 style="font-size:22px">Bender</h2>{pill("✓ 23 referencias", "ok")}</div>
{progress_strip(3, 54)}
{one_card("Fellas up, coffee jerk.", "Futurama.S09E07 · 14:25 · 1,5 s")}
<div class="small secondary">Hecho: «I won't speak.» → No está en la lista · <span class="link">Deshacer</span></div>
<div class="small muted" style="margin-top:auto">23 referencias · <span class="link">Mostrar</span></div></div>"""
    frame = ctx_frame("«Fellas up, coffee jerk.»")
    right = f"""<div class="panel" style="display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<div class="spread"><h3>Vídeo del momento</h3><span class="small secondary">3 s antes y después</span></div>{frame}
<div class="row" style="gap:8px">{btn("Pausa", "primary", "stop", "#0A0A08")}{btn("Repetir la frase", "compact", "undo")}<span class="grow"></span>{btn("Abrir en mi reproductor", "compact", "external")}</div>
<div class="spread" style="margin-top:4px"><b style="font-weight:600">Otras frases de este momento</b><span class="small secondary">solo frases que no son la muestra</span></div>
{ctx_list()}</div>"""
    voices_one_page("165-voces-A-una-a-una", center, right,
                    "Una muestra cada vez, en el mismo sitio: contestar trae la siguiente sin mover nada; las teclas 1–4 contestan.")


def voices_one_b():
    frame = ctx_frame("«Fellas up, coffee jerk.»")
    center = f"""<div class="panel" style="display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="row" style="gap:10px"><h2 style="font-size:22px">Bender</h2>{pill("✓ 23 referencias", "ok")}</div>
{progress_strip(3, 54)}
<div style="display:grid;grid-template-columns:1.1fr 1fr;gap:16px">
<div>{frame}<div class="row" style="gap:8px;margin-top:8px">{btn("Pausa", "primary", "stop", "#0A0A08")}{btn("Repetir la frase", "compact", "undo")}{btn("Abrir en mi reproductor", "compact", "external")}</div></div>
<div style="display:flex;flex-direction:column;gap:10px"><div style="font-weight:600;font-size:22px">«Fellas up, coffee jerk.»</div>
<div class="secondary">Futurama.S09E07 · 14:25 · 1,5 s</div><div>{pill("Muy parecida", "info")}</div>
{answers_row(big=True, suggestion=True)}
<div class="small muted">Teclas 1–4 · → saltar · ← anterior</div></div></div>
<details open><summary style="font-weight:600;cursor:pointer">Otras frases de este momento (2) · por si el personaje habla en otra</summary>
<div style="display:flex;flex-direction:column;gap:6px;margin-top:8px">{ctx_list()}</div></details></div>"""
    voices_one_page("165-voces-B-todo-en-uno", center, "", "Una muestra cada vez con su vídeo al lado; las otras frases del momento debajo, plegables.",
                    cols="230px 1fr")


voices_one_a()
voices_one_b()


def voices_one_b2():
    frame = ctx_frame("«Fellas up, coffee jerk.»")
    rows = ""
    keys = "1234"
    for t, text, kind in [("14:21.3", "Out of my ways, Kwisatz Hatteraxes.", "ctx"), ("14:24.4", "Whoa!", "ctx"),
                          ("14:25.2", "Fellas up, coffee jerk.", "sample"), ("14:27.9", "Let's go, meatbags.", "done")]:
        if kind == "sample":
            answers = "".join(f'<span class="btn" style="font-size:15px;padding:8px 14px"><span class="small muted" style="margin-right:6px">{keys[i]}</span>{a}</span>'
                              for i, a in enumerate(["✓ Es Bender", "Es Bender, con ruido", "No está claro", "✕ No"]))
            rows += (f'<div class="panel raised" style="padding:12px 14px;border-color:var(--accent);background:var(--selected-soft)">'
                     f'<div class="row" style="gap:12px;align-items:flex-start">{play(34)}<div style="flex:1">'
                     f'<div class="spread"><b style="font-weight:600;font-size:18px">«{text}»</b><span class="row" style="gap:8px">{pill("Muy parecida", "info")}'
                     f'<span class="small" style="color:{ACCENT}">la sugerencia · {t}</span></span></div>'
                     f'<div class="row" style="gap:8px;margin-top:10px;flex-wrap:wrap">{answers}</div>'
                     f'<div class="small muted" style="margin-top:6px">Teclas 1–4 · al contestarla llega la siguiente sugerencia</div></div></div></div>')
        else:
            ans = "Bender" if kind == "done" else ""
            chips_html = "".join(f'<span class="btn compact"{" style=border-color:#69DA9B;color:#69DA9B" if c == ans else ""}>{("✓ " if c == ans else "") + c}</span>'
                                 for c in ("Bender", "Zoidberg", "+ Otro personaje", "No es de la lista", "Varias voces"))
            rows += (f'<div class="panel raised" style="padding:8px 14px"><div class="row" style="gap:12px">{play(28)}<div style="flex:1">'
                     f'<div class="spread"><span style="font-weight:600">«{text}»</span><span class="small secondary">{t}</span></div>'
                     f'<div class="row" style="gap:6px;margin-top:6px;flex-wrap:wrap"><span class="small secondary">¿Quién habla?</span>{chips_html}</div></div></div></div>')
    center = f"""<div class="panel" style="display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="row" style="gap:10px"><h2 style="font-size:22px">Bender</h2>{pill("✓ 23 referencias", "ok")}</div>
{progress_strip(3, 54)}
<div style="display:grid;grid-template-columns:600px 1fr;gap:18px;align-items:start;min-height:0">
<div>{frame}<div class="row" style="gap:8px;margin-top:8px">{btn("Pausa", "primary", "stop", "#0A0A08")}{btn("Repetir la sugerencia", "compact", "undo")}{btn("Abrir en mi reproductor", "compact", "external")}</div>
<div class="small secondary" style="margin-top:10px">Hecho: «I won't speak.» → No · <span class="link">Deshacer</span></div></div>
<div style="display:flex;flex-direction:column;gap:6px;min-height:0;overflow:hidden"><div class="spread"><b style="font-weight:600">Este momento · 14:22–14:29</b><span class="small secondary">4 frases, en orden</span></div>
{rows}</div></div></div>"""
    voices_one_page("165-voces-B2-un-solo-sitio", center, "", "El momento es una sola lista: la sugerencia resaltada con sus teclas y las otras frases con los mismos botones.",
                    cols="230px 1fr")


voices_one_b2()


# ================================================================= 166 · clips per character in Extracción's tile (my check of `n2.18`)
FUT_CHARS = [("Bender", 412, 1388, ACCENT), ("Zoiberg", 113, 642, TEAL)]


def fut_banner(on):
    state = pill("1 fuente") + " " + pill("● Extrayendo 41 de 158", "info")
    return f"""<div class="back" style="margin-bottom:8px">← Proyectos</div>
<div class="panel hero" style="padding:10px 18px"><div class="spread"><div class="row" style="gap:16px">
<div class="cover c-blue" style="width:58px;height:58px;font-size:22px">FU</div><div><h2 style="font-size:22px">Futurama</h2>
<div class="small secondary" style="margin:2px 0 5px">Creado ayer · Biblioteca\\Futurama · Mordhau +1 · 9,6 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{btn("Pausar", "", "stop")}{btn("Cancelar", "danger", "x")}</div></div></div>
{tabs_html(on, True, 3044)}"""


def tile_published(variant):
    total = sum(c[1] for c in FUT_CHARS)
    if variant == "A":
        right = "".join(f'<div class="spread small" style="gap:10px"><span class="secondary">{n}</span><b style="font-weight:600;color:{OK}">{p}</b></div>'
                        for n, p, _, _ in FUT_CHARS)
        inner = (f'<div class="spread" style="align-items:flex-start;gap:12px"><div><div class="label">CLIPS PUBLICADOS</div>'
                 f'<div class="v state-ok" style="font-size:24px;font-weight:700">{total}</div><div class="small secondary" style="margin-top:2px">Pasaron todos los controles</div></div>'
                 f'<div style="min-width:120px;border-left:1px solid var(--border);padding-left:12px;display:flex;flex-direction:column;gap:3px">{right}</div></div>')
    elif variant == "B":
        bars = "".join(f'<div style="flex:{p};height:6px;background:{col};border-radius:3px"></div>' for n, p, _, col in FUT_CHARS)
        legend = " · ".join(f'<span style="color:{col}">●</span> {n} {p}' for n, p, _, col in FUT_CHARS)
        inner = (f'<div class="label">CLIPS PUBLICADOS</div><div class="v state-ok" style="font-size:24px;font-weight:700">{total}</div>'
                 f'<div class="row" style="gap:2px;margin-top:6px">{bars}</div><div class="small secondary" style="margin-top:4px">{legend}</div>')
    else:
        chips = "".join(f'<span class="pill" style="font-size:12px">{n} <b style="font-weight:600;color:{OK}">{p}</b> <span class="muted">· {pe} pend.</span></span>'
                        for n, p, pe, _ in FUT_CHARS)
        inner = (f'<div class="spread" style="align-items:flex-start"><div><div class="label">CLIPS PUBLICADOS</div>'
                 f'<div class="v state-ok" style="font-size:24px;font-weight:700">{total}</div></div>'
                 f'<div style="display:flex;flex-direction:column;gap:4px;align-items:flex-end">{chips}</div></div>')
    return f'<div class="panel tight tile">{inner}</div>'


def extraction_tiles_166(variant):
    pending = sum(c[2] for c in FUT_CHARS)
    comp = (f'<div class="panel tight tile" style="border-color:#5b4fa0"><div class="label" style="color:{VIOLET}">COMPUESTAS</div>'
            f'<div class="v" style="font-size:24px;font-weight:700;color:{VIOLET}">208</div><div class="small secondary" style="margin-top:2px">Llegan pendientes</div></div>')
    cols = "1fr 1.6fr 1fr 1fr 1fr" if variant in "AC" else "repeat(5,1fr)"
    return (f'<div style="display:grid;grid-template-columns:{cols};gap:12px;margin-bottom:12px">'
            f'{tile("FUENTES EXTRAÍDAS", "41 de 158")}{tile_published(variant)}'
            f'{tile("POR REVISAR", f"{pending:,}".replace(",", "."), "warn", "Clips reales en la Biblioteca")}'
            f'{tile("TIEMPO RESTANTE · LLEVAS 38 MIN", "1 h 52 min")}{comp}</div>')


def extraction_166(variant, name, tip):
    body = fut_banner("Extracción") + extraction_tiles_166(variant)
    rows = "".join(src_row(c, d, cu, n) for c, d, cu, n in [
        ("Futurama.S03E01 · A Tale of Two Santas", 4, -1, "9 publicados · 31 pendientes"),
        ("Futurama.S03E02 · The Luck of the Fryrish", 2, 2, "Limpiando ruido · 64 %"),
        ("Futurama.S03E03 · The Cyber House Rules", 1, -1, "En cola")])
    body += f'<div style="display:flex;flex-direction:column;gap:8px">{rows}</div>'
    page(name, body, tip=tip, status="CrossVoice Clipper · Extrayendo Futurama")


extraction_166("A", "166-extraccion-A-columna-en-la-tarjeta", "Los clips publicados de cada personaje, a la derecha dentro de la misma tarjeta.")
extraction_166("B", "166-extraccion-B-barra-repartida", "Una barra repartida por personaje bajo el total, con su leyenda.")
extraction_166("C", "166-extraccion-C-chips-con-pendientes", "Una etiqueta por personaje a la derecha, con sus publicados y sus pendientes.")


# ================================================================= 167 · «Cobertura» without scrolling (my check of `n2.18`)
COV_CATS = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl", "retreat", "hold", "hello", "follow", "battle",
            "respect", "goodbye", "cry", "scream"]
COV = {"Bender": [171, 88, 40, 210, 35, 52, 12, 30, 61, 44, 18, 73, 29, 66, 21, 38, 0, 9],
       "Zoiberg": [22, 9, 14, 31, 3, 18, 40, 6, 12, 4, 2, 28, 5, 3, 7, 19, 11, 26]}
COMPOSED = {"Bender": [34, 20, 8, 34, 3, 14, 0, 1, 6, 16, 14, 2, 3, 13, 14, 5, 0, 0],
            "Zoiberg": [0, 0, 2, 13, 0, 7, 0, 0, 0, 0, 0, 17, 0, 0, 3, 13, 0, 0]}


def cov_page(name, content, tip):
    body = banner("Biblioteca", composer=True, library=3044)
    body += f"""<div style="display:grid;grid-template-columns:1fr 420px;gap:16px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
<div class="spread"><div class="seg"><span>Clips</span><span class="on">Cobertura</span></div>
<span class="small secondary">Clips reales · <span style="color:{VIOLET}">+compuestas pendientes</span></span></div>{content}</div>
<div class="panel" style="display:flex;flex-direction:column;gap:8px"><div class="spread"><h3>Bender · insult</h3><span class="small secondary">210 reales · 34 compuestas</span></div>
<div class="small secondary">La lista de la celda elegida, como ahora.</div></div></div>"""
    page(name, body, tip=tip)


def heat(v, top):
    a = 0.08 + 0.5 * min(1, v / top) if v else 0
    return f"background:rgba(88,166,255,{a:.2f})"


def coverage_a():
    head = "<tr><th style='text-align:left'>Categoría</th>" + "".join(f"<th style='text-align:right'>{n}</th>" for n in COV) + "</tr>"
    rows = ""
    for i, cat in enumerate(COV_CATS):
        tds = ""
        for n in COV:
            r, c = COV[n][i], COMPOSED[n][i]
            cc = f' <span style="color:{VIOLET}">+{c}</span>' if c else ""
            sel = "box-shadow:inset 0 0 0 1px var(--accent);" if (n == "Bender" and cat == "insult") else ""
            tds += f'<td style="text-align:right;{sel}{heat(r, 210)}"><b style="font-weight:600">{r if r else "—"}</b>{cc}</td>'
        rows += f'<tr><td><span class="catchip">{cat}</span></td>{tds}</tr>'
    table = f'<div style="overflow:hidden"><table class="compact" style="width:100%">{head}{rows}</table></div>'
    cov_page("167-cobertura-A-categorias-en-filas", table + '<div class="small secondary">Categorías en filas y personajes en columnas: crece hacia abajo, nunca de lado.</div>',
             "Cobertura con las categorías en filas: los personajes son pocas columnas y no hace falta desplazarse de lado.")


def coverage_b():
    head = "<tr><th>Personaje</th>" + "".join(
        f'<th style="height:86px;vertical-align:bottom;padding:0 2px"><div style="transform:rotate(-55deg);transform-origin:left bottom;white-space:nowrap;width:18px;font-size:12px;font-weight:400" class="secondary">{c}</div></th>'
        for c in COV_CATS) + "</tr>"
    rows = ""
    for n in COV:
        tds = ""
        for i in range(len(COV_CATS)):
            r, c = COV[n][i], COMPOSED[n][i]
            sel = "box-shadow:inset 0 0 0 1px var(--accent);" if (n == "Bender" and COV_CATS[i] == "insult") else ""
            cc = f'<div style="color:{VIOLET};font-size:10px">+{c}</div>' if c else ""
            tds += f'<td style="text-align:center;padding:4px 2px;font-size:12px;{sel}{heat(r, 210)}"><b style="font-weight:600">{r if r else "—"}</b>{cc}</td>'
        rows += f'<tr><td style="font-weight:600">{n}</td>{tds}</tr>'
    table = f'<table class="compact" style="width:100%;table-layout:fixed">{head}{rows}</table>'
    cov_page("167-cobertura-B-compacta-con-calor", table + '<div class="small secondary">Encabezados inclinados, celdas estrechas y un color más intenso donde hay más clips: cabe entero.</div>',
             "Cobertura compacta: categorías inclinadas, celdas estrechas y un mapa de calor.")


def coverage_c():
    cards = ""
    for n in COV:
        chips = ""
        for i, cat in enumerate(COV_CATS):
            r, c = COV[n][i], COMPOSED[n][i]
            on = "border-color:var(--accent);" if (n == "Bender" and cat == "insult") else ""
            cc = f' <span style="color:{VIOLET}">+{c}</span>' if c else ""
            dim = "opacity:.45;" if not r and not c else ""
            chips += (f'<span style="display:inline-flex;gap:6px;align-items:baseline;padding:5px 9px;border:1px solid var(--border);border-radius:7px;{on}{dim}{heat(r, 210)}">'
                      f'<span class="secondary" style="font-size:12px">{cat}</span><b style="font-weight:600">{r}</b>{cc}</span>')
        cards += (f'<div class="panel raised" style="padding:10px 12px"><div class="spread"><b style="font-weight:600">{n}</b>'
                  f'<span class="small secondary">{sum(COV[n])} reales · <span style="color:{VIOLET}">{sum(COMPOSED[n])} compuestas</span></span></div>'
                  f'<div style="display:flex;flex-wrap:wrap;gap:6px;margin-top:8px">{chips}</div></div>')
    cov_page("167-cobertura-C-tarjeta-por-personaje", cards + '<div class="small secondary">Una tarjeta por personaje; sus categorías se reparten en líneas y nunca se salen.</div>',
             "Cobertura en tarjetas: una por personaje, con sus categorías como etiquetas que bajan de línea.")


coverage_a()
coverage_b()
coverage_c()


# ================================================================= 168 · the Compositor while the model works (my check of `n2.20`)
MONO_C = 'font-family:"Cascadia Mono",Consolas,monospace;font-size:12.5px;line-height:1.55'


def composer_wait_page(name, middle, tip):
    body = banner("Compositor", composer=True, library=3044)
    req = request_row(with_category=False).replace("Mando", "Bender").replace("Un chiste sobre el crío que no para de tocar botones", "Compose a funny joke")
    body += f"""<div style="display:flex;gap:16px;flex:1;min-height:0">
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
<div class="spread"><div><h3>Pedir frases al modelo local</h3><div class="small secondary" style="margin-top:2px">Propone frases hechas solo de tramos que el personaje dijo.
Todo pasa en tu equipo.</div></div>{comp("Se guardan como compuestas")}</div>
{req}
{middle}</div>
{vocab_panel_cuttable(330).replace("Mando", "Bender")}</div>"""
    page(name, body, tip=tip)


def wait_header(stage_text):
    return (f'<div class="spread"><h3>Propuestas</h3><span class="small secondary">Qwen4-35B-A3B · {btn("Más", "compact", "shuffle")}</span></div>'
            f'<div class="spread small"><span style="color:{ACCENT}">● {stage_text}</span><span class="secondary">Ronda 2 de 6 · 0:41 · 4 de 50 buenas</span></div>'
            f'<div class="bar"><i style="width:36%"></i></div>')


def composer_wait_a():
    lines = [("secondary", "Ronda 1 · pidiendo 6 frases con su idea…"),
             ("", "idea: Bender pretends to care about humans, then admits he only wants their wallets."),
             ("", "  «I love you, meatbags, now hand over your wallets.»  → revisión 8/10 · «buena: preparación y remate claros»"),
             ("", "idea: Bender's ego: he is the greatest, even at failing."),
             ("muted", "  «bite my shiny metal ass, i'm great»  → fuera: tramo repetido"),
             ("", "  «I'm 40 % genius, and that's being modest.»  → revisión 7/10"),
             ("", "idea: Bender on work ethic."),
             ("warn", "  «Work, no, now let's get drunk.»  → revisión 4/10 · «tiene sentido pero no es chiste»"),
             ("secondary", "Ronda 2 · pidiendo 6 frases más…"),
             ("", "idea: Bender insults Fry's intelligence with false sympathy."),
             (ACCENT, "  ▌")]
    rows = ""
    for kind, text in lines:
        color = {"secondary": SECONDARY, "muted": MUTED, "warn": WARN, "": TEXT}.get(kind, kind)
        rows += f'<div style="color:{color};white-space:pre-wrap">{text}</div>'
    console = (f'<div class="panel" style="background:#0d0d12;padding:12px 14px;{MONO_C};overflow:hidden;flex:1;min-height:0">'
               f'<div class="spread" style="margin-bottom:6px;font-family:inherit"><b style="font-weight:600;font-family:Noto Sans">Modelo local · en directo</b>'
               f'<span class="small secondary" style="font-family:Noto Sans">las razones del modelo, en inglés</span></div>{rows}</div>')
    middle = wait_header("Escribiendo la ronda 2") + console
    composer_wait_page("168-compositor-A-consola-en-directo", middle,
                       "Mientras el modelo trabaja, su consola en directo: cada idea, cada frase y su nota, como «Ver el modelo» en Extracción.")


def composer_wait_b():
    def cand(text, state, note, on=False, dim=False):
        col = {"good": OK, "low": WARN, "out": MUTED, "wait": ACCENT}[state]
        label = {"good": "buena", "low": "baja", "out": "fuera", "wait": "revisando…"}[state]
        style = "opacity:.55;" if dim else ""
        border = "border-color:#2e6b4a;" if on else ""
        return (f'<div class="proposal" style="{style}{border}"><div style="font-size:16px">{text}</div>'
                f'<div class="spread"><span class="small secondary">{note}</span><span class="small" style="color:{col}">● {label}</span></div></div>')
    cards = (cand("«I love you, meatbags, now hand over your wallets.»", "good", "8/10 · preparación y remate claros", True)
             + cand("«I'm 40 % genius, and that's being modest.»", "good", "7/10 · encaja con su ego", True)
             + cand("«Work, no, now let's get drunk.»", "low", "4/10 · tiene sentido pero no es chiste", dim=True)
             + cand("«Hey Fry, I feel so sorry for your brain.»", "wait", "idea: falsa compasión por Fry"))
    middle = wait_header("Revisando la ronda 2") + f'<div style="display:flex;flex-direction:column;gap:8px;overflow:hidden">{cards}</div>' + \
        f'<div class="small muted">Las propuestas aparecen según llegan; las buenas se quedan, las bajas se apagan. <span class="link">Ver el modelo</span></div>'
    composer_wait_page("168-compositor-B-propuestas-segun-llegan", middle,
                       "Las propuestas van apareciendo mientras el modelo escribe y las revisa: las buenas se quedan, las bajas se apagan.")


def composer_wait_c():
    steps = [("Ideas", "6", True), ("Frases", "6", True), ("Revisión", "4 de 6", False), ("Ronda 3", "", False)]
    chips = ""
    for label, n, done in steps:
        col = OK if done else (ACCENT if n else MUTED)
        mark = "✓" if done else ("●" if n else "○")
        chips += (f'<div style="flex:1;border-top:3px solid {col};padding-top:6px"><span style="color:{col}">{mark} {label}</span>'
                  f'<span class="small secondary"> {n}</span></div>')
    last = (f'<div class="panel raised" style="padding:10px 12px"><div class="small secondary">Lo último</div>'
            f'<div style="margin-top:4px">«I’m 40 % genius, and that’s being modest.»</div>'
            f'<div class="small" style="color:{OK};margin-top:2px">revisión 7/10 · buena</div></div>')
    stats = (f'<div class="row" style="gap:10px">'
             + "".join(f'<div class="panel tight tile" style="flex:1"><div class="label">{k}</div><div class="v" style="font-size:20px;font-weight:700;color:{c}">{v}</div></div>'
                       for k, v, c in [("BUENAS", "4", OK), ("BAJAS", "3", WARN), ("FUERA", "5", MUTED), ("TIEMPO", "0:41", TEXT)])
             + '</div>')
    middle = wait_header("Ronda 2 de 6") + f'<div class="row" style="gap:10px">{chips}</div>' + stats + last + \
        '<div class="small muted">El detalle completo, con cada idea y su nota, en <span class="link">Ver el modelo</span>.</div>'
    composer_wait_page("168-compositor-C-resumen-por-etapas", middle,
                       "Un resumen en directo: la etapa de la ronda, cuántas van buenas, bajas o fuera, y la última frase revisada.")


composer_wait_a()
composer_wait_b()
composer_wait_c()


# ================================================================= 169 · the inventory shows what can be used (my check of `n2.22`)
# Typing «thank» gives «0 piezas · falta 1 palabra»: Bender only said it in fluent speech, while the panel lists
# 1,588 words, most of them grey. Three ways to show first what a line can be built from.
RUNS_169 = [("Thank you.", 2, 0.6), ("Thanks, sucker.", 2, 0.9), ("Wait, I know.", 3, 1.3), ("I know these guys.", 4, 1.2),
            ("Bite my shiny metal ass.", 5, 1.4), ("They look just like you, Fry.", 6, 1.8),
            ("Calculon's gonna kill us for sure.", 6, 2.1), ("I don't know, and I don't care.", 8, 1.8),
            ("Hey, Fry, want to see a picture?", 7, 1.6), ("He blew all his money on instant lottery tickets.", 9, 2.6)]
WORDS_169 = ["ass", "baby", "beer", "bite", "boss", "cash", "care", "Fry", "gonna", "guys", "hey", "I", "kill", "know", "meatbag",
             "metal", "money", "my", "nope", "picture", "shiny", "sucker", "sure", "thanks", "wait", "you"]
GREY_169 = ["thank", "about", "always", "anything", "because", "better", "breakfast", "cabbage", "candelabra", "dumpster", "every"]


def add_btn():
    return f'<span class="pb" style="width:26px;height:26px">{ic("plus" if "plus" in P else "puzzle", ACCENT, 13)}</span>'


def run_row(text, words, secs, hit=None):
    shown = text if not hit else text.replace(hit, f'<b style="color:{ACCENT}">{hit}</b>', 1)
    return (f'<div class="spread" style="padding:5px 8px;border:1px solid var(--border);border-radius:7px;background:var(--raised)">'
            f'<span>«{shown}»<span class="small muted"> · {f'{secs:.1f}'.replace('.', ',')} s</span></span>'
            f'<span class="row" style="gap:6px">{play(26)}{add_btn()}</span></div>')


def line_169(missing_row):
    return f"""<div class="spread"><div><h3>Escribir la frase</h3><div class="small secondary" style="margin-top:2px">Se monta con tramos que Bender dijo entre pausas.</div></div>{comp("Se guarda como compuesta")}</div>
<div><div class="label">Frase</div><div class="row" style="gap:10px"><div class="lineinput" style="flex:1"><span class="w miss">thank</span> <span class="w a">you</span><span class="caret"></span></div>
{btn("Montar", "accent-outline", "puzzle")}</div>
<div class="row small" style="gap:8px;margin-top:8px;color:{ERR}">{ic("alert", ERR, 14)}1 pieza · falta 1 palabra</div></div>
<div class="spread"><h3>Piezas</h3><span class="small secondary">Las flechas cambian de toma; ▶ escucha la pieza sola</span></div>
<div style="display:flex;flex-direction:column;gap:6px">{missing_row}
<div class="piece"><span class="n" style="background:{ACCENT}">2</span><div><div style="font-weight:600">«you»</div><div class="small secondary">S02E04 · de «Thank you.»</div></div>
<div class="row" style="gap:12px">{take_html(14)}{play(28)}</div></div></div>"""


def missing_plain():
    return (f'<div class="piece" style="border-color:#6b3434;border-style:dashed;background:#1C1213"><span class="n" style="background:{ERR}">!</span>'
            f'<div><div class="row" style="gap:8px;font-weight:600;color:{ERR}">{ic("alert", ERR, 14)}«thank»: Bender no la dijo entre pausas</div>'
            f'<div class="small secondary">A la derecha, los tramos que la contienen.</div></div><span></span></div>')


def missing_with_swaps():
    swaps = "".join(f'<span class="row" style="gap:6px;border:1px solid var(--border);border-radius:6px;padding:3px 4px 3px 10px;background:var(--surface)">'
                    f'«{t}» {play(22)}<span class="link small">Usar</span></span>' for t in ("Thank you.", "Thanks, sucker."))
    return (f'<div class="piece" style="border-color:#6b3434;border-style:dashed;background:#1C1213;align-items:start"><span class="n" style="background:{ERR}">!</span>'
            f'<div><div class="row" style="gap:8px;font-weight:600;color:{ERR}">{ic("alert", ERR, 14)}«thank»: Bender no la dijo entre pausas</div>'
            f'<div class="small secondary" style="margin:4px 0 6px">Sí la dijo dentro de estos tramos. «Usar» cambia «thank you» por el tramo entero:</div>'
            f'<div class="row" style="gap:8px;flex-wrap:wrap">{swaps}</div></div><span></span></div>')


def composer_169_page(name, missing_row, panel, tip):
    body = banner("Compositor", composer=True, library=3044)
    body += f"""<div style="display:flex;gap:16px;flex:1;min-height:0">
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">
{line_169(missing_row)}
<div class="spread" style="margin-top:auto">{btn("Volver a las propuestas", "ghost", "chevl")}
<div class="row" style="gap:10px"><span class="small muted">Se guarda pendiente y sin categoría</span>{btn("Escuchar", "", "play")}{btn_off("A la Biblioteca", "save")}</div></div></div>
{panel}</div>"""
    body = (body.replace(">Mandalorian<", ">Futurama<").replace(">MA<", ">FU<")
            .replace("Biblioteca\\Mandalorian · Game communication · 1,6 GB", "Biblioteca\\Futurama · Game communication · 38 GB")
            .replace("2 fuentes", "12 fuentes"))
    page(name, body, tip=tip, status="CrossVoice Clipper · Futurama")


def inv_head(sub):
    return f'<div><h3>Inventario de Bender</h3><div class="small secondary" style="margin-top:2px">{sub}</div></div>'


def toggle(text, on=False):
    knob = (f'<span style="width:30px;height:16px;border-radius:8px;background:{ACCENT if on else "var(--border)"};position:relative;display:inline-block;flex:none">'
            f'<i style="position:absolute;top:2px;{"right" if on else "left"}:2px;width:12px;height:12px;border-radius:50%;background:#fff"></i></span>')
    return f'<div class="row small secondary" style="gap:8px">{knob}{text}</div>'


def inventory_a():
    runs = "".join(run_row(*r) for r in RUNS_169[:9])
    panel = f"""<div class="panel" style="width:420px;display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
{inv_head("Solo lo que se puede montar: 882 frases enteras, 2.707 tramos")}
<div class="seg" style="align-self:flex-start"><span class="on">Frases 2.707</span><span>Palabras 412</span></div>
<div class="search">{ic("search", MUTED, 14)}Buscar en las frases</div>
<div class="spread small secondary"><span>Ordenar: <b style="color:{TEXT}">más cortas primero</b> · más largas · A–Z</span></div>
<div style="display:flex;flex-direction:column;gap:6px;overflow:hidden">{runs}</div>
<div style="margin-top:auto;border-top:1px solid var(--border);padding-top:8px">{toggle("Mostrar también las 1.176 palabras que solo dijo en habla seguida")}</div></div>"""
    composer_169_page("169-inventario-A-frases-y-palabras", missing_with_swaps(), panel,
                      "El inventario enseña solo lo que se puede montar: frases o palabras, con ▶ y + para añadirlas a la frase.")


def inventory_b():
    hits = "".join(run_row(t, w, s, hit="Thank") for t, w, s in RUNS_169[:2])
    more = "".join(run_row(*r) for r in RUNS_169[2:7])
    panel = f"""<div class="panel" style="width:420px;display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
{inv_head("882 frases enteras · 2.707 tramos · 412 palabras sueltas")}
<div class="search" style="border-color:{ACCENT}">{ic("search", MUTED, 14)}thank<span class="caret"></span></div>
<div class="panel raised" style="padding:10px 12px;border-color:#6b5a2e;background:#1d1a12">
<div class="row small" style="gap:6px;color:{WARN}">{ic("alert", WARN, 13)}«thank» no se puede cortar sola: Bender la dijo en habla seguida</div>
<div class="small secondary" style="margin-top:4px">Estos tramos la contienen y sí se pueden usar:</div>
<div style="display:flex;flex-direction:column;gap:6px;margin-top:8px">{hits}</div></div>
<div class="small secondary">Sigue la frase que escribes: busca la palabra que falta o la que está bajo el cursor.</div>
<div class="label" style="margin-top:4px">Otras frases enteras de Bender</div>
<div style="display:flex;flex-direction:column;gap:6px;overflow:hidden">{more}</div></div>"""
    composer_169_page("169-inventario-B-sigue-a-la-frase", missing_plain(), panel,
                      "El panel sigue a la frase: si falta una palabra, enseña los tramos que la contienen, listos para escuchar y añadir.")


def inventory_c():
    def group(title, n, content):
        return (f'<div><div class="spread"><span class="label" style="margin:0">{title}</span><span class="small muted">{n}</span></div>'
                f'<div style="margin-top:6px">{content}</div></div>')
    whole = "".join(f'<span style="border-color:#2e6b4a">{t}</span>' for t, *_ in RUNS_169[:6])
    pieces = "".join(f'<span>{t}</span>' for t in ("bite my", "shiny metal ass", "I know", "for sure", "just like you", "want to see", "hey Fry", "no way"))
    words = "".join(f'<span>{w}</span>' for w in WORDS_169)
    grey = "".join(f'<span style="border-style:dashed;color:{MUTED}">{w}</span>' for w in GREY_169[:6])
    pop = (f'<div class="panel raised" style="position:absolute;left:24px;right:24px;bottom:64px;padding:10px 12px;box-shadow:0 8px 24px #000a">'
           f'<div class="small secondary">«thank» la dijo dentro de:</div><div style="display:flex;flex-direction:column;gap:6px;margin-top:6px">'
           + "".join(run_row(t, w, s, hit="Thank") for t, w, s in RUNS_169[:2]) + '</div></div>')
    panel = f"""<div class="panel" style="width:420px;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden;position:relative">
{inv_head("Lo que se puede montar, de lo más largo a lo más corto")}
<div class="search">{ic("search", MUTED, 14)}Buscar una palabra o una frase</div>
<div class="vocab" style="display:flex;flex-direction:column;gap:12px;overflow:hidden">
{group("Frases enteras", "882", whole)}
{group("Tramos", "1.825", pieces)}
{group("Palabras sueltas", "412", words)}</div>
<div style="margin-top:auto;border-top:1px solid var(--border);padding-top:8px" class="vocab">
<div class="small secondary" style="margin-bottom:6px">Solo en habla seguida (1.176): al pulsar una, sus tramos</div>{grey}<span style="border:none;color:{ACCENT}">ver todas</span></div>
{pop}</div>"""
    composer_169_page("169-inventario-C-por-tamano", missing_plain(), panel,
                      "Un clic añade una frase, un tramo o una palabra a la frase; las palabras grises abren los tramos que las contienen.")


inventory_a()
inventory_b()
inventory_c()


# ================================================================= 170 · files that leave a watched folder (my check of `n2.22`)
# «Rick and Morty» watches one folder; I moved seasons 7–9 out of it. The project keeps its own copy of their audio, so they stay
# «Listos», and the only way out is removing the whole source. Three ways to see what left the folder, choose what to do with it,
# and leave out a file or a season without touching the rest.
RM_EPS = [("S06E09", "22:10", "ok"), ("S06E10", "21:47", "ok"), ("S07E01", "21:58", "gone"), ("S07E02", "22:03", "gone"),
          ("S07E03", "21:40", "gone"), ("S07E04", "21:52", "gone"), ("S07E05", "22:01", "gone")]


def rm_banner():
    return f"""<div class="back" style="margin-bottom:8px">← Proyectos</div>
<div class="panel hero" style="padding:10px 18px"><div class="spread"><div class="row" style="gap:16px">
<div class="cover c-blue" style="width:58px;height:58px;font-size:22px">RM</div><div><h2 style="font-size:22px">Rick and Morty</h2>
<div class="small secondary" style="margin:2px 0 5px">Creado el 11 dic · Biblioteca\\Rick and Morty · Game communication · 21 GB</div><div class="row" style="gap:6px">{pill("1 fuente")} {pill("✓ Extracción terminada", "ok")}</div></div></div>
<div class="row"><span class="btn icon">{ic("dots")}</span></div></div></div>
{tabs_html("Fuentes", composer=True, library=4120).replace('Fuentes <span class="count">2</span>', 'Fuentes <span class="count">1</span>')}"""


def gone_pill():
    return f'<span class="pill" style="color:{WARN};border-color:#6b5a2e">Ya no está en la carpeta</span>'


def ok_pill():
    return f'<span class="pill ok">✓ Lista</span>'


def src_list_170(note):
    return f"""<div class="panel" style="width:330px;display:flex;flex-direction:column;gap:10px">
<div class="spread"><h3>Fuentes</h3>{btn("Añadir", "compact", "plus")}</div>
<div class="panel raised" style="border-color:{ACCENT};background:var(--selected-soft);padding:10px 12px">
<div class="row" style="gap:10px">{ic("folder" if "folder" in P else "puzzle", ACCENT, 18)}<div><div style="font-weight:600">Rick and Morty</div>
<div class="small secondary">Carpeta · 115 episodios · 41 h 12 min</div>{note}</div></div></div></div>"""


def ep_table(rows, extra_col=""):
    head = (f'<div class="row small secondary" style="padding:6px 10px;border-bottom:1px solid var(--border)">'
            f'<span style="width:200px">Episodio</span><span style="width:90px">Duración</span><span style="width:80px">Frases</span><span class="grow">Estado</span>{extra_col}</div>')
    return head + rows


def ep_row(name, dur, state, phrases, trailing="", dim=False):
    pillh = gone_pill() if state == "gone" else ok_pill() if state == "ok" else state
    style = f"opacity:.5;" if dim else ""
    return (f'<div class="row" style="padding:7px 10px;border-bottom:1px solid var(--border);{style}"><span style="width:200px;font-weight:600">{name}</span>'
            f'<span style="width:90px">{dur}</span><span style="width:80px" class="secondary">{phrases}</span><span class="grow">{pillh}</span>{trailing}</div>')


def sources_170_page(name, left, detail, tip, overlay=""):
    body = rm_banner() + f"""<div style="display:flex;gap:16px;flex:1;min-height:0">{left}
<div class="panel" style="flex:1;display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden">{detail}</div></div>"""
    page(name, body, tip=tip, status="CrossVoice Clipper · Rick and Morty", overlay=overlay)


def detail_head():
    return f"""<div class="spread"><div><h2 style="font-size:24px">Rick and Morty</h2>
<div class="small secondary" style="margin-top:2px">Carpeta · %USERPROFILE%\\Downloads\\Rick and Morty · 115 episodios</div></div>
<div class="row" style="gap:8px"><span class="pill ok">{ic("eye" if "eye" in P else "puzzle", OK, 13)} Vigilando la carpeta</span><span class="btn compact" style="color:{ERR};border-color:#6b3434">Quitar fuente</span></div></div>"""


def sources_170_a():
    note = f'<div class="small" style="color:{WARN};margin-top:4px">● 30 ya no están en la carpeta</div>'
    band = (f'<div class="panel raised" style="padding:10px 14px;border-color:#6b5a2e;background:#1d1a12"><div class="spread">'
            f'<div class="row" style="gap:10px">{ic("alert", WARN, 16)}<div><div style="font-weight:600">30 episodios ya no están en la carpeta</div>'
            f'<div class="small secondary">S07E01–S09E10. Clipper guarda su audio, así que siguen en el proyecto con sus frases y clips.</div></div></div>'
            f'{btn("Decidir qué hacer…", "accent-outline")}</div></div>')
    rows = "".join(ep_row(n, d, s, p, f'<span class="btn icon" style="width:28px;height:28px">{ic("dots")}</span>')
                   for (n, d, s), p in zip(RM_EPS, ["412", "389", "401", "377", "395", "420", "388"]))
    menu = (f'<div class="panel raised" style="position:absolute;right:44px;top:250px;width:340px;z-index:5;padding:6px;box-shadow:0 8px 24px #000a">'
            f'<div style="padding:7px 10px">Excluir este episodio del proyecto…</div>'
            f'<div style="padding:7px 10px;background:var(--selected-soft);border-radius:6px">Excluir la carpeta «Season 7» (10 episodios)…</div>'
            f'<div style="padding:7px 10px" class="secondary">Abrir la carpeta</div></div>')
    detail = detail_head() + band + '<div style="position:relative">' + ep_table(rows, '<span style="width:28px"></span>') + menu + '</div>'
    sources_170_page("170-fuera-A-aviso-y-menu", src_list_170(note), detail,
                     "Un aviso arriba cuenta lo que salió de la carpeta; «⋯» en un episodio lo excluye a él o a su subcarpeta entera.")


def dialog_170():
    def choice(title, sub, on=False):
        dot = f'<span style="width:16px;height:16px;border-radius:50%;border:2px solid {ACCENT if on else "var(--border)"};display:inline-flex;align-items:center;justify-content:center;flex:none">{"<i style=\"width:8px;height:8px;border-radius:50%;background:" + ACCENT + "\"></i>" if on else ""}</span>'
        return (f'<div class="row" style="gap:12px;align-items:flex-start;padding:12px 14px;border:1px solid {ACCENT if on else "var(--border)"};border-radius:8px;{"background:var(--selected-soft);" if on else ""}">'
                f'{dot}<div><div style="font-weight:600">{title}</div><div class="small secondary" style="margin-top:2px">{sub}</div></div></div>')
    return f"""<div class="modal-backdrop" style="position:fixed;inset:0;background:#000a;display:flex;align-items:center;justify-content:center">
<div class="panel" style="width:640px;padding:22px 24px;display:flex;flex-direction:column;gap:14px;background:var(--surface)">
<h3 style="font-size:20px">30 episodios ya no están en la carpeta</h3>
<div class="secondary">S07E01–S09E10 salieron de «Rick and Morty». Clipper aún guarda su audio. Tienen 11.840 frases, 612 clips (88 publicados) y 14 frases compuestas con piezas suyas.</div>
{choice("Mantenerlos en el proyecto", "Siguen como hasta ahora. Se marcan como fuera de la carpeta y no te lo vuelvo a preguntar.", True)}
{choice("Quitarlos del proyecto", "Se borran su copia de audio, sus frases y sus clips, también los publicados, y las compuestas que usan sus piezas. Tus referencias de voz de otros episodios no cambian. No se puede deshacer.")}
<div class="row" style="gap:10px;justify-content:flex-end">{btn("Cancelar", "ghost")}{btn("Aplicar", "primary")}</div></div></div>"""


def sources_170_b():
    note = f'<div class="small" style="color:{WARN};margin-top:4px">● 30 ya no están en la carpeta</div>'
    groups = ""
    for season, n, state, inc in [("Season 1", 11, "ok", True), ("Season 6", 10, "ok", True), ("Season 7", 10, "gone", True), ("Season 8", 10, "gone", True), ("Season 9", 10, "gone", True)]:
        check = (f'<span style="width:18px;height:18px;border-radius:4px;border:2px solid {ACCENT if inc else "var(--border)"};background:{ACCENT if inc else "transparent"};'
                 f'display:inline-flex;align-items:center;justify-content:center;color:#0A0A08;font-size:12px;font-weight:700">{"✓" if inc else ""}</span>')
        right = gone_pill() + "&nbsp;" + f'<span class="link small">Decidir…</span>' if state == "gone" else ok_pill()
        groups += (f'<div class="row" style="padding:9px 10px;border-bottom:1px solid var(--border);gap:12px">{check}{ic("chev", SECONDARY, 13)}'
                   f'<span style="font-weight:600;width:150px">{season}</span><span class="secondary" style="width:120px">{n} episodios</span><span class="grow">{right}</span></div>')
    open_rows = "".join(ep_row("&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;" + n, d, s, p) for (n, d, s), p in zip(RM_EPS[2:5], ["401", "377", "395"]))
    detail = detail_head() + \
        '<div class="small secondary">La casilla decide qué entra en el proyecto: quítala a un episodio o a una temporada para excluirlos sin tocar el resto.</div>' + \
        groups.replace('Season 7</span>', 'Season 7</span>', 1) + open_rows + \
        f'<div class="spread" style="margin-top:auto"><span class="small muted">Excluir no borra los archivos de tu carpeta.</span>{btn_off("Aplicar cambios", "check" if "check" in P else None)}</div>'
    sources_170_page("170-fuera-B-temporadas-con-casillas", src_list_170(note), detail,
                     "Los episodios se agrupan por subcarpeta; una casilla por temporada o episodio decide qué entra en el proyecto.")


def sources_170_c():
    chips = (f'<div class="seg" style="align-self:flex-start"><span>Todos 115</span><span>En la carpeta 85</span>'
             f'<span class="on" style="color:{WARN}">Ya no están 30</span><span>Excluidos 0</span></div>')
    def sel(on):
        return (f'<span style="width:18px;height:18px;border-radius:4px;border:2px solid {ACCENT if on else "var(--border)"};background:{ACCENT if on else "transparent"};'
                f'display:inline-flex;align-items:center;justify-content:center;color:#0A0A08;font-size:12px;font-weight:700;margin-right:10px">{"✓" if on else ""}</span>')
    rows = "".join(ep_row(sel(True) + n, d, s, p) for (n, d, s), p in zip(RM_EPS[2:], ["401", "377", "395", "420", "388"]))
    bulk = (f'<div class="panel raised" style="padding:10px 14px;display:flex;align-items:center;justify-content:space-between">'
            f'<span><b>30 seleccionados</b> <span class="secondary">· 11.840 frases · 612 clips · 14 compuestas</span></span>'
            f'<span class="row" style="gap:8px">{btn("Mantener y no avisar más", "")}{btn("Excluir del proyecto…", "")}<span class="btn" style="color:{ERR};border-color:#6b3434">Quitar del proyecto…</span></span></div>')
    detail = detail_head() + chips + ep_table(rows) + \
        '<div class="small secondary">Excluir: deja de usarlos y no los vuelve a copiar si vuelven a la carpeta; sus frases y clips se guardan. Quitar: los borra del proyecto.</div>' + bulk
    note = f'<div class="small" style="color:{WARN};margin-top:4px">● 30 ya no están en la carpeta</div>'
    sources_170_page("170-fuera-C-filtro-y-seleccion", src_list_170(note), detail,
                     "Un filtro «Ya no están» y la selección múltiple: mantener, excluir o quitar varios a la vez.")


def sources_170_dialog():
    note = f'<div class="small" style="color:{WARN};margin-top:4px">● 30 ya no están en la carpeta</div>'
    detail = detail_head() + ep_table("".join(ep_row(n, d, s, p) for (n, d, s), p in zip(RM_EPS, ["412", "389", "401", "377", "395", "420", "388"])))
    sources_170_page("170-fuera-dialogo-mantener-o-quitar", src_list_170(note), detail,
                     "Lo que salió de la carpeta se mantiene salvo que elijas quitarlo; nunca se borra solo.", overlay=dialog_170())


sources_170_a()
sources_170_dialog()
sources_170_b()
sources_170_c()

# ================================================================= 171 · the loose words by kind (my request after N2)
# In 169 A's «Palabras» the cuttable words come as one list; building a line piece by piece («like Lego») is easier when they are
# grouped by kind. Three ways to group them; the words are Bender's from 169, their kinds as a tagger would give them.
KINDS_171 = [("Nombres", ["ass", "baby", "beer", "boss", "cash", "Fry", "guys", "meatbag", "money", "picture", "sucker"]),
             ("Verbos", ["bite", "care", "gonna", "kill", "know", "wait", "want", "see"]),
             ("Adjetivos", ["metal", "shiny", "sure", "dumb"]),
             ("Pronombres", ["I", "me", "my", "you", "us", "it"]),
             ("Otras", ["hey", "nope", "thanks", "for", "just", "like"])]
KIND_COLOR_171 = {"Nombres": "#58A6FF", "Verbos": "#3FB98A", "Adjetivos": "#E7BF70", "Pronombres": "#B9A8FF", "Otras": MUTED}


def word_chip_171(w, kind=None):
    color = KIND_COLOR_171.get(kind) if kind else None
    style = f' style="border-color:{color};color:{color}"' if color and kind != "Otras" else ""
    return f'<span{style}>{w}</span>'


def words_panel_171(content, sub="Solo lo que se puede montar: 882 frases enteras, 2.707 tramos"):
    return f"""<div class="panel" style="width:420px;display:flex;flex-direction:column;gap:10px;min-height:0;overflow:hidden">
{inv_head(sub)}
<div class="seg" style="align-self:flex-start"><span>Frases 2.707</span><span class="on">Palabras 35</span></div>
<div class="search">{ic("search", MUTED, 14)}Buscar en las palabras</div>
{content}
<div style="margin-top:auto;border-top:1px solid var(--border);padding-top:8px">{toggle("Mostrar también las 1.176 palabras que solo dijo en habla seguida")}</div></div>"""


def kinds_a():
    groups = "".join(f'<div><div class="spread"><span class="label" style="margin:0">{k}</span><span class="small muted">{len(ws)}</span></div>'
                     f'<div class="vocab" style="margin-top:6px">{"".join(word_chip_171(w) for w in ws)}</div></div>' for k, ws in KINDS_171)
    content = f'<div style="display:flex;flex-direction:column;gap:12px;overflow:hidden">{groups}</div>'
    composer_169_page("171-palabras-A-secciones", missing_plain(), words_panel_171(content),
                      "Las palabras sueltas, agrupadas por tipo: nombres, verbos, adjetivos, pronombres y otras; un clic añade una a la frase.")


def kinds_b():
    chips = "".join(f'<span class="{"on" if k == "Verbos" else ""}">{k} {len(ws)}</span>' for k, ws in [("Todas", [0] * 35)] + KINDS_171)
    verbs = dict(KINDS_171)["Verbos"]
    content = (f'<div class="seg" style="flex-wrap:wrap">{chips}</div>'
               f'<div class="vocab" style="overflow:hidden">{"".join(word_chip_171(w) for w in verbs)}</div>'
               f'<div class="small secondary">Elige un tipo para ver solo esas palabras; «Todas» las enseña juntas, de la A a la Z.</div>')
    composer_169_page("171-palabras-B-filtro-por-tipo", missing_plain(), words_panel_171(content),
                      "Un filtro por tipo encima de las palabras: Todas, Nombres, Verbos, Adjetivos, Pronombres u Otras.")


def kinds_c():
    legend = "".join(f'<span class="row small" style="gap:5px"><i style="width:9px;height:9px;border-radius:50%;background:{KIND_COLOR_171[k]};display:inline-block"></i>{k}</span>'
                     for k, _ in KINDS_171)
    words = sorted(((w, k) for k, ws in KINDS_171 for w in ws), key=lambda x: x[0].lower())
    content = (f'<div class="row" style="gap:12px;flex-wrap:wrap">{legend}</div>'
               f'<div class="vocab" style="overflow:hidden">{"".join(word_chip_171(w, k) for w, k in words)}</div>'
               f'<div class="small secondary">De la A a la Z; el color dice el tipo. Pulsar un tipo de la leyenda deja solo esas palabras.</div>')
    composer_169_page("171-palabras-C-color-por-tipo", missing_plain(), words_panel_171(content),
                      "Todas las palabras juntas, cada una con el color de su tipo; la leyenda filtra.")


kinds_a()
kinds_b()
kinds_c()

print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
