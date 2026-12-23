"""Generate the «Clipper in a vertical or narrow window» mockups as HTML; render.ps1 makes the PNGs.

Screens: the Library with its editor in a vertical window (240, three alternatives), the navigation and the assistant in that window
(241, three alternatives), the shell's steps by width (242, common), the global pages and the first start (243, common), Voces and the
freedom to arrange panels (244, three alternatives), Exportación (245, three alternatives), the other project tabs (246, common) and the
dialogs with the assistant's parts (247, common). The window is
my vertical monitor maximized: 1080 × 2512 logical pixels. The shell, the Library and its editor are copied from the 227 generator (71 A
with D241's reasons, D251's chip, 182 B's grid and 227 A's arrow); the assistant's panel from the 194–200 generator. Interface copy is
Spanish (my language). The project «Patrulla Galáctica», its characters and its clips are made up.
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
TEXT = "#F4F1EB"
ON_ACCENT = "#0A0A08"
TALL = (1080, 2512)  # my vertical monitor, maximized (2560 × 1080 turned, 100 %, less the taskbar)

# ---------------------------------------------------------------- icons (24x24 stroke)
P = {
    "grid": '<rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/>',
    "tag": '<path d="M3 12V4h8l9 9-8 8z"/><circle cx="7.5" cy="7.5" r="1.5"/>',
    "chip": '<rect x="7" y="7" width="10" height="10" rx="1.5"/><path d="M9 3v4M15 3v4M9 17v4M15 17v4M3 9h4M3 15h4M17 9h4M17 15h4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "sliders": '<path d="M4 6h10M18 6h2M4 12h4M12 12h8M4 18h12M20 18h0"/><circle cx="16" cy="6" r="2"/><circle cx="10" cy="12" r="2"/><circle cx="18" cy="18" r="2"/>',
    "alert": '<path d="M12 3l10 18H2z"/><path d="M12 10v5M12 18v.5"/>',
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "dots": '<circle cx="5" cy="12" r="1.3"/><circle cx="12" cy="12" r="1.3"/><circle cx="19" cy="12" r="1.3"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "back": '<path d="M19 12H5M11 6l-6 6 6 6"/>',
    "play": '<path d="M8 5v14l11-7z"/>',
    "undo": '<path d="M9 14L4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-3"/>',
    "scissors": '<circle cx="6" cy="7" r="3"/><circle cx="6" cy="17" r="3"/><path d="M8.5 8.5L20 18M8.5 15.5L20 6"/>',
    "join": '<path d="M4 7h6v10H4M20 7h-6v10h6"/><path d="M10 12h4"/>',
    "level": '<path d="M4 20V10M9 20V6M14 20v-8M19 20V8"/><path d="M2 4h20" stroke-dasharray="2 2"/>',
    "skip": '<path d="M6 5v14l9-7z"/><path d="M18 5v14"/>',
    "up": '<path d="M12 19V5M6 11l6-6 6 6"/>',
    "down": '<path d="M12 5v14M6 13l6 6 6-6"/>',
    "chev": '<path d="M6 9l6 6 6-6"/>',
    "chat": '<path d="M4 5h16v11H9l-5 4z"/><path d="M8 9h8M8 12h5"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "menu": '<path d="M4 7h16M4 12h16M4 17h16"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "voice": '<path d="M12 3a3 3 0 0 0-3 3v6a3 3 0 0 0 6 0V6a3 3 0 0 0-3-3z"/><path d="M5 11a7 7 0 0 0 14 0M12 18v3"/>',
    "wave": '<path d="M3 12h2M7 8v8M11 5v14M15 9v6M19 11v2"/>',
    "send": '<path d="M12 19V5M6 11l6-6 6 6"/>',
    "hand": '<path d="M8 13V5.5a1.5 1.5 0 0 1 3 0V12M11 11V4.5a1.5 1.5 0 0 1 3 0V12M14 11.5V6a1.5 1.5 0 0 1 3 0v8a6 6 0 0 1-6 6h-1a6 6 0 0 1-5-3l-2-3.5a1.5 1.5 0 0 1 2.6-1.5L8 14"/>',
    "grip": '<path d="M8 9h8M8 15h8"/>',
}


def ic(name, color="currentColor", size=16, sw=1.8, fill="none"):
    return (f'<svg class="ico" width="{size}" height="{size}" style="width:{size}px;height:{size}px;flex:none" viewBox="0 0 24 24" fill="{fill}" '
            f'stroke="{color}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round">{P[name]}</svg>')


LOGO = ('<svg width="36" height="36" viewBox="0 0 36 36" fill="none">'
        '<rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/>'
        '<rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/>'
        '<path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/>'
        '</svg>')


def brand():
    return (f'<div class="brand">{LOGO}<div class="word"><div class="name">Cross<em>Voice</em></div>'
            '<div class="sub">Clipper</div></div></div>')


NAV = [("categories", "tag", "Categorías"), ("projects", "grid", "Proyectos"), ("models", "chip", "Modelos"),
       ("exports", "export", "Exportación"), ("settings", "sliders", "Ajustes")]


def sidebar(active, width=180):
    items = "".join(f'<a class="{"on" if key == active else ""}">{ic(icon)}{label}</a>' for key, icon, label in NAV)
    pad = "padding:24px 14px 16px" if width >= 180 else "padding:24px 8px 16px"
    return (f'<aside class="sidebar" style="{pad}">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a>{ic("alert")}Incidencias</a></nav>'
            '<div class="tagline">Tus fuentes.<br>Tus clips.</div></div></aside>')


def rail(active, tip=None):
    """Overlay's compact sidebar: 64 pixels, the icons, each name in its tooltip."""
    items = ""
    for key, icon, label in NAV:
        t = f'<div class="railtip">{label}</div>' if tip == key else ""
        items += f'<a class="{"on" if key == active else ""}{" hover" if tip == key else ""}">{ic(icon, size=18)}{t}</a>'
    return (f'<aside class="railside"><div class="raillogo">{LOGO}</div><nav>{items}</nav>'
            f'<div class="railbottom"><a>{ic("alert", size=18)}</a></div></aside>')


def as_rail():
    return f'<div class="as-rail"><div class="as-tab">{ic("chat", ACCENT, 17)}</div><div class="as-vert">Asistente</div></div>'


