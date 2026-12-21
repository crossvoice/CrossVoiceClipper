"""Generate the M3 («One loudness for the clips») mockups as HTML; render.ps1 makes the PNGs.

Screens: where the levelling lives (180, three alternatives: automatic with a setting, automatic with a per-clip volume in the
Library, only at export) and a sheet of what levelling does to a Library's clips (181, common to all). The shell helpers are
copied from the M2 generator, with N1's side menu; the Library is 71 A with D241's reasons as LibraryView.xaml draws it in
1.1.0, Ajustes is 161 A's Procesado group, «Ajustes del proyecto» is 161 B's and Exportación is 81 B, as the 1.1.0 Desktop
shows them. Pages share clipper.css and the approved s0.css to s10.css. Interface copy is Spanish (my language). The project,
the clips and their levels are illustrative, in the ranges measured on the fixtures (research/clip-loudness).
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
ERR = "#FF7772"
TEXT = "#F4F1EB"
ON_ACCENT = "#0A0A08"
DIM = "#4a5566"

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "stop": '<rect x="6" y="6" width="12" height="12" rx="1.5"/>',
    "undo": '<path d="M9 14L4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-3"/>',
    "scissors": '<circle cx="6" cy="7" r="3"/><circle cx="6" cy="17" r="3"/><path d="M8.5 8.5L20 18M8.5 15.5L20 6"/>',
    "join": '<path d="M4 7h6v10H4M20 7h-6v10h6"/><path d="M10 12h4"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "level": '<path d="M4 20V10M9 20V6M14 20v-8M19 20V8"/><path d="M2 4h20" stroke-dasharray="2 2"/>',
    "puzzle": '<path d="M10 4a2 2 0 1 1 4 0v2h4v4h-2a2 2 0 1 0 0 4h2v4h-4v-2a2 2 0 1 0-4 0v2H6v-4h2a2 2 0 1 0 0-4H6V6h4z"/>',
    "voice": '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.5 3 14.5 0 18M12 3c-3 3.5-3 14.5 0 18"/>',
    "layers": '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2"/>',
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
.new {{ background:var(--selected-soft); box-shadow:inset 3px 0 0 var(--accent); }}
.lvl {{ display:inline-flex; align-items:center; gap:6px; font-size:12px; padding:2px 9px; border-radius:10px; border:1px solid #2b5a8a; color:{ACCENT}; background:var(--selected-soft); white-space:nowrap; }}
.vol {{ display:grid; grid-template-columns:auto 1fr auto auto; gap:14px; align-items:center; padding:10px 12px; border:1px solid var(--border); border-radius:8px; background:var(--raised); }}
.vol.new {{ border-color:#2b5a8a; }}
.vol .slider {{ background:#34343B; }}
.vol .sl {{ padding:0 22px; }}
.vol .ticks {{ position:relative; height:16px; font-size:11px; color:{MUTED}; margin-top:6px; }}
.vol .ticks span {{ position:absolute; transform:translateX(-50%); white-space:nowrap; }}
.vol .val {{ font-weight:600; font-variant-numeric:tabular-nums; min-width:58px; text-align:right; }}
.bars {{ display:grid; grid-template-columns:330px 1fr 230px; gap:6px 18px; align-items:center; font-size:13px; }}
.bars .h {{ font-size:12px; color:{MUTED}; letter-spacing:.06em; font-weight:600; }}
.bars .t {{ font-weight:600; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.bars .t i {{ font-style:normal; font-weight:400; color:{SECONDARY}; margin-left:6px; font-size:12px; }}
.bars .track {{ position:relative; height:34px; }}
.bars .track .b {{ position:absolute; height:12px; border-radius:3px; }}
.bars .track .b.before {{ top:3px; background:#55545c; }}
.bars .track .b.after {{ top:19px; background:{ACCENT}; }}
.bars .note {{ font-size:12px; color:{SECONDARY}; }}
.target {{ position:absolute; top:-6px; bottom:-6px; width:0; border-left:2px dashed {OK}; }}
.legend {{ display:flex; gap:18px; font-size:12px; color:{SECONDARY}; align-items:center; }}
.legend i {{ display:inline-block; width:22px; height:10px; border-radius:3px; margin-right:6px; vertical-align:-1px; }}
.facts {{ display:grid; grid-template-columns:repeat(4, 1fr); gap:12px; }}
.facts .f {{ border:1px solid var(--border); border-radius:8px; background:var(--surface); padding:12px 14px; font-size:13px; color:{SECONDARY}; line-height:1.45; }}
.facts .f b {{ display:block; color:{TEXT}; font-weight:600; font-size:14px; margin-bottom:4px; }}
</style>"""


