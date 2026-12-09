"""Generate the S9 (robustness, retention and performance) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S9 needs: choosing the audio track of a file that brings several (91, three alternatives,
D129), what can happen with audio tracks (92) and the notices and messages S9 adds or corrects (93). Numbering
continues S8's 81-84. The shell helpers are copied from the S8 generator; pages share clipper.css, the approved
s0.css to s8.css and this folder's s9.css. Interface copy is Spanish (my language); projects, files,
tracks, counts and paths are illustrative.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s3-sources-20261118/s3.css", "../../s4-voices-20261119/s4.css",
       "../../s5-extraction-20261119/s5.css", "../../s7-library-editing-20261119/s7.css",
       "../../s8-exports-20261120/s8.css", "../s9.css"]
VERSION = "0.9.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
ERR = "#FF7772"
TEXT = "#F4F1EB"
LIBRARY = "Documentos\\CrossVoice Clipper\\Library"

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
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "link": '<path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1"/><path d="M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1"/>',
    "film": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 5v14M17 5v14M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "chevd": '<path d="M6 9l6 6 6-6"/>',
    "chevr": '<path d="M9 6l6 6-6 6"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "layers": '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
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


NAV = [
    ("projects", "grid", "Proyectos"),
    ("categories", "tag", "Categorías"),
    ("models", "chip", "Modelos"),
    ("exports", "export", "Exportación"),
    ("settings", "sliders", "Ajustes"),
]


def sidebar(active="projects"):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in NAV)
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


def listen(text="Escuchar"):
    return f'<span class="listen"><span class="pb2">{ic("play", "#0A0A08", 11, 1.5, "#0A0A08")}</span>{text}</span>'


def bar(pct):
    return f'<div class="bar"><div style="width:{pct}%"></div></div>'


# ================================================================= the Sources tab behind the dialogs
TABS = [("Resumen", None), ("Fuentes", 2), ("Voces", 4), ("Extracción", None), ("Biblioteca", 174),
        ("Exportación", None), ("Ajustes del proyecto", None)]


def banner(on="Fuentes", sources=2):
    t = "".join(f'<div class="tab {"on" if lab == on else ""}">{lab}'
                f'{f" <span class=count>{c}</span>" if c is not None else ""}</div>' for lab, c in TABS)
    return f"""<div class="back" style="margin-bottom:10px">← Proyectos</div>
