"""Generate the M6.1 («Templates with the model», from a pasted list) mockups as HTML; render.ps1 makes the PNGs.

Screens: where it starts in Categorías (188), the pasted text with its counter (189, and a sheet of its other states), the draft
while it is written (190), the draft ready to review (191), «Crear plantilla» (192) and the place M6.2's permission menu takes
(193). The shell helpers are copied from the M5 generator; Categorías is CategoriesView.xaml's page (31 A) at 1.1.0. Pages share
clipper.css and the approved s0.css to s10.css. Interface copy is Spanish (my language). The list, its categories, the counts and
the times are illustrative.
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
.menu .mi .k {{ color:{MUTED}; font-size:12px; }}
.link {{ color:{ACCENT}; font-size:12px; white-space:nowrap; }}
.pasted {{ white-space:pre-line; font-size:14px; line-height:1.5; border-color:var(--focus); box-shadow:0 0 0 3px rgba(145,197,255,.16); }}
.counter {{ display:flex; justify-content:space-between; font-size:12px; color:{SECONDARY}; margin-top:7px; }}
.dcard {{ border:1px solid var(--border); border-radius:8px; background:var(--surface); padding:12px 14px; display:flex; flex-direction:column; gap:7px; font-size:12.5px; line-height:1.42; }}
.dcard.off {{ opacity:.5; }}
.dcard.warn {{ border-color:#6b5730; }}
.dcard.now {{ border-color:var(--accent); background:var(--selected-soft); }}
.dcard.wait {{ border-style:dashed; background:transparent; color:{MUTED}; }}
.dcard .nm {{ font-weight:600; font-size:14.5px; color:{TEXT}; }}
.dcard .ex {{ color:{SECONDARY}; }}
.dcard .ex::before {{ content:"“ "; color:{ACCENT}; font-weight:700; }}
.dcard .no {{ color:{MUTED}; }}
.dcard .ft {{ display:flex; align-items:center; gap:12px; margin-top:auto; padding-top:7px; border-top:1px solid #232328; font-size:12px; color:{MUTED}; }}
.org {{ display:inline-flex; align-items:center; gap:6px; font-size:12px; color:{SECONDARY}; white-space:nowrap; }}
.warnline {{ display:flex; gap:7px; align-items:center; font-size:12px; color:{WARN}; }}
.sk {{ height:9px; border-radius:4px; background:#26262b; }}
.cgrid {{ display:grid; grid-template-columns:repeat(3,1fr); gap:12px; grid-auto-rows:max-content; align-content:start; overflow:hidden; flex:1; min-height:0; }}
.dbar {{ display:flex; align-items:center; gap:14px; padding:11px 14px; border:1px solid var(--border); border-radius:8px; background:var(--raised); margin-top:12px; }}
.dbar.blue {{ border-color:#2b5a8a; background:var(--selected-soft); margin:0; }}
.lrow {{ display:grid; grid-template-columns:20px 215px 70px 1fr 180px 20px; gap:12px; align-items:center; min-height:37px; padding:3px 12px; border-bottom:1px solid #1d1d21; font-size:13px; }}
.lrow.head {{ min-height:0; padding:7px 12px; font-size:12px; color:{SECONDARY}; border-bottom:1px solid var(--border); }}
.lrow.open {{ background:#18181B; border-bottom:0; }}
.lrow .d {{ color:{SECONDARY}; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.lrow.off {{ opacity:.5; }}
.lopen {{ background:#18181B; border-bottom:1px solid #1d1d21; padding:4px 44px 14px; display:grid; grid-template-columns:1fr 1fr; gap:12px 22px; }}
.cchip.off {{ color:{MUTED}; border-style:dashed; }}
.cchip.wn {{ border-color:#6b5730; }}
.cchip.now {{ border-color:var(--accent); }}
.cchip.wt {{ color:{MUTED}; border-style:dashed; background:transparent; }}
.modal {{ display:flex; flex-direction:column; gap:14px; padding:24px 26px; }}
.ta {{ min-height:58px; font-size:13px; }}
.fut {{ border:1.5px dashed #4a5a6e; border-radius:8px; padding:9px 12px; color:{SECONDARY}; font-size:12.5px; display:flex; gap:10px; align-items:center; }}
.pm {{ display:grid; grid-template-columns:22px 1fr 18px; gap:11px; padding:10px 11px; border-radius:7px; align-items:flex-start; }}
.pm.hover {{ background:var(--hover); }}
.pm .t {{ font-weight:600; font-size:14px; }}
.pm .s {{ font-size:12px; color:{SECONDARY}; margin-top:1px; line-height:1.4; }}
.num {{ width:22px; height:22px; border-radius:50%; border:1px solid var(--border); display:inline-flex; align-items:center; justify-content:center; font-size:12px; flex:none; color:{SECONDARY}; }}
ul.tips {{ margin:0; padding:0 0 0 17px; font-size:13px; line-height:1.5; color:{SECONDARY}; }}
ul.tips li {{ margin-bottom:5px; }}
ul.tips b {{ color:{TEXT}; font-weight:600; }}
</style>"""


def page(name, body, *, tip, status, active="categories", overlay=""):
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