def page(name, body, *, tip, status="CrossVoice Clipper · Mandalorian", active="projects", overlay=""):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}{EXTRA_CSS}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(active)}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>Consejo:</b><span style="color:{OK};margin-right:6px">{ic("bulb", OK, 13)}</span>{tip}<span class="right">{status}</span></div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def sheet(name, body):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = (f'<!doctype html><html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}{EXTRA_CSS}</head>'
            f'<body class="sheet"><div class="board">{body}</div></body></html>')
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def play(size=30):
    return f'<span class="pb" style="width:{size}px;height:{size}px">{ic("play", TEXT, 13, 1.5, TEXT)}</span>'


def toggle(on):
    return f'<span class="toggle{"" if on else " off"}"></span>'


# ================================================================= illustrative data
# A Mandalorian Library cut from the episodes' 5.1 mix, quiet as films are: speech around -38 LUFS, a scream louder, an effort
# sound much quieter, and one clip from a louder source. Levelling: -20 LUFS, a sample peak at most -1 dBFS, at most +24 dB up.
TARGET = -20
CLIPS = [
    # text, translation, character, category, state, reason, lufs, peak dBFS
    ("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", "Mando", "follow", "ok", "", -41, -24),
    ("I can bring you in warm, or I can bring you in cold.", "Puedo llevarte caliente o frío.", "Mando", "intimidate", "ok", "", -36, -19),
    ("The guild pays on delivery, my friend.", "El gremio paga a la entrega, amigo mío.", "Greef Karga", "thanks", "ok", "", -33, -15),
    ("Get down!", "¡Al suelo!", "Cara Dune", "hold", "ok", "", -27, -8),
    ("Hah!", "", "Mando", "laugh", "ok", "", -30, -12),
    ("Aaargh!", "", "Greef Karga", "scream", "warn", "El grupo del sonido no está claro", -24, -2),
    ("Mm.", "", "Mando", "effort", "warn", "Falta saber de quién es", -52, -33),
    ("This is the way.", "Este es el camino.", "Mando", "yes", "ok", "", -12, -0.5),
]
MAX_BOOST = 24


def levelled(lufs, peak):
    """The gain levelling applies: to the target, never past -1 dBFS, never more than MAX_BOOST up."""
    wanted = TARGET - lufs
    gain = min(wanted, MAX_BOOST, -1 - peak)
    note = "Igualado" if gain == wanted else ("Limitado por su pico" if gain == -1 - peak else f"Subida máxima +{MAX_BOOST} dB")
    if gain < 0 and gain == wanted:
        note = "Igualado (bajado)"
    return gain, note


def minus(v):
    return f"{v:.0f}".replace("-", "−")


def db(x):
    s = f"{x:+.0f}".replace("-", "−")
    return f"{s} dB"


# ================================================================= the project shell (ProjectView.xaml)
def tabs_html(on):
    tabs = [("Resumen", None), ("Fuentes", 2), ("Voces", 4), ("Extracción", None), ("Biblioteca", 171), ("Compositor", None),
            ("Exportación", None), ("Ajustes del proyecto", None)]
    t = ""
    for label, count in tabs:
        cnt = f' <span class="count">{count}</span>' if count is not None else ""
        t += f'<div class="tab {"on" if label == on else ""}">{label}{cnt}</div>'
    return f'<div class="tabs" style="margin:10px 0 12px">{t}</div>'


def banner(on):
    state = pill("2 fuentes", "info") + " " + pill("✓ Extracción terminada · 2 fuentes", "ok")
    return f"""<div class="back" style="margin-bottom:8px">← Proyectos</div>
<div class="panel hero" style="padding:10px 18px"><div class="spread"><div class="row" style="gap:16px">
<div class="cover c-teal" style="width:58px;height:58px;font-size:22px">MA</div><div><h2 style="font-size:22px">Mandalorian</h2>
<div class="small secondary" style="margin:2px 0 5px">Creado el 19 nov · Biblioteca\\Mandalorian · Game communication · 1,6 GB</div><div class="row" style="gap:6px">{state}</div></div></div>
<div class="row">{btn("Ver en la Biblioteca", "primary", "arrow", ON_ACCENT)}<span class="btn icon">{ic("dots")}</span></div></div></div>
{tabs_html(on)}"""


