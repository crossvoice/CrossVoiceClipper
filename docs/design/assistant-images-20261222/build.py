"""Builds the sheets of «Images in the assistant»: a screenshot pasted or dropped into the assistant's box, its thumbnail, removing it, and how the question and
its answer show it (248 A, B, C); what is common to them (249); and the image reader's download, with the model or the first time an image is pasted (250 A, B).
The panel, the styles and the helpers come from M6.2's build.py, which takes them from the 194-210 sheets, so the sets look the same. The screenshot in the
box is sheet 182 B, drawn from the made-up «Mandalorian» project; the answer reads what that sheet shows. Sizes are the catalog's; times are made up."""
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
AS = g["AS"]
ic, btn, me, it, card, mode_button = (g[k] for k in ("ic", "btn", "me", "it", "card", "mode_button"))
ACCENT, SECONDARY, MUTED, OK, WARN, ERR, TEXT, ON_ACCENT = (g[k] for k in ("ACCENT", "SECONDARY", "MUTED", "OK", "WARN", "ERR", "TEXT", "ON_ACCENT"))
shell, panel, P = g["shell"], g["panel"], g["P"]
MODEL = AS["MODEL"]
PROJECT = dict(active="projects", status="CrossVoice Clipper · Mandalorian")
GLOBAL = dict(active="models", status="CrossVoice Clipper · Gestión global")

P["image"] = '<rect x="3" y="5" width="18" height="14" rx="2"/><circle cx="8.5" cy="10" r="1.6"/><path d="M21 16l-5-5-8 8"/>'
P["mark"] = '<path d="M4 8V4h4M16 4h4v4M20 16v4h-4M8 20H4v-4"/>'
P["drop"] = '<path d="M12 4v11M7 10l5 5 5-5"/><path d="M4 16v3a1 1 0 0 0 1 1h14a1 1 0 0 0 1-1v-3"/>'

# The capture: sheet 182 B, 2400 x 1350, drawn from the made-up project.
SHOT = "../../m4-library-covers-20261221/png/182-cuadricula-B-compacta-aparte.png"
SIZE = "2400 × 1350"
# Where the doubtful clip's row is in that image, in percent: the row selected in the Library's table.
ROW = dict(left=11.3, top=41.3, width=56.6, height=4.9)

AS["EXTRA_CSS"] = AS["EXTRA_CSS"].replace("</style>", f"""
.im-row {{ display:flex; align-items:flex-end; gap:10px; }}
.im-tile {{ position:relative; width:116px; height:65px; border-radius:7px; overflow:hidden; border:1px solid #3a3a42; flex:none; background:#000; }}
.im-tile img {{ width:100%; height:100%; object-fit:cover; object-position:left top; display:block; }}
.im-tile.dim img {{ opacity:.35; }}
.im-x {{ position:absolute; top:4px; right:4px; width:20px; height:20px; border-radius:50%; background:rgba(10,10,8,.85); border:1px solid #6a6972; display:flex; align-items:center; justify-content:center; }}
.im-cap {{ font-size:11.5px; color:{MUTED}; line-height:1.45; }}
.im-cap b {{ color:{SECONDARY}; font-weight:500; display:block; }}
.as-me .im-shot {{ position:relative; display:block; margin:-2px 0 8px; border-radius:7px; overflow:hidden; border:1px solid #2b5a8a; }}
.im-shot img {{ display:block; width:100%; }}
.im-mark {{ position:absolute; border:2px solid {ACCENT}; border-radius:3px; box-shadow:0 0 0 2000px rgba(0,0,0,.18); }}
.im-mark.draw {{ border-style:dashed; box-shadow:none; }}
.im-big {{ position:relative; border-radius:8px; overflow:hidden; border:1px solid var(--border); background:#000; }}
.im-big img {{ display:block; width:100%; }}
.im-tools {{ display:flex; align-items:center; gap:8px; margin:8px 0 2px; }}
.im-chipbtn {{ display:inline-flex; align-items:center; gap:6px; font-size:12.5px; border:1px solid var(--border); border-radius:7px; padding:4px 9px; color:{TEXT}; white-space:nowrap; }}
.im-chipbtn.on {{ border-color:{ACCENT}; background:var(--selected); }}
.im-ib {{ width:30px; height:30px; border-radius:8px; border:1px solid var(--border); display:inline-flex; align-items:center; justify-content:center; }}
.im-note {{ display:flex; gap:8px; align-items:flex-start; font-size:12px; color:{MUTED}; line-height:1.45; }}
.im-warn {{ display:flex; gap:8px; align-items:flex-start; font-size:12.5px; color:{WARN}; line-height:1.45; }}
.im-view {{ position:absolute; inset:0; background:var(--surface); z-index:3; display:flex; flex-direction:column; gap:12px; padding:16px 16px; }}
.im-view .im-bar {{ display:flex; align-items:center; gap:10px; font-size:13px; }}
.im-view .im-big {{ border-color:#2b5a8a; }}
.im-drop {{ position:absolute; inset:10px; z-index:3; border:2px dashed {ACCENT}; border-radius:12px; background:rgba(19,35,52,.93); display:flex; flex-direction:column;
  align-items:center; justify-content:center; gap:12px; text-align:center; font-size:15px; }}
.im-drop .cn {{ font-size:12.5px; }}
.as-msgs {{ position:relative; }}
.as-panel {{ position:relative; }}
.as-send.off {{ opacity:.35; }}
.as-mini .as-panel {{ width:auto !important; }}
.page-title {{ flex-direction:column; align-items:flex-start; gap:4px; }}
.page-title h1 {{ font-size:34px; margin:0; white-space:nowrap; }}
.page-title .secondary {{ font-size:14px; }}
.dl-row {{ display:grid; grid-template-columns:18px minmax(0,1fr) auto; gap:10px; align-items:center; padding:8px 0 0; border-top:1px solid #2c2c31; font-size:13px; }}
</style>""")


