"""Generate the mockups of a character's self-adjusting strictness and its meter (my idea after D90).

Screen 56: in a character's page, Clipper sets the strictness itself from the answers (the minimum just
above the most similar voice rejected with «No», Normal until there is one) and a meter shows how sure
recognition is: of the phrases of the project that look like the character, the share already decided
(the rest would go to review). Three alternatives and a sheet of states. Reuses the S4 mockups' helpers
and styles; interface copy is Spanish, lines and numbers are illustrative.
"""

import importlib.util
from pathlib import Path

HERE = Path(__file__).parent
S4 = HERE.parent / "s4-voices-20261119" / "build.py"
spec = importlib.util.spec_from_file_location("s4mock", S4)
s4 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(s4)  # regenerates the S4 pages unchanged (the builder is deterministic)

s4.OUT = HERE / "html"
s4.OUT.mkdir(exist_ok=True)
s4.CSS = s4.CSS[:-1] + ["../../s4-voices-20261119/s4.css", "../meter.css"]
s4.VERSION = "0.5.3"
ic, btn, pill, sample, who, okst, warnst, mutest = s4.ic, s4.btn, s4.pill, s4.sample, s4.who, s4.okst, s4.warnst, s4.mutest
ACCENT, SECONDARY, MUTED, OK, WARN = s4.ACCENT, s4.SECONDARY, s4.MUTED, s4.OK, s4.WARN


def left(selected="mando", state=None):
    items = '<div class="gcap4" style="margin-top:0">POR CONFIRMAR</div>'
    items += who(ic("wave", SECONDARY, 16), "Muestras por asignar", "9 de 24 · de 25 archivos preparados", "", unknown=True)
    items += '<div class="gcap4">PERSONAJES</div>'
    items += who("MA", "Mando", "12 referencias · 5 descartadas", state or okst("Se reconoce · 88 % seguro"), selected == "mando")
    items += who("GK", "Greef Karga", "2 referencias · le faltan 1", warnst("Faltan muestras"))
    return items


def refs_and_suggestions(n_refs=2, n_sugg=2):
    rows = ""
    refs = [("This is the way.", "S01E03 · 30:48 · 1,1 s · confirmada por ti", 42),
            ("I can bring you in warm, or I can bring you in cold.", "S01E01 · 02:11 · 3,1 s · confirmada por ti", 41)]
    for text, meta, seed in refs[:n_refs]:
        rows += sample(text, meta, seed, f'<span class="ref">{ic("check", OK, 12)}Referencia</span><span class="link" style="margin-left:6px">Quitar</span>', "done", wide=True)
    sugg = [("Keep your distance until I give the signal.", "S01E06 · 18:22 · 2,4 s", 31, "Muy parecida", "info"),
            ("We leave at first light.", "S01E04 · 40:27 · 1,6 s", 44, "Ya es de Mando", "ok")]
    for text, meta, seed, tag, kind in sugg[:n_sugg]:
        rows += sample(text, meta, seed, f'<span class="pill {kind}" style="margin-right:6px">{tag}</span>{btn("Es Mando", "compact accent-outline", "check")}{btn("No está claro", "compact")}{btn("No", "compact", "x")}', wide=True)
    return rows


def header(extra=""):
    return f"""<div class="spread" style="align-items:flex-start"><div><div class="row" style="gap:10px"><h2 style="font-size:22px">Mando</h2>{pill("✓ 12 referencias", "ok")}{extra}</div>
<div class="small secondary" style="margin-top:3px;max-width:820px">Ya se reconoce su voz. Las sugerencias aprenden de cada respuesta: confirmar una la convierte en referencia, y «No» la marca como «No es de la lista».</div></div>
<div class="row" style="gap:8px">{btn("Buscar más muestras", "compact", "search")}<span class="btn icon compact">{ic("dots")}</span></div></div>"""