# ================================================================= the Library (71 A as LibraryView.xaml draws it in 1.1.0)
def lib_filters():
    seg1 = '<div class="seg"><span class="on">Clips</span><span>Cobertura</span></div>'
    seg2 = ('<div class="seg"><span class="on">Todos 171</span><span>Publicados 128</span><span>Dudosos 40</span>'
            '<span>Rechazados 3</span><span>Compuestas 0</span></div>')
    sel = "min-height:34px;padding:5px 10px;white-space:nowrap"
    search = f'<div class="search" style="flex:1;min-width:0;white-space:nowrap;overflow:hidden">{ic("search", MUTED, 14)}Buscar en el texto o la traducción</div>'
    selects = (f'<div class="field select" style="{sel};width:150px">Todos los personajes</div>'
               f'<div class="field select" style="{sel};width:150px">Todas las categorías</div>'
               f'<div class="field select" style="{sel};width:130px">Frases y sonidos</div>')
    return (f'<div style="display:flex;flex-direction:column;gap:8px"><div class="row" style="gap:8px">{seg1}{seg2}</div>'
            f'<div class="row" style="gap:8px">{search}{selects}</div></div>')


def state_cell(state, reason):
    if state == "ok":
        return '<span class="state-ok">✓ Publicado</span>'
    return f'<span class="state-warn">● Dudoso</span><div class="small secondary" style="margin-top:2px">{reason}</div>'


def lib_table(on):
    out = "<tr><th></th><th>Clip</th><th>Personaje</th><th>Categoría</th><th>Estado</th></tr>"
    for i, (text, tr, char, cat, state, reason, *_rest) in enumerate(CLIPS):
        trl = f'<div class="small secondary">ES: {tr}</div>' if tr else '<div class="small muted">Sin palabras</div>'
        cls = ' class="on"' if i == on else ""
        out += (f'<tr{cls}><td style="width:44px">{play(30)}</td><td><div style="font-weight:600">«{text}»</div>{trl}</td>'
                f'<td>{char}</td><td><span class="catchip">{cat}</span></td><td>{state_cell(state, reason)}</td></tr>')
    return f'<table class="compact">{out}</table>'


def wave(width, height, seed, scale, *, total=2.6):
    """The clip's waveform at the level it plays: scale 1 fills the box."""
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
    stp = 0.5 if total > 1.6 else 0.25
    for k in range(0, 12):
        rel = k * stp
        if rel > total:
            break
        label = "<b>0</b>" if k == 0 else (f'+{rel:.1f}' if stp == 0.5 else f'+{rel:.2f}').replace(".", ",")
        ticks.append(f'<span style="left:{rel / total * 100:.2f}%">{label}</span>')
    svg = f'<svg width="{width}" height="{height}" viewBox="0 0 {width} {height}">{"".join(parts)}</svg>'
    return f'<div class="wedit">{svg}<div class="ruler abs">{"".join(ticks)}</div></div>'


def ed_head(clip, extra_state="", meta="S01E03.mkv · 12:41–12:43 · 2,4 s · Clasificado por Qwen4 35B A3B"):
    text, tr, char, cat, state, reason, *_ = clip
    trl = f'<div class="small secondary" style="margin-top:3px">ES: {tr}</div>' if tr else ""
    st = (pill("✓ Publicado", "ok") + ' <span class="small secondary">Pasó todas las comprobaciones</span>' if state == "ok"
          else pill("● Dudoso", "warn") + f' <span class="small secondary">{reason}</span>')
    return (f'<div><div class="row" style="gap:12px;align-items:flex-start">{play(30)}<div class="grow"><div style="font-weight:600;font-size:17px">«{text}»</div>{trl}'
            f'<div class="small muted" style="margin-top:4px">{meta}</div></div></div>'
            f'<div class="spread" style="margin-top:8px"><div class="row" style="gap:6px">{st}</div>{extra_state}</div></div>')


