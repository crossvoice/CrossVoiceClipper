"""Generate the Voces mockups of 2026-12-27 as HTML; render.ps1 makes the PNGs.

Screens: where Voces says that a character has enough confirmations (264, three alternatives), and the states the three share (265).
The shell and the helpers are the ones of the sheets of 2026-12-22 (225, 226), read from their build.py.
Interface copy is Spanish (my language); the project «Patrulla Galáctica», its characters, files, lines and figures are made up.
"""

from pathlib import Path

HERE = Path(__file__).parent
SHEETS = HERE.parent / "voces-new-voice-20261222" / "build.py"
exec(compile(SHEETS.read_text(encoding="utf-8").split("# ================================================================= 225")[0], str(SHEETS), "exec"))
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)

NAME = "Robot K-9"
NEXT = "Doctor Zorn"
EXTRA_CSS += """<style>
.gauge { position:relative; height:14px; border-radius:7px; background:var(--raised); overflow:hidden; }
.gauge i { position:absolute; left:0; top:0; bottom:0; border-radius:7px; background:linear-gradient(90deg,#E7BF70 0%,#58A6FF 70%,#69DA9B 100%); }
.stop { border:1px solid #2F6B4C; background:linear-gradient(180deg,#10251B,#121512); border-radius:8px; padding:12px 14px; }
.go { border:1px solid var(--border); background:var(--raised); border-radius:8px; padding:12px 14px; }
.steps { display:flex; gap:4px; } .steps i { flex:1; height:6px; border-radius:3px; background:var(--border); } .steps i.on { background:#58A6FF; } .steps.ok i.on { background:#69DA9B; }
</style>"""


def steps(done, total=10, ok=False):
    return f'<div class="steps{" ok" if ok else ""}">' + "".join(f'<i class="{"on" if i < done else ""}"></i>' for i in range(total)) + "</div>"


def ok_title(text, size=16):
    return f'<div class="row" style="gap:8px;color:{OK};font-weight:700;font-size:{size}px">{ic("check", OK, size + 2, 2.4)}{text}</div>'


def characters(rows, heading="PERSONAJES", foot=""):
    out = "".join(f"""<div class="entry {"on" if name == NAME else ""}"><span class="av solid">{av}</span><div style="flex:1;min-width:0"><b style="font-weight:600">{name}</b>
<div class="small secondary">{sub}</div>{state}</div></div>""" for av, name, sub, state in rows)
    return f"""<div class="panel" style="padding:14px;display:flex;flex-direction:column;gap:2px;min-height:0">
<div class="spread" style="margin-bottom:8px"><h3>Voces</h3>{btn("Añadir personaje", "compact", "plus")}</div>
<div class="small muted" style="margin:6px 0 4px;font-weight:600">{heading}</div>{out}
<div class="small muted" style="margin:12px 0 4px;font-weight:600">POR CONFIRMAR</div>
<div class="entry"><span class="av" style="border-color:{ACCENT}">{ic("wave", ACCENT, 14)}</span><div>
<b style="font-weight:600">Muestras por asignar</b><div class="small secondary">31 de 55 · de 12 archivos preparados</div></div></div>{foot}</div>"""


def line(text, color=OK):
    return f'<div class="small" style="color:{color}">{text}</div>'


TODAY = [("CV", "Capitana Vega", "24 referencias · exigencia automática", line("✓ Se reconoce · respuestas 98 % estables")),
         ("RK", NAME, "14 referencias · exigencia automática", line("✓ Se reconoce · respuestas 96 % estables")),
         ("DZ", NEXT, "2 referencias · le falta 1", line("● Faltan muestras", WARN))]


