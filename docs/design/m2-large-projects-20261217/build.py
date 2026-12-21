"""Generate the M2 («Large projects») mockups as HTML; render.ps1 makes the PNGs.

Screens: adding a folder with very many files (176, four alternatives in «Añadir fuente» and Fuentes), a folder inside
Clipper's library (177, two), pausing the work on the sources (178, three, each drawn running and paused) and deleting a
project from Proyectos (179, two). The shell helpers are copied from the M1 generator, with N1's side menu; Fuentes is the
41 B table with 170 C's filter as SourcesView.xaml draws it, «Añadir fuente» is 42 A with 91 A's chosen folder as
AddSourceDialog.xaml draws it, the project banner is ProjectView.xaml's and Proyectos is ProjectsView.xaml's list, as the
1.1.0 Desktop shows them. Pages share clipper.css and the approved s0.css to s10.css. Interface copy is Spanish (my
language). The projects, folders, file names, sizes and counts are illustrative.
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
# «Rick and Mory 3» is a new project. 176 and 178 add `D:\Series\Archivo de audio`: 70.412 audio files, 12,4 GB. 177 picks
# the clips folder of the project «Rick and Mory», inside Clipper's library. In 178 the folder has been working for a while:
# about 6.250 files copied (1,1 GB, about 15 h 37 min at some 9 s each) and 1.234 prepared (about 185 min of speech nobody
# recognizes yet, since the project has no voices).
PROJECT = "Rick and Mory 3"
INITIALS = "R3"
FOLDER = "Archivo de audio"
FOLDER_PATH = "D:\\Series\\Archivo de audio"
FILES = "70.412"
SIZE = "12,4 GB"
PREPARED = "1.234"
CLIPS_PATH = "C:\\Usuarios\\…\\Documentos\\CrossVoice Clipper\\Library\\Rick and Mory\\clips"
LONG = "más de un día"
STATUS = f"CrossVoice Clipper · {PROJECT}"


# ================================================================= the project page (ProjectView.xaml)
TABS = ["Resumen", "Fuentes", "Voces", "Extracción", "Biblioteca", "Compositor", "Exportación", "Ajustes del proyecto"]


def tabs_html(sources):
    t = ""
    for label in TABS:
        cnt = f' <span class="count">{sources}</span>' if label == "Fuentes" and sources else ""
        t += f'<div class="tab {"on" if label == "Fuentes" else ""}">{label}{cnt}</div>'
    return f'<div class="tabs" style="margin:16px 0 16px">{t}</div>'


def project_banner(*, sources=1, size="3 MB", extra_pill="", actions=None, after_actions=""):
    state = pill("1 fuente", "info") if sources else pill("Vacío")
    if actions is None:
        actions = btn("Renombrar", icon="pencil")
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px;position:relative"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-violet">{INITIALS}</div><div><h2 style="font-size:26px">{PROJECT}</h2>
<div class="small secondary" style="margin:3px 0 8px">Creado hoy · Biblioteca\\{PROJECT} · Game communication · {size}</div>
<div class="row" style="gap:8px">{state}{extra_pill}</div></div></div>
<div class="row">{actions}<span class="btn icon">{ic("dots")}</span></div></div>{after_actions}</div>
{tabs_html(sources)}"""


