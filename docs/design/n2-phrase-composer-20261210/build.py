"""Generate the N2 («Phrase composer») mockups as HTML; render.ps1 makes the PNGs.

Screens: where the composer lives and how a typed line becomes pieces (151, three alternatives), how the pieces of a montage
are shown and adjusted (152, two), how a composed clip is kept apart from real lines (153, two) and the local model's proposals
of phase 2 (154, two). The shell helpers are copied from the S7 and N1 generators; pages share clipper.css and the approved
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


def composer_cards_no_category():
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
    page("157-compositor-C-sin-categoria", body, tip="Pides solo lo que quieres que diga; la categoría se elige en la Biblioteca, al publicar.")


composer_cards_no_category()

print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