P["copy"] = '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2"/>'
P["list"] = '<path d="M9 6h11M9 12h11M9 18h11"/><path d="M4.5 6h.01M4.5 12h.01M4.5 18h.01"/>'
P["write"] = '<path d="M4 6h10M4 11h7M4 16h4"/><path d="M11 20l1-3.5 7-7 2.5 2.5-7 7z"/>'
P["hand"] = '<path d="M8 12V5.5a1.5 1.5 0 0 1 3 0V11M11 10.5v-6a1.5 1.5 0 0 1 3 0V11M14 11V6a1.5 1.5 0 0 1 3 0v8a6 6 0 0 1-6 6c-3 0-4.4-1.6-5.6-4L4 13.2a1.4 1.4 0 0 1 2.4-1.4L8 14"/>'
P["shield"] = '<path d="M12 3l8 3v6c0 5-3.4 8-8 9-4.6-1-8-4-8-9V6z"/><path d="M8.5 12l2.5 2.5 4.5-5"/>'
P["off"] = '<circle cx="12" cy="12" r="9"/><path d="M5.6 5.6l12.8 12.8"/>'
P["layers"] = '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>'

STATUS = "CrossVoice Clipper · Gestión global"
TIP = "Las de serie se pueden editar; tus cambios llegan a todos los proyectos que las usan."
MODEL = "Qwen4-35B-A3B"

# ================================================================= illustrative data: a list from a team shooter
PASTED = """Frases de voz de la partida

- Saludo
- Gracias
- Necesito curación
- Recargando
- Enemigo a la vista
- ¡Francotirador!
- Agrupaos
- Definitiva lista
- Definitiva casi lista
- Pedir a un compañero que cambie de héroe porque el suyo no funciona
- Ha caído un aliado
- Eliminación
- Racha de eliminaciones
- Risa
- Grito de dolor
- Capturar el objetivo
- Defender el objetivo
- Provocación al enemigo"""
SUG, MOD = "Sugerencia de Clipper", "Escrita por el modelo"
F, S = "Frase", "Sonido"
# name, kind, where it comes from, definition, examples, exclusion, what to look at
CATS = [
    ("saludo", F, SUG, "Iniciar el contacto con un saludo dirigido a otra persona.",
     ["Buenas, compañeros.", "¡Hola! ¿Qué tal va todo?", "Buenos días, me alegro de verte."], "Despedidas y llamadas de atención exclusivamente tácticas.", ""),
    ("gracias", F, SUG, "Expresar gratitud por ayuda, favores o acciones recibidas.",
     ["Gracias por echarme una mano.", "Te debo una, de verdad.", "Muchas gracias por cubrirme."], "Felicitar por una buena ejecución sin expresar agradecimiento.", ""),
    ("necesito curación", F, SUG, "Pedir atención médica o curación para uno mismo o para otro.",
     ["¡Necesito un médico!", "Que alguien me cure, rápido.", "Aquí hay un herido, traed vendas."], "Decir que se está herido sin pedir nada y pedir otro tipo de ayuda.", ""),
    ("recargando", F, MOD, "El hablante avisa de que está recargando o sin munición y no puede disparar un momento.",
     ["¡Recargo, cubridme!", "Estoy seco, dame un segundo.", "Cambio de cargador."], "Quedan fuera pedir un arma, mandar que otros dejen de disparar y hablar de munición encontrada.", ""),
    ("enemigo a la vista", F, MOD, "El hablante avisa a los demás de que ve a un enemigo o señala dónde está.",
     ["¡Ahí hay uno, junto a la puerta!", "Los veo, vienen por el puente.", "Contacto, segunda planta."], "Quedan fuera avisar de un francotirador, dar por muerto a un enemigo y ordenar el ataque.", ""),
    ("francotirador", F, SUG, "Avisar de que hay un tirador enemigo a distancia.",
     ["¡Francotirador en la torre!", "Agachaos, nos apuntan desde lejos.", "Hay un tirador en la azotea."], "Hablar de un francotirador aliado o de un enemigo cercano.", ""),
    ("agruparse", F, SUG, "Pedir a los compañeros que se reúnan en un mismo punto.",
     ["Todos conmigo, no os separéis.", "Reagrupaos en la entrada.", "Volved aquí y vamos juntos."], "Seguir a alguien en marcha, retirarse y esperar sin moverse.", ""),
    ("definitiva lista", F, MOD, "El hablante dice que su habilidad más fuerte está cargada y que puede usarla ya.",
     ["Mi definitiva está lista.", "La tengo cargada, vosotros diréis.", "Cuando queráis, la suelto."], "Quedan fuera decir que falta poco para tenerla y gritar algo mientras se usa.", ""),
    ("definitiva casi lista", F, MOD, "El hablante dice que a su habilidad más fuerte le falta poco para estar cargada.",
     ["Me falta nada para la definitiva.", "Casi la tengo, aguantad.", "Un noventa por ciento, ya casi."], "Quedan fuera decir que ya está cargada y pedir tiempo por otro motivo.", "Se parece mucho a «definitiva lista»"),
    ("cambio de héroe", F, MOD, "El hablante pide a un compañero que cambie de personaje porque el que lleva no funciona.",
     ["¿Puedes cogerte otro?", "Con ese no hacemos nada, cambia.", "Nos vendría mejor un tanque."], "Quedan fuera criticar cómo juega alguien sin pedirle que cambie y anunciar el cambio propio.", "Nombre acortado: pasaba de 40 caracteres"),
    ("aliado caído", F, SUG, "Avisar de que un compañero ha muerto o está fuera de combate.",
     ["Hemos perdido a uno.", "¡Han tumbado a Ana!", "Cayó el del flanco."], "Celebrar la muerte de un enemigo y decir que uno mismo está herido.", ""),
    ("eliminación", F, SUG, "Confirmar que un enemigo ha caído.",
     ["Uno menos.", "Le di, está en el suelo.", "Objetivo eliminado."], "Avisar de un compañero caído y amenazar con matar.", ""),
    ("racha", F, MOD, "El hablante presume de llevar varias eliminaciones seguidas.",
     ["¡Tres seguidos, no hay quien me pare!", "Y van cinco.", "Estoy imparable."], "Quedan fuera confirmar una sola eliminación y burlarse de un enemigo.", ""),
    ("risa", S, SUG, "Risa audible sin palabras.", ["[una carcajada corta]", "[risitas]", "[una risa grave]"], "Burlas habladas y gritos.", ""),
    ("grito de dolor", S, MOD, "El hablante grita o se queja de dolor sin decir palabras.",
     ["[un grito corto]", "[un quejido]", "[un alarido]"], "Quedan fuera las risas y los gritos con palabras.", ""),
    ("capturar el objetivo", F, SUG, "Pedir que se vaya al objetivo o decir que se está tomando.",
     ["Al punto, vamos.", "Lo estoy tomando.", "Meteos en la zona."], "Defender algo que ya es propio.", ""),
    ("defender el objetivo", F, MOD, "El hablante pide proteger un punto que ya es del equipo.",
     ["Que no entren.", "Aguantad el punto.", "Nos lo quieren quitar."], "Quedan fuera ir a tomar un punto y retirarse.", ""),
    ("provocación", F, SUG, "Insultar, burlarse o provocar a alguien.",
     ["¿Eso es todo?", "Mi abuela dispara mejor.", "Vuelve a casa."], "Amenazas y risa sin palabras.", ""),
]
UNTICKED = {"provocación", "capturar el objetivo"}
TOTAL, ON = len(CATS), len(CATS) - len(UNTICKED)
WARNS = sum(1 for c in CATS if c[6])
FROM_SUG = sum(1 for c in CATS if c[2] == SUG)
FROM_MOD = TOTAL - FROM_SUG
DRAFT = "Shooter por equipos"


