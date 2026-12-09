"""Generate the S11.2 (Windows installer) mockups as HTML; render.ps1 makes the PNGs.

Screens of the Inno Setup 6.7 wizard that slice S11.2 needs (D174, audit S11.2 §4): welcome (115, three looks), license (116),
options (117), progress (118), finish (119) and the uninstaller's data-folder question (120). Each sheet draws the wizard as Inno draws
it in that style, with the alternative's notes beside it. Only the side image, the corner image and the background color are
Clipper's; buttons and checkboxes are Inno's own in each style. Pages after 115 are drawn in the dark look (115 B); they follow
whichever look is chosen. Copy is Spanish; Inno's own Spanish texts are rewritten in «tú», as Clipper speaks.
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
CSS = ["../../visual-system/clipper.css", "../../s1-models-20261118/s1.css", "../s112.css"]
NAME = "CrossVoice Clipper"
VER = "0.21.0"

BRAND_MARK = ('<rect x="2" y="7" width="22" height="22" rx="5" stroke="#B6B4BD" stroke-width="2"/>'
              '<rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/>'
              '<path d="M15 15h2M18.5 11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/>')


def icon(size):
    """The application icon (111 A): the brand mark on a dark tile."""
    return (f'<svg width="{size}" height="{size}" viewBox="0 0 64 64" fill="none" style="display:block;flex:none">'
            f'<rect x="0" y="0" width="64" height="64" rx="14" fill="#141416" stroke="#3C3B40" stroke-width="1.5"/>'
            f'<g transform="translate(5 5) scale(1.5)">{BRAND_MARK}</g></svg>')


def side():
    heights = (6, 12, 20, 30, 18, 26, 36, 22, 14, 28, 16, 10, 20, 8)
    wave = "".join(f'<i style="height:{h}px"></i>' for h in heights)
    return (f'<div class="side">{icon(96)}<div class="w"><div class="n">Cross<em>Voice</em></div><div class="s">Clipper</div></div>'
            f'<div class="sw">{wave}</div></div>')


def titlebar(title, small=False):
    return (f'<div class="tb">{icon(16 if not small else 14)}<span>{title}</span>'
            f'<span class="x"><span>–</span><span>×</span></span></div>')


def foot(buttons, left=""):
    bs = "".join(f'<span class="b {k}">{t}</span>' for t, k in buttons)
    lf = f'<span class="left">{left}</span>' if left else ""
    return f'<div class="foot">{lf}{bs}</div>'


NEXT = [("&lt; Atrás", ""), ("Siguiente &gt;", "def"), ("Cancelar", "")]


def wizard(style, body, buttons, title=f"Instalar — {NAME}", left=""):
    return f'<div class="wiz {style}">{titlebar(title)}<div class="body">{body}</div>{foot(buttons, left)}</div>'


def split(h, paras, extra=""):
    ps = "".join(f"<p>{p}</p>" for p in paras)
    return f'<div class="split">{side()}<div class="txt"><h3>{h}</h3>{ps}{extra}</div></div>'


def inner(t, st, page):
    return (f'<div class="top"><div><div class="t">{t}</div><div class="st">{st}</div></div>{icon(56)}</div>'
            f'<div class="page">{page}</div>')


def chk(label, on=False, desc="", radio=False):
    d = f'<div class="d">{desc}</div>' if desc else ""
    mark = "✓" if on and not radio else ""
    return (f'<div class="chk"><span class="box {"on" if on else ""} {"r" if radio else ""}">{mark}</span>'
            f'<div><div>{label}</div>{d}</div></div>')


def sheet(name, number, title, lead, desk, notes, two=False):
    html = f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><title>{name}</title>{"".join(f'<link rel="stylesheet" href="{c}">' for c in CSS)}</head>
<body class="sheet"><div class="board">
<div class="eyebrow">S11.2 · Instalador de Windows · {number}</div><h1>{title}</h1><p class="lead">{lead}</p>
<div class="stage"><div class="desk {"two" if two else ""}">{desk}</div><div class="notes">{notes}</div></div>
</div></body></html>"""
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")


