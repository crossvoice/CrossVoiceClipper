"""Builds the sheets of D283 («Templates and questions beyond Clipper's wikis»): what changes on screen when a template's search may go further than Clipper's
list of wikis, in an order of preference, and only with my permission. 233: the question to widen when a level finds nothing, and the one when the requests
run out. 234: Modelos, with the request limit beside the language model's extra memory. 235: how a search and a page of each level show in the list of requests. 236: an
answer to a question about wikis and lines, not a template. The panel, its pieces and Categorías come from M6.2's build.py (and so from the 194–210 sheets);
Modelos comes from M1's build.py (172 A, with 202 A's extra memory). The games, wikis and pages are real; counts and times are made up."""
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
DESIGN = HERE.parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)

M62 = DESIGN / "m62-wikis-20261222" / "build.py"
g = {"__file__": str(M62), "__name__": "sheets"}
exec(compile(M62.read_text(encoding="utf-8").split("# ================================================================= 217 ")[0], str(M62), "exec"), g)
g["AS"]["OUT"] = OUT
ic, btn, me, it, card, composer, mode_button = (g[k] for k in ("ic", "btn", "me", "it", "card", "composer", "mode_button"))
ACCENT, SECONDARY, MUTED, OK, WARN, TEXT = (g[k] for k in ("ACCENT", "SECONDARY", "MUTED", "OK", "WARN", "TEXT"))
shell, panel, buttons, CATEGORIES, GLOBAL, INTERNET_AUTO = (g[k] for k in ("shell", "panel", "buttons", "CATEGORIES", "GLOBAL", "INTERNET_AUTO"))
P = g["P"]
P["steps"] = '<path d="M4 18h5v-5h5V8h6"/>'

STYLES = "".join(re.findall(r"<style>.*?</style>", CATEGORIES, re.S)) + f"""<style>
.as-mini .wk-list .wk-req {{ grid-template-columns:18px 138px minmax(0,1fr) auto; gap:9px; }}
.as-mini .wk-list .wk-req .k {{ white-space:nowrap; }}
.as-mini .wk-list.plain .wk-req {{ grid-template-columns:18px 64px minmax(0,1fr) auto; }}
.wk-level {{ display:flex; align-items:center; gap:8px; padding:6px 11px; font-size:11.5px; letter-spacing:.04em; color:{ACCENT}; background:#101a26; border-bottom:1px solid #232328; }}
.wk-level .grow {{ flex:1; height:1px; background:#24384d; }}
.wk-site-h {{ display:flex; align-items:center; gap:8px; padding:7px 11px 3px; font-size:12px; color:{SECONDARY}; }}
.wk-site-h b {{ color:{TEXT}; font-weight:600; font-size:12.5px; }}
.wk-badge {{ display:inline-block; font-size:10.5px; letter-spacing:.03em; padding:1px 6px; border-radius:5px; margin-right:6px; border:1px solid; vertical-align:1px; }}
.wk-badge.bw-wiki {{ color:{ACCENT}; border-color:#2b5a8a; background:#132334; }}
.wk-badge.bw-page {{ color:#c9a6ff; border-color:#5b3f86; background:#1e1630; }}
.wk-badge.bw-steam {{ color:#7ee0b0; border-color:#2f5e45; background:#101a15; }}
.wk-q {{ border-top:1px solid #2c2c31; padding-top:10px; display:flex; flex-direction:column; gap:8px; }}
.wk-q b {{ font-weight:600; }}
.wk-scope {{ display:flex; flex-direction:column; gap:6px; }}
.wk-scope label {{ display:grid; grid-template-columns:18px minmax(0,1fr); gap:9px; align-items:start; padding:8px 10px; border:1px solid var(--border); border-radius:7px; font-size:13px; }}
.wk-scope label.on {{ border-color:#2b5a8a; background:#132334; }}
.wk-scope .dot {{ width:14px; height:14px; border-radius:50%; border:1.6px solid {SECONDARY}; margin-top:2px; }}
.wk-scope .on .dot {{ border-color:{ACCENT}; box-shadow:inset 0 0 0 3px #132334, inset 0 0 0 8px {ACCENT}; }}
.wk-scope .cs {{ margin-top:2px; }}
.wk-games {{ display:flex; flex-direction:column; border:1px solid var(--border); border-radius:7px; background:var(--surface); }}
.wk-game {{ display:grid; grid-template-columns:minmax(0,1fr) auto; gap:10px; align-items:center; padding:7px 11px; border-bottom:1px solid #232328; font-size:13px; }}
.wk-game:last-child {{ border-bottom:0; }}
.wk-game em {{ display:block; font-style:normal; font-size:12px; color:{MUTED}; }}
.wk-chips {{ display:flex; flex-wrap:wrap; gap:6px; }}
.wk-chips .btn {{ font-size:12.5px; }}
</style>"""


