"""Generate the I1 («Overlay's languages», the selector) mockups as HTML; render.ps1 makes the PNGs.

Screens: choosing the language in Ajustes (229, three alternatives: Overlay's searchable list, a window with every language, the list in
two groups), choosing it at the first start (230, two alternatives: the same list in step 1, a page of its own before it) and a common
sheet (231: Ajustes in German and in Japanese with the line about the translation, and the rules). The shell helpers are copied from the
M3 generator; Ajustes is the 1.1.0 page as M3 drew it, the first start is screen 11 A as FirstStartView.xaml draws it. The flags are the
ones CrossVoice Overlay bundles (flags/, with their SOURCES.json and NOTICE.md), the two Clipper already ships among them. Interface copy is
Spanish (my language); the German and Japanese pages are illustrative, not the translation that will ship.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s0-foundation-20261118/s0.css",
       "../../s1-models-20261118/s1.css", "../../s2-categories-20261118/s2.css",
       "../../s3-sources-20261118/s3.css", "../../s10-reports-20261207/s10.css"]
VERSION = "1.1.0"
ACCENT = "#58A6FF"
SECONDARY = "#B6B4BD"
MUTED = "#95939D"
OK = "#69DA9B"
WARN = "#E7BF70"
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
    "bulb": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0 0 12 3z"/>',
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/>',
    "folder": '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "drive": '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M7 16.5h.5M3 13l3-8h12l3 8"/>',
    "check": '<path d="M5 12l4 4 10-10"/>',
    "x": '<path d="M6 6l12 12M18 6L6 18"/>',
    "search": '<circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/>',
    "arrow": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "volume": '<path d="M4 9h4l5-4v14l-5-4H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19 6a8.5 8.5 0 0 1 0 12"/>',
    "level": '<path d="M4 20V10M9 20V6M14 20v-8M19 20V8"/><path d="M2 4h20" stroke-dasharray="2 2"/>',
    "puzzle": '<path d="M10 4a2 2 0 1 1 4 0v2h4v4h-2a2 2 0 1 0 0 4h2v4h-4v-2a2 2 0 1 0-4 0v2H6v-4h2a2 2 0 1 0 0-4H6V6h4z"/>',
    "voice": '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
    "clock": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    "globe": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3.5 3 14.5 0 18M12 3c-3 3.5-3 14.5 0 18"/>',
    "robot": '<rect x="5" y="8" width="14" height="11" rx="3"/><path d="M12 4v4M9 13h.5M14.5 13h.5M9.5 16.5h5"/>',
    "pen": '<path d="M4 20l4-1 11-11-3-3L5 16z"/><path d="M14 6l3 3"/>',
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


# ================================================================= the languages (Overlay's languages.json, in its order)
# code, flag, native name, Spanish name, English name, hand-written in Clipper
LANGS = [
    ("en", "gb", "English", "Inglés", "English", True),
    ("es", "es", "Español", "Español", "Spanish", True),
    ("fr", "fr", "Français", "Francés", "French", False),
    ("de", "de", "Deutsch", "Alemán", "German", False),
    ("it", "it", "Italiano", "Italiano", "Italian", False),
    ("pt-BR", "br", "Português (Brasil)", "Portugués (Brasil)", "Portuguese (Brazil)", False),
    ("pt-PT", "pt", "Português (Portugal)", "Portugués (Portugal)", "Portuguese (Portugal)", False),
    ("nl", "nl", "Nederlands", "Neerlandés", "Dutch", False),
    ("pl", "pl", "Polski", "Polaco", "Polish", False),
    ("cs", "cz", "Čeština", "Checo", "Czech", False),
    ("sk", "sk", "Slovenčina", "Eslovaco", "Slovak", False),
    ("hu", "hu", "Magyar", "Húngaro", "Hungarian", False),
    ("ro", "ro", "Română", "Rumano", "Romanian", False),
    ("sv", "se", "Svenska", "Sueco", "Swedish", False),
    ("da", "dk", "Dansk", "Danés", "Danish", False),
    ("nb-NO", "no", "Norsk bokmål", "Noruego bokmål", "Norwegian Bokmål", False),
    ("fi", "fi", "Suomi", "Finés", "Finnish", False),
    ("el", "gr", "Ελληνικά", "Griego", "Greek", False),
    ("uk", "ua", "Українська", "Ucraniano", "Ukrainian", False),
    ("ja", "jp", "日本語", "Japonés", "Japanese", False),
    ("ko", "kr", "한국어", "Coreano", "Korean", False),
    ("zh-Hans", "cn", "简体中文", "Chino simplificado", "Chinese (Simplified)", False),
    ("zh-Hant", "tw", "繁體中文", "Chino tradicional", "Chinese (Traditional)", False),
    ("hi", "in", "हिन्दी", "Hindi", "Hindi", False),
    ("th", "th", "ไทย", "Tailandés", "Thai", False),
    ("vi", "vn", "Tiếng Việt", "Vietnamita", "Vietnamese", False),
    ("id", "id", "Bahasa Indonesia", "Indonesio", "Indonesian", False),
    ("tr", "tr", "Türkçe", "Turco", "Turkish", False),
    ("ar", "sa", "العربية", "Árabe", "Arabic", False),
    ("ru", "ru", "Русский", "Ruso", "Russian", False),
]
BY_CODE = {code: (code, flag, native, spanish, english, hand) for code, flag, native, spanish, english, hand in LANGS}
LANG_ATTR = {"ja": "ja", "ko": "ko", "zh-Hans": "zh-Hans", "zh-Hant": "zh-Hant", "hi": "hi", "th": "th", "ar": "ar", "el": "el", "uk": "uk", "ru": "ru"}


def flag(code, w=22, h=16):
    f = BY_CODE[code][1]
    return f'<img class="flag" src="../flags/{f}.png" style="width:{w}px;height:{h}px" alt="">'


def native(code):
    n = BY_CODE[code][2]
    lang = LANG_ATTR.get(code, code)
    direction = ' dir="rtl"' if code == "ar" else ""
    return f'<span lang="{lang}"{direction}>{n}</span>'


EXTRA_CSS = f"""<style>
:lang(ja) {{ font-family: "Noto Sans", "Yu Gothic UI", "Meiryo UI", sans-serif; }}
:lang(ko) {{ font-family: "Noto Sans", "Malgun Gothic", sans-serif; }}
:lang(zh-Hans) {{ font-family: "Noto Sans", "Microsoft YaHei UI", sans-serif; }}
:lang(zh-Hant) {{ font-family: "Noto Sans", "Microsoft JhengHei UI", sans-serif; }}
:lang(hi) {{ font-family: "Noto Sans", "Nirmala UI", sans-serif; }}
:lang(th) {{ font-family: "Noto Sans", "Leelawadee UI", sans-serif; }}
:lang(ar) {{ font-family: "Noto Sans", "Segoe UI", sans-serif; }}
.flag {{ display:inline-block; object-fit:contain; flex:none; border-radius:2px; }}
.langfield {{ display:flex; align-items:center; gap:10px; width:400px; }}
.langfield .grow {{ flex:1; }}
.pop {{ position:absolute; right:0; top:48px; width:400px; background:var(--raised); border:1px solid var(--border); border-radius:8px;
        box-shadow:0 18px 40px rgba(0,0,0,.55); z-index:5; padding:8px 4px 6px 8px; }}