# ================================================================= pieces
def tile(remove=True, dim=False):
    x = f'<span class="im-x">{ic("x", TEXT, 11, 2.6)}</span>' if remove else ""
    return f'<span class="im-tile{" dim" if dim else ""}"><img src="{SHOT}">{x}</span>'


def marked(mark=None, draw=False):
    m = ""
    if mark:
        m = (f'<span class="im-mark{" draw" if draw else ""}" style="left:{mark["left"]}%;top:{mark["top"]}%;width:{mark["width"]}%;'
             f'height:{mark["height"]}%"></span>')
    return f'<img src="{SHOT}">{m}'


def box(above="", inside="", text="", busy=False, send=True, model=f"{MODEL}, en tu equipo. Puede equivocarse."):
    """The box with an image: «above» goes over the box (a line or a large preview), «inside» at the top of the box (a thumbnail). The image button sits beside the
    permission's button."""
    t = f'{text}<span style="color:{ACCENT}">|</span>' if text else f'<span style="color:{MUTED}">Pregunta algo o pide que lo haga…</span>'
    s = (f'<span class="as-send stop">{ic("x", TEXT, 14, 2.4)}</span>' if busy
         else f'<span class="as-send{"" if send and (text or inside or above) else " off"}">{ic("send", ON_ACCENT, 16, 2.4)}</span>')
    image_button = f'<span class="im-ib" title="Añadir una imagen">{ic("image", SECONDARY, 16)}</span>'
    return (f'<div class="as-comp">{above}<div class="as-box">{inside}<div class="as-text">{t}</div><div class="row" style="gap:8px">{mode_button()}{image_button}'
            f'<span class="grow"></span>{s}</div></div><div class="as-foot">{ic("chip", MUTED, 12)}{model}</div></div>')


PRIVATE = f'<div class="im-note">{ic("shield", MUTED, 14)}<span>La imagen solo la lee el modelo de tu equipo. No se guarda: se olvida al cerrar la conversación.</span></div>'
QUESTION = "¿Por qué este clip sale como dudoso?"
ANSWER = it("En tu captura está elegido el clip de Mando «Ven conmigo si quieres vivir aquí», y sale <b>Dudoso</b> porque el modelo lo puso en <code>follow</code> "
            "pero la comprobación no lo confirmó: le suena más a un aviso. Escúchalo. Si es <code>follow</code>, pulsa <b>Aprobar y siguiente</b>; si no, cambia la "
            "<b>Categoría</b> y apruébalo después.")
