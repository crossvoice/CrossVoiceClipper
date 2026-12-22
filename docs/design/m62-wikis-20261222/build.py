"""Builds the sheets of M6.2 («Wiki pages and searches for a template», D257): what no earlier sheet draws of the internet's part of the assistant. The card of a
request with its site and words (217), what comes back: the results and the sections of a page to choose (218), the list of requests in «Revisión automática»
with «Parar» (219), and what is common (220): a wiki that does not let a program read it, «Pegar el texto», the internet switched off, a request that falls
outside the rules, and the draft with its pages. The panel, the styles and Categorías behind it come from the 194-210 sheets' build.py, so the sets look the
same; only this sheet's own HTML is written here. The wiki, its pages and their sections are real (Apex Legends Wiki on wiki.gg); counts and times are made up."""
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
DESIGN = HERE.parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)


def load(path, cut):
    source = (DESIGN / path).read_text(encoding="utf-8").split(cut)[0]
    scope = {"__file__": str(DESIGN / path), "__name__": "sheets"}
    exec(compile(source, str(DESIGN / path), "exec"), scope)
    scope["OUT"] = OUT
    return scope


AS = load("assistant-panel-20261221/build.py", "# ================================================================= 194 ")
ic, btn, pill, me, it, card, composer, mode_button = AS["ic"], AS["btn"], AS["pill"], AS["me"], AS["it"], AS["card"], AS["composer"], AS["mode_button"]
P = AS["P"]
P["globe"] = '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c2.5 2.7 3.8 5.7 3.8 9s-1.3 6.3-3.8 9c-2.5-2.7-3.8-5.7-3.8-9S9.5 5.7 12 3z"/>'
P["page"] = '<path d="M6 3h8l4 4v14H6z"/><path d="M14 3v4h4M9 12h6M9 16h6"/>'
P["paste"] = '<rect x="6" y="5" width="12" height="16" rx="2"/><path d="M9 5V3h6v2M9 11h6M9 15h4"/>'
P["stop"] = '<rect x="7" y="7" width="10" height="10" rx="1.5"/>'
P["undo"] = '<path d="M8 5L4 9l4 4"/><path d="M4 9h10a5 5 0 0 1 0 10h-3"/>'
P["spark"] = '<path d="M12 4l1.8 5.2L19 11l-5.2 1.8L12 18l-1.8-5.2L5 11l5.2-1.8z"/>'
ACCENT, SECONDARY, MUTED, OK, WARN, ERR, TEXT, ON_ACCENT = (AS[k] for k in ("ACCENT", "SECONDARY", "MUTED", "OK", "WARN", "ERR", "TEXT", "ON_ACCENT"))
def mode(icon, title, text, on=False):
    return (f'<div class="as-pm{" on" if on else ""}">{ic(icon, ACCENT if on else TEXT, 17)}<div><b>{title}</b><div class="cs">{text}</div></div>{ic("check", ACCENT, 15, 2.4) if on else ""}</div>')


CHECK = f'<span class="check on">{ic("check", ON_ACCENT, 12, 3)}</span>'
UNCHECKED = '<span class="check"></span>'

