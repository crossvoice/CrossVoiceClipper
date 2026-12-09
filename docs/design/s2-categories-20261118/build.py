"""Generate the S2 (categories, templates and settings) mockups as HTML; render.ps1 makes the PNGs.

Screens that slice S2 needs: the global Categories and templates page (31), project creation
with a template (32), the project's category switches and audio override (33), the template
update with its impact preview (34) and the new global settings (35). Numbering continues
S1's 21-23. Pages share docs/design/visual-system/clipper.css, the approved S0 and S1
additions (s0.css, s1.css) and this folder's s2.css. Interface copy is Spanish (my
language); projects, templates, counts and texts are illustrative.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../s2.css"]
VERSION = "0.3.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
OK = "#69DA9B"
WARN = "#E7BF70"
ERR = "#FF7772"

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "report": '<circle cx="12" cy="12" r="9"/><path d="M12 7v6M12 16.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "voice": '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "copy": '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>',
    "refresh": '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M5 13l2-8h10l2 8"/><path d="M16 16.5h.5"/>',
    "external": '<path d="M14 4h6v6M20 4l-9 9"/><path d="M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/>',
    "spark": '<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/>',
    "trash": '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/><path d="M10 11v6M14 11v6"/>',
    "pencil": '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M14 6l4 4"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.5 3 14.5 0 18M12 3c-3 3.5-3 14.5 0 18"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-3.5-3.5"/>',
    "lock": '<rect x="5" y="11" width="14" height="9" rx="2"/><path d="M8 11V8a4 4 0 0 1 8 0v3"/>',
    "layers": '<path d="M12 3l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "upload": '<path d="M12 15V4M7 9l5-5 5 5"/><path d="M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-2"/>',
    "review": '<path d="M4 6h16M4 12h10M4 18h7"/><path d="M15 17l2 2 4-4"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px" viewBox="0 0 24 24" fill="none" '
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


# Global navigation as the S2 candidate would have it: Categorías is now built; Exportación
# and Informes stay grey until S8 and S10.
NAV = [
    ("projects", "grid", "Proyectos", True),
    ("categories", "tag", "Categorías", True),
    ("models", "chip", "Modelos", True),
    ("exports", "export", "Exportación", False),
    ("settings", "sliders", "Ajustes", True),
]


def sidebar(active="categories"):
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


def page(name, body, *, side=None, tip="", status="CrossVoice Clipper · Gestión global", overlay=""):
    side = side if side is not None else sidebar()
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{links}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{side}<main class="content" style="position:relative">{body}</main></div>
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


def header(eyebrow, title, subtitle, actions=""):
    return (f'<div class="spread" style="align-items:flex-start"><div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1>'
            f'<p class="subtitle">{subtitle}</p></div><div class="row" style="margin-top:20px">{actions}</div></div>')


def case(n, title, where, stage):
    return (f'<div class="case"><div class="ccap">{n} · {title}<span>{where}</span></div>'
            f'<div class="stage">{stage}</div></div>')


def toggle(on=True):
    return f'<span class="toggle{"" if on else " off"}"></span>'


# ================================================================= illustrative data
# Templates. Built-in ones are read-only and follow the Clipper version (proposal); the
# my «Tarkov PMC» was duplicated from Squire Boy and is at version 2, with a draft of
# version 3. Projects: Mandalorian and Collinfurze use Game communication v1; Escape from
# Tarkov uses Tarkov PMC v1, so version 2 is waiting for it (34).
GAME = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendl",
        "retreat", "hold", "hello", "follow", "battle", "respect"]
SQUIRE = [
    ("Personal", ["Yes", "No", "Sorry", "Thanks", "Hello", "Laugh", "Welcome", "Help", "Confused"]),
    ("Tactical", ["Follow Me", "Attack", "No ammo", "Defend", "Reviving", "Revived", "Enemy", "Retreat", "Someone died"]),
    ("Emote", ["Taunt", "Mock", "Cheers", "Agreement", "Bye", "Sit", "Whinging", "Friendly"]),
    ("Independent", ["Battlecry"]),
]
# Proposed types (D35): laughter is a sound; Battlecry, battle and Whinging can be a phrase or a sound.
SOUND = {"Laugh": "sonido", "laugh": "sonido"}
HYBRID = {"Battlecry": "frase o sonido", "battle": "frase o sonido", "Whinging": "frase o sonido"}
# Tarkov PMC v2 = Squire Boy v1 + Grenade, Extract; - Sit; Reviving renamed Healing; Enemy redefined.
PMC_V2 = [
    ("Personal", ["Yes", "No", "Sorry", "Thanks", "Hello", "Laugh", "Welcome", "Help", "Confused"]),
    ("Tactical", ["Follow Me", "Attack", "No ammo", "Defend", "Healing", "Revived", "Enemy", "Retreat", "Someone died", "Grenade", "Extract"]),
    ("Emote", ["Taunt", "Mock", "Cheers", "Agreement", "Bye", "Whinging", "Friendly"]),
    ("Independent", ["Battlecry"]),
]
# Draft of version 3: Scav added, Enemy edited, Bye removed.
PMC_DRAFT = {"Scav": "new", "Enemy": "edited", "Bye": "removed"}
LIBRARY = "Documentos\\CrossVoice Clipper\\Biblioteca"
import json
_DRAFT = json.loads((HERE.parent.parent / "crossvoice-clipper" / "reports" / "s2-category-definitions"
                     / "builtin-templates.draft.json").read_text(encoding="utf-8"))
SB = {c["name"]: c for t in _DRAFT["templates"] if t["id"] == "squire-boy" for c in t["categories"]}


def sb_def(name):
    return SB[name]["definition"]["es"]


def sb_ex(name):
    return SB[name]["examples"]["es"]


# Texts I wrote in Tarkov PMC (same style as the built-in ones)
ENEMY_V2 = "El hablante avisa de jugadores enemigos cerca o a la vista."
ENEMY_V3 = "El hablante avisa de jugadores enemigos cerca o a la vista, sin pedir una acción concreta."
GRENADE = "El hablante avisa de una granada o anuncia que lanza una."
EXTRACT = "El hablante habla de ir a la extracción o de salir de la partida."


def kind_suffix(name):
    if name in SOUND:
        return f' <span class="k">· {SOUND[name]}</span>'
    if name in HYBRID:
        return f' <span class="k">· {HYBRID[name]}</span>'
    return ""


def cchip(name, state=""):
    return f'<span class="cchip {state}">{name}{kind_suffix(name)}</span>'


def pmc_draft_groups(selected="Scav", add=True):
    out = ""
    for group, items in PMC_V2:
        names = list(items)
        if group == "Tactical":
            names.append("Scav")
        chips = ""
        for n in names:
            st = PMC_DRAFT.get(n, "")
            if n == selected:
                st = (st + " sel").strip()
            chips += cchip(n, st)
        if add and group == "Tactical":
            chips += f'<span class="cchip add">{ic("plus", SECONDARY, 13)}Añadir</span>'
        out += f'<div class="gcap">{group}</div><div class="chips">{chips}</div>'
    return out


def template_list(selected="pmc", compact=False):
    gc = ("Game communication", '<span class="tag builtin">' + ic("lock", SECONDARY, 11) + 'De serie</span>',
          "Versión 1 · 15 categorías · 2 proyectos")
    sb = ("Squire Boy", '<span class="tag builtin">' + ic("lock", SECONDARY, 11) + 'De serie</span>',
          "Versión 1 · 27 categorías · sin proyectos")
    pmc = ("Tarkov PMC", '<span class="tag mine">Tuya</span><span class="tag draft">Borrador</span>',
           "Versión 2 · 28 categorías · 1 proyecto en la versión 1")
    out = ""
    for key, (n, tags, s) in zip(["gc", "sb", "pmc"], [gc, sb, pmc]):
        out += (f'<div class="tpl {"on" if key == selected else ""}"><div class="t">{n}</div>'
                f'<div class="row" style="gap:6px">{tags}</div><div class="s">{s}</div></div>')
    return out


SCAV_DEF = "El hablante avisa de que hay scavs (enemigos que controla la partida) cerca o a la vista."
SCAV_EX = ["¡Scav a la izquierda!", "Cuidado, hay scavs en la gasolinera.", "Oigo scavs por la carretera."]
SCAV_EXCL = "Avisos de jugadores enemigos y órdenes de atacar."


def scav_editor(width=None, close=False):
    head = (f'<div class="spread"><div><div class="small secondary">CATEGORÍA NUEVA EN EL BORRADOR</div><h2 style="margin-top:4px">Scav</h2></div>'
            + (ic("x", size=20) if close else pill("● Nueva", "ok")) + '</div>')
    ex = "".join(f'<div class="e">{e}<span class="x">{ic("x", "#95939D", 12)}</span></div>' for e in SCAV_EX)
    return f"""{head}
