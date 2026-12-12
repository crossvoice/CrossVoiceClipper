"""Adds slice N2's interface text (the phrase composer, D212) to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/n2_strings.py
A key already present takes the value written here, and the keys in RETIRED are removed. Running it again changes nothing. The web client's catalogs are generated from these
(`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- errors and events (typed codes)
    "Error.composer.failed.Title": ("The line could not be composed", "No se pudo componer la frase"),
    "Error.composer.failed.Help": ("The local model or the audio montage failed. Try again; the details are in the diagnostics.",
                                   "Falló el modelo local o el montaje del audio. Vuelve a intentarlo; los detalles están en el diagnóstico."),
    "Error.composer.line_invalid.Title": ("This line cannot be montaged", "Esta frase no se puede montar"),
    "Error.composer.line_invalid.Help": ("Every word must be in pieces the character said between pauses, within the clip duration limit.",
                                         "Cada palabra tiene que estar en tramos que el personaje dijo entre pausas, dentro del límite de duración de los clips."),
    "Error.composer.not_ready.Title": ("The composer cannot ask the local model yet", "El compositor aún no puede pedir frases al modelo local"),
    "Error.composer.not_ready.Help": ("It needs the local model ready in Modelos and a character with words said between pauses.",
                                      "Necesita el modelo local listo en Modelos y un personaje con palabras dichas entre pausas."),
    "Event.composer.pass_done": ("{count} composed lines for {voice} in {category}", "{count} frases compuestas para {voice} en {category}"),
    "Event.composer.pass_failed": ("No lines could be composed for {voice} in {category}; tried again when there are new words",
                                   "No se pudieron componer frases para {voice} en {category}; se intentará cuando haya palabras nuevas"),
    "Event.composer.saved": ("A composed line went to the Library", "Una frase compuesta pasó a la Biblioteca"),
    "Event.composer.restarted": ("{count} pending composed lines removed to compose them again", "Se quitaron {count} frases compuestas pendientes para componerlas de nuevo"),
    "Extraction.Composition.Recompose": ("Compose again", "Volver a componer"),
    "Extraction.Composition.RecomposeWho": ("Whose lines", "De quién"),
    "Extraction.Composition.RecomposeAll": ("Every character ({count} pending)", "Todos los personajes ({count} pendientes)"),
    "Extraction.Composition.RecomposeOne": ("{name} ({count} pending)", "{name} ({count} pendientes)"),
    "Composer.Recompose.Title": ("Compose again?", "¿Volver a componer?"),
    "Composer.Recompose.Text.One": ("The pending line of automatic composition is removed and others are composed. Approved and rejected lines, and the ones you sent from the Compositor, stay. Real clips are not touched.",
                                    "Se quita la frase compuesta pendiente de la composición automática y se componen otras. Las aprobadas, las rechazadas y las que enviaste desde el Compositor se quedan. Los clips reales no se tocan."),
    "Composer.Recompose.Text.Other": ("The {count} pending lines of automatic composition are removed and others are composed. Approved and rejected lines, and the ones you sent from the Compositor, stay. Real clips are not touched.",
                                      "Se quitan las {count} frases compuestas pendientes de la composición automática y se componen otras. Las aprobadas, las rechazadas y las que enviaste desde el Compositor se quedan. Los clips reales no se tocan."),
    "Composer.Recompose.Confirm": ("Compose again", "Volver a componer"),
    # ---------------------------------------------------------------- D219: lines per category, the model's box, edges by hand
    "Settings.CompositionPerCategory.Title": ("Lines per category", "Frases por categoría"),
    "Settings.CompositionPerCategory.Text": ("The most composed lines for each character and category, while the model finds new ones. At least 3.",
                                             "Cuántas frases compuestas como mucho para cada personaje y categoría, mientras el modelo encuentre nuevas. Mínimo 3."),
    "Extraction.Composition.ShowModel": ("Show the model", "Ver el modelo"),
    "Composer.Console.Title": ("Local model · composed lines", "Modelo local · frases compuestas"),
    "Composer.Console.Empty": ("The model has not been asked yet in this session.", "Todavía no se le ha pedido nada al modelo en esta sesión."),
    "Composer.Console.Trimmed": ("Older requests are not shown.", "Las peticiones más antiguas ya no se muestran."),
    "Composer.Console.ForCategory": ("{voice} · {category} · {model}", "{voice} · {category} · {model}"),
    "Composer.Console.ForRequest": ("{voice} · «{request}» · {model}", "{voice} · «{request}» · {model}"),
    "Composer.Outcome.used": ("Used", "Usada"),
    "Composer.Outcome.onePiece": ("One piece only: a line it said", "Una sola pieza: es una frase que ya dijo"),
    "Composer.Outcome.missing": ("A word it never said between pauses", "Una palabra que no dijo entre pausas"),
    "Composer.Outcome.tooManyPieces": ("Too many pieces", "Demasiadas piezas"),
    "Composer.Outcome.repeatedPiece": ("The same piece twice", "La misma pieza dos veces"),
    "Composer.Outcome.singleWords": ("Too many single words", "Demasiadas palabras sueltas"),
    "Composer.Outcome.proposed": ("Already proposed, rejected or removed", "Ya propuesta, rechazada o quitada"),
    "Composer.Outcome.tooLong": ("Too long", "Demasiado larga"),
    "Composer.Outcome.nearRepeat": ("Nearly the same as another", "Casi igual que otra"),
    "Composer.Outcome.notFit": ("Does not fit its category", "No encaja en su categoría"),
    "Composer.Outcome.idea": ("The model's idea for the next line", "Idea del modelo para la frase siguiente"),
    "Composer.Outcome.lowScore": ("The model's review: no sense, or not what was asked", "Revisión del modelo: sin sentido o no es lo pedido"),
    "Composer.Console.Score": ("{score}/10 · {review}", "{score}/10 · {review}"),
    "Composer.Outcome.notNeeded": ("Not needed: enough lines this time", "No hizo falta: ya había frases suficientes"),
    "Clips.Composed.Edges": ("Edges", "Bordes"),
    "Clips.Composed.EdgesHelp": ("Drag the blue edges; when you let go, the line is montaged again. «With context» lets the piece grow up to 0.5 s each way.",
                                 "Arrastra los bordes azules; al soltar, la frase se vuelve a montar. «Con contexto» deja alargar la pieza hasta 0,5 s a cada lado."),
    "Clips.Composed.ResetEdges": ("Reset", "Restablecer"),
    "Clips.Composed.EdgeStart": ("Start {ms}", "Inicio {ms}"),
    "Clips.Composed.EdgeEnd": ("End {ms}", "Final {ms}"),

    # ---------------------------------------------------------------- the global setting (161 A) and the project's (161 B)
    "Settings.Composition.Title": ("Automatic composition", "Composición automática"),
    "Settings.Composition.Text": ("Composes lines for each character and category when extraction ends; they reach the Library pending. Each project can change it.",
                                  "Compone frases para cada personaje y categoría al terminar la extracción; llegan pendientes a la Biblioteca. Cada proyecto puede cambiarlo."),
    "Settings.CompositionPerCategory.Off": ("Only with automatic composition on.", "Solo con la composición automática activada."),
    "Settings.Composition.On": ("On", "Activada"),
    "Settings.Composition.Off": ("Off", "Desactivada"),
    "Project.Composition.Group": ("Composition", "Composición"),
    "Project.Composition.Title": ("Automatic composition", "Composición automática"),
    "Project.Composition.Text": ("Composes lines for each character and category when extraction ends; they reach the Library pending.",
                                 "Compone frases para cada personaje y categoría al terminar la extracción; llegan pendientes a la Biblioteca."),
    "Project.Composition.Global": ("As in Settings ({state})", "Como en Ajustes ({state})"),
    "Project.Composition.On": ("on", "activada"),
    "Project.Composition.Off": ("off", "desactivada"),
    "Project.Composition.ForceOn": ("On in this project", "Activada en este proyecto"),
    "Project.Composition.ForceOff": ("Off in this project", "Desactivada en este proyecto"),

    # ---------------------------------------------------------------- the notice when it is turned on (160, D213)
    "Composer.Notice.Title": ("Before composing lines", "Antes de componer frases"),
    "Composer.Notice.Said": ("Composed lines are not things the person said: Clipper montages them from pieces of what they did say.",
                             "Las frases compuestas no son cosas que la persona dijo: Clipper las monta con trozos de lo que sí dijo."),
    "Composer.Notice.Real": ("Do not present them as real or publish them as if they were.",
                             "No las presentes como reales ni las publiques como si lo fueran."),
    "Composer.Notice.Law": ("Sharing them can be against the law where the person has rights over their voice.",
                            "Compartirlas puede ir contra la ley donde la persona tiene derechos sobre su voz."),
    "Composer.Notice.Marks": ("Clipper marks them as composed in the Library, the catalog and the file name, so you can tell them apart.",
                              "Clipper las marca como compuestas en la Biblioteca, en el catálogo y en el nombre del archivo, para que las distingas."),
    "Composer.Notice.Ok": ("Got it", "Entendido"),

    # ---------------------------------------------------------------- the pass in Extracción (155 A)
    "Extraction.Tile.Composed": ("Composed", "Compuestas"),
    "Extraction.Tile.Total": ("TOTAL TIME", "TIEMPO TOTAL"),
    "Extraction.Tile.LeftWorked": ("TIME LEFT · {time} SO FAR", "TIEMPO RESTANTE · LLEVAS {time}"),
    "Library.Coverage.Category": ("Category", "Categoría"),
    "Extraction.Tile.TotalNote": ("Working, without pauses", "Trabajando, sin pausas"),
    "Extraction.Tile.ComposedNote": ("Arrive pending", "Llegan pendientes"),
    "Extraction.Tile.PendingRealNote": ("Real clips in the Library", "Clips reales en la Biblioteca"),
    "Extraction.Composition.Row": ("Composed lines", "Frases compuestas"),
    "Extraction.Composition.Stage.Inventory": ("Inventory", "Inventario"),
    "Extraction.Composition.Stage.Propose": ("Propose", "Proponer"),
    "Extraction.Composition.Stage.Montage": ("Montage", "Montar"),
    "Extraction.Composition.Stage.Library": ("To the Library", "A la Biblioteca"),
    "Extraction.Composition.Waiting": ("After the files", "Después de los archivos"),
    "Extraction.Composition.Off": ("Off · turn it on in Settings or the project's settings", "Desactivada · se activa en Ajustes o en los ajustes del proyecto"),
    "Extraction.Composition.Done": ("Done", "Terminada"),
    "Extraction.Composition.Paused": ("Paused · Resume goes on composing", "En pausa · Reanudar sigue componiendo"),
    "Extraction.Composition.Proposing": ("Proposing · {voice}", "Proponiendo · {voice}"),
    "Extraction.Composition.Montaging": ("Montaging · {voice}", "Montando · {voice}"),
    "Extraction.Composition.Storing": ("To the Library · {voice}", "A la Biblioteca · {voice}"),
    "Extraction.Composition.Box": ("Composition by character", "Composición por personaje"),
    "Extraction.Composition.BoxNote": ("up to {count} per active category, while there are new ones · {model} · only words said with a sure voice",
                                       "hasta {count} por categoría activa, mientras haya nuevas · {model} · solo palabras dichas con voz segura"),
    "Extraction.Composition.Inventory": ("{words} words · {runs} cuttable runs", "{words} palabras · {runs} tramos cortables"),
    "Extraction.Composition.Count.One": ("{count} line", "{count} frase"),
    "Extraction.Composition.Count.Other": ("{count} lines", "{count} frases"),
    "Extraction.Composition.Footnote": ("Composed lines are made at the end, from the inventory of the whole project, and reach the Library pending.",
                                        "Las frases compuestas se hacen al final, con el inventario de todo el proyecto, y llegan a la Biblioteca como pendientes."),
    "Extraction.Composition.Badge": ("Composing lines", "Componiendo frases"),

    # ---------------------------------------------------------------- the Library (156 A, 156 B, 159 B)
    "Clips.Filter.Composed": ("Composed {count}", "Compuestas {count}"),
    "Clips.Composed.Mark": ("Composed", "Compuesta"),
    "Clips.Reason.Composed": ("Composed: listen to it before publishing it", "Compuesta: escúchala antes de publicarla"),
    "Clips.Reason.ComposedNoCategory": ("Composed: choose its category when publishing it", "Compuesta: elige su categoría al publicarla"),
    "Clips.Composed.Pieces.One": ("Composed line · {count} piece", "Frase compuesta · {count} pieza"),
    "Clips.Composed.Pieces.Other": ("Composed line · {count} pieces", "Frase compuesta · {count} piezas"),
    "Clips.Composed.ByModel": ("proposed by {model}", "propuesta por {model}"),
    "Clips.Composed.Requested": ("asked for in the Compositor", "pedida en el Compositor"),
    "Clips.Composed.Typed": ("written in the Compositor", "escrita en el Compositor"),
    "Clips.Composed.NoCategory": ("no category", "sin categoría"),
    "Clips.Composed.PieceSource": ("{item} · {time} · from «{context}»", "{item} · {time} · de «{context}»"),
    "Clips.Composed.SourceRemoved": ("source removed", "fuente eliminada"),
    "Clips.Composed.Take": ("take {take} of {takes}", "toma {take} de {takes}"),
    "Clips.Composed.OneTake": ("only one take", "una sola toma"),
    "Clips.Composed.PreviousTake": ("Previous take", "Toma anterior"),
    "Clips.Composed.NextTake": ("Next take", "Toma siguiente"),
    "Clips.Composed.PlayPiece": ("Play this piece", "Escuchar esta pieza"),
    "Clips.Composed.Never": ("{voice} never said this whole line. When exported it carries «composed» in the catalog and _compuesta in the name.",
                             "{voice} nunca dijo esta frase entera. Al exportarla lleva «composed» en el catálogo y _compuesta en el nombre."),
    "Clips.Composed.Category": ("Category", "Categoría"),
    "Clips.Composed.ChooseCategory": ("Choose a category", "Elige una categoría"),
    "Clips.Composed.CategoryHint": ("It came from the Compositor without a category: choose one to approve it",
                                    "Llegó del Compositor sin categoría: elígela para aprobarla"),
    "Clips.Composed.Adjust": ("Adjust in the Compositor", "Ajustar en el Compositor"),
    "Clips.View.Clips": ("Clips", "Clips"),
    "Clips.View.Coverage": ("Coverage", "Cobertura"),
    "Clips.Coverage.Legend": ("Real clips · +pending composed", "Clips reales · +compuestas pendientes"),
    "Clips.Coverage.Character": ("Character", "Personaje"),
    "Clips.Coverage.Note": ("Each cell: how many real clips the character has in that category and how many composed lines wait. Click one to see them.",
                            "Cada celda: cuántos clips reales tiene el personaje en esa categoría y cuántas frases compuestas esperan. Pulsa una para verlas."),
    "Clips.Coverage.Cell": ("{voice} · {category}", "{voice} · {category}"),
    "Clips.Coverage.Counts": ("{real} real · {composed} composed", "{real} reales · {composed} compuestas"),
    "Clips.Coverage.Empty": ("No characters with clips yet.", "Aún no hay personajes con clips."),
    "Clips.Coverage.Approve": ("Approve", "Aprobar"),
    "Clips.Coverage.Reject": ("Reject", "Rechazar"),

    # ---------------------------------------------------------------- the Compositor (157 C, 158 A)
    "Project.Tab.Composer": ("Compositor", "Compositor"),
    "Composer.Ask.Title": ("Ask the local model for lines", "Pedir frases al modelo local"),
    "Composer.Ask.Text": ("It proposes lines made only of runs the character said. Everything happens on your PC.",
                          "Propone frases hechas solo de tramos que el personaje dijo. Todo pasa en tu equipo."),
    "Composer.SavedAsComposed": ("Saved as composed", "Se guardan como compuestas"),
    "Composer.Character": ("Character", "Personaje"),
    "Composer.Request": ("What you want it to say", "Qué quieres que diga"),
    "Composer.RequestPlaceholder": ("A joke about the kid who keeps pressing buttons", "Un chiste sobre el crío que no para de tocar botones"),
    "Composer.Propose": ("Propose", "Proponer"),
    "Composer.Proposals": ("Proposals", "Propuestas"),
    "Composer.OtherThree": ("More", "Más"),
    "Composer.LowScoreNote": ("None reached the review's bar; the best ones, with their score:", "Ninguna llegó al mínimo de la revisión; las mejores, con su nota:"),
    "Composer.Proposal.Score": ("{score}/10 · {review}", "{score}/10 · {review}"),
    "Composer.Proposing": ("Asking the local model…", "Pidiendo frases al modelo local…"),
    "Composer.NoProposals": ("The model found no line made of this character's runs. Try another request.",
                             "El modelo no encontró frases hechas con los tramos de este personaje. Prueba otra petición."),
    "Composer.Pieces.One": ("{count} piece · cut between pauses", "{count} pieza · cortada entre pausas"),
    "Composer.Pieces.Other": ("{count} pieces · all cut between pauses", "{count} piezas · todas cortadas entre pausas"),
    "Composer.Play": ("Listen", "Escuchar"),
    "Composer.Adjust": ("Adjust", "Ajustar"),
    "Composer.ToLibrary": ("To the Library", "A la Biblioteca"),
    "Composer.Footnote": ("«To the Library» saves it pending and without a category: you choose it when publishing it.",
                          "«A la Biblioteca» la guarda pendiente y sin categoría: la eliges al publicarla."),
    "Composer.WriteMyself": ("Write the line myself", "Escribir yo la frase"),
    "Composer.Saved": ("Sent to the Library, pending", "Enviada a la Biblioteca, pendiente"),
    "Composer.NoCharacters": ("No character has words said with a sure voice yet. Extract the project's files first.",
                              "Aún no hay personajes con palabras dichas con voz segura. Extrae primero los archivos del proyecto."),
    "Composer.NoModel": ("The local model is not ready: download or choose one in Modelos to ask for lines.",
                         "El modelo local no está listo: descarga o elige uno en Modelos para pedir frases."),
    "Composer.Inventory.Title": ("{voice}'s inventory", "Inventario de {voice}"),
    "Composer.Inventory.Summary": ("{words} words · {runs} cuttable runs", "{words} palabras · {runs} tramos cortables"),
    "Composer.Inventory.Search": ("Search a word or a phrase", "Buscar una palabra o una frase"),
    "Composer.Inventory.LegendCut": ("is cut between pauses", "se corta entre pausas"),
    "Composer.Inventory.LegendFluent": ("said only in fluent speech: not used alone yet", "solo la dijo en habla seguida: aún no se usa sola"),
    "Composer.Inventory.Word": ("word", "palabra"),
    "Composer.Inventory.Count": ("{word} · said {count} times", "{word} · dicha {count} veces"),
    "Composer.Editor.Title": ("Adjust the line", "Ajustar la frase"),
    "Composer.Editor.WriteTitle": ("Write the line", "Escribir la frase"),
    "Composer.Editor.FromModel": ("Proposed by {model}, changed by hand. «Montage» cuts it again into runs {voice} said between pauses.",
                                  "Propuesta de {model}, cambiada a mano. «Montar» la vuelve a cortar en tramos que {voice} dijo entre pausas."),
    "Composer.Editor.FromTyped": ("Type a line. «Montage» cuts it into runs {voice} said between pauses.",
                                  "Escribe una frase. «Montar» la corta en tramos que {voice} dijo entre pausas."),
    "Composer.Editor.Line": ("Line", "Frase"),
    "Composer.Editor.Montage": ("Montage", "Montar"),
    "Composer.Editor.Summary": ("{pieces} pieces", "{pieces} piezas"),
    "Composer.Editor.Missing.One": ("{count} word missing", "falta {count} palabra"),
    "Composer.Editor.Missing.Other": ("{count} words missing", "faltan {count} palabras"),
    "Composer.Editor.Pieces": ("Pieces", "Piezas"),
    "Composer.Editor.PiecesHelp": ("The arrows change the take; ▶ plays the piece alone", "Las flechas cambian de toma; ▶ escucha la pieza sola"),
    "Composer.Editor.MissingWord": ("«{word}»: {voice} did not say it between pauses", "«{word}»: {voice} no la dijo entre pausas"),
    "Composer.Editor.MissingHelp": ("Change it for another word or look for it in the inventory. While it is there, the line cannot be saved.",
                                    "Cámbiala por otra palabra o búscala en el inventario. Mientras esté, la frase no se puede guardar."),
    "Composer.Editor.Back": ("Back to the proposals", "Volver a las propuestas"),
    "Composer.Editor.SavedPending": ("Saved pending and without a category", "Se guarda pendiente y sin categoría"),
    "Composer.Editor.Empty": ("Type a line and press «Montage».", "Escribe una frase y pulsa «Montar»."),
    "Composer.Editor.Replacements": ("Replacements", "Recambios"),
    "Composer.Editor.ReplacementsHelp": ("Other takes of the same words, cleanest first; «Use» puts one in its place.",
                                         "Otras tomas de las mismas palabras, la más limpia primero; «Usar» la encaja en su sitio."),
    "Composer.Editor.Use": ("Use", "Usar"),
    "Composer.Editor.InUse": ("In use", "En uso"),
    "Composer.Editor.NoReplacements": ("Only one take of these words.", "Solo hay una toma de estas palabras."),
    "Clips.Composed.Clean": ("Clean {clean}%", "Limpieza {clean} %"),

    # ---------------------------------------------------------------- tips (footer)
    "Tip.Composer.Extraction": ("Composition is turned on in Settings (or in the project's settings), like noise reduction.",
                                "La composición se activa en Ajustes (o en los ajustes del proyecto), como la reducción de ruido."),
    "Tip.Composer.Library": ("Composed lines arrive pending; they are approved or rejected like any clip.",
                             "Las compuestas llegan pendientes; se aprueban o rechazan como cualquier clip."),
    "Tip.Composer.Coverage": ("The «Coverage» view shows which categories each character has, real and composed.",
                              "La vista «Cobertura» muestra qué categorías tiene cada personaje, reales y compuestas."),
    "Tip.Composer.Tab": ("You only ask for what it should say; the category is chosen in the Library, when publishing.",
                         "Pides solo lo que quieres que diga; la categoría se elige en la Biblioteca, al publicar."),
    "Tip.Composer.Editor": ("«Adjust» opens the editor in place of the proposals, with the line written; «Write the line myself» opens it empty.",
                            "«Ajustar» abre el editor en lugar de las propuestas, con la frase escrita; «Escribir yo la frase» lo abre vacío."),
    "Tip.Composer.NoCategory": ("A composed line without a category shows «Category» above the buttons; «Approve and next» waits for you to choose one.",
                                "Una compuesta sin categoría muestra «Categoría» sobre los botones; «Aprobar y siguiente» espera a que elijas una."),
}

# Keys the interface no longer uses (my check of `n2.8`: the composed count shows no target).
RETIRED = ["Extraction.Tile.ByVoice", "Extraction.Tile.ComposedValue", "Extraction.Composition.Lines",
           # D220: a piece's edges are dragged on its waveform, not moved by buttons.
           "Clips.Composed.StartEarlier", "Clips.Composed.StartLater", "Clips.Composed.EndEarlier", "Clips.Composed.EndLater"]


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key in RETIRED:
        text, n = re.subn(r'[ \t]*<data name="' + re.escape(key) + r'"[^>]*>.*?</data>\r?\n', "", text, flags=re.S)
        changed += n
    for key, values in TEXT.items():
        value = escape(values[index])
        if f'name="{key}"' in text:
            pattern = r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>)(.*?)(</value></data>)'
            match = re.search(pattern, text, flags=re.S)
            if match and match.group(2) != value:
                text = text[:match.start(2)] + value + text[match.end(2):]
                changed += 1
            continue
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
    if lines:
        marker = "</root>"
        position = text.rindex(marker)
        text = text[:position] + newline.join(lines) + newline + text[position:]
    bom = path.read_bytes().startswith(b"\xef\xbb\xbf")
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines) + changed


if __name__ == "__main__":
    print("Strings.resx added:", add("Strings.resx", 0))
    print("Strings.es.resx added:", add("Strings.es.resx", 1))
