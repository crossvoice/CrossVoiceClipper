"""Generate the S4 (preparation and voices) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S4 needs: the project's Voices tab (51), the single-voice question (52, D85),
preparation in the Sources tab (53) and the choice of graphics card (54), plus a sheet of
states shared by every alternative of 51 and a character's detail shared by 51 A and 51 B.
Numbering continues S3's 41-43. Pages share docs/design/visual-system/clipper.css, the approved
s0.css to s3.css and this folder's s4.css. Interface copy is Spanish (my language);
projects, characters, lines, sizes and times are illustrative.
"""

import math
import random
from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s3-sources-20261118/s3.css", "../s4.css"]
VERSION = "0.5.0"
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
# Mandalorian (Game communication): the watched folder «Temporada 1» with nine episodes and a
# behind-the-scenes video. Mando and Greef Karga are confirmed, Cara Dune has two of the three
# references she needs and Kuiil was just added. Squire Boy (template Squire Boy) has one YouTube
# link where a single voice speaks (D85). Lines are invented.
def tabs_html(tabs_on, voices_count=None, voices_warn=False, sources=2):
    tabs = [("Resumen", True, None), ("Fuentes", True, sources), ("Voces", True, voices_count),
            ("Extracción", False, None), ("Revisión", False, None), ("Biblioteca", False, None),
            ("Ajustes del proyecto", True, None)]
    t = ""
    for label, built, count in tabs:
        cls = "on" if label == tabs_on else ("" if built else "disabled")
        cnt = ""
        if count is not None:
            cnt = f' <span class="count{" warn" if (label == "Voces" and voices_warn) else ""}">{count}</span>'
        t += f'<div class="tab {cls}">{label}{cnt}</div>'
    return f'<div class="tabs" style="margin:16px 0 16px">{t}</div>'


def banner(project="ma", tabs_on="Voces", state=None):
    if project == "ma":
        cover, initials, name = "c-blue", "MA", "Mandalorian"
        meta = "Creado hoy · Biblioteca\\Mandalorian · Game communication · 1,2 GB"
        state = state or (pill("2 fuentes") + " " + pill("● Voces por confirmar", "warn"))
        tabs = tabs_html(tabs_on, voices_count=4, voices_warn=True, sources=2)
    else:
        cover, initials, name = "c-amber", "SB", "Squire Boy"
        meta = "Creado hoy · Biblioteca\\Squire Boy · Squire Boy · 41 MB"
        state = state or (pill("1 fuente") + " " + pill("● Voces por confirmar", "warn"))
        tabs = tabs_html(tabs_on, voices_count=None, voices_warn=True, sources=1)
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover {cover}">{initials}</div><div><h2 style="font-size:26px">{name}</h2>
<div class="small secondary" style="margin:3px 0 8px">{meta}</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon">{ic("dots")}</span></div></div></div>
{tabs}"""


def ma_characters(selected=None, pool=True, pool_on=False, cara_ready=False):
    items = '<div class="gcap4" style="margin-top:0">PERSONAJES</div>'
    items += who("MA", "Mando", "8 referencias · exigencia permisiva", okst("Se reconoce"), selected == "mando")
    items += who("GK", "Greef Karga", "5 referencias · exigencia normal", okst("Se reconoce"), selected == "greef")
    if cara_ready:
        items += who("CD", "Cara Dune", "3 referencias · exigencia normal", okst("Se reconoce"), selected == "cara")
    else:
        items += who("CD", "Cara Dune", "2 referencias · le falta 1", warnst("Faltan muestras"), selected == "cara")
    items += who("KU", "Kuiil", "Sin referencias todavía", mutest("Asígnale muestras"), selected == "kuiil")
    if pool:
        items += '<div class="gcap4">POR CONFIRMAR</div>'
        items += who(ic("wave", ACCENT if pool_on else SECONDARY, 16), "Muestras por asignar", "18 de 24 · de 5 episodios preparados",
                     "", pool_on, unknown=True)
        items += who(ic("alert", WARN, 15), "S01E09", "7 min de voz que no reconoce nadie", warnst("Escúchala"), unknown=True)
    return items


def left_panel(items, add=True, title="Voces"):
    return (f'<div class="panel" style="display:flex;flex-direction:column;gap:2px;padding:14px;min-height:0">'
            f'<div class="spread" style="margin:0 2px 8px 4px"><h3>{title}</h3>{btn("Añadir personaje", "compact", "plus") if add else ""}</div>'
            f'{items}</div>')


# ================================================================= 51 A · characters and samples
def assign_row(text, meta, seed, chosen=None, new=False):
    names = ["Mando", "Greef Karga", "Cara Dune", "Kuiil"]
    chips = '<span class="ask">¿Quién habla?</span>'
    for n in names:
        chips += chip(n, chosen == n)
    chips += chip("+ Otro personaje", kind="add")
    chips += '<span style="width:10px"></span>'
    chips += chip("No es de la lista", chosen == "otra", "neg")
    chips += chip("Varias voces o no se entiende", chosen == "mezcla", "neg")
    cls = "done" if chosen else ""
    return sample(text, meta, seed, chips, cls)


def voices_a():
    body = banner("ma")
    rows = (assign_row("Stay close and keep your head down.", "S01E03 · 12:41 · 2,8 s", 1, "Mando")
            + assign_row("The guild pays on delivery, my friend.", "S01E01 · 04:18 · 2,9 s", 2, "Greef Karga")
            + assign_row("We need to move before nightfall.", "S01E04 · 21:07 · 2,1 s", 3)
            + assign_row("Hold the line! Hold it!", "S01E05 · 33:52 · 1,6 s", 4, "otra"))
    detail = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:10px;min-height:0">
<div class="spread"><div><h2 style="font-size:22px">Muestras por asignar</h2>
<div class="small secondary" style="margin-top:3px">Frases variadas de las fuentes preparadas. Escucha cada una y di quién habla: solo lo que confirmas se usa como referencia.</div></div>
<div class="row" style="gap:10px">{pill("6 de 24 asignadas", "info")}{btn("Otras 10", "compact", "refresh")}</div></div>
{rows}</div>"""
    body += (f'<div style="display:grid;grid-template-columns:330px 1fr;gap:16px;height:566px">'
             f'{left_panel(ma_characters(pool_on=True))}{detail}</div>')
    page("51-voces-A-personajes-muestras", body,
         tip="Asignar a «No es de la lista» también ayuda: enseña a Clipper voces que no debe confundir.")