<div style="display:grid;grid-template-columns:1fr 150px;gap:12px"><div><div class="label">Nombre</div><div class="field">Scav</div></div>
<div><div class="label">Grupo</div><div class="field select">Tactical</div></div></div>
<div><div class="label">Tipo</div><div class="seg"><span class="on">Frase</span><span>Sonido especial</span><span>Frase o sonido</span></div>
<div class="small muted" style="margin-top:5px">Con un sonido eliges cuáles: risas, gritos, llantos y quejidos, suspiros y esfuerzos.</div></div>
<div><div class="label">Qué busca</div><div class="textarea focus">{SCAV_DEF}<span class="caret"></span></div></div>
<div><div class="spread"><div class="label">Ejemplos</div><span class="link">+ Añadir ejemplo</span></div><div class="exl">{ex}</div></div>
<div><div class="label">No incluye</div><div class="textarea">{SCAV_EXCL}</div></div>"""


# ================================================================= 31 Categories and templates
def categories_a():
    body = header("GESTIÓN GLOBAL", "Categorías y plantillas",
                  "Define una vez qué buscar y úsalo en todos tus proyectos.",
                  btn("Nueva plantilla", "primary", "plus"))
    templates = f"""<div class="panel" style="display:flex;flex-direction:column;gap:6px;padding:16px 14px">
<h3 style="margin:0 0 8px 4px">Plantillas</h3>{template_list()}
<div style="margin-top:auto" class="small muted">Las de serie se actualizan con Clipper. Duplica una para cambiarla.</div></div>"""
    middle = f"""<div class="panel" style="display:flex;flex-direction:column;min-height:0">
<div class="spread"><div><div class="row" style="gap:10px"><h2>Tarkov PMC</h2>{pill("Versión 3 · borrador", "warn")}</div>
<div class="small secondary" style="margin-top:4px">Basada en Squire Boy · Escape from Tarkov sigue en la versión 1 hasta que lo actualices</div></div>
<div class="row" style="gap:8px">{btn("Duplicar", "compact", "copy")}<span class="btn compact icon">{ic("dots")}</span></div></div>
<div style="margin:16px 0 12px;flex:1;min-height:0">{pmc_draft_groups()}</div>
<div class="row small secondary" style="gap:14px;margin-bottom:10px"><span class="row" style="gap:6px"><span class="cchip new" style="padding:0 6px;border:0;background:none"></span>nueva</span>
<span class="row" style="gap:6px"><span class="cchip edited" style="padding:0 6px;border:0;background:none"></span>cambiada</span>
<span class="row" style="gap:6px"><span style="text-decoration:line-through;color:#95939D">Bye</span>quitada</span></div>
<div class="draftbar"><div><div style="font-weight:600">3 cambios sin publicar</div><div class="small secondary">Se guardan solos. Ningún proyecto cambia al publicar.</div></div>
<div class="row" style="gap:8px">{btn("Descartar cambios")}{btn("Publicar versión 3", "primary")}</div></div></div>"""
    editor = f"""<div class="panel" style="display:flex;flex-direction:column;gap:12px">{scav_editor()}
<div style="margin-top:auto" class="spread"><span class="small muted">Se guarda al escribir</span>{btn("Quitar de la plantilla", "compact danger", "trash")}</div></div>"""
    body += f"""<div style="display:grid;grid-template-columns:270px 1fr 440px;gap:16px;margin-top:22px;flex:1;min-height:0">{templates}{middle}{editor}</div>"""
    page("31-categorias-A-tres-columnas", body,
         tip="Publicar una versión no cambia ningún proyecto hasta que tú lo actualices.")


def categories_b():
    body = header("GESTIÓN GLOBAL", "Categorías y plantillas",
                  "Define una vez qué buscar y úsalo en todos tus proyectos.",
                  btn("Nueva plantilla", "primary", "plus"))
    defs = [
        ("Follow Me", "Frase", sb_def("Follow Me"), ""),
        ("Attack", "Frase", sb_def("Attack"), ""),
        ("Enemy", "Frase", ENEMY_V3, "edited"),
    ]
    rows = ('<tr class="group"><td colspan="4">PERSONAL · 9 <span style="letter-spacing:0;font-weight:400;margin-left:8px;color:#B6B4BD">'
            'Yes · No · Sorry · Thanks · Hello · Laugh · Welcome · Help · Confused</span><span class="link" style="margin-left:8px;letter-spacing:0;font-weight:400">Mostrar</span></td></tr>')
    rows += '<tr class="group"><td colspan="4">TACTICAL · 12</td></tr>'
    for n, t, d, st in defs:
        mark = '<span class="tag mine">Cambiada</span>' if st == "edited" else ""
        rows += (f'<tr><td><div class="row" style="gap:8px"><b style="font-weight:600;font-size:14px">{n}</b>{mark}</div></td>'
                 f'<td class="secondary">{t}</td><td><span class="clip">{d}</span></td><td class="secondary">3</td></tr>')
    ex = "".join(f'<div class="e">{e}<span class="x">{ic("x", "#95939D", 12)}</span></div>' for e in SCAV_EX)
    rows += (f'<tr class="on flat"><td><div class="row" style="gap:8px"><b style="font-weight:600;font-size:14px">Scav</b>'
             f'<span class="tag" style="border-color:#2f5e45;color:{OK}">Nueva</span></div></td><td class="secondary">Frase</td>'
             f'<td><span class="clip">{SCAV_DEF}</span></td><td class="secondary">3</td></tr>')
    rows += f"""<tr class="on under"><td colspan="4" style="padding:4px 14px 14px"><div style="display:grid;grid-template-columns:230px 1fr 1fr;gap:16px">
