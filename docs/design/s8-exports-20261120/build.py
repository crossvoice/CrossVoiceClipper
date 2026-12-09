"""Generate the S8 (exports) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S8 needs: exporting a project (81, three alternatives), the global export profiles
page (82, two alternatives, evolving SD screen 10), what can happen while exporting (83) and the file
names, catalog and Overlay page an export writes (84). Numbering continues S7's 71-74. The shell helpers
are copied from the S7 generator; pages share clipper.css, the approved s0.css to s7.css and this
folder's s8.css. Interface copy is Spanish (my language); projects, characters, lines, counts,
dates and paths are illustrative.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s3-sources-20261118/s3.css", "../../s4-voices-20261119/s4.css",
       "../../s5-extraction-20261119/s5.css", "../../s7-library-editing-20261119/s7.css", "../s8.css"]
VERSION = "0.8.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
ERR = "#FF7772"
TEXT = "#F4F1EB"
FOLDER = "Documentos\\CrossVoice Clipper\\Exportaciones"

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
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>',
    "layers": '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "file": '<path d="M6 3h8l4 4v14H6z"/><path d="M14 3v4h4"/>',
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


# Global navigation as S8 would leave it: Exportación opens the export profiles; Informes stays grey until S10.
NAV = [
    ("projects", "grid", "Proyectos", True),
    ("categories", "tag", "Categorías", True),
    ("models", "chip", "Modelos", True),
    ("exports", "export", "Exportación", True),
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


def label(text):
    return f'<div class="label" style="margin-bottom:5px">{text}</div>'


def select(text, style=""):
    return f'<div class="field select" style="min-height:38px;padding:6px 11px;{style}">{text}</div>'


# ================================================================= project shell
TABS = [("Resumen", None), ("Fuentes", 2), ("Voces", 4), ("Extracción", None), ("Biblioteca", 174),
        ("Ajustes del proyecto", None)]


def tabs_html(on="Biblioteca", export_tab=False):
    tabs = list(TABS)
    if export_tab:
        tabs.insert(5, ("Exportación", None))
    t = ""
    for lab, count in tabs:
        cls = "on" if lab == on else ""
        cnt = f' <span class="count">{count}</span>' if count is not None else ""
        t += f'<div class="tab {cls}">{lab}{cnt}</div>'
    return f'<div class="tabs" style="margin:14px 0 14px">{t}</div>'


def banner(on="Biblioteca", export_tab=False, actions_html=None):
    actions_html = actions_html if actions_html is not None else ('<span class="btn icon">' + ic("dots") + '</span>')
    state = pill("2 fuentes") + " " + pill("✓ Extracción terminada", "ok")
    return f"""<div class="back" style="margin-bottom:10px">← Proyectos</div>