def tick(on=True):
    return f'<span class="check{" on" if on else ""}">{ic("check", ON_ACCENT, 12, 3) if on else ""}</span>'


def origin(o):
    return f'<span class="org">{ic("layers" if o == SUG else "write", SECONDARY, 13)}{o}</span>'


def warn(text):
    return f'<div class="warnline">{ic("alert", WARN, 14)}<span>{text}</span></div>' if text else ""


def head(eyebrow, title, subtitle, buttons="", back=False):
    b = f'<div style="color:{ACCENT};font-size:13px;margin-bottom:6px">‹ Categorías y plantillas</div>' if back else ""
    return (f'<div class="spread" style="align-items:flex-start"><div>{b}<div class="eyebrow">{eyebrow}</div><h1>{title}</h1>'
            f'<p class="subtitle">{subtitle}</p></div><div class="row" style="margin-top:20px">{buttons}</div></div>')


CAT_HEAD = ("GESTIÓN GLOBAL", "Categorías y plantillas", "Define una vez qué buscar y úsalo en todos tus proyectos.")
NEW = btn("Nueva plantilla", "primary", "plus", ON_ACCENT)
FROM_LIST = btn("Crear desde una lista", "accent-outline", "write")
FROM_LIST_OFF = btn("Crear desde una lista", "disabled", "write")


# ================================================================= Categorías behind (CategoriesView.xaml, 31 A)
GAME = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl", "retreat", "hold", "hello", "follow",
        "battle", "respect", "cry", "scream", "effort"]
SOUND = {"laugh": "sonido", "cry": "sonido", "scream": "sonido", "effort": "sonido", "battle": "frase o sonido"}


def template_list(selected="game", draft="", draft_name=DRAFT, created=""):
    def tpl(key, name, tag, meta):
        return (f'<div class="tpl{" on" if key == selected else ""}"><div class="t">{name}</div><div class="row" style="gap:6px">{tag}</div>'
                f'<div class="s">{meta}</div></div>')
    built, mine = '<span class="tag builtin">De serie</span>', '<span class="tag mine">Tuya</span>'
    items = tpl("draft", draft_name, '<span class="tag draft">Borrador</span>', draft) if draft else ""
    items += tpl("game", "Game communication", built, "18 categorías · 3 proyectos") + tpl("squire", "Squire Boy", built, "29 categorías · 1 proyecto")
    items += tpl("mine", "Tarkov PMC", mine, "29 categorías · 1 proyecto")
    if created:
        items += tpl("new", DRAFT, mine, created)
    return (f'<div class="panel" style="display:flex;flex-direction:column;gap:6px;padding:16px 14px"><h3 style="margin:0 0 8px 4px">Plantillas</h3>{items}'
            '<div class="small muted" style="margin:auto 0 0 4px">Las de serie vienen con Clipper: se editan, pero no se renombran ni se eliminan.</div></div>')


def editor(c, note, right):
    """The page's editor for one category: its fields on the left, its examples and exclusion on the right."""
    name, kind, _, definition, examples, exclude = c[:6]
    ex = "".join(f'<div class="row" style="gap:8px;margin-bottom:6px"><span style="color:{ACCENT};font-size:18px">“</span>'
                 f'<div class="field" style="flex:1;min-height:34px;padding:5px 11px;font-size:13px">{e}</div><span class="muted">×</span></div>' for e in examples)
    chosen = "Sonido especial" if kind == S else "Frase"
    seg = "".join(f'<span class="{"on" if k == chosen else ""}">{k}</span>' for k in ("Frase", "Sonido especial", "Frase o sonido"))
    return (f'<div class="panel" style="padding:16px 20px;flex:1;min-height:0;overflow:hidden"><div class="spread"><div><div class="small secondary">CATEGORÍA</div>'
            f'<h2 style="margin-top:2px">{name}</h2></div><div class="row">{right}</div></div>{note}'
            f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:28px;margin-top:12px"><div><div class="label">Nombre</div><div class="field">{name}</div>'
            f'<div class="label" style="margin-top:12px">Tipo</div><div class="seg">{seg}</div>'
            f'<div class="label" style="margin-top:12px">Qué busca</div><div class="textarea" style="min-height:84px">{definition}</div></div>'
            f'<div><div class="spread"><div class="label">Ejemplos</div><span class="link">+ Añadir ejemplo</span></div>{ex}'
            f'<div class="label" style="margin-top:10px">No incluye</div><div class="textarea" style="min-height:62px">{exclude}</div></div></div></div>')