<div style="display:flex;flex-direction:column;gap:10px"><div><div class="label">Nombre</div><div class="field">Scav</div></div>
<div><div class="label">Grupo</div><div class="field select">Tactical</div></div>
<div><div class="label">Tipo</div><div class="field select">Frase</div></div></div>
<div style="display:flex;flex-direction:column;gap:10px"><div><div class="label">Qué busca</div><div class="textarea focus">{SCAV_DEF}<span class="caret"></span></div></div>
<div><div class="label">No incluye</div><div class="textarea">{SCAV_EXCL}</div></div></div>
<div style="display:flex;flex-direction:column;gap:6px"><div class="spread"><div class="label">Ejemplos</div><span class="link">+ Añadir ejemplo</span></div><div class="exl">{ex}</div>
<div style="margin-top:auto;align-self:flex-end">{btn("Quitar de la plantilla", "compact danger", "trash")}</div></div></div></td></tr>"""
    rows += ('<tr><td colspan="4" class="small secondary" style="padding:7px 10px">Y 8 más: No ammo · Defend · Healing · Revived · Retreat · Someone died · Grenade · Extract '
             '<span class="link" style="margin-left:6px">Mostrar</span></td></tr>')
    rows += ('<tr class="group"><td colspan="4">EMOTE · 6 <span style="color:#FF7772;letter-spacing:0;font-weight:400;margin-left:8px">Bye quitada en el borrador</span>'
             '<span style="letter-spacing:0;font-weight:400;margin-left:14px">INDEPENDENT · 1</span></td></tr>')
    head = ('<tr><th style="width:200px">Categoría</th><th style="width:120px">Tipo</th><th>Qué busca</th><th style="width:80px">Ejemplos</th></tr>')
    templates = f"""<div class="panel" style="display:flex;flex-direction:column;gap:6px;padding:16px 14px">
<h3 style="margin:0 0 8px 4px">Plantillas</h3>{template_list()}
<div style="margin-top:auto" class="small muted">Las de serie se actualizan con Clipper. Duplica una para cambiarla.</div></div>"""
    right = f"""<div class="panel" style="display:flex;flex-direction:column;min-height:0;overflow:hidden">
<div class="spread"><div><div class="row" style="gap:10px"><h2>Tarkov PMC</h2>{pill("Versión 3 · borrador", "warn")}</div>
<div class="small secondary" style="margin-top:4px">Basada en Squire Boy · Escape from Tarkov sigue en la versión 1 hasta que lo actualices</div></div>
<div class="row" style="gap:8px"><div class="field placeholder" style="width:240px;min-height:34px;padding:5px 10px">{ic("search")}<span style="margin-left:8px">Buscar</span></div>{btn("Añadir categoría", "compact", "plus")}{btn("Duplicar", "compact", "copy")}</div></div>
<table class="compact" style="table-layout:fixed;margin-top:8px">{head}{rows}</table>
<div style="margin-top:auto" class="draftbar"><div><div style="font-weight:600">3 cambios sin publicar</div><div class="small secondary">Se guardan solos. Ningún proyecto cambia al publicar.</div></div>
<div class="row" style="gap:8px">{btn("Descartar cambios")}{btn("Publicar versión 3", "primary")}</div></div></div>"""
    body += f"""<div style="display:grid;grid-template-columns:270px 1fr;gap:16px;margin-top:22px;flex:1;min-height:0">{templates}{right}</div>"""
    page("31-categorias-B-tabla-y-editor", body,
         tip="La tabla deja leer qué busca cada categoría; al pulsar una fila, su editor se abre debajo.")


SOUND_PICKER = "".join(
    f'<span class="cchip {"sel" if g == "Risas" else ""}" style="padding:3px 8px;font-size:12px">{"✓ " if g == "Risas" else ""}{g}</span>'
    for g in ["Risas", "Gritos", "Llantos y quejidos", "Suspiros y esfuerzos"])


def categories_sheet():
    builtin = f"""<div class="spread"><div class="row" style="gap:10px"><h3>Squire Boy</h3><span class="tag builtin">{ic("lock", SECONDARY, 11)}De serie</span>{pill("Versión 1", "")}</div>{btn("Duplicar para editar", "compact accent-outline", "copy")}</div>
<div class="small secondary">Viene con Clipper y se actualiza con cada versión. Se lee y se usa, no se cambia. Una copia es tuya y ya no recibe esas mejoras.</div>
<div class="gcap" style="margin-top:6px">Personal</div><div class="chips">{''.join(cchip(n, "sel" if n == "Laugh" else "") for n in SQUIRE[0][1])}</div>
<div class="panel raised tight" style="margin-top:4px;display:flex;flex-direction:column;gap:7px"><div class="row" style="gap:8px"><b style="font-weight:600">Laugh</b><span class="seg readonly" style="transform:scale(.88);transform-origin:left"><span>Frase</span><span class="on">Sonido especial</span><span>Frase o sonido</span></span></div>
<div class="chips">{SOUND_PICKER}</div>
<div class="small secondary">{sb_def("Laugh")}</div></div>"""
    new_tpl = f"""<div class="secwin" style="width:100%"><div class="cap"><span>Nueva plantilla</span><span>×</span></div><div class="body" style="display:flex;flex-direction:column;gap:12px;padding:16px">
<div><div class="label">Nombre</div><div class="field focus">Tarkov PMC<span class="caret"></span></div></div>
<div class="label" style="margin:0">Empezar</div>
<div class="radio" style="padding:9px 12px"><span class="dot"></span><div><b style="font-weight:600">Vacía</b><div class="small secondary">Sin categorías; las añades tú.</div></div></div>
<div class="radio on" style="padding:9px 12px"><span class="dot"></span><div class="grow"><b style="font-weight:600">Copia de otra plantilla</b><div class="field select" style="margin-top:6px;min-height:34px;padding:5px 10px">Squire Boy · versión 1 · 27 categorías</div></div></div>
<div class="row" style="justify-content:flex-end">{btn("Cancelar", "compact")}{btn("Crear plantilla", "compact primary")}</div></div></div>"""
    new_cat = f"""<div class="secwin" style="width:100%"><div class="cap"><span>Añadir categoría a Tarkov PMC</span><span>×</span></div><div class="body" style="display:flex;flex-direction:column;gap:10px;padding:16px">
