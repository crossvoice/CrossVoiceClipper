"""Builds the assistant's sheets 205 and 206 (M7.1): where a section of the guide is read, and an answer that says where it comes from. The panel, the
styles and the pages behind it are taken from the 194-200 sheets' build.py, so the sets look the same; only its own HTML is written."""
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
scope["P"].setdefault("book", '<path d="M5 4h11a3 3 0 0 1 3 3v13H8a3 3 0 0 1-3-3z"/><path d="M5 17a3 3 0 0 1 3-3h11"/>')
scope["P"]["chevl"] = '<path d="M15 6l-6 6 6 6"/>'
scope["EXTRA_CSS"] = scope["EXTRA_CSS"].replace("</style>", """
.gd { font-size:13.5px; line-height:1.55; display:flex; flex-direction:column; gap:10px; }
.gd h3 { font-size:16px; margin:0; } .gd p { margin:0; }
.gd ul, .gd ol { margin:0; padding-left:20px; display:flex; flex-direction:column; gap:6px; }
.gd-bar { display:flex; align-items:center; gap:8px; padding:9px 18px; border-bottom:1px solid var(--border); font-size:13px; }
.gd-path { font-size:12px; color:#95939D; }
.gd-more { border-top:1px solid var(--border); padding-top:11px; display:flex; flex-direction:column; gap:7px; align-items:flex-start; }
.gd-more .cap { font-size:12px; color:#95939D; }
.src { display:flex; flex-direction:column; gap:5px; align-items:flex-start; border-left:2px solid #2b5a8a; padding-left:11px; }
.src .cap { display:flex; align-items:center; gap:6px; font-size:12px; color:#95939D; }
.veil { position:absolute; inset:0; background:rgba(5,5,5,.55); display:flex; align-items:center; justify-content:center; z-index:4; }
.win { width:1010px; height:760px; background:var(--surface); border:1px solid var(--border); border-radius:12px; display:grid; grid-template-rows:auto 1fr; overflow:hidden; box-shadow:0 18px 60px rgba(0,0,0,.6); }
.win .wh { display:flex; align-items:center; gap:10px; padding:14px 18px; border-bottom:1px solid var(--border); font-size:16px; }
.win .wb { display:grid; grid-template-columns:270px 1fr; min-height:0; }
.win .ix { border-right:1px solid var(--border); padding:14px 12px; display:flex; flex-direction:column; gap:2px; font-size:13px; }
.win .ix span { padding:6px 10px; border-radius:6px; color:#B6B4BD; } .win .ix span.on { background:var(--selected); color:#F4F1EB; } .win .ix span.in { padding-left:26px; font-size:12.5px; }
.win .tx { padding:22px 28px; overflow:hidden; }
.cur { display:inline-block; width:7px; height:15px; background:var(--accent); vertical-align:-2px; margin-left:2px; border-radius:1px; }
</style>""")
shell = scope["shell"]
drawn = scope["panel"]


def panel(*args, **kwargs):
    """The panel closes with «×» since D262; the earlier sheets still draw an arrow."""
    text = drawn(*args, **kwargs)
    end = text.index('<div class="as-msgs"')
    return text[:end].replace(scope["P"]["chevr"], scope["P"]["x"]) + text[end:]



ASK = me("Confunde a dos personajes, ¿qué hago?")
ANSWER = it("Suele pasar cuando dos voces se parecen y a una le faltan muestras. Yo haría esto, por orden:") + (
    '<div class="gd"><ol><li>En <b>Voces</b>, abre el personaje al que le llegan frases ajenas y responde <b>No</b> a las sugerencias que no sean suyas.</li>'
    '<li>Confírmale frases variadas, fuertes y suaves: con 5 o más se le distingue mejor.</li>'
    '<li>Si aun así se cuelan, pulsa <b>Fijarla a mano</b> y ponle una exigencia más estricta.</li></ol>'
    '<p>Si el error está en clips ya hechos, también puedes cambiarles el personaje en la Biblioteca.</p></div>')


def source_links(*links):
    return f'<div class="src"><span class="cap">{ic("book", MUTED, 13)}En la guía</span>' + "".join(f'<span class="link">{l}</span>' for l in links) + "</div>"


SOURCES = source_links("Voces › Qué puede fallar", "Voces › La exigencia y el medidor", "La Biblioteca › Cambiar el personaje o la categoría")
SECTION = ('<p>La exigencia decide cuánto tiene que parecerse una frase a un personaje para contar como suya. Más estricta: menos frases de otra persona, pero se escapan más suyas.</p>'
           '<ul><li>Por defecto, la exigencia es <b>automática</b>: se ajusta sola con tus respuestas.</li>'
           '<li><b>Fijarla a mano</b> la fija a tu gusto; <b>Volver a automática</b> la devuelve a automática. El punto de partida de cada voz nueva está en <span style="color:#58A6FF">Ajustes</span>.</li>'
           '<li>El recuadro <b>Con esta exigencia, en todo el proyecto</b> indica cuántas frases serían del personaje y cuántas dudosas irían a revisión.</li></ul>'
           '<p>Al pie de la página, <b>Cuánto se ha asentado el reconocimiento</b> muestra una barra de <b>Aprendiendo</b> a <b>Estable</b>: lo poco que cambian ya tus últimas respuestas lo que se reconoce.</p>')

