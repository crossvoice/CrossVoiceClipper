"""Adds slice S4's interface text to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/s4_strings.py
Keys already present are left as they are, except the ones in CHANGED, whose text S4 rewrites;
running it again changes nothing. The file is UTF-8 on purpose: localized text never goes through
a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- errors (typed codes)
    "Error.voice.not_found.Title": ("The character no longer exists", "El personaje ya no existe"),
    "Error.voice.not_found.Help": ("It may have been removed a moment ago. The list has been updated.", "Puede que se haya quitado hace un momento. La lista se ha actualizado."),
    "Error.voice.name_empty.Title": ("The name is missing", "Falta el nombre"),
    "Error.voice.name_empty.Help": ("Type the character's name.", "Escribe el nombre del personaje."),
    "Error.voice.name_too_long.Title": ("The name is too long", "El nombre es demasiado largo"),
    "Error.voice.name_too_long.Help": ("A character's name has at most {max} characters.", "El nombre de un personaje tiene como mucho {max} caracteres."),
    "Error.voice.name_invalid.Title": ("That name can't be used", "Ese nombre no vale"),
    "Error.voice.name_invalid.Help": ("«{name}» has characters a file name can't have (\\ / : * ? \" < > |) or ends in a dot. The name names the exported files.", "«{name}» lleva caracteres que un nombre de archivo no admite (\\ / : * ? \" < > |) o acaba en punto. El nombre da nombre a los archivos exportados."),
    "Error.voice.name_taken.Title": ("That name is taken", "Ese nombre ya existe"),
    "Error.voice.name_taken.Help": ("There is already a character called {name}.", "Ya hay un personaje que se llama {name}."),
    "Error.voice.phrase_not_found.Title": ("That phrase is no longer there", "Esa frase ya no está"),
    "Error.voice.phrase_not_found.Help": ("Its source may have been removed or prepared again. The list has been updated.", "Puede que su fuente se haya quitado o preparado otra vez. La lista se ha actualizado."),
    "Error.voice.item_not_prepared.Title": ("«{name}» isn't prepared yet", "«{name}» todavía no está preparado"),
    "Error.voice.item_not_prepared.Help": ("Wait until its preparation finishes and answer again.", "Espera a que termine su preparación y vuelve a responder."),
    "Error.voice.prepare_failed.Title": ("Couldn't be prepared", "No se pudo preparar"),
    "Error.voice.prepare_failed.Help": ("The audio engine failed twice with this file; the other files go on. Try «Retry»; the details are in the diagnostics.", "El motor de audio falló dos veces con este archivo; los demás siguen. Prueba «Reintentar»; el detalle está en el diagnóstico."),

    # ---------------------------------------------------------------- diagnostics events
    "Event.voice.prepared": ("File prepared: {name} ({phrases} phrases)", "Archivo preparado: {name} ({phrases} frases)"),
    "Event.voice.prepare_retried": ("The audio engine closed; a file is being prepared again", "El motor de audio se cerró; un archivo se prepara otra vez"),
    "Event.voice.added": ("Character added: {name}", "Personaje añadido: {name}"),
    "Event.voice.renamed": ("Character renamed: {from} → {to}", "Personaje renombrado: {from} → {to}"),
    "Event.voice.removed": ("Character removed: {name}", "Personaje quitado: {name}"),
    "Event.voice.strictness_changed": ("Strictness of {name}: {value}", "Exigencia de {name}: {value}"),
    "Event.voice.source_answered": ("All the audio of «{name}» is {voice}'s", "Todo el audio de «{name}» es de {voice}"),
    "Event.models.gpu_chosen": ("Graphics card chosen: {name}", "Tarjeta gráfica elegida: {name}"),

    # ---------------------------------------------------------------- project page (51 A)
    "Voices.Hero.Attention": ("● Voices to confirm", "● Voces por confirmar"),
    "Project.Voices.Show": ("See the voices", "Ver las voces"),
    "Tip.9": ("Assigning «Not on the list» helps too: it teaches Clipper voices it must not mix up.", "Asignar a «No es de la lista» también ayuda: enseña a Clipper voces que no debe confundir."),
    "Tip.10": ("Preparing is transcribing and taking each voice's fingerprint. It's done once per file; moving the library doesn't repeat it.", "Preparar es transcribir y tomar la huella de cada voz. Se hace una vez por archivo; mover la biblioteca no lo repite."),
    "Tip.11": ("A lower strictness finds more of a character's phrases, but sends more clips to review.", "Una exigencia más baja encuentra más frases del personaje, pero manda más clips a revisión."),

    # ---------------------------------------------------------------- Voices tab: the list
    "Voices.Title": ("Voices", "Voces"),
    "Voices.Add": ("Add character", "Añadir personaje"),
    "Voices.Characters": ("CHARACTERS", "PERSONAJES"),
    "Voices.Pending": ("TO CONFIRM", "POR CONFIRMAR"),
    "Voices.NoCharacters": ("No characters yet. Add one or assign samples.", "Aún no hay personajes. Añade uno o asigna muestras."),
    "Voices.NoCharactersQuestion": ("No characters yet. Answer the question or add one.", "Aún no hay personajes. Responde a la pregunta o añade uno."),
    "Voices.Join": ("{first} · {second}", "{first} · {second}"),
    "Voices.Entry.References.One": ("{count} reference", "{count} referencia"),
    "Voices.Entry.References.Other": ("{count} references", "{count} referencias"),
    "Voices.Entry.Step": ("{step} strictness", "exigencia {step}"),
    "Voices.Entry.Missing.One": ("{count} missing", "le falta {count}"),
    "Voices.Entry.Missing.Other": ("{count} missing", "le faltan {count}"),
    "Voices.Entry.None": ("No references yet", "Sin referencias todavía"),
    "Voices.Step.VeryLenient": ("very lenient", "muy permisiva"),
    "Voices.Step.Lenient": ("lenient", "permisiva"),
    "Voices.Step.Normal": ("normal", "normal"),
    "Voices.Step.Strict": ("strict", "estricta"),
    "Voices.Step.VeryStrict": ("very strict", "muy estricta"),
    "Voices.Step.Custom": ("custom", "personalizada"),
    "Voices.State.Recognized": ("✓ Recognized", "✓ Se reconoce"),
    "Voices.State.NeedsMore": ("● Needs more samples", "● Faltan muestras"),
    "Voices.State.NoReferences": ("Assign it samples", "Asígnale muestras"),
    "Voices.State.AnsweredOnly": ("✓ A whole source is theirs", "✓ Toda una fuente es suya"),
    "Voices.Pool.Title": ("Samples to assign", "Muestras por asignar"),
    "Voices.Pool.Entry": ("{assigned} of {total} · from {files}", "{assigned} de {total} · de {files}"),
    "Voices.Pool.Files.One": ("{count} prepared file", "{count} archivo preparado"),
    "Voices.Pool.Files.Other": ("{count} prepared files", "{count} archivos preparados"),
    "Voices.Question.Line": ("{kind} · a single voice", "{kind} · una sola voz"),
    "Voices.Question.State": ("● Whose is it?", "● ¿De quién es?"),

    # ---------------------------------------------------------------- page conditions (51 sheet)
    "Voices.Models.Title": ("The audio models are missing", "Faltan los modelos de audio"),
    "Voices.Models.Downloading": ("The voices are prepared when the download finishes ({percent} %).", "Las voces se preparan cuando termine la descarga ({percent} %)."),
    "Voices.Models.Text": ("The voices are prepared once they are installed.", "Las voces se preparan cuando estén instalados."),
    "Voices.Models.Show": ("See Models", "Ver Modelos"),
    "Voices.Restarted.Title": ("The audio engine closed and Clipper opened it again", "El motor de audio se ha cerrado y Clipper lo ha vuelto a abrir"),
    "Voices.Restarted.Text": ("{file} is being prepared again. Your voices and references were not touched.", "{file} se está preparando otra vez. Tus voces y referencias no se han tocado."),
    "Voices.Empty.Title": ("No sources yet", "Todavía no hay fuentes"),
    "Voices.Empty.Text": ("Add sources in the Sources tab: they are prepared on their own and their samples show up here.", "Añade fuentes en la pestaña Fuentes: se preparan solas y aquí aparecen sus muestras."),
    "Voices.Preparing.Title": ("Preparing the sources", "Preparando las fuentes"),
    "Voices.Preparing.Text": ("{prepared} of {total} files prepared. The samples show up as soon as the first one is done; there's no need to wait for all of them.", "{prepared} de {total} archivos preparados. Las muestras aparecen en cuanto termina el primero; no hace falta esperar a todos."),
    "Voices.Waiting.Title": ("No samples yet", "Todavía no hay muestras"),
    "Voices.Waiting.Text": ("They show up as soon as the first source is prepared.", "Aparecen en cuanto se prepara la primera fuente."),
    "Voices.Done.Title": ("No samples left to assign", "No quedan muestras por asignar"),
    "Voices.Done.Text": ("Every sample has an answer or is already recognized. «10 more» brings more when there are any.", "Cada muestra tiene respuesta o ya se reconoce. «Otras 10» trae más cuando las hay."),

    # ---------------------------------------------------------------- «Muestras por asignar» (51 A)
    "Voices.Pool.Subtitle": ("Varied phrases from the prepared sources. Listen to each one and say who is speaking: only what you confirm is used as a reference.", "Frases variadas de las fuentes preparadas. Escucha cada una y di quién habla: solo lo que confirmas se usa como referencia."),
    "Voices.Pool.Assigned": ("{assigned} of {total} assigned", "{assigned} de {total} asignadas"),
    "Voices.Pool.More": ("10 more", "Otras 10"),
    "Voices.Who": ("Who is speaking?", "¿Quién habla?"),
    "Voices.Chip.Other": ("+ Another character", "+ Otro personaje"),
    "Voices.Chip.NotListed": ("Not on the list", "No es de la lista"),
    "Voices.Chip.Mixed": ("Several voices or unclear", "Varias voces o no se entiende"),
    "Voices.Chip.NameHint": ("Character's name", "Nombre del personaje"),
    "Voices.Chip.Clear": ("Click again to clear the answer", "Haz clic otra vez para quitar la respuesta"),
    "Voices.Play": ("Listen", "Escuchar"),
    "Voices.Stop": ("Stop", "Parar"),
    "Voices.PlayFailed": ("The audio of this phrase could not be played.", "No se pudo reproducir el audio de esta frase."),
    "Voices.Quote": ("“{text}”", "«{text}»"),
    "Voices.Meta": ("{item} · {time} · {length}", "{item} · {time} · {length}"),
    "Voices.Seconds": ("{n} s", "{n} s"),

    # ---------------------------------------------------------------- a character (51, shared)
    "Voices.Character.Remove": ("Remove character…", "Quitar personaje…"),
    "Voices.Character.Recognized.One": ("✓ {count} reference", "✓ {count} referencia"),
    "Voices.Character.Recognized.Other": ("✓ {count} references", "✓ {count} referencias"),
    "Voices.Character.Progress": ("{count} of {min} references", "{count} de {min} referencias"),
    "Voices.Character.Text.Recognized": ("Their voice is recognized; 5 or more varied references work better. Suggestions learn from every answer: confirming one makes it a reference, and «No» marks it «Not on the list».", "Ya se reconoce su voz; con 5 referencias variadas o más, mejor. Las sugerencias aprenden de cada respuesta: confirmar una la convierte en referencia, y «No» la marca como «No es de la lista»."),
    "Voices.Character.Text.NeedsMore.One": ("{count} more reference and their voice is recognized; 5 or more varied ones work better. Until then, their phrases are not recognized or extracted as theirs.", "Le falta {count} referencia para que se reconozca su voz; con 5 variadas o más, mejor. Mientras le falte, sus frases no se reconocen ni se extraen como suyas."),
    "Voices.Character.Text.NeedsMore.Other": ("{count} more references and their voice is recognized; 5 or more varied ones work better. Until then, their phrases are not recognized or extracted as theirs.", "Le faltan {count} referencias para que se reconozca su voz; con 5 variadas o más, mejor. Mientras le falten, sus frases no se reconocen ni se extraen como suyas."),
    "Voices.Character.Text.None": ("Assign them at least {min} samples in «Samples to assign»; 5 or more varied references work better.", "Asígnale al menos {min} muestras en «Muestras por asignar»; con 5 referencias variadas o más, mejor."),
    "Voices.Character.Text.Answered": ("A whole source is theirs because you said so. To recognize their voice in the other sources, assign them at least {min} references.", "Toda una fuente es suya porque lo confirmaste tú. Para reconocer su voz en las demás fuentes, asígnale al menos {min} referencias."),
    "Voices.Character.Empty": ("No references or suggestions yet.", "Todavía no tiene referencias ni sugerencias."),
    "Voices.Confirmed": ("{meta} · confirmed by you", "{meta} · confirmada por ti"),
    "Voices.Reference": ("✓ Reference", "✓ Referencia"),
    "Voices.Reference.Remove": ("Remove", "Quitar"),
    "Voices.Suggestion.VerySimilar": ("Very similar", "Muy parecida"),
    "Voices.Suggestion.Similar": ("Similar", "Parecida"),
    # D90: suggestions already attributed to the character, and «No» with «Deshacer».
    "Voices.Suggestion.Attributed": ("Already {name}", "Ya es de {name}"),
    "Voices.Suggestion.Rejected": ("«{text}» now counts as «Not on the list».", "«{text}» ya cuenta como «No es de la lista»."),
    "Voices.Suggestion.Undo": ("Undo", "Deshacer"),
    # D91: the meter, the automatic strictness and «No está claro».
    "Voices.Step.Automatic": ("automatic", "automática"),
    "Voices.Meter.Title": ("How well Clipper has learned {name}", "Aprendizaje de la voz de {name}"),
    "Voices.Meter.Auto": ("Automatic strictness · minimum similarity {similarity} % · lead {margin} %", "Exigencia automática · parecido mínimo {similarity} % · ventaja {margin} %"),
    "Voices.Meter.Manual": ("Strictness set by hand · minimum similarity {similarity} % · lead {margin} %", "Exigencia fijada a mano · parecido mínimo {similarity} % · ventaja {margin} %"),
    "Voices.Meter.Fix": ("Set it by hand", "Fijarla a mano"),
    "Voices.Meter.AutoBack": ("Back to automatic", "Volver a automática"),
    "Voices.Meter.Text": ("The bar is how little your last answers still change what is recognized; the strictness adjusts itself to them.", "La barra es lo poco que cambian ya tus últimas respuestas lo reconocido; la exigencia se ajusta sola con ellas."),
    "Voices.Meter.TextManual": ("The bar is how little your last answers still change what is recognized; the strictness is set by hand.", "La barra es lo poco que cambian ya tus últimas respuestas lo reconocido; la exigencia está fijada a mano."),
    "Voices.Meter.Missing.One": ("It needs {count} more reference: the meter starts once their voice is recognized.", "Le falta {count} referencia: el medidor empieza cuando se reconoce su voz."),
    "Voices.Meter.Missing.Other": ("It needs {count} more references: the meter starts once their voice is recognized.", "Le faltan {count} referencias: el medidor empieza cuando se reconoce su voz."),
    "Voices.Meter.Learning": ("Learning", "Aprendiendo"),
    "Voices.Meter.Almost": ("Almost there", "Casi listo"),
    # D93, D94: the learning meter and the folded references.
    "Voices.State.RecognizedLearned": ("✓ Recognized · {percent} % learned", "✓ Se reconoce · {percent} % aprendido"),
    "Voices.State.RecognizedLearning": ("✓ Recognized · learning", "✓ Se reconoce · aprendiendo"),
    "Voices.Meter.Percent": ("{percent} %", "{percent} %"),
    "Voices.Meter.Decided": ("Of what sounds like {name}, Clipper already decides {percent} %; {doubtful}.", "De lo que se parece a {name}, Clipper ya decide el {percent} %; {doubtful}."),
    "Voices.Meter.DecidedShort": ("Of what sounds like {name}, Clipper already decides {percent} %.", "De lo que se parece a {name}, Clipper ya decide el {percent} %."),
    "Voices.Meter.StillLearning": ("The bar measures how little your last answers still change: it starts after a few more answers.", "La barra mide lo poco que cambian ya tus últimas respuestas: empieza tras unas cuantas respuestas más."),
    "Voices.Meter.Learned": ("Learned", "Aprendido"),
    "Voices.References.Line.One": ("{count} reference", "{count} referencia"),
    "Voices.References.Line.Other": ("{count} references", "{count} referencias"),
    "Voices.References.Show": ("Show", "Ver"),
    "Voices.References.Hide": ("Hide", "Ocultar"),
    "Voices.Suggestion.Unclear": ("Unclear", "No está claro"),
    "Voices.Suggestion.UnclearDone": ("«{text}» is now «Unclear».", "«{text}» queda como «No está claro»."),
    "Voices.Suggestion.Noisy": ("It's {name}, noisy", "Es {name}, con ruido"),
    "Voices.Suggestion.NoisyDone": ("«{text}» counts as {name}'s, noisy, and is not a reference.", "«{text}» cuenta como de {name}, con ruido, y no es referencia."),
    "Voices.Suggestion.Yes": ("It's {name}", "Es {name}"),
    "Voices.Suggestion.No": ("No", "No"),
    "Voices.Answered.Title": ("All the audio of «{name}» is theirs", "Todo el audio de «{name}» es suyo"),
    "Voices.Answered.Text": ("You confirmed it. This source needs no references.", "Lo confirmaste tú. Esta fuente no necesita referencias."),
    "Voices.Answered.Change": ("Change the answer", "Cambiar la respuesta"),
    "Voices.Strictness.Hint": ("Stricter: fewer phrases of another person, but more of theirs slip through.", "Más estricta: menos frases de otra persona, pero se escapan más suyas."),
    "Voices.Count.Title": ("With this strictness, in the whole project", "Con esta exigencia, en todo el proyecto"),
    "Voices.Count.Phrases.One": ("{count} phrase", "{count} frase"),
    "Voices.Count.Phrases.Other": ("{count} phrases", "{count} frases"),
    "Voices.Count.Files.One": ("{count} file", "{count} archivo"),
    "Voices.Count.Files.Other": ("{count} files", "{count} archivos"),
    "Voices.Count.Doubtful.One": ("{count} doubtful one would go to review", "{count} dudosa iría a revisión"),
    "Voices.Count.Doubtful.Other": ("{count} doubtful ones would go to review", "{count} dudosas irían a revisión"),
    "Voices.Remove.Caption": ("Remove character", "Quitar personaje"),
    "Voices.Remove.Question": ("Remove {name}?", "¿Quitar a {name}?"),
    "Voices.Remove.Text.One": ("Their {count} reference is no longer used and that sample goes back to «Samples to assign». No audio is deleted.", "Su {count} referencia deja de usarse y esa muestra vuelve a «Muestras por asignar». No se borra ningún audio."),
    "Voices.Remove.Text.Other": ("Their {count} references are no longer used and those samples go back to «Samples to assign». No audio is deleted.", "Sus {count} referencias dejan de usarse y esas muestras vuelven a «Muestras por asignar». No se borra ningún audio."),
    "Voices.Remove.TextNone": ("They have no references. No audio is deleted.", "No tiene referencias. No se borra ningún audio."),
    "Voices.Remove.Answers": ("Their «Yes, it's all {name}» answers are undone.", "Sus respuestas «Sí, todo es de {name}» se deshacen."),
    "Voices.Remove.Action": ("Remove character", "Quitar personaje"),
    "Voices.NameDialog.Add.Caption": ("Add character", "Añadir personaje"),
    "Voices.NameDialog.Add.Action": ("Add", "Añadir"),
    "Voices.NameDialog.Rename.Caption": ("Rename character", "Renombrar personaje"),
    "Voices.NameDialog.Rename.Action": ("Rename", "Renombrar"),
    "Voices.NameDialog.Name": ("Character's name", "Nombre del personaje"),
    "Voices.NameDialog.Hint": ("The name names the exported files (Mando_hello1_…), so it can't repeat in the project.", "El nombre da nombre a los archivos exportados (Mando_hello1_…), así que no se repite en el proyecto."),

    # ---------------------------------------------------------------- the single-voice question (52 A)
    "Voices.Question.Eyebrow": ("A SINGLE VOICE", "UNA SOLA VOZ"),
    "Voices.Question.Title": ("Only one voice is heard in «{name}»", "En «{name}» se oye una sola voz"),
    "Voices.Question.Text": ("Listen to these samples. If all the audio is the same character's, there's no need to confirm samples one by one.", "Escucha estas muestras. Si todo el audio es del mismo personaje, no hace falta confirmar muestras una a una."),
    "Voices.Question.Ask": ("Whose is all the audio of this source?", "¿Todo el audio de esta fuente es de…?"),
    "Voices.Question.Yes": ("Yes, it's all {name}", "Sí, todo es de {name}"),
    "Voices.Question.YesEmpty": ("Yes, it's all…", "Sí, todo es de…"),
    "Voices.Question.No": ("No, there are more voices", "No, hay más voces"),
    "Voices.Question.Hint": ("You can change the answer whenever you want.", "Puedes cambiar la respuesta cuando quieras."),

    # ---------------------------------------------------------------- Sources tab (53 A)
    "Sources.Column.Preparation": ("Preparation", "Preparación"),
    "Sources.Column.Voices": ("Voices heard", "Voces que se oyen"),
    "Sources.Prep.WaitingModels": ("Waiting for the models", "Esperando los modelos"),
    "Sources.Prep.Queued": ("Queued for preparation", "En cola para preparar"),
    "Sources.Prep.Transcribing": ("Transcribing", "Transcribiendo"),
    "Sources.Prep.Analyzing": ("Analyzing the voices", "Analizando las voces"),
    "Sources.Prep.Prepared": ("✓ Prepared", "✓ Preparado"),
    "Sources.Prep.Failed": ("Couldn't be prepared", "No se pudo preparar"),
    "Sources.Folder.Prepared": ("{prepared} of {total} prepared", "{prepared} de {total} preparados"),
    "Sources.Voices.Separator": (" · ", " · "),
    "Sources.Voices.Unrecognized": ("{minutes} min unrecognized", "{minutes} min sin reconocer"),
    "Sources.Voices.UnrecognizedAfter": (" · {minutes} min unrecognized", " · {minutes} min sin reconocer"),
    "Sources.Tooltip": ("{kind} · {origin}", "{kind} · {origin}"),

    # ---------------------------------------------------------------- Models page (54 B)
    "Models.Gpu.Others.One": ("{names} isn't listed: it isn't compatible with Clipper.", "{names} no aparece: no es compatible con Clipper."),
    "Models.Gpu.Others.Other": ("{names} aren't listed: they aren't compatible with Clipper.", "{names} no aparecen: no son compatibles con Clipper."),
    "Models.Gpu.NamesSeparator": (", ", ", "),
}

# Keys whose text S4 rewrites: the summary no longer says preparation comes later.
CHANGED = {
    "Project.Sources.Next": ("Clipper prepares your sources on its own: it transcribes them and takes each voice's fingerprint. In «Voices» you say who is speaking.",
                             "Clipper prepara tus fuentes solo: las transcribe y toma la huella de cada voz. En «Voces» dices quién habla."),
}


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    changed = 0
    for key, values in CHANGED.items():
        pattern = re.compile(r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>)(.*?)(</value></data>)')
        value = escape(values[index])
        text, count = pattern.subn(lambda m: m.group(1) + value + m.group(3), text)
        if count != 1:
            raise SystemExit(f"{file_name}: {key} found {count} times")
        changed += 1
    lines = []
    for key, values in TEXT.items():
        if f'name="{key}"' in text:
            continue
        value = escape(values[index])
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
    if lines:
        marker = "</root>"
        position = text.rindex(marker)
        text = text[:position] + newline.join(lines) + newline + text[position:]
    bom = path.read_bytes().startswith(b"\xef\xbb\xbf")
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines), changed


if __name__ == "__main__":
    print("Strings.resx (added, rewritten):", add("Strings.resx", 0))
    print("Strings.es.resx (added, rewritten):", add("Strings.es.resx", 1))