# ================================================================= 51 B · voices Clipper hears
def voices_b():
    body = banner("ma")
    items = '<div class="gcap4" style="margin-top:0">PERSONAJES</div>'
    items += who("MA", "Mando", "8 referencias", okst("Se reconoce"))
    items += who("GK", "Greef Karga", "5 referencias", okst("Se reconoce"))
    items += '<div class="gcap4">VOCES SIN NOMBRE</div>'
    items += who("1", "Voz 1", "22 min en 6 episodios", warnst("¿Quién es?"), True, unknown=True)
    items += who("2", "Voz 2", "9 min en 3 episodios", warnst("¿Quién es?"), unknown=True)
    items += who("3", "Voz 3", "4 min en 2 episodios", warnst("¿Quién es?"), unknown=True)
    items += who(ic("x", MUTED, 14), "2 voces que no te interesan", "6 min · se dejan fuera · Ver", unknown=True)

    def yn(state):
        return (f'<span class="yesno"><span class="{"on" if state == "y" else ""}">{ic("check", OK if state == "y" else SECONDARY, 13)}Es esta voz</span>'
                f'<span class="no {"on" if state == "n" else ""}">{ic("x", WARN if state == "n" else SECONDARY, 13)}No</span></span>')

    rows = (sample("We need to move before nightfall.", "S01E04 · 21:07 · 2,1 s", 3, yn("y"), wide=True)
            + sample("Stay behind me.", "S01E04 · 15:02 · 1,2 s", 6, yn("y"), wide=True)
            + sample("That was too close.", "S01E05 · 07:19 · 1,4 s", 7, yn("y"), wide=True)
            + sample("Drop it. Now.", "S01E06 · 22:47 · 1,1 s", 8, yn("n"), wide=True)
            + sample("I can handle myself.", "S01E06 · 30:12 · 1,5 s", 9, yn(""), wide=True)
            + sample("You picked the wrong ship.", "S01E07 · 02:55 · 1,9 s", 10, yn(""), wide=True))
    detail = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:9px;min-height:0">