GUIDE = f'<div class="wk-from">{ic("book", ACCENT, 13)}<span class="link">La Biblioteca › Revisar los clips dudosos</span></div>'
ANSWER_C = it("En la zona que has marcado está el clip de Mando «Ven conmigo si quieres vivir aquí». Sale <b>Dudoso</b> porque el modelo lo puso en <code>follow</code> "
              "pero la comprobación no lo confirmó: le suena más a un aviso. Escúchalo. Si es <code>follow</code>, pulsa <b>Aprobar y siguiente</b>; si no, cambia la "
              "<b>Categoría</b> y apruébalo después.")


def mini(title, messages, comp):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp=comp, width=560)}</div>'


def sheet(name, title, under, columns, tip, shown=3):
    body = (f'<div class="page-title"><h1>{title}</h1><span class="secondary">{under}</span></div>'
            f'<div style="display:grid;grid-template-columns:repeat({shown},1fr);gap:16px;flex:1;min-height:0">' + "".join(mini(*c) for c in columns) + "</div>")
    styles = "".join(re.findall(r"<style>.*?</style>", g["CATEGORIES"], re.S))
    # The panel is open on a project's page: its scope is the project.
    body = body.replace("Todo Clipper", "Mandalorian")
    shell(name, styles + f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>', "", tip=tip, **PROJECT)


def viewer(messages, caption, extra=""):
    """The image opened larger over the conversation, inside the panel."""
    return (messages + f'<div class="im-view"><div class="im-bar">{ic("image", ACCENT, 16)}<b>Captura</b><span class="secondary">{caption}</span><span class="grow"></span>'
            f'<span class="link">{ic("x", ACCENT, 13)}Cerrar</span></div><div class="im-big">{marked(extra or None)}</div>'
            f'<div class="im-note">{ic("info", MUTED, 14)}<span>El modelo la ve entera, más pequeña, y se acerca a una parte cuando le hace falta leer algo pequeño.</span></div></div>')


# ================================================================= 248 A · the thumbnail inside the box, the image in my question
A_BOX = box(inside=f'<div class="im-row">{tile()}<div class="im-cap"><b>Captura pegada</b>{SIZE}</div></div>', text=QUESTION)
A_ASKED = me(f'<span class="im-shot">{marked()}</span>{QUESTION}')
sheet("248-imagen-A-miniatura-en-la-caja", "248 A · Una miniatura en la caja",
      "pegada con Ctrl + V, soltada o elegida con el botón de imagen: una miniatura dentro de la caja, con su × para quitarla; en la pregunta, la imagen al ancho del mensaje, y un clic la abre",
      [("Pegada en la caja", PRIVATE.replace('class="im-note"', 'class="im-note" style="margin-top:auto"'), A_BOX),
       ("Cuando ha respondido", A_ASKED + ANSWER + GUIDE, box()),
       ("Un clic en la imagen", viewer(A_ASKED + ANSWER + GUIDE, SIZE), box())],
      "Ctrl + V pega una captura en la caja del asistente; también puedes soltarla encima o elegirla con el botón de imagen.")

# ================================================================= 248 B · one line, as a pasted text (197 A)
B_LINE = (f'<div class="as-att" style="margin:0 0 8px;background:var(--raised);border:1px solid var(--border)">{ic("image", SECONDARY, 14)}Captura pegada · {SIZE}'
          f'<span class="link">Ver</span><span class="grow"></span>{ic("x", SECONDARY, 13)}</div>')
B_ASKED = me(f'{QUESTION}<div class="as-att">{ic("image", SECONDARY, 14)}Imagen · {SIZE}<span class="link">Ver</span></div>')
B_OPEN = me(f'{QUESTION}<div class="as-att">{ic("image", SECONDARY, 14)}Imagen · {SIZE}<span class="link">Ocultar</span></div>'
            f'<span class="im-shot" style="margin:8px 0 0">{marked()}</span>')
sheet("248-imagen-B-una-linea-como-el-texto-pegado", "248 B · Una línea, como el texto pegado",
      "la imagen pegada es una línea encima de la caja, como un texto pegado (197 A): «Ver» y ×; en la pregunta, la misma línea, y «Ver» la despliega dentro del mensaje",
      [("Pegada en la caja", PRIVATE.replace('class="im-note"', 'class="im-note" style="margin-top:auto"'), box(above=B_LINE, text=QUESTION)),
       ("Cuando ha respondido", B_ASKED + ANSWER + GUIDE, box()),
       ("«Ver» en la pregunta", B_OPEN + ANSWER + GUIDE, box())],
      "Una captura pegada va aparte de lo que escribes, como un texto largo pegado.")

# ================================================================= 248 C · the image large over the box, and a zone marked on it
C_TOOLS = (f'<div class="im-tools"><span class="im-chipbtn on">{ic("mark", ACCENT, 14)}Marcar una zona</span><span class="im-chipbtn">Quitar la marca</span>'
           f'<span class="grow"></span><span class="im-chipbtn">{ic("x", SECONDARY, 12)}Quitar la imagen</span></div>')
C_BIG = f'<div class="im-big">{marked(ROW)}</div>{C_TOOLS}<div style="height:8px"></div>'
C_DRAW = (f'<div class="im-big" style="cursor:crosshair">{marked(ROW, draw=True)}</div>'
          f'<div class="im-tools"><span class="secondary" style="font-size:12.5px">Arrastra sobre lo que te interesa · Esc deja la imagen sin marca</span></div><div style="height:8px"></div>')
C_ASKED = me(f'<span class="im-shot">{marked(ROW)}</span>{QUESTION}')
sheet("248-imagen-C-grande-con-una-zona-marcada", "248 C · Grande, con una zona marcada",
      "la imagen grande encima de la caja, y la zona que marco con el ratón va dibujada en ella, así «este clip» es lo marcado; en la pregunta, la imagen con su marca",
      [("Marcando una zona", PRIVATE.replace('class="im-note"', 'class="im-note" style="margin-top:auto"'), box(above=C_DRAW, text=QUESTION)),
       ("Marcada, antes de enviar", PRIVATE.replace('class="im-note"', 'class="im-note" style="margin-top:auto"'), box(above=C_BIG, text=QUESTION)),
       ("Cuando ha respondido", C_ASKED + ANSWER_C + GUIDE, box())],
      "La marca va dibujada en la imagen que lee el modelo: no cuesta nada más y deja claro de qué hablas.")

# ================================================================= 249 · common to every alternative
DROP = (f'<div class="im-drop">{ic("drop", ACCENT, 34)}<b>Suelta las imágenes para preguntar por ellas</b>'
        f'<span class="cn">PNG o JPG, hasta 16 MB y 8192 píxeles por lado. Hasta 10 por pregunta.</span></div>')
EARLIER = me("¿Qué le falta a Mando?") + it("Mando tiene 96 clips publicados en 17 de las 18 categorías. No tiene ninguno de <code>cry</code>.")
WAIT = (f'<div class="as-wait"><span class="as-spin"></span>Preparando el modelo para leer imágenes… 9 s<span class="grow"></span><span class="link">Cancelar</span></div>'
        f'<div class="cn">Solo con la primera imagen: luego sigue listo hasta que se libere la memoria del modelo.</div>')
NO_READER = box(inside=f'<div class="im-row">{tile(dim=True)}<div class="im-warn">{ic("alert", WARN, 14)}<span>Qwen2.5 7B, importado, no lee imágenes. Quita la imagen para '
                       f'preguntar sin ella, o usa {MODEL} en <span class="link" style="display:inline">Modelos</span>.</span></div></div>', text=QUESTION, send=False,
                model="Qwen2.5 7B, en tu equipo. Puede equivocarse.")
ORDER = me(f'<span class="im-shot">{marked()}</span>Apruébalo')
ORDER_CARD = AS["ask_card"]("Aprobar «Ven conmigo si quieres vivir aquí.»", "De Mando, en <code>follow</code>. Pasa de Dudoso a Publicado.", "Aprobar",
                           "Con una imagen siempre te pregunto antes, también en «Revisión automática». Se puede deshacer.", icon="check")
WEB = me(f'<span class="im-shot">{marked()}</span>Busca en la wiki las frases de este personaje') + it(
    "En la captura sale Mando, de «Mandalorian». Las búsquedas en las wikis van sin imágenes: pídemelo sin la captura y lo busco con sus palabras.")
COMMON = [("Al arrastrar una imagen", EARLIER + DROP, box()),
          ("Mientras la lee", me(f'<span class="im-shot">{marked()}</span>{QUESTION}') + WAIT, box(busy=True)),
          ("Un modelo que no lee imágenes", "", NO_READER),
          ("Una orden con una imagen", ORDER + it("Te preparo la tarjeta.") + ORDER_CARD, box())]
body = ('<div class="page-title"><h1>249 · Común a las tres</h1><span class="secondary">soltar una imagen, la primera espera, un modelo que no lee imágenes y lo '
        'que se pide con una imagen</span></div><div style="display:grid;grid-template-columns:repeat(4,1fr);gap:14px;flex:1;min-height:0">'
        + "".join(mini(*c) for c in COMMON) + "</div>")
styles = "".join(re.findall(r"<style>.*?</style>", g["CATEGORIES"], re.S))
shell("249-comun", styles + f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body.replace("Todo Clipper", "Mandalorian")}</div>', "",
      tip="Una imagen que no es PNG ni JPG, o que pasa de 16 MB o de 8192 píxeles por lado, se queda fuera con su motivo debajo de la caja.", **PROJECT)