def gauge(pct, big=True):
    w = 520 if big else 260
    return (f'<div class="gauge{" big" if big else ""}" style="width:{w}px"><div class="zones"><i class="z1"></i><i class="z2"></i><i class="z3"></i></div>'
            f'<div class="fill" style="width:{pct}%"></div><div class="needle" style="left:{pct}%"></div></div>'
            f'<div class="zlabels" style="width:{w}px"><span>Aprendiendo</span><span>Casi listo</span><span>Seguro</span></div>')


# ================================================================= 56 A · the meter replaces the steps
def meter_a():
    body = s4.banner("ma")
    block = f"""<div class="meterblock"><div>
<div class="spread" style="margin-bottom:8px"><div style="font-weight:600">Seguridad al reconocer a Mando</div>
<span class="small muted">Exigencia automática · parecido mínimo 31 % · ventaja 10 % · <span class="link">Fijarla a mano</span></span></div>
{gauge(88)}
<div class="small secondary" style="margin-top:8px">De las frases del proyecto que se parecen a Mando, Clipper ya decide el <b>88 %</b>; el resto irían a revisión.
Sube al confirmar o descartar sugerencias: la exigencia se ajusta sola con tus respuestas.</div></div>
<div class="count"><div class="small secondary">Ahora, en todo el proyecto</div>
<div class="row" style="gap:16px;align-items:baseline"><span class="n">1.294 frases</span><span class="secondary">37 min · 25 archivos</span></div>
<div class="small state-warn">176 dudosas irían a revisión</div></div></div>"""
    right = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:9px;min-height:0;overflow:hidden">
{header()}{refs_and_suggestions()}{block}</div>"""
    body += (f'<div style="display:grid;grid-template-columns:330px 1fr;gap:16px;height:566px">'
             f'{s4.left_panel(left())}{right}</div>')
    s4.page("56-medidor-A-en-lugar-de-pasos", body,
            tip="La exigencia ya no se elige: se ajusta sola. «Fijarla a mano» sigue ahí por si la quieres fija.")


# ================================================================= 56 B · compact meter in the header
def meter_b():
    body = s4.banner("ma")
    mini = f"""<div class="minimeter"><span class="small secondary">Seguridad</span>{gauge(88, big=False)}<b>88 %</b></div>"""
    right = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:9px;min-height:0;overflow:hidden">
{header(mini)}{refs_and_suggestions(2, 3 if False else 2)}
<div class="advanced"><span class="row" style="gap:8px">{ic("chevr", SECONDARY, 14)}<b style="font-weight:600">Exigencia</b></span>
<span class="small muted">Automática: parecido mínimo 31 % · ventaja 10 % · 176 dudosas irían a revisión</span><span class="link">Fijarla a mano</span></div></div>"""
    body += (f'<div style="display:grid;grid-template-columns:330px 1fr;gap:16px;height:566px">'
             f'{s4.left_panel(left())}{right}</div>')
    s4.page("56-medidor-B-en-la-cabecera", body,
            tip="El medidor queda a la vista junto al nombre; la exigencia automática se despliega solo si la quieres ver.")