def notes(h, paras, code="", bullets=()):
    ps = "".join(f"<p style='margin:0'>{p}</p>" for p in paras)
    ul = "<ul>" + "".join(f"<li>{b}</li>" for b in bullets) + "</ul>" if bullets else ""
    cd = f'<div class="code">{code}</div>' if code else ""
    return f"<h2>{h}</h2>{ps}{ul}{cd}"


# ================================================================= 115 welcome (three looks)
WELCOME_H = f"Te damos la bienvenida a {NAME}"
WELCOME_P = [f"Este asistente instalará {NAME} {VER} en tu equipo, solo para tu usuario: no hace falta ser administrador.",
             "Se instalan las dos formas de usarlo, la aplicación de escritorio y la versión del navegador; tú eliges sus accesos directos.",
             "Pulsa Siguiente para continuar."]


def welcome(style):
    return wizard(style, split(WELCOME_H, WELCOME_P), [("Siguiente &gt;", "def"), ("Cancelar", "")])


LOOK_LEAD = ("La primera página del asistente. Inno Setup 6.7 dibuja sus propios botones y casillas en cada estilo; Clipper pone la imagen "
             "lateral (su marca, 111 A), la imagen pequeña de la esquina y el color de fondo. El azul de acento solo llega a esas imágenes.")

sheet("115-bienvenida-A-claro", "115 · A", "Bienvenida · claro, como Windows 11", LOOK_LEAD, welcome("light"),
      notes("A · Claro", [
          "El estilo «windows11» de Inno en modo claro: fondo casi blanco, botones de Windows 11 y la imagen lateral oscura con la marca, "
          "que contrasta con el resto.",
          "Es lo que la mayoría de instaladores de Windows parecen hoy; Clipper solo se reconoce por la imagen."],
          "WizardStyle=modern windows11\nWizardImageFile=wizard-side.png\nWizardSmallImageFile=wizard-small.png\nSetupIconFile=clipper.ico",
          ["Más familiar para cualquiera.", "Contrasta con la app, que es oscura."]))

sheet("115-bienvenida-B-oscuro", "115 · B", "Bienvenida · oscuro, como Clipper", LOOK_LEAD, welcome("dark"),
      notes("B · Oscuro", [
          "El modo oscuro de Inno con el fondo de las superficies de Clipper (#141416) y la barra de título a juego: el instalador se ve "
          "como la app que instala.",
          "Los botones y las casillas son los oscuros de Inno; el botón por defecto toma el borde azul del acento."],
          "WizardStyle=modern dark includetitlebar\nWizardBackColor=#141416\nWizardImageFile=wizard-side.png\nWizardSmallImageFile=wizard-small.png",
          ["Continuidad con la app y con Overlay.", "Siempre oscuro, aunque Windows esté en claro."]))

sheet("115-bienvenida-C-segun-windows", "115 · C", "Bienvenida · según el tema de Windows", LOOK_LEAD,
      welcome("light").replace('class="wiz light"', 'class="wiz light"') + welcome("dark"),
      notes("C · Según Windows", [
          "Inno mira una vez al arrancar si Windows está en tema claro u oscuro y se dibuja como A o como B. La imagen lateral es la misma "
          "en los dos.",
          "Respeta la preferencia del usuario; el instalador pesa unos 300 KB más (los dos estilos dentro)."],
          "WizardStyle=modern dynamic windows11\nWizardBackColorDynamicDark=#141416\nWizardImageFile=wizard-side.png",
          ["Izquierda: Windows en claro.", "Derecha: Windows en oscuro."]), two=True)

# ================================================================= 116 license
LICENSE_TXT = ("                                 Apache License\n                           Version 2.0, January 2004\n"
               "                        http://www.apache.org/licenses/\n\n   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION\n\n"
               "   1. Definitions.\n\n      \"License\" shall mean the terms and conditions for use, reproduction,\n"
               "      and distribution as defined by Sections 1 through 9 of this document.\n\n"
               "      \"Licensor\" shall mean the copyright owner or entity authorized by\n      the copyright owner that is granting the License.")