# ================================================================= Fuentes empty (42 C, as SourcesView.xaml)
def sources_empty():
    return f"""<div class="panel" style="flex:1;display:flex;align-items:center;justify-content:center">
<div style="width:760px;display:flex;flex-direction:column;align-items:center;text-align:center">
<div class="empty-ico">{ic("wave", ACCENT, 30)}</div><h2 style="font-size:26px;margin-top:18px">Añade la primera fuente</h2>
<div class="secondary" style="max-width:680px;line-height:1.5;margin-top:12px">Un archivo de vídeo o audio, una carpeta o un enlace de YouTube o Twitch. Clipper copia solo el audio al proyecto y detecta el idioma.</div>
<div class="drop hot" style="width:100%;justify-content:center;padding:24px 18px;flex-direction:column;gap:12px;margin-top:18px">{ic("download", ACCENT, 26)}<div style="font-weight:600">Arrastra aquí archivos o una carpeta</div>
<div class="row" style="gap:10px">{btn("Elegir archivos…")}{btn("Elegir carpeta…")}{btn("Pegar un enlace", "accent-outline", "link")}</div></div>
<div class="small muted" style="margin-top:12px">Las listas de reproducción, los directos y los vídeos protegidos no se pueden añadir.</div></div></div>"""


# ================================================================= Fuentes table (41 B with 170 C, as SourcesView.xaml)
def sel(text):
    return f'<span class="sel">{text}</span>'


def st_ok(text="✓ Preparado"):
    return pill(text, "ok")


def st_bar(text, pct):
    return (f'<div class="fst"><div class="lbl"><span>{text}</span><span>{pct} %</span></div>'
            f'<div class="bar"><i style="width:{pct}%"></i></div></div>')


def st_dot(text, color=MUTED):
    return f'<span class="dotl"><i style="background:{color}"></i>{text}</span>'


def watch():
    return f'<span class="watch">{ic("eye", OK, 12)}vigilada</span>'


def folder_row(*, expanded, duration="—", lang=None, prep="", voices="", span="", more_on=False):
    chev = ic("chevd" if expanded else "chevr", SECONDARY, 14)
    name = (f'<div class="row" style="gap:6px">{chev}<span style="width:4px"></span>{ic("folder", ACCENT, 17)}'
            f'<span class="nm" style="margin-left:4px">{FOLDER}</span><span style="margin-left:4px">{watch()}</span></div>')
    lang_html = sel(lang) if lang else '<span class="muted">—</span>'
    more = f'<span class="ibtn{" on" if more_on else ""}">{ic("dots", TEXT, 16, 2.6)}</span>'
    if span:
        mid = f'<td colspan="2">{span}</td>'
    else:
        mid = f'<td>{prep}</td><td>{voices}</td>'
    return (f'<tr><td>{name}</td><td style="font-size:13px">{duration}</td><td>{lang_html}</td>{mid}'
            f'<td style="text-align:right;padding-right:4px">{more}</td></tr>')


def tools_row(total=FILES):
    seg = (f'<span class="seg" style="margin-left:4px"><span class="on">Todos {total}</span><span>En la carpeta {total}</span>'
           f'<span>Ya no están 0</span><span>Excluidos 0</span></span>')
    return (f'<tr class="tools"><td colspan="6"><div class="row" style="margin-left:26px;gap:8px"><span class="cb"></span>{seg}'
            f'<span class="small muted" style="margin-left:6px">Mayús+clic selecciona un intervalo</span></div></td></tr>')


def ep_row(name, dur, lang, state, voices):
    lang_html = sel(lang) if lang else '<span class="muted">—</span>'
    return (f'<tr class="ep"><td><div class="row" style="margin-left:26px;gap:10px"><span class="cb"></span><span>{name}</span></div></td>'
            f'<td>{dur}</td><td>{lang_html}</td><td>{state}</td><td>{voices}</td><td></td></tr>')


UNREC = f'<span style="color:{WARN}">1 min sin reconocer</span>'
NONE = '<span class="muted">—</span>'


