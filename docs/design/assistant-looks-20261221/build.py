"""Builds the assistant's sheets 211 to 213 (M7.3): what the panel shows while the model looks things up in my project, how an answer says what it looked at,
and what is common to both. The panel, the styles and the page behind it are taken from the 194-200 sheets' build.py, so the sets look the same; only its own
HTML is written."""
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
P["book"] = '<path d="M5 4h11a3 3 0 0 1 3 3v13H8a3 3 0 0 1-3-3z"/><path d="M5 17a3 3 0 0 1 3-3h11"/>'
P["lens"] = '<circle cx="11" cy="11" r="6"/><path d="M20 20l-4.5-4.5"/>'
P["rows"] = '<path d="M4 6h16M4 12h16M4 18h16"/>'
P["undo"] = P.get("undo", '<path d="M9 14L4 9l5-5"/><path d="M4 9h10a6 6 0 0 1 0 12h-3"/>')
scope["EXTRA_CSS"] = scope["EXTRA_CSS"].replace("</style>", """
.lk { display:flex; flex-direction:column; gap:6px; font-size:12.5px; color:#B6B4BD; }
.lk .l { display:grid; grid-template-columns:16px minmax(0,1fr) auto; gap:8px; align-items:start; line-height:1.45; }
.lk .l .r { color:#95939D; white-space:nowrap; } .lk .l.now { color:#F4F1EB; } .lk .l.now .r { color:#58A6FF; }
.lk .l b { font-weight:500; color:#F4F1EB; }
.lk-line { display:flex; align-items:center; gap:9px; font-size:12.5px; color:#B6B4BD; }
.lk-strip { display:flex; align-items:center; gap:9px; padding:8px 11px; border:1px solid var(--border); border-radius:8px; background:#18181c; font-size:12.5px; color:#B6B4BD; }
.lk-strip.open { border-bottom-left-radius:0; border-bottom-right-radius:0; }
.lk-body { border:1px solid var(--border); border-top:0; border-radius:0 0 8px 8px; padding:10px 11px; margin-top:-10px; background:#141417; }
.lk-res { margin:4px 0 2px 24px; border-left:2px solid #2f3a47; padding:3px 0 3px 10px; font-size:12px; color:#95939D; display:flex; flex-direction:column; gap:2px; }
.lk-res span { display:flex; gap:10px; } .lk-res span i { font-style:normal; color:#B6B4BD; flex:1; min-width:0; overflow:hidden; text-overflow:ellipsis; white-space:nowrap; } .lk-res span em { font-style:normal; color:#F4F1EB; }
.src { display:flex; flex-direction:column; gap:5px; align-items:flex-start; border-left:2px solid #2b5a8a; padding-left:11px; }
.src .cap { display:flex; align-items:center; gap:6px; font-size:12px; color:#95939D; }
.mk { display:inline-flex; align-items:center; justify-content:center; min-width:16px; height:16px; padding:0 4px; margin:0 1px; border-radius:4px; background:#1d2733; color:#58A6FF; font-size:10.5px; font-weight:600; vertical-align:1px; }
.gd { font-size:13.5px; line-height:1.55; display:flex; flex-direction:column; gap:8px; } .gd p { margin:0; } .gd ul, .gd ol { margin:0; padding-left:20px; display:flex; flex-direction:column; gap:5px; }
.cn { font-size:12px; color:#95939D; line-height:1.45; }
.fx { display:grid; grid-template-columns:18px minmax(0,1fr); gap:2px 10px; padding:7px 4px; border-bottom:1px solid #232328; font-size:13px; }
.fx b { font-weight:600; overflow-wrap:anywhere; } .fx .d { grid-column:2; font-size:12px; color:#B6B4BD; }
</style>""")
shell = scope["shell"]
drawn = scope["panel"]
SPIN = '<span class="as-spin"></span>'