EXTRA_CSS = f"""<style>
.app {{ grid-template-rows:34px minmax(0,1fr) 32px; }}
.main {{ min-height:0; }}
.content {{ overflow:hidden; }}
.lvl {{ display:inline-flex; align-items:center; gap:6px; font-size:12px; padding:2px 9px; border-radius:10px; border:1px solid #2b5a8a; color:{ACCENT}; background:var(--selected-soft); white-space:nowrap; }}
.edacts {{ flex-wrap:wrap; }}
.gridhead {{ display:flex; align-items:baseline; justify-content:space-between; font-size:12px; color:{SECONDARY}; margin-bottom:6px; }}
.gridhead b {{ color:{TEXT}; font-weight:600; font-size:13px; }}
.cgrid {{ display:grid; grid-template-columns:repeat(var(--cols, 4), minmax(0, 1fr)); gap:4px; }}
.cg {{ display:flex; align-items:center; justify-content:space-between; gap:6px; height:25px; padding:0 8px; border-radius:5px; background:var(--raised); font-size:12px; border:1px solid transparent; white-space:nowrap; }}
.cg span {{ overflow:hidden; text-overflow:ellipsis; }}
.cg b {{ font-weight:600; font-variant-numeric:tabular-nums; }}
.cg.empty {{ background:transparent; color:#6E6D75; border-color:#26262b; }}
.cg.empty b {{ font-weight:400; }}
th.s {{ white-space:nowrap; }}
th.s .h {{ display:inline-flex; align-items:center; gap:5px; }}
th.s.on .h {{ color:{TEXT}; font-weight:600; }}
/* the compact sidebar (Overlay's, below 1150) */
.railside {{ background:var(--surface); border-right:1px solid var(--border); display:flex; flex-direction:column; align-items:center; padding:22px 0 14px; min-height:0; }}
.raillogo {{ margin-bottom:22px; }}
.railside nav {{ display:flex; flex-direction:column; gap:6px; }}
.railside a {{ position:relative; width:44px; height:42px; border-radius:7px; display:flex; align-items:center; justify-content:center; border:1px solid transparent; color:{TEXT}; }}
.railside a.on {{ background:var(--selected); border-color:var(--accent); }}
.railside a.hover {{ background:var(--hover); }}
.railbottom {{ margin-top:auto; }}
.railtip {{ position:absolute; left:54px; top:7px; background:var(--raised); border:1px solid var(--border); border-radius:6px; padding:5px 10px; font-size:13px; white-space:nowrap; z-index:9; box-shadow:0 10px 24px rgba(0,0,0,.5); }}
/* the assistant (from the 194–200 sheets) */
.as-rail {{ width:46px; background:var(--surface); border-left:1px solid var(--border); display:flex; flex-direction:column; align-items:center; gap:12px; padding-top:16px; }}
.as-tab {{ width:34px; height:34px; border-radius:8px; border:1px solid var(--accent); background:var(--selected); display:flex; align-items:center; justify-content:center; }}
.as-vert {{ writing-mode:vertical-rl; font-size:12.5px; color:{SECONDARY}; letter-spacing:.03em; }}
.as-panel {{ position:relative; background:var(--surface); border-left:1px solid var(--border); display:flex; flex-direction:column; min-height:0; box-sizing:border-box; }}
.as-panel.over {{ position:absolute; top:0; right:0; bottom:0; z-index:6; box-shadow:-18px 0 40px rgba(0,0,0,.55); }}
.as-panel.bottom {{ border-left:0; border-top:1px solid var(--border); }}
.as-grip {{ position:absolute; left:-4px; top:0; bottom:0; width:7px; display:flex; align-items:center; justify-content:center; }}
.as-grip i {{ width:4px; height:46px; border-radius:3px; background:#55545c; }}
.as-hgrip {{ position:absolute; top:-4px; left:0; right:0; height:7px; display:flex; align-items:center; justify-content:center; }}
.as-hgrip i {{ height:4px; width:46px; border-radius:3px; background:#55545c; }}
.as-head {{ display:flex; align-items:center; gap:10px; padding:14px 14px 12px 18px; border-bottom:1px solid var(--border); font-size:15px; }}
.as-ctx {{ display:inline-flex; align-items:center; gap:6px; font-size:12px; color:{SECONDARY}; border:1px solid var(--border); border-radius:12px; padding:2px 9px; }}
.as-head .ib {{ width:28px; height:28px; display:inline-flex; align-items:center; justify-content:center; }}
.as-msgs {{ flex:1; min-height:0; overflow:hidden; padding:16px 18px; display:flex; flex-direction:column; gap:13px; font-size:14px; line-height:1.5; }}
.as-me {{ align-self:flex-end; max-width:86%; background:var(--selected); border:1px solid #2b5a8a; border-radius:12px 12px 3px 12px; padding:9px 13px; }}
.as-card {{ border:1px solid var(--border); border-radius:9px; background:var(--raised); padding:12px 14px; display:flex; flex-direction:column; gap:9px; }}
.as-card .ct {{ display:flex; align-items:center; gap:9px; font-size:14px; }}
.as-table {{ display:grid; grid-template-columns:1fr 1fr 1fr; gap:5px; }}
.as-table div {{ display:flex; justify-content:space-between; padding:4px 10px; border-radius:5px; background:var(--surface); font-size:12.5px; }}
.as-comp {{ position:relative; padding:10px 14px 9px 18px; border-top:1px solid var(--border); }}
.as-box {{ border:1px solid var(--secondary); border-radius:10px; background:var(--window); padding:10px 10px 9px 13px; display:flex; flex-direction:column; gap:10px; }}
.as-text {{ min-height:38px; font-size:14px; color:{MUTED}; }}
.as-mode {{ display:inline-flex; align-items:center; gap:7px; font-size:12.5px; border:1px solid var(--border); border-radius:7px; padding:4px 9px; white-space:nowrap; }}
.as-send {{ width:30px; height:30px; border-radius:8px; background:var(--accent); display:inline-flex; align-items:center; justify-content:center; opacity:.4; }}
.link {{ color:{ACCENT}; font-size:12.5px; white-space:nowrap; display:inline-flex; align-items:center; gap:5px; }}
/* the stacked Library */
.hdiv {{ height:16px; display:flex; align-items:center; justify-content:center; flex:none; }}
.hdiv i {{ width:56px; height:4px; border-radius:3px; background:#55545c; }}
.vdiv {{ width:16px; display:flex; align-items:center; justify-content:center; flex:none; }}
.vdiv i {{ height:56px; width:4px; border-radius:3px; background:#55545c; }}
.deckbar {{ display:flex; align-items:center; gap:10px; padding-bottom:12px; margin-bottom:12px; border-bottom:1px solid var(--border); font-size:13px; color:{SECONDARY}; }}
.deckbar b {{ color:{TEXT}; font-weight:600; }}
.tabs.tight .tab {{ padding:11px 11px; }}
.tabmore {{ margin-left:auto; display:flex; align-items:center; gap:6px; padding:11px 10px; font-size:14px; color:{SECONDARY}; }}
.topbar {{ display:flex; align-items:center; gap:14px; padding:0 14px 0 16px; height:52px; border-bottom:1px solid var(--border); background:var(--surface); position:relative; }}
.topbar .menubtn {{ display:inline-flex; align-items:center; gap:9px; padding:7px 12px; border:1px solid var(--accent); border-radius:7px; background:var(--selected); font-size:14px; }}
.topmenu {{ position:absolute; top:48px; left:68px; width:260px; z-index:9; }}
.note {{ position:absolute; z-index:12; background:#1b2a3b; border:1px solid {ACCENT}; color:{TEXT}; border-radius:8px; padding:8px 12px; font-size:13px; line-height:1.4; box-shadow:0 10px 24px rgba(0,0,0,.5); }}
.note b {{ color:{ACCENT}; }}
.mini-cap {{ font-size:15px; font-weight:600; margin:0 0 4px; }}
.mini-sub {{ font-size:12.5px; color:{SECONDARY}; margin-bottom:8px; line-height:1.4; }}
.zoomwrap {{ border:1px solid #2c2c31; border-radius:6px; overflow:hidden; background:#000; }}
.rules {{ border-collapse:collapse; font-size:13.5px; width:100%; }}
.rules th, .rules td {{ text-align:left; padding:7px 10px; border-bottom:1px solid #26262b; vertical-align:top; }}
.rules th {{ color:{SECONDARY}; font-weight:600; font-size:12.5px; }}
.rules td b {{ font-weight:600; }}
.kv2 {{ display:grid; grid-template-columns:auto 1fr; gap:4px 12px; font-size:13px; }}
.kv2 span:nth-child(odd) {{ color:{SECONDARY}; }}
/* Voces (from the 225 sheets) */
.entry {{ display:flex; gap:10px; align-items:flex-start; padding:9px 10px; border:1px solid transparent; border-radius:8px; }}
.entry.on {{ border-color:var(--accent); background:var(--selected-soft); }}
.entry .av {{ width:30px; height:30px; border-radius:50%; border:1px dashed var(--secondary); display:inline-flex; align-items:center; justify-content:center; flex:none; font-size:11px; color:var(--secondary); }}
.entry .av.solid {{ border-style:solid; }}
.ans {{ display:inline-flex; align-items:center; gap:7px; padding:4px 10px; border:1px solid var(--border); border-radius:7px; font-size:13px; white-space:nowrap; background:var(--surface); }}
.ans .k {{ color:{MUTED}; font-size:11px; }}
.pcard {{ border:1px solid var(--border); border-radius:8px; background:var(--raised); padding:10px 12px; display:flex; flex-direction:column; gap:8px; }}
.pcard.on {{ border-color:var(--accent); background:#0F1B2A; }}
.grab {{ display:inline-flex; color:{MUTED}; cursor:grab; }}
.ghost {{ opacity:.55; outline:2px dashed {ACCENT}; outline-offset:3px; }}
.dropline {{ height:6px; border-radius:3px; background:{ACCENT}; box-shadow:0 0 12px rgba(88,166,255,.7); }}
.dropzone {{ border:1px dashed #2b5a8a; border-radius:8px; color:{ACCENT}; font-size:13px; display:flex; align-items:center; justify-content:center; background:rgba(88,166,255,.06); }}
/* Exportación (from the 81 B and 184 A sheets) */
.rad {{ width:16px; height:16px; border-radius:50%; border:2px solid var(--secondary); flex:none; box-sizing:border-box; }}
.rad.on {{ border-color:var(--accent); box-shadow:inset 0 0 0 3px var(--raised); background:var(--accent); }}
.vline {{ height:30px; box-sizing:border-box; }}
.vline.vempty {{ color:#6E6D75; border-style:dashed; }}
.vline.vempty .n {{ color:#6E6D75; }}
</style>"""


def window(body, *, size, side="rail", active="projects", right="rail", tip="", status="CrossVoice Clipper · Patrulla Galáctica",
           pad=None, overlay="", railtip=None, top=None):
    """One Clipper window at its logical size. side: 180, 156 or rail (64); right: rail, a width, or "" (none)."""
    w, h = size
    side_w = {"full": 180, "mid": 156, "rail": 64, "none": 0}[side]
    side_html = sidebar(active, 180) if side == "full" else sidebar(active, 156) if side == "mid" else rail(active, railtip) if side == "rail" else ""
    right_html, right_w = "", "0px"
    if right == "rail":
        right_html, right_w = as_rail(), "46px"
    elif isinstance(right, tuple):
        right_html, right_w = right[1], f"{right[0]}px"
    if pad is None:
        pad = {"full": "26px 32px 18px 38px", "mid": "26px 24px 18px 30px", "rail": "16px 24px 16px 24px", "none": "16px 24px 16px 24px"}[side]
    cols = f"{side_w}px minmax(0,1fr) {right_w}" if side_w else f"minmax(0,1fr) {right_w}"
    footer = (f'<div class="footer"><b>Consejo:</b><span style="color:{OK};margin-right:6px">{ic("bulb", OK, 13)}</span>{tip}<span class="right">{status}</span></div>'
              if tip else f'<div class="footer" style="justify-content:flex-end;padding-right:18px">{status}</div>')
    topbar = top or ""
    rows = "34px 52px minmax(0,1fr) 32px" if top else "34px minmax(0,1fr) 32px"
    return (f'<div class="app" style="width:{w}px;height:{h}px;grid-template-rows:{rows};position:relative">'
            f'<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>Salir de CrossVoice Clipper</span><span>–</span><span>▫</span><span>×</span></div></div>'
            f'{topbar}<div class="main" style="grid-template-columns:{cols};position:relative">{side_html}<main class="content" style="position:relative;padding:{pad}">{body}</main>{right_html}{overlay}</div>'
            f'{footer}</div>')


def page(name, html, *, canvas):
    w, h = canvas
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    fit = f"<style>html, body {{ width:{w}px; height:{h}px; margin:0; overflow:hidden; background:#000; }}</style>"
    doc = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><meta name="canvas" content="{w}x{h}"><title>{name}</title>{links}{EXTRA_CSS}{fit}</head>
