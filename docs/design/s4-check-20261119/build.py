"""Generate the mockups of a character's «Por confirmar» (D90) as HTML; render.ps1 makes the PNGs.

D90: once a character is recognized, the Voices tab's left panel shows a «Por confirmar» entry for
it, with its doubtful phrases first and then a few phrases already attributed to it from different
files, answered with the same chips as «Muestras por asignar»; «Está bien así» closes it, and it comes
back only with new phrases. The per-file notice «voz que no reconoce nadie» goes away. Screen 55 has
three alternatives and a sheet of states. It reuses the helpers and styles of the S4 mockups
(../s4-voices-20261119/build.py and s4.css); interface copy is Spanish, lines are invented.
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
s4.CSS = s4.CSS[:-1] + ["../../s4-voices-20261119/s4.css", "../s4check.css"]
s4.VERSION = "0.5.1"
ic, btn, pill, sample, chip, who, okst, warnst, mutest = (s4.ic, s4.btn, s4.pill, s4.sample, s4.chip, s4.who,
                                                          s4.okst, s4.warnst, s4.mutest)
ACCENT, SECONDARY, MUTED, OK, WARN = s4.ACCENT, s4.SECONDARY, s4.MUTED, s4.OK, s4.WARN

NAMES = ["Mando", "Greef Karga", "Cara Dune", "Kuiil"]

DOUBTFUL = [("Keep your distance until I give the signal.", "S01E06 · 18:22 · 2,4 s", 31),
            ("I said I'd bring him back.", "S01E07 · 09:41 · 1,7 s", 32),
            ("Not here. Not now.", "S01E02 · 03:15 · 1,2 s", 33),
            ("Is that what the guild told you?", "S01E08 · 27:03 · 2,0 s", 34)]
ATTRIBUTED = [("I can bring you in warm, or I can bring you in cold.", "S01E01 · 02:11 · 3,1 s", 41),
              ("This is the way.", "S01E03 · 30:48 · 1,1 s", 42),
              ("Stay in the ship.", "S01E05 · 12:09 · 1,0 s", 43),
              ("We leave at first light.", "S01E04 · 40:27 · 1,6 s", 44)]


def chips_row(chosen=None):
    row = '<span class="ask">¿Quién habla?</span>'
    for n in NAMES:
        row += chip(n, chosen == n)
    row += chip("+ Otro personaje", kind="add")
    row += '<span style="width:10px"></span>'
    row += chip("No es de la lista", chosen == "otra", "neg")
    row += chip("Varias voces o no se entiende", chosen == "mezcla", "neg")
    return row


def now_tag(kind):
    return (f'<span class="now doubt">Ahora: a revisión · 31 % parecida</span>' if kind == "doubt"
            else f'<span class="now ok">Ahora: de Mando · 44 % parecida</span>')


def review_row(line, kind, chosen=None):
    text, meta, seed = line
    return sample(text, f"{meta} · {now_tag(kind)}", seed, chips_row(chosen), "done" if chosen else "")


def left(selected="mando", pool_on=False, with_greef=True, mando_entry=True):
    items = '<div class="gcap4" style="margin-top:0">PERSONAJES</div>'
    items += who("MA", "Mando", "5 referencias · exigencia normal", okst("Se reconoce"), selected == "mando-char")
    items += who("GK", "Greef Karga", "4 referencias · exigencia normal", okst("Se reconoce"))
    items += who("CD", "Cara Dune", "2 referencias · le falta 1", warnst("Faltan muestras"))
    items += who("KU", "Kuiil", "Sin referencias todavía", mutest("Asígnale muestras"))
    items += '<div class="gcap4">POR CONFIRMAR</div>'
    items += who(ic("wave", ACCENT if pool_on else SECONDARY, 16), "Muestras por asignar", "18 de 24 · de 9 episodios preparados",
                 "", pool_on, unknown=True)
    if mando_entry:
        items += who("MA", "Revisar a Mando", "4 dudosas · 4 que ya son suyas", warnst("Revísalas"), selected == "mando", unknown=True)
    if with_greef:
        items += who("GK", "Revisar a Greef Karga", "2 dudosas · 4 que ya son suyas", warnst("Revísalas"), selected == "greef", unknown=True)
    return items


def grid(left_html, right_html):
    return (f'<div style="display:grid;grid-template-columns:330px 1fr;gap:16px;height:566px">'
            f'{s4.left_panel(left_html)}{right_html}</div>')


INTRO = ("Mando ya se reconoce. Estas frases se parecen a su voz: primero las dudosas, después algunas que ya son suyas, "
         "de episodios distintos. Escucha y di quién habla; lo que no revises se queda como está.")


# ================================================================= 55 A · its own panel
def check_a():
    body = s4.banner("ma")
    rows = ('<div class="gcap4" style="margin:2px 0 0 2px">DUDOSAS · IRÍAN A REVISIÓN</div>'
            + review_row(DOUBTFUL[0], "doubt", "Mando") + review_row(DOUBTFUL[1], "doubt", "otra")
            + review_row(DOUBTFUL[2], "doubt")
            + '<div class="gcap4" style="margin:6px 0 0 2px">YA SON SUYAS · DE EPISODIOS DISTINTOS</div>'
            + review_row(ATTRIBUTED[0], "ok") + review_row(ATTRIBUTED[1], "ok"))
    right = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<div class="spread" style="align-items:flex-start"><div><h2 style="font-size:22px">Revisar a Mando</h2>
<div class="small secondary" style="margin-top:3px;max-width:760px">{INTRO}</div></div>
<div class="row" style="gap:10px">{pill("2 de 8 revisadas", "info")}{btn("Otras 10", "compact", "refresh")}{btn("Está bien así", "compact", "check")}</div></div>
{rows}</div>"""
    body += grid(left("mando"), right)
    s4.page("55-revisar-A-panel-propio", body,
            tip="No hace falta revisar para extraer: Mando ya se reconoce. Revisar afina lo dudoso y lo convierte en referencias.")