AUTOSAVE = f'<span class="small muted">Se guarda al escribir</span>{btn("Quitar de la plantilla", "compact danger", "trash")}'
DOTS = f'<span class="btn compact icon">{ic("dots", TEXT, 16, 2.6)}</span>'


def template_panel(title, subtitle, count, chips, buttons):
    return (f'<div class="panel" style="padding:16px 20px"><div class="spread"><div><h2>{title}</h2><div class="small secondary" style="margin-top:4px">{subtitle}</div></div>'
            f'<div class="row" style="gap:8px">{buttons}</div></div><div class="row" style="margin:14px 0 12px;gap:10px"><div class="field placeholder" style="flex:1;min-height:36px;gap:8px">{ic("search", MUTED)}Buscar categoría…</div>'
            f'<span class="small secondary">{count} categorías</span>{btn("Añadir categoría", "compact", "plus")}</div><div class="chips">{chips}</div></div>')


def chip(name, kind="", selected=False):
    k = f' <span class="k">· {kind}</span>' if kind else ""
    return f'<span class="cchip{" sel" if selected else ""}">{name}{k}<span style="color:{MUTED};margin-left:2px">×</span></span>'


def column(*parts):
    return '<div style="display:flex;flex-direction:column;gap:14px;min-height:0">' + "".join(parts) + "</div>"


YES = ("yes", F, "", "El hablante dice que sí: afirma, acepta, muestra acuerdo, consiente o se muestra dispuesto a hacer lo que se le pide o propone.",
       ["Sí, cuenta conmigo.", "Sí, mi señor, ahora mismo.", "Vale, lo haremos a tu manera."],
       "Quedan fuera las negativas, la duda, un «sí» sarcástico y el elogio o la gratitud cuando nada se está aceptando.")
GAME_RIGHT = column(template_panel("Game communication", "Viene con Clipper · La usan 3 proyectos, que siguen cada cambio", 18,
                                   "".join(chip(n, SOUND.get(n, ""), n == "yes") for n in GAME), btn("Duplicar", "compact", "copy")), editor(YES, "", AUTOSAVE))


def categories(right=GAME_RIGHT, buttons=FROM_LIST + NEW, over="", **kw):
    return (head(*CAT_HEAD, buttons=buttons)
            + f'<div style="display:grid;grid-template-columns:250px 1fr;gap:16px;margin-top:18px;flex:1;min-height:0">{template_list(**kw)}{right}</div>{over}')


def modal(inner, width=760):
    return f'<div class="scrim"><div class="modal" style="width:{width}px">{inner}</div></div>'


def modal_head(eyebrow, title):
    return (f'<div class="spread" style="align-items:flex-start"><div><div class="eyebrow" style="color:{ACCENT}">{eyebrow}</div>'
            f'<h2 style="font-size:23px;margin-top:2px">{title}</h2></div>{ic("x", SECONDARY, 20)}</div>')


def banner(kind, icon, text, button=""):
    color = {"warn": WARN, "info": ACCENT, "err": ERR}[kind]
    return (f'<div class="banner {kind}" style="padding:10px 13px;align-items:center">{ic(icon, color, 18)}<div class="grow" style="font-size:13px">{text}</div>{button}</div>')


def right_buttons(inner):
    return f'<div class="row" style="justify-content:flex-end">{inner}</div>'


# ================================================================= 188 · where it starts
OFFLINE_TIP = "«Crear desde una lista» funciona sin internet, con el modelo de tu equipo."
page("188-empezar-A-boton-aparte", categories(), tip=OFFLINE_TIP, status=STATUS)

CHOICE = (f'<div class="dropdown" style="right:32px;top:98px;width:430px">'
          f'<div class="o"><span>{ic("plus", TEXT, 18)}</span><div><div class="t">Vacía</div><div class="s">Le pones nombre y añades las categorías una a una.</div></div></div>'
          f'<div class="o hover"><span>{ic("write", ACCENT, 18)}</span><div><div class="t">Desde una lista, con el modelo</div>'
          '<div class="s">Pegas lo que quieres encontrar y el modelo de tu equipo escribe las categorías. Las revisas antes de crearla.</div></div></div>'
          f'<div class="o"><span>{ic("copy", TEXT, 18)}</span><div><div class="t">Copia de «Game communication»</div><div class="s">La plantilla elegida, para cambiarla por tu cuenta.</div></div></div></div>')
NEW_MENU = btn(f'Nueva plantilla<span style="margin-left:4px;display:inline-flex">{ic("chevd", ON_ACCENT, 14, 2.2)}</span>', "primary", "plus", ON_ACCENT)
page("188-empezar-B-menu-de-nueva-plantilla", categories(buttons=NEW_MENU, over=CHOICE), tip=OFFLINE_TIP, status=STATUS)


def way(icon, color, title, text, button, on=""):
    return (f'<div class="tcard {on}" style="flex-direction:column;gap:10px;padding:18px">{ic(icon, color, 22)}<div><h3>{title}</h3>'
            f'<div class="small secondary" style="margin-top:4px;line-height:1.5">{text}</div></div>{button}</div>')