<body>{html}</body></html>"""
    (OUT / f"{name}.html").write_text(doc, encoding="utf-8")


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def pill(text, kind=""):
    return f'<span class="pill {kind}">{text}</span>'


def play(size=30):
    return f'<span class="pb" style="width:{size}px;height:{size}px">{ic("play", TEXT, 13, 1.5, TEXT)}</span>'


# ================================================================= made-up data
# text, translation, character ("" for none), category ("" for none), state (ok, warn), reason, reviewed, sound group
VEGA, RUIZ, BIX, KAEL = "Capitana Vega", "Doc Ruiz", "Bix", "Kael"
CLIPS = [
    ("Stay behind me and keep quiet.", "Quédate detrás de mí y no hagas ruido.", KAEL, "follow", "ok", "", False, ""),
    ("We hold this corridor until dawn.", "Aguantamos este pasillo hasta el amanecer.", VEGA, "hold", "ok", "", False, ""),
    ("Thanks, I owe you one.", "Gracias, te debo una.", BIX, "thanks", "ok", "", True, ""),
    ("", "", RUIZ, "scream", "warn", "Sonido que no se publica solo", False, "Grito"),
    ("Easy now, nobody has to get hurt.", "Tranquilo, nadie tiene que salir herido.", RUIZ, "friendly", "warn", "La categoría no está clara", False, ""),
    ("Absolutely not.", "Ni hablar.", VEGA, "no", "ok", "", False, ""),
    ("", "", BIX, "laugh", "ok", "", False, "Risa"),
    ("Move, move, move!", "¡Vamos, vamos, vamos!", KAEL, "follow", "warn", "La categoría no está clara", False, ""),
    ("Over here, quickly!", "¡Aquí, rápido!", RUIZ, "help", "ok", "", False, ""),
    ("You picked the wrong ship.", "Te has equivocado de nave.", KAEL, "intimidate", "ok", "", True, ""),
    ("", "", "", "effort", "warn", "Sonido: falta saber de quién es", False, "Suspiro o esfuerzo"),
    ("Yes, captain.", "Sí, capitana.", BIX, "yes", "ok", "", True, ""),
    ("Sorry, that was my fault.", "Perdón, ha sido culpa mía.", BIX, "", "warn", "Sin categoría", False, ""),
    ("Back to the shuttle!", "¡Volved a la lanzadera!", VEGA, "retreat", "ok", "", False, ""),
    ("Nobody leaves this deck.", "Nadie sale de esta cubierta.", VEGA, "hold", "ok", "", False, ""),
    ("Keep your head down.", "Agacha la cabeza.", KAEL, "follow", "ok", "", False, ""),
    ("I need a medic over here!", "¡Necesito un médico aquí!", BIX, "help", "ok", "", False, ""),
    ("Hello there, stranger.", "Hola, forastero.", RUIZ, "hello", "ok", "", False, ""),
    ("Not today.", "Hoy no.", KAEL, "no", "ok", "", False, ""),
    ("Good work, all of you.", "Buen trabajo, todos.", VEGA, "respect", "ok", "", True, ""),
    ("Fall back, fall back!", "¡Retirada, retirada!", BIX, "retreat", "warn", "Bordes dudosos", False, ""),
    ("Is that the best you've got?", "¿Eso es todo lo que tienes?", KAEL, "insult", "ok", "", False, ""),
    ("Hold still, this will sting.", "Quieto, esto va a escocer.", RUIZ, "friendly", "ok", "", False, ""),
    ("", "", VEGA, "effort", "ok", "", False, "Suspiro o esfuerzo"),
    ("Right behind you.", "Justo detrás de ti.", BIX, "follow", "ok", "", False, ""),
    ("Weapons down. Now.", "Bajad las armas. Ya.", VEGA, "intimidate", "ok", "", False, ""),
    ("Copy that.", "Recibido.", KAEL, "yes", "ok", "", False, ""),
    ("We are not alone out here.", "No estamos solos aquí fuera.", RUIZ, "", "warn", "Sin categoría", False, ""),
    ("Charge!", "¡Al ataque!", BIX, "battle", "ok", "", False, ""),
    ("Thank you, doc.", "Gracias, doc.", KAEL, "thanks", "ok", "", False, ""),
    ("", "", RUIZ, "laugh", "ok", "", False, "Risa"),
    ("Stay sharp.", "Atentos.", VEGA, "follow", "ok", "", False, ""),
    ("I'm sorry, I didn't mean it.", "Lo siento, no quería.", BIX, "sorry", "ok", "", False, ""),
    ("On my mark.", "A mi señal.", VEGA, "hold", "ok", "", False, ""),
    ("Get away from her!", "¡Apártate de ella!", KAEL, "intimidate", "warn", "Voz dudosa", False, ""),
    ("Patch me through.", "Pásame la comunicación.", RUIZ, "", "warn", "Sin categoría", False, ""),
    ("Hey, over here!", "¡Eh, aquí!", BIX, "hello", "ok", "", False, ""),
    ("No way. Not happening.", "Ni de broma. No va a pasar.", KAEL, "no", "ok", "", False, ""),
    ("Hold the line!", "¡Mantened la línea!", VEGA, "hold", "ok", "", False, ""),
    ("Good to see you.", "Me alegro de verte.", RUIZ, "hello", "ok", "", False, ""),
]
COUNTS = "Todos 40", "Publicados 31", "Dudosos 9", "Rechazados 1"
CATS = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendly", "retreat", "hold", "hello", "follow", "battle",
        "respect", "cry", "scream", "effort"]
GRID = {}
for c in CLIPS:
    if c[4] == "ok" and c[2] and c[3]:
        GRID[c[3]] = GRID.get(c[3], 0) + 1
ON = 4  # the doubtful clip chosen


# ================================================================= the project shell (ProjectView.xaml)
TABS = [("Resumen", None), ("Fuentes", 3), ("Voces", 4), ("Extracción", None), ("Biblioteca", 40), ("Compositor", None),
        ("Exportación", None), ("Ajustes del proyecto", None)]


def tabs_html(on, *, tight=False, upto=None):
    t = ""
    shown = TABS if upto is None else TABS[:upto]
    for label, count in shown:
        cnt = f' <span class="count">{count}</span>' if count is not None else ""
        t += f'<div class="tab {"on" if label == on else ""}">{label}{cnt}</div>'
    more = f'<div class="tabmore">Más {ic("chev", SECONDARY, 14)}</div>' if upto is not None and upto < len(TABS) else ""
    return f'<div class="tabs{" tight" if tight else ""}" style="margin:14px 0 14px">{t}{more}</div>'


def banner(on, *, compact=False, stacked_actions=False, tight=True, upto=None):
    state = pill("3 fuentes", "info") + " " + pill("✓ Extracción terminada · 3 fuentes", "ok")
    size = "width:64px;height:64px;font-size:24px;padding:6px 7px" if compact else ""
    cov = f'<div class="cover c-violet" style="{size}">PG</div>'
    dots = f'<span class="btn icon">{ic("dots", sw=2.6)}</span>'
    acts = f'<div class="row">{btn("Ver en la Biblioteca", "primary", "arrow", ON_ACCENT)}{dots}</div>'
    title = "font-size:22px" if compact else "font-size:27px"
    ident = (f'<div class="row" style="gap:16px">{cov}<div><h2 style="{title}">Patrulla Galáctica</h2>'
             f'<div class="small secondary" style="margin:3px 0 8px">Creado el 2 dic · Biblioteca\\Patrulla Galáctica · Game communication · 0,9 GB</div>'
             f'<div class="row" style="gap:6px">{state}</div></div></div>')
    inner = (f'<div>{ident}<div style="margin-top:12px">{acts}</div></div>' if stacked_actions
             else f'<div class="spread">{ident}{acts}</div>')
    pad = "padding:12px 16px" if compact else "padding:14px 18px"
    return (f'<div class="back" style="margin-bottom:10px">← Proyectos</div>'
            f'<div class="panel hero" style="{pad};position:relative;overflow:visible">{inner}</div>{tabs_html(on, tight=tight, upto=upto)}')


# ================================================================= the Library (71 A as LibraryView.xaml draws it)
def sel(text, chosen=False, flex=1):
    edge = f";border-color:{ACCENT};color:{TEXT}" if chosen else ""
    return f'<div class="field select" style="min-height:36px;padding:5px 10px;white-space:nowrap;flex:{flex};min-width:0;overflow:hidden{edge}">{text}</div>'


def lib_filters(two_rows=False, portrait=False):
    seg1 = '<div class="seg"><span class="on">Clips</span><span>Cobertura</span></div>'
    seg2 = '<div class="seg">' + "".join(f'<span{" class=on" if i == 0 else ""}>{t}</span>' for i, t in enumerate(COUNTS)) + '</div>'
    search = f'<div class="search" style="flex:2;min-width:0;height:36px">{ic("search", MUTED, 14)}Buscar en el texto o la traducción</div>'
    lists = sel("Todos los personajes") + sel("Todas las categorías") + sel("Frases y sonidos") + sel("Todos los motivos")
    if portrait:
        return (f'<div style="display:flex;flex-direction:column;gap:10px"><div class="row" style="gap:10px">{seg1}{seg2}{search.replace("flex:2", "flex:1")}</div>'
                f'<div class="row" style="gap:10px">{lists}</div></div>')
    if two_rows:
        return (f'<div style="display:flex;flex-direction:column;gap:8px"><div class="row" style="gap:8px">{seg1}</div><div class="row" style="gap:8px">{seg2}</div>'
                f'<div class="row" style="gap:8px">{search.replace("flex:2", "flex:1")}</div>'
                f'<div class="row" style="gap:8px">{sel("Todos los personajes")}{sel("Todas las categorías")}</div>'
                f'<div class="row" style="gap:8px">{sel("Frases y sonidos")}{sel("Todos los motivos")}</div></div>')
    return (f'<div style="display:flex;flex-direction:column;gap:10px"><div class="row" style="gap:10px">{seg1}{seg2}</div>'
            f'<div class="row" style="gap:10px">{search}{lists}</div></div>')


def state_cell(state, reason, reviewed):
    if state == "ok":
        rev = f' <span style="color:{ACCENT};font-size:12px">· revisado</span>' if reviewed else ""
        return f'<span class="state-ok">✓ Publicado</span>{rev}'
    return f'<span class="state-warn">● Dudoso</span><div class="small secondary" style="margin-top:2px">{reason}</div>'


def clip_title(clip, under=True):
    text, tr, *_rest = clip
    group = clip[7]
    if text:
        return f'<div style="font-weight:600">«{text}»</div>' + (f'<div class="small secondary">{tr}</div>' if under else "")
    return f'<div style="font-weight:600">{group}</div>' + ('<div class="small muted">Sin palabras</div>' if under else "")


def lib_table(clips, on, *, rows=None, state=True, char_w=170, cat_w=150, state_w=230):
    heads = (f'<th class="s on"><span class="h">Clip{ic("up", ACCENT, 14, 2.2)}</span></th><th class="s"><span class="h">Personaje</span></th>'
             f'<th class="s"><span class="h">Categoría</span></th>' + ('<th class="s"><span class="h">Estado</span></th>' if state else ""))
    out = f'<tr><th style="width:44px"></th>{heads}</tr>'
    for i, clip in enumerate(clips[:rows]):
        text, tr, char, cat, st, reason, reviewed, group = clip
        cl = ' class="on"' if i == on else ""
        who = char or '<span class="muted">—</span>'
        chip = f'<span class="catchip">{cat}</span>' if cat else '<span class="small muted">Sin categoría</span>'
        stc = f'<td style="width:{state_w}px;white-space:nowrap">{state_cell(st, reason, reviewed)}</td>' if state else ""
        out += (f'<tr{cl}><td style="width:44px">{play(30)}</td><td>{clip_title(clip)}</td><td style="width:{char_w}px">{who}</td>'
                f'<td style="width:{cat_w}px">{chip}</td>{stc}</tr>')
    return f'<table class="compact">{out}</table>'


def lib_list(clips, on, rows):
    """71 C's two-line rows: the words, then who, the category and the state."""
    out = ""
    for i, clip in enumerate(clips[:rows]):
        text, tr, char, cat, st, reason, reviewed, group = clip
        q = f"«{text}»" if text else group
        who = char or "—"
        chip = f'<span class="catchip">{cat}</span>' if cat else '<span class="muted">Sin categoría</span>'
        stx = f'<span class="state-ok">✓</span>' if st == "ok" else f'<span class="state-warn">● {reason}</span>'
        out += (f'<div class="lclip{" on" if i == on else ""}" style="display:flex;gap:10px;align-items:center">{play(28)}<div style="min-width:0;flex:1">'
                f'<div class="q">{q}</div><div class="m"><span>{who}</span>{chip}{stx}</div></div></div>')
    return f'<div style="display:flex;flex-direction:column;gap:2px">{out}</div>'


def wave(width, height, seed, scale, *, total=2.4):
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
    for k in range(0, 12):
        rel = k * 0.5
        if rel > total:
            break
        label = "<b>0</b>" if k == 0 else f'+{rel:.1f}'.replace(".", ",")
        ticks.append(f'<span style="left:{rel / total * 100:.2f}%">{label}</span>')
    svg = f'<svg width="{width}" height="{height}" viewBox="0 0 {width} {height}" preserveAspectRatio="none">{"".join(parts)}</svg>'
    return f'<div class="wedit">{svg}<div class="ruler abs">{"".join(ticks)}</div></div>'


def ed_head(clip):
    text, tr, char, cat, state, reason, reviewed, group = clip
    title = f"«{text}»" if text else group
    trl = f'<div class="small secondary" style="margin-top:3px">{tr}</div>' if tr else '<div class="small muted" style="margin-top:3px">Sin palabras</div>'
    st = (pill("✓ Publicado", "ok") + ' <span class="small secondary">Pasó todas las comprobaciones</span>' if state == "ok"
          else pill("● Dudoso", "warn") + f' <span class="small secondary">{reason}</span>')
    lvl = f'<span class="lvl">{ic("level", ACCENT, 13)}Volumen igualado · +9 dB</span>'
    return (f'<div><div class="row" style="gap:12px;align-items:flex-start">{play(34)}<div class="grow"><div style="font-weight:600;font-size:16px">{title}</div>{trl}'
            f'<div class="small muted" style="margin-top:4px">T1E04.mkv · 08:12–08:14 · 1,9 s · Clasificado por Qwen4 35B A3B</div></div></div>'
            f'<div class="row" style="gap:8px;margin-top:10px;flex-wrap:wrap">{st}{lvl}</div></div>')


def transport():
    seg = '<div class="seg"><span class="on">Clip</span><span>Con contexto</span></div>'
    buttons = (btn("Escuchar", "sm primary", "play", ON_ACCENT) + btn("Dividir aquí", "sm dis", "scissors")
               + btn("Unir con el siguiente", "sm dis", "join") + btn("Deshacer", "sm dis", "undo"))
    return f'<div class="edbar">{seg}<span class="time">0,0 / 1,9 s</span></div><div class="edbar">{buttons}</div>'