def panel(*args, **kwargs):
    """The panel closes with «×» since D262; the earlier sheets still draw an arrow."""
    text = drawn(*args, **kwargs)
    end = text.index('<div class="as-msgs"')
    return text[:end].replace(P["chevr"], P["x"]) + text[end:]


def look(text, result="", state="done"):
    mark = SPIN if state == "now" else ic("check", OK, 13, 2.4) if state == "done" else ic("x", MUTED, 13, 2.2)
    return f'<div class="l{" now" if state == "now" else ""}">{mark}<span>{text}</span><span class="r">{result}</span></div>'


def res(*rows, more=""):
    return '<div class="lk-res">' + "".join(f"<span><i>{a}</i><em>{b}</em></span>" for a, b in rows) + (f'<span><i>{more}</i></span>' if more else "") + "</div>"


def stop_line(text="Mirando tu proyecto…"):
    return f'<div class="as-wait">{SPIN}{text}<span class="grow"></span><span class="link">Parar</span></div>'


def mini(title, messages, comp="", context="Mandalorian"):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp or composer(), width=440, context=context)}</div>'


def sheet(name, title, *columns, tip="El asistente mira tu proyecto él solo: no cambia nada sin preguntarte."):
    body = (f'<div class="page-title"><h1>{title}</h1></div><div style="display:grid;grid-template-columns:repeat({len(columns)},1fr);gap:12px;flex:1;min-height:0">'
            + "".join(mini(*column) for column in columns) + "</div>")
    shell(name, f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>', tip=tip)


ASK = me("¿En qué capítulos de la tercera temporada dice Mando «this is the way»?")
LOOKS = [
    ("Busco «this is the way» en lo que se dice", "11 frases"),
    ("Las cuento por archivo, en la tercera temporada", "4 archivos"),
    ("Miro quién lo dice en los clips", "6 clips"),
]
ANSWER = it("Sale en 4 de los 8 capítulos de la tercera temporada: 2 veces en el primero, 5 en el tercero, 1 en el quinto y 3 en el octavo.") + it(
    "Lo que se transcribe no dice quién habla. En los clips, 6 de esas frases son de Mando; el resto no tiene clip.")
BUSY = composer(busy=True)

# ================================================================= 211 · while it looks
A_NOW = ASK + stop_line("Las cuento por archivo, en la tercera temporada…")
A_LATER = ASK + stop_line("Miro quién lo dice en los clips…")
B_NOW = ASK + f'<div class="lk">{look(*LOOKS[0])}{look(LOOKS[1][0], "", "now")}</div>' + stop_line("Mirando tu proyecto…")
B_LATER = ASK + f'<div class="lk">{look(*LOOKS[0])}{look(*LOOKS[1])}{look(LOOKS[2][0], "", "now")}</div>' + stop_line("Mirando tu proyecto…")
C_FOLD = ASK + f'<div class="lk-strip">{SPIN}<span class="grow">Mirando tu proyecto · 2 consultas</span>{ic("chevr", SECONDARY, 13)}<span class="link">Parar</span></div>'
C_OPEN = ASK + (f'<div class="lk-strip open">{SPIN}<span class="grow">Mirando tu proyecto · 2 consultas</span>{ic("chevd", ACCENT, 13)}<span class="link">Parar</span></div>'
                f'<div class="lk-body lk">{look(*LOOKS[0])}{res(("Capítulo 3x03.mp4", "5"), ("Capítulo 3x08.mp4", "3"), ("Capítulo 3x01.mp4", "2"), more="y 1 más")}{look(LOOKS[1][0], "", "now")}</div>')
sheet("211-mirando-A-una-linea", "211 A · Mientras mira: una línea que cambia",
      ("Primera consulta", A_NOW, BUSY), ("La siguiente la sustituye", A_LATER, BUSY), ("Terminada", ASK + ANSWER, ""))
sheet("211-mirando-B-una-lista", "211 B · Mientras mira: una lista que crece",
      ("Dos consultas", B_NOW, BUSY), ("La tercera", B_LATER, BUSY), ("Terminada: la lista se pliega", ASK + f'<div class="lk-strip">{ic("lens", MUTED, 14)}<span class="grow">3 consultas</span>{ic("chevr", SECONDARY, 13)}</div>' + ANSWER, ""))
sheet("211-mirando-C-una-franja", "211 C · Mientras mira: una franja plegada",
      ("Plegada", C_FOLD, BUSY), ("Desplegada, con lo que encuentra", C_OPEN, BUSY), ("Terminada", ASK + f'<div class="lk-strip">{ic("lens", MUTED, 14)}<span class="grow">Mirado en tu proyecto · 3 consultas</span>{ic("chevr", SECONDARY, 13)}</div>' + ANSWER, ""))

# ================================================================= 212 · how an answer says what it looked at
FOLD_A = (f'<div class="src"><span class="cap">{ic("lens", MUTED, 13)}Lo que he mirado</span>'
          f'<span class="link">{ic("chevr", ACCENT, 12)}Lo que se dice: «this is the way» · 11 frases</span>'
          f'<span class="link">{ic("chevd", ACCENT, 12)}Por archivo, tercera temporada · 4 archivos</span>'
          + res(("Capítulo 3x01.mp4", "2"), ("Capítulo 3x03.mp4", "5"), ("Capítulo 3x05.mp4", "1"), ("Capítulo 3x08.mp4", "3"))
          + f'<span class="link">{ic("chevr", ACCENT, 12)}Clips con esas palabras · 6 clips</span></div>')
FIGURES_B = card(table([("Capítulo 3x01.mp4", "2"), ("Capítulo 3x03.mp4", "5"), ("Capítulo 3x05.mp4", "1"), ("Capítulo 3x08.mp4", "3")])
                 + f'<div class="cn">Contado por Clipper: frases con «this is the way», por archivo.</div><div class="row" style="gap:16px"><span class="link">Ver los 6 clips en la Biblioteca</span></div>')
ANSWER_C = it('Sale en 4 de los 8 capítulos de la tercera temporada<span class="mk">1</span>: 2 veces en el primero, 5 en el tercero, 1 en el quinto y 3 en el octavo<span class="mk">2</span>.') + it(
    'Lo que se transcribe no dice quién habla. En los clips, 6 de esas frases son de Mando<span class="mk">3</span>; el resto no tiene clip.')
FOOT_C = (f'<div class="src"><span class="cap">{ic("lens", MUTED, 13)}Mirado en tu proyecto</span><span class="link"><span class="mk">1</span>Lo que se dice: «this is the way» · 11 frases</span>'
          f'<span class="link"><span class="mk">2</span>Por archivo, tercera temporada · 4 archivos</span><span class="link"><span class="mk">3</span>Clips con esas palabras · 6 clips</span></div>')
sheet("212-mirado-A-plegado", "212 A · Lo que ha mirado, plegado bajo la respuesta",
      ("Plegado", ASK + ANSWER + FOLD_A.replace(res(("Capítulo 3x01.mp4", "2"), ("Capítulo 3x03.mp4", "5"), ("Capítulo 3x05.mp4", "1"), ("Capítulo 3x08.mp4", "3")), "").replace(ic("chevd", ACCENT, 12), ic("chevr", ACCENT, 12)), ""),
      ("Una consulta abierta, con sus filas", ASK + ANSWER + FOLD_A, ""))
sheet("212-mirado-B-sus-cifras", "212 B · Las filas que cuentan, como cifras de Clipper",
      ("Sus cifras debajo", ASK + ANSWER + FIGURES_B, ""), ("Sin cifras que enseñar", me("¿De qué va el capítulo 1x05?") + it("Mando aterriza en un planeta del desierto para reparar la nave. Un cazarrecompensas novato le pide ayuda para atrapar a una mercenaria, y al final esta le traiciona.") + f'<div class="cn">He leído «Capítulo 1x05.mp4» de principio a fin.</div>', ""))
sheet("212-mirado-C-marcas", "212 C · Marcas en el texto que llevan a cada consulta",
      ("Con sus marcas", ASK + ANSWER_C + FOOT_C, ""), ("Una marca pulsada", ASK + ANSWER_C + FOOT_C.replace('<span class="mk">2</span>Por archivo, tercera temporada · 4 archivos</span>', '<span class="mk">2</span>Por archivo, tercera temporada · 4 archivos</span>' + res(("Capítulo 3x01.mp4", "2"), ("Capítulo 3x03.mp4", "5"), ("Capítulo 3x05.mp4", "1"), ("Capítulo 3x08.mp4", "3"))), ""))

# ================================================================= 213 · common to all of them
REPEAT_ASK = me("Mira todas mis fuentes y dime cuáles están repetidas")
REPEAT = REPEAT_ASK + it("He comparado lo que se dice en los 312 archivos. Hay 9 parejas que son lo mismo con otro nombre:") + '<div class="gd"><ul>' + "".join(
    f"<li>{t}</li>" for t in ["Los capítulos 1 a 6 de la temporada 2, en una versión 720p y otra 1080p.", "La película, en 1080p y en 360p.",
                              "«T5x01 La boda» y «T5x02 La boda»: el mismo capítulo con dos números.", "«Especial de Navidad» y «Navidad (especial)»."]) + "</ul></div>" + it(
    "Además, 3 cortos están dentro de un capítulo entero; no son copias, así que los dejo fuera. Te propongo excluir del proyecto la copia de menor calidad de cada pareja:") + card(
    f'<div class="ct">{ic("hand", ACCENT, 17)}<b>Excluir 9 archivos del proyecto</b><span class="grow"></span><span class="small secondary">9 de 9 marcados</span></div>'
    + '<div class="as-list">' + "".join(f'<div class="fx"><span class="check on">{ic("check", ON_ACCENT, 12, 3)}</span><b>{n}</b><span class="d">{d}</span></div>' for n, d in [
        ("Serie T2x01 720p.mp4", "lo mismo que «Serie T2x01 1080p.mkv» · 91 %"), ("Serie T2x02 720p.mp4", "lo mismo que «Serie T2x02 1080p.mkv» · 92 %"),
        ("La película 360p.mp4", "lo mismo que «La película 1080p.mkv» · 85 %")]) + '<div class="cn" style="padding:4px 0 0 2px">y 6 más</div></div>'
    + '<div class="cn">Un archivo excluido no se prepara ni se extrae; sus clips se quedan. Se puede volver a incluir.</div>'
    + f'<div class="row" style="justify-content:flex-end;gap:8px">{btn("Cancelar", "compact")}{btn("Excluir 9", "compact primary")}</div>', "as-ask") + '<div class="cn">No he podido comparar 2 archivos: no tienen nada transcrito.</div>'
STOPPED = me("¿Qué personaje dice más palabrotas en todo el proyecto?") + f'<div class="lk">{look("Busco palabrotas en lo que se dice", "348 frases")}{look("Miro de quién son esas frases en los clips", "", "stopped")}</div>' + '<div class="cn">Lo has parado aquí: no ha llegado a responder.</div>'
NOTHING = me("¿Cuántos clips tiene Yoda?") + f'<div class="lk-strip">{ic("lens", MUTED, 14)}<span class="grow">2 consultas</span>{ic("chevr", SECONDARY, 13)}</div>' + it("En este proyecto no hay ningún personaje que se llame Yoda: el único es Mando. Si Yoda sale en tus vídeos, añádelo en <b>Voces</b>.")
sheet("213-comun", "213 · Común: las fuentes repetidas, parar a medias, lo que no existe",
      ("Fuentes repetidas, con su tarjeta", REPEAT, "", "Mis series"), ("Parado entre dos consultas", STOPPED, ""), ("Lo que no está en el proyecto", NOTHING, ""))
