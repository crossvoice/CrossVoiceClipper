"""Generate the Voces mockups of 2026-12-22 as HTML; render.ps1 makes the PNGs.

Screens: where Voces offers a voice I keep saying «No» to as a possible new character (225, three alternatives), and what the
three alternatives share (226): the voice named, «No me interesa», and the same offer for «No» given on a character's
suggestions. The shell helpers are copied from the N2 generator; pages share clipper.css and the approved s0.css to s10.css.
Interface copy is Spanish (my language); the project «Patrulla Galáctica», its characters, files and lines are made up.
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
VERSION = "1.2.0"
ACCENT = "#58A6FF"
TEAL = "#4FD1C5"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
TEXT = "#F4F1EB"

P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "undo": '<path d="M9 14L4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-3"/>',
    "chevl": '<path d="M15 6l-6 6 6 6"/>',
    "chev": '<path d="M9 6l6 6-6 6"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "user": '<circle cx="12" cy="8" r="4"/><path d="M4 21c1.5-4 4.5-6 8-6s6.5 2 8 6"/>',
    "userq": '<circle cx="10" cy="8" r="4"/><path d="M3 21c1.3-4 4-6 7-6 1.4 0 2.7.4 3.8 1.1"/><path d="M17 15.5a2 2 0 1 1 2.6 1.9c-.4.2-.6.5-.6.9V19M19 21.5v.1"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "film": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 5v14M17 5v14M3 9h4M3 15h4M17 9h4M17 15h4"/>',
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


EXTRA_CSS = """<style>
.pb { border-radius:50%; border:1px solid var(--border); display:inline-flex; align-items:center; justify-content:center; background:var(--surface); flex:none; }
.entry { display:flex; gap:10px; align-items:flex-start; padding:9px 10px; border:1px solid transparent; border-radius:8px; }
.entry.on { border-color:var(--accent); background:var(--selected-soft); }
.entry .av { width:30px; height:30px; border-radius:50%; border:1px dashed var(--secondary); display:inline-flex; align-items:center; justify-content:center; flex:none; font-size:11px; color:var(--secondary); }
.entry .av.solid { border-style:solid; }
.eyebrow { font-size:12px; letter-spacing:.08em; text-transform:uppercase; color:#58A6FF; display:flex; gap:8px; align-items:center; font-weight:600; }
.prow { display:flex; gap:12px; align-items:center; padding:9px 14px; border:1px solid var(--border); border-radius:8px; background:var(--raised); }
.key { font-size:12px; color:var(--muted); margin-right:6px; }
.field { padding:8px 12px; border:1px solid var(--secondary); border-radius:6px; background:var(--surface); color:var(--muted); min-width:240px; }
.strip { border:1px solid #2b5a8a; background:linear-gradient(90deg,#0E2238,#101318); border-radius:8px; padding:12px 14px; }
.ok-line { color:#69DA9B; }
</style>"""


def page(name, body, *, tip, status="CrossVoice Clipper · Patrulla Galáctica"):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}{EXTRA_CSS}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar()}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:{OK};margin-right:6px">{ic("bulb", OK, 13)}</span>{tip}<span class="right">{status}</span></div>
</div></body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None, color=None, style=""):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}" style="{style}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def play(size=30):
    return f'<span class="pb" style="width:{size}px;height:{size}px">{ic("play", TEXT, 13, 1.5, TEXT)}</span>'


def banner():
    tabs = [("Resumen", None), ("Fuentes", 12), ("Voces", 3), ("Extracción", None), ("Biblioteca", 840), ("Compositor", None),
            ("Exportación", None), ("Ajustes del proyecto", None)]
    t = "".join(f'<div class="tab {"on" if label == "Voces" else ""}">{label}'
                + (f' <span class="count">{count}</span>' if count is not None else "") + '</div>' for label, count in tabs)
    return f"""<div class="back" style="margin-bottom:8px">← Proyectos</div>
<div class="panel hero" style="padding:10px 18px"><div class="spread"><div class="row" style="gap:16px">
<div class="cover c-blue" style="width:58px;height:58px;font-size:22px">PG</div><div><h2 style="font-size:22px">Patrulla Galáctica</h2>
<div class="small secondary" style="margin:2px 0 5px">Creado el 18 dic · Biblioteca\\Patrulla Galáctica · Game communication · 4,2 GB</div>
<div class="row" style="gap:6px">{pill("12 fuentes")} {pill("● Voces por confirmar", "warn")}</div></div></div>
<div class="row"><span class="btn icon">{ic("dots")}</span></div></div></div>
<div class="tabs" style="margin:10px 0 12px">{t}</div>"""


CHARACTERS = [("CV", "Capitana Vega", "24 referencias · exigencia automática", f'<span style="color:{OK}">✓ Se reconoce · respuestas 91 % estables</span>'),
              ("RK", "Robot K-9", "13 referencias · exigencia automática", f'<span style="color:{OK}">✓ Se reconoce · respuestas 84 % estables</span>'),
              ("DZ", "Doctor Zorn", "2 referencias · le falta 1", f'<span style="color:{WARN}">● Faltan muestras</span>')]

NEW_VOICE = [("«Ya os dije que el motor no aguanta.»", "Patrulla.S01E02.mkv · 4:12 · 1,8 s"),
             ("«Nadie toca mis herramientas.»", "Patrulla.S01E05.mkv · 17:40 · 1,4 s"),
             ("«¿Otra vez la luz roja?»", "Patrulla.S02E01.mkv · 2:55 · 1,1 s"),
             ("«Esto lo arreglo yo en un minuto.»", "Patrulla.S01E02.mkv · 21:03 · 1,9 s"),
             ("«Volved a vuestros puestos, ya.»", "Patrulla.S02E03.mkv · 9:18 · 1,6 s"),
             ("«Hay algo raro en el casco.»", "Patrulla.S01E07.mkv · 13:27 · 1,3 s")]


def left_list(extra_entry="", pool_on=True, characters=CHARACTERS, pool_text="31 de 55 · de 12 archivos preparados"):
    chars = "".join(f"""<div class="entry"><span class="av solid">{av}</span><div><b style="font-weight:600">{name}</b>
<div class="small secondary">{sub}</div><div class="small">{state}</div></div></div>""" for av, name, sub, state in characters)
    pool = f"""<div class="entry {"on" if pool_on else ""}"><span class="av" style="border-color:{ACCENT}">{ic("wave", ACCENT, 14)}</span><div>
<b style="font-weight:600">Muestras por asignar</b><div class="small secondary">{pool_text}</div></div></div>"""
    return f"""<div class="panel" style="padding:14px;display:flex;flex-direction:column;gap:2px;min-height:0">
<div class="spread" style="margin-bottom:8px"><h3>Voces</h3>{btn("Añadir personaje", "compact", "plus")}</div>
<div class="small muted" style="margin:6px 0 4px;font-weight:600">PERSONAJES</div>{chars}
<div class="small muted" style="margin:12px 0 4px;font-weight:600">POR CONFIRMAR</div>{pool}{extra_entry}</div>"""


def new_entry(on=False, sub="7 «No» en 5 archivos"):
    return f"""<div class="entry {"on" if on else ""}"><span class="av" style="border-color:{WARN}">{ic("userq", WARN, 15)}</span><div>
<b style="font-weight:600">Una voz que sigues rechazando</b><div class="small secondary">{sub}</div>
<div class="small" style="color:{WARN}">● ¿Es un personaje?</div></div></div>"""


def phrase_rows(rows=NEW_VOICE, size=30, more=1):
    out = "".join(f"""<div class="prow">{play(size)}<div><div style="font-weight:600">{text}</div><div class="small secondary">{where}</div></div></div>"""
                  for text, where in rows)
    if more:
        words = "frase más" if more == 1 else "frases más"
        out += f'<div class="small secondary" style="padding:2px 4px">y {more} {words} con esa voz, que también dijiste que no</div>'
    return out


def name_row(primary="Crear personaje con estas 7 frases"):
    return f"""<div class="row" style="gap:10px;flex-wrap:wrap"><span class="field">Nombre del personaje</span>
{btn(primary, "primary", "check", "#0A0A08")}{btn("No me interesa")}</div>"""


def body(left, right, cols="300px 1fr"):
    return banner() + f'<div style="display:grid;grid-template-columns:{cols};gap:14px;flex:1;min-height:0">{left}{right}</div>'


# ================================================================= 225 · where the possible new character is offered
def offer_a():
    right = f"""<div class="panel" style="padding:18px 24px;display:flex;flex-direction:column;gap:10px;min-height:0;background:linear-gradient(180deg,#0E1B2C,#101318 70%);border-color:#2b5a8a">
<div class="eyebrow">{ic("userq", ACCENT, 15)}Posible personaje nuevo</div>
<h2 style="font-size:24px">Has dicho «No» 7 veces a una voz que suena igual</h2>
<div class="secondary">En 5 archivos. Escúchala: si es un personaje que quieres, ponle nombre y esas 7 frases serán sus referencias. Mientras no contestes,
las muestras que se le parecen van al final de «Muestras por asignar».</div>
<div style="display:flex;flex-direction:column;gap:7px;margin-top:2px">{phrase_rows(NEW_VOICE[:5], 28, more=2)}</div>
<h3 style="margin-top:4px">¿Es un personaje que quieres?</h3>
{name_row()}
<div class="small muted">«No me interesa» deja sus frases como «No es de la lista» y no te la vuelve a ofrecer, salvo que le digas «No» tres veces más.</div></div>"""
    page("225-voz-nueva-A-por-confirmar", body(left_list(new_entry(on=True), pool_on=False), right),
         tip="Una voz a la que dices «No» una y otra vez aparece en «Por confirmar», como un archivo de una sola voz.")


def offer_a2():
    """225 A iterated: the moment's video of the phrase chosen, as the deck has it (D221, D224), its phrases beside it."""
    frame = (f'<div style="position:relative;width:100%;aspect-ratio:16/9;border-radius:8px;overflow:hidden;'
             f'background:linear-gradient(135deg,#1b2433,#0d1117 55%,#3a2a14);border:1px solid var(--border)">'
             f'<div style="position:absolute;left:30%;top:24%;width:18%;height:64%;border-radius:40% 40% 10% 10%;background:#6b5a3a;opacity:.85"></div>'
             f'<div style="position:absolute;left:34%;top:12%;width:10%;height:20%;border-radius:50%;background:#c9b8a4;opacity:.8"></div>'
             f'<div style="position:absolute;left:58%;top:30%;width:16%;height:58%;border-radius:40% 40% 10% 10%;background:#3b4a5a;opacity:.7"></div>'
             f'<div style="position:absolute;left:0;right:0;bottom:0;padding:6px 10px;background:linear-gradient(transparent,#000a);font-size:13px">«Ya os dije que el motor no aguanta.»</div></div>')
    bar = (f'<div style="position:relative;height:6px;border-radius:3px;background:var(--border);margin-top:10px">'
           f'<div style="position:absolute;left:36%;width:26%;top:0;bottom:0;background:{ACCENT};opacity:.35;border-radius:3px"></div>'
           f'<div style="position:absolute;left:0;width:30%;top:0;bottom:0;background:{ACCENT};border-radius:3px"></div></div>')
    rows = ""
    for i, (text, where) in enumerate(NEW_VOICE[:4]):
        on = i == 0
        style = "border-color:var(--accent);background:var(--selected-soft)" if on else ""
        tag = f'<span class="small" style="color:{ACCENT}">en el vídeo</span>' if on else ""
        rows += (f'<div class="prow" style="{style}">{play(28)}<div style="flex:1"><div class="spread"><span style="font-weight:600">{text}</span>{tag}</div>'
                 f'<div class="small secondary">{where}</div></div></div>')
    rows += '<div class="small secondary" style="padding:2px 4px">y 3 frases más con esa voz, que también dijiste que no</div>'
    right = f"""<div class="panel" style="padding:18px 24px;display:flex;flex-direction:column;gap:10px;min-height:0;background:linear-gradient(180deg,#0E1B2C,#101318 70%);border-color:#2b5a8a">
<div class="eyebrow">{ic("userq", ACCENT, 15)}Posible personaje nuevo</div>
<h2 style="font-size:24px">Has dicho «No» 7 veces a una voz que suena igual</h2>
<div class="secondary">En 5 archivos. Escúchala: si es un personaje que quieres, ponle nombre y esas 7 frases serán sus referencias. Mientras no contestes,
las muestras que se le parecen van al final de «Muestras por asignar».</div>
<div style="display:grid;grid-template-columns:1.05fr 1fr;gap:18px;align-items:start;margin-top:4px">
<div>{frame}{bar}
<div class="row" style="gap:8px;margin-top:10px;flex-wrap:wrap">{btn("Reproducir", "primary compact", "play", "#0A0A08")}{btn("Repetir la frase", "compact", "undo")}{btn("Abrir en mi reproductor", "compact", "external")}</div>
<div class="small secondary" style="margin-top:8px">Patrulla.S01E02.mkv · 4:12</div></div>
<div style="display:flex;flex-direction:column;gap:7px"><div class="spread"><b style="font-weight:600">Sus frases</b><span class="small secondary">▶ la pone en el vídeo</span></div>{rows}
<h3 style="margin-top:8px">¿Es un personaje que quieres?</h3>
<span class="field">Nombre del personaje</span>
<div class="row" style="gap:10px;flex-wrap:wrap">{btn("Crear personaje con estas 7 frases", "primary", "check", "#0A0A08")}{btn("No me interesa")}</div>
<div class="small muted">«No me interesa» deja sus frases como «No es de la lista» y no te la vuelve a ofrecer, salvo que le digas «No» tres veces más.</div></div></div></div>"""
    page("225-voz-nueva-A2-por-confirmar-con-video", body(left_list(new_entry(on=True), pool_on=False), right),
         tip="▶ en una de sus frases la enseña en el vídeo del momento, como en «Muestras por asignar».")


def offer_b():
    answers = (f'<span class="btn" style="font-size:15px;padding:9px 14px;border-color:var(--accent);color:var(--accent)"><span class="key">1</span>Es un personaje nuevo…</span>'
               f'<span class="btn" style="font-size:15px;padding:9px 14px"><span class="key">2</span>No me interesa</span>')
    right = f"""<div class="panel" style="padding:18px 22px;display:flex;flex-direction:column;gap:12px;min-height:0">
<div class="spread"><div><h2 style="font-size:24px">Muestras por asignar</h2>
<div class="small secondary">Frases variadas de las fuentes preparadas. Escucha cada una y di quién habla: solo lo que confirmas se usa como referencia.</div></div>
{pill("31 de 55 asignadas", "info")}</div>
<div class="spread small secondary"><span>Muestras por asignar · 4 de 24</span><span>{btn("Saltar", "compact")} {btn("Anterior", "compact", "chevl")}</span></div>
<div style="height:4px;border-radius:2px;background:var(--border)"><div style="width:16%;height:4px;border-radius:2px;background:{ACCENT}"></div></div>
<div class="panel raised" style="padding:18px 20px;border-color:{WARN};background:linear-gradient(180deg,#1f1a10,#141416 60%)">
<div class="eyebrow" style="color:{WARN}">{ic("userq", WARN, 15)}Entre las muestras, una pregunta</div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:22px;margin-top:10px">
<div style="display:flex;flex-direction:column;gap:10px"><div style="font-weight:600;font-size:22px">Has dicho «No» 7 veces a una voz que suena igual</div>
<div class="secondary">En 5 archivos. ¿Es un personaje que quieres?</div>
<div class="row" style="gap:8px;flex-wrap:wrap">{answers}</div>
<div class="row" style="gap:10px;flex-wrap:wrap"><span class="field" style="border-color:var(--accent);color:{TEXT}">Ingeniero Brax</span>{btn("Crear personaje", "primary", "check", "#0A0A08")}</div>
<div class="small muted">Teclas 1–2. Con un nombre, sus 7 frases pasan a ser sus referencias; «No me interesa» la deja como está y no vuelve a salir.</div>
{btn("Confirmar y siguiente", "primary", "check", "#0A0A08", "opacity:.45;align-self:flex-start")}</div>
<div style="display:flex;flex-direction:column;gap:7px"><div class="spread"><b style="font-weight:600">Sus frases</b><span class="small secondary">las que dijiste que no</span></div>
{phrase_rows(NEW_VOICE[:5], 28, more=2)}</div></div></div></div>"""
    page("225-voz-nueva-B-en-la-baraja", body(left_list(), right),
         tip="La pregunta llega como una tarjeta más de «Muestras por asignar», en el sitio de la muestra siguiente.")


def offer_c():
    right = f"""<div class="panel" style="padding:18px 22px;display:flex;flex-direction:column;gap:12px;min-height:0">
<div class="spread"><div><h2 style="font-size:24px">Muestras por asignar</h2>
<div class="small secondary">Frases variadas de las fuentes preparadas. Escucha cada una y di quién habla: solo lo que confirmas se usa como referencia.</div></div>
{pill("31 de 55 asignadas", "info")}</div>
<div class="strip"><div class="spread"><div class="row" style="gap:10px">{ic("userq", ACCENT, 18)}<b style="font-weight:600">Has dicho «No» 7 veces a una voz que suena igual, en 5 archivos. ¿Es un personaje que quieres?</b></div>
<span class="small secondary">1 de 2 voces así</span></div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;margin-top:12px">{phrase_rows(NEW_VOICE[:4], 26, more=0)}</div>
<div class="small secondary" style="margin:6px 0 10px">y 3 frases más con esa voz</div>
{name_row()}</div>
<div class="spread small secondary"><span>Muestras por asignar · 4 de 24</span><span>{btn("Saltar", "compact")} {btn("Anterior", "compact", "chevl")}</span></div>
<div style="height:4px;border-radius:2px;background:var(--border)"><div style="width:16%;height:4px;border-radius:2px;background:{ACCENT}"></div></div>
<div style="display:grid;grid-template-columns:1fr 1fr;gap:16px;opacity:.55">
<div style="aspect-ratio:16/9;border-radius:8px;border:1px solid var(--border);background:linear-gradient(135deg,#1b2433,#0d1117 60%,#2a1d14);display:flex;align-items:flex-end;padding:8px 10px" class="small">«Coordenadas fijadas, capitana.»</div>
<div class="panel raised" style="padding:12px 14px;border-color:var(--accent)"><b style="font-weight:600;font-size:18px">«Coordenadas fijadas, capitana.»</b>
<div class="small secondary">Patrulla.S02E04.mkv · 6:41 · 1,7 s</div>
<div class="row" style="gap:8px;margin-top:10px;flex-wrap:wrap">{"".join(f'<span class="btn"><span class="key">{i + 1}</span>{a}</span>' for i, a in enumerate(["Capitana Vega", "Robot K-9", "Doctor Zorn", "+ Otro personaje", "No es de la lista"]))}</div></div></div></div>"""
    page("225-voz-nueva-C-franja-arriba", body(left_list(), right),
         tip="Una franja encima de las muestras pregunta por la voz que sigues rechazando; la muestra sigue debajo.")


# ================================================================= 226 · what the three alternatives share
def common():
    chars = CHARACTERS + [("IB", "Ingeniero Brax", "7 referencias · exigencia automática", f'<span style="color:{OK}">✓ Se reconoce · aprendiendo</span>')]
    done = f"""<div class="panel raised" style="padding:14px 16px"><div class="small muted" style="font-weight:600;margin-bottom:6px">CON UN NOMBRE</div>
<div class="row" style="gap:8px"><span class="ok-line">{ic("check", OK, 16)}</span><b style="font-weight:600">«Ingeniero Brax» creado con sus 7 frases como referencias</b></div>
<div class="small secondary" style="margin-top:4px">Ya se reconoce en todo el proyecto. Sus frases salen de las muestras y empiezan sus sugerencias. {btn("Deshacer", "compact", "undo")}</div>
<div class="small muted" style="margin-top:6px">Un nombre que ya es de un personaje añade las frases a ese personaje.</div></div>"""
    aside = f"""<div class="panel raised" style="padding:14px 16px"><div class="small muted" style="font-weight:600;margin-bottom:6px">«NO ME INTERESA»</div>
<div class="row" style="gap:8px"><b style="font-weight:600">Esa voz se queda como «No es de la lista»</b></div>
<div class="small secondary" style="margin-top:4px">No se vuelve a ofrecer, salvo que le digas «No» tres veces más. Sus muestras siguen al final.</div></div>"""
    nixon = f"""<div class="panel raised" style="padding:14px 16px"><div class="small muted" style="font-weight:600;margin-bottom:6px">DESDE LAS SUGERENCIAS DE UN PERSONAJE</div>
<div style="font-weight:600;font-size:18px">Has dicho 12 veces que no era Doctor Zorn a una voz que suena igual</div>
<div class="small secondary" style="margin-top:4px">Pasa cuando un actor pone voz a varios personajes. Mientras tanto, las sugerencias de Doctor Zorn ya no la proponen.</div>
<div style="display:flex;flex-direction:column;gap:6px;margin-top:10px">{phrase_rows(NEW_VOICE[:2], 26, more=0)}</div>
<div style="margin-top:10px">{name_row("Crear personaje con estas 12 frases")}</div></div>"""
    order = f"""<div class="panel raised" style="padding:14px 16px"><div class="small muted" style="font-weight:600;margin-bottom:6px">EL ORDEN DE LAS MUESTRAS (SIN CAMBIOS EN LA PANTALLA)</div>
<div class="small secondary">Primero, las voces que tus respuestas aún no conocen. Después, las que tus respuestas dicen que son de un personaje que ya se reconoce o de una voz a la que dijiste «No». Nunca dos seguidas de la misma voz.</div></div>"""
    right = f"""<div style="display:grid;grid-template-columns:1fr 1fr;gap:14px;align-content:start;min-height:0">{done}{aside}{nixon}{order}</div>"""
    page("226-voz-nueva-comun", body(left_list(characters=chars, pool_text="38 de 62 · de 12 archivos preparados"), right),
         tip="Con un nombre, el personaje nace ya reconocido; «No me interesa» no la vuelve a ofrecer.")


offer_a()
offer_a2()
offer_b()
offer_c()
common()