<div style="display:grid;grid-template-columns:1fr 150px;gap:12px"><div><div class="label">Nombre</div><div class="field invalid">enemy<span class="caret"></span></div></div>
<div><div class="label">Grupo</div><div class="field select">Tactical</div></div></div>
<div class="inline err" style="padding:7px 10px">{ic("alert", ERR, 16)}<div><div class="t">Ya hay una categoría «Enemy» en esta plantilla</div><div class="s">Los nombres no pueden repetirse, aunque solo cambien las mayúsculas.</div></div></div>
<div class="row" style="justify-content:flex-end">{btn("Cancelar", "compact")}{btn("Añadir", "compact primary disabled")}</div></div></div>"""
    publish = f"""<div class="secwin" style="width:100%"><div class="cap"><span>Publicar versión 3 de Tarkov PMC</span><span>×</span></div><div class="body" style="display:flex;flex-direction:column;gap:10px;padding:16px">
<div class="small">Se publican 3 cambios: <b style="font-weight:600">Scav</b> nueva, <b style="font-weight:600">Enemy</b> cambiada y <b style="font-weight:600">Bye</b> quitada.</div>
<div class="inline info" style="padding:8px 10px">{ic("info", ACCENT, 16)}<div class="s" style="margin:0">Escape from Tarkov sigue en la versión 1. El proyecto te avisará de la versión nueva y tú decides cuándo actualizar.</div></div>
<div class="row" style="justify-content:flex-end">{btn("Cancelar", "compact")}{btn("Publicar versión 3", "compact primary")}</div></div></div>"""
    delete = f"""<div class="secwin" style="width:100%"><div class="cap"><span>Eliminar plantilla</span><span>×</span></div><div class="body" style="display:flex;flex-direction:column;gap:10px;padding:16px">
<b style="font-weight:600;font-size:15px">¿Eliminar «Tarkov PMC»?</b>
<div class="small secondary">Escape from Tarkov la usa. El proyecto conserva sus categorías tal como están, pero ya no recibirá versiones nuevas.</div>
<div class="row" style="justify-content:flex-end">{btn("Cancelar", "compact focus")}{btn("Eliminar plantilla", "compact danger-fill")}</div></div></div>"""
    discard = f"""<div class="secwin" style="width:100%"><div class="cap"><span>Descartar cambios</span><span>×</span></div><div class="body" style="display:flex;flex-direction:column;gap:10px;padding:16px">
<b style="font-weight:600;font-size:15px">¿Descartar los 3 cambios del borrador?</b>
<div class="small secondary">Tarkov PMC vuelve a quedar como en la versión 2. Ningún proyecto se ve afectado.</div>
<div class="row" style="justify-content:flex-end">{btn("Cancelar", "compact focus")}{btn("Descartar cambios", "compact danger-fill")}</div></div></div>"""
    body = f"""<div class="eyebrow">31 · CATEGORÍAS Y PLANTILLAS · ESTADOS COMUNES A A Y B</div><h1>Plantillas de serie, plantillas tuyas y versiones</h1>
<div class="lead">Propuesta: las plantillas de serie se leen y se usan pero no se cambian (como los perfiles de exportación de serie, pantalla 10); para cambiar una se duplica.
Lo que editas va a un borrador que se guarda solo; publicarlo crea una versión nueva y ningún proyecto cambia hasta que tú lo actualices (D21).</div>
<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{case(1, "Plantilla de serie", "solo lectura · Duplicar para editar", builtin)}
{case(2, "Nueva plantilla", "vacía o copia de otra", new_tpl)}
{case(3, "Nombre repetido", "el error en el campo", new_cat)}
{case(4, "Publicar una versión", "los proyectos no cambian", publish)}
{case(5, "Eliminar una plantilla en uso", "Cancelar por defecto", delete)}
{case(6, "Descartar el borrador", "vuelve a la última versión", discard)}</div>"""
    sheet("31-categorias-hoja-estados", body)


# ================================================================= 32 Create a project with a template
S2_PROJECTS = [("MA", "c-blue", "Mandalorian", "Game communication · versión 1", "Hace 5 min"),
               ("ET", "c-teal", "Escape from Tarkov", "Tarkov PMC · versión 1", "Hace 20 min")]
HEAD = "<tr><th>Proyecto</th><th>Plantilla</th><th>Fuentes</th><th>Clips</th><th>Estado</th><th>Actividad</th></tr>"


def projects_body(count=2):
    rows = ""
    for i, (ini, cls, name, tpl, when) in enumerate(S2_PROJECTS[:count]):
        rows += (f'<tr class="{"on" if i == 0 else ""}"><td><div class="row"><div class="cover sm {cls}">{ini}</div>'
                 f'<div><div style="font-weight:600;font-size:14px">{name}</div><div class="small secondary">Proyecto vacío</div></div></div></td>'
                 f'<td class="secondary">{tpl}</td><td>0</td><td>0</td><td>{pill("Vacío")}</td><td class="secondary" style="width:150px">{when}</td></tr>')
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.",
                  btn("Crear proyecto", "primary", "plus"))
    side = f"""<div class="panel" style="display:flex;flex-direction:column;gap:14px"><div class="row" style="gap:14px"><div class="cover md c-blue">MA</div>
<div><h3>Mandalorian</h3><div class="small secondary">Proyecto vacío</div></div></div>
<div class="kv"><span class="k">Plantilla</span><span>Game communication · versión 1</span><span class="k">Categorías</span><span>15 de 15 activas</span><span class="k">Creado</span><span>Hoy, 10:05</span></div></div>"""
    body += f"""<div class="spread" style="margin:22px 0 14px"><span class="small eyebrow">{count} proyectos</span></div>
<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0">
<div class="panel" style="padding:6px 8px;position:relative"><table>{HEAD}{rows}</table></div>{side}</div>"""
    return body


def create_dialog(template_part, width=640):
    return f"""<div class="scrim"><div class="modal" style="width:{width}px;position:relative"><div class="spread"><div><div class="eyebrow" style="color:#58A6FF">NUEVO PROYECTO</div>
<h2 style="font-size:26px;margin-top:6px">Crear proyecto</h2></div>{ic("x", size=20)}</div>
<div class="row" style="gap:18px;margin:22px 0 16px;align-items:flex-end"><div class="cover md c-amber">CF</div>
<div class="grow"><div class="label">Nombre</div><div class="field">Collinfurze</div></div></div>
{template_part}
<div class="panel raised tight" style="margin:16px 0 0"><div class="label">Se guardará en</div><div class="row" style="gap:8px">{ic("folder", "#58A6FF")}<span>{LIBRARY}\\<b style="font-weight:600">Collinfurze</b></span></div></div>
<div class="spread" style="margin-top:22px"><span class="small muted">Intro para crear · Esc para cancelar</span><div class="row">{btn("Cancelar")}{btn("Crear proyecto", "primary", "check")}</div></div></div></div>"""


def create_a():
    part = f"""<div><div class="label">Plantilla de categorías</div>
