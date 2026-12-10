"""Generate the S11.5 (Clipper on the CrossVoice website) mockups as HTML; render.ps1 makes the PNGs.

Screens: Clipper's own page on the website (125, three alternatives) and its band on the website's Home (126, three
alternatives). They use a copy of the website's own stylesheet, Manrope and logos (html/site/, from CrossVoice Overlay's
`web/crossvoice`), so the page looks as it would inside the site. The copy is Spanish; the release facts are 1.0.0's. The
screenshot is the settled Library mockup 71 A, standing in for a real capture.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)

BLUE = "#58A6FF"
SHOT = "../../s7-library-editing-20261119/png/71-biblioteca-editor-A-panel.png"
GH = "https://github.com/crossvoice/CrossVoiceClipper/releases"
WIN = ("CrossVoiceClipper-1.0.0-windows-x64-setup.exe", "57,1 MB",
       "820799c9af4c0a61b4b430edd19c2ca2c41fbef3e4c34060613b4fe9962a9906")
LIN = ("crossvoice-clipper-1.0.0-linux-x64.tar.gz", "51,7 MB",
       "9b8cf0602c5ef6f91fab72a3ce85c654e92e476ed233ac4c3f4d8755bae60300")
STAR = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 2l2.2 7.8L22 12l-7.8 2.2L12 22l-2.2-7.8L2 12l7.8-2.2z"/></svg>'
DL = '<svg class="btn-ico" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 4v11m0 0-4.5-4.5M12 15l4.5-4.5M5 20h14"/></svg>'

ICONS = {
    "source": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M10 9l5 3-5 3z"/>',
    "voices": '<circle cx="9" cy="8" r="3"/><path d="M3 20a6 6 0 0 1 12 0"/><path d="M17 6v6M20 8v2M14 5v8"/>',
    "clips": '<path d="M4 12h2M8 7v10M12 4v16M16 8v8M20 11v2"/>',
    "review": '<path d="M4 6h16M4 12h10M4 18h7"/><path d="M15 17l2 2 4-4"/>',
    "export": '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>',
    "lock": '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
}


def icon(name: str) -> str:
    return f'<svg viewBox="0 0 24 24">{ICONS[name]}</svg>'


def header(clipper_in_nav: bool, current: bool = False) -> str:
    links = ["Funciones", "Guía", "Comunidad", "Novedades", "FAQ", "Sobre mí"]
    items = "".join(f'<a href="#">{x}</a>' for x in links)
    if clipper_in_nav:
        cur = ' aria-current="page"' if current else ""
        items += f'<a href="#"{cur} class="nav-clipper">Clipper</a>'
    return f"""<header class="site-header"><div class="wrap nav">
<a class="brand" href="#"><img src="site/img/crossvoice-logo-compact-dark.png" alt="CrossVoice" height="30"></a>
<nav class="nav-links">{items}</nav><span class="sp"></span>
<details class="lang"><summary>Español ▾</summary></details>
<a class="btn btn-pink btn-sm nav-dl" href="#">{DL}<span class="btn-label">Descargar beta</span></a>
</div></header>"""


def footer(clipper_in_footer: bool) -> str:
    clip = '<a href="#" class="foot-new">CrossVoice Clipper</a>' if clipper_in_footer else ""
    return f"""<footer class="site-footer"><div class="wrap"><div class="fcols">