<div class="spread" style="align-items:flex-start"><div><h2 style="font-size:22px">Voz 1</h2>
<div class="small secondary" style="margin-top:3px">Una voz que Clipper oye 22 minutos en 6 episodios. Escucha las muestras y dile quién es.</div></div>
<div class="row" style="gap:8px"><span class="small secondary">Es</span><div class="field select" style="width:230px;min-height:36px;padding:6px 10px">Cara Dune <span class="tag mine" style="margin-left:8px">nuevo</span></div></div></div>
{rows}
<div class="spread" style="margin-top:2px"><div class="row" style="gap:8px">{btn("No me interesa esta voz", "compact ghost", "x")}{btn("Son varias voces", "compact ghost", "users")}</div>
<div class="row" style="gap:10px"><span class="small secondary">3 de 6 marcadas</span>{btn("Confirmar 3 muestras de Cara Dune", "primary", "check")}</div></div></div>"""
    body += (f'<div style="display:grid;grid-template-columns:330px 1fr;gap:16px;height:566px">'
             f'{left_panel(items)}{detail}</div>')
    page("51-voces-B-voces-que-oye", body,
         tip="Clipper agrupa las voces que se parecen; tú decides quién es cada una y qué muestras lo son de verdad.")


# ================================================================= 51 character detail (A and B)
def threshold_block(name="Cara Dune"):
    scale = ('<div class="scale"><span>Muy permisiva</span><span>Permisiva</span><span class="on">Normal</span>'
             '<span>Estricta</span><span>Muy estricta</span></div>')
    return f"""<div class="thr"><div><div class="spread" style="margin-bottom:8px"><div style="font-weight:600">Exigencia al reconocer a {name}</div>
<span class="small muted">Parecido mínimo 65 % · ventaja 10 % · <span class="link">Personalizar</span></span></div>{scale}
<div class="small muted" style="margin-top:7px">Empieza en la de Ajustes. Más estricta: menos frases de otra persona, pero se escapan más suyas.</div></div>
<div class="count"><div class="small secondary">Con esta exigencia, en todo el proyecto</div>
<div class="row" style="gap:16px;align-items:baseline"><span class="n">214 frases</span><span class="secondary">11 min · 7 episodios</span></div>
<div class="small state-warn">23 dudosas irían a revisión</div></div></div>"""


def character_detail():
    body = banner("ma")
    rows = (sample("We need to move before nightfall.", "S01E04 · 21:07 · 2,1 s · confirmada por ti", 3,
                   f'<span class="ref">{ic("check", OK, 12)}Referencia</span><span class="link" style="margin-left:6px">Quitar</span>', "done", wide=True)
            + sample("Stay behind me.", "S01E04 · 15:02 · 1,2 s · confirmada por ti", 6,
                     f'<span class="ref">{ic("check", OK, 12)}Referencia</span><span class="link" style="margin-left:6px">Quitar</span>', "done", wide=True)
            + sample("That was too close.", "S01E05 · 07:19 · 1,4 s · confirmada por ti", 7,
                     f'<span class="ref">{ic("check", OK, 12)}Referencia</span><span class="link" style="margin-left:6px">Quitar</span>', "done", wide=True)
            + sample("I can handle myself.", "S01E06 · 30:12 · 1,5 s", 9,
                     f'<span class="hint">Muy parecida</span>{btn("Es Cara Dune", "compact accent-outline", "check")}{btn("No", "compact", "x")}', wide=True))
    detail = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:9px;min-height:0">
<div class="spread" style="align-items:flex-start"><div><div class="row" style="gap:10px"><h2 style="font-size:22px">Cara Dune</h2>{pill("✓ 3 referencias", "ok")}</div>
<div class="small secondary" style="margin-top:3px">Ya se la reconoce; con 8 a 12 referencias variadas, mejor. Las sugerencias se parecen a sus referencias, pero no cuentan hasta que las confirmes.</div></div>
<div class="row" style="gap:8px">{btn("Buscar más muestras", "compact", "search")}<span class="btn icon compact">{ic("dots")}</span></div></div>
{rows}
{threshold_block()}</div>"""
    body += (f'<div style="display:grid;grid-template-columns:330px 1fr;gap:16px;height:566px">'
             f'{left_panel(ma_characters(selected="cara", cara_ready=True))}{detail}</div>')
    page("51-voces-personaje-comun", body,
         tip="Un umbral más bajo encuentra más frases del personaje, pero manda más clips a revisión.")