REPLACED = box(inside=f'<div class="im-row">{tile()}<div class="im-cap"><b>Captura pegada</b>{SIZE}</div></div>'
               f'<div class="im-note">{ic("info", MUTED, 14)}<span>Ha sustituido al texto pegado de 18 líneas: una pregunta lleva uno de los dos. '
               f'<span class="link" style="display:inline">Recuperar el texto</span></span></div>', text="¿Qué categorías saldrían de esto?")
UNUSABLE = box(above=f'<div class="im-warn" style="margin:0 0 8px">{ic("alert", WARN, 14)}<span>Esa imagen no se puede usar: pesa 23 MB y el límite es 16 MB. '
                     f'Una captura de pantalla cabe de sobra.</span></div>', text=QUESTION)
EDGES = [("Una búsqueda en las wikis con una imagen", WEB, box()),
         ("Una imagen y un texto pegado", "", REPLACED),
         ("Una imagen que no sirve", "", UNUSABLE)]
shell("249-comun-2-lo-que-no-va", styles + '<div style="display:flex;flex-direction:column;height:100%;gap:14px">'
      + ('<div class="page-title"><h1>249 · Común: lo que no va con una imagen</h1><span class="secondary">las búsquedas en las wikis van sin imágenes; una pregunta lleva '
         'una imagen o un texto pegado, no los dos; una imagen que no se puede leer se queda fuera con su motivo</span>'
         '</div><div style="display:grid;grid-template-columns:repeat(3,1fr);gap:16px;flex:1;min-height:0">'
         + "".join(mini(*c) for c in EDGES) + "</div>").replace("Todo Clipper", "Mandalorian") + "</div>", "",
      tip="Lo que muestra una imagen nunca sale de tu equipo: ni a las wikis ni en el diagnóstico.", **PROJECT)