def frame(caption):
    return (f'<div style="position:relative;width:100%;aspect-ratio:16/8.4;border-radius:8px;overflow:hidden;background:linear-gradient(135deg,#1b2433,#0d1117 55%,#14303a);border:1px solid var(--border)">'
            f'<div style="position:absolute;left:36%;top:26%;width:22%;height:62%;border-radius:12px;background:#5a6a78;opacity:.85"></div>'
            f'<div style="position:absolute;left:41%;top:10%;width:12%;height:20%;border-radius:8px;background:#a9bccb;opacity:.8"></div>'
            f'<div style="position:absolute;left:0;right:0;bottom:0;padding:6px 10px;background:linear-gradient(transparent,#000a);font-size:13px">{caption}</div></div>')


def deck():
    answers = "".join(f'<span class="btn compact"><span class="key">{i + 1}</span>{a}</span>'
                      for i, a in enumerate([f"Es {NAME}", f"Es {NAME}, con ruido", "No está claro", "No", "Capitana Vega", "+ Otro personaje"]))
    return f"""<div class="spread small secondary"><span>Sugerencias de {NAME} · 1 de 3</span><span>{btn("Saltar", "compact")} {btn("Anterior", "compact", "chevl")}</span></div>
<div style="height:4px;border-radius:2px;background:var(--border)"><div style="width:33%;height:4px;border-radius:2px;background:{ACCENT}"></div></div>
<div style="display:grid;grid-template-columns:.8fr 1fr;gap:18px;align-items:start"><div>{frame("«Unidad K-9 lista para el servicio.»")}
<div class="row" style="gap:8px;margin-top:10px">{btn("Reproducir", "primary compact", "play", "#0A0A08")}{btn("Repetir la sugerencia", "compact", "undo")}</div></div>
<div style="display:flex;flex-direction:column;gap:7px"><div class="spread"><b style="font-weight:600">Este momento · 8:21–8:29</b><span class="small secondary">2 frases, en orden</span></div>
<div class="prow" style="align-items:flex-start;border-color:var(--accent);background:var(--selected-soft);padding:12px 14px">{play(32)}<div style="flex:1">
<b style="font-weight:600;font-size:18px">«Unidad K-9 lista para el servicio.»</b><div class="small secondary" style="margin-top:2px">Patrulla.S01E04.mkv · 8:24 · 2,1 s</div>
<div class="row" style="gap:7px;margin-top:10px;flex-wrap:wrap">{answers}</div>
<div class="row" style="gap:10px;margin-top:11px">{btn("Confirmar y siguiente", "primary compact", "check", "#0A0A08", "opacity:.5")}<span class="small muted">Contéstala para confirmar, o sáltala.</span></div></div></div>
<div class="prow" style="padding:7px 12px">{play(26)}<div><span style="font-weight:600">«Pues que se note.»</span><div class="small secondary">8:27 · Capitana Vega</div></div></div></div></div>"""


def meter(percent=96):
    return f"""<div style="min-width:0"><b style="font-weight:600;font-size:15px">Cuánto se ha asentado el reconocimiento de {NAME}</b>
<div class="small secondary" style="margin:2px 0 6px">Exigencia automática · parecido mínimo 33 % · ventaja 10 % · <span style="color:{ACCENT}">Fijarla a mano</span></div>
<div class="spread small" style="margin-bottom:3px"><span class="muted">Aprendiendo</span><b>{percent} %</b><span class="muted">Estable</span></div>
<div class="gauge"><i style="width:{percent}%"></i></div></div>"""


def today_box():
    return f"""<div class="go"><div class="small secondary">Con esta exigencia, en todo el proyecto</div>
<div style="font-size:21px;font-weight:700;margin-top:4px">1.180 frases</div><div class="small secondary">41 min · 12 archivos</div>
<div class="small secondary" style="margin-top:5px">Otras 640 dudosas las decides en la Biblioteca</div></div>"""


def foot(box, cols="1fr 300px"):
    return f'<div style="margin-top:auto;border-top:1px solid var(--border);padding-top:12px;display:grid;grid-template-columns:{cols};gap:20px;align-items:start">{meter()}{box}</div>'