EMPTY = column(f'<div class="panel" style="padding:16px 20px"><div class="spread"><div><h2>{DRAFT}</h2><div class="small secondary" style="margin-top:4px">Tuya · Ningún proyecto la usa</div></div>'
               f'<div class="row" style="gap:8px">{btn("Duplicar", "compact", "copy")}{DOTS}</div></div></div>',
               '<div class="panel" style="flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:22px"><div style="text-align:center"><h2>Esta plantilla está vacía</h2>'
               '<div class="secondary" style="margin-top:6px">¿Cómo quieres añadir sus categorías?</div></div><div style="display:grid;grid-template-columns:330px 330px;gap:16px">'
               + way("plus", TEXT, "Una a una", "Escribes cada categoría o eliges entre las 50 sugerencias de Clipper.", btn("Añadir categoría", "", "plus"))
               + way("write", ACCENT, "Desde una lista", "Pegas lo que quieres encontrar y el modelo de tu equipo las escribe.", btn("Pegar una lista", "primary", "list", ON_ACCENT), "on") + "</div></div>")
page("188-empezar-C-en-la-plantilla-vacia", categories(right=EMPTY, buttons=NEW, selected="new", created="0 categorías · sin proyectos"),
     tip="Primero pones el nombre en «Nueva plantilla», como ahora.", status=STATUS)


# ================================================================= 189 · the pasted text and its counter
def textarea(height, text=PASTED, count=None, style=""):
    n = count or len(PASTED)
    shown = f"{n:,}".replace(",", ".")
    return (f'<div class="textarea pasted" style="height:{height}px;overflow:hidden;{style}">{text}<span style="color:{ACCENT}">|</span></div>'
            f'<div class="counter"><span>Pega una lista, un párrafo o una página copiada del navegador.</span><span style="color:{WARN if n > 12000 else SECONDARY}">{shown} de 12.000 caracteres</span></div>')


OFFLINE = f'<span class="org">{ic("off", SECONDARY, 15)}Solo el texto pegado, sin internet</span>'
WITH = f'<span class="org">{ic("chip", SECONDARY, 15)}Lo escribe {MODEL} en tu equipo · unos 30 s</span>'
WRITE = btn("Escribir el borrador", "primary", "write", ON_ACCENT)
WHAT = '<div class="label">Qué quieres encontrar</div>'
TIPS = ('<ul class="tips"><li><b>Una categoría por línea</b> es lo más claro. También entiende un párrafo.</li>'
        '<li><b>Los sonidos</b> también valen: risas, gritos, llantos, suspiros y esfuerzos.</li>'
        '<li><b>Si Clipper ya tiene esa categoría</b> entre sus sugerencias, usa su texto y no la escribe de nuevo.</li>'
        '<li><b>Hasta 40 categorías</b> de una vez.</li></ul>')
STEPS = "".join(f'<div class="row small" style="margin-bottom:9px"><span class="num">{i}</span><span class="secondary">{t}</span></div>' for i, t in enumerate(
    ["El modelo saca las categorías de tu texto.", "Escribe qué busca cada una, con ejemplos.", "Las revisas. No hay plantilla hasta que pulsas «Crear plantilla»."], 1))
LIST_HEAD = ("PLANTILLA NUEVA", "Crear desde una lista")
page("189-texto-A-pagina", head(*LIST_HEAD, "Pega lo que quieres encontrar. El modelo escribe un borrador y tú lo revisas antes de crear la plantilla.", back=True)
     + f'<div style="display:grid;grid-template-columns:1fr 400px;gap:16px;margin-top:16px;flex:1;min-height:0"><div class="panel" style="padding:16px 18px">{WHAT}{textarea(498)}</div>'
     f'<div style="display:flex;flex-direction:column;gap:14px"><div class="panel"><h3 style="margin-bottom:10px">Qué puedes pegar</h3>{TIPS}</div>'
     f'<div class="panel"><h3 style="margin-bottom:10px">Qué pasa después</h3>{STEPS}</div></div></div>'
     f'<div class="dbar">{OFFLINE}{WITH}<span class="grow"></span>{btn("Cancelar")}{WRITE}</div>',
     tip="El texto que pegas no sale de tu equipo.", status=STATUS)
page("189-texto-B-dialogo", categories(), overlay=modal(
     modal_head(*LIST_HEAD) + '<div class="secondary" style="font-size:13px;margin-top:-6px">El modelo escribe un borrador y tú lo revisas antes de crear la plantilla.</div>'
     + f'<div>{WHAT}{textarea(438, style="font-size:13.5px;")}</div><div class="row" style="gap:18px">{OFFLINE}{WITH}</div>'
     + f'<div class="spread"><span class="small muted">Ctrl + Intro para empezar · Esc para cancelar</span><div class="row">{btn("Cancelar")}{WRITE}</div></div>'), tip=TIP, status=STATUS)
page("189-texto-C-en-la-lista-de-plantillas", categories(buttons=FROM_LIST_OFF + NEW, selected="draft", draft="Texto sin escribir", draft_name="Plantilla nueva", right=(
     '<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:12px"><div class="spread"><div><div class="row"><h2>Plantilla nueva</h2><span class="tag draft">Borrador</span></div>'
     f'<div class="small secondary" style="margin-top:4px">El modelo escribe las categorías y tú las revisas antes de crear la plantilla.</div></div>{btn("Descartar", "compact danger", "trash")}</div>'
     f'<div>{WHAT}{textarea(470)}</div><div class="row" style="gap:18px;margin-top:auto">{OFFLINE}{WITH}<span class="grow"></span>{WRITE}</div></div>')),
     tip="Puedes ir a otra página: el borrador se queda en la lista de plantillas.", status=STATUS)