# ================================================================= 51 sheet of states (A and B)
def voices_sheet():
    preparing = f"""<div class="row" style="gap:10px"><span class="dotc"></span><b style="font-weight:600">Preparando las fuentes</b></div>
<div class="small secondary" style="line-height:1.5">2 de 9 episodios preparados. Las muestras aparecen en cuanto termina el primero; no hace falta esperar a todos.</div>{bar(22)}"""
    nomodels = f"""<div class="inline warn" style="padding:8px 10px">{ic("alert", WARN, 16)}<div class="grow"><div class="t">Faltan los modelos de audio</div>
<div class="s">Las voces se preparan cuando termine la descarga (62 %).</div></div><span class="link">Ver Modelos</span></div>"""
    restarted = f"""<div class="banner warn" style="padding:10px 12px">{ic("refresh", WARN, 18)}<div class="grow"><div class="t" style="font-size:14px">El motor de audio se ha cerrado y Clipper lo ha vuelto a abrir</div>
<div class="s">S01E05 se está preparando otra vez. Tus voces y referencias no se han tocado.</div></div></div>
<div class="small muted" style="line-height:1.45">Si vuelve a fallar en el mismo archivo, ese archivo queda «No se pudo preparar» con «Reintentar», y los demás siguen.</div>"""
    unknown = f"""<div class="row" style="gap:10px">{ic("alert", WARN, 16)}<b style="font-weight:600">S01E09 · 7 min de voz que no reconoce nadie</b></div>
<div class="small secondary" style="line-height:1.45">Un episodio nuevo de la carpeta vigilada. Lo que sí se reconoce queda listo para extraer.</div>
<div class="row" style="justify-content:flex-end;gap:8px">{btn("No me interesa", "compact ghost")}{btn("Escuchar muestras", "compact accent-outline", "play")}</div>"""
    few = f"""{who("CD", "Cara Dune", "2 referencias · le falta 1", warnst("Faltan muestras"))}
<div class="small secondary" style="line-height:1.45">Mientras le falten, sus frases no se reconocen y no se extraen como suyas.</div>"""
    answered = f"""<div class="row" style="gap:10px">{ic("check", OK, 16)}<b style="font-weight:600">Todo el audio de «Every battle cry» es de Squire Boy</b></div>
<div class="small secondary" style="line-height:1.45">Lo confirmaste tú. Esta fuente no necesita referencias.</div>
<div class="row" style="justify-content:flex-end">{btn("Cambiar la respuesta", "compact", "undo")}</div>"""
    remove = f"""<div class="secwin" style="width:100%"><div class="cap"><span>Quitar personaje</span><span>×</span></div><div class="body" style="display:flex;flex-direction:column;gap:10px;padding:14px 16px">
<b style="font-weight:600;font-size:15px">¿Quitar a Cara Dune?</b>
<div class="small secondary" style="line-height:1.45">Sus 2 referencias dejan de usarse y esas muestras vuelven a «Muestras por asignar». No se borra ningún audio.</div>
<div class="row" style="justify-content:flex-end">{btn("Cancelar", "compact focus")}{btn("Quitar personaje", "compact danger-fill")}</div></div></div>"""
    name = f"""<div class="label">Nombre del personaje</div><div class="field invalid" style="min-height:36px;padding:6px 10px">mando<span class="caret"></span></div>
<div class="small state-err">Ya hay un personaje que se llama Mando.</div>
<div class="small muted" style="line-height:1.45">El nombre da nombre a los archivos exportados (Mando_hello1_…), así que no se repite en el proyecto.</div>"""
    mixed = f"""<div class="row" style="gap:10px">{ic("users", SECONDARY, 16)}<b style="font-weight:600">Son varias voces</b></div>
<div class="small secondary" style="line-height:1.45">Clipper separa la voz en grupos más pequeños y te enseña sus muestras otra vez. En A, una muestra así se marca «Varias voces o no se entiende» y no cuenta para nadie.</div>"""
    body = f"""<div class="eyebrow">51 · VOCES · ESTADOS COMUNES A A Y B</div><h1>Lo que puede pasar en Voces</h1>
<div class="lead">Las fuentes se preparan solas al quedar listas (transcripción y huella de cada voz), una a una y solo en el proyecto abierto. Nada automático se convierte en referencia:
solo cuentan las muestras que confirmas. Se dibujan con el estilo de A.</div>
<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{case(1, "Preparando", "las muestras llegan pronto", preparing)}
{case(2, "Sin modelos de audio", "espera a la descarga", nomodels)}
{case(3, "El motor de audio se cierra", "se reabre una vez", restarted)}
{case(4, "Fuente nueva con voz desconocida", "D86", unknown)}
{case(5, "Personaje con pocas referencias", "mínimo 3", few)}
{case(6, "Una voz, ya respondida", "D85", answered)}
{case(7, "Quitar un personaje", "Cancelar por defecto", remove)}
{case(8, "Nombre repetido", "el error en el campo", name)}
{case(9, "Varias voces juntas", "B: separar · A: no cuenta", mixed)}</div>"""
    sheet("51-voces-hoja-estados", body)