LIC_LEAD = ("Clipper se distribuye con la licencia Apache 2.0 (D175), que no exige aceptar nada para usar el programa: obliga a quien lo "
            "redistribuye. Las licencias de lo que Clipper incluye y descarga se instalan junto al programa y se ven en Ajustes → Licencias.")

sheet("116-licencia-A-informativa", "116 · A", "Licencia · informativa", LIC_LEAD,
      wizard("dark", inner("Licencia", f"{NAME} es software libre.",
                           "<p>Clipper se publica con la licencia Apache 2.0. Puedes usarlo, copiarlo y modificarlo; quien lo redistribuya debe "
                           "conservar su aviso (NOTICE).</p>"
                           f'<div class="memo" style="height:200px">{LICENSE_TXT}</div>'
                           '<p class="mono" style="margin-top:10px">También en la carpeta del programa: LICENSE, NOTICE, THIRD-PARTY-NOTICES.txt</p>'),
             NEXT),
      notes("A · Para leer, sin aceptar", [
          "Una página de información con el texto de la licencia: se lee y se sigue con Siguiente.",
          "Es lo que corresponde a una licencia permisiva: no hay condiciones de uso que aceptar."],
          "InfoBeforeFile=LICENSE.rtf   ; una página «Información»",
          ["Sin un paso de «Acepto» que no significa nada.", "En una actualización no se vuelve a mostrar."]))

sheet("116-licencia-B-acepto", "116 · B", "Licencia · con «Acepto»", LIC_LEAD,
      wizard("dark", inner("Acuerdo de licencia", "Lee la siguiente información importante antes de continuar.",
                           f'<div class="memo" style="height:220px">{LICENSE_TXT}</div>'
                           + chk("Acepto el acuerdo", True, radio=True) + chk("No acepto el acuerdo", False, radio=True)),
             NEXT),
      notes("B · La página de licencia de Inno", [
          "La página estándar: Siguiente queda desactivado hasta marcar «Acepto el acuerdo».",
          "Es lo que muchos usuarios esperan ver en un instalador, aunque Apache 2.0 no lo pida."],
          "LicenseFile=LICENSE",
          ["Familiar.", "Un paso más que no protege nada."]))

# ================================================================= 117 options
OPT_LEAD = ("El menú Inicio siempre tiene «CrossVoice Clipper», la aplicación de escritorio. Las dos formas de usar Clipper se instalan "
            "siempre (son los mismos archivos): esta página solo decide los accesos directos. En una actualización recuerda lo elegido.")

sheet("117-opciones-A-casillas", "117 · A", "Opciones · dos casillas", OPT_LEAD,
      wizard("dark", inner("Accesos directos", "¿Qué accesos directos quieres?",
                           "<p>En el menú Inicio siempre estará «CrossVoice Clipper».</p>"
                           '<div class="grp">Accesos directos adicionales:</div>'
                           + chk("Crear un acceso directo en el escritorio", True)
                           + chk("Crear «CrossVoice Clipper en el navegador»", False,
                                 "Abre Clipper en tu navegador en lugar de en su ventana. Se añade al escritorio y al menú Inicio.")),
             NEXT),
      notes("A · Las tareas de Inno", [
          "La página «Tareas adicionales» estándar con dos casillas: el escritorio marcado, el navegador sin marcar.",
          "Quien no sabe qué es la versión del navegador puede ignorarla."],
          "[Tasks]\nName: desktopicon; Description: …\nName: webicon; Description: …; Flags: unchecked",
          ["Lo más simple.", "La versión del navegador pasa más desapercibida."]))