def panel(inner):
    return f'<div class="panel" style="padding:16px 22px;display:flex;flex-direction:column;gap:11px;min-height:0;overflow:hidden">{inner}</div>'


def found(count="1.180", rest="41 min · 12 archivos", doubtful="640"):
    return f"""<div class="small" style="margin-top:7px;padding-top:7px;border-top:1px solid var(--border)"><b>{count} frases</b> <span class="secondary">· {rest}</span></div>
<div class="small secondary">Otras {doubtful} dudosas las decides en la Biblioteca, no aquí.</div>"""


# ================================================================= 264 · where it says that a character has enough
def in_the_box():
    box = f"""<div class="stop">{ok_title("Ya puedes parar con " + NAME)}
<div class="small secondary" style="margin-top:4px">Tus últimas respuestas ya casi no cambian lo que se reconoce.</div>{found()}
<div style="margin-top:9px">{btn("Seguir con " + NEXT, "primary compact", "chev", "#0A0A08")}</div></div>"""
    page("264-cuando-parar-A-en-el-recuadro", body(characters(TODAY), panel(deck() + foot(box, "1fr 390px"))),
         tip="Cada voz necesita pocas referencias, pero variadas: tranquilo, gritando, susurrando.")


def card_once():
    def figure(value, text, color=TEXT):
        return f'<div class="go" style="flex:1;text-align:left"><div style="font-size:24px;font-weight:700;color:{color}">{value}</div><div class="small secondary">{text}</div></div>'
    card = f"""<div class="stop" style="padding:24px 28px;display:flex;flex-direction:column;gap:16px">
<div>{ok_title("Ya puedes parar con " + NAME, 22)}<div class="secondary" style="margin-top:6px">Con 14 referencias, tus 5 últimas respuestas solo han cambiado 4 de cada 100 frases suyas. Con más, apenas mejoraría.</div></div>
<div class="row" style="gap:12px;align-items:stretch">{figure("1.180 frases", "reconocidas · 41 min en 12 archivos")}{figure("640 dudosas", "las decides en la Biblioteca, no aquí", SECONDARY)}</div>
<div class="prow" style="justify-content:space-between"><div class="row" style="gap:12px"><span class="av solid" style="width:32px;height:32px;border-radius:50%;border:1px solid var(--secondary);display:inline-flex;align-items:center;justify-content:center;font-size:12px;flex:none">DZ</span>
<div><b style="font-weight:600">Lo que más ayuda ahora: {NEXT}</b><div class="small secondary">Tiene 2 referencias. Con 8, Clipper también distingue su voz de las demás.</div></div></div><div style="width:150px">{steps(2, 8)}</div></div>
<div class="row" style="gap:10px">{btn("Seguir con " + NEXT, "primary", "chev", "#0A0A08")}{btn("Ir a Extracción")}{btn("Seguir con " + NAME)}<span class="small muted" style="margin-left:6px">Solo sale una vez por personaje.</span></div></div>"""
    head = f'<div class="spread small secondary"><span>Sugerencias de {NAME}</span><span>{btn("Anterior", "compact", "chevl")}</span></div>'
    page("264-cuando-parar-B-tarjeta-al-llegar", body(characters(TODAY), panel(head + card + foot(today_box()))),
         tip="«Anterior» vuelve a tu última respuesta, por si quieres cambiarla.")


