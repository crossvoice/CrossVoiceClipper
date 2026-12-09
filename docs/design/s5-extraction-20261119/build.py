"""Generate the S5 (speech and special-sound extraction) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S5 needs: the project's Extraction tab (61) with its state before the first «Extraer»
(D98) and a sheet of states, and the read-only Library (62, D97) with a clip's detail. Numbering continues
S4's 51-54. The shell helpers are copied from the S4 generator; pages share clipper.css, the approved
s0.css to s4.css and this folder's s5.css. Interface copy is Spanish (my language); projects,
characters, lines, translations, sizes and times are illustrative.
"""

import math
import random
from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s3-sources-20261118/s3.css", "../../s4-voices-20261119/s4.css", "../s5.css"]
VERSION = "0.6.0"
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
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.5 3 14.5 0 18M12 3c-3 3.5-3 14.5 0 18"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "link": '<path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1"/><path d="M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1"/>',
    "film": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 5v14M17 5v14M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "chevd": '<path d="M6 9l6 6 6-6"/>',
    "chevr": '<path d="M9 6l6 6-6 6"/>',
    "user": '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    "users": '<circle cx="9" cy="8" r="3.5"/><path d="M2.5 20a6.5 6.5 0 0 1 13 0"/><path d="M16 4.5a3.5 3.5 0 0 1 0 7M18 14a6.5 6.5 0 0 1 3.5 6"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "voice": '<rect x="9" y="3" width="6" height="11" rx="3"/><path d="M5 11a7 7 0 0 0 14 0M12 18v3"/>',
    "gpu": '<rect x="2" y="7" width="20" height="11" rx="2"/><circle cx="9" cy="12.5" r="2.5"/><path d="M15 11h4M15 14h4M6 18v2M18 18v2"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8"/><path d="M16 16.5h.5"/>',
    "undo": '<path d="M9 14L4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-3"/>',
    "pause": '<path d="M8 5v14M16 5v14"/>',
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


# Global navigation as the S4 candidate would have it: Exportación and Informes stay grey
# until S8 and S10.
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


def bar(pct, kind=""):
    return f'<div class="bar {kind}"><i style="width:{pct}%"></i></div>'


def mini(seed, width=150, height=30):
    rnd = random.Random(seed)
    n = 38
    bars = []
    for i in range(n):
        env = 0.3 + 0.7 * abs(math.sin(i / n * 5.3 + seed))
        h = max(1.5, height * 0.45 * env * (0.35 + rnd.random() * 0.65))
        bars.append(f'<rect x="{i * width / n:.1f}" y="{height / 2 - h:.1f}" width="2.2" height="{2 * h:.1f}" rx="1" fill="{ACCENT}"/>')
    return f'<div class="mini"><svg width="{width}" height="{height}" viewBox="0 0 {width} {height}">{"".join(bars)}</svg></div>'


def play():
    return f'<span class="pb">{ic("play", TEXT, 13, 1.5, TEXT)}</span>'


def sample(text, meta, seed, acts="", cls="", wide=False):
    c = f"smp{' wide' if wide else ''}{' ' + cls if cls else ''}"
    a = f'<div class="acts">{acts}</div>' if acts else ""
    return (f'<div class="{c}">{play()}<div style="min-width:0"><div class="q">«{text}»</div><div class="m">{meta}</div></div>'
            f'{mini(seed)}{a}</div>')


def chip(text, on=False, kind=""):
    cls = "who-chip" + (" on" if on else "") + (f" {kind}" if kind else "")
    return f'<span class="{cls}">{text}</span>'


def who(initials, title, sub, state="", on=False, unknown=False):
    av = f'<span class="av{" unk" if unknown else ""}">{initials}</span>'
    st = f'<div class="st">{state}</div>' if state else ""
    return (f'<div class="who{" on" if on else ""}">{av}<div class="grow" style="min-width:0">'
            f'<div class="t">{title}</div><div class="s">{sub}</div>{st}</div></div>')


