"""Builds the assistant's sheets 207 to 210 (M6.1): what sheet 197 A does not show of a template's draft. The panel, the styles and the page behind it are taken
from the 194-200 sheets' build.py, so the sets look the same; only its own HTML is written."""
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
P = scope["P"]
P["chevl"] = '<path d="M15 6l-6 6 6 6"/>'
P["redo"] = '<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 5v6h-6"/>'
P["spark"] = '<path d="M12 4l1.8 5.2L19 11l-5.2 1.8L12 18l-1.8-5.2L5 11l5.2-1.8z"/>'
scope["EXTRA_CSS"] = scope["EXTRA_CSS"].replace("</style>", """
.dr-bar { height:4px; border-radius:2px; background:var(--border); overflow:hidden; } .dr-bar i { display:block; height:100%; background:var(--accent); }
.dr-now { display:flex; align-items:center; gap:9px; font-size:12.5px; color:#B6B4BD; }
.as-row.wait b, .as-row.wait .d { color:#6d6b75; font-weight:400; } .as-row.now .d { color:#58A6FF; }
.as-row.off b, .as-row.off .d { color:#6d6b75; font-weight:400; text-decoration:line-through; } .as-row.off .d { text-decoration:none; }
.as-row.open { background:#1d2733; border-bottom:0; }
.dr-ed { padding:4px 13px 13px 39px; background:#1d2733; border-bottom:1px solid #232328; display:flex; flex-direction:column; gap:10px; font-size:13px; }
.dr-ed.flat { padding:0; background:transparent; border:0; }
.dr-ed label { display:flex; flex-direction:column; gap:5px; font-size:12px; color:#B6B4BD; }
.dr-ed .field { min-height:32px; padding:6px 10px; font-size:13px; line-height:1.45; background:var(--window); border-color:#4a4951; }
.dr-ed .seg span { padding:6px 12px; font-size:12.5px; }
.dr-two { display:grid; grid-template-columns:1fr 1fr; gap:10px 14px; align-items:start; }
.dr-col { display:flex; flex-direction:column; gap:10px; align-items:stretch; }
.dr-from { display:flex; align-items:center; gap:7px; font-size:12px; color:#95939D; }
.dr-warn { display:flex; gap:9px; border:1px solid #6b5a2b; background:#231f14; border-radius:7px; padding:8px 11px; font-size:12.5px; line-height:1.45; color:#E7BF70; }
.dr-warn > span { color:#F4F1EB; }
.dr-again { display:grid; grid-template-columns:1fr auto; gap:8px; align-items:end; border-top:1px solid #2f3a47; padding-top:10px; }
.dr-strip { display:flex; align-items:center; gap:10px; margin:0 0 9px; padding:8px 12px; border:1px solid #2b5a8a; border-radius:8px; background:#132334; font-size:13px; }
.dr-pick { display:flex; align-items:center; gap:8px; margin-bottom:9px; padding:7px 10px; border-radius:7px; background:#132334; border:1px solid #2b5a8a; font-size:12.5px; }
.dr-hint { font-size:12px; color:#95939D; line-height:1.45; margin-bottom:9px; }
.dr-nav { display:flex; align-items:center; gap:10px; border-bottom:1px solid var(--border); padding-bottom:9px; }
.as-mini .as-row { grid-template-columns:18px minmax(0,1fr) 14px; } .as-mini .as-row .d { grid-column:2; grid-row:2; } .as-mini .as-row { row-gap:1px; }
.as-mini .dr-two { grid-template-columns:1fr; } .as-mini .dr-ed { padding-left:13px; }
.as-mini .dr-again { grid-template-columns:1fr; justify-items:end; } .as-mini .dr-again label { width:100%; }
</style>""")
shell = scope["shell"]
drawn = scope["panel"]
GLOBAL = dict(active="categories", status="CrossVoice Clipper · Gestión global")


def panel(*args, **kwargs):
    """The panel closes with «×» since D262; the earlier sheets still draw an arrow."""
    kwargs.setdefault("context", "")
    text = drawn(*args, **kwargs)
    end = text.index('<div class="as-msgs"')
    return text[:end].replace(P["chevr"], P["x"]) + text[end:]