def transport(seconds="2,4"):
    seg = '<div class="seg"><span class="on">Clip</span><span>Con contexto</span></div>'
    buttons = (btn("Escuchar", "sm primary", "play", ON_ACCENT) + btn("Dividir aquí", "sm dis", "scissors")
               + btn("Unir con el siguiente", "sm dis", "join") + btn("Deshacer", "sm dis", "undo"))
    return (f'<div class="edbar">{seg}<span class="time">0,0 / {seconds} s</span></div>'
            f'<div class="edbar">{buttons}</div>')


def fields(char, cat):
    return (f'<div class="edfields"><div><div class="label">Personaje</div><div class="field select">{char}</div></div>'
            f'<div><div class="label">Categoría</div><div class="field select">{cat}</div></div></div>')


SPEECH_DECIDED = [("check", OK, "Voz de Mando reconocida"), ("check", OK, "Categoría «follow» confirmada"), ("check", OK, "Bordes limpios"),
                  ("check", OK, "Transcripción segura"), ("check", OK, "Ruido limpiado")]
SPEECH_MODEL = "Modelo: «A request to stay close and follow.»<br>Comprobación: «fits»"


def decided(lines=None, model=SPEECH_MODEL):
    items = "".join(f'<span>{ic(i, c, 13)}{t}</span>' for i, c, t in (lines or SPEECH_DECIDED))
    m = f'<div class="small secondary" style="margin-top:8px">{model}</div>' if model else ""
    return f'<div><div class="label" style="margin-bottom:4px">CÓMO SE DECIDIÓ</div><div class="decided">{items}</div>{m}</div>'


def library(name, *, on=0, seconds=2.4, extra_state="", volume="", decided_lines=None, model=SPEECH_MODEL, meta=None, actions=None, wave_scale=0.86, tip):
    clip = CLIPS[on]
    left = (f'<div class="panel" style="padding:12px 14px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
            f'{lib_filters()}{lib_table(on)}</div>')
    actions = actions or (btn("Guardar cambios", "sm primary dis", "check") + btn("Rechazar", "sm danger", "x"))
    right = (f'<div class="panel" style="padding:16px 18px;display:flex;flex-direction:column;gap:12px;min-height:0">'
             f'{ed_head(clip, extra_state, *([meta] if meta else []))}{wave(520, 96, 11, wave_scale, total=seconds)}{transport(f"{seconds:.1f}".replace(".", ","))}{volume}{fields(clip[2], clip[3])}{decided(decided_lines, model)}'
             f'<div style="margin-top:auto"><div class="edacts">{actions}</div></div></div>')
    body = banner("Biblioteca") + f'<div style="display:grid;grid-template-columns:1fr 590px;gap:16px;height:604px">{left}{right}</div>'
    page(name, body, tip=tip)


# ================================================================= settings (161 A and 161 B as 1.1.0 draws them)
def settings_header(eyebrow, title, subtitle):
    return f'<div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1><p class="subtitle">{subtitle}</p></div>'


def set_row(icon, title, desc, control, new=False):
    cls = "setting-row new" if new else "setting-row"
    return (f'<div class="{cls}" style="padding:11px 18px"><span>{ic(icon, ACCENT, 20)}</span><div><div style="font-weight:600">{title}</div>'
            f'<div class="small secondary" style="margin-top:3px">{desc}</div></div><div class="row">{control}</div></div>')


def set_group(title, rows):
    return (f'<div class="small muted" style="margin:12px 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div>'
            f'<div class="panel" style="padding:0">{rows}</div>')


LEVEL_TITLE = "Igualar el volumen de los clips"
LEVEL_TEXT = ("Todos los clips suenan igual de fuertes en la Biblioteca y al exportarlos. El audio original no cambia: "
              "al desactivarlo vuelven a sonar como se cortaron.")


