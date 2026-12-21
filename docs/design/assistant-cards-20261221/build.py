"""Builds the assistant's sheets 203 and 204 (M8). It takes the panel, the styles and the pages behind it from the 194-200 sheets' build.py, so
both sets look the same, and writes only its own HTML."""
from pathlib import Path

HERE = Path(__file__).resolve().parent
BASE = HERE.parent / "assistant-panel-20261221"
source = (BASE / "build.py").read_text(encoding="utf-8").split("# ================================================================= 194 ")[0]
scope = {"__file__": str(BASE / "build.py"), "__name__": "sheets"}
exec(compile(source, str(BASE / "build.py"), "exec"), scope)
globals().update({k: v for k, v in scope.items() if not k.startswith("__") and k not in ("HERE", "OUT")})
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
scope["OUT"] = OUT
scope["EXTRA_CSS"] = scope["EXTRA_CSS"].replace("</style>", """
.cl { border:1px solid var(--border); border-radius:7px; background:var(--surface); overflow:hidden; }
.cr { display:grid; grid-template-columns:18px 26px minmax(0,1fr) auto; gap:10px; align-items:center; padding:6px 11px; border-bottom:1px solid #232328; font-size:13px; }
.cr:last-child { border-bottom:0; }
.cr .t { white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }
.cr .t em { display:block; font-style:normal; font-size:12px; color:#95939D; overflow:hidden; text-overflow:ellipsis; }
.cr .s { font-size:12px; color:#95939D; }
.pl { width:24px; height:24px; border-radius:50%; border:1px solid #45444c; display:inline-flex; align-items:center; justify-content:center; font-size:9px; }
.as-card.as-ok { border-color:#2f5e45; background:#101A15; }
.as-card.as-warn { border-color:#6b5a2f; }
</style>""")
shell = scope["shell"]

ASK = me("Aprueba los dudosos de Mando que son de <code>follow</code>")
CLIPS = [("Come with me if you want to live here.", "Ven conmigo si quieres vivir aquí.", "2,4 s", 1), ("Follow the river to the camp.", "Sigue el río hasta el campamento.", "1,9 s", 1),
         ("This way. Keep low.", "Por aquí. Agáchate.", "1,6 s", 1), ("Come on, kid.", "Vamos, chico.", "1,1 s", 1), ("You, with me.", "Tú, conmigo.", "1,0 s", 0),
         ("Stay behind me.", "Quédate detrás de mí.", "1,3 s", 1), ("Let's move.", "En marcha.", "0,9 s", 1)]


def row(text, translation, seconds, on):
    mark = f'<span class="check on">{ic("check", ON_ACCENT, 12, 3)}</span>' if on else '<span class="check"></span>'
    return f'<div class="cr">{mark}<span class="pl">▶</span><span class="t">«{text}»<em>{translation}</em></span><span class="s">{seconds}</span></div>'


def buttons(*items):
    return f'<div class="row" style="justify-content:flex-end;gap:8px">{"".join(items)}</div>'


# ================================================================= 203 · clips to approve, the list in front
A = card(f'<div class="ct">{ic("hand", ACCENT, 17)}<b>Aprobar 7 clips dudosos</b></div><div class="cs">De Mando, en <code>follow</code>. Escúchalos aquí y quita los que no.</div>'
         f'<div class="cl">{"".join(row(*c) for c in CLIPS)}</div><div class="cn">Se puede deshacer.</div>'
         + buttons(btn("Cancelar", "compact"), btn("Aprobar 6", "compact primary")), "as-ask")
shell("203-lista-de-clips-A-en-la-tarjeta", LIBRARY, panel(ASK + it("Son estos. Yo no los he oído: decides tú.") + A), tip="▶ escucha un clip sin salir del asistente.")
B = card(f'<div class="ct">{ic("hand", ACCENT, 17)}<b>Aprobar 7 clips dudosos</b></div><div class="cs">De Mando, en <code>follow</code>. Los tienes a la izquierda, filtrados en la Biblioteca: escúchalos allí.</div>'
         f'<div class="row" style="gap:16px"><span class="link">Ver esos clips</span></div><div class="cn">Se puede deshacer.</div>'
         + buttons(btn("Cancelar", "compact"), btn("Aprobar los 7", "compact primary")), "as-ask")
shell("203-lista-de-clips-B-en-la-Biblioteca", LIBRARY, panel(ASK + it("Son estos. Yo no los he oído: decides tú.") + B))


# ================================================================= 204 · what the first sheets did not show
def mini(title, messages, comp=""):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp or composer(), width=440)}</div>'


ONE = me("Quita <code>insult</code> de este proyecto") + ask_card("Desactivar <code>insult</code>", "Sus 3 clips publicados se quedan. Las próximas extracciones no la buscan.", "Desactivar", "Se puede deshacer.") \
    + done_line("<code>insult</code> desactivada") + it('<span style="color:#95939D;font-size:12.5px">Arriba, antes de pulsar; debajo, lo que queda en su lugar después.</span>')
CHANGED = me("Vuelve a clasificar los dudosos que tocan") + card(
    f'<div class="ct">{ic("alert", WARN, 17)}<b>El proyecto ha cambiado</b></div><div class="cs">Desde que te lo propuse han cambiado los clips dudosos, así que no he hecho nada. Pídemelo otra vez y te lo enseño como está ahora.</div>', "as-warn") \
    + me("Borra la fuente Tráiler") + card(
    f'<div class="ct">{ic("trash", ERR, 17)}<b>Quitar la fuente «Tráiler»</b></div><div class="cs">1 archivo, 12 frases y 3 clips, 1 publicado. Los clips y las frases se pierden. Su copia de audio va a la Papelera de reciclaje; el vídeo original no se toca.</div>'
    + buttons(btn("Cancelar", "compact"), btn("Quitar la fuente", "compact danger", "trash", ERR)), "as-del")
CANT = me("¿Cómo separo a dos personajes?") + it("Todavía no sé explicar cómo se usa Clipper. Puedo contarte cómo va este proyecto y hacer cosas en él.") \
    + me("Ponle una portada") + it("Eso se hace a mano, en el Resumen del proyecto.") + f'<span class="link">{ic("chevr", ACCENT, 13)}Ir al Resumen</span>' \
    + me("Desactiva la categoría granadas") + it("No encuentro «granadas» en las categorías de este proyecto.")
ONLY = me("Extrae lo que falta") + it("Con Qwen 3.5 4B solo respondo: no acierta lo bastante con las acciones. Se hace en Extracción.") + f'<span class="link">{ic("chevr", ACCENT, 13)}Ir a Extracción</span>' \
    + me("¿Qué le falta a Grogu?") + card(f'<div class="ct">{ic("alert", ERR, 17)}<b>El modelo no ha respondido</b></div><div class="cs">Ha pasado el tiempo máximo. Prueba otra vez.</div>' + buttons(btn("Reintentar", "compact")), "as-del")
body = ('<div class="page-title"><h1>Lo que faltaba por dibujar</h1></div><div style="display:grid;grid-template-columns:repeat(4,1fr);gap:12px;flex:1;min-height:0">'
        + mini("Una sola acción", ONE) + mini("El proyecto cambió, y borrar", CHANGED) + mini("Lo que no puede", CANT) + mini("Un modelo que solo responde", ONLY, composer(model="Qwen 3.5 4B, en tu equipo. Solo responde.")) + "</div>")
shell("204-lo-que-faltaba", f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>')