def episodes(paused=False):
    """A sample of the folder's files at the moment drawn: prepared, being prepared, queued, being copied. The list
    scrolls on with the rest of the 70.412."""
    p = st_dot("En pausa", WARN) if paused else None
    rows = [
        ("S01E01_0001.ogg", "1 min", "Inglés", st_ok(), UNREC),
        ("S01E01_0002.ogg", "1 min", "Inglés", st_ok(), UNREC),
        ("S01E01_0003.ogg", "1 min", "Inglés", p or st_bar("Analizando las voces", 60), NONE),
        ("S01E01_0004.ogg", "1 min", "Inglés", p or st_bar("Transcribiendo", 35), NONE),
        ("S01E01_0005.ogg", "1 min", "Inglés", st_dot("En cola para preparar"), NONE),
        ("S01E01_0006.ogg", "1 min", None, p or st_dot("Detectando idioma…", ACCENT), NONE),
        ("S01E01_0007.ogg", "—", None, p or st_bar("Copiando audio", 40), NONE),
    ]
    return "".join(ep_row(*r) for r in rows)


def sources_table(rows):
    head = ('<tr><th>Fuente</th><th>Duración</th><th>Idioma</th><th>Preparación</th><th>Voces que se oyen</th><th></th></tr>')
    cols = '<colgroup><col style="width:auto"><col style="width:100px"><col style="width:210px"><col style="width:240px"><col style="width:300px"><col style="width:46px"></colgroup>'
    return f'<table class="stab">{cols}{head}{rows}</table>'


def sources_header(meta="", right=None):
    if right is None:
        right = (f'<span class="small muted">Arrastra aquí archivos o carpetas, o pega un enlace</span>'
                 f'{btn("Añadir fuente", "primary", "plus", ON_ACCENT)}')
    m = f'<span class="small secondary" style="margin-top:2px">{meta}</span>' if meta else ""
    return (f'<div class="spread" style="margin-bottom:10px"><div class="row" style="gap:14px"><h3 style="font-size:17px">1 fuente</h3>{m}</div>'
            f'<div class="row" style="gap:12px">{right}</div></div>')


def sources_panel(inner, above=""):
    return (f'{above}<div class="panel" style="flex:1;min-height:0;padding:16px 20px;position:relative;overflow:hidden">{inner}</div>')


# ================================================================= «Añadir fuente» (42 A with 91 A's chosen folder, as AddSourceDialog.xaml)
def add_dialog(chosen_name, chosen_path, inner, footer_left, buttons, width=780):
    tiles = (f'<div class="addtile">{ic("film", SECONDARY, 22)}<div class="t" style="margin-top:2px">Archivos</div><div class="s">Vídeo o audio. Cada archivo es una fuente.</div></div>'
             f'<div class="addtile on">{ic("folder", SECONDARY, 22)}<div class="t" style="margin-top:2px">Carpeta</div><div class="s">Sus vídeos y audios, también los que aparezcan después.</div></div>'
             f'<div class="addtile">{ic("link", ACCENT, 22)}<div class="t" style="margin-top:2px">Enlace</div><div class="s">Un vídeo de YouTube o Twitch.</div></div>')
    chosen = (f'<div class="chosen"><div class="spread" style="gap:10px"><div class="row" style="gap:9px;min-width:0">{ic("folder", ACCENT, 16)}'
              f'<span style="font-size:13px;white-space:nowrap">{chosen_name} · {chosen_path}</span></div><span class="link" style="font-size:13px">Cambiar</span></div>'
              f'{inner["in_chosen"]}</div>')
    return f"""<div class="scrim"><div class="modal" style="width:{width}px;display:flex;flex-direction:column;gap:16px">
<div class="spread"><h2 style="font-size:24px">Añadir fuente</h2>{ic("x", SECONDARY, 20)}</div>
<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:12px;margin-top:2px">{tiles}</div>
{chosen}
{inner["below"]}
<div class="spread" style="margin-top:6px">{footer_left}<div class="row">{buttons}</div></div></div></div>"""


def count_line():
    return (f'<div class="row" style="gap:9px;margin-top:8px;padding-top:8px;border-top:1px solid var(--border)">{ic("wave", SECONDARY, 16)}'
            f'<span><b style="font-weight:600">{FILES} archivos de audio y vídeo</b> <span class="secondary">· {SIZE}</span></span></div>')