def fields(char, cat):
    return (f'<div class="edfields"><div><div class="label">Personaje</div><div class="field select">{char or "Elige un personaje"}</div></div>'
            f'<div><div class="label">Categoría</div><div class="field select">{cat or "Elige una categoría"}</div></div></div>')


def actions(state):
    if state == "ok":
        return f'<div class="edacts">{btn("Guardar cambios", "sm primary dis", "check")}{btn("Rechazar", "sm danger", "x")}</div>'
    return (f'<div class="edacts">{btn("Aprobar y siguiente", "sm primary", "check", ON_ACCENT)}{btn("Saltar", "sm", "skip")}'
            f'{btn("Rechazar", "sm danger", "x")}</div>')


def decided(clip):
    char, cat, state = clip[2], clip[3], clip[4]
    lines = [("check", OK, f"Voz de {char} reconocida"),
             ("check", OK, f"Categoría «{cat}» confirmada") if state == "ok" else ("alert", WARN, f"Categoría: la comprobación no confirmó «{cat}»"),
             ("check", OK, "Bordes limpios"), ("check", OK, "Transcripción segura")]
    items = "".join(f'<span>{ic(i, c, 13)}{t}</span>' for i, c, t in lines)
    return f'<div><div class="label" style="margin-bottom:4px">CÓMO SE DECIDIÓ</div><div class="decided">{items}</div></div>'


def grid_b(cols=4):
    cells = ""
    for c in CATS:
        n = GRID.get(c, 0)
        cells += f'<div class="cg{"" if n else " empty"}"><span>{c}</span><b>{n or "—"}</b></div>'
    total = sum(GRID.values())
    return (f'<div style="--cols:{cols}"><div class="gridhead"><b>Publicados por categoría</b><span>Todos los personajes · {total}</span></div>'
            f'<div class="cgrid">{cells}</div></div>')


def editor(clip, wave_w=540, wave_h=92):
    return f'{ed_head(clip)}{wave(wave_w, wave_h, 7, .86)}{transport()}{fields(clip[2], clip[3])}{actions(clip[4])}{decided(clip)}'


COLUMN = "display:flex;flex-direction:column;gap:12px;min-height:0;overflow:hidden"


def lib_side_by_side(*, table_rows=14, editor_w=600):
    """As now: the table, the divider, the editor and the grid on the right."""
    left = (f'<div class="panel" style="padding:12px 14px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
            f'{lib_filters()}{lib_table(CLIPS, ON, rows=table_rows, state=False)}</div>')
    right = (f'<div style="display:flex;flex-direction:column;gap:12px;min-height:0"><div class="panel" style="padding:16px 18px;flex:1;{COLUMN}">{editor(CLIPS[ON], editor_w - 60)}</div>'
             f'<div class="panel" style="padding:12px 18px 14px">{grid_b()}</div></div>')
    return f'<div style="display:grid;grid-template-columns:minmax(0,1fr) 16px {editor_w}px;flex:1;min-height:0">{left}<div class="vdiv"><i></i></div>{right}</div>'


def lib_stacked(*, list_h, table_rows, wave_w=860, wave_h=120, grid_cols=6, state=True):
    """240 A: the table above, a divider dragged up and down, the editor and the grid below, at the page's whole width."""
    top = (f'<div class="panel" style="padding:12px 14px;height:{list_h}px;flex:none;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
           f'{lib_filters(portrait=True)}{lib_table(CLIPS, ON, rows=table_rows, state=state)}</div>')
    ed = (f'<div class="panel" style="padding:16px 18px;flex:1;{COLUMN}">{ed_head(CLIPS[ON])}{wave(wave_w, wave_h, 7, .86)}{transport()}'
          f'<div style="display:grid;grid-template-columns:minmax(0,1fr) auto;gap:14px;align-items:end">{fields(CLIPS[ON][2], CLIPS[ON][3])}{actions(CLIPS[ON][4])}</div>{decided(CLIPS[ON])}</div>')
    grid = f'<div class="panel" style="padding:12px 18px 14px;flex:none;margin-top:12px">{grid_b(grid_cols)}</div>'
    return f'<div style="display:flex;flex-direction:column;flex:1;min-height:0">{top}<div class="hdiv"><i></i></div>{ed}{grid}</div>'


def lib_deck_list(rows, portrait=True, two_rows=False, state=True, char_w=170, cat_w=150):
    """240 B1: the table takes the whole page; a click opens the clip."""
    return (f'<div class="panel" style="padding:12px 14px;flex:1;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
            f'{lib_filters(portrait=portrait and not two_rows, two_rows=two_rows)}{lib_table(CLIPS, ON, rows=rows, state=state, char_w=char_w, cat_w=cat_w)}</div>')


def lib_deck_editor():
    """240 B2: the clip takes the whole page, with the way back to the table and the clips before and after it."""
    bar = (f'<div class="deckbar">{btn("Volver a la lista", "sm", "back")}<span>Clip <b>5</b> de <b>40</b> · Todos · ordenado por Clip</span>'
           f'<span style="margin-left:auto;display:flex;gap:8px">{btn("Anterior", "sm", "up")}{btn("Siguiente", "sm", "down")}</span></div>')
    ed = (f'<div class="panel" style="padding:16px 18px;flex:none;{COLUMN}">{bar}{ed_head(CLIPS[ON])}{wave(860, 200, 7, .86)}{transport()}'
          f'{fields(CLIPS[ON][2], CLIPS[ON][3])}{actions(CLIPS[ON][4])}{decided(CLIPS[ON])}</div>')
    grid = f'<div class="panel" style="padding:12px 18px 14px;flex:none;margin-top:12px">{grid_b(6)}</div>'
    nxt = (f'<div class="panel" style="padding:12px 14px;flex:1;min-height:0;overflow:hidden;margin-top:12px;display:flex;flex-direction:column;gap:8px">'
           f'<div class="small secondary">Los siguientes en la lista · un clic abre el clip</div>{lib_table(CLIPS[ON + 1:], -1, rows=14)}</div>')
    return f'<div style="display:flex;flex-direction:column;flex:1;min-height:0">{ed}{grid}{nxt}</div>'


def lib_condensed():
    """240 C: side by side as now, with the table as two-line rows and the editor at its smallest."""
    left = (f'<div class="panel" style="padding:12px 12px;min-height:0;overflow:hidden;display:flex;flex-direction:column;gap:10px">'
            f'{lib_filters(two_rows=True)}{lib_list(CLIPS, ON, 34)}</div>')
    ed = editor(CLIPS[ON], 420, 92)
    right = (f'<div style="display:flex;flex-direction:column;gap:12px;min-height:0"><div class="panel" style="padding:16px 18px;flex:1;{COLUMN}">{ed}</div>'
             f'<div class="panel" style="padding:12px 18px 14px">{grid_b(3)}</div></div>')
    return f'<div style="display:grid;grid-template-columns:minmax(0,1fr) 16px 470px;flex:1;min-height:0">{left}<div class="vdiv"><i></i></div>{right}</div>'


def lib_page(body, *, compact=True, upto=None):
    return f'<div style="display:flex;flex-direction:column;height:100%">{banner("Biblioteca", compact=compact, upto=upto)}{body}</div>'


def note(text, *, left=None, right=None, top=None, bottom=None, width=None):
    pos = ";".join(f"{k}:{v}px" for k, v in (("left", left), ("right", right), ("top", top), ("bottom", bottom), ("width", width)) if v is not None)
    return f'<div class="note" style="{pos}">{text}</div>'


# ================================================================= the assistant (194–200)
def assistant_body():
    msgs = (f'<div class="as-me">¿Qué le falta a Kael?</div>'
            f'<div>A <b>Kael</b> le faltan clips publicados en <b>4 categorías</b> de «Game communication»: sorry, laugh, cry y effort. '
            f'Tiene 9 dudosos esperando en la Biblioteca.</div>'
            f'<div class="as-card"><div class="ct">{ic("grid", ACCENT)}<b>Kael · publicados por categoría</b></div>'
            f'<div class="as-table"><div><span>follow</span><b>4</b></div><div><span>no</span><b>2</b></div><div><span>intimidate</span><b>2</b></div>'
            f'<div><span>insult</span><b>1</b></div><div><span>thanks</span><b>1</b></div><div><span>yes</span><b>1</b></div></div>'
            f'<div class="row" style="gap:14px"><span class="link">{ic("arrow", ACCENT, 13)}Ver los dudosos de Kael</span><span class="link">{ic("arrow", ACCENT, 13)}Cobertura</span></div></div>')
    head = (f'<div class="as-head">{ic("chat", ACCENT, 18)}<b>Asistente</b><span class="as-ctx">{ic("folder", SECONDARY, 12)}Patrulla Galáctica</span>'
            f'<span style="margin-left:auto" class="ib">{ic("plus", SECONDARY)}</span><span class="ib">{ic("x", SECONDARY)}</span></div>')
    comp = (f'<div class="as-comp"><div class="as-box"><div class="as-text">Pregunta o pídele algo…</div>'
            f'<div class="row"><span class="as-mode">{ic("hand", ACCENT, 13)}Preguntar cada vez {ic("chev", SECONDARY, 12)}</span>'
            f'<span style="margin-left:auto" class="as-send">{ic("send", ON_ACCENT, 15, 2.2)}</span></div></div></div>')
    return head + f'<div class="as-msgs">{msgs}</div>' + comp


# ================================================================= 240 · the Library in a vertical window
def screen_240():
    tip = "Arrastra la línea entre la lista y el editor para dar más sitio a uno u otro."
    body = lib_page(lib_stacked(list_h=1440, table_rows=25))
    page("240-biblioteca-A-apilada", window(body, size=TALL, tip=tip), canvas=TALL)

    body = lib_page(lib_deck_list(rows=40))
    page("240-biblioteca-B1-lista-entera", window(body, size=TALL, tip="Un clic en un clip lo abre en toda la página; «Volver a la lista» vuelve aquí."), canvas=TALL)
    body = lib_page(lib_deck_editor())
    page("240-biblioteca-B2-el-clip-entero", window(body, size=TALL, tip="«Aprobar y siguiente» abre el siguiente clip sin volver a la lista."), canvas=TALL)

    body = lib_page(lib_condensed())
    page("240-biblioteca-C-al-lado-en-dos-lineas", window(body, size=TALL, tip="La lista en dos líneas por clip; el editor a su ancho más pequeño."), canvas=TALL)