sheet("117-opciones-B-como-usar", "117 · B", "Opciones · ¿cómo quieres usar Clipper?", OPT_LEAD,
      wizard("dark", inner("¿Cómo quieres usar Clipper?", "Las dos formas se instalan; esto elige los accesos directos.",
                           chk("En su ventana", True, "La aplicación de escritorio de Windows.", radio=True)
                           + chk("En el navegador", False, "Clipper se abre en una pestaña de tu navegador; la ventana no se usa.", radio=True)
                           + chk("Las dos", False, "Un acceso para cada una.", radio=True)
                           + '<div style="border-top:1px solid var(--bevel);margin:14px 0 4px"></div>'
                           + chk("Poner los accesos también en el escritorio", True)),
             NEXT),
      notes("B · Una pregunta explícita", [
          "Tres opciones que deciden qué accesos crear en el menú Inicio, y una casilla para repetirlos en el escritorio. Con «En el "
          "navegador», el acceso del menú Inicio abre la versión web.",
          "Una página propia de Clipper (Inno lo permite con su código), no la estándar."],
          "[Code] CreateInputOptionPage(…)  ; tres opciones\n[Icons] … Check: WantsDesktopApp / WantsWeb",
          ["Deja clara la existencia de las dos versiones.", "Una pregunta más para quien solo quiere instalar."]))

# ================================================================= 118 progress
PROG_LEAD = "Mientras se copian los archivos (unos 90 MB). En una actualización, primero se cierra un Clipper abierto desde esta instalación."

sheet("118-progreso-A-barra", "118 · A", "Progreso · la barra de Inno", PROG_LEAD,
      wizard("dark", inner("Instalando", f"Espera mientras se instala {NAME} en tu equipo.",
                           "<p>Extrayendo archivos…</p>"
                           '<p class="mono">%LOCALAPPDATA%\\Programs\\CrossVoice Clipper\\CrossVoiceClipper.Host.dll</p>'
                           '<div class="bar"><i></i></div>'),
             [("&lt; Atrás", "dis"), ("Siguiente &gt;", "dis"), ("Cancelar", "")]),
      notes("A · Estándar", [
          "La página de instalación de Inno, sin cambios: el archivo que se copia y la barra.",
          "Si Clipper estaba abierto, antes de esta página aparece la pregunta de cerrarlo (como diálogo)."],
          "; nada que configurar"))

sheet("118-progreso-B-cerrando", "118 · B", "Progreso · con el cierre de Clipper", PROG_LEAD,
      wizard("dark", inner("Instalando", f"Espera mientras se actualiza {NAME} a {VER}.",
                           chk("CrossVoice Clipper cerrado", True, "Se cerraron la ventana y la versión del navegador. Tus proyectos y "
                               "tu biblioteca no se tocan.")
                           + "<p style='margin-top:16px'>Copiando archivos…</p>"
                           '<div class="bar"><i></i></div>'
                           '<p class="mono">Los datos de Clipper y tu biblioteca no se modifican.</p>'),
             [("&lt; Atrás", "dis"), ("Siguiente &gt;", "dis"), ("Cancelar", "")], title=f"Actualizar — {NAME}"),
      notes("B · Dice lo que hizo", [
          "En una actualización la página dice que cerró Clipper y recuerda que los datos y la biblioteca no se tocan.",
          "En una instalación nueva es igual que A."],
          "[Code] CurStepChanged / WizardForm.StatusLabel",
          ["Tranquiliza en la actualización.", "Algo más de texto propio."]))

# ================================================================= 119 finish
FIN_LEAD = "La última página. Al pulsar Finalizar se abre lo marcado; en una instalación silenciosa no se abre nada."

sheet("119-final-A-abrir", "119 · A", "Final · «Abrir CrossVoice Clipper»", FIN_LEAD,
      wizard("dark", split(f"{NAME} está instalado",
                           [f"{NAME} {VER} ya está en tu equipo. Lo encontrarás en el menú Inicio.",
                            "La primera vez te pedirá el idioma, la carpeta de tu biblioteca y descargará el motor (unos 3,5 GB)."],
                           chk(f"Abrir {NAME}", True)),
             [("Finalizar", "def")]),
      notes("A · Una casilla", [
          "La casilla marcada abre la aplicación de escritorio.",
          "Si se eligió solo el navegador (117 B), la casilla dice «Abrir CrossVoice Clipper en el navegador»."],
          "[Run] Filename: {app}\\CrossVoiceClipper.Desktop.exe;\n  Flags: postinstall nowait skipifsilent"))