def okst(text):
    return f'<span class="state-ok">✓ {text}</span>'


def warnst(text):
    return f'<span class="state-warn">● {text}</span>'


def mutest(text):
    return f'<span class="muted">{text}</span>'



# ================================================================= illustrative data
# Mandalorian (Game communication, 18 categories): the watched folder «Temporada 1» with nine
# episodes, eight prepared and S01E09 just added. Mando, Greef Karga and Cara Dune are recognized;
# Kuiil has no references. Lines, translations, times and counts are invented.
CHARS = ["Mando", "Greef Karga", "Cara Dune"]


def tabs_html(tabs_on, library=174, pending=46):
    tabs = [("Resumen", True, None, False), ("Fuentes", True, 2, False), ("Voces", True, 4, False),
            ("Extracción", True, None, False), ("Revisión", False, None, False), ("Biblioteca", True, library, False),
            ("Ajustes del proyecto", True, None, False)]
    t = ""
    for label, built, count, warn in tabs:
        cls = "on" if label == tabs_on else ("" if built else "disabled")
        cnt = f' <span class="count{" warn" if warn else ""}">{count}</span>' if count is not None else ""
        t += f'<div class="tab {cls}">{label}{cnt}</div>'
    return f'<div class="tabs" style="margin:16px 0 16px">{t}</div>'


def banner(tabs_on="Extracción", state=None, actions=None, library=174):
    state = state or (pill("2 fuentes") + " " + pill("● Extrayendo 4 de 9", "info"))
    actions = actions if actions is not None else (btn("Pausar", icon="pause") + btn("Cancelar", "danger", "x"))
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue">MA</div><div><h2 style="font-size:26px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 8px">Creado hoy · Biblioteca\\Mandalorian · Game communication · 1,6 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{actions}</div></div></div>
{tabs_html(tabs_on, library)}"""


def tile(label, value, kind="", note=""):
    cls = f" state-{kind}" if kind else ""
    n = f'<div class="small secondary" style="margin-top:2px">{note}</div>' if note else ""
    return f'<div class="panel tight tile"><div class="label">{label}</div><div class="v{cls}">{value}</div>{n}</div>'


def tiles(sources="3 de 9", published="41", pending="17", left="18 min"):
    return (f'<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:14px;margin-bottom:14px">'
            f'{tile("FUENTES EXTRAÍDAS", sources)}{tile("PUBLICADOS SOLOS", published, "ok")}'
            f'{tile("PENDIENTES", pending, "warn", "Esperan en la Biblioteca")}{tile("TIEMPO RESTANTE", left)}</div>')


STAGES = ["Preparar", "Clasificar", "Limpiar ruido", "Publicar"]


def track(done, cur=-1, pct=None):
    cells = ""
    for i, s in enumerate(STAGES):
        if i < done:
            cls, mark = "done", "✓"
        elif i == cur:
            cls, mark = "cur", "●"
        else:
            cls, mark = "", "○"
        fill = f'<i style="width:{pct}%"></i>' if (i == cur and pct is not None) else ""
        cells += f'<div class="st {cls}"><div class="ln">{fill}</div><span>{mark} {s}</span></div>'
    return f'<div class="stg">{cells}</div>'


def ep_row(code, done, cur, note, pct=None, extra="", small=False):
    return (f'<div class="panel raised tight eprow{" sm" if small else ""}"><span style="font-weight:600">{code}{extra}</span>{track(done, cur, pct)}'
            f'<span class="small secondary" style="text-align:right">{note}</span></div>')


# ================================================================= 61 before the first «Extraer»
def extraction_before():
    body = banner(state=pill("2 fuentes") + " " + pill("✓ Voces listas", "ok"), actions=btn("Renombrar", icon="pencil") + '<span class="btn icon">' + ic("dots") + '</span>', library=None)
    body = body.replace('<div class="tab ">Biblioteca <span class="count">None</span></div>', '<div class="tab ">Biblioteca</div>')

    def line(icon, color, title, text):
        return (f'<div class="row" style="gap:12px;align-items:flex-start;padding:10px 0;border-bottom:1px solid #1d1d21">{ic(icon, color, 18)}'
                f'<div><div style="font-weight:600">{title}</div><div class="small secondary" style="margin-top:2px">{text}</div></div></div>')

    ready = (line("check", OK, "8 fuentes preparadas", "S01E01 a S01E08. S01E09 se está preparando y entrará sola al terminar.")
             + line("users", OK, "3 personajes reconocidos", "Mando, Greef Karga y Cara Dune. Kuiil no tiene muestras, así que sus frases no darán clips.")
             + line("tag", ACCENT, "18 categorías activas", "Plantilla Game communication, incluidas risas, gritos, llantos y esfuerzos.")
             + line("volume", ACCENT, "Reducción de ruido activada", "Se limpian los clips con música o ruido detrás y las frases marcadas «con ruido»."))
    what = (f'<div class="panel raised tight" style="margin-top:14px"><div class="small secondary" style="line-height:1.5">'
            f'Clipper busca en cada fuente las frases y los sonidos que encajan en tus categorías. '
            f'<b style="color:var(--text);font-weight:600">Los clips seguros se publican solos</b>; los dudosos quedan <b style="color:var(--warning);font-weight:600">pendientes</b> '
            f'en la Biblioteca, con el motivo. Puedes pausar cuando quieras.</div></div>')
    body += f"""<div style="display:grid;grid-template-columns:1fr 520px;gap:18px">