<div class="field select">Game communication · versión 1 · 15 categorías</div>
<div class="small secondary" style="margin-top:7px;line-height:1.5">yes · no · help · insult · intimidate · sorry · laugh · thanks · friendl · retreat · hold · hello · follow · battle · respect</div>
<div class="small muted" style="margin-top:4px">Después podrás activar y desactivar sus categorías en el proyecto. La lista ofrece Game communication, Squire Boy y tus plantillas.</div></div>"""
    page("32-crear-A-lista-desplegable", projects_body(), side=sidebar("projects"), overlay=create_dialog(part),
         tip="La plantilla que elijas queda propuesta para el siguiente proyecto.", status="CrossVoice Clipper · 2 proyectos")


def create_b():
    def card(on, name, tag, meta, chips):
        ch = "".join(f"<span>{c}</span>" for c in chips)
        return (f'<div class="tcard {"on" if on else ""}"><span class="dot"></span><div class="grow"><div class="spread"><b style="font-weight:600;font-size:15px">{name}</b>{tag}</div>'
                f'<div class="small secondary" style="margin-top:2px">{meta}</div><div class="mini-chips">{ch}</div></div></div>')
    builtin = f'<span class="tag builtin">{ic("lock", SECONDARY, 11)}De serie</span>'
    part = f"""<div class="label">Plantilla de categorías</div><div style="display:flex;flex-direction:column;gap:8px">
{card(True, "Game communication", builtin, "Versión 1 · 15 categorías", ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "+7"])}
{card(False, "Squire Boy", builtin, "Versión 1 · 27 categorías en 4 grupos", ["Yes", "No", "Sorry", "Thanks", "Hello", "Laugh", "Follow Me", "Attack", "+19"])}
{card(False, "Tarkov PMC", '<span class="tag mine">Tuya</span>', "Versión 2 · 28 categorías en 4 grupos", ["Yes", "No", "Sorry", "Thanks", "Hello", "Laugh", "Welcome", "+21"])}</div>"""
    page("32-crear-B-tarjetas", projects_body(), side=sidebar("projects"), overlay=create_dialog(part, width=680),
         tip="Cada tarjeta enseña las primeras categorías para reconocer la plantilla.", status="CrossVoice Clipper · 2 proyectos")


def create_empty():
    body = header("TU BIBLIOTECA", "Proyectos", "Convierte vídeos y audios en clips listos para tu soundboard.")
    body += f"""<div style="display:grid;grid-template-columns:1fr 360px;gap:18px;flex:1;min-height:0;margin-top:26px">
<div class="panel" style="padding:6px 8px;display:flex;flex-direction:column"><table>{HEAD}</table>
<div style="flex:1;display:flex;align-items:center;justify-content:center"><div style="width:620px;display:flex;flex-direction:column;gap:12px">
<h2 style="font-size:24px">Todavía no hay proyectos</h2><p class="subtitle">Escribe un nombre y elige qué categorías buscar. Después podrás añadirle fuentes.</p>
<div style="display:grid;grid-template-columns:1fr 1fr auto;gap:10px;margin-top:6px;align-items:end">
<div><div class="label">Nombre</div><div class="field focus">Mandalorian<span class="caret"></span></div></div>
<div><div class="label">Plantilla</div><div class="field select">Game communication</div></div>{btn("Crear proyecto", "primary", "plus")}</div>
<div class="small muted">Intro para crear · el nombre y las categorías activas se pueden cambiar después</div></div></div></div>
<div class="panel" style="display:flex;flex-direction:column;gap:14px"><h3>Tu biblioteca</h3>
<div class="panel raised tight"><div class="row" style="gap:8px;align-items:flex-start">{ic("folder", "#58A6FF")}<span>{LIBRARY}</span></div></div>
<div class="kv"><span class="k">Proyectos</span><span>0</span><span class="k">Espacio usado</span><span>0 KB</span><span class="k">Disco C:</span><span>812 GB libres</span></div>
<div class="divider" style="margin:2px 0"></div><div class="row">{btn("Abrir en el Explorador", icon="external")}</div>
<div style="margin-top:auto" class="small muted">Las plantillas se gestionan en Categorías.</div></div></div>"""
    page("32-crear-C-sin-proyectos", body, side=sidebar("projects"),
         tip="Sin proyectos hay una sola forma de crear el primero, ahora con su plantilla.",
         status="CrossVoice Clipper · Sin proyectos")


# ================================================================= 33 Project categories and audio override
OFF = {"Sit", "Whinging", "Bye"}


def project_banner(tabs_on="Categorías", tabs=None, meta="24 KB", state=None):
    tabs = tabs or ["Resumen", "Fuentes", "Voces", "Categorías", "Extracción", "Revisión", "Biblioteca"]
    built = {"Resumen", "Categorías", "Ajustes del proyecto"}
    t = "".join(f'<div class="tab {"on" if x == tabs_on else ("" if x in built else "disabled")}">{x}</div>' for x in tabs)
    return f"""<div class="back" style="margin-bottom:12px">← Proyectos</div>
<div class="panel hero" style="padding:14px 18px"><div class="spread"><div class="row" style="gap:18px">
<div class="cover c-teal">ET</div><div><h2 style="font-size:26px">Escape from Tarkov</h2>
<div class="small secondary" style="margin:3px 0 8px">Creado hoy · Biblioteca\\Escape from Tarkov · Tarkov PMC versión 1 · {meta}</div>{state or pill("Vacío")}</div></div>
<div class="row">{btn("Renombrar", icon="pencil")}<span class="btn icon">{ic("dots")}</span></div></div></div>
<div class="tabs" style="margin:16px 0 16px">{t}</div>"""


def update_banner():
    return (f'<div class="banner info" style="padding:11px 14px;margin-bottom:14px">{ic("layers", ACCENT, 20)}<div class="grow"><div class="t" style="font-size:14px">Hay una versión nueva de Tarkov PMC: la versión 2</div>'
            f'<div class="s">2 categorías nuevas, 1 quitada y 2 cambiadas. Tu proyecto sigue en la versión 1 hasta que actualices.</div></div>'
            f'{btn("Ver cambios y actualizar", "compact accent-outline", "arrow")}</div>')


def switch_groups(selected="Enemy", groups=SQUIRE):
    out = ""
    for group, items in groups:
        chips = ""
        for n in items:
            cls = "off" if n in OFF else ""
            if n == selected:
                cls += " sel"
            chips += f'<span class="tchip {cls}">{toggle(n not in OFF)}{n}{kind_suffix(n)}</span>'
        out += f'<div class="gcap">{group}</div><div class="chips">{chips}</div>'
    return out


ENEMY_DEF = sb_def("Enemy")


ENEMY_EXAMPLES = "".join(f'<div class="e readonly">{e}</div>' for e in sb_ex("Enemy"))


def definition_panel():
    return f"""<div class="panel" style="display:flex;flex-direction:column;gap:12px"><div class="small secondary">CATEGORÍA</div><h2 style="margin-top:-6px">Enemy</h2>
