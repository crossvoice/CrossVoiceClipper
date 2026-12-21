"""Generate the M1 mockups of the language model's extra memory (llama-server's --cache-ram) as HTML; render.ps1 makes the PNGs.

Screen 201: a row in Ajustes, in the group Procesado, with three alternatives for its control; the page and its rows are M3's (180 A1).
Screen 202: the same setting in Modelos, with three alternatives for its place; the page is M1's (172 A). Both read those generators'
helpers without running them. Interface copy is Spanish, my language.
"""

from pathlib import Path

HERE = Path(__file__).parent
source = (HERE.parent / "m3-clip-loudness-20261221" / "build.py").read_text(encoding="utf-8")
m3 = {"__file__": str(HERE / "build.py"), "__name__": "m3"}
exec(compile(source[:source.rindex("\nalt_a()\n")], "m3", "exec"), m3)
set_row, set_group, toggle = m3["set_row"], m3["set_group"], m3["toggle"]

TITLE = "Memoria extra del modelo de lenguaje"
TEXT = ("Guarda en la memoria del PC lo que el modelo ya ha leído, para no volver a leerlo. Más memoria ahorra algo de tiempo; "
        "menos deja más sitio libre. Se aplica la próxima vez que se cargue el modelo.")


def settings(name, control, tip):
    on = f'{toggle(True)}<span class="small" style="margin-left:6px">Activada</span>'
    body = m3["settings_header"]("GESTIÓN GLOBAL", "Ajustes", "Preferencias que comparten todos tus proyectos.")
    lang = set_row("globe", "Idioma", "El de la interfaz y el de la traducción de los clips.", '<div class="field select" style="width:200px">Español</div>')
    rows = set_row("volume", "Reducción de ruido de fondo", "Limpia la música y los ruidos detrás de la voz. Cada proyecto puede cambiarlo.", on)
    rows += set_row("level", "Igualar el volumen de los clips", m3["LEVEL_TEXT"] + " Cada proyecto puede cambiarlo.", on.replace("Activada", "Activado"))
    rows += set_row("puzzle", "Composición automática", "Compone frases para cada personaje y categoría al terminar la extracción; llegan a la Biblioteca como dudosas. Cada proyecto puede cambiarlo.", on)
    rows += set_row("tag", "Frases por categoría", "Cuántas frases compuestas como mucho para cada personaje y categoría, mientras el modelo encuentre nuevas. Mínimo 3.",
                    '<div class="field" style="width:80px">100</div>')
    rows += set_row("voice", "Exigencia al reconocer una voz", "Punto de partida de cada voz nueva. Más estricta: menos clips de otra persona, pero se escapan más del personaje.",
                    '<div style="width:440px"><div class="scale"><span>Muy permisiva</span><span>Permisiva</span><span class="on">Normal</span><span>Estricta</span><span>Muy estricta</span></div>'
                    '<div class="small muted" style="margin-top:6px;text-align:right">Normal: parecido mínimo 35 % · ventaja 10 % · <span class="link">Personalizar</span></div></div>')
    rows += set_row("clock", "Duración máxima de un clip", "Ningún clip la supera, ni al extraer ni al recortar. Se aplica a las extracciones nuevas.",
                    '<div style="width:440px"><div class="spread small"><span class="secondary">2 s</span><b style="font-weight:600;font-size:14px">10 s</b><span class="secondary">30 s</span></div>'
                    '<div class="slider" style="margin:9px 0 2px"><i style="width:28.5%"></i><b style="left:calc(28.5% - 7px)"></b></div></div>')
    rows += set_row("chip", TITLE, TEXT, control, new=True)
    body += f'<div style="width:1020px;margin-top:4px">{set_group("GENERAL", lang)}{set_group("PROCESADO", rows)}</div>'
    m3["page"](name, body, active="settings", status="CrossVoice Clipper · Gestión global", tip=tip)


settings("201-memoria-A-escala",
         '<div style="width:440px"><div class="scale"><span>Nada</span><span class="on">1 GB</span><span>2 GB</span><span>4 GB</span><span>8 GB</span></div>'
         '<div class="small muted" style="margin-top:6px;text-align:right">1 GB: lo recomendado</div></div>',
         "A: cinco valores a la vista, como en la exigencia al reconocer una voz.")
settings("201-memoria-B-lista", '<div class="field select" style="width:200px">1 GB (recomendado)</div>',
         "B: los mismos cinco valores en una lista, como en el idioma.")
settings("201-memoria-C-numero", '<div class="field" style="width:80px">1024</div><span class="small secondary" style="margin-left:8px">MB</span>',
         "C: un número libre, de 0 a 8192 MB, como en las frases por categoría.")