# ================================================================= 241 · the navigation and the assistant in a vertical window
def screen_241():
    lib = lib_page(lib_stacked(list_h=1440, table_rows=25))
    # A: Overlay's 64-pixel rail with the names in tooltips; the open assistant goes over the page, as it does today in a narrow window.
    over = f'<aside class="as-panel over" style="width:460px"><div class="as-grip"><i></i></div>{assistant_body()}</aside>'
    page("241-navegacion-A-barra-de-iconos-asistente-encima",
         window(lib, size=TALL, right="", overlay=over, railtip="projects", tip="Ctrl + J abre y cierra el asistente."), canvas=TALL)

    # B: the same rail; in a window taller than wide the assistant opens below the page, at the page's whole width.
    short = lib_page(lib_stacked(list_h=560, table_rows=8, wave_h=90, grid_cols=6))
    bottom = (f'<aside class="as-panel bottom" style="height:880px;flex:none;margin:12px -24px -16px;position:relative"><div class="as-hgrip"><i></i></div>{assistant_body()}</aside>')
    body = f'<div style="display:flex;flex-direction:column;height:100%"><div style="flex:1;min-height:0;display:flex;flex-direction:column">{short}</div>{bottom}</div>'
    page("241-navegacion-B-barra-de-iconos-asistente-abajo", window(body, size=TALL, right="", tip="Arrastra el borde de arriba del asistente para darle más o menos alto."), canvas=TALL)

    # C: a bar on top instead of the sidebar: the sections in a menu, the assistant as a button on the right.
    menu = (f'<div class="menu topmenu">' + "".join(f'<div class="mi{" hover" if k == "projects" else ""}">{ic(i, ACCENT if k == "projects" else TEXT)}{l}</div>' for k, i, l in NAV)
            + f'<div class="sep"></div><div class="mi">{ic("alert")}Incidencias</div></div>')
    top = (f'<div class="topbar">{LOGO}<span class="menubtn">{ic("menu", ACCENT)}Proyectos{ic("chev", SECONDARY, 13)}</span>'
           f'<span class="small secondary">Patrulla Galáctica</span>'
           f'<span style="margin-left:auto" class="btn compact">{ic("alert", SECONDARY)}</span>'
           f'<span class="btn compact accent-outline">{ic("chat", ACCENT)}Asistente</span>{menu}</div>')
    page("241-navegacion-C-barra-arriba", window(lib, size=TALL, side="none", right="", top=top, tip="El menú de arriba lleva a cada sección; el asistente se abre encima, a la derecha."), canvas=TALL)


# ================================================================= 242 · common: the shell's steps by width
def zoomed(html, scale, w, h):
    return f'<div class="zoomwrap" style="width:{w * scale:.0f}px;height:{h * scale:.0f}px"><div style="zoom:{scale}">{html}</div></div>'


def screen_242():
    canvas = (2048, 1480)
    minis = []
    # 1600 × 900: as now.
    a = window(lib_page(lib_side_by_side(table_rows=9), compact=False), size=(1600, 900), side="full", tip="Como ahora.")
    # 1280 × 900: the middle step (156, smaller margins); the editor at 460 still fits beside.
    b = window(lib_page(lib_side_by_side(table_rows=9, editor_w=460), compact=False), size=(1280, 900), side="mid", tip="Barra de 156.")
    # 1080 × 900, wider than tall: the rail, the tabs tighter; the Library as list or clip (B).
    c = window(lib_page(lib_deck_list(rows=8, portrait=True)), size=(1080, 900), tip="Barra de iconos.")
    # 800 × 900: the rail, the header's actions under the title, the last tabs in «Más».
    d = window(f'<div style="display:flex;flex-direction:column;height:100%">{banner("Biblioteca", compact=True, stacked_actions=True, upto=4)}{lib_deck_list(rows=7, two_rows=True, state=False, char_w=130, cat_w=110)}</div>',
               size=(800, 900), tip="")
    s = .6
    minis = [("1600 × 900 · como ahora", "Barra lateral de 180, márgenes de 38 y 32, editor al lado.", zoomed(a, s, 1600, 900)),
             ("1280 × 900", "Barra de 156 y márgenes de 30 y 24 (el paso de Overlay entre 1150 y 1400). El editor cabe al lado a 460.", zoomed(b, s, 1280, 900)),
             ("1080 × 900, más ancha que alta", "Barra de iconos de 64. Pestañas más juntas. La lista y el clip, uno cada vez (como 240 B).", zoomed(c, s, 1080, 900)),
             ("800 × 900", "Los botones del proyecto bajo su nombre; las pestañas que no caben, en «Más»; los filtros en varias filas y la tabla sin la columna Estado.", zoomed(d, s, 800, 900))]
    tile = lambda t, sub, z, w: f'<div style="width:{w}px"><div class="mini-cap">{t}</div><div class="mini-sub">{sub}</div>{z}</div>'
    widths = [1600 * s, 1280 * s, 1080 * s, 800 * s]
    row1 = "".join(tile(*m, w) for m, w in zip(minis[:2], widths[:2]))
    row2 = "".join(tile(*m, w) for m, w in zip(minis[2:], widths[2:]))
    tiles = f'<div style="display:flex;gap:28px">{row1}</div><div style="display:flex;gap:28px">{row2}</div>'
    rules = """
<table class="rules"><tr><th>Ancho de la ventana</th><th>Barra lateral</th><th>Márgenes</th><th>Pestañas del proyecto</th><th>Cabecera del proyecto</th><th>Biblioteca</th><th>Asistente abierto</th><th>Pie</th></tr>
<tr><td><b>1400 o más</b></td><td>180, como ahora</td><td>38 · 32</td><td>como ahora</td><td>como ahora</td><td>editor al lado</td><td>al lado, si la página conserva su mínimo</td><td>consejo y estado</td></tr>
<tr><td><b>1150 a 1400</b></td><td>156</td><td>30 · 24</td><td>como ahora</td><td>como ahora</td><td>editor al lado mientras quepan 480 + 460</td><td>al lado o encima</td><td>consejo y estado</td></tr>
<tr><td><b>menos de 1150</b></td><td>iconos, 64; el nombre en su aviso</td><td>24 · 16</td><td>más juntas; las que no caben, en «Más»</td><td>los botones bajo el nombre si no caben al lado; portada de 64</td><td>más alta que ancha: <b>apilada</b> (240 A) · si no: lista o clip (240 B)</td><td>según 241</td><td>solo el estado</td></tr>
<tr><td><b>mínimo</b></td><td colspan="7">720 × 600, como Overlay (725 × 640). Clipper recuerda el tamaño, la posición y el monitor de la ventana, y abre maximizada si 1600 × 900 no cabe.</td></tr>
</table>"""
    body = (f'<div style="padding:26px 30px;display:flex;flex-direction:column;gap:18px;background:var(--window);width:{canvas[0]}px;height:{canvas[1]}px;box-sizing:border-box">'
            f'<h1 class="page-title" style="font-size:24px;margin:0">242 · Común: los pasos de la ventana según su ancho, en los dos clientes</h1>'
            f'{tiles}{rules}</div>')
    page("242-comun-pasos-por-ancho", body, canvas=canvas)


# ================================================================= 243 · common: the other pages in a vertical window
def mini_window(body, active="projects", h=900):
    return window(body, size=(1080, h), active=active, tip="")


def proj_rows():
    names = [("Patrulla Galáctica", "c-violet", "PG", "3 fuentes · 4 voces · 40 clips · 9 por revisar", "✓ Extracción terminada"),
             ("Faro del Norte", "c-teal", "FN", "12 fuentes · 2 voces · 812 clips · 120 por revisar", "Extrayendo 4 de 12"),
             ("Ruta 66", "c-orange", "R6", "1 fuente · 1 voz · 0 clips", "Voces por confirmar"),
             ("Taller de Inés", "c-blue", "TI", "Vacío", "")]
    out = ""
    for n, cls, ini, line, st in names:
        out += (f'<div class="panel" style="display:flex;gap:14px;align-items:center;padding:12px 14px;margin-bottom:8px">'
                f'<div class="cover {cls}" style="width:48px;height:48px;font-size:17px;padding:4px 5px">{ini}</div>'
                f'<div class="grow"><div style="font-weight:600;font-size:15px">{n}</div><div class="small secondary">{line}</div></div>'
                f'{pill(st, "info") if st else ""}</div>')
    return out


def head(t, sub):
    return f'<div class="eyebrow accent">{sub}</div><h1 class="page-title" style="font-size:30px">{t}</h1>'


def sheet(name, title, intro, pages, *, h=900, s=.45, canvas=(2048, 1130), cols=4):
    tiles = "".join(f'<div><div class="mini-cap">{t}</div><div class="mini-sub" style="width:{1080 * s:.0f}px;min-height:36px">{sub}</div>{zoomed(html, s, (rest or [1080])[0], h)}</div>'
                    for t, sub, html, *rest in pages)
    body = (f'<div style="padding:24px 30px;display:flex;flex-direction:column;gap:14px;background:var(--window);width:{canvas[0]}px;height:{canvas[1]}px;box-sizing:border-box">'
            f'<h1 class="page-title" style="font-size:24px;margin:0">{title}</h1><div class="mini-sub" style="font-size:13.5px">{intro}</div>'
            f'<div style="display:grid;grid-template-columns:repeat({cols}, auto);gap:18px 22px;justify-content:start">{tiles}</div></div>')
    page(name, body, canvas=canvas)


def rows_panel(title, rows, action=""):
    out = "".join(f'<div class="spread" style="padding:9px 0;border-top:1px solid #26262b"><div style="min-width:0"><div style="font-weight:600">{a}</div>'
                  f'<div class="small secondary">{b}</div></div>{c}</div>' for a, b, c in rows)
    return f'<div class="panel" style="padding:12px 16px"><div class="spread" style="margin-bottom:6px"><b>{title}</b>{action}</div>{out}</div>'


