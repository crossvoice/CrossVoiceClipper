"""M9 (D300-D304): the assistant knows Clipper itself, looks up the series on the internet, has one limit for its lookups and does what is done by hand; and deleting
rejected clips in the Library. Adds and drops the texts in the Desktop's catalogs (D10): the English and the Spanish here, and the dropped keys in every language's with
their records. The other languages' new entries go in with catalog.py.

Run from the repository root: python -I tools/localization/m9_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
import sys
from pathlib import Path
from xml.sax.saxutils import escape

sys.path.insert(0, str(Path(__file__).resolve().parent))
import catalog  # noqa: E402

# key: (English, Spanish)
TEXT = {
    # ---- the buttons of the new cards; «.Marked» counts what is left marked
    "Assistant.Button.Duplicate": ("Duplicate", "Duplicar"),
    "Assistant.Button.DeleteProfile": ("Delete profile", "Eliminar perfil"),
    "Assistant.Button.Move": ("Move", "Mover"),
    "Assistant.Button.Compose": ("Compose", "Componer"),
    "Assistant.Button.ToLibrary": ("Send to the Library", "Enviar a la Biblioteca"),
    "Assistant.Button.ToLibrary.Marked.One": ("Send 1 to the Library", "Enviar 1 a la Biblioteca"),
    "Assistant.Button.ToLibrary.Marked.Other": ("Send {count} to the Library", "Enviar {count} a la Biblioteca"),
    "Assistant.Button.DeleteClips": ("Delete", "Borrar"),
    "Assistant.Button.DeleteClips.Marked.One": ("Delete 1 clip", "Borrar 1 clip"),
    "Assistant.Button.DeleteClips.Marked.Other": ("Delete {count} clips", "Borrar {count} clips"),
    "Assistant.Unit.Projects.One": ("1 project", "1 proyecto"),
    "Assistant.Unit.Projects.Other": ("{count} projects", "{count} proyectos"),
    # ---- what a card never says it did
    "Assistant.Say.NothingReady": (
        "I have prepared nothing. Tell me what you want me to do and I will put it on a card for you to confirm.",
        "No he preparado nada. Dime qué quieres que haga y te lo pongo en una tarjeta para que lo confirmes."),
    # ---- a category's texts (256 C)
    "Assistant.Do.CategoryAdd.Written": (
        "None of the ones Clipper brings quite fits, so I wrote one. You can correct it right here before you add it.",
        "Ninguna de las que trae Clipper encaja del todo, así que he escrito una. Puedes retocarla aquí mismo antes de añadirla."),
    "Assistant.Do.Define.Title": ("Change the definition of {name}", "Cambiar la definición de {name}"),
    "Assistant.Do.Define.New": ("Write the definition of {name}", "Escribir la definición de {name}"),
    "Assistant.Do.Define.Template": (
        "In the template “{template}”. You can correct it right here before you save it.",
        "En la plantilla «{template}». Puedes retocarla aquí mismo antes de guardarla."),
    "Assistant.Do.Define.Clips": (
        "The published clips stay as they are; the doubtful ones can be classified again.",
        "Los clips ya publicados se quedan como están; los dudosos se pueden volver a clasificar."),
    "Assistant.Do.Define.Done": ("Definition of {name} saved in “{template}”", "Definición de {name} guardada en «{template}»"),
    "Assistant.Words.Definition": ("WHAT GOES IN", "QUÉ ENTRA"),
    "Assistant.Words.Examples": ("EXAMPLES, ONE PER LINE", "EJEMPLOS, UNO POR LÍNEA"),
    "Assistant.Words.Exclude": ("WHAT DOES NOT", "QUÉ NO ENTRA"),
    "Assistant.Words.Now": ("What it says now", "Lo que dice ahora"),
    "Assistant.Words.Empty": ("Write what goes in: without it the category is not looked for.", "Escribe qué entra: sin eso la categoría no se busca."),
    # ---- the rows of a card (258): their names, and what each says
    "Assistant.Row.Called": ("It will be called", "Se llamará"),
    "Assistant.Row.Copies": ("Copied", "Se copia"),
    "Assistant.Row.Leaves": ("Not copied", "No se copia"),
    "Assistant.Row.Takes": ("Takes up", "Ocupa"),
    "Assistant.Row.Target": ("For", "Destino"),
    "Assistant.Row.Format": ("Format", "Formato"),
    "Assistant.Row.From": ("From", "De"),
    "Assistant.Row.To": ("To", "A"),
    "Assistant.Row.Moves": ("Moves", "Se mueve"),
    "Assistant.Row.There": ("There now", "Ahora hay ahí"),
    "Assistant.Row.Checked": ("I checked", "He mirado"),
    "Assistant.Button.JustChange": ("Only change the folder", "Solo cambiar de carpeta"),
    "Assistant.Do.ProjectCopy.Holds": (
        "{sources} with their files, the template and the settings, and {voices}",
        "{sources} con sus archivos, la plantilla y los ajustes, y {voices}"),
    "Assistant.Do.ProjectCopy.HoldsClips": (
        "{sources} with their files, the template and the settings, {voices}, and {clips}",
        "{sources} con sus archivos, la plantilla y los ajustes, {voices} y {clips}"),
    "Assistant.Do.ProjectCopy.NoClips": (
        "The clips and the exports",
        "Los clips y las exportaciones"),
    "Assistant.Do.ProjectCopy.NoExports": ("The exports", "Las exportaciones"),
    "Assistant.Do.ProjectCopy.Size": ("{size}; there are {free} free", "{size}; hay {free} libres"),
    "Assistant.Do.Profile.Folder": ("An audio folder", "Una carpeta de audio"),
    "Assistant.Do.Profile.Overlay": ("A file for CrossVoice Overlay, of one character", "Un archivo para CrossVoice Overlay, de un personaje"),
    "Assistant.Do.Profile.Lossy": ("{format} · {kbps} kbps · {khz} kHz", "{format} · {kbps} kbps · {khz} kHz"),
    "Assistant.Do.Profile.Lossless": ("{format} · lossless · {khz} kHz", "{format} · sin pérdidas · {khz} kHz"),
    "Assistant.Do.Library.Moves": ("{projects} · {size}", "{projects} · {size}"),
    "Assistant.Do.Library.Free": ("there are {free} free", "hay {free} libres"),
    "Assistant.Do.Library.CanWrite": ("the folder can be written to", "se puede escribir ahí"),
    "Assistant.Do.Library.NoClash": ("no project there has the same name as one of yours", "ningún proyecto de ahí se llama igual que uno tuyo"),
    # ---- duplicating a project
    "Assistant.Do.ProjectCopy.Title": ("Duplicate “{name}”", "Duplicar «{name}»"),
    "Assistant.Do.ProjectCopy.Same": ("The project you have now does not change.", "El proyecto de ahora no cambia."),
    "Assistant.Do.ProjectCopy.Done": ("“{name}” duplicated as “{copy}”", "«{name}» duplicado como «{copy}»"),
    # ---- export profiles
    "Assistant.Do.ProfileCreate.Title": ("Create the export profile “{name}”", "Crear el perfil de exportación «{name}»"),
    "Assistant.Do.ProfileCreate.Done": ("Export profile “{name}” created", "Perfil de exportación «{name}» creado"),
    "Assistant.Do.ProfileChange.Title": ("Change the export profile “{name}”", "Cambiar el perfil de exportación «{name}»"),
    "Assistant.Do.ProfileChange.Done": ("Export profile “{to}” changed", "Perfil de exportación «{to}» cambiado"),
    "Assistant.Do.ProfileDelete.Title": ("Delete the export profile “{name}”", "Eliminar el perfil de exportación «{name}»"),
    "Assistant.Do.ProfileDelete.Detail": ("What you already exported with it stays where it is.", "Lo que ya exportaste con él se queda donde está."),
    "Assistant.Do.ProfileDelete.Done": ("Export profile “{name}” deleted", "Perfil de exportación «{name}» eliminado"),
    # ---- the Library's folder
    "Assistant.Do.Library.Move": ("Move the Library", "Mover la Biblioteca"),
    "Assistant.Do.Library.Use": ("Use another folder for the Library", "Usar otra carpeta para la Biblioteca"),
    "Assistant.Do.Library.How": (
        "It is copied, checked, and only then taken out of the folder it is in now. To go back, it is moved again.",
        "Se copia, se comprueba y solo entonces se quita de la carpeta de ahora. Para volver, se mueve otra vez."),
    "Assistant.Do.Library.HowHere": (
        "The new folder is on the same disk, so the Library moves without being copied. To go back, it is moved again.",
        "La carpeta nueva está en el mismo disco, así que la Biblioteca se mueve sin copiarse. Para volver, se mueve otra vez."),
    "Assistant.Do.Library.Stay": (
        "The projects you have now stay where they are and are not seen until you go back to their folder.",
        "Los proyectos de ahora se quedan donde están y dejan de verse hasta que vuelvas a su carpeta."),
    "Assistant.Do.Library.Moved": ("The Library is now in {to}", "La Biblioteca está ahora en {to}"),
    "Assistant.Do.Library.Used": ("The Library is now the folder {to}", "La Biblioteca es ahora la carpeta {to}"),
    # ---- phrases of the Compositor's (257 A)
    "Assistant.Do.Compose.Title": ("Compose phrases of {name}", "Componer frases de {name}"),
    "Assistant.Do.Compose.Detail": (
        "The Compositor does it. Nothing reaches the Library until you choose the ones you want.",
        "Lo hace el Compositor. Nada llega a la Biblioteca hasta que elijas las que quieras."),
    "Assistant.Do.Compose.Done": ("Phrases of {name} composed", "Frases de {name} compuestas"),
    "Assistant.Do.Compose.None": (
        "No good phrase of {name} came out. Try asking for something else.",
        "No ha salido ninguna frase buena de {name}. Prueba a pedir otra cosa."),
    "Assistant.Do.Compose.NoMore": ("No other good phrase of {name} came out", "No ha salido ninguna otra frase buena de {name}"),
    "Assistant.Do.Phrases.Title.One": ("1 phrase of {name}, put together from its own words", "1 frase de {name}, montada con sus palabras"),
    "Assistant.Do.Phrases.Title.Other": ("{count} phrases of {name}, put together from its own words", "{count} frases de {name}, montadas con sus palabras"),
    "Assistant.Do.Phrases.Low": ("None reached the lowest mark; these are the best.", "Ninguna ha llegado a la nota mínima; estas son las mejores."),
    "Assistant.Do.Phrases.Listen": (
        "Listen to them and leave only the good ones ticked. The number is the mark the model gives them.",
        "Escúchalas y deja marcadas solo las que te sirvan. El número es la nota que les pone el modelo."),
    "Assistant.Do.Phrases.Where": (
        "They go to the Library as doubtful and with no category, as from the Compositor.",
        "Van a la Biblioteca como dudosas y sin categoría, igual que desde el Compositor."),
    "Assistant.Do.Phrases.Done.One": ("1 phrase of {name} sent to the Library", "1 frase de {name} enviada a la Biblioteca"),
    "Assistant.Do.Phrases.Done.Other": ("{count} phrases of {name} sent to the Library", "{count} frases de {name} enviadas a la Biblioteca"),
    "Assistant.Card.Phrases.More": ("More", "Más"),
    "Assistant.Card.Phrases.Pieces.One": ("1 piece", "1 trozo"),
    "Assistant.Card.Phrases.Pieces.Other": ("{count} pieces", "{count} trozos"),
    "Assistant.Progress.Starting": ("Starting…", "Empezando…"),
    "Assistant.Progress.Bytes": ("{done} of {total}", "{done} de {total}"),
    "Assistant.Progress.Composing": ("Round {round} of {rounds} · good ones: {good}", "Ronda {round} de {rounds} · buenas: {good}"),
    # ---- deleting rejected clips (252 C, 253 A)
    "Assistant.Do.ClipsDelete.Title.One": ("Delete 1 rejected clip", "Borrar 1 clip rechazado"),
    "Assistant.Do.ClipsDelete.Title.Other": ("Delete {count} rejected clips", "Borrar {count} clips rechazados"),
    "Assistant.Do.ClipsDelete.NotRejected.One": (
        "1 more is left out because it is not rejected: it has to be rejected first.", "Queda fuera 1 más que no está rechazado: antes hay que rechazarlo."),
    "Assistant.Do.ClipsDelete.NotRejected.Other": (
        "{count} more are left out because they are not rejected: they have to be rejected first.", "Quedan fuera {count} más que no están rechazados: antes hay que rechazarlos."),
    "Assistant.Do.ClipsDelete.RejectFirst": (
        "Only what is already rejected is deleted. Reject them here and then ask me to delete them.",
        "Solo se borra lo que ya está rechazado. Recházalos aquí y después pídeme que los borre."),
    "Assistant.Do.ClipsDelete.Exported.One": (
        "1 is already exported: its file stays in the export folder until the next time you export.",
        "1 ya está exportado: su archivo se queda en la carpeta de exportación hasta la próxima vez que exportes."),
    "Assistant.Do.ClipsDelete.Exported.Other": (
        "{count} are already exported: their files stay in the export folder until the next time you export.",
        "{count} ya están exportados: sus archivos se quedan en la carpeta de exportación hasta la próxima vez que exportes."),
    "Assistant.Do.ClipsDelete.Recycled": ("Their audio ({size}) goes to the Recycle Bin.", "Su audio ({size}) va a la Papelera de reciclaje."),
    "Assistant.Do.ClipsDelete.Recycled.Linux": ("Their audio ({size}) goes to the Trash.", "Su audio ({size}) va a la Papelera."),
    "Assistant.Do.ClipsDelete.Forever": (
        "Their audio ({size}) does not fit in the Recycle Bin: it is deleted for good.", "Su audio ({size}) no cabe en la Papelera de reciclaje: se borra para siempre."),
    "Assistant.Do.ClipsDelete.Forever.Linux": ("Their audio ({size}) cannot go to the Trash: it is deleted for good.", "Su audio ({size}) no puede ir a la Papelera: se borra para siempre."),
    "Assistant.Do.ClipsDelete.NotBack": ("The extraction does not bring back what is deleted.", "La extracción no vuelve a sacar lo que se borra."),
    "Assistant.Do.ClipsDelete.Done.One": ("1 clip deleted", "1 clip borrado"),
    "Assistant.Do.ClipsDelete.Done.Other": ("{count} clips deleted", "{count} clips borrados"),
    "Clips.Delete.Bar": (
        "The rejected ones are not exported and the extraction does not bring them back. They take up {size}.",
        "Los rechazados no se exportan y la extracción no los trae otra vez. Ocupan {size}."),
    "Clips.Delete.All.One": ("Delete the rejected one", "Borrar el rechazado"),
    "Clips.Delete.All.Other": ("Delete the {count} rejected ones", "Borrar los {count} rechazados"),
    "Clips.Edit.Delete": ("Delete", "Borrar"),
    "Clips.Edit.Delete.Tip": (
        "Delete this rejected clip",
        "Borrar este clip rechazado"),
    "Clips.Delete.Question.One": ("Delete 1 clip?", "¿Borrar 1 clip?"),
    "Clips.Delete.Question.Other": ("Delete {count} clips?", "¿Borrar {count} clips?"),
    "Clips.Delete.Recycled": (
        "The audio goes to the Recycle Bin and the extraction does not bring it back.", "Su audio va a la Papelera de reciclaje y la extracción no lo vuelve a sacar."),
    "Clips.Delete.Recycled.Linux": ("The audio goes to the Trash and the extraction does not bring it back.", "Su audio va a la Papelera y la extracción no lo vuelve a sacar."),
    "Clips.Delete.Forever": (
        "The audio ({size}) does not fit in the Recycle Bin: it is deleted for good, and the extraction does not bring it back.",
        "Su audio ({size}) no cabe en la Papelera de reciclaje: se borra para siempre, y la extracción no lo vuelve a sacar."),
    "Clips.Delete.Forever.Linux": (
        "The audio ({size}) cannot go to the Trash: it is deleted for good, and the extraction does not bring it back.",
        "Su audio ({size}) no puede ir a la Papelera: se borra para siempre, y la extracción no lo vuelve a sacar."),
    "Clips.Delete.NoUndo.One": (
        "Clipper cannot undo it; if in doubt, leave it in “Rejected”: it can be recovered from there.", "En Clipper no se puede deshacer; si dudas, déjalo en «Rechazados»: ahí se recupera."),
    "Clips.Delete.NoUndo.Other": (
        "Clipper cannot undo it; if in doubt, leave them in “Rejected”: they can be recovered from there.",
        "En Clipper no se puede deshacer; si dudas, déjalos en «Rechazados»: ahí se recuperan."),
    "Clips.Delete.Checking": ("Checking what would be deleted…", "Mirando qué se borraría…"),
    "Clips.Notice.Deleted.One": ("Clip deleted.", "Clip borrado."),
    "Clips.Notice.Deleted.Other": ("{count} clips deleted.", "{count} clips borrados."),
    "Error.clip.delete_blocked.Title": ("The clips could not be deleted", "No se pudieron borrar los clips"),
    "Error.clip.delete_blocked.Help": (
        "One of their audio files cannot be moved; it may be open in another program. Close it and try again. Nothing was deleted.",
        "Uno de sus archivos de audio no se deja mover; puede que esté abierto en otro programa. Ciérralo y vuelve a intentarlo. No se ha borrado nada."),
    "Event.clip.deleted": ("Rejected clips deleted: {count}", "Clips rechazados borrados: {count}"),
    # ---- a card that takes files out, for the ones left marked (M9.6)
    "Assistant.Do.FilesRemove.Stays": ("“{name}”, its other copy, stays · {clips}, {published}", "Se queda «{name}», su otra copia · {clips}, {published}"),
    "Assistant.Do.FilesRemove.ComposedAtMost": (
        "Composed lines with pieces of theirs, also lost: {count} at most.", "También se pierden las frases compuestas con piezas suyas: {count} como mucho."),
    # ---- the voice samples lost with a file (M9.6)
    "Assistant.Do.FilesRemove.Samples.One": (
        "1 voice sample goes with it: its character will be recognized with the ones it has left.", "Se pierde 1 muestra de voz: su personaje se reconocerá con las que le queden."),
    "Assistant.Do.FilesRemove.Samples.Other": (
        "{count} voice samples go with them: their characters will be recognized with the ones they have left.",
        "Se pierden {count} muestras de voz: sus personajes se reconocerán con las que les queden."),
    "Sources.Remove.Samples.One": (
        "1 voice sample is lost too: its character will be recognized with the ones it has left.", "También se pierde 1 muestra de voz: su personaje se reconocerá con las que le queden."),
    "Sources.Remove.Samples.Other": (
        "{count} voice samples are lost too: their characters will be recognized with the ones they have left.",
        "También se pierden {count} muestras de voz: sus personajes se reconocerán con las que les queden."),
    # ---- why not
    "Assistant.Refuse.Already.Library": ("The Library is already in that folder.", "La Biblioteca ya está en esa carpeta."),
    "Assistant.Refuse.Already.Profile": ("The profile “{name}” is already like that.", "El perfil «{name}» ya es así."),
    "Assistant.Refuse.Composing": ("The Compositor is already working. Wait for it to end, or stop it.", "El Compositor ya está trabajando. Espera a que termine o páralo."),
    "Assistant.Refuse.NoProject": (
        "Open the project first: the phrases are composed with the voices of the one that is open.", "Abre antes el proyecto: las frases se componen con las voces del que está abierto."),
    "Assistant.Refuse.NoWords": (
        "There are no words of {name} yet to put phrases together with. The Compositor uses the ones Clipper recognizes as theirs, so first give it samples of their voice in Voices.",
        "Todavía no hay palabras de {name} con las que montar frases. El Compositor usa las que Clipper reconoce como suyas, así que antes dale muestras de su voz en Voces."),
    "Assistant.Refuse.NotWritten": (
        "The model did not manage to write the definition of {name}. Ask me again, or write it yourself in Categories.",
        "El modelo no ha conseguido escribir la definición de {name}. Pídemelo otra vez o escríbela tú en Categorías."),
    "Assistant.Refuse.TooManyClips.Whose": (
        "They are {count} clips, and a card holds {max}. They are from {names}. Tell me which character, a category or some words.",
        "Son {count} clips y en una tarjeta caben {max}. Son de {names}. Dime qué personaje, una categoría o unas palabras."),
    "Assistant.Refuse.Which.Folder": ("Write the folder's whole path.", "Escribe la ruta completa de la carpeta."),
    # ---- one limit for the looks (D300; 254 A, 255 A)
    "Models.WebRequests.Title": ("The assistant's lookups", "Consultas del asistente"),
    "Models.WebRequests.Text": (
        "How many times the assistant looks, at most, before it asks you whether to go on. It holds for your projects and for the internet, each with its own count.",
        "Cuántas veces mira el asistente, como mucho, antes de preguntarte si sigue. Vale para tus proyectos y para internet, cada uno con su cuenta."),
    "Assistant.Looks.Count.NoLimit.One": ("1 lookup", "1 consulta"),
    "Assistant.Looks.Count.NoLimit.Other": ("{count} lookups", "{count} consultas"),
    "Assistant.Looks.More.Ask": ("I have looked {count} times without finishing. Shall I go on?", "He mirado {count} veces sin terminar. ¿Sigo?"),
    "Assistant.Looks.More.Text": (
        "I can answer with what I have seen so far, or look {more} times more. The limit is changed in Models.",
        "Puedo responder con lo que he visto hasta ahora o mirar {more} veces más. El límite se cambia en Modelos."),
    "Assistant.Looks.More.Text.NoLimit": (
        "I can answer with what I have seen so far, or go on with no limit: “Stop” ends it.", "Puedo responder con lo que he visto hasta ahora o seguir sin límite: «Parar» lo termina."),
    "Assistant.Looks.Button.Enough": ("Answer with what you saw", "Responde con lo visto"),
    "Assistant.Web.More.Ask": ("I have looked {count} times without finishing. Shall I go on?", "He mirado {count} veces sin terminar. ¿Sigo?"),
    "Assistant.Web.More.Text": (
        "With what I read so far I can write the draft. If I go on, I will look {more} times more at most; the limit is changed in Models.",
        "Con lo leído hasta ahora puedo escribir el borrador. Si sigo, miraré como mucho {more} veces más; el límite se cambia en Modelos."),
    "Assistant.Web.More.Text.Facts": (
        "I can answer with what I have read so far, or look {more} times more. The limit is changed in Models.",
        "Puedo responder con lo leído hasta ahora o mirar {more} veces más. El límite se cambia en Modelos."),
    "Assistant.Web.More.Text.Facts.NoLimit": (
        "I can answer with what I have read so far, or go on with no limit: “Stop” ends it.", "Puedo responder con lo leído hasta ahora o seguir sin límite: «Parar» lo termina."),
    "Assistant.Web.Button.Enough.Facts": ("Answer with what you read", "Responde con lo leído"),
    # ---- Clipper itself (M9.1; 259 A)
    "Assistant.Looks.Title.Clipper": ("Looking inside Clipper", "Mirando Clipper por dentro"),
    "Assistant.Looks.Kind.clipper": ("Clipper", "Clipper"),
    "Assistant.Looks.Kind.code": ("Code", "Código"),
    "Assistant.Looks.Kind.file": ("File", "Archivo"),
    "Assistant.Looks.Clipper.Text": ("version, engines, models and graphics card", "versión, motores, modelos y tarjeta gráfica"),
    "Assistant.Looks.Lines.One": ("1 line", "1 línea"),
    "Assistant.Looks.Lines.Other": ("{count} lines", "{count} líneas"),
    "Assistant.Code.From": ("From the code of Clipper {version}, the one you have installed", "Del código de Clipper {version}, el que tienes instalado"),
    "Assistant.Code.Open": ("Open on GitHub, lines {from}–{to}", "Abrir en GitHub, líneas {from}–{to}"),
    # ---- the series and Clipper's page on GitHub (M9.2)
    "Assistant.Web.Facts.Off": (
        "The internet is switched off, so nothing leaves your PC, and I will not answer that from memory. You can change the internet's permission in the menu below.",
        "Internet está desactivado, así que no sale nada de tu equipo, y eso no lo contesto de memoria. Puedes cambiar el permiso de Internet en el menú de abajo."),
    "Assistant.Web.Facts.Search.Ask": ("I can look it up in the wikis Clipper may read, Wikipedia among them.", "Puedo buscarlo en las wikis que Clipper puede leer, Wikipedia entre ellas."),
    "Assistant.Web.Facts.Ask.Project": (
        "The search is not told your project's name. If it is the one, just answer “{project}”.",
        "La búsqueda no sabe cómo se llama tu proyecto. Si es esa, contesta «{project}» y ya está."),
    "Assistant.Web.Facts.Search.Auto": (
        "I'll look it up in the wikis. Only the searches' words and the pages' names go out; nothing of your projects, except what you write yourself.",
        "Lo busco en las wikis. Solo salen las palabras de las búsquedas y los nombres de las páginas; nada de tus proyectos, salvo lo que escribas tú."),
    "Assistant.Web.Facts.Unread": (
        "I read some pages, but the model did not manage to write the answer. You can ask again.", "He leído páginas, pero el modelo no ha conseguido escribir la respuesta. Puedes preguntarlo otra vez."),
    "Assistant.Web.Facts.Other": (
        "I can't help with that. I look things up on the internet only about the series, films, games and channels you work with, and about Clipper.",
        "Con eso no puedo ayudarte. En internet solo busco cosas de las series, películas, juegos y canales con los que trabajas, y de Clipper."),
    "Assistant.Web.Facts.Missing": ("I did not find this in the pages I read: {what}.", "No lo he encontrado en las páginas que he leído: {what}."),
    "Assistant.Web.Facts.Nothing": ("I found no page that says it, and I will not answer that from memory.", "No he encontrado ninguna página que lo diga, y eso no lo contesto de memoria."),
    "Assistant.Web.Facts.Dropped.One": ("I left out 1 thing that I could not check on its page.", "He dejado fuera 1 cosa que no he podido comprobar en su página."),
    "Assistant.Web.Facts.Dropped.Other": ("I left out {count} things that I could not check on their pages.", "He dejado fuera {count} cosas que no he podido comprobar en sus páginas."),
    "Assistant.Web.Facts.SameActor": (
        "In your project {first} and {last} are different characters. With the same voice, Clipper will doubt more between them: give each of them more samples and review their doubtful clips.",
        "En tu proyecto, {first} y {last} son personajes distintos. Con la misma voz, Clipper dudará más entre ellos: dales más muestras a cada uno y repasa sus dudosos."),
    "Assistant.Web.Facts.Skipped": ("Nothing went out. I will not answer that from memory.", "No ha salido nada. Eso no lo contesto de memoria."),
    "Assistant.Web.Auto.Rules.Facts": (
        "It reads each page whole, and each fact it gives you will carry its own. Clipper checks each request: only sites whose rules let a program read them.",
        "Lee cada página entera, y cada dato que te dé llevará la suya. Clipper comprueba cada petición: solo sitios cuyas normas dejan leer a un programa."),
    "Assistant.Web.Row.Write.Text.Facts": ("the answer, from what it read", "la respuesta con lo que ha leído"),
    "Assistant.Web.Widen.Ask.Facts": ("It is not on the wikis I can read. Shall I look on other pages?", "No está en las wikis que puedo leer. ¿Miro en otras páginas?"),
    "Assistant.Web.Widen.Out.Facts": (
        "Only the address of each page it reads would leave your PC, with Clipper's name. Nothing of your projects, except what you write yourself.",
        "Saldría solo la dirección de cada página que lea, con el nombre de Clipper. Nada de tus proyectos, salvo lo que escribas tú."),
    "Assistant.Web.Button.Keep.Facts": ("No, leave it", "No, déjalo"),
    "Assistant.Web.Source.github": ("GitHub", "GitHub"),
    "Assistant.Web.GitHub.Title": ("Looking at Clipper's page on GitHub", "Mirando la página de Clipper en GitHub"),
    "Assistant.Web.GitHub.Done": ("Looked at Clipper's page on GitHub", "Consulta de la página de Clipper en GitHub"),
    "Assistant.Web.GitHub.Ask": ("Shall I look at Clipper's page on GitHub?", "¿Lo miro en la página de Clipper en GitHub?"),
    "Assistant.Web.GitHub.Out": (
        "Only the request for its releases and its published problems would leave your PC, with Clipper's name. None of your words.",
        "Solo saldría la petición de sus versiones y de los problemas publicados, con el nombre de Clipper. Ninguna palabra tuya."),
    "Assistant.Web.GitHub.Rules": (
        "It only reads Clipper's releases and the problems people have published there. None of your words goes out.",
        "Solo lee las versiones de Clipper y los problemas que la gente ha publicado allí. No sale ninguna palabra tuya."),
    "Assistant.Web.GitHub.Button": ("Look", "Mirarlo"),
    "Assistant.Web.GitHub.Button.Skip": ("Don't look", "No mirarlo"),
    "Assistant.Web.GitHub.Search.Ask": ("I can look at Clipper's page on GitHub.", "Puedo mirarlo en la página de Clipper en GitHub."),
    "Assistant.Web.GitHub.Search.Auto": (
        "I'll look at Clipper's page on GitHub. Only the request for its releases and its published problems goes out, none of your words.",
        "Lo miro en la página de Clipper en GitHub. Solo sale la petición de sus versiones y de los problemas publicados, ninguna palabra tuya."),
    "Assistant.Web.GitHub.Refused": (
        "GitHub does not answer now: it only takes a few requests an hour from each connection.", "GitHub no responde ahora: solo admite unas pocas peticiones por hora de cada conexión."),
    "Assistant.Web.GitHub.Missing": ("It is not on Clipper's page on GitHub.", "No está en la página de Clipper en GitHub."),
    "Assistant.Web.GitHub.NotThere": ("I did not find this on Clipper's page on GitHub: {what}.", "No lo he encontrado en la página de Clipper en GitHub: {what}."),
    "Assistant.Web.GitHub.Nothing": ("Clipper's page on GitHub does not say it.", "En la página de Clipper en GitHub no lo pone."),
    "Assistant.Do.Phrases.ListenOne": (
        "Listen to it before you send it. The number is the mark the model gives it.",
        "Escúchala antes de enviarla. El número es la nota que le pone el modelo."),
    "Assistant.Do.Phrases.LowOne": (
        "It did not reach the lowest mark, but it is the best one that came out.",
        "No ha llegado a la nota mínima, pero es la mejor que ha salido."),
    "Assistant.Do.Phrases.WhereOne": (
        "It goes to the Library as doubtful and with no category, as from the Compositor.",
        "Va a la Biblioteca como dudosa y sin categoría, igual que desde el Compositor."),
    "Assistant.Web.Facts.Unsent": (
        "I did not search for these names of your project, because you have not written them: {names}. Write them if you want me to look them up too.",
        "No he buscado estos nombres de tu proyecto, porque no los has escrito tú: {names}. Escríbelos si quieres que los busque también."),
    "Assistant.Say.NotSearched": (
        "I did not search the internet in this answer. Ask me for that in a message of its own and I will.",
        "En esta respuesta no he buscado en internet. Pídemelo en un mensaje aparte y lo busco."),
    "Assistant.Progress.Stopped": (
        "You stopped it: nothing of it is left.",
        "Lo has parado: no queda nada de ello."),
    "Clips.Reextract.WipeDeleted": (
        "The clips you had deleted before can come out again.",
        "Los clips que hubieras borrado antes pueden volver a salir."),
}

DROPPED = ("Assistant.Web.Auto.Count", "Assistant.Web.Auto.Count.NoLimit", "Assistant.Do.ProjectCopy.Name", "Assistant.Do.ProjectCopy.SizeOnly", "Assistant.Do.Library.Way",
           "Assistant.Do.Library.Checked", "Assistant.Do.Library.CheckedNoRoom", "Assistant.Do.ProfileChange.Name", "Assistant.Do.Library.There")


def add(file_name, index):
    path = catalog.CATALOGS / file_name
    # Bytes, not read_text: universal newlines would change the catalogs' own line ends.
    raw = path.read_bytes()
    text = raw.decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key, values in TEXT.items():
        value = escape(values[index])
        match = re.search(r'<data name="' + re.escape(key) + r'" xml:space="preserve"><value>(.*?)</value></data>', text, flags=re.S)
        if match is None:
            lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
        elif match.group(1) != value:
            text = text[:match.start(1)] + value + text[match.end(1):]
            changed += 1
    if lines:
        position = text.rindex("</root>")
        text = text[:position] + newline.join(lines) + newline + text[position:]
    path.write_bytes((b"\xef\xbb\xbf" if raw.startswith(b"\xef\xbb\xbf") else b"") + text.encode("utf-8"))
    return len(lines) + changed


def drop():
    gone = 0
    for path in sorted(catalog.CATALOGS.glob("Strings*.resx")):
        text = path.read_bytes().decode("utf-8")
        for key in DROPPED:
            text, n = re.subn(r'  <data name="' + re.escape(key) + r'" xml:space="preserve"><value>.*?</value></data>\r?\n', "", text, flags=re.S)
            gone += n
        path.write_bytes(text.encode("utf-8"))
    state = catalog.load_state()
    records = sum(1 for entries in state.values() for key in DROPPED if entries.pop(key, None) is not None)
    if records:
        catalog.save_state(state)
    return gone, records


if __name__ == "__main__":
    print("Strings.resx changed:", add("Strings.resx", 0))
    print("Strings.es.resx changed:", add("Strings.es.resx", 1))
    print("dropped, entries and records:", drop())