<div class="panel hero" style="padding:12px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue" style="width:72px;height:72px;font-size:26px">MA</div><div><h2 style="font-size:24px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 7px">Creado hoy · Biblioteca\\Mandalorian · Game communication · 1,6 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{actions_html}</div></div></div>
{tabs_html(on, export_tab)}"""


# Published clips (the Library's «Publicados» filter).
PUB = [
    ("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", "Mando", "follow", True),
    ("I can bring you in warm, or I can bring you in cold.", "Puedo llevarte caliente o frío.", "Mando", "intimidate", False),
    ("I'm a Mandalorian. Weapons are part of my religion.", "Soy mandaloriano. Las armas son parte de mi religión.", "Mando", "respect", True),
    ("Get down!", "¡Al suelo!", "Cara Dune", "hold", False),
    ("Thank you.", "Gracias.", "Mando", "thanks", False),
    ("I have spoken.", "He dicho.", "Mando", "no", False),
    ("Hah!", "", "Greef Karga", "laugh", True),
    ("We're not alone.", "No estamos solos.", "Mando", "help", False),
    ("I like those odds.", "Me gustan esas probabilidades.", "Cara Dune", "battle", False),
]


def pub_table(rows=PUB, on=0):
    out = "<tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Estado</th></tr>"
    for i, (text, tr, char, cat, reviewed) in enumerate(rows):
        trl = f'<div class="small secondary">{tr}</div>' if tr else '<div class="small muted">Sin palabras</div>'
        rev = '<span class="rev">· revisado</span>' if reviewed else ""
        cls = ' class="on"' if i == on else ""
        out += (f'<tr{cls}><td style="width:44px">{play(30)}</td><td><div style="font-weight:600">«{text}»</div>{trl}</td>'
                f'<td>{char}</td><td><span class="catchip">{cat}</span></td><td><span class="state-ok">✓ Publicado</span>{rev}</td></tr>')
    return f'<table class="compact">{out}</table>'


def lib_filters(two_rows=True):
    seg = '<div class="seg"><span>Todos 174</span><span class="on">Publicados 128</span><span>Pendientes 43</span><span>Rechazados 3</span></div>'
    sel = "min-height:34px;padding:5px 10px"
    search = f'<div class="search" style="flex:1">{ic("search", MUTED, 14)}Buscar en el texto o la traducción</div>'
    selects = (f'<div class="field select" style="{sel};width:150px">Personajes</div>'
               f'<div class="field select" style="{sel};width:150px">Categorías</div>')
    return (f'<div style="display:flex;flex-direction:column;gap:8px"><div class="row" style="gap:8px">{seg}</div>'
            f'<div class="row" style="gap:8px">{search}{selects}</div></div>')


# The .cvo of Mando: 14 Voicelines with 69 variants; battle, cry, scream and effort have no clips of his.
MANDO = [("yes", 9), ("no", 6), ("help", 4), ("insult", 3), ("intimidate", 7), ("sorry", 2), ("laugh", 5),
         ("thanks", 6), ("friendl", 3), ("retreat", 4), ("hold", 5), ("hello", 4), ("follow", 8), ("respect", 3)]
EMPTY = ["battle", "cry", "scream", "effort"]


def ovpage(cols=2, keys=True, show_empty=False, title="Mando"):
    lines = "".join(f'<div class="vline">{"<span class=key></span>" if keys else ""}{n}<span class="n">{v}</span></div>'
                    for n, v in MANDO)
    if show_empty:
        lines += "".join(f'<div class="vline out">{n}<span class="n">—</span></div>' for n in EMPTY)
    grid = "vgrid three" if cols == 3 else "vgrid"
    return (f'<div class="ovpage"><div class="ph"><b>{title}</b><span>Página 1 de 1 · Classic</span></div>'
            f'<div class="{grid}">{lines}</div></div>')


def generated_cvo(compact=False):
    s = ("Audio en Opus, como Overlay. Una página en estilo Classic; los atajos y la apariencia se completan en Overlay."
         if not compact else "Opus como Overlay · estilo Classic · sin atajos")
    return (f'<div class="gen"><div class="k">Se generará</div><div class="v">Mando.cvo · 1 página · 14 voicelines · 69 variantes</div>'
            f'<div class="s">{s}</div></div>')


def left_out(compact=False):
    rows = [("4 categorías sin clips de Mando", "battle, cry, scream y effort no entran como voicelines."),
            ("2 clips de más de 10 s", "Overlay no los admite; recórtalos en la Biblioteca."),
            ("18 pendientes de Mando", "Solo se exportan los publicados.")]
    if compact:
        rows = rows[:3]
    items = "".join(f'<div>{ic("info", MUTED, 13)}<span><b>{t}</b> · {d}</span></div>' for t, d in rows)
    return f'<div><div class="label" style="margin-bottom:5px">QUEDAN FUERA</div><div class="out">{items}</div></div>'


def destination(path=FOLDER + "\\Mandalorian\\CrossVoice Overlay", change=True):
    ch = btn("Cambiar", "sm") if change else ""
    return (f'<div>{label("Destino")}<div class="row" style="gap:8px"><div class="dest grow">{ic("folder", SECONDARY, 15)}<span class="p">{path}</span></div>{ch}</div>'
            f'<div class="small muted" style="margin-top:5px">La carpeta de exportación se elige en Ajustes y sirve para todos los proyectos.</div></div>')


# ================================================================= 81 A · the Library's right panel gets an Export tab
def export_a():
    body = banner()
    left = (f'<div class="panel" style="padding:12px 14px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
            f'{lib_filters()}{pub_table()}</div>')
    head = ('<div class="spread"><div class="seg"><span>Clip</span><span class="on">Exportar</span></div>'
            '<span class="small secondary">Última vez: ayer 18:20</span></div>')
    form = (f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px"><div>{label("Perfil de exportación")}{select("CrossVoice Overlay (.cvo)")}</div>'
            f'<div>{label("Personaje")}{select("Mando · 71 publicados")}</div></div>')
    right = (f'<div class="panel" style="padding:16px 18px;display:flex;flex-direction:column;gap:13px;min-height:0">'
             f'{head}{form}{generated_cvo()}{left_out()}{destination()}'
             f'<div class="row" style="margin-top:auto;gap:8px">{btn("Exportar Mando.cvo", "primary", "export")}{btn("Abrir la carpeta", "", "folder")}'
             f'<span class="small secondary" style="margin-left:auto">Reemplaza el Mando.cvo de ayer</span></div></div>')
    body += f'<div style="display:grid;grid-template-columns:1fr 600px;gap:16px;height:566px">{left}{right}</div>'
    page("81-exportar-A-panel-biblioteca", body,
         tip="El panel de la derecha tiene dos pestañas: el editor del clip y Exportar. La tabla sigue a la izquierda.")


# ================================================================= 81 B · a project tab «Exportación»
PROFILES = [("CrossVoice Overlay", ".cvo · un personaje · Opus como Overlay", True),
            ("WAV 48 kHz", "Carpeta de audio · sin pérdida · mono", False),
            ("FLAC", "Carpeta de audio · sin pérdida · mono", False),
            ("Opus / OGG", "Carpeta de audio · parámetros de Overlay", False),
            ("MP3 para Discord", "Carpeta de audio · MP3 192 kbps · tuyo", False)]


def pcards(rows=PROFILES, cols=1):
    items = "".join(f'<div class="pcard{" on" if on else ""}"><span class="dot"></span><div><div class="t">{t}</div><div class="d">{d}</div></div></div>'
                    for t, d, on in rows)
    return f'<div class="pcards" style="grid-template-columns:repeat({cols},minmax(0,1fr))">{items}</div>'


def export_b():
    body = banner("Exportación", export_tab=True)
    left = (f'<div class="panel" style="padding:16px 18px;display:flex;flex-direction:column;gap:12px;min-height:0">'
            f'<div>{label("Perfil de exportación")}{pcards()}</div>'
            f'<div>{label("Personaje")}{select("Mando · 71 publicados")}</div>'
            f'{destination(change=True)}</div>')
    hist = "".join(f'<div class="hist"><span class="w">{w}</span><span>{p}</span><span class="small secondary">{r}</span></div>'
                   for w, p, r in (("ayer 18:20", "CrossVoice Overlay · Mando.cvo", "14 voicelines · 66 variantes"),
                                   ("ayer 18:05", "WAV 48 kHz · todos los personajes", "118 archivos")))
    right = (f'<div class="panel" style="padding:16px 18px;display:flex;flex-direction:column;gap:12px;min-height:0">'
             f'<div class="spread"><h3>Lo que se generará</h3>{pill("Opus como Overlay")}</div>'
             f'<div style="display:grid;grid-template-columns:1fr 300px;gap:16px;min-height:0">'
             f'<div style="display:flex;flex-direction:column;gap:10px">{ovpage(cols=3)}'
             f'<div class="small secondary">Cada categoría es una voiceline y sus clips, sus variantes. Overlay decide cómo se reproducen.</div></div>'
             f'<div style="display:flex;flex-direction:column;gap:12px">{generated_cvo(compact=True)}{left_out()}</div></div>'
             f'<div><div class="label" style="margin-bottom:2px">EXPORTACIONES ANTERIORES</div>{hist}</div>'
             f'<div class="row" style="margin-top:auto;gap:8px">{btn("Exportar Mando.cvo", "primary", "export")}{btn("Abrir la carpeta", "", "folder")}'
             f'<span class="small secondary" style="margin-left:auto">Reemplaza el Mando.cvo de ayer</span></div></div>')
    body += f'<div style="display:grid;grid-template-columns:400px 1fr;gap:16px;height:566px">{left}{right}</div>'
    page("81-exportar-B-pestana", body,
         tip="Exportación es la última pestaña del proyecto: eliges perfil y personaje y ves la página que recibirá Overlay.")


# ================================================================= 81 C · a dialog from the Library
def export_c():
    act = btn("Exportar…", "primary", "export") + '<span class="btn icon">' + ic("dots") + '</span>'
    body = banner(actions_html=act)
    left = (f'<div class="panel" style="padding:12px 14px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
            f'{lib_filters()}{pub_table()}</div>')
    right = (f'<div class="panel" style="padding:16px 18px;min-height:0;display:flex;flex-direction:column;gap:12px">'
             f'<div class="small muted">Editor del clip (S7)</div></div>')
    body += f'<div style="display:grid;grid-template-columns:1fr 600px;gap:16px;height:566px">{left}{right}</div>'
    four = [r for r in PROFILES[:4]] + [PROFILES[4]]
    modal = (f'<div class="scrim"><div class="modal" style="width:880px;display:flex;flex-direction:column;gap:14px">'
             f'<div class="spread"><div style="font-weight:600;font-size:20px">Exportar Mandalorian</div>{ic("x", SECONDARY, 18)}</div>'
             f'<div>{label("Perfil de exportación")}{pcards(four, cols=3)}</div>'
             f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:14px"><div style="display:flex;flex-direction:column;gap:12px">'
             f'<div>{label("Personaje")}{select("Mando · 71 publicados")}</div>{generated_cvo(compact=True)}</div>'
             f'<div>{left_out(compact=True)}</div></div>'
             f'{destination()}'
             f'<div class="row" style="justify-content:flex-end;gap:8px">{btn("Cancelar")}{btn("Exportar Mando.cvo", "primary", "export")}</div></div></div>')
    page("81-exportar-C-dialogo", body, overlay=modal,
         tip="«Exportar…» está junto al nombre del proyecto; la Biblioteca y su editor no cambian.")


# ================================================================= 82 export profiles (global)
def profile_editor():
    fmts = [("WAV", "Sin pérdida", False), ("FLAC", "Sin pérdida, más pequeño", False), ("Opus", "Ligero, ideal para voz", False),
            ("MP3", "Compatible con todo", True), ("OGG Vorbis", "Juegos y motores", False), ("AAC (.m4a)", "Apple y móviles", False)]
    fg = "".join(f'<div class="fmt{" on" if on else ""}"><div class="t">{t}</div><div class="d">{d}</div></div>' for t, d, on in fmts)
    return (f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px"><div>{label("Nombre")}<div class="field" style="min-height:38px;padding:6px 11px">MP3 para Discord</div></div>'
            f'<div>{label("Destino")}<div class="seg"><span class="on">Carpeta de audio</span><span>CrossVoice Overlay (.cvo)</span></div></div></div>'
            f'<div>{label("Formato")}<div class="fmtgrid">{fg}</div></div>'
            f'<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:12px"><div>{label("Calidad")}{select("192 kbps")}</div>'
            f'<div>{label("Frecuencia")}{select("48 kHz")}</div><div>{label("Canales")}<div class="field" style="min-height:38px;padding:6px 11px;color:var(--secondary)">Mono, como los clips</div></div></div>'
            f'<div>{label("Nombres de archivo")}<div class="field" style="min-height:38px;padding:6px 11px;color:var(--secondary)">Personaje_categoríaN_texto.mp3 · por ejemplo Mando_follow3_stay_close.mp3</div></div>'
            f'<div>{label("Catálogo")}<div class="row" style="gap:6px">{pill("JSON")}{pill("CSV")}<span class="small secondary">Siempre los dos: archivo, personaje, categoría, texto, traducción, fuente, inicio y fin, duración, aprobación, modelo, fecha y huella.</span></div></div>')


def profiles_a():
    items = ""
    for t, d, on in PROFILES:
        tagp = pill("Tuyo", "info") if t.startswith("MP3") else pill("De serie")
        items += f'<div class="prof{" on" if t.startswith("MP3") else ""}"><div class="t">{t}{tagp}</div><div class="d">{d}</div></div>'
    left = f'<div class="panel" style="padding:10px;display:flex;flex-direction:column;gap:4px;min-height:0">{items}</div>'
    right = (f'<div class="panel" style="padding:18px 20px;display:flex;flex-direction:column;gap:14px;min-height:0">'
             f'<div class="spread"><h3 style="font-size:22px">MP3 para Discord</h3><div class="row" style="gap:8px">{btn("Duplicar", "sm", "copy")}{btn("Eliminar", "sm danger", "trash")}</div></div>'
             f'<div class="small secondary">Tuyo: los cambios se guardan al momento. Las carpetas que ya exportaste no cambian hasta que vuelvas a exportar.</div>'
             f'{profile_editor()}</div>')
    head = (f'<div class="spread" style="align-items:flex-end"><div><div class="eyebrow">GESTIÓN GLOBAL</div><h1>Perfiles de exportación</h1>'
            f'<div class="subtitle">Cómo salen tus clips hacia Overlay u otras aplicaciones. Se guardan en {FOLDER} · <span class="link">Cambiar en Ajustes</span></div></div>'
            f'{btn("Nuevo perfil", "primary", "plus")}</div>')
    body = head + f'<div style="display:grid;grid-template-columns:400px 1fr;gap:18px;height:640px;margin-top:18px">{left}{right}</div>'
    page("82-perfiles-A-lista-detalle", body, active="exports", status="CrossVoice Clipper · Gestión global",
         tip="Los perfiles de serie no se editan: duplícalos para cambiar el formato o la calidad.")


def profiles_b():
    rows = [("CrossVoice Overlay", "De serie", ".cvo", "Opus · parámetros de Overlay", "ayer 18:20"),
            ("WAV 48 kHz", "De serie", "Carpeta de audio", "WAV · sin pérdida · 48 kHz mono", "ayer 18:05"),
            ("FLAC", "De serie", "Carpeta de audio", "FLAC · sin pérdida · 48 kHz mono", "—"),
            ("Opus / OGG", "De serie", "Carpeta de audio", "Opus · parámetros de Overlay", "—"),
            ("MP3 para Discord", "Tuyo", "Carpeta de audio", "MP3 · 192 kbps · 48 kHz mono", "hoy 09:12")]
    tr = "<tr><th>Perfil</th><th>Destino</th><th>Formato y calidad</th><th>Último uso</th><th></th></tr>"
    for i, (n, k, dst, f, u) in enumerate(rows):
        tag = pill(k, "info" if k == "Tuyo" else "")
        cls = ' class="on"' if i == 4 else ""
        acts = btn("Editar", "sm") if k == "Tuyo" else btn("Duplicar", "sm", "copy")
        tr += f'<tr{cls}><td><b style="font-weight:600">{n}</b> {tag}</td><td>{dst}</td><td class="ftd">{f}</td><td class="ftd">{u}</td><td style="text-align:right">{acts}</td></tr>'
    table = f'<div class="panel" style="padding:8px 14px"><table class="compact ptable">{tr}</table></div>'
    head = (f'<div class="spread" style="align-items:flex-end"><div><div class="eyebrow">GESTIÓN GLOBAL</div><h1>Perfiles de exportación</h1>'
            f'<div class="subtitle">Cómo salen tus clips hacia Overlay u otras aplicaciones. Se guardan en {FOLDER} · <span class="link">Cambiar en Ajustes</span></div></div>'
            f'{btn("Nuevo perfil", "primary", "plus")}</div>')
    body = head + f'<div style="margin-top:18px">{table}</div>'
    modal = (f'<div class="scrim"><div class="modal" style="width:860px;display:flex;flex-direction:column;gap:14px">'
             f'<div class="spread"><div style="font-weight:600;font-size:20px">Editar perfil</div>{ic("x", SECONDARY, 18)}</div>'
             f'{profile_editor()}'
             f'<div class="row" style="gap:8px">{btn("Eliminar", "danger", "trash")}<span style="margin-left:auto"></span>{btn("Cancelar")}{btn("Guardar", "primary", "check")}</div></div></div>')
    page("82-perfiles-B-tabla-dialogo", body, active="exports", status="CrossVoice Clipper · Gestión global", overlay=modal,
         tip="Una tabla con todos los perfiles; «Editar» abre el perfil en un diálogo con Guardar.")


# ================================================================= 83 what can happen while exporting
def states_sheet():
    progress = (f'<div class="spread"><b style="font-weight:600">Exportando Mando.cvo</b><span class="small secondary tnum">41 de 69</span></div>'
                f'<div class="bar"><i style="width:59%"></i></div>'
                f'<div class="spread"><span class="small secondary">Codificando en Opus · unos 10 s</span>{btn("Cancelar", "sm")}</div>'
                f'<div class="small muted">Cancelar deja la carpeta como estaba: lo nuevo se escribe aparte y se cambia al terminar.</div>')
    done = (f'<div class="banner info">{ic("check", OK, 18)}<div class="grow"><div class="t">Mando.cvo listo</div>'
            f'<div class="s">14 voicelines · 69 variantes · 2,1 MB</div>'
            f'<div class="row" style="gap:8px;margin-top:8px">{btn("Abrir la carpeta", "sm", "folder")}{btn("Copiar ruta", "sm", "copy")}</div></div></div>'
            f'<div class="small secondary" style="line-height:1.5">En Overlay, importa Mando.cvo: aparece como un Profile nuevo, «Mando · Mandalorian», '
            f'y se abre en el Workspace para que le pongas atajos y apariencia. Si lo importas otra vez, Overlay crea otro Profile; no actualiza el anterior.</div>')
    sync = (f'<div class="small secondary">WAV 48 kHz · todos los personajes · comparado con lo que exportaste ayer a las 18:05</div>'
            f'<div class="sync"><div class="r add"><span class="sg">+</span><span class="nm">12</span><span>clips nuevos</span></div>'
            f'<div class="r chg"><span class="sg">↻</span><span class="nm">3</span><span>clips que editaste: se reescriben con su mismo número</span></div>'
            f'<div class="r del"><span class="sg">−</span><span class="nm">2</span><span>ya no están publicados: van a la Papelera</span></div>'
            f'<div class="r same"><span class="sg">=</span><span class="nm">113</span><span>siguen igual</span></div></div>'
            f'<div class="small muted">Los archivos que no escribió Clipper no se tocan nunca.</div>')
    out = (f'{left_out()}<div class="small muted">En una carpeta de audio solo quedan fuera los pendientes: allí entran también los clips largos.</div>')
    nothing = (f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px"><div>{label("Perfil")}{select("CrossVoice Overlay (.cvo)")}</div><div>{label("Personaje")}{select("Grogu · 0 publicados")}</div></div>'
               f'<div class="edacts">{btn("Exportar Grogu.cvo", "dis", "export")}<span class="small state-warn">Grogu no tiene clips publicados: 6 esperan revisión en la Biblioteca.</span></div>')
    error = (f'<div class="inline-err">{ic("alert", ERR, 16)}<div><b style="font-weight:600">No se pudo exportar.</b> La carpeta de exportación no está disponible (la unidad E: no está conectada). Nada cambió.'
             f'<div class="row" style="margin-top:8px">{btn("Reintentar", "compact")}{btn("Cambiar la carpeta", "compact")}</div></div></div>')
    settings = (f'<div class="panel" style="padding:0"><div class="setting-row">{ic("folder", SECONDARY, 20)}<div><div style="font-weight:600">Carpeta de exportación</div>'
                f'<div class="small secondary" style="margin-top:2px">{FOLDER}</div><div class="small muted" style="margin-top:2px">Dentro, una carpeta por proyecto y otra por perfil.</div></div>{btn("Cambiar…", "sm")}</div></div>'
                f'<div class="small secondary">En Ajustes, junto a la carpeta de la Biblioteca. Cambiarla no mueve lo ya exportado.</div>')
    busy = (f'<div class="banner warn" style="align-items:center">{ic("clock", WARN, 18)}<div class="grow"><div class="t">La extracción sigue en marcha</div>'
            f'<div class="s">Puedes exportar ya lo publicado; lo que se publique después entra en la próxima exportación.</div></div></div>')
    replace = (f'<div class="row" style="gap:8px">{btn("Exportar Mando.cvo", "primary", "export")}<span class="small secondary">Reemplaza el Mando.cvo de ayer 18:20</span></div>'
               f'<div class="small secondary" style="line-height:1.5">Volver a exportar deja la carpeta igual que la Biblioteca (D118): el .cvo se reemplaza sin preguntar y el anterior va a la Papelera.</div>')
    cases = [
        case(1, "Exportando", "en segundo plano", progress),
        case(2, "Listo", ".cvo", done),
        case(3, "Volver a exportar una carpeta", "D118", sync),
        case(4, "Lo que queda fuera de un .cvo", "D24, D108, límite de Overlay", out),
        case(5, "Nada que exportar", "personaje sin publicados", nothing),
        case(6, "No se pudo exportar", "error en la acción", error),
        case(7, "La carpeta de exportación", "Ajustes · D117", settings),
        case(8, "Exportar mientras se extrae", "D98", busy),
        case(9, "Volver a exportar un .cvo", "D118", replace),
    ]
    body = (f'<div class="eyebrow">83 · EXPORTAR · COMÚN A A, B Y C</div><h1>Lo que puede pasar al exportar</h1>'
            f'<div class="lead">Se dibujan con el estilo de A. Solo se exportan clips publicados; un rechazado nunca (D108).</div>'
            f'<div class="cases" style="grid-template-columns:repeat(3,minmax(0,1fr))">{"".join(cases)}</div>')
    sheet("83-exportar-hoja-estados", body)


# ================================================================= 84 names, catalog and the Overlay page
def output_sheet():
    names = [("Mando", "follow", "«Stay close and keep your head down.»", "Mando_follow3_stay_close_and_keep_your_head_down.wav"),
             ("Greef Karga", "thanks", "«The guild pays on delivery, my friend.»", "GreefKarga_thanks1_the_guild_pays_on_delivery_my_friend.wav"),
             ("Señor Ñu", "Follow Me", "«Follow me!»", "SenorNu_FollowMe3_follow_me.wav"),
             ("Cara Dune", "No ammo", "«I'm out!»", "CaraDune_NoAmmo2_im_out.wav"),
             ("Mando", "laugh", "(risa, sin palabras)", "Mando_laugh2.wav")]
    tr = "<tr><th style='width:150px'>Personaje</th><th>Archivo · clip</th></tr>"
    for c, k, t, f in names:
        tr += (f'<tr><td>{c}<div style="margin-top:3px"><span class="catchip">{k}</span></div></td>'
               f'<td><div class="mono" style="color:var(--text)">{f}</div><div class="small secondary" style="margin-top:2px">{t}</div></td></tr>')
    name_case = (f'<table class="compact">{tr}</table>'
                 f'<div class="small secondary" style="line-height:1.5">Las palabras del personaje y de la categoría se juntan, cada una empezando en mayúscula salvo la primera, y pierden las tildes (D119). '
                 f'El texto va en el idioma original, en minúsculas y sin signos, hasta 80 caracteres. El número es el del clip dentro de su personaje y categoría y no cambia al volver a exportar.</div>')
    tree = (f'<div class="ftree" style="line-height:1.5"><b>Exportaciones</b>\n└─ <b>Mandalorian</b>\n   ├─ <b>CrossVoice Overlay</b>\n   │  ├─ <i>Mando.cvo</i>\n   │  └─ <i>Greef Karga.cvo</i>\n'
            f'   └─ <b>WAV 48 kHz</b>\n      ├─ <i>Mando_follow3_stay_close_and_keep_your_head_down.wav</i>  … 128 archivos\n'
            f'      └─ <i>catalog.json</i>, <i>catalog.csv</i></div>'
            f'<div class="small secondary">Una carpeta por proyecto y otra por perfil (D117). Un .cvo lleva un personaje; una carpeta de audio, los que elijas.</div>')
    js = ('{\n  "format": "crossvoice-clipper-catalog",  "version": 1,\n  "project": "Mandalorian",  "profile": "WAV 48 kHz",\n  "clips": [{\n'
          '    "file": "Mando_follow3_stay_close_and_keep_your_head_down.wav",\n    "character": "Mando",  "category": "follow",\n'
          '    "text": "Stay close and keep your head down.",\n    "translation": "Quédate cerca y agacha la cabeza.",\n'
          '    "source": "S01E03.mkv",  "start": 761.42,  "end": 763.84,\n    "duration": 2.42,  "approval": "person",\n'
          '    "model": "Qwen3.6-35B-A3B",  "date": "2026-11-19",\n    "sha256": "9F2C…41AB"\n  }, …]\n}')
    csv = ('file;character;category;text;translation;source;start;end;…\n'
           'Mando_follow3_stay…wav;Mando;follow;Stay close and…;Quédate cerca y…;S01E03.mkv;761,42;763,84;…')
    catalog = (f'<div class="code" style="font-size:11px;line-height:1.45">{js}</div>'
               f'<div class="code" style="font-size:11px;line-height:1.45;white-space:pre-wrap">{csv}</div>'
               f'<div class="small secondary">El CSV usa «;» y coma decimal con la interfaz en español, para que Excel lo abra en columnas; en inglés, «,» y punto.</div>')
    cvo = (f'{ovpage(cols=2, show_empty=False)}'
           f'<div class="small secondary" style="line-height:1.5">Profile «Mando · Mandalorian» con una sola página, «Mando» (D116). Las voicelines siguen el orden de la plantilla; '
           f'cada variante se llama como su archivo, sin extensión. Variantes al azar (lo que Overlay usa por defecto), sin atajos ni portada, estilo Classic.</div>')
    body = (f'<div class="eyebrow">84 · EXPORTAR · COMÚN A A, B Y C</div><h1>Nombres, catálogo y la página de Overlay</h1>'
            f'<div class="lead">Lo que escribe una exportación en el disco. Los WAV y FLAC salen sin pérdida a 48 kHz mono, como los clips; el Opus, con los parámetros de Overlay (D45).</div>'
            f'<div class="cases" style="grid-template-columns:1.2fr 1fr 0.85fr">'
            f'<div style="display:flex;flex-direction:column;gap:16px">{case(1, "Nombres de archivo", "D26, D119", name_case)}</div>'
            f'<div style="display:flex;flex-direction:column;gap:16px">{case(2, "Catálogo JSON y CSV", "D30, D48", catalog)}{case(3, "Carpetas", "D117", tree)}</div>'
            f'<div style="display:flex;flex-direction:column;gap:16px">{case(4, "Lo que lleva el .cvo", "D23, D46, D116", cvo)}</div></div>')
    sheet("84-nombres-catalogo-cvo", body)


for build in (export_a, export_b, export_c, profiles_a, profiles_b, states_sheet, output_sheet):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