# ================================================================= 52 single-voice question (D85)
SB_SAMPLES = [("For the king!", "Every battle cry · 00:14 · 1,3 s", 21),
              ("To arms, to arms!", "Every battle cry · 03:52 · 1,8 s", 22),
              ("Victory is ours!", "Every battle cry · 07:31 · 1,5 s", 23)]


def onevoice_card(compact=False):
    rows = "".join(sample(t, m, s) for t, m, s in SB_SAMPLES)
    return f"""<div class="onevoice"><div class="row" style="gap:10px">{ic("voice", ACCENT, 18)}<span class="eyebrow" style="color:{ACCENT}">UNA SOLA VOZ</span></div>
<div><h2 style="font-size:{20 if compact else 22}px">En «Every battle cry» se oye una sola voz</h2>
<div class="small secondary" style="margin-top:4px;line-height:1.45">Escucha estas muestras. Si todo el audio es del mismo personaje, no hace falta confirmar muestras una a una.</div></div>
{rows}
<div class="q2">¿Todo el audio de esta fuente es de…?</div>
<div class="row" style="gap:10px;flex-wrap:wrap"><div class="field focus" style="width:{170 if compact else 260}px;min-height:40px">Squire Boy<span class="caret"></span></div>
{btn("Sí, todo es de Squire Boy", "primary", "check")}{btn("No, hay más voces", "compact" if compact else "")}</div>
<div class="small muted">Puedes cambiar la respuesta cuando quieras.</div></div>"""


def onevoice_a():
    body = banner("sb")
    left = (f'<div class="gcap4" style="margin-top:0">PERSONAJES</div>'
            f'<div class="small muted" style="padding:6px 12px 12px;line-height:1.45">Aún no hay personajes. Responde a la pregunta o añade uno.</div>'
            f'<div class="gcap4">POR CONFIRMAR</div>'
            + who(ic("voice", ACCENT, 15), "Every battle cry", "Enlace de YouTube · una sola voz", warnst("¿De quién es?"), True, unknown=True))
    body += (f'<div style="display:grid;grid-template-columns:330px 1fr;gap:16px;height:566px">'
             f'{left_panel(left)}<div style="min-height:0">{onevoice_card()}</div></div>')
    page("52-una-voz-A-en-voces", body, status="CrossVoice Clipper · Squire Boy",
         tip="Con «Sí», toda la fuente queda atribuida sin elegir referencias. Con «No», confirmas muestras como en cualquier fuente.")


def onevoice_b():
    body = banner("sb", tabs_on="Fuentes")
    rows = (f'<tr class="sel"><td><span class="row" style="gap:10px">{ic("chevr", SECONDARY, 14)}{ic("link", ACCENT, 17)}<b style="font-weight:600">Every battle cry</b></span></td>'
            f'<td>Enlace de YouTube</td><td class="tnum">9 min</td><td><span class="cell-select">Inglés</span></td>'
            f'<td>{pill("● Una sola voz · ¿de quién?", "warn")}</td></tr>')
    table = (f'<div class="panel" style="padding:16px 20px;min-height:0"><div class="spread" style="margin-bottom:10px"><h3>1 fuente</h3>'
             f'{btn("Añadir fuente", "compact primary", "plus")}</div>'
             f'<table class="compact"><tr><th>Fuente</th><th>Tipo</th><th>Duración</th><th>Idioma</th><th>Estado</th></tr>{rows}</table></div>')
    body += (f'<div style="display:grid;grid-template-columns:1fr 560px;gap:16px;height:566px">'
             f'{table}<div style="min-height:0">{onevoice_card(compact=True)}</div></div>')
    page("52-una-voz-B-en-fuentes", body, status="CrossVoice Clipper · Squire Boy",
         tip="La pregunta se abre junto a la fuente en cuanto termina de prepararse.")