ROWS = [("saludo", "Iniciar el contacto con un saludo dirigido a otra persona."), ("gracias", "Expresar gratitud por ayuda, favores o acciones recibidas."),
        ("necesito curación", "Solicitar curación, un médico o asistencia sanitaria."),
        ("recargando", "El hablante avisa de que está recargando, se ha quedado sin munición o le queda poca."),
        ("enemigo a la vista", "El hablante avisa a los demás de que ve a un enemigo, dice dónde está o hacia dónde va."),
        ("francotirador", "Advertir de la presencia o amenaza de un francotirador enemigo."), ("agruparse", "Ordenar reunirse o volver a formar un grupo en un punto."),
        ("definitiva lista", "El hablante anuncia que su habilidad más fuerte está cargada, que la tiene o que va a usarla."),
        ("definitiva casi lista", "El hablante dice que a su habilidad más fuerte le falta poco o pide un momento para tenerla."),
        ("cambio de héroe", "El hablante pide a un compañero que cambie de personaje, se lo sugiere o anuncia que cambia él."),
        ("aliado caído", "Informar de que un compañero ha caído, muerto o quedado incapacitado."), ("eliminación", "Confirmar que un enemigo ha sido abatido o eliminado."),
        ("racha", "El hablante presume de llevar varias eliminaciones seguidas o anuncia la racha de otro.")]


def row(n, d, state="on", warn=False, down=False):
    mark = {"off": '<span class="check"></span>', "now": '<span class="as-spin"></span>'}.get(state, f'<span class="check on">{ic("check", ON_ACCENT, 12, 3)}</span>')
    return (f'<div class="as-row {state}{" open" if down else ""}">{mark}<b>{n}{ic("alert", WARN, 13) if warn else ""}</b><span class="d">{d}</span>'
            f'{ic("chevd" if down else "chevr", ACCENT if down else SECONDARY, 14)}</div>')


def top(name="Shooter por equipos", right="16 de 18 marcadas"):
    return f'<div class="ct">{ic("tag", ACCENT, 17)}<b>{name}</b>{ic("pencil", MUTED, 13)}<span class="tag draft">Borrador</span><span class="grow"></span><span class="small secondary">{right}</span></div>'


def foot(left="", *buttons):
    return f'<div class="row" style="gap:8px">{left}<span class="grow"></span>{"".join(buttons)}</div>'


DISCARD, CREATE = btn("Descartar", "compact"), btn("Crear plantilla con 16", "compact primary")
PASTED = me(f'Crea una plantilla con esto<div class="as-att">{ic("list", SECONDARY, 14)}Texto pegado · 18 líneas<span class="link">Ver</span></div>')

# ================================================================= 207 · while it is written
WRITING = [row(*r) for r in ROWS[:7]] + [row("definitiva lista", "Escribiendo…", "now")] + [row(n, "Esperando su turno", "wait") for n, _ in ROWS[8:10]] \
    + [row(*r) for r in ROWS[10:12]] + [row("racha", "Esperando su turno", "wait")]
shell("207-escribiendo", CATEGORIES, panel(
    PASTED + it("Salen 18 categorías. Para 10 ya hay una sugerencia de Clipper. Escribo las otras 8; puedes ir revisando las que ya están.")
    + card(top(right="18 marcadas") + f'<div class="dr-now"><span class="as-spin"></span>Escribiendo · 3 de 8<span class="grow"></span><span class="link">Parar</span></div><div class="dr-bar"><i style="width:38%"></i></div>'
           + f'<div class="as-rows">{"".join(WRITING)}<div class="as-more">5 más abajo</div></div>'
           + '<div class="cn">La extracción está en pausa mientras escribe y sigue sola al terminar.</div>' + foot("", DISCARD, btn("Crear plantilla", "compact off")), "as-ask"), width=720),
      tip="Puedes cerrar el asistente: el borrador se sigue escribiendo.", **GLOBAL)