AS["EXTRA_CSS"] = AS["EXTRA_CSS"].replace("</style>", f"""
.wk-site {{ display:flex; align-items:center; gap:7px; font-size:12.5px; color:{SECONDARY}; }}
.wk-site b {{ color:{TEXT}; font-weight:500; }}
.wk-words {{ display:grid; grid-template-columns:minmax(0,1fr) auto; gap:8px; align-items:center; }}
.wk-words .field {{ min-height:34px; padding:6px 11px; font-size:13.5px; background:var(--window); border-color:var(--accent); }}
.wk-words .count {{ font-size:11.5px; color:{MUTED}; }}
.wk-raw {{ font-family:"Cascadia Mono", Consolas, monospace; font-size:11.5px; line-height:1.55; color:{SECONDARY}; background:var(--window); border:1px solid var(--border);
  border-radius:7px; padding:8px 10px; white-space:pre-wrap; word-break:break-all; }}
.wk-raw b {{ color:{ACCENT}; font-weight:400; }}
.wk-out {{ display:flex; gap:9px; font-size:12px; color:{MUTED}; line-height:1.45; }}
.wk-list {{ border:1px solid var(--border); border-radius:7px; background:var(--surface); }}
.wk-hit {{ display:grid; grid-template-columns:minmax(0,1fr) auto; gap:10px; align-items:center; padding:7px 11px; border-bottom:1px solid #232328; font-size:13px; }}
.wk-hit:last-child {{ border-bottom:0; }}
.wk-hit .t {{ min-width:0; }}
.wk-hit .t em {{ display:block; font-style:normal; font-size:12px; color:{MUTED}; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.wk-hit.read {{ background:#132334; }}
.wk-sec {{ display:grid; grid-template-columns:18px minmax(0,1fr) auto 14px; gap:10px; align-items:center; padding:6px 11px; border-bottom:1px solid #232328; font-size:13px; }}
.wk-sec:last-child {{ border-bottom:0; }}
.wk-sec .n {{ font-size:12px; color:{MUTED}; white-space:nowrap; }}
.wk-sec.off b {{ color:#8b8993; font-weight:400; }}
.wk-sec b {{ font-weight:500; }}
.wk-sec.open {{ background:#1d2733; border-bottom:0; }}
.wk-lines {{ padding:2px 13px 10px 39px; background:#1d2733; border-bottom:1px solid #232328; font-size:12.5px; color:{SECONDARY}; display:flex; flex-direction:column; gap:3px; }}
.wk-req {{ display:grid; grid-template-columns:18px 78px minmax(0,1fr) auto; gap:10px; align-items:center; padding:7px 11px; border-bottom:1px solid #232328; font-size:13px; }}
.wk-req:last-child {{ border-bottom:0; }}
.wk-req .k {{ font-size:12px; color:{SECONDARY}; }}
.wk-req .w {{ min-width:0; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.wk-req .w em {{ font-style:normal; color:{MUTED}; font-size:12px; margin-left:6px; }}
.wk-req .r {{ font-size:12px; color:{MUTED}; white-space:nowrap; }}
.wk-req.ask {{ background:#132334; }}
.wk-req.no .r {{ color:{WARN}; }}
.wk-meter {{ display:flex; align-items:center; gap:10px; font-size:12.5px; color:{SECONDARY}; }}
.wk-meter .bar {{ flex:1; height:4px; border-radius:2px; background:var(--border); overflow:hidden; }}
.wk-meter .bar i {{ display:block; height:100%; background:var(--accent); }}
.as-card.as-warn {{ border-color:#6b5a2b; background:#1d1a12; }}
.as-card.as-ok {{ border-color:#2f5e45; background:#101A15; }}
.wk-from {{ display:flex; align-items:center; gap:7px; flex-wrap:wrap; font-size:12px; color:{MUTED}; border-top:1px solid #2c2c31; padding-top:8px; }}
.wk-step {{ display:grid; grid-template-columns:18px minmax(0,1fr); gap:11px; padding:8px 0; border-top:1px solid #2c2c31; font-size:13.5px; }}
.wk-step .cs {{ margin-top:1px; }}
.as-row {{ grid-template-columns:18px 172px minmax(0,1fr) 14px; }}
.page-title {{ display:flex; align-items:baseline; gap:14px; }}
.as-mini .wk-req {{ grid-template-columns:18px 50px minmax(0,1fr) auto; gap:8px; }}
.wk-chip {{ display:inline-flex; align-items:center; gap:6px; font-size:12.5px; border:1px solid #2b5a8a; background:#132334; color:{ACCENT}; border-radius:7px; padding:4px 9px; white-space:nowrap; }}
</style>""")
shell = AS["shell"]
drawn = AS["panel"]
GLOBAL = dict(active="categories", status="CrossVoice Clipper · Gestión global")
CATEGORIES = AS["CATEGORIES"]
SITE, WIKI, LICENCE = "apexlegends.wiki.gg", "Apex Legends Wiki", "CC BY-NC-SA 4.0"
ASK = me("Hazme una plantilla con las frases de Conduit, de Apex Legends")


def panel(messages, comp="", width=560):
    """The panel closes with «×» since D262; the earlier sheets still draw an arrow."""
    text = drawn(messages, comp=comp, context="", width=width)
    end = text.index('<div class="as-msgs"')
    return text[:end].replace(P["chevr"], P["x"]) + text[end:]