# ================================================================= 53 preparation in Sources
EPISODES = [("S01E01", "39:12"), ("S01E02", "32:44"), ("S01E03", "38:05"), ("S01E04", "41:30"),
            ("S01E05", "36:58"), ("S01E06", "37:21"), ("S01E07", "34:49"), ("S01E08", "41:41"),
            ("S01E09", "39:03")]


def prep_state(code, compact=False):
    if code in ("S01E01", "S01E02", "S01E03", "S01E04"):
        return pill("✓ Preparado", "ok")
    if code == "S01E05":
        return (f'<div style="width:200px"><div class="row small" style="gap:7px;justify-content:space-between">'
                f'<span class="secondary">Transcribiendo</span><span class="tnum secondary">38 %</span></div>{bar(38)}</div>')
    if code == "S01E09":
        return (f'<div style="width:200px"><div class="row small" style="gap:7px;justify-content:space-between">'
                f'<span class="secondary">Copiando audio</span><span class="tnum secondary">42 %</span></div>{bar(42)}</div>')
    return f'<span class="row small" style="gap:7px"><span class="dotc idle"></span><span class="secondary">En cola para preparar</span></span>'


def voices_cell(code):
    return {"S01E01": "Mando · Greef Karga · Kuiil", "S01E02": "Mando · Kuiil",
            "S01E03": "Mando · Greef Karga · Cara Dune", "S01E04": f'Mando · Cara Dune <span class="state-warn small" style="margin-left:6px">· 3 min sin reconocer</span>'}.get(code, '<span class="muted">—</span>')


def prep_a():
    body = banner("ma", tabs_on="Fuentes")
    rows = (f'<tr class="sel"><td><span class="row" style="gap:10px">{ic("chevd", SECONDARY, 14)}{ic("folder", ACCENT, 17)}<b style="font-weight:600">Temporada 1</b></span></td>'
            f'<td><span class="watch" style="padding:1px 8px">{ic("eye", OK, 12)}vigilada</span></td><td class="tnum">5 h 41 min</td>'
            f'<td><span class="cell-select">Inglés</span></td><td>{pill("4 de 9 preparados", "info")}</td><td class="small">Mando · Greef Karga · Cara Dune · Kuiil</td></tr>')
    for code, dur in EPISODES:
        new = ' <span class="tag mine" style="margin-left:6px">nuevo</span>' if code == "S01E09" else ""
        lang = '<span class="muted">—</span>' if code == "S01E09" else "Inglés"
        rows += f'<tr class="child"><td>{code}{new}</td><td></td><td class="tnum">{dur}</td><td>{lang}</td><td>{prep_state(code)}</td><td class="small">{voices_cell(code)}</td></tr>'
    rows += (f'<tr><td><span class="row" style="gap:10px">{ic("chevr", SECONDARY, 14)}{ic("film", SECONDARY, 17)}<b style="font-weight:600">Detrás de las cámaras</b></span></td>'
             f'<td></td><td class="tnum">24 min</td><td><span class="cell-select">Inglés</span></td><td>{prep_state("x")}</td><td class="small muted">—</td></tr>')
    body += (f'<div class="panel" style="padding:16px 20px;height:566px;box-sizing:border-box">'
             f'<div class="spread" style="margin-bottom:8px"><div class="row" style="gap:14px"><h3>2 fuentes</h3><span class="small secondary">6 h 05 min · 1,2 GB de audio en el proyecto</span></div>'
             f'{btn("Añadir fuente", "compact primary", "plus")}</div>'
             f'<table class="compact"><tr><th style="width:24%">Fuente</th><th></th><th>Duración</th><th>Idioma</th><th>Preparación</th><th>Voces que se oyen</th></tr>{rows}</table></div>')
    page("53-preparacion-A-por-fila", body,
         tip="Preparar es transcribir y tomar la huella de cada voz. Se hace una vez por archivo; mover la biblioteca no lo repite.")


