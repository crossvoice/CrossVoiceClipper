"""Builds sheet 222 of M7.3 («The assistant looks for itself», D276): what the assistant shows while the model looks things up in my project by itself, with its
tools, and checks its answer against what it looked at, and what stays once it has answered. Sheets 211–213 drew this before M6.2; 222 draws it on M6.2's panel,
next to 221 A, which I chose for the wikis. The panel, the styles and the helpers come from M6.2's build.py, which takes them from the 194–210 sheets. The
project, its files, characters and counts are made up."""
from pathlib import Path
import re

HERE = Path(__file__).resolve().parent
DESIGN = HERE.parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)

M62 = DESIGN / "m62-wikis-20261222" / "build.py"
scope = {"__file__": str(M62), "__name__": "sheets"}
exec(compile(M62.read_text(encoding="utf-8").split("# ================================================================= 217 ")[0], str(M62), "exec"), scope)
scope["AS"]["OUT"] = OUT
g = scope
ic, btn, me, it, card, composer, mode_button = (g[k] for k in ("ic", "btn", "me", "it", "card", "composer", "mode_button"))
ACCENT, SECONDARY, MUTED, OK = (g[k] for k in ("ACCENT", "SECONDARY", "MUTED", "OK"))
shell, panel, CATEGORIES = (g[k] for k in ("shell", "panel", "CATEGORIES"))
PROJECT = dict(active="projects", status="CrossVoice Clipper · Mi serie")

ASK = me("¿quién tiene más clips publicados en la temporada 2? ¿y en qué categoría?")
ANSWER = it("En la temporada 2 quien más clips publicados tiene es <b>Nora</b>: 46 de los 98. Donde más tiene es en <b>saludo</b> (12), seguida de <b>gracias</b> (9).")


def look(state, kind, words, result):
    mark = {"ok": ic("check", OK, 15, 2.4), "now": '<span class="as-spin"></span>'}[state]
    return f'<div class="wk-req {state}">{mark}<span class="k">{kind}</span><span class="w">{words}</span><span class="r">{result}</span></div>'


# Each look in Clipper's words, from what it read (the tables of a query, the file, the guide's search), and what it found by Clipper's count: never the query itself.
LOOKS = (look("ok", "Consulta", "Clips, personajes y archivos", "14 filas") + look("ok", "Consulta", "La plantilla y sus categorías", "18 filas")
         + look("ok", "Consulta", "Clips, personajes y categorías", "11 filas"))
CHECKING = look("now", "Comprueba", "lo que ha escrito, con lo que ha mirado", "pensando…")
FOOT = '<div class="cn">Solo lee: no cambia nada de tu proyecto. Antes de enseñarte la respuesta la comprueba con lo que ha mirado y quita lo que no sale de ahí.</div>'


def mini(title, messages, comp=""):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp or composer(), width=520)}</div>'


def sheet(name, title, under, during, done, tip):
    body = (f'<div class="page-title"><h1>{title}</h1><span class="secondary">{under}</span></div>'
            '<div style="display:grid;grid-template-columns:repeat(2,1fr);gap:16px;flex:1;min-height:0">'
            + mini("Mientras mira tu proyecto", during, composer(mode=mode_button())) + mini("Cuando ha respondido", done) + "</div>")
    styles = "".join(re.findall(r"<style>.*?</style>", CATEGORIES, re.S))
    styles += "<style>.as-mini .wk-list .wk-req { grid-template-columns:18px 76px minmax(0,1fr) auto; gap:10px; }</style>"
    # The panel opened on a project's page: its scope is the project.
    body = body.replace("Todo Clipper", "Mi serie")
    shell(name, styles + f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>', "", tip=tip, **PROJECT)


# ================================================================= 222 A · the list of looks, as 221 A
A_DURING = card(f'<div class="ct">{ic("search", ACCENT, 17)}<b>Mirando tu proyecto</b><span class="grow"></span><span class="link">{ic("stop", ACCENT, 13)}Parar</span></div>'
                + '<div class="wk-meter">3 de 30 consultas<span class="bar"><i style="width:10%"></i></span></div>'
                + f'<div class="wk-list">{LOOKS}{CHECKING}</div>' + FOOT, "as-ask")
A_DONE = ANSWER + card(f'<div class="ct">{ic("search", MUTED, 15)}<span class="secondary">Lo que ha mirado · 3 consultas</span></div><div class="wk-list">{LOOKS}</div>', "")
sheet("222-mirando-A-la-lista-de-consultas", "222 A · La lista de consultas",
      "cada consulta en una fila mientras la hace, con lo que encontró y «Parar», y una última mientras comprueba la respuesta; al acabar, la respuesta y la lista debajo",
      ASK + A_DURING, ASK + A_DONE, "Lo mismo que la lista de peticiones de las wikis (221 A), con las consultas a tu proyecto.")

# ================================================================= 222 B · one line of what it is doing, the looks folded
B_LINE = card(f'<div class="ct"><span class="as-spin"></span><b>Consultando clips, personajes y categorías</b><span class="grow"></span><span class="link">{ic("stop", ACCENT, 13)}Parar</span></div>'
              + '<div class="cs">3 consultas de 30</div>'
              + f'<div class="wk-from" style="border-top:0;padding-top:0">{ic("chevr", SECONDARY, 13)}<span class="link">Ver las 3 consultas</span></div>', "as-ask")
B_DONE = ANSWER + f'<div class="wk-from">{ic("chevr", ACCENT, 12)}<span class="link">Lo que ha mirado · 3 consultas</span></div>'
sheet("222-mirando-B-una-linea", "222 B · Una línea de lo que hace",
      "solo lo que está haciendo ahora («Comprobando la respuesta» al final), con «Parar»; las consultas, plegadas; al acabar, la respuesta con las consultas plegadas al pie",
      ASK + B_LINE, ASK + B_DONE, "Las consultas se pueden desplegar en cualquier momento.")

# ================================================================= 222 C · nothing new: as the panel is today
C_WAIT = f'<div class="as-wait"><span class="as-spin"></span>Pensando…<span class="grow"></span><span class="link">Parar</span></div>'
sheet("222-mirando-C-como-hoy", "222 C · Como hoy",
      "el panel no cambia: «Pensando…» con «Parar» hasta que la respuesta está comprobada, y luego la respuesta sola, sin lo que ha mirado",
      ASK + C_WAIT, ASK + ANSWER, "Una respuesta tarda unos segundos, a veces medio minuto o más, sin ver qué hace.")