def state(title, note, inner):
    return f'<div class="panel" style="display:flex;flex-direction:column;gap:11px"><div><h3>{title}</h3><div class="small secondary" style="margin-top:3px">{note}</div></div>{inner}</div>'


LONG = "Voice lines · 214 lines\nReloading: «Out of ammo, cover me!» «Swapping mags»\nLow health: «I need a medic!» «Can't take much more»\nEnemy spotted: «Contact, second floor»"
page("189-texto-otros-estados", head(*LIST_HEAD, "Los mismos avisos en las tres alternativas.")
     + '<div style="display:grid;grid-template-columns:1fr 1fr;gap:16px;margin-top:16px">'
     + state("El texto no cabe", "No se corta sin avisar: quitas lo que sobra o sigues con lo que cabe.", f"<div>{textarea(108, LONG, 18430)}</div>"
             + banner("warn", "alert", "Sobran 6.430 caracteres: el modelo solo leería los primeros 12.000.", btn("Ver dónde se corta", "compact"))
             + right_buttons(btn("Escribir con lo que cabe", "", "write")))
     + state("Hay una extracción en marcha", "Se para mientras se escribe el borrador y sigue sola después, como con el Compositor.", f"<div>{textarea(108)}</div>"
             + banner("info", "pause", "«Futurama» se está extrayendo. Se pausará unos 30 s y seguirá donde estaba.") + right_buttons(WRITE))
     + state("Sin modelo de lenguaje", "Hace falta el mismo modelo que usa «Extraer».",
             banner("warn", "download", "Para escribir la plantilla falta el modelo de lenguaje. Tu texto se queda aquí mientras se descarga.", btn("Ir a Modelos", "compact"))
             + right_buttons(btn("Escribir el borrador", "primary disabled", "write", ON_ACCENT)))
     + state("El modelo no encuentra categorías", "El texto sigue en su sitio.",
             banner("err", "alert", "No ha salido ninguna categoría de este texto. Prueba con una por línea.") + right_buttons(btn("Probar otra vez", "", "refresh")))
     + "</div>", tip="El texto que pegas no sale de tu equipo.", status=STATUS)


# ================================================================= 190 · the draft while it is written
# The ones a suggestion covers are ready at once; the model writes the others in the list's order.
NOW = "cambio de héroe"
MODEL_ORDER = [c[0] for c in CATS if c[2] == MOD]
READY = {c[0] for c in CATS if c[2] == SUG} | set(MODEL_ORDER[:MODEL_ORDER.index(NOW)])
WRITTEN = len(READY)


def when(c):
    return "ready" if c[0] in READY else "now" if c[0] == NOW else "wait"


def progress():
    return (f'<div class="dbar blue">{ic("write", ACCENT, 20)}<div class="grow"><div class="spread"><b style="font-weight:600">Escribiendo «{NOW}»</b>'
            f'<span class="small secondary">{WRITTEN} de {TOTAL} listas · quedan unos 8 s</span></div><div class="bar" style="margin-top:8px;background:#34343B"><i style="width:{WRITTEN * 100 // TOTAL}%"></i></div></div>{btn("Parar", "compact")}</div>')


def dcard(c, stage="review"):
    name, kind, org, definition, examples, exclude, flag = c
    kinds = pill({"grito de dolor": "Sonido · Gritos", "risa": "Sonido · Risas"}.get(name, "Frase"))
    if stage == "wait":
        return f'<div class="dcard wait"><div class="spread"><span class="nm" style="color:{SECONDARY}">{name}</span><span class="small">En cola</span></div></div>'
    if stage == "now":
        return (f'<div class="dcard now"><div class="spread"><span class="nm">{name}</span><span class="small" style="color:{ACCENT}">Escribiendo…</span></div>'
                '<div class="sk" style="width:92%"></div><div class="sk" style="width:64%"></div><div class="sk" style="width:46%"></div><div class="sk" style="width:58%"></div><div class="sk" style="width:41%"></div></div>')
    lines = "".join(f'<div class="ex">{e}</div>' for e in examples)
    if stage == "ready":
        return (f'<div class="dcard"><div class="spread"><span class="row" style="gap:9px">{ic("check", OK, 16, 2.4)}<span class="nm">{name}</span></span>{kinds}</div>'
                f'<div>{definition}</div><div>{lines}</div><div class="ft">{origin(org)}</div></div>')
    on = name not in UNTICKED
    again = '<span class="link">Otra vez</span>' if org == MOD else ""
    return (f'<div class="dcard{"" if on else " off"}{" warn" if flag else ""}"><div class="spread"><span class="row" style="gap:9px">{tick(on)}<span class="nm">{name}</span></span>{kinds}</div>'
            f'<div>{definition}</div><div>{lines}</div><div class="no">{exclude if exclude.startswith("Quedan fuera") else "No incluye: " + exclude[0].lower() + exclude[1:]}</div>{warn(flag)}'
            f'<div class="ft">{origin(org)}<span class="grow"></span><span class="link">Inglés</span>{again}<span class="link">Editar</span></div></div>')


page("190-escribiendo-A-tarjetas", head("BORRADOR", DRAFT, f"{TOTAL} categorías sacadas de tu lista: {FROM_SUG} tienen una sugerencia de Clipper y el modelo escribe las otras {FROM_MOD}.", back=True)
     + f'<div style="margin:16px 0 12px">{progress()}</div><div class="cgrid">{"".join(dcard(c, when(c)) for c in CATS[3:])}</div>',
     tip="Puedes seguir usando Clipper: el borrador se escribe igual.", status=STATUS)