BIG_TITLE = "Esta carpeta es muy grande"
BIG_TEXT = f"Copiar, transcribir y preparar tantos archivos llevará {LONG} en este PC y ocupará unos {SIZE} más en el disco."


def big_warning():
    return (f'<div class="banner warn" style="padding:12px 16px">{ic("alert", WARN, 20)}<div class="grow">'
            f'<div class="t">{BIG_TITLE}</div><div class="s" style="line-height:1.45">{BIG_TEXT}</div></div></div>')


DRIVE = f'<span class="row small muted" style="gap:7px">{ic("drive", MUTED, 14)}Disco C: · 418 GB libres</span>'
DROP_HINT = '<span class="small muted">También puedes arrastrar archivos o carpetas a la página.</span>'


# ================================================================= 176 · adding a folder with very many files
def screen_176():
    empty = project_banner(sources=0, size="60 KB") + sources_empty()

    # A: the dialog counts the folder and asks; «Cancelar» is the default button.
    dlg = add_dialog(FOLDER, FOLDER_PATH, {"in_chosen": count_line(), "below": big_warning()}, DRIVE,
                     btn("Cancelar", "default") + btn('<b style="font-weight:600">Añadir igualmente</b>'))
    page("176-carpeta-A-confirmar", empty, overlay=dlg, status=STATUS,
         tip="Antes de añadir una carpeta muy grande, Clipper la cuenta y pregunta.")

    # B: the folder enters paused; nothing is copied until «Empezar».
    strip = f"""<div class="banner info" style="margin:0 0 12px;padding:12px 16px;align-items:flex-start">{ic("info", ACCENT, 20)}<div class="grow">
<div class="t">Las carpetas muy grandes se añaden en pausa</div>
<div class="s">«{FOLDER}» tiene {FILES} archivos: copiarlos, transcribirlos y prepararlos llevaría {LONG} en este PC y unos {SIZE} más en el disco. Pulsa «Empezar» cuando quieras.</div></div>
{ic("x", SECONDARY, 14)}</div>"""
    span = (f'<div class="spread" style="padding-right:10px">{pill("● En pausa · " + FILES + " archivos sin empezar", "warn")}'
            f'{btn("Empezar", "compact primary", "play", ON_ACCENT)}</div>')
    rows = folder_row(expanded=False, span=span)
    body = project_banner(size="3 MB") + sources_panel(sources_header() + sources_table(rows), above=strip)
    page("176-carpeta-B-anadida-en-pausa", body, status=STATUS,
         tip="Una carpeta en pausa ya es una fuente del proyecto, pero no se copia nada hasta que pulses «Empezar».")

    # C: the dialog offers a first part of the folder, the whole folder or nothing.
    below = big_warning() + (f'<div class="small secondary" style="line-height:1.45">Los primeros 500 por orden de nombre, unos 90 MB. '
                             f'Los demás quedan como excluidos y puedes incluirlos cuando quieras.</div>')
    dlg = add_dialog(FOLDER, FOLDER_PATH, {"in_chosen": count_line(), "below": below}, "<span></span>",
                     btn("Cancelar") + btn(f"Añadir los {FILES}") + btn("Añadir solo los primeros 500", "primary default"))
    page("176-carpeta-C-elegir-cuantos", empty, overlay=dlg, status=STATUS,
         tip="Con los primeros 500 puedes probar el proyecto antes de añadir el resto.")

    # D: refused over 1.000 files, in 177 A's style; the only way on is another folder (D249).
    banner = (f'<div class="banner err" style="padding:12px 16px">{ic("alert", ERR, 20)}<div class="grow">'
              f'<div class="t">Esta carpeta tiene demasiados archivos</div><div class="s" style="line-height:1.45">'
              f'Clipper añade carpetas de hasta 1.000 archivos. Elige una subcarpeta, o añade sus archivos por partes con «Archivos».</div></div></div>')
    dlg = add_dialog(FOLDER, FOLDER_PATH, {"in_chosen": count_line(), "below": banner}, DROP_HINT,
                     btn("Cancelar") + btn("Elegir otra carpeta…", "primary", "folder", ON_ACCENT))
    page("176-carpeta-D-rechazada", empty, overlay=dlg, status=STATUS,
         tip="Las carpetas de más de 1.000 archivos no se pueden añadir como fuente.")