def req(state, kind, words, result, under="", badge=""):
    mark = {"ok": ic("check", OK, 15, 2.4), "now": '<span class="as-spin"></span>', "no": ic("alert", WARN, 15), "none": ic("x", MUTED, 14)}[state]
    u = f"<em>{under}</em>" if under else ""
    b = f'<span class="wk-badge {badge[0]}">{badge[1]}</span>' if badge else ""
    return f'<div class="wk-req {state}">{mark}<span class="k">{b}{kind}</span><span class="w">{words}{u}</span><span class="r">{result}</span></div>'


def mini(title, messages, comp=""):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp or composer(), width=780)}</div>'


def sheet(name, title, under, columns, tip):
    body = (f'<div class="page-title"><h1>{title}</h1><span class="secondary">{under}</span></div>'
            f'<div style="display:grid;grid-template-columns:repeat({len(columns)},1fr);gap:16px;flex:1;min-height:0">' + "".join(columns) + "</div>")
    shell(name, STYLES + f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>', "", tip=tip, **GLOBAL)


AUTO = composer(mode=mode_button() + INTERNET_AUTO)
PASTE = btn("Pegar el texto", "compact primary", "paste")
OPEN = btn("Abrir en el navegador", "compact", "external")
STOP = f'<span class="link">{ic("stop", ACCENT, 13)}Parar</span>'
FANDOM_NO = "sus normas no dejan que un programa la lea"
MORDHAU = me("me puedes crear una nueva categoría llamada Mordhau game únicamente con los dialogos de voz que se proporcionan en ese mítico juego?")
IT = it("Lo busco en las wikis y te dejo el borrador para revisar. Solo salen las palabras de las búsquedas y los nombres de las páginas; nada de tus proyectos.")
WIKI_ROWS = (req("none", "Búsqueda", "«Mordhau voice lines»", "no existe", "mordhau.wiki.gg")
             + req("ok", "Búsqueda", "«Mordhau voice lines»", "1 página", "en.wikipedia.org")
             + req("ok", "Página", "Mordhau (video game)", "leída entera", "en.wikipedia.org")
             + req("no", "Búsqueda", "«voice lines»", "no se ha enviado", "mordhau.fandom.com"))


def list_card(rows, count, extra="", going=True, where="en wikis"):
    head = f'<div class="ct">{ic("shield", ACCENT, 17)}<b>{"Buscando" if going else "Búsqueda"} {where}</b><span class="grow"></span>{STOP if going else ""}</div>'
    return card(head + f'<div class="wk-meter">{count} de 30 peticiones<span class="bar"><i style="width:{count * 100 // 30}%"></i></span></div>'
                + f'<div class="wk-list">{rows}</div>{extra}', "as-ask")


WIDEN_NOTE = '<div class="cn">Saldrían solo las palabras de la búsqueda, a Steam, y la dirección de cada página que lea, con el nombre de Clipper. Nada de tus proyectos.</div>'
BROWSER = btn("Buscar en el navegador", "compact", "search")
LIMIT_ROWS = (req("ok", "Ficha", "«Escape from Tarkov»", "2 wikis", "wikidata.org", ("bw-wiki", "Wiki"))
              + req("no", "Búsqueda", "«scav voice lines»", "no se ha enviado", "escapefromtarkov.fandom.com", ("bw-wiki", "Wiki"))
              + req("ok", "Búsqueda", "«scav voice lines»", "12 guías", "Steam · guías", ("bw-steam", "Steam"))
              + req("ok", "Página", "Scav voice lines - Steam Community", "2 de 3 partes", "steamcommunity.com", ("bw-steam", "Steam"))
              + req("ok", "Búsqueda", "«scav quotes»", "7 guías", "Steam · guías", ("bw-steam", "Steam")))
LIMIT_Q = (f'<div class="wk-q"><b>He hecho 30 peticiones sin terminar. ¿Sigo?</b>'
           f'<div class="cs">Con lo leído hasta ahora puedo escribir el borrador. Si sigo, haré como mucho 30 más; el límite se cambia en Modelos.</div>'
           + buttons(btn("Escribe con lo leído", "compact"), btn("Sigue, 30 más", "compact primary", "arrow")) + "</div>")
TARKOV = me("plantilla con las frases de los scavs de escape from tarkov")
NOWHERE = (it("Tampoco las he encontrado en Steam. Puedes buscarlas tú en tu navegador, con la búsqueda ya escrita, y pegar aquí el texto de la página que elijas.")
           + buttons(BROWSER, PASTE))

# ================================================================= 233 A · the question inside the list
A_WIDEN = (f'<div class="wk-q"><b>No están en las wikis que puedo leer. ¿Busco en las guías de Steam y otras páginas?</b>{WIDEN_NOTE}'
           + buttons(btn("No, pegaré el texto", "compact"), btn("Buscar en otras páginas", "compact primary", "globe")) + "</div>")
sheet("233-ampliar-A-pregunta-en-la-lista", "233 A · La pregunta, en la lista",
      "cuando las wikis no tienen las frases, la lista de peticiones acaba con la pregunta de seguir a otras páginas; igual cuando se acaban las peticiones",
      [mini("Las wikis no tienen sus frases", MORDHAU + IT + list_card(WIKI_ROWS, 4, A_WIDEN), AUTO),
       mini("Se han acabado las peticiones", TARKOV + list_card(LIMIT_ROWS, 30, LIMIT_Q, where="en internet"), AUTO)],
      "La lista se detiene en la pregunta: nada sale hasta que eliges. «Revisión automática» también pregunta antes de ampliar.")

# ================================================================= 233 B · an answer with its buttons, under the list
B_DONE = (MORDHAU + IT + list_card(WIKI_ROWS, 4, going=False)
          + it("No están en las wikis que puedo leer. Parecen estar en <b>mordhau.fandom.com</b>, cuyas normas no dejan que un programa la lea. Puedo buscarlas en las guías de Steam, "
               "o puedes buscarlas tú en tu navegador y pegar el texto.")
          + buttons(OPEN, BROWSER, btn("Buscar en Steam", "compact primary", "globe")) + WIDEN_NOTE)
B_LIMIT = (TARKOV + list_card(LIMIT_ROWS, 30, going=False, where="en internet")
           + it("He hecho las 30 peticiones de esta plantilla sin terminar. Puedo escribir el borrador con lo leído, o seguir con 30 más.")
           + buttons(btn("Escribe con lo leído", "compact"), btn("Sigue, 30 más", "compact primary", "arrow")))
sheet("233-ampliar-B-respuesta-con-botones", "233 B · Una respuesta con sus botones",
      "la lista acaba; debajo, lo que ha pasado dicho en una frase, con «Abrir», «Buscar en el navegador» y «Buscar en Steam» a la vez",
      [mini("Las wikis no tienen sus frases", B_DONE), mini("Se han acabado las peticiones", B_LIMIT)],
      "Las salidas juntas: abrir la wiki que no deja leer, buscar yo en mi navegador o que Clipper busque en Steam.")

# ================================================================= 233 C · how far, asked once at the start
SCOPE = ('<div class="wk-scope">'
         + f'<label><span class="dot"></span><div><b>Solo en wikis</b><div class="cs">Wikipedia, wiki.gg y otras wikis que dejan leer a un programa.</div></div></label>'
         + f'<label class="on"><span class="dot"></span><div><b>Wikis y, si no están, otras páginas</b><div class="cs">Guías de Steam y páginas que enlacen las wikis, si dejan leer a un programa.</div></div></label></div>')
C_ASK = card(f'<div class="ct">{ic("globe", ACCENT, 17)}<b>¿Hasta dónde lo busco?</b></div>{SCOPE}'
             + '<div class="cn">Solo saldrían las palabras de las búsquedas y las direcciones de las páginas, con el nombre de Clipper; nada de tus proyectos.</div>'
             + buttons(btn("No buscar", "compact"), btn("Buscar", "compact primary", "search")), "as-ask")
sheet("233-ampliar-C-hasta-donde-al-empezar", "233 C · Hasta dónde, al empezar",
      "la pregunta de cada plantilla dice también hasta dónde puede llegar; así no vuelve a preguntar a mitad, salvo si se acaban las peticiones",
      [mini("Al empezar, con «Preguntar cada vez»", MORDHAU + it("Puedo buscarlo en internet.") + C_ASK),
       mini("Se han acabado las peticiones", TARKOV + list_card(LIMIT_ROWS, 30, LIMIT_Q, where="en internet"), AUTO)],
      "Lo elegido vale para esta plantilla; «Revisión automática» se queda en las wikis y pregunta antes de ir más lejos.")

# ================================================================= 235 · how each level shows in the list
STEAM_PAGE = "Mordhau - All Voice Lines Transcription"
ROWS_FLAT = (req("ok", "Ficha", "«Mordhau»", "1 wiki: mordhau.fandom.com", "wikidata.org", ("bw-wiki", "Wiki"))
             + req("no", "Búsqueda", "«voice lines»", "no se ha enviado", "mordhau.fandom.com", ("bw-wiki", "Wiki"))
             + req("ok", "Búsqueda", "«voice lines»", "30 guías", "Steam · guías de MORDHAU", ("bw-steam", "Steam"))
             + req("ok", "Página", STEAM_PAGE, "leída entera", "steamcommunity.com", ("bw-steam", "Steam"))
             + req("no", "Página", "r/Mordhau · voice lines", FANDOM_NO, "reddit.com", ("bw-page", "Web"))
             + req("now", "Página", "Voice packs", "leyendo…", "mordhau.com", ("bw-page", "Web")))
DONE_FLAT = ROWS_FLAT.replace("leyendo…", "leída entera").replace('wk-req now', 'wk-req ok').replace('<span class="as-spin"></span>', ic("check", OK, 15, 2.4))
sheet("235-lista-A-una-marca-por-nivel", "235 A · Una marca por nivel",
      "la misma lista de 221 A; cada fila lleva una marca de dónde viene: una wiki, Steam o una página de la web",
      [mini("Mientras busca más lejos", MORDHAU + list_card(ROWS_FLAT, 6, where="en internet"), AUTO),
       mini("Cuando ha terminado", MORDHAU + list_card(DONE_FLAT, 6, going=False, where="en internet")
            + it("Leí una guía de Steam con todas sus frases: sale un borrador con 18 categorías. Reddit no deja que un programa la lea: ábrela si quieres pegar el texto.")
            + buttons(OPEN, PASTE))],
      "Lo que no se ha enviado sale en amarillo con el motivo; nunca se intenta de otra forma.")

ROWS_LEVELS = ('<div class="wk-level">1 · WIKIS<span class="grow"></span></div>'
               + req("ok", "Ficha", "«Mordhau»", "1 wiki: mordhau.fandom.com", "wikidata.org")
               + req("no", "Búsqueda", "«voice lines»", "no se ha enviado", "mordhau.fandom.com")
               + '<div class="wk-level">2 · OTRAS PÁGINAS, CON TU PERMISO<span class="grow"></span></div>'
               + req("ok", "Búsqueda", "«voice lines»", "30 guías", "Steam · guías de MORDHAU")
               + req("ok", "Página", STEAM_PAGE, "leída entera", "steamcommunity.com")
               + req("no", "Página", "r/Mordhau · voice lines", FANDOM_NO, "reddit.com"))
sheet("235-lista-B-por-niveles", "235 B · Por niveles",
      "la lista se parte en niveles: cuando doy permiso para ir más lejos empieza un tramo con su título",
      [mini("Mientras busca más lejos", MORDHAU + list_card(ROWS_LEVELS + req("now", "Página", "Voice packs", "leyendo…", "mordhau.com"), 6, where="en internet"), AUTO),
       mini("Cuando no lo encuentra en ningún sitio", TARKOV + list_card(
           '<div class="wk-level">1 · WIKIS<span class="grow"></span></div>' + req("ok", "Ficha", "«Escape from Tarkov»", "2 wikis", "wikidata.org")
           + req("no", "Búsqueda", "«scav voice lines»", "no se ha enviado", "escapefromtarkov.fandom.com")
           + '<div class="wk-level">2 · OTRAS PÁGINAS, CON TU PERMISO<span class="grow"></span></div>'
           + req("ok", "Búsqueda", "«scav voice lines»", "0 guías", "Steam · guías de Escape from Tarkov"), 4, going=False, where="en internet") + NOWHERE)],
      "El tramo nuevo dice que salió con mi permiso. Si no está en ningún sitio, «Buscar en el navegador» abre mi navegador con la búsqueda escrita.")


def site_group(host, note, rows):
    return f'<div class="wk-site-h">{ic("globe", SECONDARY, 13)}<b>{host}</b><span>· {note}</span></div>' + rows


ROWS_SITES = (site_group("wikidata.org", "dónde están las wikis del juego", req("ok", "Ficha", "«Mordhau»", "1 wiki: mordhau.fandom.com"))
              + site_group("mordhau.fandom.com", "wiki · " + FANDOM_NO, req("no", "Búsqueda", "«voice lines»", "no se ha enviado"))
              + site_group("steamcommunity.com", "guías de Steam", req("ok", "Búsqueda", "«voice lines»", "30 guías") + req("ok", "Página", STEAM_PAGE, "leída entera")))
sheet("235-lista-C-por-sitio", "235 C · Por sitio",
      "las peticiones van bajo el sitio al que salen, con lo que es ese sitio; lo que un sitio no deja, en su cabecera",
      [mini("Mientras busca más lejos", MORDHAU + list_card(ROWS_SITES + req("now", "Página", "Voice packs", "leyendo…", "mordhau.com"), 5, where="en internet"), AUTO),
       mini("Cuando ha terminado", MORDHAU + list_card(ROWS_SITES, 4, going=False, where="en internet") + it("Leí una guía de Steam con todas sus frases. Sale un borrador con 18 categorías."))],
      "Se ve de un vistazo a qué sitios ha salido algo.")

# ================================================================= 236 · an answer to a question, not a template
QUESTION = me("qué juegos tienen líneas de voz que podamos utilizar?")
GAMES = [("Apex Legends", "apexlegends.wiki.gg", "una página de frases por leyenda"), ("Deep Rock Galactic", "deeprockgalactic.wiki.gg", "frases de los enanos y de la misión"),
         ("Marvel Rivals", "marvelrivals.wiki.gg", "frases por héroe"), ("Dead by Daylight", "deadbydaylight.wiki.gg", "frases de supervivientes y asesinos"),
         ("ULTRAKILL", "ultrakill.wiki.gg", "frases de los jefes")]
Q_ROWS = (req("ok", "Búsqueda", "«voice lines»", "10 páginas", "apexlegends.wiki.gg") + req("ok", "Búsqueda", "«voice lines»", "10 páginas", "deeprockgalactic.wiki.gg")
          + req("ok", "Búsqueda", "«voice lines»", "4 páginas", "marvelrivals.wiki.gg") + req("ok", "Búsqueda", "«voice lines»", "10 páginas", "deadbydaylight.wiki.gg"))
A_GAMES = '<div class="wk-games">' + "".join(f'<div class="wk-game"><div><b>{n}</b><em>{h} · {w}</em></div><span class="link">{ic("external", ACCENT, 12)}Ver</span></div>' for n, h, w in GAMES) + "</div>"
A_ANSWER = (QUESTION + list_card(Q_ROWS, 7, going=False)
            + it("Estos juegos tienen sus frases de voz en wikis que puedo leer, así que puedo hacerte la plantilla de cualquiera:") + A_GAMES
            + '<div class="wk-chips">' + "".join(btn(f"Plantilla de {n}", "compact") for n, _, _ in GAMES[:3]) + "</div>")
B_ANSWER = (QUESTION + list_card(Q_ROWS, 7, going=False)
            + it('Tienen frases de voz en sus wikis, y puedo leerlas: <span class="link">Apex Legends</span>, <span class="link">Deep Rock Galactic</span>, '
                 '<span class="link">Marvel Rivals</span>, <span class="link">Dead by Daylight</span> y <span class="link">ULTRAKILL</span>. Otros, como Mordhau o Team Fortress 2, '
                 'las tienen en wikis que no dejan leer a un programa: de esos tendrías que pegar el texto. ¿Te hago la plantilla de alguno?'))
ASK_Q = card(f'<div class="ct">{ic("globe", ACCENT, 17)}<b>¿Lo busco en las wikis?</b></div>'
             + '<div class="cn">Solo saldrían las palabras de las búsquedas y los nombres de las páginas, con el nombre de Clipper y su página; nada de tus proyectos ni de tu equipo.</div>'
             + buttons(btn("No buscar", "compact"), btn("Buscar", "compact primary", "search")), "as-ask")
sheet("236-pregunta-A-lista-con-plantillas", "236 A · Una lista, con sus plantillas",
      "una pregunta sobre qué hay en las wikis se contesta con lo encontrado: los juegos con su wiki y un botón para hacer la plantilla de cada uno",
      [mini("La pregunta, con «Preguntar cada vez»", QUESTION + it("Puedo buscarlo en las wikis que Clipper puede leer.") + ASK_Q), mini("La respuesta", A_ANSWER)],
      "La pregunta de antes ya no dice «para esta plantilla»: vale para una plantilla y para una pregunta.")
sheet("236-pregunta-B-respuesta-corta", "236 B · Una respuesta corta",
      "la misma respuesta en un párrafo, con cada juego enlazado a su página y la plantilla ofrecida al final; la pido escribiendo",
      [mini("La pregunta, con «Preguntar cada vez»", QUESTION + it("Puedo buscarlo en las wikis que Clipper puede leer.") + ASK_Q), mini("La respuesta", B_ANSWER)],
      "Lo que dice viene de lo que ha leído; los enlaces llevan a las páginas encontradas.")

# ================================================================= 234 · Modelos: the request limit, with the language model (as 202 A's extra memory)
M1 = DESIGN / "m1-recommended-model-20261217" / "build.py"
source = M1.read_text(encoding="utf-8")
m1 = {"__file__": str(HERE / "build.py"), "__name__": "m1"}
exec(compile(source[:source.rindex("\nfor build in (")], "m1", "exec"), m1)
m1["P"]["steps"] = P["steps"]

MEMORY = ("Más memoria: clasifica un poco más rápido. Menos memoria: deja más RAM libre para otros programas.")
LIMIT = ("Cuántas peticiones a internet hace como mucho el asistente para una plantilla o una pregunta antes de preguntarte si sigue: "
         "búsquedas y páginas de wikis, de Steam y de la web. Mínimo 30.")


def scale(values, chosen, note):
    steps = "".join(f'<span class="on">{v}</span>' if v == chosen else f"<span>{v}</span>" for v in values)
    return (f'<div style="width:440px;flex:none"><div class="scale">{steps}</div>'
            f'<div class="small muted" style="margin-top:6px;text-align:right">{note}</div></div>')


def line(icon, title, text, control, new=False):
    mark = " " + m1["pill"]("Nuevo", "info") if new else ""
    return (f'<div class="spread" style="gap:30px;border-top:1px solid #2b3f57;margin-top:14px;padding-top:12px">'
            f'<div class="row" style="gap:14px;flex:1">{m1["ic"](icon, m1["ACCENT"], 20)}<div><div style="font-weight:600">{title}{mark}</div>'
            f'<div class="small secondary" style="margin-top:3px;max-width:640px">{text}</div></div></div>{control}</div>')


def models(name, tip, band):
    strip = m1["strip"](f'{m1["Q4"]} · UD-IQ2_M', band=band)
    b4 = m1["llm_card"](m1["B4"], desc=m1["B4_DESC"], file=m1["B4_FILE"], gpu=m1["B4_GPU"], bottom=m1["USE_BOTTOM"])
    q4 = m1["llm_card"](m1["Q4"], on=True, recommended=True, desc=m1["Q4_DESC"], file=m1["Q4_FILE"], gpu=m1["Q4_GPU"], bottom=m1["ACTIVE_BOTTOM"])
    m1["page"](name, m1["models_body"](strip, m1["llm_section"](q4 + b4 + m1["import_tile"]())), active="models", status="CrossVoice Clipper · Gestión global", tip=tip)


MEMORY_LINE = line("chip", "Memoria extra", MEMORY, scale(["Nada", "1 GB", "2 GB", "4 GB", "8 GB"], "1 GB", "Recomendado: 1 GB"))
models("234-modelos-A-numero", "A: en la franja del modelo activo, bajo la memoria extra: el límite como número, 30 o más, con «Sin límite» al lado.",
       MEMORY_LINE + line("steps", "Peticiones a internet", LIMIT,
                          f'<div class="row" style="width:440px;flex:none;justify-content:flex-end;gap:10px"><div class="field" style="width:80px">30</div>'
                          f'<span class="small">Sin límite</span><span class="toggle off"></span></div>', new=True))
models("234-modelos-B-escala", "B: en la franja del modelo activo, bajo la memoria extra y con sus mismos pasos: 30, 50, 100, 200 o «Sin límite».",
       MEMORY_LINE + line("steps", "Peticiones a internet", LIMIT, scale(["30", "50", "100", "200", "Sin límite"], "30", "Al llegar, pregunta si sigue"), new=True))