# ================================================================= 205 A · in the panel, in the conversation's place
READ = ('<div class="gd"><span class="gd-path">Guía › Voces</span><h3>La exigencia y el medidor</h3>' + SECTION
        + f'<div class="row"><span class="link">{ic("chevr", ACCENT, 13)}Ir a Voces</span></div></div>'
        '<div class="gd-more"><span class="cap">Más en «Voces»</span><span class="link">Sugerencias para confirmar o rechazar</span><span class="link">Marcar frases con ruido</span><span class="link">Qué puede fallar</span></div>')
inside = panel(READ)
head_end = inside.index('<div class="as-msgs"')
shell("205-guia-A-en-el-panel", LIBRARY, inside[:head_end] + f'<div class="gd-bar">{ic("chevl", ACCENT, 14)}<span class="link" style="font-size:13px">Volver a la conversación</span></div>' + inside[head_end:],
      tip="La guía se abre sin tapar la página en la que estás.")

# ================================================================= 205 B · unfolded in the conversation
OPEN = (f'<div class="src" style="gap:8px"><span class="cap">{ic("book", MUTED, 13)}En la guía</span><span class="link">{ic("chevr", ACCENT, 12)}Voces › Qué puede fallar</span>'
        f'<span class="link">{ic("chevd", ACCENT, 12)}Voces › La exigencia y el medidor</span>'
        f'<div class="as-card" style="align-self:stretch"><div class="gd" style="font-size:13px">{SECTION}</div></div>'
        f'<span class="link">{ic("chevr", ACCENT, 12)}La Biblioteca › Cambiar el personaje o la categoría</span></div>')
shell("205-guia-B-en-la-conversacion", LIBRARY, panel(ASK + ANSWER + OPEN))

# ================================================================= 205 C · a window in the centre, with the whole guide
INDEX = "".join(f'<span class="{c}">{t}</span>' for c, t in [("", "Inicio"), ("", "Tu primer proyecto"), ("on", "Voces"), ("in", "Una fuente con una sola voz"), ("in", "Varias voces"), ("in", "Sugerencias"),
                                                                 ("in on", "La exigencia y el medidor"), ("in", "Frases con ruido"), ("in", "Qué puede fallar"), ("", "Extracción"), ("", "La Biblioteca"), ("", "El Compositor"), ("", "Exportar"),
                                                                 ("", "El asistente"), ("", "Ajustes"), ("", "Preguntas frecuentes")])
WINDOW = (f'<div class="veil"><div class="win"><div class="wh">{ic("book", ACCENT, 18)}<b>Guía de Clipper</b><span class="grow"></span>{ic("x", SECONDARY, 17)}</div>'
          f'<div class="wb"><div class="ix">{INDEX}</div><div class="tx"><div class="gd" style="font-size:14.5px"><h3 style="font-size:20px">La exigencia y el medidor</h3>{SECTION}</div></div></div></div></div>')
shell("205-guia-C-en-el-centro", f'<div style="position:relative;height:100%">{LIBRARY}</div>{WINDOW}', panel(ASK + ANSWER + SOURCES))


# ================================================================= 206 · an answer, while it is written and after
def mini(title, messages, comp=""):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp or composer(), width=440)}</div>'


WRITING = ASK + it("Suele pasar cuando dos voces se parecen y a una le faltan muestras. Yo haría esto, por orden:") + (
    '<div class="gd"><ol><li>En <b>Voces</b>, abre el personaje al que le llegan frases ajenas y responde <b>No</b> a las sugerencias que no sean suyas.</li></ol></div>'
    '<div class="as-wait"><span class="as-spin"></span>Escribiendo…<span class="grow"></span><span class="link">Parar</span></div>')
DONE = ASK + ANSWER + SOURCES
CUT = me("¿Cuántos vídeos puedo meter en un proyecto?") + it("Los que quieras: puedes añadir archivos, carpetas enteras y enlaces. Cuantos más sean, más tarda la primera preparación.") \
    + '<div class="cn">He quitado una frase que no he podido comprobar con la guía ni con tus proyectos.</div>' + source_links("Tu primer proyecto › Añade fuentes") \
    + me("¿Qué mando va mejor para jugar?") + it("Eso ya se me escapa: yo solo entiendo de Clipper y de tus proyectos. Si quieres, seguimos con las fuentes.")
STOPPED = me("Explícame todo lo de exportar") + it("Desde <b>Exportación</b> eliges un perfil y a quién exportas. Para CrossVoice Overlay, el perfil <b>CrossVoice Overlay</b> crea un archivo <code>.cvo</code> por personaje.") \
    + '<div class="cn">La has parado aquí.</div>' + me("¿Y si no me sale el botón?") + it("No lo sé: la guía no habla de ese caso. Mira si hay clips publicados, porque solo se exportan esos, y si sigue igual cuéntalo desde <b>Incidencias</b>.") \
    + source_links("Exportar › Qué se exporta", "Problemas e informes › Informar en GitHub")
body = ('<div class="page-title"><h1>Una respuesta y de dónde sale</h1></div><div style="display:grid;grid-template-columns:repeat(4,1fr);gap:12px;flex:1;min-height:0">'
        + mini("Mientras escribe", WRITING, composer(busy=True)) + mini("Terminada, con su sección", DONE) + mini("Algo que no pudo comprobar", CUT) + mini("Parada a medias, y lo que no sabe", STOPPED) + "</div>")
shell("206-una-respuesta", f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>')