# ================================================================= 250 · the image reader's download
def foreign(path):
    html = (DESIGN / path).read_text(encoding="utf-8")
    page_styles = "".join(re.findall(r"<style>.*?</style>", html, re.S))
    main = re.search(r'<main class="content"[^>]*>(.*)</main>', html, re.S).group(1)
    return page_styles + re.sub(r"<style>.*?</style>", "", main, flags=re.S)


MODELS = foreign("m1-recommended-model-20261217/html/172-tarjeta-A-nota-en-el-modelo.html")
FILE_ROW = '<div class="spread small"><span class="secondary">Archivo</span><span>26,6 GB</span></div>'
assert FILE_ROW in MODELS
A_MODELS = MODELS.replace(FILE_ROW, '<div class="spread small"><span class="secondary">Archivo, con el lector de imágenes</span><span>27,5 GB</span></div>', 1)
SMALL_ROW = '<div class="spread small"><span class="secondary">Archivo</span><span>2,6 GB</span></div>'
assert SMALL_ROW in A_MODELS
A_MODELS = A_MODELS.replace(SMALL_ROW, '<div class="spread small"><span class="secondary">Archivo, con el lector de imágenes</span><span>3,3 GB</span></div>', 1)
shell("250-descarga-A-con-el-modelo", A_MODELS, AS["RAIL"],
      tip="El lector de imágenes viene con el modelo: 0,9 GB más en la descarga, y cada equipo que ya tiene el modelo lo comprueba y descarga esa parte.", **GLOBAL)

