"""Adds slice S5's interface text to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/s5_strings.py
Keys already present are left as they are; the keys in REMOVED (the grey «Revisión» tab and the summary's
note about grey tabs, D106) are taken out. Running it again changes nothing. The file is UTF-8 on purpose:
localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- errors (typed codes)
    "Error.extraction.failed.Title": ("Couldn't be extracted", "No se pudo extraer"),
    "Error.extraction.failed.Help": ("Something failed twice while extracting this source; the others go on. Try «Retry»; the details are in the diagnostics.",
                                     "Algo falló dos veces al extraer esta fuente; las demás siguen. Prueba «Reintentar»; el detalle está en el diagnóstico."),
    "Error.extraction.not_ready.Title": ("Extraction can't start yet", "Todavía no se puede extraer"),
    "Error.extraction.not_ready.Help": ("It needs a prepared source, a recognized character and the models installed.",
                                        "Hace falta una fuente preparada, un personaje reconocido y los modelos instalados."),
    "Error.clip.not_found.Title": ("The clip no longer exists", "El clip ya no existe"),
    "Error.clip.not_found.Help": ("Its source may have been extracted again. The list has been updated.",
                                  "Puede que su fuente se haya vuelto a extraer. La lista se ha actualizado."),
    "Error.clip.audio_failed.Title": ("The clip's audio couldn't be read", "No se pudo leer el audio del clip"),
    "Error.clip.audio_failed.Help": ("Its file may have been moved or deleted outside Clipper; the details are in the diagnostics.",
                                     "Puede que su archivo se haya movido o borrado fuera de Clipper; el detalle está en el diagnóstico."),

    # ---------------------------------------------------------------- diagnostics events
    "Event.extraction.started": ("Extraction started", "Extracción iniciada"),
    "Event.extraction.paused": ("Extraction paused", "Extracción en pausa"),
    "Event.extraction.resumed": ("Extraction resumed", "Extracción reanudada"),
    "Event.extraction.cancelled": ("Extraction cancelled", "Extracción cancelada"),
    "Event.extraction.item_done": ("Source extracted: {name} ({published} published, {pending} pending)",
                                   "Fuente extraída: {name} ({published} publicados, {pending} pendientes)"),
    "Event.extraction.item_retried": ("Something failed while extracting a source; it is extracted again",
                                      "Algo falló al extraer una fuente; se extrae otra vez"),
    "Event.extraction.translation_failed": ("The clips of {name} couldn't be translated; their original text stays",
                                            "No se pudieron traducir los clips de {name}; se queda su texto original"),
    "Event.extraction.classification_retried": ("The classification of a source failed; it is tried again",
                                                "La clasificación de una fuente falló; se intenta otra vez"),

    # ---------------------------------------------------------------- shell
    "Footer.Status.Extracting": ("CrossVoice Clipper · Extracting {name}", "CrossVoice Clipper · Extrayendo {name}"),
    "Tip.12": ("New sources prepared after you press «Extract» join the queue by themselves.",
               "Las fuentes que se preparen después de pulsar «Extraer» entran solas en la cola."),
    "Tip.13": ("Pausing keeps what is finished; when you resume, the source in progress goes on where it stopped.",
               "Pausar conserva lo terminado; al reanudar, la fuente en curso sigue donde se quedó."),
    "Tip.14": ("The Library is read-only for now: listen to the clips and see why they are pending.",
               "La Biblioteca es de solo lectura por ahora: escucha los clips y mira por qué están pendientes."),

    # ---------------------------------------------------------------- Sources (53 A) and Models
    "Sources.Prep.DetectingSounds": ("Detecting sounds", "Detectando sonidos"),
    "Models.Denoise.Name": ("Noise reduction", "Reducción de ruido"),
    "Models.Denoise.Text": ("Cleans music and noise behind the voice", "Limpia la música y el ruido detrás de la voz"),

    # ---------------------------------------------------------------- Extraction: before «Extraer» (61, shared)
    "Extraction.Eyebrow": ("EXTRACTION", "EXTRACCIÓN"),
    "Extraction.Title": ("Extract the clips of {name}", "Extraer los clips de {name}"),
    "Extraction.Subtitle": ("The prepared sources of this project are processed one at a time, only while it is open.",
                            "Se procesan una a una las fuentes preparadas de este proyecto, solo mientras está abierto."),
    "Extraction.Names.And": ("{first} and {last}", "{first} y {last}"),
    "Extraction.Names.More.One": ("{names} and 1 more", "{names} y 1 más"),
    "Extraction.Names.More.Other": ("{names} and {count} more", "{names} y {count} más"),
    "Extraction.Prepared.One": ("1 prepared source", "1 fuente preparada"),
    "Extraction.Prepared.Other": ("{count} prepared sources", "{count} fuentes preparadas"),
    "Extraction.Prepared.None": ("No source prepared yet", "Ninguna fuente preparada todavía"),
    "Extraction.Prepared.List": ("{names}.", "{names}."),
    "Extraction.Prepared.NoneText": ("Sources are prepared by themselves once you add them in Sources.",
                                     "Las fuentes se preparan solas al añadirlas en Fuentes."),
    "Extraction.Preparing.One": ("{names} is being prepared and will join by itself when it finishes.",
                                 "{names} se está preparando y entrará sola al terminar."),
    "Extraction.Preparing.Other": ("{names} are being prepared and will join by themselves when they finish.",
                                   "{names} se están preparando y entrarán solas al terminar."),
    "Extraction.Voices.One": ("1 recognized character", "1 personaje reconocido"),
    "Extraction.Voices.Other": ("{count} recognized characters", "{count} personajes reconocidos"),
    "Extraction.Voices.None": ("No recognized character", "Ningún personaje reconocido"),
    "Extraction.Voices.Missing.One": ("{names} isn't recognized yet, so their phrases won't give clips.",
                                      "{names} aún no está reconocido, así que sus frases no darán clips."),
    "Extraction.Voices.Missing.Other": ("{names} aren't recognized yet, so their phrases won't give clips.",
                                        "{names} aún no están reconocidos, así que sus frases no darán clips."),
    "Extraction.Voices.NoneText": ("Confirm samples in Voices so the phrases have an owner.",
                                   "Confirma muestras en Voces para que las frases tengan dueño."),
    "Extraction.Categories.One": ("1 active category", "1 categoría activa"),
    "Extraction.Categories.Other": ("{count} active categories", "{count} categorías activas"),
    "Extraction.Categories.Template": ("From the {template} template.", "De la plantilla {template}."),
    "Extraction.Noise.On": ("Noise reduction on", "Reducción de ruido activada"),
    "Extraction.Noise.Off": ("Noise reduction off", "Reducción de ruido desactivada"),
    "Extraction.Noise.OnText": ("Clips with music or noise behind them and phrases marked «noisy» are cleaned.",
                                "Se limpian los clips con música o ruido detrás y las frases marcadas «con ruido»."),
    "Extraction.Noise.OffText": ("Clips with music or noise behind them will stay pending. It is turned on in Project settings.",
                                 "Los clips con música o ruido detrás quedarán pendientes. Se activa en Ajustes del proyecto."),
    "Extraction.Explain.Before": ("Clipper looks in each source for the phrases and sounds that fit your categories. ",
                                  "Clipper busca en cada fuente las frases y los sonidos que encajan en tus categorías. "),
    "Extraction.Explain.Safe": ("Safe clips publish by themselves", "Los clips seguros se publican solos"),
    "Extraction.Explain.Middle": ("; doubtful ones stay ", "; los dudosos quedan "),
    "Extraction.Explain.Pending": ("pending", "pendientes"),
    "Extraction.Explain.After": (" in the Library, with the reason. You can pause whenever you want.",
                                 " en la Biblioteca, con el motivo. Puedes pausar cuando quieras."),
    "Extraction.Start": ("Extract", "Extraer"),
    "Extraction.Estimate": ("About {time} for {sources} on this graphics card", "Unos {time} para {sources} en esta tarjeta gráfica"),
    "Extraction.EstimateHours": ("About {time} for {sources} on this graphics card", "Unas {time} para {sources} en esta tarjeta gráfica"),
    "Extraction.EstimateShort": ("Less than a minute for {sources} on this graphics card", "Menos de un minuto para {sources} en esta tarjeta gráfica"),
    "Extraction.Before.Title": ("Before you start", "Antes de empezar"),
    "Extraction.Before.Text": ("The better Clipper knows each voice, the more clips publish by themselves. The learning meter in Voices tells you when a voice is ready.",
                               "Cuanto mejor conozca Clipper cada voz, más clips se publican solos. El medidor de aprendizaje de Voces te dice cuándo una voz está lista."),
    "Extraction.Before.None": ("No character is recognized yet.", "Aún no hay personajes reconocidos."),
    "Extraction.Before.Note": ("You can keep confirming voices during the extraction: it counts for the sources not extracted yet.",
                               "Puedes seguir confirmando voces durante la extracción: cuenta para las fuentes que aún no se han extraído."),
    "Extraction.Voice.Learning": ("Learning {percent} %", "Aprendizaje {percent} %"),
    "Extraction.Voice.StillLearning": ("Learning", "Aprendiendo"),
    "Extraction.Voice.Ready": ("✓ Ready", "✓ Lista"),
    "Extraction.Voice.NotReady": ("● Still learning", "● Aún aprendiendo"),

    # ---------------------------------------------------------------- why «Extraer» is not possible (61 sheet)
    "Extraction.Blocked.NoPrepared.Title": ("No source is prepared yet.", "Aún no hay fuentes preparadas."),
    "Extraction.Blocked.NoPrepared.Text": ("You can extract once the first one finishes its preparation.",
                                           "Podrás extraer cuando la primera termine de prepararse."),
    "Extraction.Blocked.NoVoices.Title": ("No character is recognized yet.", "Aún no hay ningún personaje reconocido."),
    "Extraction.Blocked.NoVoices.Text": ("Confirm samples in Voices so the phrases have an owner.",
                                         "Confirma muestras en Voces para que las frases tengan dueño."),
    "Extraction.Blocked.NoModels.Title": ("Some models are missing to extract.", "Faltan modelos para extraer."),
    "Extraction.Blocked.NoModels.Text": ("Install the audio models and the language model on the Models page.",
                                         "Instala los modelos de audio y el modelo de lenguaje en la página Modelos."),
    "Extraction.Blocked.NoGpu.Title": ("Clipper needs a compatible graphics card to extract.",
                                       "Clipper necesita una tarjeta gráfica compatible para extraer."),
    "Extraction.Blocked.NoGpu.Text": ("Check the Models page.", "Revisa la página Modelos."),
    "Extraction.Blocked.ShowSources": ("Go to Sources", "Ir a Fuentes"),
    "Extraction.Blocked.ShowVoices": ("Go to Voices", "Ir a Voces"),
    "Extraction.Blocked.ShowModels": ("Go to Models", "Ir a Modelos"),

    # ---------------------------------------------------------------- the queue (61 A)
    "Extraction.Tile.Sources": ("SOURCES EXTRACTED", "FUENTES EXTRAÍDAS"),
    "Extraction.Tile.SourcesValue": ("{done} of {total}", "{done} de {total}"),
    "Extraction.Tile.Published": ("CLIPS PUBLISHED", "CLIPS PUBLICADOS"),
    "Extraction.Tile.PublishedNote": ("Passed every control", "Pasaron todos los controles"),
    "Extraction.Tile.Pending": ("CLIPS TO REVIEW", "CLIPS POR REVISAR"),
    "Extraction.Tile.PendingNote": ("Waiting in the Library", "Esperan en la Biblioteca"),
    "Extraction.Tile.Left": ("TIME LEFT", "TIEMPO RESTANTE"),
    "Extraction.Tile.LessThanMinute": ("Under 1 min", "Menos de 1 min"),
    "Extraction.Stage.Prepare": ("Prepare", "Preparar"),
    "Extraction.Stage.Classify": ("Classify", "Clasificar"),
    "Extraction.Stage.Clean": ("Clean noise", "Limpiar ruido"),
    "Extraction.Stage.Publish": ("Publish", "Publicar"),
    "Extraction.Row.Preparing": ("Preparing", "Preparando"),
    "Extraction.Row.PreparingPercent": ("Preparing · {percent} %", "Preparando · {percent} %"),
    "Extraction.Row.WaitingPreparation": ("Queued for preparation", "En cola para preparar"),
    "Extraction.Row.PreparingNew": ("Preparing · will join by itself", "Preparando · entrará sola"),
    "Extraction.Row.Queued": ("Queued", "En cola"),
    "Extraction.Row.Classifying": ("Classifying · {percent} %", "Clasificando · {percent} %"),
    "Extraction.Row.Cleaning": ("Cleaning noise · {percent} %", "Limpiando ruido · {percent} %"),
    "Extraction.Row.Publishing": ("Publishing · {percent} %", "Publicando · {percent} %"),
    "Extraction.Row.Done": ("{published} · {pending}", "{published} · {pending}"),
    "Extraction.Row.Published.One": ("1 published", "1 publicado"),
    "Extraction.Row.Published.Other": ("{count} published", "{count} publicados"),
    "Extraction.Row.Pending.One": ("1 pending", "1 pendiente"),
    "Extraction.Row.Pending.Other": ("{count} pending", "{count} pendientes"),
    "Extraction.Row.NoClips": ("No clips", "Sin clips"),
    "Extraction.Row.Failed": ("Couldn't be extracted", "No se pudo extraer"),
    "Extraction.Row.Retry": ("Retry", "Reintentar"),
    "Extraction.Row.New": ("new", "nuevo"),
    "Extraction.Row.Reextract": ("Extract again", "Volver a extraer"),
    "Extraction.Row.ReextractTooltip": ("Replaces its pending clips and keeps the published ones.",
                                        "Sustituye sus clips pendientes y conserva los publicados."),
    "Extraction.Empty": ("No source is prepared yet; the ones that get prepared will join by themselves.",
                         "Todavía no hay fuentes preparadas; las que se preparen entrarán solas."),
    "Extraction.Translation": ("The clips are translated into English afterwards, without stopping the extraction.",
                               "La traducción de los clips al español se hace después, sin parar la extracción."),

    # ---------------------------------------------------------------- project banner (61 A, 61 sheet)
    "Extraction.Pause": ("Pause", "Pausar"),
    "Extraction.Resume": ("Resume", "Reanudar"),
    "Extraction.Cancel": ("Cancel", "Cancelar"),
    "Extraction.ShowLibrary": ("View in the Library", "Ver en la Biblioteca"),
    "Extraction.Pill.Running": ("● Extracting {current} of {total}", "● Extrayendo {current} de {total}"),
    "Extraction.Pill.Paused": ("● Paused · {done} of {total}", "● En pausa · {done} de {total}"),
    "Extraction.Pill.Finished.One": ("✓ Extraction finished · 1 source", "✓ Extracción terminada · 1 fuente"),
    "Extraction.Pill.Finished.Other": ("✓ Extraction finished · {count} sources", "✓ Extracción terminada · {count} fuentes"),
    "Extraction.Pill.FinishedFailed.One": ("● Extraction finished · 1 source couldn't be extracted",
                                           "● Extracción terminada · 1 fuente no se pudo extraer"),
    "Extraction.Pill.FinishedFailed.Other": ("● Extraction finished · {count} sources couldn't be extracted",
                                             "● Extracción terminada · {count} fuentes no se pudieron extraer"),
    "Extraction.Pill.AllFailed.One": ("● 1 source couldn't be extracted", "● 1 fuente no se pudo extraer"),
    "Extraction.Pill.AllFailed.Other": ("● {count} sources couldn't be extracted", "● {count} fuentes no se pudieron extraer"),
    "Extraction.Cancel.Caption": ("Extraction", "Extracción"),
    "Extraction.Cancel.Question": ("Cancel the extraction?", "¿Cancelar la extracción?"),
    "Extraction.Cancel.Kept.One": ("The finished source keeps its clips.", "La fuente terminada conserva sus clips."),
    "Extraction.Cancel.Kept.Other": ("The {count} finished sources keep their clips.", "Las {count} fuentes terminadas conservan sus clips."),
    "Extraction.Cancel.KeptNone": ("No source has finished yet.", "Todavía no ha terminado ninguna fuente."),
    "Extraction.Cancel.Running": ("{name} goes back to not extracted.", "{name} vuelve a quedar sin extraer."),
    "Extraction.Cancel.New": ("New sources won't join by themselves until you press «Extract».",
                              "Las fuentes nuevas ya no entrarán solas hasta que pulses «Extraer»."),
    "Extraction.Cancel.Keep": ("Keep extracting", "Seguir extrayendo"),
    "Extraction.Cancel.Action": ("Cancel the extraction", "Cancelar la extracción"),

    # ---------------------------------------------------------------- Library (62 A)
    "Clips.Filter.All": ("All {count}", "Todos {count}"),
    "Clips.Filter.Published": ("Published {count}", "Publicados {count}"),
    "Clips.Filter.Pending": ("Pending {count}", "Pendientes {count}"),
    "Clips.Filter.AllCharacters": ("All characters", "Todos los personajes"),
    "Clips.Filter.AllCategories": ("All categories", "Todas las categorías"),
    "Clips.Filter.NoCategory": ("No category", "Sin categoría"),
    "Clips.Filter.AllKinds": ("Phrases and sounds", "Frases y sonidos"),
    "Clips.Filter.Speech": ("Phrases", "Frases"),
    "Clips.Filter.Sounds": ("Special sounds", "Sonidos especiales"),
    "Clips.Column.Clip": ("Clip", "Clip"),
    "Clips.Column.Character": ("Character", "Personaje"),
    "Clips.Column.Category": ("Category", "Categoría"),
    "Clips.Column.Source": ("Source", "Fuente"),
    "Clips.Column.Duration": ("Duration", "Duración"),
    "Clips.Column.State": ("State", "Estado"),
    "Clips.NoWords": ("No words", "Sin palabras"),
    "Clips.Sound.Laughter": ("Laughter", "Risa"),
    "Clips.Sound.Screams": ("Scream", "Grito"),
    "Clips.Sound.Crying": ("Crying or whimpering", "Llanto o quejido"),
    "Clips.Sound.Sighs": ("Sigh or effort", "Suspiro o esfuerzo"),
    "Clips.Sound.Unknown": ("Special sound", "Sonido especial"),
    "Clips.Proposed": ("{name} (proposed)", "{name} (propuesto)"),
    "Clips.NoCharacter": ("No character", "Sin personaje"),
    "Clips.RetiredCategory": ("Retired category", "Categoría retirada"),
    "Clips.SoundModel": ("Sound model (AST)", "Modelo de sonidos (AST)"),
    "Clips.Where": ("{item} · {time}", "{item} · {time}"),
    "Clips.Range": ("{item} · {start}–{end}", "{item} · {start}–{end}"),
    "Clips.State.Published": ("✓ Published", "✓ Publicado"),
    "Clips.State.Pending": ("● Pending", "● Pendiente"),
    "Clips.Reason.Voice": ("Doubtful voice", "Voz dudosa"),
    "Clips.Reason.Category": ("The category isn't clear", "La categoría no está clara"),
    "Clips.Reason.Uncategorized": ("No category", "Sin categoría"),
    "Clips.Reason.Edges": ("Doubtful edges", "Bordes dudosos"),
    "Clips.Reason.Transcription": ("Doubtful transcription", "Transcripción dudosa"),
    "Clips.Reason.Background": ("Background noise not cleaned", "Ruido de fondo sin limpiar"),
    "Clips.Reason.TooLong": ("Too long", "Demasiado largo"),
    "Clips.Reason.SoundWho": ("Sound: unsure whose it is", "Sonido: falta saber de quién es"),
    "Clips.Reason.SoundGroup": ("A sound that doesn't publish by itself", "Sonido que no se publica solo"),
    "Clips.Reason.Other": ("Waiting for you to check it", "Espera a que lo revises"),
    "Clips.Reason.None": ("Passed every check", "Pasó todas las comprobaciones"),
    "Clips.Detail.Character": ("Character", "Personaje"),
    "Clips.Detail.Category": ("Category", "Categoría"),
    "Clips.Detail.Source": ("Source", "Fuente"),
    "Clips.Detail.Duration": ("Duration", "Duración"),
    "Clips.Detail.ClassifiedBy": ("Classified by", "Clasificado por"),
    "Clips.Detail.DetectedBy": ("Detected by", "Detectado por"),
    "Clips.Detail.How": ("HOW IT WAS DECIDED", "CÓMO SE DECIDIÓ"),
    "Clips.Detail.Note": ("Approving, correcting or trimming will come soon, right here.",
                          "Aprobar, corregir o recortar llegará pronto aquí mismo."),
    "Clips.Detail.Choose": ("Choose a clip to hear it and see how it was decided.",
                            "Elige un clip para escucharlo y ver cómo se decidió."),
    "Clips.How.VoiceOk": ("{name}'s voice recognized", "Voz de {name} reconocida"),
    "Clips.How.VoiceDoubtful": ("Doubtful voice: it may not be {name}", "Voz dudosa: puede no ser de {name}"),
    "Clips.How.VoiceUnknown": ("Doubtful voice: unsure whose it is", "Voz dudosa: no se sabe de quién es"),
    "Clips.How.CategoryOk": ("Category “{category}” confirmed", "Categoría «{category}» confirmada"),
    "Clips.How.CategoryDoubtful": ("Category: the check didn't confirm “{category}”", "Categoría: la comprobación no confirmó «{category}»"),
    "Clips.How.Uncategorized": ("No category: it couldn't be classified", "Sin categoría: no se pudo clasificar"),
    "Clips.How.CategoryRetired": ("Its category is no longer in the project's template", "Su categoría ya no está en la plantilla del proyecto"),
    "Clips.How.EdgesOk": ("Clean edges", "Bordes limpios"),
    "Clips.How.EdgesDoubtful": ("Doubtful edges: another phrase starts or ends right next to it",
                                "Bordes dudosos: otra frase empieza o acaba justo al lado"),
    "Clips.How.TranscriptionOk": ("Confident transcription", "Transcripción segura"),
    "Clips.How.TranscriptionDoubtful": ("Unsure transcription", "Transcripción poco segura"),
    "Clips.How.Cleaned": ("Background noise cleaned", "Ruido de fondo limpiado"),
    "Clips.How.CleanedVoiceChanged": ("Noise cleaned, but the voice changed when cleaning it", "Ruido limpiado, pero la voz cambió al limpiarlo"),
    "Clips.How.Background": ("Music or noise behind it, not cleaned", "Música o ruido detrás sin limpiar"),
    "Clips.How.NoBackground": ("No background noise", "Sin ruido de fondo"),
    "Clips.How.TooLong": ("Longer than the duration limit", "Más largo que el límite de duración"),
    "Clips.How.Sound": ("Special sound: {group}, no words", "Sonido especial: {group}, sin palabras"),
    "Clips.How.SoundGroup": ("Special sound: {group}, which doesn't publish by itself", "Sonido especial: {group}, que no se publica solo"),
    "Clips.How.WhoCertain": ("Whose it is: {name}", "De quién es: {name}"),
    "Clips.How.WhoProposed": ("Whose it is: {name} speaks right before or after; proposed, not confirmed yet",
                              "De quién es: {name} habla justo antes o después; está propuesto, falta confirmarlo"),
    "Clips.How.WhoUnknown": ("Whose it is: unknown", "De quién es: no se sabe"),
    "Clips.PlayFailed": ("This clip's audio couldn't be played.", "No se pudo reproducir el audio de este clip."),
    "Clips.Empty.Title": ("No clips yet", "Todavía no hay clips"),
    "Clips.Empty.Text": ("Clips appear here when the extraction publishes them or leaves them pending.",
                         "Los clips aparecen aquí cuando la extracción los publica o los deja pendientes."),
    "Clips.Empty.Show": ("Go to Extraction", "Ir a Extracción"),
    "Clips.NoMatches": ("No clip matches these filters.", "Ningún clip con estos filtros."),
}

# D106: no «Revisión» tab, and the project page has no grey tabs left.
# My check of s5: the «Modelo local» box (the prototype's model console).
TEXT.update({
    "ModelConsole.Show": ("Show the model", "Ver el modelo"),
    "ModelConsole.Hide": ("Hide the model", "Ocultar el modelo"),
    "ModelConsole.Header": ("Local model · {activity}", "Modelo local · {activity}"),
    "ModelConsole.Note": ("The model's reasons as it writes them, in English", "Las explicaciones del modelo tal como las escribe, en inglés"),
    "ModelConsole.Activity.Idle": ("waiting", "en espera"),
    "ModelConsole.Activity.Done": ("finished", "terminado"),
    "ModelConsole.Activity.Loading": ("loading the language model…", "cargando el modelo de lenguaje…"),
    "ModelConsole.Activity.Classifying": ("classifying", "clasificando"),
    "ModelConsole.Activity.Checking": ("checking the categories", "comprobando las categorías"),
    "ModelConsole.Activity.Translating": ("translating", "traduciendo"),
    "ModelConsole.Classification": ("Classification proposal · group {batch} of {batches}", "Propuesta de clasificación · grupo {batch} de {batches}"),
    "ModelConsole.Check": ("Category check · {number}", "Comprobación de categoría · {number}"),
    "ModelConsole.Attempt": ("attempt {attempt} of 3", "intento {attempt} de 3"),
    "ModelConsole.OneByOne": ("line by line", "frase a frase"),
    "ModelConsole.Separator": (" · ", " · "),
    "ModelConsole.Retry": ("The answer didn't fit what was asked (attempt {attempt} of 3); it is asked again.",
                           "La respuesta no encajaba con lo pedido (intento {attempt} de 3); se pide otra vez."),
    "ModelConsole.Fragment": ("Fragment: {text}", "Fragmento: {text}"),
    "ModelConsole.Category": ("Category: {name}", "Categoría: {name}"),
    "ModelConsole.NoCategory": ("none", "ninguna"),
    "ModelConsole.Fits": ("Fits the definition: {answer}", "Coincide con la definición: {answer}"),
    "ModelConsole.Yes": ("Yes", "Sí"),
    "ModelConsole.No": ("No", "No"),
    "ModelConsole.Empty": ("The model's answers appear here as each one finishes.", "Las respuestas del modelo aparecerán aquí al terminar cada una."),
    "ModelConsole.Trimmed": ("[Only the latest answers are shown.]", "[Se muestran solo las respuestas más recientes.]"),
})

# Keys whose text changed after they were added: their value is replaced (my check of s5).
CHANGED = ["Extraction.Tile.Published", "Extraction.Tile.Pending", "Extraction.Row.PreparingPercent"]

REMOVED = ["Project.Tab.Review", "Project.Empty.Tabs"]


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    removed = 0
    for key in REMOVED:
        pattern = re.compile(r'[ \t]*<data name="' + re.escape(key) + r'" xml:space="preserve"><value>.*?</value></data>\r?\n')
        text, count = pattern.subn("", text)
        removed += count
    for key in CHANGED:
        value = escape(TEXT[key][index])
        pattern = re.compile(r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>).*?(</value></data>)')
        text = pattern.sub(lambda m: m.group(1) + value + m.group(2), text)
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
    return len(lines), removed


if __name__ == "__main__":
    print("Strings.resx (added, removed):", add("Strings.resx", 0))
    print("Strings.es.resx (added, removed):", add("Strings.es.resx", 1))