<div class="row" style="gap:8px">{pill("Activa", "ok")}<span class="small secondary">Tactical · Frase</span></div>
<div><div class="label">Qué busca</div><div class="textarea readonly">{ENEMY_DEF}</div></div>
<div><div class="label">Ejemplos</div><div class="exl">{ENEMY_EXAMPLES}</div></div>
<div class="divider" style="margin:2px 0"></div>
<div class="small secondary">Las categorías se crean y se editan en <span class="link" style="font-size:12px">Categorías</span>; aquí eliges cuáles busca este proyecto.</div>
<div class="small muted">Desactivar una categoría no borra nada: solo deja de buscarse en las extracciones nuevas.</div></div>"""


def project_cats_a():
    body = project_banner("Categorías")
    body += update_banner()
    body += f"""<div style="display:grid;grid-template-columns:1fr 400px;gap:18px;flex:1;min-height:0">
<div class="panel" style="display:flex;flex-direction:column;min-height:0"><div class="spread"><div><h2>Qué busca este proyecto</h2>
<div class="small secondary" style="margin-top:4px">Tarkov PMC · versión 1 · <b style="font-weight:600;color:#F4F1EB">24 de 27 activas</b></div></div>
<div class="row" style="gap:8px">{btn("Activar todas", "compact")}</div></div>
<div style="margin-top:12px">{switch_groups()}</div></div>
{definition_panel()}</div>"""
    page("33-proyecto-A-pestana-categorias", body, side=sidebar("projects"),
         tip="La reducción de ruido de este proyecto se cambia en Resumen, en Detalles.", status="CrossVoice Clipper · Escape from Tarkov")


def project_cats_b():
    tabs = ["Resumen", "Fuentes", "Voces", "Extracción", "Revisión", "Biblioteca", "Ajustes del proyecto"]
    body = project_banner("Ajustes del proyecto", tabs)

    def grp(title, content, extra=""):
        return (f'<div class="small muted" style="margin:0 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div>'
                f'<div class="panel" style="padding:12px 16px;{extra}">{content}</div>')
    tpl = (f'<div class="spread"><div class="row" style="gap:12px">{ic("layers", ACCENT, 20)}<div><div style="font-weight:600">Tarkov PMC · versión 1</div>'
           f'<div class="small secondary" style="margin-top:2px">Plantilla elegida al crear el proyecto</div></div></div>'
           f'<div class="row" style="gap:10px">{pill("Versión 2 disponible", "info")}{btn("Ver cambios y actualizar", "compact accent-outline", "arrow")}</div></div>')
    audio = (f'<div class="spread"><div class="row" style="gap:12px">{ic("volume", ACCENT, 20)}<div><div style="font-weight:600">Reducción de ruido de fondo</div>'
             f'<div class="small secondary" style="margin-top:2px">Limpia la música y los ruidos detrás de la voz.</div></div></div>'
             f'<div class="field select" style="width:290px">Como en Ajustes (activada)</div></div>')
    cats = (f'<div class="spread" style="margin-bottom:6px"><span class="small secondary"><b style="font-weight:600;color:#F4F1EB">24 de 27 activas</b> · pasa el ratón por una categoría para ver qué busca</span>'
            f'<div class="row" style="gap:8px">{btn("Activar todas", "compact")}</div></div>{switch_groups(selected="")}')
    body += f"""<div style="display:flex;flex-direction:column;gap:10px;max-width:1180px">
<div>{grp("PLANTILLA", tpl)}</div><div>{grp("CATEGORÍAS", cats)}</div><div>{grp("AUDIO", audio)}</div></div>"""
    page("33-proyecto-B-pestana-ajustes", body, side=sidebar("projects"),
         tip="Lo que este proyecto cambia respecto a los ajustes generales está en Ajustes del proyecto.", status="CrossVoice Clipper · Escape from Tarkov")


def project_cats_c():
    tabs = ["Resumen", "Fuentes", "Voces", "Extracción", "Revisión", "Biblioteca"]
    body = project_banner("Resumen", tabs)
    left = f"""<div class="panel" style="display:flex;align-items:center;justify-content:center"><div style="width:560px;display:flex;flex-direction:column;align-items:center;text-align:center;gap:12px">
<div class="empty-ico">{ic("folder", "#58A6FF", 30)}</div><h2 style="font-size:26px;margin-top:6px">Este proyecto todavía está vacío</h2>
<p class="subtitle">Cuando tenga fuentes, aquí verás su siguiente paso, sus voces y sus clips.</p></div></div>"""
    right = f"""<div class="panel" style="display:flex;flex-direction:column;gap:12px"><h3>Detalles</h3>
<div class="kv"><span class="k">Carpeta</span><span>Biblioteca\\Escape from Tarkov</span><span class="k">Creado</span><span>Hoy, 10:05</span></div>
<div class="divider" style="margin:2px 0"></div>
<div class="spread"><b style="font-weight:600">Categorías</b>{pill("Versión 2 disponible", "info")}</div>
<div class="small secondary">Tarkov PMC · versión 1 · 24 de 27 activas</div>
<div class="row">{btn("Elegir categorías…", "compact", "tag")}{btn("Actualizar…", "compact accent-outline")}</div>
<div class="divider" style="margin:2px 0"></div>
<b style="font-weight:600">Audio</b><div class="spread small"><span class="secondary">Reducción de ruido</span><span>Como en Ajustes (activada)</span></div>
<div>{btn("Cambiar…", "compact", "volume")}</div></div>"""
    body += f'<div style="display:grid;grid-template-columns:1fr 380px;gap:18px;flex:1;min-height:0">{left}{right}</div>'
    dialog = f"""<div class="scrim light"><div class="modal" style="width:1080px"><div class="spread"><div><div class="eyebrow" style="color:#58A6FF">ESCAPE FROM TARKOV</div>
<h2 style="font-size:24px;margin-top:6px">Categorías del proyecto</h2><div class="small secondary" style="margin-top:4px">Tarkov PMC · versión 1 · 24 de 27 activas</div></div>{ic("x", size=20)}</div>
<div style="margin-top:16px">{switch_groups(selected="")}</div>
<div class="spread" style="margin-top:20px"><div class="row" style="gap:8px">{btn("Activar todas", "compact")}</div><div class="row">{btn("Cancelar")}{btn("Guardar", "primary", "check")}</div></div></div></div>"""
    page("33-proyecto-C-resumen-y-dialogo", body, side=sidebar("projects"), overlay=dialog,
         tip="Las categorías y el audio del proyecto se resumen en Detalles y se cambian en un diálogo.",
         status="CrossVoice Clipper · Escape from Tarkov")


def project_sheet():
    no_tpl = f"""<div class="banner warn" style="padding:10px 12px">{ic("layers", WARN, 20)}<div class="grow"><div class="t" style="font-size:14px">Este proyecto todavía no tiene plantilla</div>
<div class="s">Se creó con una versión anterior de Clipper. Elige qué categorías buscará.</div>
<div class="row" style="margin-top:8px"><div class="field select" style="width:250px;min-height:34px;padding:5px 10px">Game communication</div>{btn("Usar esta plantilla", "compact primary")}</div></div></div>"""
    last = f"""<div class="chips">{''.join(f'<span class="tchip off">{toggle(False)}{n}</span>' for n in ["yes", "no", "help", "insult"])}<span class="tchip sel">{toggle(True)}hello</span></div>