def site(extra=""):
    return f'<div class="wk-site">{ic("globe", SECONDARY, 13)}<b>{SITE}</b>· texto {LICENCE}{extra}</div>'


def buttons(*items):
    return f'<div class="row" style="justify-content:flex-end;gap:8px">{"".join(items)}</div>'


OUT_NOTE = f'<div class="wk-out">{ic("info", MUTED, 14)}<span>Sale solo esto, y el nombre de Clipper con su página. Nada de tus proyectos ni de tu equipo.</span></div>'
INTERNET_AUTO = f'<span class="wk-chip">{ic("globe", ACCENT, 13)}Internet: automática</span>'
INTERNET_ASK = mode_button("hand", "Preguntar cada vez").replace("Preguntar cada vez", f"Preguntar cada vez<span style=\"color:{MUTED};margin-left:2px\">· {ic('globe', MUTED, 12)}</span>")

# ================================================================= 217 · the card of a request, before it goes
A1 = card(f'<div class="ct">{ic("globe", ACCENT, 17)}<b>Buscar en {WIKI}</b><span class="grow"></span><span class="small secondary">petición 1 de 8</span></div>' + site()
          + f'<div class="wk-words"><span class="field">Conduit voice lines<span style="color:{ACCENT}">|</span></span><span class="count">19 / 80</span></div>'
          + OUT_NOTE + buttons(btn("No buscar", "compact"), btn("Buscar", "compact primary", "search")), "as-ask")
shell("217-peticion-A-tarjeta-con-sus-palabras", CATEGORIES, panel(
    ASK + it("Puedo buscarlo en la wiki de Apex Legends, que está en la lista de wikis que Clipper puede leer. Esto es lo que saldría de tu equipo; puedes cambiar las palabras antes:") + A1),
    tip="Con «Preguntar cada vez» no sale nada hasta que pulsas el botón de esa petición.", **GLOBAL)

RAW = (f'<div class="wk-raw">GET https://{SITE}/api.php?action=query&amp;list=search&amp;srsearch=<b>Conduit+voice+lines</b>&amp;srlimit=10&amp;format=json\n'
       f'User-Agent: CrossVoiceClipper/1.2.0 (https://github.com/CrossVoice/CrossVoiceClipper)</div>')
B1 = card(f'<div class="ct">{ic("globe", ACCENT, 17)}<b>Petición a {SITE}</b><span class="grow"></span><span class="small secondary">1 de 8</span></div>'
          + f'<div class="cs">Una búsqueda en {WIKI} (texto {LICENCE}). Así sale, letra por letra:</div>' + RAW
          + f'<div class="wk-words"><span class="field">Conduit voice lines<span style="color:{ACCENT}">|</span></span><span class="count">Palabras · 19 / 80</span></div>'
          + f'<div class="cn">Sin cookies ni cuentas. La wiki ve la dirección de internet de tu equipo, como con cualquier página.</div>'
          + buttons(btn("No buscar", "compact"), btn("Enviar esta petición", "compact primary", "search")), "as-ask")
shell("217-peticion-B-tal-como-sale", CATEGORIES, panel(ASK + it("Puedo buscarlo en la wiki de Apex Legends. Esta es la petición que saldría; puedes cambiar las palabras:") + B1),
      tip="Con «Preguntar cada vez» no sale nada hasta que pulsas el botón de esa petición.", **GLOBAL)

# ================================================================= 218 · what comes back: the results, and the sections of a page
HITS = [("Conduit/Voice lines", "Conduit's voice actor is Frankie Kevich, speaking English and Tagalog…", True), ("Conduit", "Conduit is a Support Legend in Apex Legends…", False),
        ("Conduit/Cosmetics", "Skins, banners and quips of Conduit…", False), ("Quip", "A quip is a voice line a Legend says…", False), ("Lifeline/Voice lines", "Lifeline's voice actress is Mela Lee…", False)]


def hit(title, under, read=False, button=True):
    right = (pill("Leída", "ok") if read else btn("Leer", "compact", "page")) if button else ""
    return f'<div class="wk-hit{" read" if read else ""}"><span class="t">{title}<em>{under}</em></span>{right}</div>'