# ================================================================= 208 · a row opened
def editor(flat=False, warn=""):
    return (f'<div class="dr-ed{" flat" if flat else ""}">{warn}<div class="dr-two">'
            '<label>Nombre<span class="field">cambio de héroe</span></label>'
            '<label>Tipo<span class="seg"><span class="on">Frase</span><span>Sonido especial</span><span>Frase o sonido</span></span></label>'
            '<div class="dr-col"><label>Qué busca<span class="field" style="min-height:74px;align-items:flex-start">El hablante pide a un compañero que cambie de personaje, se lo sugiere o anuncia que cambia él.</span></label>'
            '<label>No incluye<span class="field" style="min-height:58px;align-items:flex-start">Quedan fuera pedir ayuda sin hablar del personaje y quejarse de cómo juega alguien.</span></label></div>'
            '<div class="dr-col"><label>Ejemplos<span class="field">¿Alguien puede ponerse un tanque?</span><span class="field">Cambio, con este no hago nada.</span><span class="field">Así no pasamos, coge a otro.</span></label>'
            f'<span class="link" style="font-size:12.5px">+ Añadir ejemplo</span></div></div>'
            '<div class="dr-again"><label>¿No es eso? Dime con unas palabras qué es<span class="field placeholder">pide que alguien cambie de personaje</span></label>'
            f'{btn("Escribir otra vez", "compact", "redo")}</div>'
            f'<div class="dr-from">{ic("spark", MUTED, 13)}Escrita por el modelo a partir de «cambio de héroe»</div></div>')


READY = it("Salen 18 categorías. Para 10 ya hay una sugerencia de Clipper y he escrito las otras 8. Dos conviene mirarlas.")
inside = [row(*r) for r in ROWS[:4]] + [row("cambio de héroe", ROWS[9][1], down=True) + editor()] + [row("aliado caído", ROWS[10][1]), row("eliminación", ROWS[11][1])]
shell("208-fila-A-se-despliega", CATEGORIES, panel(PASTED + READY + card(top() + f'<div class="as-rows">{"".join(inside)}<div class="as-more">11 más abajo</div></div>' + foot("", DISCARD, CREATE), "as-ask"), width=720), **GLOBAL)

VIEW = (f'<div class="dr-nav"><span class="link">{ic("chevl", ACCENT, 14)}Todas las categorías</span><span class="grow"></span><span class="small secondary">10 de 18</span>{ic("chevl", SECONDARY, 15)}{ic("chevr", SECONDARY, 15)}</div>'
        f'<div class="row" style="gap:9px"><span class="check on">{ic("check", ON_ACCENT, 12, 3)}</span><b style="font-size:15px">cambio de héroe</b></div>')
shell("208-fila-B-una-a-una", CATEGORIES, panel(PASTED + READY + card(top() + VIEW + editor(flat=True) + foot("", DISCARD, CREATE), "as-ask"), width=720), **GLOBAL)

# ================================================================= 209 · where the draft waits
TALK = (me("¿Y cómo se la pongo a Mandalorian?") + it("Cuando la hayas creado, abre Mandalorian y en <b>Ajustes del proyecto</b> pulsa <b>Cambiar plantilla</b>. O pídemelo a mí: «usa la plantilla Shooter por equipos».")
        + me("¿Y pierdo los clips que ya tengo?") + it("No. Los clips que ya están conservan su categoría. Para buscar las nuevas, vuelve a extraer las fuentes."))
short = "".join(row(*r) for r in ROWS[:6])
shell("209-borrador-A-en-la-conversacion", CATEGORIES, panel(
    TALK + me("Junta las dos de la definitiva en una") + it("He juntado «definitiva lista» y «definitiva casi lista» en «definitiva». Las dos de antes siguen ahí, sin marcar.")
    + card(top(right="15 de 19 marcadas") + f'<div class="as-rows">{short}{row("definitiva", "El hablante anuncia que su habilidad más fuerte está lista, que le falta poco o que va a usarla.")}{row("definitiva lista", ROWS[7][1], "off")}'
           f'<div class="as-more">11 más abajo</div></div>' + foot("", DISCARD, btn("Crear plantilla con 15", "compact primary")), "as-ask"), width=720), **GLOBAL)
STRIP = f'<div class="dr-strip">{ic("tag", ACCENT, 15)}<b>Shooter por equipos</b><span class="tag draft">Borrador</span><span class="small secondary">15 de 19 marcadas</span><span class="grow"></span><span class="link">Abrir</span></div>'
shell("209-borrador-B-franja-sobre-el-cuadro", CATEGORIES, panel(
    PASTED + READY + '<div class="cn">El borrador está abajo, sobre el cuadro.</div>' + TALK + me("Junta las dos de la definitiva en una") + it("He juntado «definitiva lista» y «definitiva casi lista» en «definitiva». Las dos de antes siguen ahí, sin marcar."),
    width=720, comp=composer(over=STRIP)), **GLOBAL)