def draft_chips(selected, writing=False):
    out = ""
    for c in CATS:
        k = ' <span class="k">· sonido</span>' if c[1] == S else ""
        if writing:
            cls, mark = {"ready": ("", ic("check", OK, 13, 2.4)), "now": ("now", ic("write", ACCENT, 13)), "wait": ("wt", "")}[when(c)]
        else:
            on = c[0] not in UNTICKED
            cls = "wn" if c[6] else "" if on else "off"
            mark = tick(on) + (ic("alert", WARN, 13) if c[6] else "")
        out += f'<span class="cchip {cls}{" sel" if c[0] == selected else ""}">{mark}{c[0]}{k}</span>'
    return f'<div class="chips">{out}</div>'


CONFUSED = "Se parece mucho a «definitiva lista»: el clasificador puede confundirlas. Cambia una o quita la que sobre."


def draft_right(selected, subtitle, writing=False, buttons=""):
    c = next(x for x in CATS if x[0] == selected)
    right = origin(c[2]) + ("" if writing else btn("Ver en inglés", "compact") + btn("Escribir otra vez", "compact", "refresh"))
    note = f'<div style="margin-top:10px">{banner("warn", "alert", CONFUSED)}</div>' if c[6] and not writing else ""
    panel = (f'<div class="panel" style="padding:16px 20px"><div class="spread"><div><div class="row"><h2>{DRAFT}</h2><span class="tag draft">Borrador</span></div>'
             f'<div class="small secondary" style="margin-top:4px">{subtitle}</div></div><div class="row" style="gap:8px">{buttons}</div></div><div style="margin-top:14px">{draft_chips(selected, writing)}</div></div>')
    return column(progress() if writing else "", panel, editor(c, note, right))


page("190-escribiendo-B-como-categorias", categories(buttons=FROM_LIST_OFF + NEW, selected="draft", draft=f"Escribiendo · {WRITTEN} de {TOTAL}",
     right=draft_right("recargando", f"{FROM_SUG} con una sugerencia de Clipper · {FROM_MOD} las escribe el modelo", True)),
     tip="Puedes ir a otra página: el borrador se sigue escribiendo.", status=STATUS)


# ================================================================= 191 · the draft ready to review
CREATE = btn(f"Crear plantilla con {ON}", "primary", "check", ON_ACCENT)
DISCARD = btn("Descartar", "danger")
REVIEW = head("BORRADOR", DRAFT, "Lee qué busca cada una. Lo que no marques no entra en la plantilla.", back=True)
FILTERS = (f'<div class="row" style="margin:14px 0 12px;gap:8px"><span class="seg"><span class="on">Todas · {TOTAL}</span><span>Por mirar · {WARNS}</span><span>Escritas por el modelo · {FROM_MOD}</span><span>Sugerencias · {FROM_SUG}</span></span>'
           '<span class="grow"></span><span class="link" style="font-size:13px">Ver el texto pegado</span></div>')
KEPT = "El borrador se guarda solo hasta que lo creas o lo descartas."
TWINS = "Dos categorías que se parecen hacen dudar al clasificador."


def bar(inner):
    return (f'<div class="dbar"><b style="font-weight:600">{ON} de {TOTAL} marcadas</b><span class="warnline">{ic("alert", WARN, 14)}{WARNS} por mirar</span>{inner}</div>')


NOTE = f'<span class="small muted">{KEPT}</span><span class="grow"></span>'
page("191-borrador-A-tarjetas", REVIEW + FILTERS + f'<div class="cgrid">{"".join(dcard(c) for c in CATS[3:])}</div>' + bar(NOTE + DISCARD + CREATE), tip=TWINS, status=STATUS)
page("191-borrador-B-como-categorias", categories(selected="draft", draft=f"{TOTAL} categorías · sin crear", right=draft_right(
     "definitiva casi lista", f"{ON} de {TOTAL} marcadas · {WARNS} por mirar · {FROM_SUG} con una sugerencia de Clipper y {FROM_MOD} escritas por el modelo",
     buttons=btn("Descartar", "compact danger") + btn(f"Crear plantilla con {ON}", "primary compact", "check", ON_ACCENT))), tip=KEPT, status=STATUS)


def lrow(c, opened=False):
    name, kind, org, definition, examples, exclude, flag = c
    mark = ic("alert", WARN, 14) if flag else ""
    row = (f'<div class="lrow{" open" if opened else ""}{"" if name not in UNTICKED else " off"}">{tick(name not in UNTICKED)}<span class="row" style="gap:8px;font-weight:600">{name}{mark}</span>'
           f'<span class="secondary">{kind}</span><span class="d">{definition}</span>{origin(org)}{ic("chevd" if opened else "chevr", SECONDARY, 15)}</div>')
    if opened:
        ex = "".join(f'<div class="field" style="min-height:32px;padding:4px 11px;font-size:13px;margin-bottom:5px">{e}</div>' for e in examples)
        row += (f'<div class="lopen"><div style="grid-column:1 / 3">{warn(CONFUSED)}</div><div><div class="label">Qué busca</div><div class="textarea ta">{definition}</div>'
                f'<div class="label" style="margin-top:9px">No incluye</div><div class="textarea ta">{exclude}</div></div>'
                f'<div><div class="spread"><div class="label">Ejemplos</div><span class="link">+ Añadir ejemplo</span></div>{ex}'
                '<div class="row" style="justify-content:flex-end;margin-top:9px;gap:16px"><span class="link">Ver en inglés</span><span class="link">Escribir otra vez</span></div></div></div>')
    return row