def settings_global():
    body = settings_header("GESTIÓN GLOBAL", "Ajustes", "Preferencias que comparten todos tus proyectos.")
    lang = set_row("globe", "Idioma", "El de la interfaz y el de la traducción de los clips.", '<div class="field select" style="width:200px">Español</div>')
    noise = set_row("volume", "Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz. Cada proyecto puede cambiarlo.",
                    f'{toggle(True)}<span class="small" style="margin-left:6px">Activada</span>')
    level = set_row("level", LEVEL_TITLE, LEVEL_TEXT + " Cada proyecto puede cambiarlo.",
                    f'{toggle(True)}<span class="small" style="margin-left:6px">Activado</span>', new=True)
    compose = set_row("puzzle", "Composición automática", "Compone frases para cada personaje y categoría al terminar la extracción; llegan a la Biblioteca como dudosas. Cada proyecto puede cambiarlo.",
                      f'{toggle(True)}<span class="small" style="margin-left:6px">Activada</span>')
    per = set_row("tag", "Frases por categoría", "Cuántas frases compuestas como mucho para cada personaje y categoría, mientras el modelo encuentre nuevas. Mínimo 3.",
                  '<div class="field" style="width:80px">100</div>')
    voices = set_row("voice", "Exigencia al reconocer una voz",
                     "Punto de partida de cada voz nueva. Más estricta: menos clips de otra persona, pero se escapan más del personaje.",
                     '<div style="width:440px"><div class="scale"><span>Muy permisiva</span><span>Permisiva</span><span class="on">Normal</span><span>Estricta</span><span>Muy estricta</span></div>'
                     '<div class="small muted" style="margin-top:6px;text-align:right">Normal: parecido mínimo 35 % · ventaja 10 % · <span class="link">Personalizar</span></div></div>')
    duration = set_row("clock", "Duración máxima de un clip", "Ningún clip la supera, ni al extraer ni al recortar. Se aplica a las extracciones nuevas.",
                       '<div style="width:440px"><div class="spread small"><span class="secondary">2 s</span><b style="font-weight:600;font-size:14px">10 s</b><span class="secondary">30 s</span></div>'
                       '<div class="slider" style="margin:9px 0 2px"><i style="width:28.5%"></i><b style="left:calc(28.5% - 7px)"></b></div></div>')
    body += (f'<div style="width:1020px;margin-top:4px">{set_group("GENERAL", lang)}'
             f'{set_group("PROCESADO", noise + level + compose + per + voices + duration)}</div>')
    page("180-volumen-A1-en-ajustes", body, active="settings", status="CrossVoice Clipper · Gestión global",
         tip="«Igualar el volumen de los clips» va junto a la reducción de ruido: activado de serie, y cada proyecto puede cambiarlo.")


def project_settings():
    body = banner("Ajustes del proyecto")

    def grp(title, content):
        return (f'<div class="small muted" style="margin:0 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div>'
                f'<div class="panel" style="padding:0;overflow:visible">{content}</div>')

    def line(icon, title, text, control, new=False):
        extra = ";background:var(--selected-soft);box-shadow:inset 3px 0 0 var(--accent)" if new else ""
        return (f'<div class="spread" style="padding:11px 16px{extra}"><div class="row" style="gap:12px">{ic(icon, ACCENT, 20)}<div><div style="font-weight:600">{title}</div>'
                f'<div class="small secondary" style="margin-top:2px">{text}</div></div></div>{control}</div>')
    tpl = line("layers", "Game communication", "Las categorías de este proyecto salen de esta plantilla y siguen sus cambios",
               btn("Cambiar plantilla", "compact", "layers"))
    names = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl", "retreat", "hold", "hello", "follow",
             "battle", "respect", "cry", "scream", "effort"]
    kind = {"laugh": "sonido", "cry": "sonido", "scream": "sonido", "effort": "sonido", "battle": "frase o sonido"}
    chips = "".join(f'<span class="tchip">{toggle(True)}{n}{f" <span class=k>· {kind[n]}</span>" if n in kind else ""}</span>' for n in names)
    cats = (f'<div style="padding:12px 16px"><div class="spread" style="margin-bottom:8px"><span class="small secondary"><b style="font-weight:600;color:{TEXT}">18 de 18 activas</b> · pasa el ratón '
            f'por una categoría para ver qué busca</span>{btn("Activar todas", "compact dis")}</div><div class="chips">{chips}</div></div>')
    noise = line("volume", "Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz.",
                 '<div class="field select" style="width:320px">Como en Ajustes (activada)</div>')
    options = [("Como en Ajustes (activado)", True, False), ("Activado en este proyecto", False, True), ("Desactivado en este proyecto", False, False)]
    opts = "".join(f'<div class="o{" hover" if hv else ""}">{ic("check", ACCENT) if ck else "<span style=width:16px></span>"}'
                   f'<div class="t" style="font-weight:400">{t}</div></div>' for t, ck, hv in options)
    level_ctl = (f'<div style="position:relative"><div class="field select focus" style="width:320px">Como en Ajustes (activado)</div>'
                 f'<div class="dropdown" style="right:0;top:48px;width:320px">{opts}</div></div>')
    level = line("level", LEVEL_TITLE, "Todos los clips suenan igual de fuertes en la Biblioteca y al exportarlos. El audio original no cambia.", level_ctl, new=True)
    compose = line("puzzle", "Composición automática", "Compone frases para cada personaje y categoría al terminar la extracción; llegan a la Biblioteca como dudosas.",
                   '<div class="field select" style="width:320px">Como en Ajustes (activada)</div>')
    body += f"""<div style="display:flex;flex-direction:column;gap:12px;max-width:1180px">
<div>{grp("PLANTILLA", tpl)}</div><div>{grp("CATEGORÍAS", cats)}</div><div>{grp("AUDIO", noise + '<div style="border-top:1px solid var(--border)"></div>' + level)}</div><div>{grp("COMPOSICIÓN", compose)}</div></div>"""
    page("180-volumen-A2-en-el-proyecto", body,
         tip="Cada proyecto sigue los Ajustes o fija «Igualar el volumen de los clips» para sí, como la reducción de ruido.")