<div class="fbrand"><img src="site/img/crossvoice-logo-dark.png" alt="CrossVoice Overlay" height="44"><p>Tu voz, tus frases, en cualquier juego.</p></div>
<nav><h5>Producto</h5><a href="#">Descargar</a>{clip}<a href="#">Novedades</a><a href="#">Guía</a><a href="#">API de control</a></nav>
<nav><h5>Soporte</h5><a href="#">FAQ</a><a href="#">Informar de un problema</a><a href="#">Contacto</a></nav>
<nav><h5>Letra pequeña</h5><a href="#">Términos de uso</a><a href="#">Normas</a><a href="#">Privacidad</a><a href="#">Aviso legal</a></nav>
<nav><h5>Empresa</h5><a href="#">Sobre mí</a><a href="#">Contacto</a></nav>
</div><div class="fine"><span>© 2026 CrossVoice</span><span>Las marcas pertenecen a sus dueños.</span></div></div></footer>"""


EXTRA = f"""
.mock-tag{{position:fixed;left:16px;bottom:14px;z-index:99;font:700 12px Manrope,sans-serif;letter-spacing:.06em;color:#0A0A08;background:#F4F1EB;border-radius:6px;padding:5px 9px;opacity:.85}}
.nav-clipper{{color:{BLUE}!important}}
.foot-new{{color:{BLUE}!important}}
.blue{{--pink:{BLUE};--pink-d:#2F7DD6}}
.blue .btn-pink{{background:linear-gradient(180deg,#86C0FF,{BLUE});box-shadow:0 0 0 1px rgba(255,255,255,.15) inset,0 10px 36px -8px rgba(88,166,255,.7)}}
.blue .pill{{border-color:rgba(88,166,255,.45)}}
.blue .tile{{background:linear-gradient(180deg,rgba(88,166,255,.09),rgba(20,20,22,.9) 45%);border-color:rgba(88,166,255,.22)}}
.blue .big{{color:rgba(88,166,255,.07)}}
.blue.page-head{{background:radial-gradient(ellipse 70% 80% at 50% 0,rgba(88,166,255,.22),transparent 70%),linear-gradient(180deg,#0D1018,#0A0A08)}}
.blue .ticks li:before{{background:{BLUE}}}
.site-header .btn-pink{{background:linear-gradient(180deg,#FF6AA6,#F94E94)!important;box-shadow:0 0 0 1px rgba(255,255,255,.15) inset,0 10px 36px -8px rgba(249,78,148,.8)!important}}
.app-title{{display:flex;align-items:center;gap:18px}}
.app-title img{{width:64px;height:64px}}
.shot-frame{{border-radius:16px;overflow:hidden;border:1px solid var(--line);box-shadow:0 30px 60px -20px rgba(0,0,0,.8)}}
.shot-frame img{{display:block;width:100%}}
.dlbox{{display:grid;gap:14px}}
.osrow{{display:flex;align-items:center;justify-content:space-between;gap:14px;padding:16px 18px;border:1px solid var(--line);border-radius:14px;background:var(--surface2)}}
.osrow b{{display:block;font-size:16px}}
.osrow small{{color:var(--muted);font-size:13px}}
.osrow .btn{{padding:11px 18px;font-size:14px;white-space:nowrap}}
.btn-ico{{width:18px;height:18px;stroke:currentColor;fill:none;stroke-width:2.4;stroke-linecap:round;stroke-linejoin:round}}
.allv{{color:var(--pink);font-weight:700;font-size:14px}}
.blue .allv{{color:{BLUE}}}
.mini{{font:12px Consolas,monospace;color:#7D7B84;word-break:break-all;margin-top:4px}}
.req{{display:grid;grid-template-columns:repeat(4,1fr);gap:16px;margin-top:28px}}
.req div{{background:var(--surface);border:1px solid var(--line);border-radius:14px;padding:18px}}
.req span{{display:block;color:var(--muted);font-size:13px;font-weight:700;letter-spacing:.06em;text-transform:uppercase}}
.req b{{display:block;margin-top:6px;font-size:16px}}
.privacy{{display:flex;gap:18px;align-items:flex-start;margin-top:28px;padding:22px 24px;border-radius:16px;border:1px solid rgba(105,218,155,.3);background:rgba(105,218,155,.06)}}
.privacy svg{{width:28px;height:28px;stroke:#69DA9B;fill:none;stroke-width:2;flex:none;margin-top:2px}}
.privacy p{{color:#D4D1D9;font-size:15.5px}}
.steps4{{display:grid;grid-template-columns:repeat(4,1fr);gap:16px;margin-top:40px;counter-reset:s}}
.steps4>div{{position:relative;padding:24px;border-radius:16px;background:var(--surface);border:1px solid var(--line)}}
.steps4>div:before{{counter-increment:s;content:counter(s);position:absolute;top:18px;right:20px;font-size:40px;font-weight:800;color:rgba(88,166,255,.18)}}
.steps4 .ic{{width:42px;height:42px;border-radius:11px;background:{BLUE};display:grid;place-items:center}}
.steps4 .ic svg{{width:22px;height:22px;stroke:#0A0A08;fill:none;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}}
.steps4 h3{{font-size:18px;margin:14px 0 6px}}
.steps4 p{{color:var(--muted);font-size:14.5px}}
.oscards{{display:grid;grid-template-columns:1fr 1fr;gap:18px;margin:34px auto 0;max-width:900px;text-align:start}}
.oscard{{background:var(--surface);border:1px solid var(--line);border-radius:18px;padding:26px}}
.oscard h3{{font-size:20px}}
.oscard p{{color:var(--muted);font-size:14.5px;margin:6px 0 18px}}
.badge-blue{{display:inline-flex;align-items:center;gap:8px;font-size:12px;font-weight:800;letter-spacing:.14em;text-transform:uppercase;color:{BLUE};border:1px solid rgba(88,166,255,.45);border-radius:999px;padding:7px 14px;background:rgba(10,10,8,.5)}}
.badge-blue i{{width:8px;height:8px;border-radius:50%;background:{BLUE};box-shadow:0 0 12px {BLUE}}}
.hero-c{{padding:150px 0 70px;text-align:center;background:radial-gradient(ellipse 60% 70% at 50% 0,rgba(88,166,255,.2),transparent 70%),linear-gradient(180deg,#0D1018,#0A0A08)}}
.hero-c h1{{font-size:64px;margin:14px 0}}
.hero-c p.lead{{color:var(--muted);font-size:18px;max-width:760px;margin:0 auto}}
.cbtn{{background:linear-gradient(180deg,#86C0FF,{BLUE});color:#0A0A08;box-shadow:0 0 0 1px rgba(255,255,255,.15) inset,0 10px 36px -8px rgba(88,166,255,.7)}}
/* Home pieces */
.home-cut{{height:260px;position:relative;overflow:hidden;background:radial-gradient(ellipse 80% 60% at 50% 100%,rgba(249,78,148,.45),transparent 70%),linear-gradient(180deg,#15101A,#2A1222 70%,#0A0A08)}}
.home-cut .r2{{height:60%}}
.home-cut .cap{{position:absolute;left:50%;top:120px;transform:translateX(-50%);color:var(--muted);font-weight:700;letter-spacing:.14em;text-transform:uppercase;font-size:12px}}
.logos-fake{{display:flex;gap:34px;align-items:center}}
.logos-fake span{{width:120px;height:26px;border-radius:6px;background:rgba(244,241,235,.12)}}
.cband{{border-bottom:1px solid var(--line);background:linear-gradient(90deg,rgba(88,166,255,.10),rgba(12,11,13,1) 55%);padding:22px 0}}
.cband .wrap{{display:flex;align-items:center;gap:22px}}
.cband img{{width:48px;height:48px}}
.cband p{{flex:1;color:#D4D1D9;font-size:16px}}
.cband p b{{color:var(--text)}}
.ctile{{grid-column:1/-1;display:grid;grid-template-columns:1fr 1.1fr;gap:30px;align-items:center;border-radius:16px;padding:26px;background:linear-gradient(90deg,rgba(88,166,255,.12),rgba(20,20,22,.9) 55%);border:1px solid rgba(88,166,255,.3)}}
.ctile h3{{font-size:24px;margin:14px 0 8px}}
.ctile p{{color:var(--muted);font-size:15px}}
.ctile .ic{{background:{BLUE}}}
.csec{{display:grid;grid-template-columns:1.15fr 1fr;gap:44px;align-items:center;margin-top:44px}}
"""


def page(name: str, title: str, body: str) -> None:
    html = f"""<!doctype html><html lang="es"><head><meta charset="utf-8"><title>{title}</title>
<link rel="stylesheet" href="site/site.css"><style>{EXTRA}</style></head>
<body class="page-sub">{body}<div class="mock-tag">{title}</div></body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def os_rows(btn: str = "btn btn-pink") -> str:
    return f"""<div class="dlbox">
<div class="osrow"><div><b>Windows 10 y 11 · x64</b><small>Instalador firmado, solo para tu usuario · {WIN[1]}</small><div class="mini">SHA-256 {WIN[2][:16]}…</div></div><a class="{btn}" href="#">{DL}Descargar</a></div>
<div class="osrow"><div><b>Linux · x64</b><small>Ubuntu LTS · .tar.gz con install.sh · {LIN[1]}</small><div class="mini">SHA-256 {LIN[2][:16]}…</div></div><a class="{btn}" href="#">{DL}Descargar</a></div>
<a class="allv" href="#">Todas las versiones y notas en GitHub →</a></div>"""


REQ = """<div class="req">
<div><span>Gráfica</span><b>NVIDIA RTX 3070 o superior</b></div>
<div><span>Espacio</span><b>~15 GB para los modelos</b></div>
<div><span>Idiomas de la app</span><b>Español e inglés</b></div>
<div><span>Licencia</span><b>Apache 2.0 · gratis</b></div></div>"""

PRIVACY = f"""<div class="privacy">{icon("lock")}<p><b>Todo pasa en tu PC.</b> El audio, las transcripciones, las voces y los clips no salen
de él. Clipper solo descarga sus modelos la primera vez y mira en GitHub si hay una versión nueva.</p></div>"""

FEATURES = f"""<div class="tiles three">
<div class="tile"><div class="ic">{icon("source")}</div><h3>Desde tus vídeos</h3><p>Archivos, carpetas o un enlace de YouTube o Twitch.</p></div>
<div class="tile"><div class="ic">{icon("clips")}</div><h3>Clips por personaje</h3><p>Frases por categoría y sonidos como risas, gritos o suspiros, con revisión clip a clip.</p></div>
<div class="tile"><div class="ic">{icon("export")}</div><h3>Listo para Overlay</h3><p>Exporta un Perfil .cvo, o audio WAV, FLAC u Opus con su catálogo.</p></div></div>"""

LEAD = ("Convierte vídeos y audios en una biblioteca de clips de voz cortos por personaje y categoría, "
        "y expórtalos como Perfil de CrossVoice Overlay.")


def p125(variant: str) -> None:
    if variant == "A":
        body = f"""{header(True, True)}
<div class="page-head"><div class="wrap">
<span class="pill"><i></i>Gratis · Código abierto</span>
<div class="app-title"><img src="site/img/clipper.svg" alt=""><h1>CrossVoice Clipper</h1></div>
<p>{LEAD}</p></div></div>
<section style="padding-top:50px"><div class="wrap dl-grid">
<div class="shot-frame"><img src="{SHOT}" alt=""></div>
<div class="card"><div class="spec"><div><span>Versión</span><b>1.0.0</b></div><div><span>Publicada</span><b>10 dic 2026</b></div></div>
<div style="margin-top:20px">{os_rows()}</div></div></div>
<div class="wrap" style="margin-top:20px">{FEATURES}{REQ}{PRIVACY}</div></section>
{footer(True)}"""
        page("125-clipper-A-rosa", "125 A · La página en el rosa de la web", body)
    elif variant == "B":
        body = f"""{header(True, True)}
<div class="page-head blue"><div class="wrap blue">
<span class="pill"><i></i>Gratis · Código abierto</span>
<div class="app-title"><img src="site/img/clipper.svg" alt=""><h1>CrossVoice Clipper</h1></div>
<p>{LEAD}</p></div></div>
<section style="padding-top:50px" class="blue"><div class="wrap dl-grid">
<div class="shot-frame"><img src="{SHOT}" alt=""></div>
<div class="card"><div class="spec"><div><span>Versión</span><b>1.0.0</b></div><div><span>Publicada</span><b>10 dic 2026</b></div></div>
<div style="margin-top:20px">{os_rows()}</div></div></div>
<div class="wrap" style="margin-top:20px">{FEATURES}{REQ}{PRIVACY}</div></section>
{footer(True)}"""
        page("125-clipper-B-azul", "125 B · La página en el azul de Clipper", body)
    else:
        steps = f"""<div class="steps4">
<div><div class="ic">{icon("source")}</div><h3>Añade fuentes</h3><p>Archivos, carpetas o enlaces de YouTube y Twitch.</p></div>
<div><div class="ic">{icon("voices")}</div><h3>Di quién habla</h3><p>Una muestra de cada voz basta para separar personajes.</p></div>
<div><div class="ic">{icon("review")}</div><h3>Revisa</h3><p>Los clips seguros se publican solos; los dudosos esperan en la Biblioteca.</p></div>
<div><div class="ic">{icon("export")}</div><h3>Exporta</h3><p>Un Perfil .cvo para Overlay, o audio con su catálogo.</p></div></div>"""
        body = f"""{header(False)}
<div class="hero-c"><div class="wrap">
<span class="badge-blue"><i></i>Otra app de CrossVoice · gratis</span>
<h1>CrossVoice Clipper</h1><p class="lead">{LEAD}</p>
<div class="oscards">
<div class="oscard"><h3>Windows 10 y 11</h3><p>x64 · instalador firmado · {WIN[1]}</p><a class="btn cbtn" href="#">{DL}Descargar para Windows</a><div class="mini" style="margin-top:12px">SHA-256 {WIN[2][:16]}…</div></div>
<div class="oscard"><h3>Linux</h3><p>x64 · Ubuntu LTS · .tar.gz · {LIN[1]}</p><a class="btn cbtn" href="#">{DL}Descargar para Linux</a><div class="mini" style="margin-top:12px">SHA-256 {LIN[2][:16]}…</div></div></div>
<p style="margin-top:18px;color:var(--muted);font-size:14px">Versión 1.0.0 · 10 dic 2026 · <a href="#" style="color:{BLUE};font-weight:700">todas las versiones en GitHub</a></p>
</div></div>
<section style="padding-top:40px"><div class="wrap">
<div class="label" style="color:{BLUE}">{STAR.replace('<svg ', f'<svg style="fill:{BLUE}" ')}Cómo funciona</div><h2>De un vídeo a un Perfil en cuatro pasos</h2>
{steps}{REQ}{PRIVACY}</div></section>
{footer(True)}"""
        page("125-clipper-C-descarga-primero", "125 C · Descarga primero, en azul", body)


def compat_band() -> str:
    return """<div class="home-cut"><div class="ridge r2"></div><div class="cap">… portada de la Home …</div></div>
<div class="band"><div class="wrap"><p>Funciona con</p><div class="logos-fake"><span></span><span></span><span></span><span></span><span></span><span></span></div><p>y cualquier juego</p></div></div>"""


def features_head(extra: str = "") -> str:
    return f"""<section id="features" style="padding:80px 0 60px"><div class="wrap">
<div class="label">{STAR}Funciones</div><h2>Todo lo que tu voz necesita en partida</h2>
<p class="sub">Frases en un toque, en cualquier juego y en cualquier chat de voz.</p>
<div class="tiles">
<div class="tile wide"><div class="ic">{icon("source")}</div><h3>Un overlay sobre el juego</h3><p>Ves tus frases sin salir de la partida.</p><span class="big">OV</span></div>
<div class="tile"><div class="ic">{icon("clips")}</div><h3>Teclado</h3><p>Una tecla por frase.</p></div>
<div class="tile"><div class="ic">{icon("review")}</div><h3>Variantes</h3><p>Varias tomas por frase.</p></div>
{extra}</div></div></section>"""


def p126(variant: str) -> None:
    if variant == "A":
        band = f"""<div class="cband"><div class="wrap"><img src="site/img/clipper.svg" alt="">
<p><b>¿No tienes los audios?</b> CrossVoice Clipper corta clips de voz de tus vídeos y los exporta como Perfil de Overlay. Gratis, en tu PC.</p>
<a class="btn btn-glass btn-sm" href="#" style="color:{BLUE};border-color:rgba(88,166,255,.45)">Conocer Clipper →</a></div></div>"""
        body = f"""{header(True)}{compat_band()}{band}{features_head()}{footer(True)}"""
        page("126-home-A-franja", "126 A · Una franja bajo «Funciona con»", body)
    elif variant == "B":
        tile = f"""<div class="ctile"><div><div class="ic" style="width:46px;height:46px;border-radius:12px;display:grid;place-items:center">{icon("clips").replace('<svg ', '<svg style="width:24px;height:24px;stroke:#0A0A08;fill:none;stroke-width:2;stroke-linecap:round;stroke-linejoin:round" ')}</div>
<h3>Crea Perfiles desde tus vídeos</h3><p>CrossVoice Clipper, otra app gratuita, saca de un vídeo o un enlace los clips de voz de cada personaje y te los da como Perfil listo para importar.</p>
<a class="btn btn-sm" href="#" style="margin-top:16px;background:{BLUE};color:#0A0A08">Conocer Clipper →</a></div>
<div class="shot-frame"><img src="{SHOT}" alt=""></div></div>"""
        body = f"""{header(False)}{compat_band()}{features_head(tile)}{footer(True)}"""
        page("126-home-B-tarjeta", "126 B · Una tarjeta en Funciones", body)
    else:
        sec = f"""<section id="clipper" style="padding:70px 0 90px;border-top:1px solid var(--line);background:radial-gradient(ellipse 50% 60% at 20% 50%,rgba(88,166,255,.12),transparent 70%)"><div class="wrap">
<div class="label" style="color:{BLUE}">{STAR.replace('<svg ', f'<svg style="fill:{BLUE}" ')}También de CrossVoice</div>
<div class="csec"><div class="shot-frame"><img src="{SHOT}" alt=""></div>
<div><h2 style="font-size:46px">Tus personajes, en clips</h2><p class="sub">CrossVoice Clipper convierte vídeos y audios en clips de voz por personaje y categoría, y los exporta como Perfil de Overlay. Todo en tu PC.</p>
<ul class="ticks" style="margin-top:22px"><li>Archivos, carpetas o enlaces de YouTube y Twitch</li><li>Frases y sonidos: risas, gritos, suspiros</li><li>Windows y Linux · gratis y de código abierto</li></ul>
<div class="cta" style="justify-content:flex-start;margin-top:26px"><a class="btn cbtn" href="#">Conocer Clipper</a></div></div></div></div></section>"""
        body = f"""{header(True)}<div style="height:74px"></div>{sec}
<section id="download" style="padding:20px 0 60px"><div class="wrap"><div class="dl"><div class="label" style="justify-content:center">{STAR}Beta abierta</div><h2>Descarga CrossVoice Overlay</h2>
<div class="chips"><span>v0.31.05</span><span>Windows 10/11</span><span>69,6 MB</span><span>30 idiomas</span></div></div></div></section>{footer(True)}"""
        page("126-home-C-seccion", "126 C · Una sección antes de la descarga de Overlay", body)


for v in "ABC":
    p125(v)
    p126(v)
print("written:", ", ".join(sorted(p.name for p in OUT.glob("*.html"))))