# ================================================================= 210 · other states, side by side
def mini(title, messages, comp=""):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp or composer(), width=440)}</div>'


PICK = f'<div class="dr-pick">{ic("list", ACCENT, 14)}Texto pegado · 18 líneas<span class="link">Ver</span><span class="grow"></span>{ic("x", SECONDARY, 13)}</div>' \
    '<div class="dr-hint">Con unas palabras en cada nombre acierta más: «retirada: pide a los demás que se replieguen». No hace falta.</div>'
BEFORE = mini("El texto pegado, antes de enviarlo", it("Pega aquí una lista, un párrafo o una página copiada, y dime qué quieres."), composer("Crea una plantilla con esto", over=PICK))
warn = (f'<div class="dr-warn">{ic("alert", WARN, 15)}<span>Se parece mucho a <b>definitiva lista</b>: una frase podría caer en cualquiera de las dos. Cambia una, o quita la marca de la que sobre.</span></div>')
LOOK = mini("Lo que conviene mirar", card(top(right="2 por mirar") + '<div class="as-rows">' + row("definitiva casi lista", ROWS[8][1], warn=True, down=True)
            + f'<div class="dr-ed">{warn}<label>Qué busca<span class="field" style="min-height:74px;align-items:flex-start">{ROWS[8][1]}</span></label></div>'
            + row("carcajada malvada", "El hablante se ríe con maldad o presume de su plan.", warn=True, down=True)
            + f'<div class="dr-ed"><div class="dr-warn">{ic("alert", WARN, 15)}<span>Es un sonido, pero falta decir cuál. Sin eso no encuentra ninguno.</span></div>'
            '<div class="row" style="gap:7px;flex-wrap:wrap">' + "".join(pill(t) for t in ("Risas", "Gritos", "Llantos y quejidos", "Suspiros y esfuerzos")) + "</div></div></div>" + foot("", CREATE), "as-ask"))
AFTER = mini("Creada, o descartada", PASTED + f'<div class="as-done">{ic("check", OK, 15, 2.4)}<span class="grow">Plantilla «Shooter por equipos» creada con 16 categorías<br><span class="link" style="margin-top:5px">{ic("chevr", ACCENT, 12)}Ver en Categorías</span></span>'
             f'<span class="link">{ic("undo", ACCENT, 13)}Deshacer</span></div>' + me("Haz otra con esta<div class=\"as-att\">" + ic("list", SECONDARY, 14) + 'Texto pegado · 9 líneas<span class="link">Ver</span></div>')
             + f'<div class="as-done">{ic("check", OK, 15, 2.4)}<span class="grow">Borrador «Piratas» descartado</span><span class="link">{ic("undo", ACCENT, 13)}Deshacer</span></div>')
BACK = mini("Al volver, con el modelo pequeño", it("Este borrador se quedó a medias. Faltan 5 categorías por escribir.")
            + card(top(right="18 marcadas") + '<div class="as-rows">' + "".join(row(*r) for r in ROWS[:3]) + row("definitiva lista", "Sin escribir", "wait") + row("definitiva casi lista", "Sin escribir", "wait") + '<div class="as-more">13 más abajo</div></div>'
                   + f'<div class="cn">Las escribe Qwen 3.5 4B. Qwen4-35B-A3B escribe mejor, sobre todo en español.</div>' + foot("", DISCARD, btn("Escribir las 5", "compact primary")), "as-ask"),
            composer(model="Qwen 3.5 4B, en tu equipo. Solo responde."))
shell("210-otros-estados", f'<div style="display:flex;flex-direction:column;height:100%;gap:14px"><div class="page-title"><h1>El borrador, en otros momentos</h1></div>'
      f'<div style="display:grid;grid-template-columns:repeat(4,1fr);gap:12px;flex:1;min-height:0">{BEFORE}{LOOK}{AFTER}{BACK}</div></div>', **GLOBAL)