<div class="inline warn" style="padding:7px 10px">{ic("alert", WARN, 16)}<div><div class="t">Deja al menos una categoría activa</div><div class="s">Sin ninguna, la extracción no tendría nada que buscar.</div></div></div>"""
    deleted = f"""<div class="banner" style="padding:10px 12px">{ic("info", SECONDARY, 20)}<div class="grow"><div class="t" style="font-size:14px">La plantilla Tarkov PMC ya no existe</div>
<div class="s">El proyecto conserva sus 27 categorías de la versión 1 y puedes seguir activándolas y desactivándolas. No recibirá versiones nuevas.</div></div></div>"""
    builtin = f"""<div class="banner info" style="padding:10px 12px">{ic("layers", ACCENT, 20)}<div class="grow"><div class="t" style="font-size:14px">Clipper 0.4 trae la versión 2 de Game communication</div>
<div class="s">Definiciones revisadas en 3 categorías. Mandalorian sigue en la versión 1 hasta que actualices.</div>
<div class="row" style="margin-top:8px">{btn("Ver cambios y actualizar", "compact accent-outline", "arrow")}</div></div></div>"""
    audio = f"""<div style="position:relative;height:150px"><div class="spread"><div class="row" style="gap:10px">{ic("volume", ACCENT, 18)}<b style="font-weight:600">Reducción de ruido de fondo</b></div>
<div class="field select focus" style="width:270px">Como en Ajustes (activada)</div></div>
<div class="dropdown" style="right:0;top:46px;width:270px"><div class="o hover">{ic("check", ACCENT)}<div class="t" style="font-weight:400">Como en Ajustes (activada)</div></div>
<div class="o"><span style="width:16px"></span><div class="t" style="font-weight:400">Activada en este proyecto</div></div><div class="o"><span style="width:16px"></span><div class="t" style="font-weight:400">Desactivada en este proyecto</div></div></div></div>"""
    uptodate = f"""<div class="spread"><div class="row" style="gap:10px">{ic("layers", ACCENT, 18)}<div><b style="font-weight:600">Game communication · versión 1</b><div class="small secondary">15 de 15 activas</div></div></div>{pill("✓ Al día", "ok")}</div>
<div class="chips">{''.join(f'<span class="tchip">{toggle(True)}{n}{kind_suffix(n)}</span>' for n in GAME[:8])}<span class="tchip">+7</span></div>"""
    body = f"""<div class="eyebrow">33 · CATEGORÍAS Y AUDIO DEL PROYECTO · ESTADOS COMUNES A A, B Y C</div><h1>Lo que puede pasarle a la plantilla de un proyecto</h1>
<div class="lead">Un proyecto guarda su propia copia de la versión de plantilla con la que se creó, con sus interruptores (D21, D36). Por eso no se rompe si la plantilla cambia o se elimina,
y los proyectos creados antes de esta versión eligen su plantilla una vez. Se dibujan con el estilo de A; en B y C van en su pestaña o en Detalles.</div>
<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{case(1, "Proyecto sin plantilla", "creado con una versión anterior de Clipper", no_tpl)}
{case(2, "La última categoría activa", "no se puede desactivar", last)}
{case(3, "Plantilla eliminada", "el proyecto conserva su copia", deleted)}
{case(4, "Versión nueva de una plantilla de serie", "llega con Clipper", builtin)}
{case(5, "Audio del proyecto", "como en Ajustes o propio (D14)", audio)}
{case(6, "Al día", "sin versiones nuevas", uptodate)}</div>"""
    sheet("33-proyecto-hoja-estados", body)


# ================================================================= 34 Template update with impact preview
CLIPS_STATE = pill("120 clips · 5 por revisar", "info")


def update_a():
    body = project_banner("Categorías", meta="1,2 GB", state=CLIPS_STATE)
    body += update_banner()
    body += '<div class="panel" style="flex:1"></div>'
    rows = f"""<div class="chg"><span class="ic add">+</span><div><div class="t">Grenade y Extract</div><div class="s">Categorías nuevas en Tactical. Se añaden activadas.</div></div><span class="small secondary">2 nuevas</span></div>
<div class="chg"><span class="ic del">−</span><div><div class="t">Sit</div><div class="s">Se quita de la plantilla. Estaba desactivada en este proyecto. Sus 3 clips se quedan en la biblioteca, marcados como de una categoría retirada.</div></div><span class="small secondary">3 clips</span></div>
<div class="chg"><span class="ic ren">→</span><div><div class="t"><span class="old">Reviving</span> → Healing</div><div class="s">Cambia de nombre. Lo que exportes a partir de ahora, archivos y perfil de Overlay, usará el nombre nuevo.</div></div><span class="small secondary">8 clips</span></div>
<div class="chg"><span class="ic mod">~</span><div><div class="t">Enemy</div><div class="s">Cambia qué busca: <span class="old">«{sb_def("Enemy")}»</span> → «{ENEMY_V2}» Sus clips pendientes de revisar se marcarán para reclasificarlos cuando tú lo pidas.</div></div><span class="small secondary">5 pendientes</span></div>"""
    dialog = f"""<div class="scrim"><div class="modal" style="width:860px"><div class="spread"><div><div class="eyebrow" style="color:#58A6FF">ESCAPE FROM TARKOV</div>