# ================================================================= 56 C · meter with its progress
def meter_c():
    body = s4.banner("ma")
    points = [52, 61, 64, 70, 74, 73, 79, 83, 86, 88]
    w, h = 420, 70
    path = " ".join(f"{'M' if i == 0 else 'L'}{i * w / (len(points) - 1):.0f},{h - p * h / 100:.0f}" for i, p in enumerate(points))
    spark = (f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}"><path d="{path}" fill="none" stroke="{ACCENT}" stroke-width="2.4"/>'
             f'<circle cx="{w}" cy="{h - 88 * h / 100:.0f}" r="4" fill="{ACCENT}"/></svg>')
    block = f"""<div class="meterblock c"><div>
<div class="spread" style="margin-bottom:6px"><div style="font-weight:600">Seguridad al reconocer a Mando · <span style="color:{OK}">88 %</span></div>
<span class="small muted">Exigencia automática (31 %) · <span class="link">Fijarla a mano</span></span></div>
<div class="row" style="gap:22px;align-items:flex-end">{spark}<div class="small secondary" style="max-width:300px;line-height:1.45">Cómo ha subido con tus últimas 10 respuestas.<br>
<b style="color:#F4F1EB">Siguiente paso:</b> 4 sugerencias dudosas más y pasará del 90 %.</div></div></div>
<div class="count"><div class="small secondary">Ahora, en todo el proyecto</div>
<div class="row" style="gap:16px;align-items:baseline"><span class="n">1.294 frases</span><span class="secondary">37 min · 25 archivos</span></div>
<div class="small state-warn">176 dudosas irían a revisión</div></div></div>"""
    right = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:9px;min-height:0;overflow:hidden">
{header()}{refs_and_suggestions(1, 2)}{block}</div>"""
    body += (f'<div style="display:grid;grid-template-columns:330px 1fr;gap:16px;height:566px">'
             f'{s4.left_panel(left())}{right}</div>')
    s4.page("56-medidor-C-con-progreso", body,
            tip="La línea enseña lo que aporta cada respuesta; el siguiente paso dice cuánto falta para estar seguro.")


# ================================================================= 56 sheet of states
def meter_sheet():
    few = f"""<div style="font-weight:600">Seguridad al reconocer a Greef Karga</div>{gauge(0, big=False)}
<div class="small secondary" style="line-height:1.45">Le falta 1 referencia: el medidor empieza cuando se reconoce su voz (3 referencias).</div>"""
    norej = f"""<div style="font-weight:600">Seguridad · 64 %</div>{gauge(64, big=False)}
<div class="small secondary" style="line-height:1.45">Aún no has descartado ninguna voz: la exigencia es la Normal (35 %). Cada «No» le enseña dónde poner el límite.</div>"""
    manual = f"""<div style="font-weight:600">Seguridad · 81 %</div>{gauge(81, big=False)}
<div class="small secondary" style="line-height:1.45">Exigencia fijada a mano: Estricta (40 %). <span class="link">Volver a automática</span></div>"""
    drop = f"""<div style="font-weight:600">Seguridad · 79 % <span class="small state-warn">▼ 6</span></div>{gauge(79, big=False)}
<div class="small secondary" style="line-height:1.45">Un «No» a una frase que ya era suya: la exigencia sube y algunas frases vuelven a dudosas. Es normal que baje un poco antes de subir.</div>"""
    sure = f"""<div style="font-weight:600">Seguridad · 96 % <span class="small state-ok">Seguro</span></div>{gauge(96, big=False)}
<div class="small secondary" style="line-height:1.45">Quedan pocas dudosas. Puedes seguir, pero ya no hace falta para extraer.</div>"""
    left_state = f"""{who("MA", "Mando", "12 referencias · 5 descartadas", okst("Se reconoce · 88 % seguro"))}
<div class="small secondary" style="line-height:1.45">El panel izquierdo muestra el medidor en el estado del personaje.</div>"""
    body = f"""<div class="eyebrow">56 · EXIGENCIA AUTOMÁTICA Y MEDIDOR · ESTADOS COMUNES A A, B Y C</div><h1>Lo que puede pasar con el medidor</h1>
<div class="lead">La exigencia se ajusta sola con tus respuestas: justo por encima de la voz descartada que más se parece al personaje, y Normal mientras no descartes ninguna.
El medidor es la parte de las frases que se le parecen que Clipper ya decide; el resto iría a revisión. Se dibujan con el estilo de A.</div>
<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{s4.case(1, "Faltan referencias", "aún no mide", few)}
{s4.case(2, "Sin descartes", "exigencia Normal", norej)}
{s4.case(3, "Fijada a mano", "Personalizar", manual)}
{s4.case(4, "Baja tras un «No»", "y vuelve a subir", drop)}
{s4.case(5, "Seguro", "pocas dudosas", sure)}
{s4.case(6, "En el panel izquierdo", "estado del personaje", left_state)}</div>"""
    s4.sheet("56-medidor-hoja-estados", body)


for build in (meter_a, meter_b, meter_c, meter_sheet):
    build()
print("html files:", len(list(s4.OUT.glob("*.html"))))
