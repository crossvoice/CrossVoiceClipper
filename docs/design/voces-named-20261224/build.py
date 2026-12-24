"""Generate the Voces mockups of 2026-12-24 as HTML; render.ps1 makes the PNGs.

Screens: a character Clipper does not recognize yet, found near where the others say the name (261, three alternatives), and what
the three share (262). The shell and the helpers are the ones of the sheets of 2026-12-22 (225, 226), read from their build.py.
Interface copy is Spanish (my language); the project «Patrulla Galáctica», its characters, files and lines are made up.
"""

from pathlib import Path

HERE = Path(__file__).parent
SHEETS = HERE.parent / "voces-new-voice-20261222" / "build.py"
exec(compile(SHEETS.read_text(encoding="utf-8").split("# ================================================================= 225")[0], str(SHEETS), "exec"))
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)

NAME = "Ingeniero Brax"


def toggle(on=True):
    return f'<span class="toggle{"" if on else " off"}"></span>'


def named(text):
    """The line with the name said in it."""
    return text.replace("Brax", f'<span style="color:{ACCENT};font-weight:700">Brax</span>')


def characters(state=None, sub="Sin referencias todavía"):
    state = state or f'<span style="color:{ACCENT}">● Se busca donde dicen su nombre</span>'
    out = "".join(f"""<div class="entry"><span class="av solid">{av}</span><div><b style="font-weight:600">{name}</b>
<div class="small secondary">{s}</div><div class="small">{st}</div></div></div>""" for av, name, s, st in CHARACTERS[:2])
    out += f"""<div class="entry on"><span class="av solid">IB</span><div><b style="font-weight:600">{NAME}</b>
<div class="small secondary">{sub}</div><div class="small">{state}</div></div></div>"""
    return f"""<div class="panel" style="padding:14px;display:flex;flex-direction:column;gap:2px;min-height:0">
<div class="spread" style="margin-bottom:8px"><h3>Voces</h3>{btn("Añadir personaje", "compact", "plus")}</div>
<div class="small muted" style="margin:6px 0 4px;font-weight:600">PERSONAJES</div>{out}
<div class="small muted" style="margin:12px 0 4px;font-weight:600">POR CONFIRMAR</div>
<div class="entry"><span class="av" style="border-color:{ACCENT}">{ic("wave", ACCENT, 14)}</span><div>
<b style="font-weight:600">Muestras por asignar</b><div class="small secondary">31 de 55 · de 12 archivos preparados</div></div></div></div>"""


def head(count="0 de 3 referencias", text="Confirma 3 frases suyas y Clipper reconocerá su voz en todo el proyecto."):
    return f"""<div class="spread" style="align-items:flex-start"><div><div class="row" style="gap:12px"><h2 style="font-size:24px">{NAME}</h2>{pill(count, "warn")}</div>
<div class="small secondary" style="margin-top:3px">{text}</div></div><span class="btn icon">{ic("dots")}</span></div>"""


def switch(on=True, text="Dicen «Brax» 34 veces en 11 archivos. Primero, la voz que más se repite cerca de su nombre."):
    return f"""<div class="panel raised" style="padding:10px 14px"><div class="spread"><div class="row" style="gap:12px">{toggle(on)}
<div><b style="font-weight:600">Buscar donde dicen su nombre</b><div class="small secondary">{text}</div></div></div>
<div class="row small" style="gap:8px"><span class="secondary">Se busca:</span>{pill("Brax")}<span style="color:{ACCENT}">Cambiar</span></div></div></div>"""