<h2 style="font-size:26px;margin-top:6px">Actualizar a Tarkov PMC versión 2</h2><div class="small secondary" style="margin-top:4px">Esto es lo que cambia en este proyecto. Nada cambia hasta que pulses Actualizar.</div></div>{ic("x", size=20)}</div>
<div class="panel raised" style="margin-top:18px;padding:6px 16px">{rows}</div>
<div class="row small secondary" style="margin-top:12px;gap:8px">{ic("check", OK, 14)}Tus interruptores se conservan: Whinging y Bye siguen desactivadas.</div>
<div class="spread" style="margin-top:20px"><span class="small muted">Esc para cancelar</span><div class="row">{btn("Cancelar")}{btn("Actualizar a la versión 2", "primary", "check")}</div></div></div></div>"""
    page("34-actualizar-A-dialogo", body, side=sidebar("projects"), overlay=dialog,
         tip="Actualizar es decisión tuya: la versión anterior sigue funcionando.", status="CrossVoice Clipper · Escape from Tarkov")


def update_b():
    body = (f'<div class="back" style="margin-bottom:12px">← Escape from Tarkov · Categorías</div>'
            + header("ACTUALIZAR PLANTILLA", "Tarkov PMC: versión 1 → versión 2",
                     "Compara las dos versiones y elige qué categorías nuevas activar. Nada cambia hasta que actualices.",
                     btn("Cancelar") + btn("Actualizar a la versión 2", "primary", "check")))

    def r(mark, v1, v2, effect, check=None):
        c = ""
        if check is not None:
            c = f'<span class="check {"on" if check else ""}">{ic("check", "#0A0A08", 12, 3) if check else ""}</span>'
        return (f'<tr><td class="mark-{mark}" style="width:34%">{v1}</td><td style="width:34%">{v2}</td>'
                f'<td><div class="row" style="gap:10px;align-items:flex-start">{c}<span class="small secondary">{effect}</span></div></td></tr>')
    rows = (r("add", '<span class="muted">—</span>', f'<b style="font-weight:600">Grenade</b> · Tactical<div class="small secondary">{GRENADE}</div>', "Activar en este proyecto", True)
            + r("add", '<span class="muted">—</span>', f'<b style="font-weight:600">Extract</b> · Tactical<div class="small secondary">{EXTRACT}</div>', "Activar en este proyecto", False)
            + r("del", '<b style="font-weight:600">Sit</b> · Emote<div class="small secondary">Estaba desactivada</div>', '<span class="muted">Se quita</span>', "3 clips se quedan en la biblioteca, marcados como de una categoría retirada")
            + r("ren", '<b style="font-weight:600">Reviving</b>', '<b style="font-weight:600">Healing</b>', "Lo que exportes desde ahora, archivos y perfil de Overlay, usará el nombre nuevo · 8 clips")
            + r("mod", f'<b style="font-weight:600">Enemy</b><div class="small secondary">{sb_def("Enemy")}</div>',
                f'<b style="font-weight:600">Enemy</b><div class="small secondary">{ENEMY_V2}</div>', "5 clips pendientes se marcarán para reclasificar cuando lo pidas"))
    body += f"""<div class="panel" style="margin-top:20px;padding:6px 8px"><table class="cmp"><tr><th>Versión 1 · la de tu proyecto</th><th>Versión 2</th><th>Efecto en Escape from Tarkov</th></tr>{rows}</table></div>
<div class="row small secondary" style="margin-top:12px;gap:8px">{ic("check", OK, 14)}Las otras 24 categorías no cambian, y tus interruptores se conservan.</div>"""
    page("34-actualizar-B-comparacion", body, side=sidebar("projects"),
         tip="Marca qué categorías nuevas quieres activar antes de actualizar.", status="CrossVoice Clipper · Escape from Tarkov")


# ================================================================= 35 Global settings
def settings_rows(variant):
    def row(icon, title, desc, control):
        return (f'<div class="setting-row" style="padding:10px 18px"><span>{ic(icon, "#58A6FF", 20)}</span><div><div style="font-weight:600">{title}</div>'
                f'<div class="small secondary" style="margin-top:3px">{desc}</div></div><div class="row">{control}</div></div>')

    def group(title, rows):
        return f'<div class="small muted" style="margin:11px 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div><div class="panel" style="padding:0">{rows}</div>'

    noise = row("volume", "Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz. Cada proyecto puede cambiarlo.",
                f'<span class="small secondary">Activada</span>{toggle(True)}')
    if variant == "a":
        voices = row("voice", "Exigencia al reconocer una voz",
                     "Punto de partida de cada voz nueva: lo que se tiene que parecer a sus muestras y lo que tiene que destacar sobre las demás voces.",
                     '<div style="display:flex;gap:14px;align-items:center"><div><div class="small secondary" style="margin-bottom:4px">Parecido mínimo</div>'
                     '<span class="stepper"><span class="b">−</span><span class="v">65 %</span><span class="b">+</span></span></div>'
                     '<div><div class="small secondary" style="margin-bottom:4px">Ventaja sobre otras voces</div>'
                     '<span class="stepper"><span class="b">−</span><span class="v">10 %</span><span class="b">+</span></span></div></div>')
        duration = row("clock", "Duración máxima de un clip", "Ningún clip la supera, ni al extraer ni al recortar. Se aplica a las extracciones nuevas.",
                       '<span class="stepper"><span class="b">−</span><span class="v">10 s</span><span class="b">+</span></span>')
    else:
        voices = row("voice", "Exigencia al reconocer una voz",
                     "Punto de partida de cada voz nueva. Más estricta: menos clips de otra persona, pero se escapan más del personaje.",
                     '<div style="width:470px"><div class="scale"><span>Muy permisiva</span><span>Permisiva</span><span class="on">Normal</span><span>Estricta</span><span>Muy estricta</span></div>'
                     '<div class="small muted" style="margin-top:6px;text-align:right">Normal: parecido mínimo 65 % · ventaja 10 % · <span class="link">Personalizar</span></div></div>')
        duration = row("clock", "Duración máxima de un clip", "Ningún clip la supera, ni al extraer ni al recortar. Se aplica a las extracciones nuevas.",
                       '<div style="width:470px"><div class="spread small"><span class="secondary">2 s</span><b style="font-weight:600;font-size:14px">10 s</b><span class="secondary">30 s</span></div>'
                       '<div class="slider" style="margin:9px 0 2px"><i style="width:28.5%"></i><b style="left:calc(28.5% - 7px)"></b></div></div>')
    lang = row("globe", "Idioma", "El de la interfaz y el de la traducción de los clips.", '<div class="field select" style="width:240px">Español</div>')
    lib = row("folder", "Carpeta de la biblioteca", "C:\\Usuarios\\…\\Documentos\\CrossVoice Clipper\\Biblioteca", btn("Cambiar…", icon="folder"))
    space = row("drive", "Espacio", "3 proyectos · 72 KB usados · disco C: con 812 GB libres", btn("Abrir en el Explorador", icon="external"))
    help_ = row("report", "Diagnóstico", "Lo que ha fallado, con sus detalles técnicos. Se queda en tu equipo.", btn("Ver diagnóstico", icon="arrow"))
    lic = row("info", "Licencias de terceros", "Los componentes de otros autores que usa Clipper.", btn("Ver licencias", icon="arrow"))
    return (group("GENERAL", lang) + group("PROCESADO", noise + voices + duration)
            + group("BIBLIOTECA", lib + space) + group("AYUDA", help_ + lic))


def settings_a():
    body = header("GESTIÓN GLOBAL", "Ajustes", "Preferencias que comparten todos tus proyectos.")
    body += f'<div style="width:1180px">{settings_rows("a")}</div>'
    page("35-ajustes-A-valores", body, side=sidebar("settings"),
         tip="El parecido y la ventaja de cada voz se ajustan después en su proyecto.")


def settings_b():
    body = header("GESTIÓN GLOBAL", "Ajustes", "Preferencias que comparten todos tus proyectos.")
    body += f'<div style="width:1180px">{settings_rows("b")}</div>'
    page("35-ajustes-B-escalas", body, side=sidebar("settings"),
         tip="Personalizar enseña los dos valores de la exigencia, para quien los quiera tocar.")


for build in (categories_a, categories_b, categories_sheet, create_a, create_b, create_empty,
              project_cats_a, project_cats_b, project_cats_c, project_sheet, update_a, update_b,
              settings_a, settings_b):
    build()
print("html files:", len(list(OUT.glob("*.html"))))