READER = f"{MODEL} necesita su lector de imágenes para leerla: 0,90 GB, una vez. Se queda en Modelos y lo puedes quitar."
B_ASK = card(f'<div class="ct">{ic("download", ACCENT, 17)}<b>Falta el lector de imágenes</b></div><div class="cs">{READER}</div>'
             f'<div class="row" style="justify-content:flex-end;gap:8px">{btn("Ahora no", "compact")}{btn("Descargar", "compact primary", "download")}</div>', "as-ask")
B_GOING = card(f'<div class="ct">{ic("download", ACCENT, 17)}<b>Descargando el lector de imágenes</b><span class="grow"></span><span class="link">Pausar</span></div>'
               f'<div class="wk-meter">0,31 de 0,90 GB<span class="bar"><i style="width:34%"></i></span>unos 40 s</div>'
               f'<div class="cn">Tu pregunta va en cuanto termine. Puedes seguir usando Clipper.</div>', "as-ask")
ASKED_SHOT = me(f'<span class="im-shot">{marked()}</span>{QUESTION}')
B_PANELS = ('<div class="page-title"><h1>250 B · La primera vez que pego una imagen</h1><span class="secondary">una tarjeta en el panel con su tamaño; la pregunta espera '
            'a la descarga; en Modelos, debajo de su modelo, con «Quitar»</span></div><div style="display:grid;grid-template-columns:repeat(3,1fr);gap:16px;flex:1;min-height:0">'
            + mini("La primera imagen", ASKED_SHOT + B_ASK, box()) + mini("Mientras se descarga", ASKED_SHOT + B_GOING, box(busy=True))
            + '<div class="as-mini"><h2 class="section-title">En Modelos, bajo su modelo</h2><div class="card" style="flex-direction:column;gap:9px">'
            + f'<div class="spread"><div class="row">{ic("chip", ACCENT, 22)}<h3 style="font-size:17px">Qwen4 35B A3B</h3></div><span class="pill info">Recomendado</span></div>'
            + '<div class="small secondary">Preciso para clasificar frases cortas y traducirlas.</div>'
            + '<div class="spread small"><span class="secondary">Archivo</span><span>26,6 GB</span></div>'
            + '<div class="spread small"><span class="secondary">Memoria de GPU</span><span>≈ 14,7 GB</span></div>'
            + f'<div class="dl-row">{ic("image", ACCENT, 16)}<div><b>Lector de imágenes</b><div class="cs">0,90 GB · para preguntar al asistente con una imagen</div></div>'
            + f'{btn("Quitar", "compact danger", "trash")}</div>'
            + '<div class="row" style="margin-top:6px"><span class="pill ok">✓ Activo</span><span class="small secondary">Comprobado</span></div></div>'
            + f'<div class="im-note" style="margin-top:6px">{ic("info", MUTED, 14)}<span>Sin descargar, la fila dice «Se descarga la primera vez que pegues una imagen» y no tiene botón.</span></div></div>'
            + "</div>")
shell("250-descarga-B-la-primera-vez", styles + f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{B_PANELS.replace("Todo Clipper", "Mandalorian")}</div>', "",
      tip="Nada cambia para quien no pega imágenes: el lector solo se descarga si lo pides.", **PROJECT)