page("191-borrador-C-filas", REVIEW + FILTERS
     + '<div class="panel" style="padding:4px 6px;flex:1;min-height:0;overflow:hidden"><div class="lrow head"><span></span><span>Categoría</span><span>Tipo</span><span>Qué busca</span><span>De dónde sale</span><span></span></div>'
     + "".join(lrow(c, c[0] == "definitiva casi lista") for c in CATS[4:] + CATS[:4]) + "</div>" + bar(NOTE + DISCARD + CREATE), tip=TWINS, status=STATUS)


# ================================================================= 192 · «Crear plantilla»
def name_field(width):
    return f'<div class="field" style="width:{width};border-color:var(--focus);box-shadow:0 0 0 3px rgba(145,197,255,.16)">{DRAFT}<span style="color:{ACCENT}">|</span></div>'


CARDS = f'<div class="cgrid">{"".join(dcard(c) for c in CATS)}</div>'
page("192-crear-A-en-la-barra", REVIEW + FILTERS + CARDS
     + bar(f'<span class="grow"></span><span class="small secondary">Nombre de la plantilla</span>{name_field("300px")}{DISCARD}{CREATE}'), tip=KEPT, status=STATUS)
page("192-crear-B-dialogo", REVIEW + FILTERS + CARDS + bar(NOTE + DISCARD + CREATE), overlay=modal(
     modal_head("PLANTILLA NUEVA", f"Crear plantilla con {ON} categorías") + f'<div><div class="label">Nombre</div>{name_field("100%")}</div>'
     + '<div class="mini-chips" style="margin:0">' + "".join(f"<span>{c[0]}</span>" for c in CATS if c[0] not in UNTICKED) + "</div>"
     + banner("warn", "alert", "2 siguen por mirar: «definitiva casi lista» y «cambio de héroe». Podrás cambiarlas después en Categorías.")
     + '<div class="small secondary">Las 2 sin marcar se descartan con el borrador. Ningún proyecto cambia: la eliges al crear uno o en sus ajustes.</div>'
     + f'<div class="spread"><span class="small muted">Intro para confirmar · Esc para cancelar</span><div class="row">{btn("Volver")}{btn("Crear plantilla", "primary", "check", ON_ACCENT)}</div></div>', 620),
     tip=KEPT, status=STATUS)
CREATED = column(f'<div class="dbar" style="margin:0;border-color:#2f5e45;background:#101A15">{ic("check", OK, 20, 2.4)}<div class="grow"><b style="font-weight:600">Plantilla creada con {ON} categorías.</b> '
                 f'<span class="secondary">Ya se puede elegir al crear un proyecto.</span></div>{btn("Crear un proyecto con ella", "compact", "arrow")}{ic("x", SECONDARY, 16)}</div>',
                 template_panel(DRAFT, "Tuya · Ningún proyecto la usa", ON, "".join(chip(c[0], "sonido" if c[1] == S else "", c[0] == "saludo") for c in CATS if c[0] not in UNTICKED),
                                btn("Duplicar", "compact", "copy") + DOTS), editor(CATS[0], "", AUTOSAVE))
page("192-creada", categories(selected="new", created=f"{ON} categorías · sin proyectos", right=CREATED), tip=TIP, status=STATUS)


# ================================================================= 193 · the place for M6.2's permission menu
def mode(icon, title, text, on=False):
    return (f'<div class="pm{" hover" if on else ""}">{ic(icon, ACCENT if on else TEXT, 18)}<div><div class="t">{title}</div><div class="s">{text}</div></div>{ic("check", ACCENT, 16, 2.4) if on else ""}</div>')


MENU = ('<div class="dropdown" style="position:static;width:420px">' + mode("off", "Desactivado", "Solo texto pegado, sin internet")
        + mode("hand", "Preguntar cada vez", "Revisas cada petición antes de que salga", True)
        + mode("shield", "Revisión automática", "Clipper comprueba cada petición y te pregunta si algo se sale") + "</div>")


def closed(icon, color, label):
    return btn(f'{label}<span style="margin-left:4px;display:inline-flex">{ic("chevd", TEXT, 13, 2.2)}</span>', "", icon, color)


def place(title, note, first):
    return (f'<div class="panel"><h3>{title}</h3><div class="small secondary" style="margin:3px 0 12px">{note}</div>'
            f'<div class="dbar" style="margin:0">{first}<span class="grow"></span>{btn("Cancelar")}{WRITE}</div></div>')


ASKING = closed("hand", ACCENT, "Internet: preguntar cada vez")
page("193-sitio-del-permiso", head("PLANTILLA NUEVA", "El sitio del permiso de internet", "M6.1 no se conecta a nada. El menú llega con M6.2 y ocupa el sitio de una línea que ya está.")
     + '<div style="display:grid;grid-template-columns:1fr 1fr;gap:16px;margin-top:16px"><div style="display:flex;flex-direction:column;gap:16px">'
     + place("Ahora, en M6.1", "La línea bajo el texto dice que no sale nada. No es un botón.", OFFLINE)
     + place("Con M6.2, cerrado", "La misma línea pasa a ser el menú, con el modo elegido.", ASKING)
     + place("Con M6.2, en «Desactivado»", "Queda como en M6.1: solo el texto pegado.", closed("off", SECONDARY, "Internet: desactivado"))
     + '</div><div class="panel"><h3>Con M6.2, abierto</h3><div class="small secondary" style="margin:3px 0 14px">Se abre hacia arriba desde su botón.</div>' + MENU
     + f'<div style="margin:12px 0 0 6px">{ASKING}</div><div class="fut" style="margin-top:20px">{ic("info", SECONDARY, 18)}<span>Dibujado para guardar el sitio: en M6.1 no se construye. «Revisión automática» acaba con cada borrador.</span></div></div></div>',
     tip="El texto que pegas no sale de tu equipo.", status=STATUS)