SECTIONS = [("Character Select", 10, True), ("Intro", 21, True), ("Kills", 24, True), ("Knocked Down", 8, True), ("Revive", 7, True), ("Ultimate", 9, True), ("Tactical", 12, True),
            ("Pings", 31, True), ("Finishers", 6, True), ("Respawn", 5, True), ("Banter", 18, False), ("Trivia", 0, False)]


def sec(name, lines, on, open_=False):
    n = f"{lines} frases" if lines else "sin frases"
    return (f'<div class="wk-sec{"" if on else " off"}{" open" if open_ else ""}">{CHECK if on else UNCHECKED}<b>{name}</b><span class="n">{n}</span>'
            f'{ic("chevd" if open_ else "chevr", ACCENT if open_ else SECONDARY, 14)}</div>')


SEARCHED = f'<div class="as-done">{ic("check", OK, 15, 2.4)}<span class="grow">Buscado «Conduit voice lines» en {WIKI} · 10 páginas</span></div>'
A_SECTIONS = "".join(sec(*s) for s in SECTIONS[:8]) + '<div class="as-more">4 más abajo: Finishers, Respawn, Banter (sin marcar) y Trivia, sin frases</div>'
A2 = card(f'<div class="ct">{ic("search", ACCENT, 17)}<b>10 páginas en {WIKI}</b><span class="grow"></span><span class="small secondary">leer cada una es una petición</span></div>'
          + f'<div class="wk-list">{"".join(hit(*h) for h in HITS[:1])}{"".join(hit(*h) for h in HITS[1:3])}<div class="as-more">7 más</div></div>'
          + f'<div class="ct" style="margin-top:4px">{ic("page", ACCENT, 17)}<b>Conduit/Voice lines</b><span class="grow"></span><span class="small secondary">10 de 12 secciones marcadas</span></div>'
          + site(" · 12 secciones, 151 frases")
          + f'<div class="wk-list">{A_SECTIONS}</div>'
          + '<div class="cn">Cada sección con frases suele ser una categoría. Las frases del juego no se copian: los ejemplos se escriben nuevos.</div>'
          + buttons(btn("Leer otra página", "compact"), btn("Escribir el borrador con 10 secciones", "compact primary")), "as-ask")
shell("218-paginas-A-todo-en-una-tarjeta", CATEGORIES, panel(ASK + it("He buscado en la wiki de Apex Legends. Leer una página es otra petición: esta es la que has leído.") + A2, width=720),
      tip="Marca las secciones que quieras en la plantilla; las que no tienen frases suelen sobrar.", **GLOBAL)

B_RESULTS = card(f'<div class="ct">{ic("search", ACCENT, 17)}<b>Buscado «Conduit voice lines»</b><span class="grow"></span><span class="small secondary">10 páginas</span></div>'
                 + f'<div class="wk-list">{hit(*HITS[0][:2], read=True)}{"".join(hit(*h[:2]) for h in HITS[1:3])}<div class="as-more">7 más</div></div>', "")
LINES = ('<div class="wk-lines"><span>«Hey, fam! Are you watching? This one\'s for you! But only if I win.»</span><span>«Time to rise and shine, siblings.»</span>'
         '<span>«I can make you shine!»</span><span class="cn">y 7 más · solo para que veas qué es; no se copian</span></div>')
B_PAGE = card(f'<div class="ct">{ic("page", ACCENT, 17)}<b>Conduit/Voice lines</b><span class="grow"></span><span class="small secondary">10 de 12 marcadas</span></div>' + site()
              + f'<div class="wk-list">{sec("Character Select", 10, True, open_=True)}{LINES}{"".join(sec(*s) for s in SECTIONS[1:8])}<div class="as-more">4 más abajo</div></div>'
              + buttons(btn("Escribir el borrador con 10 secciones", "compact primary")), "as-ask")
shell("218-paginas-B-una-tarjeta-por-paso", CATEGORIES, panel(ASK + it("He buscado en la wiki de Apex Legends. Esta es la página que leíste; abre una sección para ver qué frases tiene:") + B_RESULTS + B_PAGE, width=720),
      tip="Marca las secciones que quieras en la plantilla; las que no tienen frases suelen sobrar.", **GLOBAL)