# ================================================================= 180 A · automatic, with a setting
def alt_a():
    settings_global()
    project_settings()
    gain, _ = levelled(CLIPS[0][6], CLIPS[0][7])
    chip = f'<span class="lvl" title="Su volumen se ha igualado con el de los demás clips">{ic("level", ACCENT, 13)}Volumen igualado · {db(gain)}</span>'
    library("180-volumen-A3-en-la-biblioteca", extra_state=chip,
            tip="Con «Igualar el volumen de los clips» activado, cada clip se oye y se exporta igual de fuerte que los demás; el original no cambia.")


# ================================================================= 180 B · automatic, and a volume per clip
def alt_b():
    clip_i = 5  # «Aaargh!»: levelled, still the loudest; I take it down 6 dB.
    gain, note = levelled(CLIPS[clip_i][6], CLIPS[clip_i][7])
    lo, hi, mine = -12, 12, -6
    pos = (mine - lo) / (hi - lo) * 100
    mid = 50
    ticks = "".join(f'<span style="left:{(v - lo) / (hi - lo) * 100:.1f}%">{t}</span>'
                    for v, t in [(-12, "−12 dB"), (-6, "−6"), (0, "Igualado"), (6, "+6"), (12, "+12 dB")])
    slider = (f'<div class="sl"><div class="slider" style="margin-top:6px"><i style="left:{pos:.1f}%;width:{mid - pos:.1f}%"></i>'
              f'<b style="left:calc({pos:.1f}% - 7px)"></b><span style="position:absolute;left:50%;top:-6px;height:16px;border-left:1px solid {SECONDARY}"></span></div>'
              f'<div class="ticks">{ticks}</div></div>')
    volume = (f'<div class="vol new"><span class="row" style="gap:8px;font-weight:600">{ic("volume", ACCENT, 16)}Volumen</span>{slider}'
              f'<span class="val">{db(mine)}</span>{btn("Igualar", "sm", "level")}</div>')
    chip = f'<span class="lvl">{ic("level", ACCENT, 13)}Igualado {db(gain)} · tuyo {db(mine)}</span>'
    acts = btn("Aprobar y siguiente", "sm primary", "check", ON_ACCENT) + btn("Saltar", "sm ghost") + btn("Rechazar", "sm danger", "x")
    library("180-volumen-B-ajuste-por-clip", on=clip_i, seconds=1.3, extra_state=chip, volume=volume, wave_scale=0.62, actions=acts,
            decided_lines=[("check", OK, "Greef Karga por las frases de alrededor"), ("alert", WARN, "Grupo del sonido dudoso"),
                           ("check", OK, "Bordes limpios")], model="", meta="S01E03.mkv · 40:02–40:03 · 1,3 s · Sonido",
            tip="El volumen de cada clip parte del igualado; lo que muevas se guarda con el clip, como sus bordes.")