# ================================================================= 251 · several images with one question, up to 10 (on a smaller context, as many as fit)
SHOTS = ["../../s5-extraction-20261119/png/61-extraccion-A-etapas.png", SHOT, "../../s5-extraction-20261119/png/62-biblioteca-A-tabla.png"]
AS["EXTRA_CSS"] = AS["EXTRA_CSS"].replace("</style>", f"""
.im-many {{ display:flex; flex-wrap:wrap; gap:8px; }}
.im-many .im-tile {{ width:92px; height:52px; }}
.im-n {{ position:absolute; left:4px; bottom:4px; min-width:18px; height:18px; padding:0 4px; border-radius:9px; background:rgba(10,10,8,.85); border:1px solid #6a6972;
  font-size:11px; line-height:16px; text-align:center; color:{TEXT}; }}
.as-me .im-strip {{ display:flex; flex-wrap:wrap; gap:6px; margin:-2px 0 8px; }}
.as-me .im-strip .im-tile {{ width:84px; height:47px; border-color:#2b5a8a; }}
.as-me .im-grid {{ display:grid; grid-template-columns:1fr 1fr; gap:6px; margin:-2px 0 8px; }}
.as-me .im-grid .im-shot {{ margin:0; }}
.as-me .im-grid .im-shot:first-child:nth-last-child(odd) {{ grid-column:1 / -1; }}
.im-shot .im-n {{ left:6px; bottom:6px; }}
.im-nav {{ display:flex; align-items:center; gap:10px; justify-content:center; font-size:13px; color:{SECONDARY}; }}
.im-nav .im-ib {{ width:28px; height:28px; }}
.im-full {{ display:flex; gap:8px; align-items:flex-start; font-size:12px; color:{MUTED}; line-height:1.45; margin-top:8px; }}
</style>""")
P["chevl"] = '<path d="M15 6l-6 6 6 6"/>'
P["chevrr"] = '<path d="M9 6l6 6-6 6"/>'


def tiles(shots, remove=True, dim=False):
    out = ""
    for n, shot in enumerate(shots, 1):
        x = f'<span class="im-x">{ic("x", TEXT, 11, 2.6)}</span>' if remove else ""
        out += f'<span class="im-tile{" dim" if dim else ""}"><img src="{shot}">{x}<span class="im-n">{n}</span></span>'
    return out


def many_box(shots, text="", note="", most=10):
    cap = f'<div class="im-cap" style="margin-top:6px"><b>{len(shots)} {"imagen" if len(shots) == 1 else "imágenes"}</b>hasta {most} por pregunta</div>'
    return box(inside=f'<div class="im-many">{tiles(shots)}</div>{cap}{note}', text=text)


QUESTION_MANY = "¿Qué hago con los 17 pendientes?"
ANSWER_MANY = it("En la <b>primera imagen</b>, la Extracción de Mandalorian dice <b>17 pendientes</b>: son clips que el modelo no ha podido dar por buenos y esperan en la "
                 "Biblioteca a que los revises. En la <b>segunda</b> tienes uno elegido, el de Mando «Ven conmigo si quieres vivir aquí», como <b>Dudoso</b>: escúchalo y, "
                 "si es <code>follow</code>, pulsa <b>Aprobar y siguiente</b>, que te lleva al siguiente pendiente.")
GUIDE_MANY = f'<div class="wk-from">{ic("book", ACCENT, 13)}<span class="link">La Biblioteca › Revisar los clips dudosos</span></div>'


def shot(path, n):
    return f'<span class="im-shot"><img src="{path}"><span class="im-n">{n}</span></span>'


A_MANY = me(f'<div class="im-strip">{tiles(SHOTS, remove=False)}</div>{QUESTION_MANY}')
B_MANY = me(f'<div class="im-grid">{"".join(shot(s, n) for n, s in enumerate(SHOTS, 1))}</div>{QUESTION_MANY}')


def viewer_many(messages, n, total):
    return (messages + f'<div class="im-view"><div class="im-bar">{ic("image", ACCENT, 16)}<b>Imagen {n} de {total}</b><span class="secondary">{SIZE}</span><span class="grow"></span>'
            f'<span class="link">{ic("x", ACCENT, 13)}Cerrar</span></div><div class="im-big"><img src="{SHOTS[n - 1]}"></div>'
            f'<div class="im-nav"><span class="im-ib">{ic("chevl", SECONDARY, 16)}</span>{n} de {total}<span class="im-ib">{ic("chevrr", SECONDARY, 16)}</span></div>'
            f'<div class="im-note">{ic("info", MUTED, 14)}<span>← y → pasan de una a otra. El modelo ve cada una entera y, si le hace falta, se acerca a una parte.</span></div></div>')