# ================================================================= 202 · in Modelos
source = (HERE.parent / "m1-recommended-model-20261217" / "build.py").read_text(encoding="utf-8")
m1 = {"__file__": str(HERE / "build.py"), "__name__": "m1"}
exec(compile(source[:source.rindex("\nfor build in (")], "m1", "exec"), m1)

SHORT = ("El modelo guarda en la memoria del PC lo que ya ha leído, para no leerlo otra vez. Con más memoria clasifica algo más rápido; "
         "con menos, queda más memoria libre para lo demás. Se aplica la próxima vez que se cargue.")
# The line under the buttons says what the chosen value gives; the figures are the measurement's, with the experts in system memory.
VALUES = [("Nada", "Lo lee todo otra vez: cerca de un 5 % más lento si no cabe en la gráfica"),
          ("1 GB", "Recomendado: la mayor parte del ahorro con poca memoria"),
          ("2 GB", "Algo más rápido que con 1 GB si el modelo no cabe en la gráfica"),
          ("4 GB", "Algo más rápido que con 1 GB si el modelo no cabe en la gráfica"),
          ("8 GB", "Como mucho un 3 % más rápido que con 1 GB; ocupa hasta 8 GB")]


def scale(chosen):
    steps = "".join(f'<span class="on">{v}</span>' if v == chosen else f"<span>{v}</span>" for v, _ in VALUES)
    return (f'<div style="width:440px;flex:none"><div class="scale">{steps}</div>'
            f'<div class="small muted" style="margin-top:6px;text-align:right">{dict(VALUES)[chosen]}</div></div>')


def models(name, tip, *, band="", under="", column=""):
    strip = m1["strip"](f'{m1["Q4"]} · UD-IQ2_M', band=band)
    if column:  # a column between the graphics card and its memory
        gpu = f'<div class="small secondary">Tarjeta gráfica</div><div style="white-space:nowrap">{m1["GPU_3070"]}</div></div>'
        assert strip.count(gpu) == 1
        strip = strip.replace(gpu, gpu + column)
    b4 = m1["llm_card"](m1["B4"], desc=m1["B4_DESC"], file=m1["B4_FILE"], gpu=m1["B4_GPU"], bottom=m1["USE_BOTTOM"])
    note = f'<div class="note">{m1["ic"]("alert", m1["WARN"], 16)}<span>{m1["SLOW"]}</span></div>'
    q4 = m1["llm_card"](m1["Q4"], on=True, recommended=True, desc=m1["Q4_DESC"], file=m1["Q4_FILE"], gpu=m1["Q4_GPU"], note=note, bottom=m1["ACTIVE_BOTTOM"])
    section = m1["llm_section"](q4 + b4 + m1["import_tile"]()) + under
    m1["page"](name, m1["models_body"](strip, section), active="models", status="CrossVoice Clipper · Gestión global", tip=tip)


def memory_row(chosen="1 GB"):
    return (f'<div class="row" style="gap:14px;flex:1">{m1["ic"]("chip", m1["ACCENT"], 20)}<div><div style="font-weight:600">Memoria extra</div>'
            f'<div class="small secondary" style="margin-top:3px;max-width:640px">{SHORT}</div></div></div>{scale(chosen)}')


models("202-en-modelos-A-en-la-franja", "A: dentro de la franja del modelo activo, junto a su tarjeta y su memoria.",
       band=f'<div class="spread" style="gap:30px;border-top:1px solid #2b3f57;margin-top:14px;padding-top:12px">{memory_row()}</div>')
rows = "".join(f'<div class="panel hero" style="margin-top:14px;padding:14px 18px"><div class="spread" style="gap:30px">{memory_row(v)}</div></div>' for v, _ in VALUES)
m1["page"]("202-que-da-cada-valor", m1["header"]("GESTIÓN GLOBAL", "Modelos", "La misma línea con cada valor elegido: el texto bajo los botones dice qué ganas.") + rows,
           active="models", status="CrossVoice Clipper · Gestión global", tip="Medido con Qwen4 35B A3B con parte del modelo en la memoria del PC.")
models("202-en-modelos-B-bajo-los-modelos", "B: una fila propia bajo los modelos de lenguaje.",
       under=f'<div class="panel" style="padding:12px 18px;margin-top:16px"><div class="spread" style="gap:30px">{memory_row()}</div></div>')
models("202-en-modelos-C-lista-en-la-franja", "C: una lista en la franja, y la explicación al pasar el ratón.",
       column=('<div style="position:relative"><div class="small secondary">Memoria extra en el PC</div>'
               '<div class="field select" style="width:190px;margin-top:4px;padding:6px 12px">1 GB (recomendado)</div>'
               f'<div class="tooltip" style="left:0;top:66px;white-space:normal;width:380px;line-height:1.45;padding:9px 12px">{SHORT}</div></div>'))