def screen_243():
    pages = []
    cats = (head("Categorías y plantillas", "GESTIÓN GLOBAL") +
            rows_panel("Plantillas", [("Game communication", "De serie · 18 categorías · 2 proyectos", pill("En uso", "info")),
                                      ("Squire Boy", "De serie · 29 categorías · 1 proyecto", ""), ("Patrulla", "12 categorías", "")], btn("Nueva plantilla", "sm primary", "plus", ON_ACCENT)) +
            f'<div class="panel" style="margin-top:12px"><h2 class="section-title">Game communication · yes</h2><div class="row" style="gap:6px;flex-wrap:wrap;margin-top:10px">'
            + "".join(f'<span class="catchip">{c}</span>' for c in CATS) + '</div><div class="label" style="margin-top:14px">Nombre</div><div class="field">yes</div>'
            '<div class="label" style="margin-top:10px">Ejemplos</div><div class="field">Sí, capitana.</div><div class="label" style="margin-top:10px">No incluye</div><div class="field">Sí, claro… (con ironía)</div></div>')
    pages.append(("Categorías", "Las plantillas encima, en una lista corta; el editor de la categoría debajo, en una columna.", mini_window(cats, "categories")))
    projs = head("Proyectos", "TU BIBLIOTECA") + f'<div style="margin-top:16px">{proj_rows()}</div>'
    pages.append(("Proyectos", "La tabla pasa a filas: el nombre y, debajo, sus fuentes, voces, clips y estado.", mini_window(projs)))
    models = (head("Modelos", "GESTIÓN GLOBAL") +
              f'<div class="panel" style="margin-top:14px"><div class="kv2"><span>Modelo activo</span><span>Qwen4 35B A3B · UD-IQ2_M</span><span>Tarjeta gráfica</span><span>NVIDIA GeForce RTX 5090 · 32 GB</span>'
              f'<span>Memoria extra</span><span>2 GB</span></div></div><div style="display:grid;grid-template-columns:repeat(3,1fr);gap:10px;margin-top:10px">'
              + "".join(f'<div class="panel" style="padding:12px 14px"><b>{n}</b><div class="small secondary">{d}</div></div>' for n, d in
                        [("Qwen4 35B A3B", "Recomendado · activo"), ("Qwen 3.5 4B", "Opcional"), ("Importar un modelo", ".gguf de tu PC")])
              + '</div><div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-top:10px">'
              + "".join(f'<div class="panel" style="padding:10px 14px"><b>{n}</b><div class="small secondary">{d}</div></div>' for n, d in
                        [("Transcripción", "Instalado"), ("Voces", "Instalado"), ("Sonidos especiales", "Instalado"), ("Limpieza de ruido", "Instalado")]) + '</div>')
    pages.append(("Modelos", "La franja del modelo activo en líneas; las tarjetas, las que quepan; los componentes de dos en dos.", mini_window(models, "models")))
    prof = (head("Perfiles de exportación", "GESTIÓN GLOBAL") +
            rows_panel("4 perfiles", [("CrossVoice Overlay", "De serie · .cvo · Opus como Overlay", ""), ("WAV 48 kHz", "De serie · Carpeta de audio · WAV · Sin pérdida", ""),
                                      ("FLAC", "De serie · Carpeta de audio · FLAC", ""), ("Opus / OGG", "De serie · Carpeta de audio · Opus", "")], btn("Nuevo perfil", "sm primary", "plus", ON_ACCENT)))
    pages.append(("Perfiles de exportación", "La tabla pasa a filas: el nombre y, debajo, el formato y el destino.", mini_window(prof, "exports")))
    rows = [("Idioma", "El de la interfaz y la traducción de los clips.", "Español"), ("Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz.", "Activada"),
            ("Igualar el volumen de los clips", "Todos los clips suenan igual de fuertes.", "Activado"), ("Exigencia al reconocer una voz", "Punto de partida de cada voz nueva.", "Normal"),
            ("Duración máxima de un clip", "Ningún clip la supera.", "10 s")]
    sets = head("Ajustes", "GESTIÓN GLOBAL") + "".join(
        f'<div class="panel" style="margin-top:10px;padding:12px 14px"><b>{t}</b><div class="small secondary" style="margin:2px 0 8px">{d}</div><div class="field select">{v}</div></div>' for t, d, v in rows)
    pages.append(("Ajustes", "Deja de tener 980 fijos; el control de cada ajuste, debajo de su texto.", mini_window(sets, "settings")))
    iss = (head("Incidencias", "LO QUE HA FALLADO") + f'<div class="row" style="margin:10px 0">{btn("Informar en GitHub", "sm primary", None)}{btn("Copiar el diagnóstico", "sm")}</div>' +
           rows_panel("Últimos 7 días", [("Fuente extraída: T1E02.mkv", "Hoy, 21:04 · Extracción", '<span class="link">Ver</span>'),
                                         ("No se pudo preparar T1E03.mkv", "Ayer, 18:20 · Fuentes", '<span class="link">Ver</span>'),
                                         ("El modelo tardó en cargar", "Ayer, 17:55 · Modelos", '<span class="link">Ver</span>')]))
    pages.append(("Incidencias", "Cabe ya (860 en la web); en el Desktop es su propia ventana, de 560 como mínimo.", mini_window(iss, "")))
    fs = (f'<div style="max-width:1000px">{head("Te damos la bienvenida", "PRIMER ARRANQUE · 1 DE 3")}'
          f'<div class="panel" style="margin-top:12px"><b>Idioma</b><div class="small secondary">El de la interfaz y la traducción de los clips.</div><div class="field select" style="margin-top:8px">Español</div></div>'
          f'<div class="panel" style="margin-top:12px"><b>Carpeta de la biblioteca</b><div class="small secondary">Donde se guardan tus proyectos.</div>'
          f'<div class="row" style="margin-top:8px"><div class="field" style="flex:1">C:\\Usuarios\\Tú\\Documentos\\CrossVoice Clipper</div>{btn("Cambiar")}</div></div>'
          f'<div class="row" style="margin-top:14px;justify-content:flex-end">{btn("Siguiente", "primary", "arrow", ON_ACCENT)}</div></div>')
    pages.append(("Primer arranque · idioma y carpeta", "El bloque de 1000 se ajusta al ancho; sus dos columnas, una encima de otra.", window(fs, size=(1080, 900), side="rail", active="", right="", tip="")))
    fm = (f'{head("Los modelos", "PRIMER ARRANQUE · 2 DE 3")}' + rows_panel("Se descargan ahora", [
        ("Transcripción · Whisper large-v3", "3,1 GB", f'<span class="small" style="color:{ACCENT}">42 %</span>'), ("Voces · ECAPA", "80 MB", '<span class="small state-ok">✓ Listo</span>'),
        ("Clasificación · Qwen4 35B A3B", "11,8 GB · recomendado", '<span class="small secondary">En espera</span>'), ("Limpieza de ruido · MossFormer2", "220 MB", '<span class="small secondary">En espera</span>')]))
    pages.append(("Primer arranque · modelos", "La tabla pasa a filas: el modelo y su tamaño; el estado a la derecha.", window(fm, size=(1080, 900), side="rail", active="", right="", tip="")))
    sheet("243-comun-paginas-globales-y-primer-arranque", "243 · Común: las páginas globales y el primer arranque en una ventana de 1080",
          "La regla de todas: lo que hoy va al lado pasa debajo cuando no cabe; las tablas dejan sus columnas secundarias en una segunda línea; nada se corta, la página baja con la rueda.", pages)


# ================================================================= 246 · common: the other project tabs
def screen_246():
    pages = []
    resumen = (banner("Resumen", compact=True) + f'<div class="panel" style="text-align:center;padding:28px"><div style="font-size:22px;font-weight:600">3 fuentes</div>'
               f'<div class="secondary" style="margin:8px 0 14px">Ya están preparadas: di quién habla en «Voces».</div><div class="row" style="justify-content:center">{btn("Ver las fuentes", "accent-outline", "arrow")}{btn("Ir a Voces", "accent-outline", "voice")}</div></div>'
               f'<div class="panel" style="margin-top:12px"><b>Detalles</b><div class="kv2" style="margin-top:8px"><span>Carpeta</span><span>Biblioteca\\Patrulla Galáctica</span><span>Creado</span><span>2 dic</span><span>Abierto</span><span>Hoy</span><span>Espacio</span><span>0,9 GB</span></div></div>')
    pages.append(("Resumen", "El bloque central a todo el ancho; «Detalles» (380 al lado) pasa debajo.", mini_window(resumen, h=1100)))
    fuentes = (banner("Fuentes", compact=True) + rows_panel("3 fuentes", [("T1E01.mkv", "42 min · Inglés · Preparado", ""), ("T1E02.mkv", "44 min · Inglés · Preparado", ""), ("T1E04.mkv", "43 min · Inglés · Preparando 38 %", "")], btn("Añadir fuente", "sm primary", "plus", ON_ACCENT))
               + f'<div class="panel" style="margin-top:12px"><div class="spread"><b>T1E01.mkv</b><span class="small secondary">{ic("x", SECONDARY)}</span></div>{wave(860, 80, 3, .8, total=2.4)}'
               f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-top:10px"><div><div class="label">Desde</div><div class="field">00:00</div></div><div><div class="label">Hasta</div><div class="field">42:10</div></div></div>'
               f'<div class="label" style="margin-top:10px">Idioma</div><div class="field select">Inglés (detectado)</div></div>')
    pages.append(("Fuentes con un archivo abierto", "El detalle del archivo (hoy 780 encima de la tabla) pasa debajo de ella, a todo el ancho.", mini_window(fuentes, h=1100)))
    antes = (banner("Extracción", compact=True) + rows_panel("Las fuentes", [("T1E01.mkv", "Preparado · 42 min", ""), ("T1E02.mkv", "Preparado · 44 min", ""), ("T1E04.mkv", "Preparado · 43 min", "")])
             + f'<div class="panel" style="margin-top:12px"><b>Antes de empezar</b><div class="small secondary" style="margin:6px 0 10px">4 personajes se reconocen · unos 18 minutos con esta tarjeta</div>'
             f'<div class="row">{btn("Extraer", "primary", "play", ON_ACCENT)}</div></div>')
    pages.append(("Extracción, antes de empezar", "«Antes de empezar» (520 al lado) pasa debajo de las fuentes.", mini_window(antes, h=1100)))
    tiles = "".join(f'<div class="panel" style="padding:10px 14px"><div class="small secondary">{t}</div><b style="font-size:22px">{v}</b></div>' for t, v in
                    [("Fuentes extraídas", "2 de 3"), ("Clips publicados", "31"), ("Por revisar", "9"), ("Tiempo restante", "6 min")])
    stages = '<div class="small secondary" style="margin-top:4px">✓ Preparar · ✓ Clasificar · ● Limpiar ruido · ○ Publicar</div>'
    running = (banner("Extracción", compact=True) + f'<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:10px">{tiles}</div>'
               + "".join(f'<div class="panel" style="margin-top:10px;padding:10px 14px"><div class="spread"><b>{n}</b><span class="small secondary">{st}</span></div>{stages}</div>'
                         for n, st in [("T1E01.mkv", "14 publicados · 5 dudosos"), ("T1E02.mkv", "17 publicados · 4 dudosos")])
               + f'<div class="panel" style="margin-top:10px;padding:10px 14px"><div class="spread"><b>T1E04.mkv</b><span class="small secondary">Clasificando 62 %</span></div>{stages}'
               f'<div class="mono" style="margin-top:8px;padding:8px;background:#0b0b0d;border-radius:6px;color:{SECONDARY}">«Hold the line!» → hold (seguro)<br>«Is that the best…» → insult (seguro)</div></div>')
    pages.append(("Extracción en marcha", "Cada archivo en dos líneas: su nombre y su estado; debajo, las cuatro etapas sin «…»; la consola del modelo a todo el ancho.", mini_window(running, h=1100)))
    chars = ["Capitana Vega", "Kael", "Bix", "Doc Ruiz"]
    cov_cats = ["yes", "no", "help", "insult", "intimidate", "sorry", "laugh", "thanks", "friendly", "retreat", "hold", "hello"]
    head_row = '<tr><th style="position:sticky;left:0;background:var(--surface)">Personaje</th>' + "".join(f'<th>{c}</th>' for c in cov_cats) + '</tr>'
    body_rows = "".join(f'<tr><td style="position:sticky;left:0;background:var(--surface);white-space:nowrap">{c}</td>' + "".join(
        f'<td style="text-align:center">{(i * 7 + j * 3) % 9 or "—"}</td>' for j in range(len(cov_cats))) + '</tr>' for i, c in enumerate(chars))
    cobertura = (banner("Biblioteca", compact=True) + f'<div class="panel" style="padding:12px 14px"><div class="row" style="gap:10px;margin-bottom:10px"><div class="seg"><span>Clips</span><span class="on">Cobertura</span></div></div>'
                 f'<div style="overflow:hidden;border:1px solid var(--border);border-radius:7px"><table class="compact" style="width:1300px">{head_row}{body_rows}</table></div>'
                 f'<div class="small secondary" style="margin-top:6px">La tabla se desplaza de lado dentro de su panel, con la columna de personajes fija.</div></div>'
                 f'<div class="panel" style="margin-top:12px"><b>Kael · intimidate · 2 clips</b>{lib_list(CLIPS[9:11], -1, 2)}</div>')
    pages.append(("Biblioteca, «Cobertura»", "La tabla de personajes y categorías se desplaza de lado en su panel; los clips de la celda, debajo.", mini_window(cobertura, h=1100)))
    comp = (banner("Compositor", compact=True) + f'<div class="panel"><b>Pídele una frase</b><div style="display:grid;grid-template-columns:1fr;gap:8px;margin-top:8px">'
            f'<div class="field select">Kael</div><div class="field placeholder">Una broma sobre el crío que no deja de tocar los mandos…</div><div class="row">{btn("Componer", "primary sm", None)}</div></div></div>'
            f'<div class="panel" style="margin-top:12px"><b>Propuestas</b><div class="small secondary">«Si vuelves a tocar eso, te bajo de la nave.»</div></div>'
            f'<div class="panel" style="margin-top:12px"><b>Inventario de Kael</b><div class="small secondary">Las frases enteras y los tramos con los que se puede componer (hoy 470 al lado), debajo.</div></div>')
    pages.append(("Compositor", "La petición en una columna; las propuestas y, debajo, el inventario.", mini_window(comp, h=1100)))
    meter = (banner("Voces", compact=True) + f'<div class="panel"><div class="spread"><b style="font-size:18px">Capitana Vega</b>{pill("✓ Se reconoce", "ok")}</div>'
             f'<div class="small secondary" style="margin:6px 0 10px">24 referencias · respuestas 91 % estables</div><div style="height:10px;border-radius:5px;background:linear-gradient(90deg,#2f5e45,#69DA9B 70%,#2a2a2f 70%)"></div></div>'
             f'<div class="panel" style="margin-top:12px"><b>Exigencia</b><div class="small secondary">Automática · Normal</div><div class="slider-like" style="height:6px;border-radius:3px;background:var(--raised);margin-top:10px"></div></div>')
    pages.append(("Voces, un personaje", "Su medidor a todo el ancho; la columna de 300 (exigencia) pasa debajo.", mini_window(meter, h=1100)))
    ajp = (banner("Ajustes del proyecto", compact=True) + f'<div class="panel"><b>Plantilla</b><div class="spread" style="margin-top:8px"><span>Game communication</span>{btn("Cambiar plantilla", "sm")}</div></div>'
           f'<div class="panel" style="margin-top:12px"><b>Categorías · 18 de 18 activas</b><div class="row" style="gap:6px;flex-wrap:wrap;margin-top:10px">' + "".join(f'<span class="catchip">{c}</span>' for c in CATS) + '</div></div>'
           f'<div class="panel" style="margin-top:12px"><b>Reducción de ruido de fondo</b><div class="field select" style="margin-top:8px">Como en Ajustes (activada)</div></div>')
    pages.append(("Ajustes del proyecto", "Ya es una columna (1180 como mucho): cabe como está.", mini_window(ajp, h=1100)))
    sheet("246-comun-las-demas-pestanas", "246 · Común: las demás pestañas del proyecto en una ventana de 1080",
          "Lo que va al lado pasa debajo, o donde lo coloques si eliges 244 B o C; la Biblioteca es 240, Voces 244 y Exportación 245.", pages, h=1100, s=.42, canvas=(2048, 1240))