# ================================================================= 219 · «Revisión automática»: the requests as they go, with «Parar»
def req(state, kind, words, result, under=""):
    mark = {"ok": ic("check", OK, 15, 2.4), "now": '<span class="as-spin"></span>', "ask": ic("hand", ACCENT, 15), "no": ic("alert", WARN, 15), "wait": f'<span style="color:{MUTED}">·</span>'}[state]
    u = f"<em>{under}</em>" if under else ""
    return f'<div class="wk-req {state}">{mark}<span class="k">{kind}</span><span class="w">{words}{u}</span><span class="r">{result}</span></div>'


AUTO_ASK = me("Hazme una plantilla para Apex Legends con las frases de Conduit y de Lifeline")
REQS = (req("ok", "Búsqueda", "«Conduit voice lines»", "10 páginas", SITE) + req("ok", "Página", "Conduit/Voice lines", "12 secciones", SITE)
        + req("ok", "Búsqueda", "«Lifeline voice lines»", "10 páginas", SITE) + req("now", "Página", "Lifeline/Voice lines", "leyendo…", SITE))
A3 = card(f'<div class="ct">{ic("shield", ACCENT, 17)}<b>Buscando en wikis</b><span class="grow"></span><span class="link">{ic("stop", ACCENT, 13)}Parar</span></div>'
          + f'<div class="wk-meter">4 de 8 peticiones<span class="bar"><i style="width:50%"></i></span>2 de 3 búsquedas · 2 de 5 páginas</div>'
          + f'<div class="wk-list">{REQS}</div>'
          + '<div class="cn">Clipper comprueba cada petición: solo wikis de la lista, búsquedas de 80 letras como mucho, y 8 peticiones por plantilla. Lo que se salga te lo pregunta.</div>', "as-ask")
AUTO_IT = it("Lo busco yo en la wiki de Apex Legends y te dejo el borrador para revisar. Escribo las búsquedas solo con tus palabras y lo que digan las páginas:")
shell("219-automatica-A-una-lista-que-crece", CATEGORIES, panel(AUTO_ASK + AUTO_IT + A3, comp=composer(mode=mode_button() + INTERNET_AUTO), width=600),
      tip="«Revisión automática» acaba con el borrador de esta plantilla; la siguiente vuelve a preguntar.", **GLOBAL)


def wstep(state, title, text):
    mark = {"ok": ic("check", OK, 15, 2.4), "now": '<span class="as-spin"></span>', "wait": f'<span style="color:{MUTED};font-size:15px">○</span>'}[state]
    return f'<div class="wk-step">{mark}<div><b>{title}</b><div class="cs">{text}</div></div></div>'


B3 = card(f'<div class="ct">{ic("list", ACCENT, 17)}<b>Plantilla de Apex Legends desde su wiki</b><span class="grow"></span><span class="link">{ic("stop", ACCENT, 13)}Parar</span></div>'
          + wstep("ok", "Buscar las frases de Conduit", f"{SITE} · «Conduit voice lines» · 10 páginas")
          + wstep("ok", "Leer «Conduit/Voice lines»", f"{SITE} · 12 secciones · elegidas 10, las que tienen frases")
          + wstep("ok", "Buscar las frases de Lifeline", f"{SITE} · «Lifeline voice lines» · 10 páginas")
          + wstep("now", "Leer «Lifeline/Voice lines»", f"{SITE} · leyendo…")
          + wstep("wait", "Escribir el borrador", "Con las secciones elegidas de las dos páginas")
          + '<div class="cn">4 de 8 peticiones. Lo que se salga de las reglas de Clipper te lo pregunta.</div>', "as-ask")
shell("219-automatica-B-pasos-de-un-plan", CATEGORIES, panel(AUTO_ASK + AUTO_IT + B3, comp=composer(mode=mode_button() + INTERNET_AUTO), width=600),
      tip="«Revisión automática» acaba con el borrador de esta plantilla; la siguiente vuelve a preguntar.", **GLOBAL)


# ================================================================= 220 · common to every alternative
def mini(title, messages, comp=""):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp or composer(), width=440)}</div>'


PASTE = btn("Pegar el texto", "compact primary", "paste")
REFUSED = (me("Lee esta página y saca las categorías: https://apexlegends.fandom.com/wiki/Conduit/Voice_lines")
           + card(f'<div class="ct">{ic("alert", WARN, 17)}<b>Esta wiki no deja que un programa la lea</b></div>'
                  f'<div class="cs">apexlegends.fandom.com no está en la lista de wikis que Clipper puede leer: sus normas no lo permiten. Ábrela en tu navegador, copia el texto y pégalo aquí.</div>'
                  + buttons(btn("Abrir en el navegador", "compact", "external"), PASTE), "as-warn")
           + it("Si una wiki de la lista dice que no (por ejemplo, porque recibe demasiadas peticiones), pasa lo mismo, y no lo vuelvo a intentar con esta plantilla."))
