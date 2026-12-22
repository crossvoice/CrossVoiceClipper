"""Builds sheet 221 of M6.2's rework («A template from the wikis, the model with tools»): what the assistant shows while the model searches and reads the wikis by
itself, and when it has written the draft. There are no sections to mark and no «Leer» any more: the model reads each page whole and chooses. The question
for the template (D273), «Pegar el texto» and the rest of 220 do not change. The panel, the styles and the helpers come from M6.2's build.py, which takes them
from the 194–210 sheets, so the sets look the same. The wiki, its pages and their situations are real (Apex Legends Wiki on wiki.gg); counts and times are made up."""
from pathlib import Path

HERE = Path(__file__).resolve().parent
DESIGN = HERE.parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)

M62 = DESIGN / "m62-wikis-20261222" / "build.py"
scope = {"__file__": str(M62), "__name__": "sheets"}
exec(compile(M62.read_text(encoding="utf-8").split("# ================================================================= 217 ")[0], str(M62), "exec"), scope)
scope["AS"]["OUT"] = OUT
g = scope
ic, btn, pill, me, it, card, composer, mode_button = (g[k] for k in ("ic", "btn", "pill", "me", "it", "card", "composer", "mode_button"))
ACCENT, SECONDARY, MUTED, OK, WARN = (g[k] for k in ("ACCENT", "SECONDARY", "MUTED", "OK", "WARN"))
shell, panel, buttons, CHECK, CATEGORIES, GLOBAL, INTERNET_AUTO = (g[k] for k in ("shell", "panel", "buttons", "CHECK", "CATEGORIES", "GLOBAL", "INTERNET_AUTO"))
SITE, WIKI, LICENCE = "apexlegends.wiki.gg", "Apex Legends Wiki", "CC BY-NC-SA 4.0"

ASK = me("hazme una plantilla con las frases de octane de apex legends")
IT = it("Lo busco en las wikis y te dejo el borrador para revisar. Solo salen las palabras de las búsquedas y los nombres de las páginas; nada de tus proyectos.")


def req(state, kind, words, result, under=""):
    mark = {"ok": ic("check", OK, 15, 2.4), "now": '<span class="as-spin"></span>', "no": ic("alert", WARN, 15)}[state]
    u = f"<em>{under}</em>" if under else ""
    return f'<div class="wk-req {state}">{mark}<span class="k">{kind}</span><span class="w">{words}{u}</span><span class="r">{result}</span></div>'


REQS = (req("ok", "Búsqueda", "«Octane voice lines»", "10 páginas", SITE) + req("ok", "Página", "Octane/Voice lines", "leída entera", SITE)
        + req("ok", "Búsqueda", "«Octane quips»", "8 páginas", SITE))
THINKING = req("now", "Escribe", "el borrador con lo que ha leído", "pensando…")
DRAFT_ROWS = "".join(f'<div class="as-row">{CHECK}<b>{n}</b><span class="d">{d}</span>{ic("chevr", SECONDARY, 14)}</div>' for n, d in [
    ("Selección de personaje", "Presume de velocidad al elegirlo y promete no parar quieto."), ("Intro", "Se presenta con chulería, como quien va a batir un récord."),
    ("Bajas", "Celebra una eliminación entre risas y bromas sobre el dolor."), ("Derribado", "Se queja de estar en el suelo y pide que lo levanten ya.")])


def draft(pages):
    return card(f'<div class="ct">{ic("tag", ACCENT, 17)}<b>Octane · Apex Legends</b><span class="tag draft">Borrador</span><span class="grow"></span><span class="small secondary">13 marcadas</span></div>'
                + f'<div class="as-rows">{DRAFT_ROWS}<div class="as-more">9 más abajo</div></div>'
                + f'<div class="wk-from">{ic("page", MUTED, 13)}{pages}</div>'
                + buttons(btn("Descartar", "compact"), btn("Crear plantilla con 13", "compact primary")), "as-ask")


FROM = f'De <span class="link">Octane/Voice lines</span> · {WIKI} · {LICENCE}'


def mini(title, messages, comp=""):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp or composer(), width=520)}</div>'


def sheet(name, title, under, during, done, tip):
    body = (f'<div class="page-title"><h1>{title}</h1><span class="secondary">{under}</span></div>'
            '<div style="display:grid;grid-template-columns:repeat(2,1fr);gap:16px;flex:1;min-height:0">'
            + mini("Mientras busca y lee", during, composer(mode=mode_button() + INTERNET_AUTO)) + mini("Cuando ha terminado", done) + "</div>")
    styles = "".join(__import__("re").findall(r"<style>.*?</style>", CATEGORIES, __import__("re").S))
    styles += "<style>.as-mini .wk-list .wk-req { grid-template-columns:18px 76px minmax(0,1fr) auto; gap:10px; }</style>"
    shell(name, styles + f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>', "", tip=tip, **GLOBAL)


# ================================================================= 221 A · the list that grows, without marks or «Leer»
A_DURING = card(f'<div class="ct">{ic("shield", ACCENT, 17)}<b>Buscando en wikis</b><span class="grow"></span><span class="link">{ic("stop", ACCENT, 13)}Parar</span></div>'
                + f'<div class="wk-meter">3 de 30 peticiones<span class="bar"><i style="width:10%"></i></span></div>'
                + f'<div class="wk-list">{REQS}{THINKING}</div>'
                + '<div class="cn">Lee cada página entera y elige él las situaciones. Clipper comprueba cada petición: solo wikis de su lista y de wiki.gg, 30 por plantilla.</div>', "as-ask")
A_DONE = (it("He leído «Octane/Voice lines» en la wiki de Apex Legends. Sale un borrador con 13 categorías, una por cada situación de la página:")
          + draft(FROM) + card(f'<div class="wk-list">{REQS}</div>', ""))
sheet("221-herramientas-A-la-lista-de-peticiones", "221 A · La lista de peticiones",
      "cada petición en una fila mientras sale, sin marcar secciones ni «Leer»; al acabar, el borrador con sus páginas y la lista debajo",
      ASK + IT + A_DURING, ASK + IT + A_DONE, "«Revisión automática» acaba con el borrador de esta plantilla; la siguiente vuelve a preguntar.")

# ================================================================= 221 B · one line of what it is doing, the list folded
B_LINE = card(f'<div class="ct"><span class="as-spin"></span><b>Leyendo «Octane/Voice lines»</b><span class="grow"></span><span class="link">{ic("stop", ACCENT, 13)}Parar</span></div>'
              + f'<div class="cs">en {WIKI} · 3 peticiones de 30</div>'
              + f'<div class="wk-from" style="border-top:0;padding-top:0">{ic("chevr", SECONDARY, 13)}<span class="link">Ver las 3 peticiones</span></div>', "as-ask")
B_DONE = (it("He leído «Octane/Voice lines» en la wiki de Apex Legends. Sale un borrador con 13 categorías, una por cada situación de la página:")
          + draft(FROM + f' · <span class="link">{ic("chevr", ACCENT, 12)}3 peticiones</span>'))
sheet("221-herramientas-B-una-linea-de-estado", "221 B · Una línea de lo que hace",
      "solo lo que está haciendo ahora, con «Parar»; las peticiones, plegadas; al acabar, el borrador con sus páginas y las peticiones en su pie",
      ASK + IT + B_LINE, ASK + IT + B_DONE, "Las peticiones se pueden desplegar en cualquier momento.")