<div class="panel hero" style="padding:12px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-blue" style="width:72px;height:72px;font-size:26px">MA</div><div><h2 style="font-size:24px">Mandalorian</h2>
<div class="small secondary" style="margin:3px 0 7px">Creado el 18 nov · Biblioteca\\Mandalorian · Game communication · 2,1 GB</div>
<div class="row" style="gap:6px">{pill(f"{sources} fuentes")} {pill("✓ Extracción terminada", "ok")}</div></div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon">{ic("dots")}</span></div></div></div>
<div class="tabs" style="margin:14px 0 14px">{t}</div>"""


def sources_table(extra_rows=""):
    head = (f'<div class="spread" style="margin-bottom:10px"><div class="row" style="gap:14px"><h3>2 fuentes</h3>'
            f'<span class="small secondary">10 h 41 min · 2,0 GB de audio en el proyecto</span></div>'
            f'<div class="row" style="gap:10px"><span class="small muted">Arrastra aquí archivos o carpetas, o pega un enlace</span>{btn("Añadir fuente", "compact primary", "plus")}</div></div>')
    rows = (f'<tr><td><span class="row" style="gap:10px">{ic("chevr", SECONDARY, 14)}{ic("folder", SECONDARY, 17)}<b style="font-weight:600">Temporada 1</b></span></td>'
            f'<td><span class="row" style="gap:8px">Carpeta <span class="watch" style="padding:1px 8px">{ic("eye", OK, 12)}vigilada</span></span></td><td class="tnum">5 h 41 min</td>'
            f'<td><span class="cell-select">Inglés</span></td><td>{pill("✓ 9 de 9 extraídos", "ok")}</td><td>{ic("dots", SECONDARY)}</td></tr>'
            f'<tr><td><span class="row" style="gap:10px">{ic("chevr", SECONDARY, 14)}{ic("folder", SECONDARY, 17)}<b style="font-weight:600">Temporada 1 · extras</b></span></td>'
            f'<td>Carpeta</td><td class="tnum">5 h 00 min</td><td><span class="cell-select">Inglés</span></td><td>{pill("✓ 16 de 16 extraídos", "ok")}</td><td>{ic("dots", SECONDARY)}</td></tr>'
            f'{extra_rows}')
    return (f'<div class="panel" style="padding:16px 20px;height:530px;box-sizing:border-box">{head}'
            f'<table class="compact"><tr><th style="width:30%">Fuente</th><th>Tipo</th><th>Duración</th><th>Idioma</th><th>Estado</th><th style="width:30px"></th></tr>{rows}</table></div>')


SEASON2 = "D:\\Series\\The Mandalorian\\Temporada 2"
TRACKS = [
    ("Inglés", "5.1 · pista principal", True),
    ("Español (España)", "5.1", False),
    ("Inglés", "estéreo · «Comentarios del director»", False),
]


def track_rows(chosen=1, numbers=True):
    out = ""
    for i, (lang, detail, _) in enumerate(TRACKS):
        num = f'<span class="num">{i + 1}</span>' if numbers else ""
        out += (f'<div class="trk{" on" if i == chosen else ""}">{num}<span class="rd"></span>'
                f'<div class="grow"><div class="n">{lang}</div><div class="d">{detail}</div></div>{listen()}</div>')
    return out


# ================================================================= 91 A · a step inside «Añadir fuente»
def tracks_a():
    tiles = (f'<div class="addtile">{ic("film", SECONDARY, 22)}<div class="t">Archivos</div><div class="s">Vídeo o audio. Cada archivo es una fuente.</div></div>'
             f'<div class="addtile on">{ic("folder", ACCENT, 22)}<div class="t">Carpeta</div><div class="s">Sus vídeos y audios, también los que aparezcan después.</div></div>'
             f'<div class="addtile">{ic("link", SECONDARY, 22)}<div class="t">Enlace</div><div class="s">Un vídeo de YouTube o Twitch.</div></div>')
    chosen = (f'<div class="dest" style="background:var(--raised)">{ic("folder", ACCENT, 16)}<span class="p"><b style="font-weight:600">Temporada 2</b>'
              f'<span class="secondary"> · {SEASON2} · 8 episodios · 5 h 12 min</span></span><span class="small" style="color:{ACCENT}">Cambiar</span></div>')
    modal = f"""<div class="scrim"><div class="modal" style="width:780px;display:flex;flex-direction:column;gap:14px">
<div class="spread"><h2 style="font-size:24px">Añadir fuente</h2>{ic("x", SECONDARY, 18)}</div>
<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:12px">{tiles}</div>
{chosen}
<div><div class="label" style="margin-bottom:3px">Pista de audio</div>
<div class="small secondary" style="margin-bottom:9px">Los 8 episodios traen 3 pistas de audio. Elige la que tenga las voces que quieres.</div>
<div style="display:flex;flex-direction:column;gap:7px">{track_rows(1)}</div></div>
<div class="small secondary" style="line-height:1.45">{ic("info", SECONDARY, 13)} Los episodios que aparezcan después en la carpeta usarán la misma pista. Si alguno no la trae, se usará su pista principal y lo verás en su fila.</div>
<div class="spread"><span class="small muted">Si un archivo trae una sola pista, se añade sin preguntar.</span>
<div class="row">{btn("Cancelar")}{btn("Añadir fuente", "primary")}</div></div></div></div>"""
    page("91-pista-A-paso-anadir", banner() + sources_table(), overlay=modal,
         tip="Arrastrar archivos o carpetas a la página abre este mismo diálogo cuando traen varias pistas.")


# ================================================================= 91 B · a dialog of its own, only when needed
def mini(seed):
    import random
    rnd = random.Random(seed)
    return "".join(f'<i style="height:{4 + int(rnd.random() * 26)}px"></i>' for _ in range(44))


def tracks_b():
    cards = ""
    for i, (lang, detail, main) in enumerate(TRACKS):
        sel = ' on' if i == 1 else ''
        tagline = pill("Principal", "ok") if main else ""
        cards += (f'<div class="tcard{sel}"><div class="spread"><span class="small muted">Pista {i + 1}</span>{tagline}</div>'
                  f'<div class="lang">{lang}</div><div class="d">{detail}</div><div class="mini">{mini(i + 3)}</div>'
                  f'<div class="spread">{listen("Escuchar 10 s")}<span class="small" style="color:{ACCENT if i == 1 else MUTED}">{"✓ Elegida" if i == 1 else "Elegir"}</span></div></div>')
    modal = f"""<div class="scrim"><div class="modal" style="width:860px;display:flex;flex-direction:column;gap:14px">