def frame(caption):
    return (f'<div style="position:relative;width:100%;aspect-ratio:16/9;border-radius:8px;overflow:hidden;'
            f'background:linear-gradient(135deg,#1b2433,#0d1117 55%,#3a2a14);border:1px solid var(--border)">'
            f'<div style="position:absolute;left:30%;top:24%;width:18%;height:64%;border-radius:40% 40% 10% 10%;background:#6b5a3a;opacity:.85"></div>'
            f'<div style="position:absolute;left:34%;top:12%;width:10%;height:20%;border-radius:50%;background:#c9b8a4;opacity:.8"></div>'
            f'<div style="position:absolute;left:58%;top:30%;width:16%;height:58%;border-radius:40% 40% 10% 10%;background:#3b4a5a;opacity:.7"></div>'
            f'<div style="position:absolute;left:0;right:0;bottom:0;padding:6px 10px;background:linear-gradient(transparent,#000a);font-size:13px">{caption}</div></div>'
            f'<div style="position:relative;height:6px;border-radius:3px;background:var(--border);margin-top:10px">'
            f'<div style="position:absolute;left:44%;width:28%;top:0;bottom:0;background:{ACCENT};opacity:.45;border-radius:3px"></div></div>')


def video(caption, where, again="Repetir la sugerencia"):
    return f"""<div>{frame(caption)}
<div class="row" style="gap:8px;margin-top:10px;flex-wrap:wrap">{btn("Reproducir", "primary compact", "play", "#0A0A08")}{btn(again, "compact", "undo")}{btn("Abrir en mi reproductor", "compact", "external")}</div>
<div class="small secondary" style="margin-top:8px">{where}</div></div>"""


def answers():
    texts = [f"Es {NAME}", f"Es {NAME}, con ruido", "No está claro", "No", "Capitana Vega", "Robot K-9", "+ Otro personaje"]
    return "".join(f'<span class="btn compact"><span class="key">{i + 1}</span>{a}</span>' for i, a in enumerate(texts))


def moment(rows=True):
    before = f"""<div class="prow" style="padding:7px 12px">{play(26)}<div style="flex:1"><div class="spread"><span style="font-weight:600">{named("«¡Brax, ven aquí ahora mismo!»")}</span>
<span class="small" style="color:{ACCENT}">aquí dicen su nombre</span></div><div class="small secondary">4:09 · Capitana Vega</div></div></div>"""
    card = f"""<div class="prow" style="align-items:flex-start;border-color:var(--accent);background:var(--selected-soft);padding:12px 14px">{play(32)}<div style="flex:1">
<div class="spread" style="align-items:flex-start"><b style="font-weight:600;font-size:18px">«Ya voy, ya voy, el motor no aguanta.»</b>{pill("Voz repetida en 8 archivos", "info")}</div>
<div class="small secondary" style="margin-top:2px">Patrulla.S01E02.mkv · 4:12 · 1,8 s</div>
<div class="row" style="gap:7px;margin-top:10px;flex-wrap:wrap">{answers()}</div>
<div class="row" style="gap:10px;margin-top:11px">{btn("Confirmar y siguiente", "primary compact", "check", "#0A0A08", "opacity:.5")}<span class="small muted">Contéstala para confirmar, o sáltala.</span></div></div></div>"""
    after = f"""<div class="prow" style="padding:7px 12px">{play(26)}<div style="flex:1"><span style="font-weight:600">«Eso dijiste ayer.»</span>
<div class="small secondary">4:15 · Capitana Vega</div></div></div>"""
    return (f'<div style="display:flex;flex-direction:column;gap:7px"><div class="spread"><b style="font-weight:600">Este momento · 4:09–4:16</b>'
            f'<span class="small secondary">3 frases, en orden</span></div>{before}{card}{after if rows else ""}</div>')


def deck_head(text, percent=4):
    return f"""<div class="spread small secondary"><span>{text}</span><span>{btn("Saltar", "compact")} {btn("Anterior", "compact", "chevl")}</span></div>
<div style="height:4px;border-radius:2px;background:var(--border)"><div style="width:{percent}%;height:4px;border-radius:2px;background:{ACCENT}"></div></div>"""


def panel(inner):
    return f'<div class="panel" style="padding:16px 22px;display:flex;flex-direction:column;gap:11px;min-height:0;overflow:hidden">{inner}</div>'


# ================================================================= 261 · a character found where the others name him
def same_deck():
    inner = head() + switch() + deck_head(f"Sugerencias de {NAME} · 1 de 24")
    inner += f"""<div style="display:grid;grid-template-columns:.92fr 1fr;gap:18px;align-items:start">
{video("«Ya voy, ya voy, el motor no aguanta.»", "Patrulla.S01E02.mkv · 4:12")}{moment()}</div>"""
    page("261-donde-lo-nombran-A-en-sus-sugerencias", body(characters(), panel(inner)),
         tip="Con 3 referencias, su voz ya se reconoce y la búsqueda se apaga sola.")