# ================================================================= 177 · a folder inside Clipper's library
LIB_TITLE = "Esta carpeta es de la biblioteca de Clipper"
LIB_TEXT = "Guarda los clips del proyecto «Rick and Mory». Si la añades, Clipper trataría cada clip como un episodio nuevo."


def screen_177():
    empty = project_banner(sources=0, size="60 KB") + sources_empty()

    # A: refused; the only way on is another folder.
    banner = (f'<div class="banner err" style="padding:12px 16px">{ic("library", ERR, 20)}<div class="grow">'
              f'<div class="t">{LIB_TITLE}</div><div class="s" style="line-height:1.45">{LIB_TEXT} '
              f'Elige la carpeta con los vídeos o audios originales.</div></div></div>')
    dlg = add_dialog("clips", CLIPS_PATH, {"in_chosen": "", "below": banner}, DROP_HINT,
                     btn("Cancelar") + btn("Elegir otra carpeta…", "primary", "folder", ON_ACCENT))
    page("177-biblioteca-A-rechazada", empty, overlay=dlg, status=STATUS,
         tip="Las carpetas de la biblioteca de Clipper no se pueden añadir como fuente.")

    # B: warned, «Cancelar» by default, and allowed.
    banner = (f'<div class="banner warn" style="padding:12px 16px">{ic("library", WARN, 20)}<div class="grow">'
              f'<div class="t">{LIB_TITLE}</div><div class="s" style="line-height:1.45">{LIB_TEXT}</div></div></div>')
    dlg = add_dialog("clips", CLIPS_PATH, {"in_chosen": "", "below": banner}, DROP_HINT,
                     btn("Cancelar", "default") + btn('<b style="font-weight:600">Añadir igualmente</b>'))
    page("177-biblioteca-B-aviso", empty, overlay=dlg, status=STATUS,
         tip="Una carpeta de la biblioteca se puede añadir, pero Clipper avisa antes.")


# ================================================================= 178 · pausing the work on the sources
META_178 = "15 h 37 min · 1,1 GB de audio en el proyecto"
VOICES_178 = f'<span style="color:{WARN}">185 min sin reconocer</span>'


def folder_178(paused=False, span="", more_on=False):
    prep = pill(f"● En pausa · {PREPARED} de {FILES}", "warn") if paused else pill(f"{PREPARED} de {FILES} preparados", "info")
    return folder_row(expanded=True, duration="15 h 37 min", lang="Inglés", prep=prep, voices=VOICES_178, span=span, more_on=more_on)


def table_178(paused=False, span="", more_on=False):
    return sources_table(folder_178(paused, span, more_on) + tools_row() + episodes(paused))