# ================================================================= 247 · common: dialogs and the assistant's parts
def dialog(title, inner, width):
    return (f'<div style="position:absolute;inset:0;background:rgba(0,0,0,.55);display:flex;align-items:flex-start;justify-content:center;padding-top:60px;z-index:20">'
            f'<div class="panel" style="width:{width}px;max-width:calc(100% - 32px);box-sizing:border-box;padding:18px 20px;box-shadow:0 30px 80px rgba(0,0,0,.6)">'
            f'<div class="spread" style="margin-bottom:12px"><b style="font-size:18px">{title}</b>{ic("x", SECONDARY)}</div>{inner}</div></div>')


def screen_247():
    pages = []
    lic_rows = "".join(f'<div class="spread" style="padding:6px 0;border-top:1px solid #26262b"><span>{n}</span><span class="small secondary">{l}</span></div>' for n, l in
                       [("FFmpeg", "LGPL 2.1"), ("faster-whisper", "MIT"), ("llama.cpp", "MIT"), ("Noto Sans", "OFL 1.1")])
    lic = dialog("Licencias", f'<b>Programas</b>{lic_rows}<b style="display:block;margin-top:14px">Modelos</b>{lic_rows}', 1100)
    pages.append(("Licencias", "Hoy 1100 (Desktop, sin cambiar de tamaño) y 1180 (web): no caben en 1080. Al ancho de la ventana, sus dos listas una encima de otra.",
                  window(lib_page(lib_stacked(list_h=500, table_rows=6)) + lic, size=(1080, 900), tip="")))
    places = "".join(f'<span class="pill">{p}</span>' for p in ["Documentos", "Escritorio", "Descargas", "Este equipo"])
    fb = dialog("Elegir una carpeta", f'<div class="row" style="gap:6px;flex-wrap:wrap;margin-bottom:10px">{places}</div><div class="field" style="margin-bottom:8px">C:\\Usuarios\\Tú\\Vídeos</div>'
                + "".join(f'<div class="spread" style="padding:7px 0;border-top:1px solid #26262b"><span>{ic("folder", ACCENT, 14)} {n}</span><span class="small secondary">{d}</span></div>' for n, d in
                          [("Patrulla", "12 elementos"), ("Series", "4 elementos"), ("Capturas", "38 elementos")]) + f'<div class="row" style="justify-content:flex-end;margin-top:12px">{btn("Elegir esta carpeta", "primary sm", None)}</div>', 1000)
    pages.append(("Elegir una carpeta (web)", "Hoy 1000; sus lugares (210 al lado) pasan arriba, en una fila que se parte.",
                  window(lib_page(lib_deck_list(rows=6, two_rows=True, state=False, char_w=130, cat_w=110)) + fb, size=(800, 900), tip=""), 800))
    choices = "".join(f'<div class="panel raised" style="padding:10px 12px;margin-bottom:8px"><b>{t}</b><div class="small secondary">{d}</div></div>' for t, d in
                      [("Archivos", "Vídeos o audios de tu PC"), ("Una carpeta", "Y lo que se añada después"), ("Un enlace", "YouTube o Twitch")])
    add = dialog("Añadir fuente", choices, 780)
    pages.append(("Añadir fuente", "Hoy 780 con tres opciones al lado; en una ventana estrecha, una debajo de otra. Ningún diálogo es más ancho que la ventana.",
                  window(lib_page(lib_deck_list(rows=6, two_rows=True, state=False, char_w=130, cat_w=110)) + add, size=(720, 900), tip=""), 720))
    draft = (f'<div class="as-card"><div class="ct">{ic("tag", ACCENT)}<b>Borrador · Patrulla</b></div>'
             + "".join(f'<div class="spread" style="padding:5px 0;border-top:1px solid #2c2c31"><span><span class="catchip">{c}</span></span><span class="small secondary">{d}</span></div>' for c, d in
                       [("hold", "Pedir que se aguante una posición"), ("follow", "Pedir que te sigan"), ("retreat", "Pedir la retirada")])
             + f'<div class="row">{btn("Crear plantilla", "sm primary", "check", ON_ACCENT)}</div></div>')
    panel = (f'<div class="as-head">{ic("chat", ACCENT, 18)}<b>Asistente</b><span style="margin-left:auto" class="ib">{ic("x", SECONDARY)}</span></div>'
             f'<div class="as-msgs"><div class="as-me">Hazme una plantilla con esta lista</div>{draft}</div>')
    over = f'<aside class="as-panel over" style="width:460px">{panel}</aside>'
    pages.append(("El asistente: un borrador de plantilla", "Ya se adapta: por debajo de 520 (560 en la web) la definición pasa bajo el nombre. Igual encima de la página o abajo (241).",
                  window(lib_page(lib_stacked(list_h=500, table_rows=6)), size=(1080, 900), right="", overlay=over, tip="")))
    sheet("247-comun-dialogos-y-asistente", "247 · Común: los diálogos y las partes del asistente",
          "Un diálogo nunca es más ancho que su ventana (la web) ni que su monitor (el Desktop) menos un margen; lo que va al lado dentro de él pasa debajo, y su cuerpo baja con la rueda.",
          pages, h=900, s=.45, canvas=(2048, 640))


# ================================================================= 244 · Voces in a vertical window
VOICES = [("CV", "Capitana Vega", "24 referencias · exigencia automática", "ok", "✓ Se reconoce · respuestas 91 % estables"),
          ("KA", "Kael", "18 referencias · exigencia automática", "ok", "✓ Se reconoce · respuestas 88 % estables"),
          ("BX", "Bix", "6 referencias · exigencia automática", "ok", "✓ Se reconoce · aprendiendo"),
          ("DR", "Doc Ruiz", "2 referencias · le falta 1", "warn", "● Faltan muestras")]
MOMENT = [("«¿Quién ha tocado mis herramientas?»", "14:00,6", False), ("«Ya os dije que el motor no aguanta.»", "14:04,2", False),
          ("«Funciona.»", "14:06,1", False), ("«¡Llamad a la capitana!»", "14:06,4", True), ("«Tranquilo, está bien.»", "14:07,8", False),
          ("«No es real.»", "14:08,4", False), ("«Nada es real.»", "14:09,8", False)]


def voices_panel(*, grid=True, grab=False, ghost=False):
    head = (f'<div class="spread" style="margin-bottom:6px"><div class="row" style="gap:8px">{"<span class=grab>" + ic("grip", MUTED, 18, 2.4) + "</span>" if grab else ""}<h3>Voces</h3></div>'
            f'{btn("Añadir personaje", "compact", "plus")}</div>')
    chars = "".join(f'<div class="entry"><span class="av solid">{av}</span><div><b style="font-weight:600">{n}</b><div class="small secondary">{sub}</div>'
                    f'<div class="small {"state-ok" if st == "ok" else "state-warn"}">{t}</div></div></div>' for av, n, sub, st, t in VOICES)
    pool = (f'<div class="entry on"><span class="av" style="border-color:{ACCENT}">{ic("wave", ACCENT, 14)}</span><div><b style="font-weight:600">Muestras por asignar</b>'
            f'<div class="small secondary">266 de 290 · de 85 archivos preparados</div></div></div>')
    cols = "repeat(4, minmax(0, 1fr))" if grid else "1fr"
    body = (f'<div class="small muted" style="margin:4px 0 2px;font-weight:600">PERSONAJES</div><div style="display:grid;grid-template-columns:{cols};gap:4px">{chars}</div>'
            f'<div class="small muted" style="margin:8px 0 2px;font-weight:600">POR CONFIRMAR</div><div style="display:grid;grid-template-columns:{cols};gap:4px">{pool}</div>')
    return f'<div class="panel{" ghost" if ghost else ""}" style="padding:14px;flex:none">{head}{body}</div>'


def answers(on):
    names = ["Capitana Vega", "Kael", "Bix", "Doc Ruiz"]
    if on:
        items = "".join(f'<span class="ans"><span class="k">{i + 1}</span>{n}</span>' for i, n in enumerate(names))
        items += ('<span class="ans"><span class="k">5</span>+ Otro personaje</span><span class="ans"><span class="k">6</span>No está en la lista</span>'
                  '<span class="ans"><span class="k">7</span>Varias voces o no se entiende</span>')
        return f'<div class="row" style="gap:6px;flex-wrap:wrap">{items}</div>'
    items = "".join(f'<span class="ans">{n}</span>' for n in names[:2]) + '<span class="ans">+ Otro personaje</span><span class="ans">No está en la lista</span><span class="ans">Varias voces o no se entiende</span>'
    return f'<div class="row" style="gap:6px;flex-wrap:wrap"><span class="small secondary" style="margin-right:4px">¿Quién habla?</span>{items}</div>'