<div class="panel" style="padding:22px 26px"><div class="eyebrow">EXTRACCIÓN</div><h2 style="font-size:26px;margin:4px 0 6px">Extraer los clips de Mandalorian</h2>
<div class="small secondary" style="margin-bottom:8px">Se procesan una a una las fuentes preparadas de este proyecto, solo mientras está abierto.</div>
{ready}{what}
<div class="row" style="gap:14px;margin-top:18px">{btn("Extraer", "primary", "play")}<span class="small secondary">Unos 25 min para 8 fuentes en esta tarjeta gráfica</span></div></div>
<div class="panel" style="padding:20px 22px;display:flex;flex-direction:column;gap:12px"><h3>Antes de empezar</h3>
<div class="small secondary" style="line-height:1.5">Cuanto mejor conozca Clipper cada voz, más clips se publican solos. El medidor de aprendizaje de Voces te dice cuándo una voz está lista.</div>
{who("MA", "Mando", "Aprendizaje 97 %", okst("Lista"))}{who("GK", "Greef Karga", "Aprendizaje 91 %", okst("Lista"))}{who("CD", "Cara Dune", "Aprendizaje 76 %", warnst("Aún aprendiendo"))}
<div class="small muted" style="margin-top:auto">Puedes seguir confirmando voces durante la extracción: cuenta para las fuentes que aún no se han extraído.</div></div></div>"""
    page("61-extraccion-antes-comun", body, tip="Las fuentes que se preparen después de pulsar «Extraer» entran solas en la cola.")


# ================================================================= 61 A · stages per source
def extraction_a():
    body = banner()
    body += tiles()
    rows = (ep_row("S01E01", 4, -1, "14 publicados · 5 pendientes") + ep_row("S01E02", 4, -1, "11 publicados · 6 pendientes")
            + ep_row("S01E03", 4, -1, "16 publicados · 6 pendientes") + ep_row("S01E04", 1, 1, "Clasificando · 62 %", 62)
            + ep_row("S01E05", 1, -1, "En cola") + ep_row("S01E06", 1, -1, "En cola")
            + ep_row("S01E09", 0, 0, "Preparando · entrará sola", 30, ' <span class="tag mine" style="margin-left:6px">nuevo</span>'))
    body += f'<div style="display:flex;flex-direction:column;gap:8px">{rows}</div>'
    body += '<div class="small secondary" style="margin:8px 0 0 4px">S01E07 y S01E08 · en cola · La traducción de los clips al español se hace después, sin parar la extracción.</div>'
    page("61-extraccion-A-etapas", body, tip="Pausar conserva lo terminado; al reanudar, la fuente en curso sigue donde se quedó.",
         status="CrossVoice Clipper · Extrayendo Mandalorian")


# ================================================================= 61 B · queue and the latest clips
def feed_row(text, tr, char, cat, state, seed, reason="", special=False):
    badge = pill("✓ Publicado", "ok") if state == "ok" else pill("● Pendiente", "warn")
    why = f'<div class="small" style="color:var(--warning);margin-top:2px">{reason}</div>' if reason else ""
    sp = f' {pill("Sonido", "info")}' if special else ""
    return (f'<div class="clip">{play()}<div style="min-width:0"><div class="q">«{text}»{sp}</div>'
            f'<div class="tr">{tr}</div>{why}</div><div class="meta"><b>{char}</b><span class="cat">{cat}</span></div>{badge}</div>')


def extraction_b():
    body = banner()
    body += tiles()
    queue = ""
    for code, state, kind in (("S01E01", "14 · 5", "done"), ("S01E02", "11 · 6", "done"), ("S01E03", "16 · 6", "done"),
                              ("S01E04", "Clasificando 62 %", "cur"), ("S01E05", "En cola", ""), ("S01E06", "En cola", ""),
                              ("S01E07", "En cola", ""), ("S01E08", "En cola", ""), ("S01E09", "Preparando", "prep")):
        mark = {"done": ic("check", OK, 15), "cur": '<span class="dotc"></span>', "prep": ic("clock", SECONDARY, 15), "": ic("clock", "#5E5D64", 15)}[kind]
        extra = bar(62) if kind == "cur" else ""
        note = f'<span class="small {"state-ok" if kind == "done" else "secondary"}">{state}</span>'
        queue += (f'<div class="qrow {kind}"><span class="row" style="gap:10px">{mark}<b style="font-weight:600">{code}</b></span>{note}</div>'
                  + (f'<div style="padding:0 12px 8px 37px">{extra}<div class="small secondary" style="margin-top:5px">Frase 212 de 340 · Mando y Greef Karga</div></div>' if kind == "cur" else ""))
    left = (f'<div class="panel" style="padding:14px 12px;display:flex;flex-direction:column;gap:2px"><div class="spread" style="margin:0 6px 8px">'
            f'<h3>Cola</h3><span class="small secondary">publicados · pendientes</span></div>{queue}</div>')
    feed = (feed_row("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", "Mando", "follow", "ok", 1)
            + feed_row("The guild pays on delivery, my friend.", "El gremio paga a la entrega, amigo mío.", "Greef Karga", "thanks", "warn", 2, "La categoría no está clara")
            + feed_row("Hah!", "", "Mando", "laugh", "warn", 3, "Sonido especial: falta saber de quién es", True)
            + feed_row("I can bring you in warm, or I can bring you in cold.", "Puedo llevarte caliente o frío.", "Mando", "intimidate", "ok", 4)
            + feed_row("Get down!", "¡Al suelo!", "Cara Dune", "hold", "ok", 5)
            + feed_row("Thank you.", "Traduciendo…", "Mando", "thanks", "ok", 6)
            + feed_row("We need to move before nightfall.", "Tenemos que irnos antes del anochecer.", "Cara Dune", "retreat", "warn", 7, "Voz dudosa: puede ser de otra persona"))
    right = (f'<div class="panel" style="padding:14px 16px;display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">'
             f'<div class="spread"><div><h3>Últimos clips</h3><div class="small secondary">De S01E04, según van saliendo</div></div>{btn("Ver todos en la Biblioteca", "compact", "arrow")}</div>{feed}</div>')
    body += f'<div style="display:grid;grid-template-columns:400px 1fr;gap:16px;height:520px">{left}{right}</div>'
    page("61-extraccion-B-cola-clips", body, tip="Los clips pendientes no se pierden: esperan en la Biblioteca con su motivo.",
         status="CrossVoice Clipper · Extrayendo Mandalorian")


# ================================================================= 61 sheet of states
def extraction_sheet():
    def mini_banner(state, actions):
        return (f'<div class="panel hero" style="padding:10px 14px"><div class="spread"><div class="row" style="gap:12px"><div class="cover c-blue" style="width:48px;height:48px;font-size:18px">MA</div>'
                f'<div><div style="font-weight:600;font-size:16px">Mandalorian</div><div class="row" style="gap:6px;margin-top:4px">{state}</div></div></div><div class="row">{actions}</div></div></div>')

    cases = [
        case(1, "Sin personajes reconocidos", "Extracción", f'<div class="banner warn">{ic("alert", WARN, 16)}<div><b>Aún no hay ningún personaje reconocido.</b> Confirma muestras en Voces para que las frases tengan dueño.</div>{btn("Ir a Voces", "compact")}</div>'),
        case(2, "En pausa", "Banner del proyecto", mini_banner(pill("● En pausa · 3 de 9", "warn"), btn("Reanudar", "primary compact", "play") + btn("Cancelar", "danger compact", "x"))),
        case(3, "Cancelar", "Diálogo", '<div class="panel raised" style="padding:16px 18px"><div style="font-weight:600;font-size:16px;margin-bottom:6px">¿Cancelar la extracción?</div>'
             '<div class="small secondary" style="line-height:1.5">Las 3 fuentes terminadas conservan sus clips. S01E04 vuelve a quedar sin extraer, y las fuentes nuevas ya no entrarán solas hasta que pulses «Extraer».</div>'
             f'<div class="row" style="justify-content:flex-end;margin-top:12px">{btn("Seguir extrayendo")}{btn("Cancelar la extracción", "danger-fill")}</div></div>'),
        case(4, "Cargando el modelo de lenguaje", "Fila en curso", ep_row("S01E04", 1, 1, "Cargando el modelo de lenguaje…", 15, small=True)),
        case(5, "Una fuente falla", "Fila", ep_row("S01E06", 1, 1, '<span class="state-err">No se pudo extraer</span><br><span style="color:var(--accent)">Reintentar</span>', 0, small=True)),
        case(6, "Una fuente nueva entra sola", "Aviso", f'<div class="toast" style="position:static;transform:none">{ic("plus", ACCENT, 16)}S01E09 está preparado y se ha añadido a la cola.</div>'),
        case(7, "Terminado", "Banner y cifras", mini_banner(pill("✓ Extracción terminada · 9 fuentes", "ok"), btn("Ver en la Biblioteca", "primary compact", "arrow"))
             + '<div class="small secondary" style="margin-top:8px">128 publicados solos · 46 pendientes · 2 h 4 min de audio en 26 min</div>'),
        case(8, "Otro proyecto abierto", "Lista de proyectos", '<div class="panel raised tight"><div class="spread"><b style="font-weight:600">Mandalorian</b>' + pill("● Extracción en pausa", "warn") + '</div>'
             '<div class="small secondary" style="margin-top:6px">Solo se extrae el proyecto abierto. Sigue sola cuando vuelvas a abrirlo.</div></div>'),
        case(9, "Sin tarjeta gráfica compatible", "Extracción", f'<div class="banner err">{ic("alert", ERR, 16)}<div><b>Clipper necesita una tarjeta gráfica compatible para extraer.</b> Revisa la página Modelos.</div>{btn("Ir a Modelos", "compact")}</div>'),
    ]
    body = (f'<div class="eyebrow">61 · EXTRACCIÓN · ESTADOS COMUNES A A Y B</div><h1>Lo que puede pasar en Extracción</h1>'
            f'<div class="lead">La extracción la empiezas tú con «Extraer» y después sigue sola con las fuentes que se preparen (D98). Solo se procesa el proyecto abierto (D40). Se dibujan con el estilo de A.</div>'
            f'<div class="cases" style="grid-template-columns:repeat(3,minmax(0,1fr))">{"".join(cases)}</div>')
    sheet("61-extraccion-hoja-estados", body)


# ================================================================= 62 library data
LIB = [
    ("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", "Mando", "follow", "S01E03 · 12:41", "2,4 s", "ok", ""),
    ("I can bring you in warm, or I can bring you in cold.", "Puedo llevarte caliente o frío.", "Mando", "intimidate", "S01E01 · 08:02", "3,1 s", "ok", ""),
    ("The guild pays on delivery, my friend.", "El gremio paga a la entrega, amigo mío.", "Greef Karga", "thanks", "S01E01 · 04:18", "2,9 s", "warn", "La categoría no está clara"),
    ("Hah!", "", "Mando", "laugh", "S01E02 · 31:10", "0,9 s", "warn", "Sonido: falta saber de quién es"),
    ("Get down!", "¡Al suelo!", "Cara Dune", "hold", "S01E04 · 19:55", "0,8 s", "ok", ""),
    ("I'm a Mandalorian. Weapons are part of my religion.", "Soy mandaloriano. Las armas son parte de mi religión.", "Mando", "respect", "S01E02 · 15:37", "3,6 s", "ok", ""),
    ("We need to move before nightfall.", "Tenemos que irnos antes del anochecer.", "Cara Dune", "retreat", "S01E04 · 21:07", "2,1 s", "warn", "Voz dudosa"),
    ("Aaargh!", "", "Greef Karga", "scream", "S01E03 · 40:02", "1,3 s", "warn", "Sonido: grupo dudoso"),
    ("Thank you.", "Gracias.", "Mando", "thanks", "S01E03 · 22:48", "0,7 s", "ok", ""),
    ("I have spoken.", "He dicho.", "Mando", "no", "S01E01 · 37:20", "1,2 s", "ok", ""),
    ("Hold the line! Hold it!", "¡Mantened la posición! ¡Aguantad!", "Cara Dune", "hold", "S01E04 · 33:52", "1,6 s", "ok", "Limpiado de ruido"),
]


def state_cell(state, reason):
    if state == "ok":
        note = f'<div class="small secondary" style="margin-top:2px">{reason}</div>' if reason else ""
        return f'<span class="state-ok">✓ Publicado</span>{note}'
    return f'<span class="state-warn">● Pendiente</span><div class="small secondary" style="margin-top:2px">{reason}</div>'


def lib_filters():
    seg = '<div class="seg"><span class="on">Todos 174</span><span>Publicados 128</span><span>Pendientes 46</span></div>'
    return (f'<div class="spread" style="margin-bottom:10px"><div class="row" style="gap:10px">{seg}'
            f'<div class="field select" style="min-height:34px;padding:5px 10px;width:190px">Todos los personajes</div>'
            f'<div class="field select" style="min-height:34px;padding:5px 10px;width:190px">Todas las categorías</div>'
            f'<div class="field select" style="min-height:34px;padding:5px 10px;width:170px">Frases y sonidos</div></div></div>')


def clip_detail(compact=False, special=False):
    if special:
        title, tr, char, cat, src, dur = "Hah!", "", "Mando (propuesto)", "laugh", "S01E02 · 31:10–31:11", "0,9 s"
        checks = [("check", OK, "Sonido especial: risa, sin palabras"), ("alert", WARN, "De quién es: Mando habla justo antes y después; está propuesto, falta confirmarlo"),
                  ("check", OK, "Bordes limpios"), ("info", SECONDARY, "Sin ruido de fondo que limpiar")]
        state = pill("● Pendiente", "warn") + ' <span class="small secondary">Sonido especial sin personaje seguro</span>'
    else:
        title, tr, char, cat, src, dur = ("The guild pays on delivery, my friend.", "El gremio paga a la entrega, amigo mío.", "Greef Karga", "thanks",
                                          "S01E01 · 04:18–04:21", "2,9 s")
        checks = [("check", OK, "Voz de Greef Karga reconocida"), ("alert", WARN, "Categoría: la comprobación no confirmó «thanks»"),
                  ("check", OK, "Bordes limpios"), ("check", OK, "Ruido de fondo limpiado")]
        state = pill("● Pendiente", "warn") + ' <span class="small secondary">La categoría no está clara</span>'
    rows = "".join(f'<div class="row" style="gap:9px;align-items:flex-start;padding:5px 0">{ic(i, c, 15)}<span class="small">{t}</span></div>' for i, c, t in checks)
    wave = mini(9 if special else 11, 440 if not compact else 300, 54)
    kv = "".join(f'<div class="spread small" style="padding:6px 0;border-bottom:1px solid #1d1d21"><span class="secondary">{k}</span><span>{v}</span></div>'
                 for k, v in (("Personaje", char), ("Categoría", cat), ("Fuente", src), ("Duración", dur),
                              ("Detectado por", "El modelo de sonidos") if special else ("Clasificado por", "Qwen 3.5 4B")))
    trl = f'<div class="small secondary" style="margin-top:4px">{tr}</div>' if tr else ""
    return (f'<div class="panel" style="padding:16px 18px;display:flex;flex-direction:column;gap:10px;min-height:0">'
            f'<div class="row" style="gap:12px">{play()}<div style="min-width:0"><div style="font-weight:600;font-size:16px">«{title}»</div>{trl}</div></div>'
            f'<div class="detwave">{wave}</div><div>{state}</div><div>{kv}</div>'
            f'<div><div class="label" style="margin-top:4px">CÓMO SE DECIDIÓ</div>{rows}</div>'
            f'<div class="small muted" style="margin-top:auto">Aprobar, corregir o recortar llegará con Revisión.</div></div>')


# ================================================================= 62 A · table with detail
def library_a():
    body = banner("Biblioteca", state=pill("2 fuentes") + " " + pill("● Extrayendo 4 de 9", "info"), actions=btn("Pausar", icon="pause"))
    rows = ""
    for i, (text, tr, char, cat, src, dur, state, reason) in enumerate(LIB):
        on = ' class="on"' if i == 2 else ""
        trl = f'<div class="small secondary">{tr}</div>' if tr else '<div class="small muted">Sin palabras</div>'
        rows += (f'<tr{on}><td style="width:44px">{play()}</td><td><div style="font-weight:600">«{text}»</div>{trl}</td>'
                 f'<td>{char}</td><td><span class="catchip">{cat}</span></td><td class="small secondary">{src}</td><td class="tnum">{dur}</td><td>{state_cell(state, reason)}</td></tr>')
    table = (f'<div class="panel" style="padding:12px 14px;min-height:0;overflow:hidden">{lib_filters()}'
             f'<table class="compact"><tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Fuente</th><th>Duración</th><th>Estado</th></tr>{rows}</table></div>')
    body += f'<div style="display:grid;grid-template-columns:1fr 400px;gap:16px;height:540px">{table}{clip_detail(compact=True)}</div>'
    page("62-biblioteca-A-tabla", body, tip="La Biblioteca es de solo lectura por ahora: escucha los clips y mira por qué están pendientes.")


# ================================================================= 62 B · by character and category
def library_b():
    body = banner("Biblioteca", state=pill("2 fuentes") + " " + pill("● Extrayendo 4 de 9", "info"), actions=btn("Pausar", icon="pause"))
    left = '<div class="gcap4" style="margin-top:0">PERSONAJES</div>'
    left += who("MA", "Mando", "96 clips · 22 pendientes", "", True)
    left += who("GK", "Greef Karga", "41 clips · 13 pendientes")
    left += who("CD", "Cara Dune", "37 clips · 11 pendientes")
    left = (f'<div class="panel" style="display:flex;flex-direction:column;gap:2px;padding:14px">{left}'
            f'<div class="small muted" style="margin:auto 6px 0;line-height:1.4">Cada categoría será un comando de Overlay y sus clips, las variantes.</div></div>')

    def card(text, tr, state, reason="", special=False):
        cls = "ccard warn" if state == "warn" else "ccard"
        sp = f'{pill("Sonido", "info")} ' if special else ""
        why = f'<div class="small" style="color:var(--warning);margin-top:4px">{reason}</div>' if reason else ""
        trl = f'<div class="small secondary">{tr}</div>' if tr else ""
        return f'<div class="{cls}"><div class="row" style="gap:10px;align-items:flex-start">{play()}<div style="min-width:0"><div class="q">{sp}«{text}»</div>{trl}{why}</div></div></div>'

    def section(cat, count, pending, cards):
        p = f' · <span class="state-warn">{pending} pendiente{"s" if pending != 1 else ""}</span>' if pending else ""
        return (f'<div class="csec"><div class="spread" style="margin-bottom:8px"><div class="row" style="gap:10px"><span class="catchip big">{cat}</span>'
                f'<span class="small secondary">{count} clips{p}</span></div></div><div class="cgrid">{cards}</div></div>')

    main = section("follow", 9, 1, card("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", "ok")
                   + card("Come with me.", "Ven conmigo.", "ok") + card("This way.", "Por aquí.", "warn", "Bordes dudosos"))
    main += section("intimidate", 7, 0, card("I can bring you in warm, or I can bring you in cold.", "Puedo llevarte caliente o frío.", "ok")
                    + card("Put it down.", "Suéltalo.", "ok") + card("You don't want to do that.", "No te conviene hacer eso.", "ok"))
    main += section("laugh", 2, 2, card("Hah!", "", "warn", "Sonido: falta saber de quién es", True)
                    + card("Heh.", "", "warn", "Sonido: falta saber de quién es", True))
    main += section("thanks", 6, 1, card("Thank you.", "Gracias.", "ok") + card("I appreciate it.", "Te lo agradezco.", "ok")
                    + card("Thanks for the help.", "Gracias por la ayuda.", "warn", "Voz dudosa"))
    right = (f'<div class="panel" style="padding:14px 16px;min-height:0;overflow:hidden"><div class="spread" style="margin-bottom:10px"><div><h3>Mando</h3>'
             f'<div class="small secondary">96 clips en 16 de 18 categorías</div></div><div class="seg"><span class="on">Todos</span><span>Publicados</span><span>Pendientes</span></div></div>{main}</div>')
    body += f'<div style="display:grid;grid-template-columns:300px 1fr;gap:16px;height:540px">{left}{right}</div>'
    page("62-biblioteca-B-personaje-categoria", body, tip="Haz clic en un clip para ver por qué está pendiente.")


def library_detail():
    body = (f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:20px;padding:6px">'
            f'<div class="case"><div class="ccap">Una frase pendiente<span>la categoría no está clara</span></div>{clip_detail()}</div>'
            f'<div class="case"><div class="ccap">Un sonido especial pendiente<span>D102</span></div>{clip_detail(special=True)}</div></div>')
    head = (f'<div class="eyebrow">62 · BIBLIOTECA · DETALLE COMÚN A A Y B</div><h1>Por qué un clip está pendiente</h1>'
            f'<div class="lead">Al elegir un clip se ve su audio, sus datos y cómo se decidió. La Biblioteca es de solo lectura hasta Revisión (D97).</div>')
    sheet("62-biblioteca-detalle-comun", head + f'<div style="margin-top:18px">{body}</div>')


for build in (extraction_before, extraction_a, extraction_b, extraction_sheet, library_a, library_b, library_detail):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