def screen_178():
    # A: the page's progress with «Pausar» beside it; then the same page paused.
    run = (f'<div class="strip">{st_dot("", ACCENT)}<span style="font-size:13px;font-weight:600;white-space:nowrap;margin-left:-8px">'
           f'Preparando {PREPARED} de {FILES}</span><div class="bar"><i style="width:2%"></i></div>'
           f'<span class="small secondary" style="white-space:nowrap">2 %</span>{btn("Pausar", "compact", "pause")}</div>')
    body = project_banner(size="1,2 GB") + sources_panel(sources_header(META_178) + run + table_178())
    page("178-pausa-A1-en-fuentes", body, status=STATUS,
         tip="«Pausar» detiene la copia, el idioma, la transcripción y la preparación de todas las fuentes del proyecto.")
    stop = (f'<div class="strip" style="border-color:#6b5730;background:#1C1810">{st_dot("", WARN)}'
            f'<span style="font-size:13px;font-weight:600;white-space:nowrap;margin-left:-8px;color:{WARN}">En pausa · {PREPARED} de {FILES} preparados</span>'
            f'<div class="bar" style="opacity:.55"><i style="width:2%"></i></div><span class="small secondary" style="white-space:nowrap">2 %</span>'
            f'{btn("Reanudar", "compact primary", "play", ON_ACCENT)}</div>')
    body = project_banner(size="1,2 GB") + sources_panel(sources_header(META_178) + stop + table_178(paused=True))
    page("178-pausa-A2-en-pausa", body, status=STATUS,
         tip="Lo ya preparado se conserva; al reanudar, Clipper sigue donde lo dejó.")

    # B: one «Pausar» in the project banner, for the sources and the extraction together, on every tab.
    tip_html = (f'<div class="tooltip" style="right:80px;top:96px">Pausa la preparación de las fuentes y la extracción</div>')
    body = project_banner(size="1,2 GB", extra_pill=pill(f"● Preparando {PREPARED} de {FILES}", "info"),
                          actions=btn("Pausar", icon="pause"), after_actions=tip_html)
    body += sources_panel(sources_header(META_178) + table_178())
    page("178-pausa-B1-en-el-proyecto", body, status=STATUS,
         tip="El botón está en el banner del proyecto: se ve en todas sus pestañas, como el de la extracción.")
    body = project_banner(size="1,2 GB", extra_pill=pill(f"● En pausa · {PREPARED} de {FILES}", "warn"),
                          actions=btn("Reanudar", "primary", "play", ON_ACCENT))
    body += sources_panel(sources_header(META_178) + table_178(paused=True))
    page("178-pausa-B2-en-pausa", body, status=STATUS,
         tip="En pausa no se copia, no se prepara y no se extrae nada en este proyecto hasta que pulses «Reanudar».")

    # C: per folder, in its row and in its «⋯» menu.
    span = (f'<div class="row" style="gap:0"><div style="width:228px;flex:none">{pill(f"{PREPARED} de {FILES} preparados", "info")}</div>'
            f'<div class="spread grow" style="padding-left:12px;padding-right:6px">{VOICES_178}{btn("Pausar", "compact", "pause")}</div></div>')
    menu = (f'<div class="menu" style="right:24px;top:136px;width:290px">'
            f'<div class="mi new">{ic("pause")}Pausar</div>'
            f'<div class="mi off">{ic("refresh", "#6E6D75")}Reintentar</div>'
            f'<div class="mi">{ic("external")}Abrir la carpeta original</div><div class="sep"></div>'
            f'<div class="mi danger">{ic("trash", ERR)}Quitar fuente</div></div>')
    body = project_banner(size="1,2 GB") + sources_panel(sources_header(META_178) + table_178(span=span, more_on=True) + menu)
    page("178-pausa-C1-por-carpeta", body, status=STATUS,
         tip="Cada carpeta se pausa por separado; las demás fuentes del proyecto siguen.")
    span = (f'<div class="row" style="gap:0"><div style="width:228px;flex:none">{pill(f"● En pausa · {PREPARED} de {FILES}", "warn")}</div>'
            f'<div class="spread grow" style="padding-left:12px;padding-right:6px">{VOICES_178}{btn("Reanudar", "compact primary", "play", ON_ACCENT)}</div></div>')
    body = project_banner(size="1,2 GB") + sources_panel(sources_header(META_178) + table_178(paused=True, span=span))
    page("178-pausa-C2-en-pausa", body, status=STATUS,
         tip="Una carpeta en pausa no se copia ni se prepara hasta que la reanudes; su «⋯» dice «Reanudar».")