def phrase_card(text, at, on):
    extra = (f'<div class="row" style="gap:10px;margin-top:2px">{btn("Confirmar y siguiente", "sm primary", "check", ON_ACCENT)}'
             f'<span class="small muted">Contesta para confirmarla, o sáltala.</span></div>') if on else ""
    tag = f'<span class="small" style="color:{ACCENT};margin-left:auto">la muestra · {at}</span>' if on else f'<span class="small secondary" style="margin-left:auto">{at}</span>'
    return (f'<div class="pcard{" on" if on else ""}"><div class="row" style="gap:10px">{play(28)}<b style="font-weight:600;font-size:{16 if on else 14}px">{text}</b>{tag}</div>'
            f'{answers(on)}{extra}</div>')


def samples_panel(*, grab=False):
    head = (f'<div class="spread"><div class="row" style="gap:8px">{"<span class=grab>" + ic("grip", MUTED, 18, 2.4) + "</span>" if grab else ""}<h2 style="font-size:22px">Muestras por asignar</h2></div>'
            f'{pill("266 de 290 asignadas", "info")}</div>'
            f'<div class="small secondary">Frases variadas de las fuentes preparadas. Escucha cada una y di quién habla: solo lo que confirmas se usa como referencia.</div>'
            f'<div class="spread small secondary"><span>Muestras por asignar · 1 de 24</span><span class="row" style="gap:8px">{btn("Saltar", "sm")}{btn("Anterior", "sm", "back")}</span></div>'
            f'<div style="height:4px;border-radius:2px;background:var(--raised)"><div style="width:5%;height:100%;background:{ACCENT};border-radius:2px"></div></div>')
    video = (f'<div style="display:flex;flex-direction:column;gap:8px;width:360px;flex:none"><div style="width:360px;aspect-ratio:16/9;border-radius:8px;'
             f'background:linear-gradient(135deg,#1b2433,#0d1117 55%,#3a2a14);border:1px solid var(--border);display:flex;align-items:flex-end;padding:10px;box-sizing:border-box">'
             f'<span style="font-size:13px">«¡Llamad a la capitana!»</span></div>'
             f'<div class="row" style="gap:8px;flex-wrap:wrap">{btn("Reproducir", "sm primary", "play", ON_ACCENT)}{btn("Repetir la muestra", "sm", "undo")}{btn("Abrir en mi reproductor", "sm")}</div>'
             f'<div class="small secondary">Patrulla.S02E06.mkv · 14:06</div></div>')
    cards = "".join(phrase_card(t, a, on) for t, a, on in MOMENT)
    moment = (f'<div class="spread" style="margin-top:4px"><b style="font-size:15px">Este momento · 14:00–14:10</b><span class="small secondary">frases, en orden</span></div>'
              f'<div class="row" style="gap:16px;align-items:flex-start">{video}<div style="flex:1;min-width:0;display:flex;flex-direction:column;gap:8px">{cards}</div></div>')
    return f'<div class="panel" style="padding:16px 18px;display:flex;flex-direction:column;gap:10px;flex:1;min-height:0;overflow:hidden">{head}{moment}</div>'


def voices_page(*, inside="", grab=False, ghost=False, drop=""):
    top = voices_panel(grab=grab, ghost=ghost)
    return (f'<div style="display:flex;flex-direction:column;height:100%;position:relative">{banner("Voces", compact=True)}{inside}'
            f'<div style="display:flex;flex-direction:column;flex:1;min-height:0">{top}{drop or chr(60) + "div class=hdiv><i></i></div>"}{samples_panel(grab=grab)}</div></div>')


def screen_244():
    page("244-voces-A-sola-segun-la-ventana",
         window(voices_page(), size=TALL, tip="Más alta que ancha: Voces arriba, las muestras debajo."),
         canvas=TALL)
    menu = (f'<div class="menu" style="position:absolute;right:0;top:34px;width:300px;z-index:9"><div class="label" style="padding:6px 10px 2px">COLOCACIÓN DE ESTA PÁGINA</div>'
            f'<div class="mi">{ic("check", "transparent", 14)}Según la ventana</div><div class="mi">{ic("check", "transparent", 14)}Una al lado de otra</div>'
            f'<div class="mi hover">{ic("check", ACCENT, 14, 2.4)}Una encima de otra</div><div class="sep"></div>'
            f'<div class="mi">{ic("check", ACCENT, 14, 2.4)}Voces primero</div><div class="mi">{ic("check", "transparent", 14)}Muestras primero</div></div>')
    bar = (f'<div class="row" style="justify-content:flex-end;margin:-4px 0 8px;position:relative;z-index:8"><span class="btn compact accent-outline">{ic("grid", ACCENT)}Colocación: una encima de otra{ic("chev", SECONDARY, 13)}</span>{menu}</div>')
    page("244-voces-B-la-eliges-tu",
         window(voices_page(inside=bar), size=TALL, tip="Cada página recuerda la colocación que eliges."),
         canvas=TALL)
    drop = '<div style="padding:8px 0"><div class="dropline"></div></div>'
    page("244-voces-C-arrastrando-el-panel",
         window(voices_page(grab=True, ghost=True, drop=drop) + note("Arrastra un panel por su asa: la línea azul dice dónde queda (encima, debajo o al lado del otro).", right=24, top=360, width=360),
                size=TALL, tip="Arrastra un panel por su asa para cambiarlo de sitio."),
         canvas=TALL)


# ================================================================= 245 · Exportación in a vertical window
EXPORT_CATS = [("yes", 45), ("no", 43), ("help", 24), ("insult", 546), ("intimidate", 28), ("sorry", 63), ("laugh", 0), ("thanks", 39), ("friendly", 173),
               ("retreat", 27), ("hold", 45), ("hello", 69), ("follow", 56), ("battle", 13), ("respect", 65), ("cry", 0), ("scream", 0), ("effort", 0),
               ("Incoming", 0), ("Wave", 44), ("Run", 48)]
PROFILES = [("CrossVoice Overlay", ".cvo · un personaje · Opus como Overlay", True), ("WAV 48 kHz", "Carpeta de audio · WAV · Sin pérdida · 48 kHz", False),
            ("FLAC", "Carpeta de audio · FLAC · Sin pérdida · 48 kHz", False), ("Opus / OGG", "Carpeta de audio · Opus · Parámetros de Overlay · 48 kHz", False)]


def ex_profiles(cols=2):
    cards = "".join(f'<div class="panel raised" style="padding:9px 12px;{"border-color:var(--accent);background:var(--selected-soft)" if on else ""}">'
                    f'<div class="row" style="gap:10px"><span class="rad{" on" if on else ""}"></span><div><div style="font-weight:600">{n}</div>'
                    f'<div class="small secondary">{d}</div></div></div></div>' for n, d, on in PROFILES)
    return f'<div><div class="small secondary" style="margin-bottom:8px">Perfil de exportación</div><div style="display:grid;grid-template-columns:repeat({cols}, minmax(0,1fr));gap:8px">{cards}</div></div>'


def ex_fields(side=True):
    char = '<div><div class="small secondary" style="margin-bottom:6px">Personaje</div><div class="field select">Kael · 1.370 publicados</div></div>'
    dest = (f'<div><div class="small secondary" style="margin-bottom:6px">Destino</div><div class="row" style="gap:8px"><div class="field" style="flex:1;min-width:0;white-space:nowrap;overflow:hidden">'
            f'{ic("folder", SECONDARY, 14)}&nbsp;<span style="overflow:hidden;text-overflow:ellipsis">Exportaciones\\Patrulla Galáctica\\CrossVoice Overlay</span></div>{btn("Cambiar")}</div>'
            f'<div class="small muted" style="margin-top:6px">La carpeta de exportación se elige en Ajustes y sirve para todos los proyectos.</div></div>')
    return f'<div style="display:grid;grid-template-columns:{"minmax(0,1fr) minmax(0,1.4fr)" if side else "minmax(0,1fr)"};gap:14px">{char}{dest}</div>'


def ex_summary():
    return (f'<div class="panel raised" style="padding:12px 14px"><div class="small secondary">Se generará</div>'
            f'<div style="font-weight:600;font-size:17px;margin-top:4px">Kael.cvo · 1 página · 21 voicelines · 1.370 variantes</div>'
            f'<div class="small secondary" style="margin-top:4px">Opus como Overlay · estilo Classic · sin atajos</div>'
            f'<div class="label" style="margin:10px 0 4px">SE QUEDA FUERA O VACÍO</div><div class="small secondary">ⓘ 5 voicelines vacías (laugh, cry, scream, effort, Incoming…) para llenar en Overlay</div>'
            f'<div class="small secondary">ⓘ 1.804 clips dudosos se quedan fuera: solo se exportan los publicados</div></div>')


def ex_actions():
    return f'<div class="row">{btn("Exportar Kael.cvo", "primary", "export", ON_ACCENT)}{btn("Abrir la carpeta", "", "folder")}</div>'


def ex_preview(width=None):
    cells = "".join(f'<div class="vline{"" if n else " vempty"}"><span>{c}</span><span class="n">{n or "—"}</span></div>' for c, n in EXPORT_CATS)
    w = f"width:{width}px;" if width else ""
    return (f'<div style="{w}"><div class="small secondary" style="margin-bottom:6px">Lo que se generará</div><div class="ovpage"><div class="ph"><b>Kael</b><span>Página 1 de 1 · Classic</span></div>'
            f'<div class="vgrid three">{cells}</div></div><div class="small secondary" style="margin-top:8px">Cada categoría es una voiceline y sus clips, sus variantes; '
            f'una voiceline vacía se puede llenar en Overlay. Overlay decide cómo suenan.</div></div>')


def export_page(order):
    blocks = {"profiles": ex_profiles(), "fields": ex_fields(), "summary": ex_summary(), "actions": ex_actions(), "preview": ex_preview()}
    inner = "".join(f'<div>{blocks[k]}</div>' for k in order)
    return (f'<div style="display:flex;flex-direction:column;height:100%">{banner("Exportación", compact=True)}'
            f'<div class="panel" style="padding:16px 18px;display:flex;flex-direction:column;gap:18px;flex:none">{inner}</div><div style="flex:1"></div></div>')


def screen_245():
    page("245-exportacion-A-en-orden-el-boton-al-final",
         window(export_page(["profiles", "fields", "summary", "preview", "actions"]), size=TALL,
                tip="De arriba abajo, en el orden en que se elige."), canvas=TALL)
    page("245-exportacion-B-el-boton-tras-el-resumen",
         window(export_page(["profiles", "fields", "summary", "actions", "preview"]), size=TALL,
                tip="El botón, justo debajo de lo que eliges."), canvas=TALL)
    left = (f'<div class="panel" style="padding:16px;display:flex;flex-direction:column;gap:16px;align-self:start">{ex_profiles(1)}{ex_fields(False)}{ex_summary()}{ex_actions()}</div>')
    right = f'<div class="panel" style="padding:16px;align-self:start">{ex_preview()}</div>'
    body = (f'<div style="display:flex;flex-direction:column;height:100%">{banner("Exportación", compact=True)}'
            f'<div style="display:grid;grid-template-columns:400px minmax(0,1fr);gap:14px;align-items:start">{left}{right}</div></div>')
    page("245-exportacion-C-al-lado-sin-estirar", window(body, size=TALL, tip="Cada columna a su altura, sin estirar."), canvas=TALL)


for build in (screen_240, screen_241, screen_242, screen_243, screen_244, screen_245, screen_246, screen_247):
    build()