MENU = ('<div class="as-menu"><div class="as-cap">Acciones en Clipper</div>' + mode("off", "Desactivado", "Solo responde")
        + mode("hand", "Preguntar cada vez", "Confirmas cada acción antes de que se haga", True)
        + mode("shield", "Revisión automática", "Lo que se puede deshacer va solo; el resto te lo pregunta")
        + '<div class="sep"></div><div class="as-cap">Internet, para buscar en wikis</div>' + mode("off", "Desactivado", "Nada sale de tu equipo", True)
        + mode("hand", "Preguntar cada vez", "Revisas cada petición antes de que salga") + mode("shield", "Revisión automática", "Clipper comprueba cada petición; acaba con el borrador") + "</div>")
OFF = (me("Busca en la wiki las frases de Conduit")
       + it("Internet está desactivado, así que no sale nada de tu equipo. Puedes pegar el texto de la página, o cambiar el permiso de Internet en este menú.")
       + buttons(PASTE))
OUTSIDE = (AUTO_ASK + card(f'<div class="ct">{ic("shield", ACCENT, 17)}<b>Buscando en wikis</b><span class="grow"></span><span class="small secondary">8 de 8</span></div>'
                           + f'<div class="wk-list">{req("ok", "Página", "Lifeline/Voice lines", "14 secc.")}{req("ok", "Página", "Lifeline/Quips", "3 secc.")}'
                           + req("ask", "Página", "Lifeline", "la 9.ª") + '</div>'
                           + '<div class="cs">Esta petición pasa de las 8 de una plantilla. ¿La hago?</div>'
                           + buttons(btn("No, escribe el borrador ya", "compact"), btn("Leer «Lifeline»", "compact primary", "page")), "as-ask"))
DRAFT_ROWS = "".join(f'<div class="as-row">{CHECK}<b>{n}</b><span class="d">{d}</span>{ic("chevr", SECONDARY, 14)}</div>' for n, d in [
    ("character select", "El hablante se presenta o anuncia que entra en la partida."), ("kills", "El hablante celebra haber eliminado a un rival."),
    ("knocked down", "El hablante avisa de que ha caído y pide ayuda."), ("revive", "El hablante levanta a un compañero caído o le da las gracias.")])
DRAFT = card(f'<div class="ct">{ic("tag", ACCENT, 17)}<b>Apex Legends</b><span class="tag draft">Borrador</span><span class="grow"></span><span class="small secondary">16 marcadas</span></div>'
             + f'<div class="as-rows">{DRAFT_ROWS}<div class="as-more">12 más abajo</div></div>'
             + f'<div class="wk-from">{ic("page", MUTED, 13)}De <span class="link">Conduit/Voice lines</span> y <span class="link">Lifeline/Voice lines</span> · {WIKI} · {LICENCE}</div>'
             + buttons(btn("Descartar", "compact"), btn("Crear plantilla con 16", "compact primary")), "as-ask")
FROM = it("Sale un borrador con 16 categorías de las dos páginas. Debajo queda de dónde viene, con su licencia.") + DRAFT
body = ('<div class="page-title"><h1>220 · Común</h1><span class="secondary">una wiki que no deja leer, Internet desactivado, algo que se sale de las reglas, y el borrador con sus páginas</span></div>'
        '<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:12px;flex:1;min-height:0">'
        + mini("Una wiki que no deja leer", REFUSED) + mini("Internet desactivado, con el menú", OFF, composer(over=MENU)) + mini("Algo se sale de las reglas", OUTSIDE, composer(mode=mode_button() + INTERNET_AUTO))
        + mini("El borrador, con sus páginas", FROM) + "</div>")
STYLES = "".join(re.findall(r"<style>.*?</style>", CATEGORIES, re.S))
shell("220-comun", STYLES + f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>', "", tip="Una wiki que no deja leer no se intenta de otra forma: su texto se puede pegar.", **GLOBAL)