def prep_b():
    body = banner("ma", tabs_on="Fuentes")
    strip = (f'<div class="prep" style="margin-bottom:12px"><div class="row" style="gap:10px"><span class="dotc"></span><b style="font-weight:600">Preparando 5 de 11 archivos</b></div>'
             f'<div>{bar(41)}</div><span class="small secondary">S01E05 · transcribiendo · quedan unos 6 min</span></div>')
    rows = (f'<tr class="sel"><td><span class="row" style="gap:10px">{ic("chevd", SECONDARY, 14)}{ic("folder", ACCENT, 17)}<b style="font-weight:600">Temporada 1</b></span></td>'
            f'<td><span class="row" style="gap:8px">Carpeta <span class="watch" style="padding:1px 8px">{ic("eye", OK, 12)}vigilada</span></span></td><td class="tnum">5 h 41 min</td>'
            f'<td><span class="cell-select">Inglés</span></td><td>{pill("4 de 9 preparados", "info")}</td><td>{ic("dots", SECONDARY)}</td></tr>')
    for code, dur in EPISODES:
        new = ' <span class="tag mine" style="margin-left:6px">nuevo</span>' if code == "S01E09" else ""
        lang = '<span class="muted">—</span>' if code == "S01E09" else "Inglés"
        state = prep_state(code)
        if code == "S01E04":
            state = pill("● Voz sin reconocer", "warn")
        rows += f'<tr class="child"><td>{code}{new}</td><td>Episodio</td><td class="tnum">{dur}</td><td>{lang}</td><td>{state}</td><td></td></tr>'
    rows += (f'<tr><td><span class="row" style="gap:10px">{ic("chevr", SECONDARY, 14)}{ic("film", SECONDARY, 17)}<b style="font-weight:600">Detrás de las cámaras</b></span></td>'
             f'<td>Archivo de vídeo</td><td class="tnum">24 min</td><td><span class="cell-select">Inglés</span></td><td>{prep_state("x")}</td><td>{ic("dots", SECONDARY)}</td></tr>')
    body += strip
    body += (f'<div class="panel" style="padding:12px 20px;height:504px;box-sizing:border-box">'
             f'<table class="compact"><tr><th style="width:30%">Fuente</th><th>Tipo</th><th>Duración</th><th>Idioma</th><th>Estado</th><th style="width:30px"></th></tr>{rows}</table></div>')
    page("53-preparacion-B-franja", body,
         tip="Un archivo con voz sin reconocer te lleva a Voces para escuchar sus muestras.")


# ================================================================= 54 graphics card choice
def gpu_list(left, top, width=420):
    return (f'<div class="dd" style="left:{left}px;top:{top}px;width:{width}px">'
            f'<div class="o on">{ic("check", ACCENT, 14)}NVIDIA GeForce RTX 5090<span class="r">32 GB</span></div>'
            f'<div class="o"><span style="width:14px"></span>NVIDIA GeForce RTX 3070<span class="r">8 GB</span></div>'
            f'<div class="small muted" style="padding:6px 10px 4px;line-height:1.4;border-top:1px solid var(--border);margin-top:4px">La AMD Radeon integrada no aparece: aún no es compatible.</div></div>')