# ================================================================= 180 C · only at export (81 B)
def alt_c():
    body = banner("Exportación")
    profiles = [("CrossVoice Overlay", ".cvo · un personaje · Opus como Overlay", True), ("WAV 48 kHz", "Carpeta de audio · WAV · Sin pérdida · 48 kHz", False),
                ("FLAC", "Carpeta de audio · FLAC · Sin pérdida · 48 kHz", False), ("Opus / OGG", "Carpeta de audio · Opus · Parámetros de Overlay · 48 kHz", False)]
    cards = "".join(f'<div class="panel raised" style="padding:9px 12px;margin-bottom:8px;{"border-color:var(--accent);background:var(--selected-soft)" if on else ""}">'
                    f'<div class="row" style="gap:10px"><span class="rad{" on" if on else ""}"></span><div><div style="font-weight:600">{n}</div>'
                    f'<div class="small secondary">{d}</div></div></div></div>' for n, d, on in profiles)
    level = (f'<div class="panel new" style="padding:12px 14px;margin-top:6px;border-color:#2b5a8a"><div class="spread"><div class="row" style="gap:10px">{ic("level", ACCENT, 18)}'
             f'<b style="font-weight:600">{LEVEL_TITLE}</b></div><div class="row">{toggle(True)}</div></div>'
             f'<div class="small secondary" style="margin-top:6px;line-height:1.45">Todos los clips salen igual de fuertes. En la Biblioteca se siguen oyendo como se cortaron.</div></div>')
    left = (f'<div class="panel" style="padding:14px;display:flex;flex-direction:column"><div class="small secondary" style="margin-bottom:8px">Perfil de exportación</div>'
            f'{cards}{level}<div style="margin-top:auto"><div class="small secondary" style="margin-bottom:6px">Personaje</div>'
            f'<div class="field select">Mando · 96 publicados</div><div class="small secondary" style="margin:12px 0 6px">Destino</div>'
            f'<div class="row" style="gap:8px"><div class="field" style="flex:1;min-width:0;white-space:nowrap;overflow:hidden">{ic("folder", SECONDARY, 14)} Exportaciones\\Mandalorian\\Cross…</div>{btn("Cambiar")}</div></div></div>')
    cats = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl", "retreat", "hold", "hello", "follow", "battle",
            "respect", "cry", "scream", "effort"]
    counts = {"yes": 9, "no": 6, "help": 4, "intimidate": 11, "thanks": 7, "follow": 12, "hold": 5, "laugh": 3, "respect": 8, "retreat": 6,
              "hello": 5, "friendl": 4, "battle": 6, "sorry": 2, "insult": 3, "scream": 2, "effort": 3}
    grid = "".join(f'<div class="vl{" filled" if counts.get(c) else ""}"><span>{c}</span><b>{counts.get(c) or "—"}</b></div>' for c in cats)
    right = (f'<div class="panel" style="padding:14px 16px;display:flex;flex-direction:column;gap:12px"><b style="font-size:16px;font-weight:600">Lo que se generará</b>'
             f'<div class="row" style="gap:14px;align-items:flex-start"><div class="panel raised" style="padding:10px;flex:1"><div class="spread small" style="margin-bottom:6px"><b>Mando</b>'
             f'<span class="secondary">Página 1 de 1 · Classic</span></div><div style="display:grid;grid-template-columns:repeat(3,1fr);gap:4px" class="vlgrid">{grid}</div></div>'
             f'<div class="panel raised" style="padding:12px;width:220px"><div class="small secondary">Se generará</div><div style="font-weight:600;font-size:17px;margin-top:4px">Mando.cvo · 1 página · 18 voicelines · 96 variantes</div>'
             f'<div class="small secondary" style="margin-top:6px">Opus como Overlay · estilo Classic · sin atajos</div>'
             f'<div class="lvl" style="margin-top:10px">{ic("level", ACCENT, 13)}Volumen igualado</div></div></div>'
             f'<div class="small secondary">Cada categoría es una voiceline y sus clips, sus variantes; una voiceline vacía se puede llenar en Overlay. Overlay decide cómo se reproducen.</div>'
             f'<div style="margin-top:auto" class="row">{btn("Exportar Mando.cvo", "primary", "export", ON_ACCENT)}{btn("Abrir la carpeta", "", "folder")}</div></div>')
    style = (f'<style>.rad{{width:14px;height:14px;border-radius:50%;border:1.5px solid {SECONDARY};display:inline-block;flex:none}}'
             f'.rad.on{{border:4px solid {ACCENT}}}.vlgrid .vl{{display:flex;justify-content:space-between;padding:4px 8px;border:1px solid #26262b;border-radius:4px;font-size:12px;color:{MUTED}}}'
             f'.vlgrid .vl.filled{{color:{TEXT}}}.vlgrid .vl b{{font-weight:600;color:{OK}}}</style>')
    body += f'{style}<div style="display:grid;grid-template-columns:380px 1fr;gap:16px;height:604px">{left}{right}</div>'
    page("180-volumen-C-solo-al-exportar", body,
         tip="Igualar el volumen solo al exportar: los archivos salen igual de fuertes, y la Biblioteca suena como antes.")