VOICES = [("Voz 1", "cerca de su nombre en 8 archivos", ["«Ya voy, ya voy, el motor no aguanta.»", "«Nadie toca mis herramientas.»", "«Esto lo arreglo yo en un minuto.»"]),
          ("Voz 2", "cerca de su nombre en 4 archivos", ["«¿Y ahora qué ha roto?»", "«Que baje él a la sala.»", "«A mí no me mires.»"]),
          ("Voz 3", "cerca de su nombre en 2 archivos", ["«Aquí torre de control.»", "«Pista libre, adelante.»", "«Recibido, corto.»"])]


def candidate_voices():
    cards = ""
    for i, (title, where, lines) in enumerate(VOICES):
        first = i == 0
        style = "border-color:var(--accent);background:var(--selected-soft)" if first else ""
        rows = "".join(f'<div class="row" style="gap:9px;padding:1px 0">{play(22)}<span style="font-weight:600">{line}</span>'
                       + (f'<span class="small" style="color:{ACCENT};margin-left:auto">en el vídeo</span>' if first and j == 0 else "") + '</div>'
                       for j, line in enumerate(lines))
        cards += f"""<div class="panel raised" style="padding:8px 14px;{style}"><div class="spread"><div class="row" style="gap:10px"><b style="font-weight:600">{title}</b>
<span class="small secondary">{where}</span></div><div class="row" style="gap:7px">{btn(f"Es {NAME}", "primary compact" if first else "compact", "check", "#0A0A08" if first else None)}{btn("No es", "compact")}</div></div>
<div style="margin-top:5px">{rows}</div></div>"""
    inner = head() + switch(text="Dicen «Brax» 34 veces en 11 archivos. Estas voces son las que más se repiten cerca.")
    inner += f"""<div class="spread" style="margin-top:2px"><h3>¿Cuál de estas voces es {NAME}?</h3><span class="small muted">«Es {NAME}» guarda sus frases como referencias, y se puede deshacer. «No es» trae otra voz.</span></div>
<div style="display:grid;grid-template-columns:.85fr 1fr;gap:18px;align-items:start">
{video("«Ya voy, ya voy, el motor no aguanta.»", "Patrulla.S01E02.mkv · 4:12 · justo antes: " + named("«¡Brax, ven aquí ahora mismo!»"), "Repetir la frase")}
<div style="display:flex;flex-direction:column;gap:9px">{cards}</div></div>"""
    page("261-donde-lo-nombran-B-elegir-la-voz", body(characters(), panel(inner)),
         tip="Escucha sus frases antes de contestar: las tres de una vez bastan para que se le reconozca.")


MENTIONS = [("«¡Brax, ven aquí ahora mismo!»", "S01E02 · 4:09", "contesta una voz repetida en 8 archivos", True),
            ("«Pregúntaselo a Brax.»", "S01E02 · 18:31", "contesta Robot K-9", False),
            ("«Brax, ¿cuánto falta?»", "S01E05 · 17:36", "contesta una voz repetida en 8 archivos", False),
            ("«Buenas noches, Brax.»", "S01E07 · 21:50", "nadie contesta", False),
            ("«¿Dónde se ha metido Brax?»", "S02E01 · 2:51", "contesta una voz repetida en 4 archivos", False),
            ("«Brax, apaga eso.»", "S02E03 · 9:14", "contesta una voz repetida en 8 archivos", False)]