# ================================================================= 55 B · inside the character
def check_b():
    body = s4.banner("ma")
    seg = ('<div class="seg"><span class="on">Por confirmar <b>8</b></span><span>Referencias <b>5</b></span>'
           '<span>Exigencia y recuento</span></div>')
    rows = (review_row(DOUBTFUL[0], "doubt", "Mando") + review_row(DOUBTFUL[1], "doubt", "otra")
            + review_row(DOUBTFUL[2], "doubt") + review_row(DOUBTFUL[3], "doubt")
            + review_row(ATTRIBUTED[0], "ok"))
    right = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:8px;min-height:0;overflow:hidden">
<div class="spread" style="align-items:flex-start"><div><div class="row" style="gap:10px"><h2 style="font-size:22px">Mando</h2>{pill("✓ 5 referencias", "ok")}</div>
<div class="small secondary" style="margin-top:3px;max-width:760px">{INTRO}</div></div>
<div class="row" style="gap:8px">{btn("Está bien así", "compact", "check")}<span class="btn icon compact">{ic("dots")}</span></div></div>
<div class="spread">{seg}<div class="count-inline"><span class="secondary small">Con esta exigencia</span> <b>214 frases</b> <span class="secondary small">· 11 min · 25 archivos ·</span> <span class="state-warn small">23 dudosas</span></div></div>
{rows}</div>"""
    body += grid(left("mando"), right)
    s4.page("55-revisar-B-en-el-personaje", body,
            tip="Al contestar, el recuento de abajo cambia en el momento: ves cuántas frases ganan o pierden Mando y la revisión.")


# ================================================================= 55 C · one at a time
def check_c():
    body = s4.banner("ma")
    text, meta, seed = DOUBTFUL[2]
    big = s4.mini(seed, 520, 64).replace('class="mini"', 'class="mini big"')
    keys = "".join(f'<span class="key">{n}</span>' for n in ("1", "2", "3", "4"))
    right = f"""<div class="panel" style="padding:16px 20px;display:flex;flex-direction:column;gap:14px;min-height:0">