<div class="spread"><div><h2 style="font-size:24px">¿Qué pista de audio usamos?</h2>
<div class="small secondary" style="margin-top:4px">«Temporada 2» · 8 episodios con las mismas 3 pistas de audio. Clipper copia solo una.</div></div>{ic("x", SECONDARY, 18)}</div>
<div class="tcards">{cards}</div>
<div class="small secondary" style="line-height:1.45">{ic("info", SECONDARY, 13)} «Escuchar 10 s» reproduce un trozo del centro del primer episodio. Los episodios que aparezcan después usarán la misma pista; si alguno no la trae, se usará su pista principal.</div>
<div class="spread"><span class="small muted">Aparece al añadir, arrastrar o pegar archivos que traen varias pistas.</span>
<div class="row">{btn("Cancelar")}{btn("Usar «Español (España)»", "primary")}</div></div></div></div>"""
    page("91-pista-B-dialogo-propio", banner() + sources_table(), overlay=modal,
         tip="Si no sabes cuál es cada pista, escucha unos segundos de cada una.")


# ================================================================= 91 C · one row per file
def tracks_c():
    files = [
        ("S02E01.mkv", "Inglés 5.1 · Español 5.1 · Inglés (comentarios)", "Español (España)"),
        ("S02E02.mkv", "Inglés 5.1 · Español 5.1 · Inglés (comentarios)", "Español (España)"),
        ("Rodaje en Islandia.mp4", "Inglés · Español", "Español"),
        ("Entrevista Pedro Pascal.mkv", "Inglés · sin indicar", "Inglés"),
    ]
    rows = ""
    for name, tracks, use in files:
        warn = ' <span class="pill warn" style="margin-left:6px">elige tú</span>' if "sin indicar" in tracks else ""
        rows += (f'<tr><td><span class="row" style="gap:9px">{ic("film", SECONDARY, 16)}<b style="font-weight:600">{name}</b></span></td>'
                 f'<td class="secondary small">{tracks}{warn}</td>'
                 f'<td><div class="field select fsel">{use}</div></td><td>{listen()}</td></tr>')
    modal = f"""<div class="scrim"><div class="modal" style="width:960px;display:flex;flex-direction:column;gap:14px">