def list_of_mentions():
    rows = "".join(f"""<div class="prow" style="padding:7px 11px;{"border-color:var(--accent);background:var(--selected-soft)" if on else ""}"><div style="flex:1">
<div style="font-weight:600">{named(line)}</div><div class="small secondary">{where} · {who}</div></div></div>""" for line, where, who, on in MENTIONS)
    left = f"""<div style="display:flex;flex-direction:column;gap:6px"><div class="spread"><b style="font-weight:600">Donde dicen «Brax»</b><span class="small secondary">34 en 11 archivos</span></div>
{rows}<div class="small secondary" style="padding:2px 4px">y 28 más, en orden</div></div>"""
    right = f"""<div style="display:flex;flex-direction:column;gap:10px">{moment(rows=False)}</div>"""
    tabs = f'<div class="seg" style="align-self:flex-start"><span>Sugerencias</span><span class="on">Donde dicen su nombre · 34</span></div>'
    inner = head() + tabs + f"""<div style="display:grid;grid-template-columns:.8fr .95fr 1.15fr;gap:16px;align-items:start">{left}
{video("«Ya voy, ya voy, el motor no aguanta.»", "Patrulla.S01E02.mkv · 4:12")}{right}</div>"""
    page("261-donde-lo-nombran-C-lista-de-momentos", body(characters(), panel(inner)),
         tip="Elige el momento en el que sepas que contesta.")


# ================================================================= 262 · what the three alternatives share
def common():
    def block(title, inner):
        return (f'<div class="panel raised" style="padding:14px 16px"><div class="small muted" style="font-weight:600;margin-bottom:8px">{title}</div>{inner}</div>')
    off = block("AL LLEGAR A 3 REFERENCIAS", f"""<div class="row" style="gap:12px">{toggle(False)}<div><b style="font-weight:600">Buscar donde dicen su nombre</b>
<div class="small secondary">Se ha apagado: su voz ya se reconoce, y sus sugerencias salen de ella. Puedes volver a encenderlo.</div></div></div>
<div class="small muted" style="margin-top:8px">Mientras tenga menos de 3 está encendido de serie. Si lo apagas tú, se queda apagado en ese personaje.</div>""")
    names = block("EL NOMBRE QUE SE BUSCA", f"""<div class="row" style="gap:8px;flex-wrap:wrap"><span class="secondary">Se busca:</span>{pill("Brax ×")}{pill("Ingeniero ×")}{pill("+ Otro nombre")}{btn("Guardar", "primary compact", "check", "#0A0A08")}</div>
<div class="small muted" style="margin-top:8px">De serie, su nombre sin tratamientos: «Señor Zorn» busca «Zorn». Un mote o un apellido también valen.</div>""")
    none = block("SI NADIE DICE SU NOMBRE", f"""<b style="font-weight:600">Nadie dice «Brax» en los archivos preparados</b>
<div class="small secondary" style="margin-top:4px">Prueba con un mote o un apellido, o búscalo en «Muestras por asignar».</div>
<div class="row" style="gap:8px;margin-top:10px">{btn("Cambiar el nombre que se busca", "compact")}{btn("Ver las muestras", "compact")}</div>""")
    some = block("CON 1 O 2 REFERENCIAS", f"""<div class="row" style="gap:10px">{pill("Muy parecida", "ok")}<span>Primero, lo que suena como las frases que has confirmado.</span></div>
<div class="row" style="gap:10px;margin-top:8px">{pill("Voz repetida en 8 archivos", "info")}<span>Después, las voces de cerca de su nombre.</span></div>
<div class="small muted" style="margin-top:8px">«No» a una voz la quita de esta búsqueda, con todas las frases que suenan igual.</div>""")
    skip = block("LO QUE NO SALE", """<div class="small secondary">Las voces de los personajes que ya se reconocen, y las que se parecen a frases a las que dijiste «No».</div>""")
    asst = block("DÓNDE SE HACE", """<div class="small secondary">Todo en este PC, con el texto y las voces que ya están preparados: no vuelve a escuchar los archivos ni usa el modelo de lenguaje.</div>""")
    right = f'<div style="display:grid;grid-template-columns:1fr 1fr;gap:14px;align-content:start;min-height:0">{off}{names}{none}{some}{skip}{asst}</div>'
    page("262-donde-lo-nombran-comun", body(characters(f'<span style="color:{OK}">✓ Se reconoce · aprendiendo</span>', "3 referencias · exigencia automática"), right),
         tip="La búsqueda se enciende sola en cada personaje nuevo, y se apaga cuando ya se le reconoce.")


same_deck()
candidate_voices()
list_of_mentions()
common()