# ================================================================= 179 · deleting a project from Proyectos (ProjectsView.xaml)
PROJECTS = [("R3", "c-violet", PROJECT, 1, 0, "0", "—", "Hace 1 h"),
            ("RM", "c-amber", "Rick and Mory", 1, 4, "4.120", "312", "Ayer"),
            ("MA", "c-blue", "Mandalorian", 2, 4, "171", "12", "Hace 3 días"),
            ("ET", "c-teal", "Escape from Tarkov", 5, 9, "642", "58", "Hace 6 días"),
            ("CF", "c-amber", "Collinfurze", 1, 2, "37", "—", "Hace 9 días")]


def projects_body(act, hover=None, overlay_in=""):
    rows = ""
    for ini, cls, name, src, voices, clips, review, when in PROJECTS:
        n = f"{src} fuente{'s' if src != 1 else ''}"
        rows += (f'<div class="prow{" hover" if name == hover else ""}"><div class="row"><div class="cover sm {cls}">{ini}</div>'
                 f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">{n}</div></div></div>'
                 f'<span>{src}</span><span>{voices}</span><span>{clips}</span><span class="muted">{review}</span><span>{pill(n, "info")}</span>'
                 f'<span class="secondary">{when}</span><span class="act">{act(name)}</span></div>')
    head = ('<div class="prow head"><span>Proyecto</span><span>Fuentes</span><span>Voces</span><span>Clips</span><span>Por revisar</span>'
            '<span>Estado</span><span>Actividad</span><span></span></div>')
    return f"""<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">TU BIBLIOTECA</div><h1>Proyectos</h1>
<p class="subtitle">Convierte vídeos y audios en clips listos para tu soundboard.</p></div>
<div class="row" style="margin-top:20px">{btn("Crear proyecto", "primary", "plus", ON_ACCENT)}</div></div>
<div class="spread" style="margin:22px 0 14px"><span class="small eyebrow">5 proyectos</span>
<div class="field placeholder" style="width:260px">{ic("search")}<span style="margin-left:8px">Buscar un proyecto</span></div></div>
<div class="panel" style="padding:6px 8px;flex:1;min-height:0;position:relative">{head}{rows}{overlay_in}</div>"""


def project_menu(style):
    return (f'<div class="menu" style="{style};width:300px">'
            f'<div class="mi">{ic("arrow")}Abrir<span class="k">Intro</span></div>'
            f'<div class="mi">{ic("pencil")}Renombrar<span class="k">F2</span></div>'
            f'<div class="mi">{ic("external")}Abrir carpeta en el Explorador</div><div class="sep"></div>'
            f'<div class="mi danger hover">{ic("trash", ERR)}Eliminar proyecto…<span class="k" style="color:{ERR};opacity:.75">Supr</span></div></div>')


def screen_179():
    # A: «⋯» at the end of every row, its menu open on «Rick and Mory 3».
    def dots(name):
        return f'<span class="ibtn{" on" if name == PROJECT else ""}">{ic("dots", TEXT, 16, 2.6)}</span>'
    body = projects_body(dots, hover=PROJECT, overlay_in=project_menu("right:14px;top:108px"))
    page("179-eliminar-A-menu-en-la-fila", body, status="CrossVoice Clipper · 5 proyectos",
         tip="«⋯» abre las acciones de un proyecto sin abrirlo; Supr también lo elimina.")

    # B: right click anywhere on the row; the hovered or selected row shows a bin at its end.
    def trash(name):
        return f'<span class="ibtn danger">{ic("trash", ERR, 15)}</span>' if name == PROJECT else ""
    body = projects_body(trash, hover=PROJECT, overlay_in=project_menu("left:520px;top:86px"))
    page("179-eliminar-B-clic-derecho", body, status="CrossVoice Clipper · 5 proyectos",
         tip="Clic derecho en un proyecto muestra sus acciones; la papelera de la fila lo elimina.")


for build in (screen_176, screen_177, screen_178, screen_179):
    build()
print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