<div class="spread"><div><h2 style="font-size:24px">Pistas de audio</h2>
<div class="small secondary" style="margin-top:4px">4 de los archivos que has añadido traen varias pistas. Elige cuál copiar de cada uno.</div></div>{ic("x", SECONDARY, 18)}</div>
<div class="allrow"><span style="font-weight:600">Para todos</span><span class="small secondary">la pista en</span>
<div class="field select fsel" style="width:200px">Español</div><span class="small secondary">o la principal si no la traen</span><span class="grow"></span>{btn("Aplicar", "compact")}</div>
<table class="compact ttable"><tr><th style="width:30%">Archivo</th><th>Pistas</th><th>Usar</th><th></th></tr>{rows}</table>
<div class="spread"><span class="small muted">Los archivos con una sola pista se añaden sin preguntar.</span>
<div class="row">{btn("Cancelar")}{btn("Añadir 4 archivos", "primary")}</div></div></div></div>"""
    page("91-pista-C-tabla", banner() + sources_table(), overlay=modal,
         tip="Útil cuando sueltas archivos sueltos de procedencias distintas.")


# ================================================================= 92 what can happen with tracks
def tracks_sheet():
    one = (f'<div class="row" style="gap:10px">{ic("check", OK, 16)}<span>«Detrás de las cámaras.mp4» trae una sola pista: se añade al soltarlo, como hasta ahora.</span></div>')
    unknown = (f'<div class="trk on"><span class="num">1</span><span class="rd"></span><div class="grow"><div class="n">Pista 1</div><div class="d">idioma sin indicar · estéreo · pista principal</div></div>{listen()}</div>'
               f'<div class="trk"><span class="num">2</span><span class="rd"></span><div class="grow"><div class="n">Pista 2</div><div class="d">idioma sin indicar · estéreo</div></div>{listen()}</div>'
               '<div class="small secondary">Sin idioma en el archivo, la pista se nombra por su número; escucharla dice cuál es.</div>')
    mixed = ('<div class="small secondary" style="margin-bottom:4px">«Extras» · 8 archivos con pistas distintas</div>'
             f'<div class="trk on"><span class="rd"></span><div class="grow"><div class="n">Español</div><div class="d">la traen 6 de 8 archivos</div></div></div>'
             f'<div class="trk"><span class="rd"></span><div class="grow"><div class="n">Inglés</div><div class="d">la traen 8 de 8 archivos</div></div></div>'
             f'<div class="trk"><span class="rd"></span><div class="grow"><div class="n">Japonés</div><div class="d">la traen 2 de 8 archivos</div></div></div>'
             '<div class="small secondary">En una carpeta se elige por idioma. Un archivo sin ese idioma usa su pista principal.</div>')
    later = (f'<table class="compact"><tr><th>Episodio</th><th>Duración</th><th>Estado</th></tr>'
             f'<tr><td>S02E08</td><td class="tnum">38 min</td><td>{pill("✓ Lista para preparar", "ok")}</td></tr>'
             f'<tr><td>S02E09 <span class="tag mine" style="margin-left:6px">nuevo</span></td><td class="tnum">41 min</td>'
             f'<td><span class="state-warn">Pista principal: no traía Español (España)</span></td></tr></table>')
    which = (f'<div class="small secondary">Vista previa de «S02E03»</div><div style="font-weight:600;font-size:15px">S02E03 · 36 min</div>'
             f'<div class="row small secondary" style="gap:7px">{ic("volume", SECONDARY, 14)}Audio: Español (España) · pista 2 de 3 · copiado al proyecto: 98 MB</div>')
    change = ('<div>La pista se elige al añadir (D129). Para usar otra, quita la fuente y vuelve a añadirla: es otra copia del audio, '
              'que se prepara y se extrae de nuevo.</div>'
              f'<div class="row small secondary" style="gap:7px">{ic("link", SECONDARY, 14)}Los enlaces de YouTube y Twitch siguen usando el audio principal del vídeo.</div>')
    cases = (case(1, "Una sola pista", "archivos, carpetas, soltar o pegar", one)
             + case(2, "Pistas sin idioma", "cualquier alternativa", unknown)
             + case(3, "Carpeta con pistas distintas", "carpeta", mixed)
             + case(4, "Episodio nuevo sin la pista elegida", "carpeta vigilada · fila del episodio", later)
             + case(5, "Qué pista se usó", "vista previa del archivo", which)
             + case(6, "Cambiar de pista después", "fuente ya añadida", change))
    sheet("92-pistas-hoja-estados",
          '<div class="eyebrow">S9 · PISTAS DE AUDIO · COMÚN A 91 A, B Y C</div><h1>Qué puede pasar con las pistas de audio</h1>'
          '<div class="lead">Hasta S9 se copiaba siempre la primera pista. Con D129, si un archivo trae varias, Clipper pregunta cuál al añadirlo.</div>'
          f'<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{cases}</div>')


# ================================================================= 93 notices and messages S9 adds
def notices_sheet():
    moved = (f'<div class="banner info">{ic("info", ACCENT, 18)}<div class="grow"><div class="t">El traslado de la biblioteca se interrumpió</div>'
             f'<div class="s">Clipper se cerró mientras movía la biblioteca a D:\\Clipper. Ha devuelto a {LIBRARY} los 2 proyectos que ya se habían movido: no falta nada. Puedes volver a moverla desde Ajustes.</div></div>{btn("Entendido", "compact")}</div>')
    moved2 = (f'<div class="banner info">{ic("check", OK, 18)}<div class="grow"><div class="t">Traslado de la biblioteca terminado</div>'
              f'<div class="s">La biblioteca ya estaba en D:\\Clipper cuando Clipper se cerró. Se ha terminado de quitar la copia antigua de {LIBRARY}.</div></div>{btn("Entendido", "compact")}</div>')
    inline = (f'<div class="inline-err">{ic("alert", ERR, 16)}<div class="grow"><b style="font-weight:600">No se pudo guardar el clip.</b> '
              f'No hay espacio en el disco de la biblioteca. Libera espacio y vuelve a intentarlo.<div class="row" style="gap:8px;margin-top:8px">'
              f'{btn("Reintentar", "compact")}{btn("Descartar los cambios", "compact")}<span class="grow"></span><span class="diaglink">Ver diagnóstico</span></div></div></div>')
    reject = (f'<div class="inline-err">{ic("alert", ERR, 16)}<div class="grow"><b style="font-weight:600">No se pudo rechazar el clip.</b> '
              f'Algo falló al guardar la decisión. El clip sigue pendiente.<div class="row" style="gap:8px;margin-top:8px">{btn("Reintentar el rechazo", "compact")}'
              f'<span class="grow"></span><span class="diaglink">Ver diagnóstico</span></div></div></div>'
              '<div class="small secondary">Antes, «Reintentar» guardaba el clip en vez de rechazarlo.</div>')
    background = (f'<div class="banner err">{ic("alert", ERR, 18)}<div class="grow"><div class="t">Algo ha fallado</div>'
                  f'<div class="s">Clipper sigue funcionando. Los detalles están en el diagnóstico.</div></div>'
                  f'<div class="row" style="gap:8px">{btn("Ver diagnóstico", "compact")}{ic("x", SECONDARY, 16)}</div></div>'
                  '<div class="small secondary">Un fallo fuera de una acción, que antes no se veía.</div>')
    memory = (f'<div class="spread"><div><div style="font-weight:600">Qwen4-35B-A3B-UD-IQ2_M</div><div class="small secondary">Importado · 2 archivos · 12,4 GB</div></div>'
              f'<div style="text-align:right"><div class="measured"><b>13,7 GB</b> de memoria gráfica, medidos al cargarlo</div>'
              f'<div class="small muted">Antes: ≈ 28,9 GB estimados por el tamaño de sus archivos</div></div></div>')
    console = (f'<div class="small mono secondary" style="line-height:1.55">Grupo 3 de 9 · «I can bring you in warm…» → intimidate</div>'
               f'<div class="sep">Respuestas guardadas antes de cerrar Clipper</div>'
               f'<div class="small mono secondary" style="line-height:1.55">Grupo 4 de 9 · clasificando…</div>'
               '<div class="small secondary">El archivo en pausa sigue desde el grupo 4 tras reiniciar, sin repetir los grupos ya respondidos.</div>')
    start = (f'<div class="msgbox"><span class="x">×</span><div>CrossVoice Clipper no ha podido arrancar.<br>Los detalles están en el diagnóstico:<br>'
             f'%LOCALAPPDATA%\\CrossVoiceClipper\\diagnostics</div><span class="ok">Aceptar</span></div>'
             '<div class="small secondary">Antes mostraba el texto técnico del error, en inglés.</div>')
    first = (f'<div class="inline-err">{ic("alert", ERR, 16)}<div class="grow"><b style="font-weight:600">No se pudo descargar «Transcripción».</b> '
             f'Comprueba la conexión y vuelve a intentarlo.<div class="row" style="gap:8px;margin-top:8px">{btn("Reintentar", "compact")}'
             f'<span class="grow"></span><span class="diaglink">Ver diagnóstico</span></div></div></div>'
             '<div class="small secondary">En el primer arranque no se podía llegar a Ajustes.</div>')
    cases = (case(1, "Traslado interrumpido", "Proyectos · al arrancar", moved)
             + case(2, "Traslado interrumpido al final", "Proyectos · al arrancar", moved2)
             + case(3, "Error con «Ver diagnóstico»", "en la acción · todas las pestañas", inline)
             + case(4, "Reintentar lo que falló", "Biblioteca · editor", reject)
             + case(5, "Fallo en segundo plano", "aviso general", background)
             + case(6, "Memoria medida", "Modelos · fila del modelo", memory)
             + case(7, "«Modelo local» tras reiniciar", "Extracción · fila en pausa", console)
             + case(8, "Primer arranque", "descarga de modelos", first)
             + case(9, "No arranca", "antes de abrir la ventana", start))
    sheet("93-avisos-hoja",
          '<div class="eyebrow">S9 · AVISOS Y MENSAJES · COMÚN</div><h1>Avisos nuevos y mensajes corregidos</h1>'
          '<div class="lead">Lo que S9 añade cuando algo se interrumpe o falla, y los mensajes que dejan de mostrar texto técnico. Siguen los componentes aprobados; no hay alternativas.</div>'
          f'<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{cases}</div>')


tracks_a()
tracks_b()
tracks_c()
tracks_sheet()
notices_sheet()
print("written:", ", ".join(sorted(p.stem for p in OUT.glob("*.html"))))