# ================================================================= 181 · what levelling does (sheet, common)
def levelling_sheet():
    lo, hi = -56, -6

    def x(v):
        return (v - lo) / (hi - lo) * 100

    rows = ""
    for text, tr, char, cat, state, reason, lufs, peak in CLIPS:
        gain, note = levelled(lufs, peak)
        after = lufs + gain
        b0, b1 = x(lo), x(lufs)
        a1 = x(after)
        color = OK if note.startswith("Igualado") else WARN
        rows += (f'<div class="t">«{text}»<i>{char} · {cat}</i></div>'
                 f'<div class="track"><div class="target" style="left:{x(TARGET):.2f}%"></div>'
                 f'<div class="b before" style="left:0;width:{b1 - b0:.2f}%"></div><div class="b after" style="left:0;width:{a1:.2f}%"></div></div>'
                 f'<div class="note"><b style="color:{TEXT};font-weight:600">{minus(lufs)} → {minus(after)} LUFS</b> · {db(gain)}<br><span style="color:{color}">{note}</span></div>')
    scale = "".join(f'<span style="position:absolute;left:{x(v):.2f}%;transform:translateX(-50%)">{minus(v)}</span>' for v in range(-55, -5, 10))
    body = f"""<div class="eyebrow">M3 · HOJA 181 · COMÚN A LAS TRES</div><h1>Qué hace «Igualar el volumen de los clips»</h1>
<p class="secondary" style="margin:0 0 16px;max-width:1300px">Ocho clips de una Biblioteca cortada de una serie, como suenan al cortarlos (gris) y como se oirían y exportarían igualados (azul).
Cada clip se mide entero (sonoridad integrada, en LUFS, como la mide Overlay) y se sube o se baja hasta {minus(TARGET)} LUFS, la línea verde, sin que su pico pase de −1 dBFS
y sin subirlo más de {MAX_BOOST} dB. El archivo original no cambia.</p>
<div class="legend" style="margin-bottom:10px"><span><i style="background:#55545c"></i>Como se cortó</span><span><i style="background:{ACCENT}"></i>Igualado</span>
<span><i style="background:none;border-left:2px dashed {OK};width:2px;height:14px"></i>{minus(TARGET)} LUFS</span></div>
<div class="bars"><div class="h">CLIP</div><div class="h" style="position:relative;height:16px">{scale}</div><div class="h">LUFS · CAMBIO</div>{rows}</div>
<div class="facts" style="margin-top:22px">
<div class="f"><b>Las frases quedan a la par</b>Las cinco frases y la risa pasan de 29 dB de diferencia a 0: suenan igual de fuertes.</div>
<div class="f"><b>Un pico alto frena la subida</b>«Aaargh!» llega a −23: subirlo más recortaría su pico. Pasa con alrededor de 1 de cada 10 frases medidas.</div>
<div class="f"><b>Un susurro no sube sin límite</b>«Mm.» necesitaría +32 dB; sube +24 y queda algo más bajo, para no convertir ruido en voz.</div>
<div class="f"><b>Lo fuerte también se baja</b>«This is the way.», de otra fuente más alta, baja 8 dB hasta los demás.</div></div>"""
    sheet("181-volumen-que-hace", body)


alt_a()
alt_b()
alt_c()
levelling_sheet()