def in_the_list():
    rows = [("CV", "Capitana Vega", "24 referencias", f'<div style="margin:5px 0 3px">{steps(10, ok=True)}</div>' + line("✓ No necesita más")),
            ("RK", NAME, "14 referencias", f'<div style="margin:5px 0 3px">{steps(10, ok=True)}</div>' + line("✓ Ya puedes parar")),
            ("DZ", NEXT, "2 de 10 referencias", f'<div style="margin:5px 0 3px">{steps(2)}</div>' + line("→ Sigue por aquí", ACCENT))]
    end = f"""<div style="margin-top:auto;border-top:1px solid var(--border);padding-top:12px"><b style="font-weight:600">2 de 3 personajes listos</b>
<div class="small secondary" style="margin:2px 0 9px">Puedes extraer ya: a {NEXT} aún no se le reconoce.</div>{btn("Ir a Extracción", "compact", "chev")}</div>"""
    page("264-cuando-parar-C-en-la-lista", body(characters(rows, "PERSONAJES", end), panel(deck() + foot(today_box()))),
         tip="Cuando un personaje está listo, pasa al siguiente: ayuda a distinguirlos a todos.")


# ================================================================= 265 · the states the three share
def states():
    def state(title, when, box):
        return f'<div><div class="eyebrow" style="margin-bottom:3px">{title}</div><div class="small muted" style="margin-bottom:7px;min-height:36px">{when}</div>{box}</div>'
    def go(title, text, bar, color=TEXT, figures=""):
        return f'<div class="go"><b style="font-size:16px;color:{color}">{title}</b><div class="small secondary" style="margin:4px 0 9px">{text}</div>{bar}{figures}</div>'
    def stop(title, text, figures, action):
        return f'<div class="stop">{ok_title(title)}<div class="small secondary" style="margin-top:4px">{text}</div>{figures}<div style="margin-top:9px">{action}</div></div>'
    cells = [
        state("1 · Aún no se reconoce", "Menos de 3 referencias.", go(f"A {NEXT} le falta 1 referencia", "Con 3, Clipper empieza a reconocer su voz.", steps(2), WARN)),
        state("2 · Sigue", "De 3 a 9 referencias.", go("Sigue: 6 de 10 referencias", "Busca frases distintas: tranquilo, gritando, susurrando, de lejos.", steps(6), TEXT, found("940", "33 min · 12 archivos", "810"))),
        state("3 · Casi", "10 o más, y tus últimas respuestas aún cambian bastante lo que se reconoce.", go("Casi: unas pocas más", "Tus 5 últimas respuestas han cambiado 16 de cada 100 frases.", steps(10), TEXT, found("1.090", "38 min · 12 archivos", "720"))),
        state("4 · Ya puedes parar", "10 o más y un 95 % estable, o 20 o más aunque el porcentaje aún salte.", stop(f"Ya puedes parar con {NAME}", "Tus últimas respuestas ya casi no cambian lo que se reconoce.", found(), btn("Seguir con " + NEXT, "primary compact", "chev", "#0A0A08"))),
        state("5 · Solo hay un personaje", "Está listo y ningún otro tiene 8 respuestas.", stop(f"Ya puedes parar con {NAME}", "Si quieres menos dudosas, ayuda más dar 8 respuestas a otro personaje que seguir con este.", found(), btn("Ver las muestras", "primary compact", "chev", "#0A0A08"))),
        state("6 · Todos listos", "Ningún personaje necesita más.", stop("Ya puedes extraer", "Tus 3 personajes están listos.", found("3.460", "2 h 4 min · 12 archivos", "1.520"), btn("Ir a Extracción", "primary compact", "chev", "#0A0A08"))),
    ]
    inner = f"""<div><h2 style="font-size:22px">Lo que dice el aviso en cada momento</h2><div class="small secondary" style="margin-top:3px">Los mismos textos en A, B y C. Nunca impide seguir confirmando, y las dudosas dejan de salir en amarillo: no son trabajo pendiente aquí.</div></div>
<div style="display:grid;grid-template-columns:repeat(3,1fr);gap:20px 22px;margin-top:6px;align-items:start">{"".join(cells)}</div>"""
    page("265-cuando-parar-comun", banner() + f'<div style="flex:1;min-height:0;display:flex;flex-direction:column">{panel(inner)}</div>', tip="Si cambias una respuesta, el aviso puede volver a «Casi».")


in_the_box()
card_once()
in_the_list()
states()