BOX3 = many_box(SHOTS, text=QUESTION_MANY)
PRIVATE_MANY = PRIVATE.replace("La imagen solo la lee", "Las imágenes solo las lee").replace("No se guarda: se olvida", "No se guardan: se olvidan")
sheet("251-varias-A-miniaturas-en-fila", "251 A · Varias imágenes: miniaturas en fila",
      "en la caja, una miniatura numerada por imagen, cada una con su ×; en la pregunta, las mismas miniaturas en fila encima de las palabras, y un clic abre la que pulso",
      [("Tres imágenes en la caja", PRIVATE_MANY.replace('class="im-note"', 'class="im-note" style="margin-top:auto"'), BOX3),
       ("Cuando ha respondido", A_MANY + ANSWER_MANY + GUIDE_MANY, box()),
       ("Un clic en la segunda", viewer_many(A_MANY + ANSWER_MANY + GUIDE_MANY, 2, 3), box())],
      "Pega varias capturas seguidas, o suéltalas juntas: hasta 10 en una pregunta. El número de cada una es el que usa la respuesta.")
sheet("251-varias-B-cuadricula", "251 B · Varias imágenes: en cuadrícula",
      "en la caja, igual que A; en la pregunta, las imágenes al ancho del mensaje, de dos en dos (la primera entera si son impares), y un clic abre la que pulso",
      [("Tres imágenes en la caja", PRIVATE_MANY.replace('class="im-note"', 'class="im-note" style="margin-top:auto"'), BOX3),
       ("Cuando ha respondido", B_MANY + ANSWER_MANY + GUIDE_MANY, box()),
       ("Un clic en la segunda", viewer_many(B_MANY + ANSWER_MANY + GUIDE_MANY, 2, 3), box())],
      "Pega varias capturas seguidas, o suéltalas juntas: hasta 10 en una pregunta. El número de cada una es el que usa la respuesta.")

# The limits, common to A and B: ten in the box; a smaller context (the floor's 8,192 tokens) holds four.
TEN = [SHOTS[i % 3] for i in range(10)]
FULL = many_box(TEN, text="¿Cuál de estas tiene algo mal?",
                note=f'<div class="im-full">{ic("info", MUTED, 14)}<span>Ya hay 10, las que caben en una pregunta. Quita una para añadir otra.</span></div>')
FULL = FULL.replace('<span class="im-ib" title="Añadir una imagen">', '<span class="im-ib" title="Añadir una imagen" style="opacity:.35">')
FOUR = box(inside=f'<div class="im-many">{tiles(SHOTS + [SHOTS[0]])}</div><div class="im-cap" style="margin-top:6px"><b>4 imágenes</b>hasta 4 por pregunta en este equipo</div>'
               f'<div class="im-full">{ic("info", MUTED, 14)}<span>Con el modelo repartido entre la tarjeta y la memoria del sistema, la conversación es más corta y caben 4. '
               f'La quinta no se ha añadido.</span></div>', text="¿Qué ha cambiado entre estas?").replace(
    '<span class="im-ib" title="Añadir una imagen">', '<span class="im-ib" title="Añadir una imagen" style="opacity:.35">')
DROP_MANY = EARLIER + DROP
LIMITS = [("Al soltar varias", DROP_MANY, box()),
          ("Con 10 en la caja", "", FULL),
          ("En un equipo con menos memoria", "", FOUR)]
body = ('<div class="page-title"><h1>251 · Común: hasta cuántas</h1><span class="secondary">10 por pregunta; con el modelo repartido entre la tarjeta y la memoria del sistema '
        '(8192 tokens de conversación), 4</span></div><div style="display:grid;grid-template-columns:repeat(3,1fr);gap:16px;flex:1;min-height:0">'
        + "".join(mini(*c) for c in LIMITS) + "</div>")
shell("251-varias-comun", styles + f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body.replace("Todo Clipper", "Mandalorian")}</div>', "",
      tip="Cada imagen ocupa unos 1000 tokens de la conversación; con 10, unos 10 000 de los 32 768.", **PROJECT)