.pop .searchbox {{ display:flex; align-items:center; gap:8px; margin:0 4px 6px 0; padding:7px 10px; border:1px solid var(--focus);
        border-radius:7px; background:var(--surface); color:{MUTED}; font-size:14px; box-shadow:0 0 0 3px rgba(145,197,255,.16); }}
.pop .searchbox.typed {{ color:{TEXT}; }}
.pop .searchbox .caret {{ display:inline-block; width:1px; height:16px; background:{TEXT}; margin-left:-6px; }}
.pop .list {{ position:relative; padding-right:12px; }}
.pop .li {{ display:grid; grid-template-columns:28px 1fr 18px; align-items:center; min-height:30px; padding:3px 8px; border-radius:5px; font-size:14px; }}
.pop .li > span:nth-child(2) {{ white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.pop .li.hover {{ background:var(--hover); }}
.pop .li.sel {{ box-shadow:inset 0 0 0 1px var(--accent); }}
.pop .li .tick {{ color:{TEXT}; text-align:right; }}
.pop .li .es {{ color:{MUTED}; font-size:12px; margin-left:8px; }}
.pop .grp {{ font-size:11px; letter-spacing:.06em; font-weight:600; color:{MUTED}; margin:8px 8px 4px; }}
.pop .grp .gnote {{ letter-spacing:0; font-weight:400; text-transform:none; }}
.pop .sb {{ position:absolute; right:2px; top:2px; width:5px; border-radius:3px; background:#4a4a52; }}
.pop .none {{ font-size:13px; color:{MUTED}; padding:6px 8px 10px; }}
.disclose {{ display:flex; gap:8px; align-items:flex-start; margin:8px 0 0; font-size:12px; color:{SECONDARY}; line-height:1.4; max-width:400px; }}
.disclose svg {{ margin-top:1px; flex:none; }}
.langgrid {{ display:grid; grid-template-columns:repeat(3, 1fr); gap:8px; }}
.tile {{ display:grid; grid-template-columns:30px 1fr 18px; align-items:center; gap:4px 10px; padding:8px 12px; border:1px solid var(--border);
        border-radius:8px; background:var(--surface); min-height:50px; }}
.tile .nm {{ font-weight:600; font-size:14px; }}
.tile .es {{ font-size:12px; color:{MUTED}; }}
.tile.sel {{ border-color:var(--accent); background:var(--selected-soft); }}
.tile.hover {{ background:var(--hover); }}
.tile.hand .es::after {{ content:" · escrito a mano"; }}
.panelx {{ border:1px solid var(--border); border-radius:10px; background:var(--surface); padding:18px 20px; }}
.panelx h3 {{ margin:0 0 6px; font-size:18px; }}
.panelx p {{ margin:0 0 10px; color:{SECONDARY}; font-size:13px; line-height:1.5; }}
.mini {{ border:1px solid var(--border); border-radius:8px; background:var(--window); padding:12px 14px; font-size:13px; }}
.kbd {{ font-family:Consolas, monospace; font-size:12px; color:{ACCENT}; }}
</style>"""


# ================================================================= the shell
NAV_ES = [("categories", "tag", "Categorías"), ("projects", "grid", "Proyectos"), ("models", "chip", "Modelos"),
          ("exports", "export", "Exportación"), ("settings", "sliders", "Ajustes")]
SHELL_ES = {"nav": NAV_ES, "issues": "Incidencias", "tagline": "Tus fuentes.<br>Tus clips.", "quit": "Salir de CrossVoice Clipper",
            "tip": "Consejo:"}


def sidebar(active, shell, dim=False):
    items = "".join(f'<a class="{"on" if key == active else ""}"{" style=opacity:.55" if dim else ""}>{ic(icon)}{label}</a>'
                    for key, icon, label in shell["nav"])
    return (f'<aside class="sidebar">{brand()}<nav class="nav">{items}</nav>'
            f'<div class="bottom"><nav class="nav"><a{" style=opacity:.55" if dim else ""}>{ic("alert")}{shell["issues"]}</a></nav>'
            f'<div class="tagline">{shell["tagline"]}</div></div></aside>')


def page(name, body, *, tip, status, active="settings", overlay="", lang="es", shell=SHELL_ES, dim=False):
    links = "".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)
    html = f"""<!doctype html>
<html lang="{lang}"><head><meta charset="utf-8"><title>{name}</title>{links}{EXTRA_CSS}</head>
<body><div class="app">
<div class="titlebar"><span>CrossVoice Clipper<span class="capver">{VERSION}</span></span><div class="controls"><span>{shell["quit"]}</span><span>–</span><span>▫</span><span>×</span></div></div>
<div class="main">{sidebar(active, shell, dim)}<main class="content" style="position:relative">{body}</main></div>
<div class="footer"><b>{shell["tip"]}</b><span style="color:{OK};margin-right:6px">{ic("bulb", OK, 13)}</span>{tip}<span class="right">{status}</span></div>
</div>{overlay}</body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def btn(text, kind="", icon=None, color=None):
    i = ic(icon, color or "currentColor") if icon else ""
    return f'<span class="btn {kind}">{i}{text}</span>'


def toggle(on):
    return f'<span class="toggle{"" if on else " off"}"></span>'


# ================================================================= Ajustes (161 A as 1.1.0 draws it, with M3's row)
def settings_header(eyebrow, title, subtitle):
    return f'<div><div class="eyebrow">{eyebrow}</div><h1>{title}</h1><p class="subtitle">{subtitle}</p></div>'


def set_row(icon, title, desc, control, new=False, align="center"):
    cls = "setting-row new" if new else "setting-row"
    return (f'<div class="{cls}" style="padding:11px 18px;align-items:{align}"><span>{ic(icon, ACCENT, 20)}</span><div><div style="font-weight:600">{title}</div>'
            f'<div class="small secondary" style="margin-top:3px">{desc}</div></div><div class="row" style="position:relative">{control}</div></div>')


def set_group(title, rows):
    return (f'<div class="small muted" style="margin:12px 0 6px 2px;letter-spacing:.06em;font-weight:600">{title}</div>'
            f'<div class="panel" style="padding:0">{rows}</div>')


ES = {
    "eyebrow": "GESTIÓN GLOBAL", "title": "Ajustes", "subtitle": "Preferencias que comparten todos tus proyectos.",
    "general": "GENERAL", "lang": "Idioma", "lang_text": "El de la interfaz y el de la traducción de los clips.",
    "processing": "PROCESADO",
    "noise": "Reducción de ruido de fondo", "noise_text": "Limpia la música y los ruidos detrás de la voz. Cada proyecto puede cambiarlo.",
    "on_f": "Activada", "on_m": "Activado",
    "level": "Igualar el volumen de los clips",
    "level_text": "Todos los clips suenan igual de fuertes en la Biblioteca y al exportarlos. El audio original no cambia: al desactivarlo vuelven a sonar como se cortaron. Cada proyecto puede cambiarlo.",
    "compose": "Composición automática",
    "compose_text": "Compone frases para cada personaje y categoría al terminar la extracción; llegan a la Biblioteca como dudosas. Cada proyecto puede cambiarlo.",
    "per": "Frases por categoría", "per_text": "Cuántas frases compuestas como mucho para cada personaje y categoría, mientras el modelo encuentre nuevas. Mínimo 3.",
    "voices": "Exigencia al reconocer una voz",
    "voices_text": "Punto de partida de cada voz nueva. Más estricta: menos clips de otra persona, pero se escapan más del personaje.",
    "scale": ["Muy permisiva", "Permisiva", "Normal", "Estricta", "Muy estricta"],
    "scale_note": 'Normal: parecido mínimo 35 % · ventaja 10 % · <span class="link">Personalizar</span>',
    "duration": "Duración máxima de un clip", "duration_text": "Ningún clip la supera, ni al extraer ni al recortar. Se aplica a las extracciones nuevas.",
    "disclose": "",
}


def lang_field(code, focus=False, button=None):
    cls = "field select focus" if focus else "field select"
    field = f'<div class="{cls} langfield">{flag(code)}<span class="grow">{native(code)}</span></div>'
    if button:
        field = f'<div class="field langfield" style="width:240px">{flag(code)}<span class="grow">{native(code)}</span></div>{btn(button)}'
    return field


def settings_page(name, *, t=ES, code="es", control=None, popup="", tip, status, lang="es", shell=SHELL_ES, overlay="", dim=False):
    body = settings_header(t["eyebrow"], t["title"], t["subtitle"])
    ctl = (control or lang_field(code)) + popup
    disclose = (f'<div class="disclose">{ic("robot", WARN, 14)}<span>{t["disclose"]}</span></div>' if t["disclose"] else "")
    lang_row = set_row("globe", t["lang"], t["lang_text"],
                       f'<div style="display:flex;flex-direction:column;align-items:flex-end"><div class="row" style="position:relative;gap:10px">{ctl}</div>{disclose}</div>',
                       align="start" if disclose else "center")
    noise = set_row("volume", t["noise"], t["noise_text"], f'{toggle(True)}<span class="small" style="margin-left:6px">{t["on_f"]}</span>')
    level = set_row("level", t["level"], t["level_text"], f'{toggle(True)}<span class="small" style="margin-left:6px">{t["on_m"]}</span>')
    compose = set_row("puzzle", t["compose"], t["compose_text"], f'{toggle(True)}<span class="small" style="margin-left:6px">{t["on_f"]}</span>')
    per = set_row("tag", t["per"], t["per_text"], '<div class="field" style="width:80px">100</div>')
    scale = "".join(f'<span class="{"on" if i == 2 else ""}">{s}</span>' for i, s in enumerate(t["scale"]))
    voices = set_row("voice", t["voices"], t["voices_text"],
                     f'<div style="width:470px"><div class="scale">{scale}</div>'
                     f'<div class="small muted" style="margin-top:6px;text-align:right">{t["scale_note"]}</div></div>')
    duration = set_row("clock", t["duration"], t["duration_text"],
                       '<div style="width:470px"><div class="spread small"><span class="secondary">2 s</span><b style="font-weight:600;font-size:14px">10 s</b><span class="secondary">30 s</span></div>'
                       '<div class="slider" style="margin:9px 0 2px"><i style="width:28.5%"></i><b style="left:calc(28.5% - 7px)"></b></div></div>')
    body += (f'<div style="width:1120px;margin-top:4px">{set_group(t["general"], lang_row)}'
             f'{set_group(t["processing"], noise + level + compose + per + voices + duration)}</div>')
    page(name, body, active="settings", status=status, tip=tip, lang=lang, shell=shell, overlay=overlay, dim=dim)


# ================================================================= the list (229 A, 229 C, 230 A)
def list_row(code, *, selected="es", hover=None, spanish=True):
    c, _, _, es_name, _, _ = BY_CODE[code]
    cls = "li" + (" sel" if code == selected else "") + (" hover" if code == hover else "")
    tick = "✓" if code == selected else ""
    extra = f'<span class="es">{es_name}</span>' if spanish and es_name != BY_CODE[code][2] else ""
    return f'<div class="{cls}">{flag(code)}<span>{native(code)}{extra}</span><span class="tick">{tick}</span></div>'


def popup_list(codes, *, typed="", hover=None, groups=None, scroll=None, height=None, top=48):
    search = (f'<div class="searchbox typed">{ic("search", MUTED, 14)}{typed}<span class="caret"></span></div>' if typed else
              f'<div class="searchbox">{ic("search", MUTED, 14)}Buscar un idioma</div>')
    if groups:
        rows = ""
        for title, note, members in groups:
            rows += f'<div class="grp">{title}<span class="gnote">{note}</span></div>' + "".join(list_row(c, hover=hover) for c in members)
    else:
        rows = "".join(list_row(c, hover=hover) for c in codes) or '<div class="none">Ningún idioma con ese nombre.</div>'
    sb = f'<div class="sb" style="top:{scroll[0]}px;height:{scroll[1]}px"></div>' if scroll else ""
    style = f' style="max-height:{height}px;overflow:hidden"' if height else ""
    return f'<div class="pop" style="top:{top}px">{search}<div class="list"{style}>{rows}{sb}</div></div>'


TIP_229 = "Escribe para buscar un idioma por su nombre, en español o en inglés. El cambio se aplica al momento."
STATUS = "CrossVoice Clipper · Gestión global"


def alt_a():
    first = [c for c, *_ in LANGS][:13]
    settings_page("229-idioma-A1-lista-con-busqueda", control=lang_field("es", focus=True),
                  popup=popup_list(first, hover="de", scroll=(2, 150), height=410), tip=TIP_229, status=STATUS)
    settings_page("229-idioma-A2-buscando", control=lang_field("es", focus=True),
                  popup=popup_list(["zh-Hans", "zh-Hant"], typed="chino", hover="zh-Hans"), tip=TIP_229, status=STATUS)


def alt_c():
    hand = ["es", "en"]
    machine = [c for c, *_ in LANGS if c not in hand][:9]
    groups = [("ESCRITOS A MANO", "", hand), ("TRADUCIDOS POR UN MODELO DE LENGUAJE", "", machine)]
    settings_page("229-idioma-C-dos-grupos", control=lang_field("es", focus=True),
                  popup=popup_list([], groups=groups, hover="fr", scroll=(2, 120), height=430), tip=TIP_229, status=STATUS)


def tiles(selected="es", hover=None, codes=None):
    out = []
    for code in codes or [c for c, *_ in LANGS]:
        c, _, nat, es_name, _, hand = BY_CODE[code]
        cls = "tile" + (" sel" if code == selected else "") + (" hover" if code == hover else "") + (" hand" if hand else "")
        tick = f'<span style="color:{ACCENT}">{ic("check", ACCENT, 16, 2.2)}</span>' if code == selected else "<span></span>"
        out.append(f'<div class="{cls}">{flag(code, 26, 19)}<div><div class="nm">{native(code)}</div><div class="es">{es_name}</div></div>{tick}</div>')
    return f'<div class="langgrid">{"".join(out)}</div>'


def alt_b():
    modal = (f'<div class="scrim" style="inset:34px 0 32px 0"><div class="modal" style="width:960px;padding:24px 28px">'
             f'<div class="spread"><div><div class="eyebrow" style="color:{ACCENT}">IDIOMA</div><h2 style="margin:6px 0 4px;font-size:24px">Elige el idioma de Clipper</h2>'
             f'<div class="small secondary">El de la interfaz y el de la traducción de los clips. El cambio se aplica al momento.</div></div>'
             f'<span style="color:{SECONDARY}">{ic("x", SECONDARY, 18)}</span></div>'
             f'<div class="field" style="margin:16px 0 14px;border-color:var(--focus);box-shadow:0 0 0 3px rgba(145,197,255,.16);color:{MUTED}">'
             f'{ic("search", MUTED, 15)}<span style="margin-left:8px">Buscar un idioma</span></div>'
             f'{tiles(hover="it")}'
             f'<div class="small muted" style="margin-top:14px">Español e inglés están escritos a mano; los demás, traducidos por un modelo de lenguaje.</div>'
             f'</div></div>')
    settings_page("229-idioma-B-ventana-con-todos", control=lang_field("es", button="Cambiar idioma"), tip=TIP_229, status=STATUS,
                  overlay=modal)
    settings_page("229-idioma-B0-la-fila", control=lang_field("es", button="Cambiar idioma"), tip="«Cambiar idioma» abre todos los idiomas a la vez, con su búsqueda.", status=STATUS)


# ================================================================= the first start (11 A as FirstStartView.xaml draws it)
def first_start_step1(name, *, popup="", focus=False):
    steps = (f'<div style="display:flex;gap:6px"><span style="width:46px;height:4px;border-radius:2px;background:{ACCENT}"></span>'
             '<span style="width:46px;height:4px;border-radius:2px;background:var(--raised)"></span>'
             '<span style="width:46px;height:4px;border-radius:2px;background:var(--raised)"></span></div>')
    lang_ctl = (f'<div style="position:relative;width:400px">{lang_field("es", focus=focus)}'
                f'{popup}</div>'
                f'<div class="small muted" style="margin-top:6px">Tomado de Windows. El cambio se aplica al momento.</div>')
    body = (f'<div style="display:flex;align-items:center;justify-content:center;height:100%">'
            f'<div class="panel" style="width:1000px;padding:30px 34px">'
            f'<div class="spread"><div class="eyebrow" style="color:{ACCENT}">PRIMER INICIO · PASO 1 DE 3</div>{steps}</div>'
            f'<div style="font-size:34px;font-weight:700;margin:8px 0 6px">Te damos la bienvenida a CrossVoice Clipper</div>'
            f'<div class="subtitle">Antes de empezar, elige el idioma y dónde se guardan tus proyectos. Puedes cambiar los dos más tarde en Ajustes.</div>'
            f'<div style="display:grid;grid-template-columns:300px 1fr;gap:0 0;margin-top:26px">'
            f'<div style="display:flex;gap:10px">{ic("globe", ACCENT, 22)}<div style="width:240px"><div style="font-weight:600">Idioma</div>'
            f'<div class="small secondary" style="margin-top:4px">El de la interfaz y el de la traducción de los clips.</div></div></div>'
            f'<div>{lang_ctl}</div>'
            f'<div style="grid-column:1/3;height:1px;background:var(--border);margin:20px 0"></div>'
            f'<div style="display:flex;gap:10px">{ic("folder", ACCENT, 22)}<div style="width:240px"><div style="font-weight:600">Carpeta de la biblioteca</div>'
            f'<div class="small secondary" style="margin-top:4px">Cada proyecto tendrá aquí su propia subcarpeta.</div></div></div>'
            f'<div><div style="display:flex;gap:10px"><div class="field" style="flex:1">D:\\CrossVoice Clipper</div>{btn("Cambiar…", icon="folder")}</div>'
            f'<div class="small secondary" style="margin-top:10px;display:flex;gap:6px;align-items:center">{ic("drive", SECONDARY, 14)}Disco C: · 418 GB libres '
            f'<span class="pill ok" style="margin-left:12px">Se puede escribir</span></div></div>'
            f'</div>'
            f'<div class="spread" style="margin-top:26px"><span class="small muted">Después: descarga de modelos</span>'
            f'{btn("Continuar", "primary", "arrow", ON_ACCENT)}</div>'
            f'</div></div>')
    page(name, body, tip="El idioma se puede cambiar más tarde en Ajustes.", status="CrossVoice Clipper · Primer inicio", dim=True, active=None)


def first_start_a():
    first = [c for c, *_ in LANGS][:10]
    first_start_step1("230-primer-inicio-A-la-lista-en-el-paso-1", focus=True,
                      popup=popup_list(first, hover="fr", scroll=(2, 130)))


def first_start_b():
    body = (f'<div style="display:flex;align-items:center;justify-content:center;height:100%">'
            f'<div class="panel" style="width:1060px;padding:28px 34px">'
            f'<div class="eyebrow" style="color:{ACCENT}">PRIMER INICIO</div>'
            f'<div style="font-size:34px;font-weight:700;margin:8px 0 6px">Elige tu idioma</div>'
            f'<div class="subtitle">Marcado el de Windows. Se puede cambiar más tarde en Ajustes.</div>'
            f'<div style="margin-top:18px">{tiles(hover="pt-BR")}</div>'
            f'<div class="spread" style="margin-top:18px"><span class="small muted">Español e inglés están escritos a mano; los demás, traducidos por un modelo de lenguaje.</span>'
            f'{btn("Continuar", "primary", "arrow", ON_ACCENT)}</div>'
            f'</div></div>')
    page("230-primer-inicio-B-una-pagina-antes", body, tip="Después: la Biblioteca, los modelos y las plantillas.",
         status="CrossVoice Clipper · Primer inicio", dim=True, active=None)


# ================================================================= 231 · common: a language translated by a model
DE = {
    "eyebrow": "GLOBALE VERWALTUNG", "title": "Einstellungen", "subtitle": "Einstellungen, die alle deine Projekte teilen.",
    "general": "ALLGEMEIN", "lang": "Sprache", "lang_text": "Die der Oberfläche und die, in die Clips übersetzt werden.",
    "processing": "VERARBEITUNG",
    "noise": "Hintergrundgeräuschunterdrückung", "noise_text": "Entfernt Musik und Geräusche hinter der Stimme. Jedes Projekt kann es ändern.",
    "on_f": "Aktiviert", "on_m": "Aktiviert",
    "level": "Lautstärke der Clips angleichen",
    "level_text": "Alle Clips klingen in der Bibliothek und beim Export gleich laut. Das Originalaudio ändert sich nicht: ausgeschaltet klingen sie wieder wie geschnitten. Jedes Projekt kann es ändern.",
    "compose": "Automatische Komposition",
    "compose_text": "Setzt nach der Extraktion Sätze für jede Figur und Kategorie zusammen; sie kommen als zweifelhaft in die Bibliothek. Jedes Projekt kann es ändern.",
    "per": "Sätze pro Kategorie", "per_text": "Wie viele zusammengesetzte Sätze höchstens für jede Figur und Kategorie, solange das Modell neue findet. Mindestens 3.",
    "voices": "Strenge bei der Stimmerkennung",
    "voices_text": "Ausgangspunkt jeder neuen Stimme. Strenger: weniger Clips anderer Personen, aber mehr Clips der Figur gehen verloren.",
    "scale": ["Sehr locker", "Locker", "Normal", "Streng", "Sehr streng"],
    "scale_note": 'Normal: Mindestähnlichkeit 35 % · Vorsprung 10 % · <span class="link">Anpassen</span>',
    "duration": "Maximale Cliplänge", "duration_text": "Kein Clip überschreitet sie, weder beim Extrahieren noch beim Zuschneiden. Gilt für neue Extraktionen.",
    "disclose": "Von einem Sprachmodell übersetzt, noch nicht von Muttersprachlern geprüft.",
}
SHELL_DE = {"nav": [("categories", "tag", "Kategorien"), ("projects", "grid", "Projekte"), ("models", "chip", "Modelle"),
                    ("exports", "export", "Export"), ("settings", "sliders", "Einstellungen")],
            "issues": "Probleme", "tagline": "Deine Quellen.<br>Deine Clips.", "quit": "CrossVoice Clipper beenden", "tip": "Tipp:"}

JA = {
    "eyebrow": "全体の管理", "title": "設定", "subtitle": "すべてのプロジェクトで共通の設定です。",
    "general": "一般", "lang": "言語", "lang_text": "画面の言語と、クリップの翻訳先の言語です。",
    "processing": "処理",
    "noise": "背景ノイズの除去", "noise_text": "声の後ろの音楽やノイズを取り除きます。プロジェクトごとに変更できます。",
    "on_f": "オン", "on_m": "オン",
    "level": "クリップの音量をそろえる",
    "level_text": "ライブラリでも書き出しでも、すべてのクリップが同じ大きさで聞こえます。元の音声は変わりません。オフにすると切り出したときの音量に戻ります。プロジェクトごとに変更できます。",
    "compose": "自動フレーズ作成",
    "compose_text": "抽出が終わると、キャラクターとカテゴリごとにフレーズを組み立てます。ライブラリには要確認として入ります。プロジェクトごとに変更できます。",
    "per": "カテゴリごとのフレーズ数", "per_text": "キャラクターとカテゴリごとに組み立てるフレーズの上限です。モデルが新しいものを見つける間だけ作ります。最小 3。",
    "voices": "声を認識するときの厳しさ",
    "voices_text": "新しい声の出発点です。厳しいほど他の人のクリップは減りますが、そのキャラクターのクリップも漏れやすくなります。",
    "scale": ["とても緩い", "緩い", "普通", "厳しい", "とても厳しい"],
    "scale_note": '普通: 最低類似度 35 % · 差 10 % · <span class="link">カスタマイズ</span>',
    "duration": "クリップの最大の長さ", "duration_text": "抽出でもトリミングでも、これを超えるクリップはありません。新しい抽出に適用されます。",
    "disclose": "この翻訳は言語モデルによるもので、ネイティブスピーカーの確認はまだです。",
}
SHELL_JA = {"nav": [("categories", "tag", "カテゴリ"), ("projects", "grid", "プロジェクト"), ("models", "chip", "モデル"),
                    ("exports", "export", "書き出し"), ("settings", "sliders", "設定")],
            "issues": "問題", "tagline": "あなたのソース。<br>あなたのクリップ。", "quit": "CrossVoice Clipper を終了", "tip": "ヒント:"}


def common_pages():
    settings_page("231-comun-1-ajustes-en-aleman", t=DE, code="de", lang="de", shell=SHELL_DE,
                  tip="Die Sprache wechselt sofort; Projekte und Clips bleiben, wie sie sind, die Clips werden neu übersetzt.", status="CrossVoice Clipper · Globale Verwaltung")
    settings_page("231-comun-2-ajustes-en-japones", t=JA, code="ja", lang="ja", shell=SHELL_JA,
                  tip="言語はすぐに切り替わります。プロジェクトとクリップはそのままで、クリップは新しい言語に翻訳し直されます。", status="CrossVoice Clipper · 全体の管理")


def rules_sheet():
    def panel(title, text, inner=""):
        return f'<div class="panelx"><h3>{title}</h3><p>{text}</p>{inner}</div>'
    found = "".join(list_row(c, hover=None) for c in ["pt-BR", "pt-PT"])
    search_demo = (f'<div class="mini"><div class="small muted" style="margin-bottom:6px">«port», «portugués» o «portuguese» encuentran:</div>'
                   f'<div class="pop" style="position:static;width:auto;box-shadow:none;padding:4px"><div class="list" style="padding-right:0">{found}</div></div></div>')
    line_demo = (f'<div class="mini" style="display:grid;gap:10px">'
                 f'<div class="disclose" style="max-width:none">{ic("robot", WARN, 14)}<span>Traducción hecha por un modelo de lenguaje, aún sin revisar por hablantes nativos.</span></div>'
                 f'<div class="disclose" style="max-width:none" lang="fr">{ic("robot", WARN, 14)}<span>Traduit par un modèle de langage, pas encore relu par des locuteurs natifs.</span></div>'
                 f'<div class="disclose" style="max-width:none" lang="ko">{ic("robot", WARN, 14)}<span>언어 모델이 번역했으며 아직 원어민의 검토를 받지 않았습니다.</span></div></div>')
    missing_demo = (f'<div class="mini" lang="de"><div style="font-weight:600">Lautstärke der Clips angleichen</div>'
                    f'<div class="small secondary" style="margin-top:3px">Alle Clips klingen in der Bibliothek und beim Export gleich laut.</div>'
                    f'<div style="font-weight:600;margin-top:12px" lang="en">Order the Library by a column</div>'
                    f'<div class="small secondary" style="margin-top:3px" lang="en">Click a column\'s header: A to Z, then Z to A.</div></div>'
                    f'<div class="small muted" style="margin-top:8px">Diagnóstico: «Textos sin traducir en Deutsch: 2, se muestran en inglés».</div>')
    first_demo = (f'<div class="mini" style="display:grid;grid-template-columns:auto 1fr;gap:6px 14px">'
                  f'<span class="small muted">Windows</span><span>Deutsch (Schweiz), English</span>'
                  f'<span class="small muted">Clipper elige</span><span>{flag("de")} Deutsch</span>'
                  f'<span class="small muted">Windows</span><span>Català, Español</span>'
                  f'<span class="small muted">Clipper elige</span><span>{flag("es")} Español</span>'
                  f'<span class="small muted">Windows</span><span>Eesti</span>'
                  f'<span class="small muted">Clipper elige</span><span>{flag("en")} English</span></div>')
    body = (f'<h1 style="font-size:28px;margin:0 0 18px">231 · Común: de dónde sale, la búsqueda, la línea de la traducción y lo que falta</h1>'
            f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:16px">'
            + panel("De dónde sale al primer inicio",
                    "Los idiomas preferidos de Windows, en su orden (en el navegador, los suyos): el primero que Clipper tiene. Una región cuenta como su idioma "
                    "(alemán de Suiza es alemán; portugués que no es de Brasil es de Portugal; chino de Taiwán, Hong Kong o Macao es tradicional). Si ninguno, inglés.", first_demo)
            + panel("Qué encuentra la búsqueda",
                    "El nombre en su idioma, en español y en inglés, y su código, sin tildes ni mayúsculas. La lista sigue el orden de Overlay, con la bandera y el "
                    "nombre en su idioma; debajo, el nombre en el idioma de la interfaz.", search_demo)
            + panel("La línea bajo el selector",
                    "Solo con uno de los 28 traducidos por un modelo, y escrita en ese idioma. Se va cuando un hablante nativo ha leído esa traducción. Español e "
                    "inglés no la llevan.", line_demo)
            + panel("Un texto que todavía no está traducido",
                    "Entre una versión y otra, un texto nuevo sale en inglés en los otros 28 idiomas hasta el lote de traducción de la versión, y Diagnóstico los cuenta. "
                    "Una versión no sale con un idioma al que le falta algo.", missing_demo)
            + '</div>')
    page("231-comun-3-reglas", body, tip="Cambiar de idioma no toca tus proyectos ni tus clips: cambia la interfaz, y los clips se traducen de nuevo a él.",
         status=STATUS)


if __name__ == "__main__":
    alt_a()
    alt_b()
    alt_c()
    first_start_a()
    first_start_b()
    common_pages()
    rules_sheet()
    print("\n".join(sorted(p.name for p in OUT.glob("*.html"))))