def gpu_a():
    def row(icon, title, desc, control):
        return (f'<div class="setting-row" style="padding:10px 18px"><span>{ic(icon, ACCENT, 20)}</span><div><div style="font-weight:600">{title}</div>'
                f'<div class="small secondary" style="margin-top:3px">{desc}</div></div><div class="row">{control}</div></div>')

    def group(title, rows):
        return f'<div class="small muted" style="margin:11px 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div><div class="panel" style="padding:0">{rows}</div>'

    gpu = row("gpu", "Tarjeta gráfica", "La que usa Clipper para transcribir, reconocer voces y clasificar. Solo aparece si hay más de una compatible.",
              '<div class="field select focus" style="width:420px">NVIDIA GeForce RTX 5090 · 32 GB</div>')
    noise = row("volume", "Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz. Cada proyecto puede cambiarlo.",
                '<span class="small secondary">Activada</span><span class="toggle"></span>')
    voices = row("voice", "Exigencia al reconocer una voz", "Punto de partida de cada voz nueva. Más estricta: menos clips de otra persona, pero se escapan más del personaje.",
                 '<div style="width:420px"><div class="scale"><span>Muy permisiva</span><span>Permisiva</span><span class="on">Normal</span><span>Estricta</span><span>Muy estricta</span></div></div>')
    duration = row("clock", "Duración máxima de un clip", "Ningún clip la supera, ni al extraer ni al recortar.",
                   '<div style="width:420px"><div class="spread small"><span class="secondary">2 s</span><b style="font-weight:600;font-size:14px">10 s</b><span class="secondary">30 s</span></div>'
                   '<div class="slider" style="margin:9px 0 2px"><i style="width:28.5%"></i><b style="left:calc(28.5% - 7px)"></b></div></div>')
    lang = row("globe", "Idioma", "El de la interfaz y el de la traducción de los clips.", '<div class="field select" style="width:240px">Español</div>')
    body = (f'<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">GESTIÓN GLOBAL</div><h1>Ajustes</h1>'
            f'<p class="subtitle">Preferencias que comparten todos tus proyectos.</p></div></div>'
            f'<div style="width:1180px">{group("GENERAL", lang)}{group("PROCESADO", gpu + noise + voices + duration)}</div>')
    page("54-tarjeta-A-ajustes", body, active="settings", status="CrossVoice Clipper · Gestión global",
         overlay=gpu_list(960, 342, 420),
         tip="Cambiar de tarjeta no repite nada: lo ya preparado sigue valiendo.")


def gpu_b():
    strip = f"""<div class="panel hero" style="padding:16px 22px"><div class="spread"><div class="row" style="gap:16px">{ic("chip", ACCENT, 26)}
<div><div class="small secondary" style="letter-spacing:.04em">MODELO DE LENGUAJE ACTIVO</div><div style="font-weight:600;font-size:18px;margin:2px 0">Qwen 3.5 4B · Q4_K_S</div>
<div class="small secondary">Clasifica y traduce las frases de todos los proyectos</div></div></div>
<div class="row" style="gap:28px"><div><div class="small secondary">Tarjeta gráfica</div><div class="field select focus" style="width:330px;min-height:36px;padding:6px 10px;margin-top:3px">NVIDIA GeForce RTX 5090 · 32 GB</div></div>
<div style="width:220px"><div class="spread small"><span class="secondary">Memoria de GPU</span><span>○ Sin cargar</span></div>{bar(0)}<div class="small secondary" style="margin-top:6px">Se carga al empezar una extracción</div></div>
{btn("Cargar ahora")}</div></div></div>"""
    tiles = ""
    for icon, t, s, size in (("sliders", "Motor de los modelos", "Ejecuta los modelos en tu tarjeta gráfica", "3,4 GB"),
                             ("drive", "Herramientas", "Copian el audio y descargan enlaces", "0,2 GB"),
                             ("wave", "Transcripción", "Convierte el habla en texto con sus tiempos", "1,5 GB"),
                             ("user", "Reconocimiento de voces", "Distingue quién habla", "0,1 GB")):
        tiles += (f'<div class="panel raised tight"><div class="spread"><div class="row" style="gap:8px">{ic(icon, ACCENT, 16)}<b style="font-weight:600">{t}</b></div><span class="small">{size}</span></div>'
                  f'<div class="small secondary" style="margin:6px 0">{s}</div><div class="small state-ok">✓ Verificado</div></div>')
    body = (f'<div class="eyebrow">GESTIÓN GLOBAL</div><h1>Modelos</h1>'
            f'<p class="subtitle" style="margin-bottom:16px">Con ellos Clipper transcribe, reconoce las voces y clasifica los clips. Valen para todos los proyectos.</p>'
            f'{strip}<div style="margin-top:18px" class="panel"><div class="spread"><h3>Incluido con esta versión de Clipper</h3>{pill("✓ 5 verificados", "ok")}</div>'
            f'<div class="small secondary" style="margin:4px 0 12px">El motor y los modelos de audio llegan y se actualizan con cada versión de CrossVoice Clipper.</div>'
            f'<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:12px">{tiles}</div></div>')
    page("54-tarjeta-B-modelos", body, active="models", status="CrossVoice Clipper · Gestión global",
         overlay=gpu_list(820, 254, 330),
         tip="Si el equipo tiene una sola tarjeta compatible, aquí solo se ve su nombre, como hasta ahora.")


for build in (voices_a, voices_b, character_detail, voices_sheet, onevoice_a, onevoice_b, prep_a, prep_b, gpu_a, gpu_b):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