<div class="spread" style="align-items:flex-start"><div><h2 style="font-size:22px">Revisar a Mando</h2>
<div class="small secondary" style="margin-top:3px;max-width:760px">{INTRO}</div></div>
<div class="row" style="gap:10px">{pill("3 de 8", "info")}{btn("Está bien así", "compact", "check")}</div></div>
<div class="progress8">{"".join('<i class="done"></i>' if i < 2 else ('<i class="cur"></i>' if i == 2 else '<i></i>') for i in range(8))}</div>
<div class="card1">
<div class="row" style="gap:18px"><span class="pb big">{ic("play", "#F4F1EB", 20, 1.5, "#F4F1EB")}</span>
<div style="min-width:0"><div class="q big">«{text}»</div><div class="m">{meta} · {now_tag("doubt")}</div></div></div>
{big}
<div class="row" style="gap:6px;flex-wrap:wrap">{chips_row()}</div>
<div class="spread small muted"><span>Teclas: {keys} un personaje · O no es de la lista · V varias voces · Espacio escuchar</span>
<span class="row" style="gap:12px"><span class="link">← Anterior</span><span class="link">Saltar →</span></span></div>
</div>
<div class="small secondary">Después: 1 dudosa más y 4 que ya son suyas.</div></div>"""
    body += grid(left("mando"), right)
    s4.page("55-revisar-C-una-a-una", body,
            tip="Una frase cada vez, con el teclado: escuchas, pulsas una tecla y pasa a la siguiente.")


# ================================================================= 55 sheet of states
def check_sheet():
    appears = f"""{who("MA", "Mando", "3 referencias · exigencia normal", okst("Se reconoce"))}
{who("MA", "Revisar a Mando", "6 dudosas · 4 que ya son suyas", warnst("Revísalas"), unknown=True)}
<div class="small secondary" style="line-height:1.45">Aparece al llegar al mínimo de referencias. No hace falta para extraer.</div>"""
    answered = review_row(DOUBTFUL[1], "doubt", "Greef Karga").replace('class="smp', 'class="smp narrow')
    answered += '<div class="small secondary" style="line-height:1.45">No era Mando: era Greef Karga, y ahora es una referencia de Greef. Con «No es de la lista» enseña a no confundir.</div>'
    fine = f"""<div class="row" style="gap:10px">{ic("check", OK, 16)}<b style="font-weight:600">Está bien así</b></div>
<div class="small secondary" style="line-height:1.45">La entrada se va. Lo que no revisaste se queda como estaba: lo suyo, suyo; lo dudoso, a revisión.</div>"""
    back = f"""{who("MA", "Revisar a Mando", "5 frases nuevas de 2 fuentes", warnst("Revísalas"), unknown=True)}
<div class="small secondary" style="line-height:1.45">Vuelve solo cuando nuevas fuentes preparadas traen frases suyas que nadie ha revisado.</div>"""
    only_ok = f"""{who("GK", "Revisar a Greef Karga", "Ninguna dudosa · 6 que ya son suyas", warnst("Revísalas"), unknown=True)}
<div class="small secondary" style="line-height:1.45">Sin dudosas, enseña solo frases que ya son suyas, de episodios distintos, para comprobar que no se cuela nadie.</div>"""
    nonotice = f"""<div class="gcap4" style="margin:0">POR CONFIRMAR</div>
{who(ic("wave", SECONDARY, 16), "Muestras por asignar", "18 de 24 · de 25 archivos", "", unknown=True)}
{who("MA", "Revisar a Mando", "4 dudosas · 4 que ya son suyas", warnst("Revísalas"), unknown=True)}
<div class="small secondary" style="line-height:1.45">Ya no hay una entrada por episodio con «voz que no reconoce nadie» (D90).</div>"""
    body = f"""<div class="eyebrow">55 · REVISAR A UN PERSONAJE · ESTADOS COMUNES A A, B Y C</div><h1>Lo que puede pasar al revisar</h1>
<div class="lead">Una revisión opcional por personaje reconocido (D90): sus frases dudosas primero y algunas que ya son suyas, contestadas con los chips de siempre.
Se dibujan con el estilo de A.</div>
<div class="cases" style="grid-template-columns:1fr 1fr 1fr">{s4.case(1, "Llega al mínimo", "aparece la entrada", appears)}
{s4.case(2, "No era él", "la respuesta enseña", answered)}
{s4.case(3, "Está bien así", "se cierra", fine)}
{s4.case(4, "Fuentes nuevas", "vuelve con lo nuevo", back)}
{s4.case(5, "Sin dudosas", "solo comprobación", only_ok)}
{s4.case(6, "Sin aviso por episodio", "sustituye a D86", nonotice)}</div>"""
    s4.sheet("55-revisar-hoja-estados", body)


for build in (check_a, check_b, check_c, check_sheet):
    build()
print("html files:", len(list(s4.OUT.glob("*.html"))))