sheet("119-final-B-dos", "119 · B", "Final · las dos formas", FIN_LEAD,
      wizard("dark", split(f"{NAME} está instalado",
                           [f"{NAME} {VER} ya está en tu equipo. Lo encontrarás en el menú Inicio.",
                            "La primera vez te pedirá el idioma, la carpeta de tu biblioteca y descargará el motor (unos 3,5 GB)."],
                           chk(f"Abrir {NAME}", True) + chk("Abrir en el navegador", False)),
             [("Finalizar", "def")]),
      notes("B · Dos opciones", [
          "Una casilla para cada forma; solo una puede estar marcada a la vez (un Clipper por carpeta de datos: la otra mostraría el "
          "aviso de «ya está abierto»).",
          "Más visible, pero las dos casillas se excluyen, algo raro en casillas."],
          "[Run] … Desktop.exe          ; Flags: postinstall\n[Run] … Desktop.exe --web    ; Flags: postinstall unchecked"))

# ================================================================= 120 uninstall: the data folder
UN_LEAD = ("Al desinstalar se borran el programa y sus accesos directos. La biblioteca (tus proyectos y clips) nunca se borra. Los datos de "
           "Clipper (motor y modelos, ajustes, índice de proyectos) se conservan salvo que lo pidas.")
QUESTION = ("¿Borrar también los datos de Clipper?<br><br><span style='color:var(--fg2)'>El motor y los modelos (13 GB), los ajustes y el índice "
            "de proyectos, en %LOCALAPPDATA%\\CrossVoiceClipper. Tus proyectos y clips no se borran.<br><br>Si vas a volver a instalar "
            "Clipper, consérvalos.</span>")

sheet("120-desinstalar-A-pregunta", "120 · A", "Desinstalar · una pregunta", UN_LEAD,
      f'<div class="dlg dark">{titlebar(f"Desinstalar — {NAME}")}<div class="in"><span class="ask">?</span><div>{QUESTION}</div></div>'
      f'<div class="ft"><span class="b">Sí, borrarlos</span><span class="b def">No, conservarlos</span></div></div>',
      notes("A · Un diálogo, «No» por defecto", [
          "Tras confirmar la desinstalación aparece esta pregunta; Intro o Escape conservan los datos.",
          "Si los datos se borran, solo se borran las carpetas que Clipper crea; cualquier otra cosa dentro (por ejemplo una biblioteca "
          "puesta ahí) se queda."],
          "[Code] CurUninstallStepChanged(usUninstall)\n  MsgBox(…, mbConfirmation, MB_YESNO or MB_DEFBUTTON2)",
          ["Una sola pregunta.", "Desinstalación silenciosa: conserva los datos."]))

sheet("120-desinstalar-B-casilla", "120 · B", "Desinstalar · una casilla", UN_LEAD,
      f'<div class="dlg dark" style="width:600px">{titlebar(f"Desinstalar — {NAME}")}<div class="in" style="grid-template-columns:40px 1fr">'
      f'<span class="ask">?</span><div>¿Seguro que quieres desinstalar {NAME}?<br><span style="color:var(--fg2)">Tu biblioteca, con tus '
      f'proyectos y clips, no se borra.</span>'
      + chk("Borrar también los datos de Clipper", False, "El motor y los modelos (13 GB), los ajustes y el índice de proyectos. Si vas a "
            "volver a instalar Clipper, déjalo sin marcar.")
      + f'</div></div><div class="ft"><span class="b def">Desinstalar</span><span class="b">Cancelar</span></div></div>',
      notes("B · Una casilla en la confirmación", [
          "La confirmación de desinstalar, propia de Clipper, con la casilla sin marcar: un paso en lugar de dos.",
          "Inno no tiene páginas en el desinstalador: esta ventana es un formulario hecho en su código."],
          "[Code] InitializeUninstall: CreateCustomForm(…)\n  + TNewCheckBox (sin marcar)",
          ["Todo en un paso.", "Más código propio que A."]))
