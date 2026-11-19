"""Adds slice S3's interface text to the Desktop's catalogs (D10).

Run once from the repository root: python -I tools/localization/s3_strings.py
Keys already present are left as they are, so running it again changes nothing. The file is
UTF-8 on purpose: localized text never goes through a shell's code page.
"""

from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- errors (typed codes)
    "Error.source.not_found.Title": ("The source no longer exists", "La fuente ya no existe"),
    "Error.source.not_found.Help": ("It may have been removed a moment ago. The list has been updated.", "Puede que se haya quitado hace un momento. La lista se ha actualizado."),
    "Error.source.path_invalid.Title": ("The file or folder can't be found", "No se encuentra el archivo o la carpeta"),
    "Error.source.path_invalid.Help": ("Check that it's still there and that its drive is connected.", "Comprueba que sigue en su sitio y que su unidad está conectada."),
    "Error.source.file_unsupported.Title": ("«{name}» is not a video or audio file", "«{name}» no es un vídeo ni un audio"),
    "Error.source.file_unsupported.Help": ("Clipper takes video and audio files, such as MP4, MKV, MP3, WAV or FLAC.", "Clipper acepta archivos de vídeo y de audio, como MP4, MKV, MP3, WAV o FLAC."),
    "Error.source.folder_empty.Title": ("«{name}» has no videos or audio", "«{name}» no tiene vídeos ni audios"),
    "Error.source.folder_empty.Help": ("Choose a folder with video or audio files; its subfolders are searched too.", "Elige una carpeta con archivos de vídeo o de audio; también se buscan en sus subcarpetas."),
    "Error.source.no_audio.Title": ("No audio", "Sin audio"),
    "Error.source.no_audio.Help": ("This file has no audio track or is damaged. The other sources go on.", "Este archivo no tiene pista de audio o está dañado. Las demás fuentes siguen."),
    "Error.source.duplicate.Title": ("Already in the project", "Ya está en el proyecto"),
    "Error.source.duplicate.Help": ("«{name}» is already there as «{source}».", "«{name}» ya está como «{source}»."),
    "Error.source.copy_failed.Title": ("The audio could not be copied", "No se pudo copiar el audio"),
    "Error.source.copy_failed.Help": ("The file may be damaged or in use. Try «Retry»; the details are in the diagnostics.", "El archivo puede estar dañado o en uso. Prueba «Reintentar»; el detalle está en el diagnóstico."),
    "Error.source.disk_full.Title": ("No space on {drive} to copy the audio", "No hay espacio en {drive} para copiar el audio"),
    "Error.source.disk_full.Help": ("Free some space or change the library folder in Settings; the copy goes on by itself once there is room.", "Libera espacio o cambia la carpeta de la biblioteca en Ajustes; la copia sigue sola cuando haya sitio."),
    "Error.source.origin_unavailable.Title": ("The original can't be found", "No se encuentra el original"),
    "Error.source.origin_unavailable.Help": ("The file was moved or its drive is not connected. Connect it again and choose «Retry».", "El archivo se movió o su unidad no está conectada. Vuelve a conectarla y elige «Reintentar»."),
    "Error.source.tools_missing.Title": ("The audio tools are missing", "Faltan las herramientas de audio"),
    "Error.source.tools_missing.Help": ("FFmpeg, Deno and yt-dlp download with the models. Follow their download in «Models».", "FFmpeg, Deno y yt-dlp se descargan con los modelos. Sigue su descarga en «Modelos»."),
    "Error.source.range_invalid.Title": ("That range doesn't work", "Ese tramo no vale"),
    "Error.source.range_invalid.Help": ("A range lasts at least 2 seconds and stays inside the file.", "Un tramo dura al menos 2 segundos y queda dentro del archivo."),
    "Error.source.range_not_allowed.Title": ("A folder has no range", "Una carpeta no tiene tramo"),
    "Error.source.range_not_allowed.Help": ("A range is chosen on a file or a link.", "El tramo se elige en un archivo o en un enlace."),
    "Error.source.language_unsupported.Title": ("That language is not available", "Ese idioma no está disponible"),
    "Error.source.language_unsupported.Help": ("Choose one from the list.", "Elige uno de la lista."),
    "Error.source.language_failed.Title": ("The language could not be detected", "No se pudo detectar el idioma"),
    "Error.source.language_failed.Help": ("Choose the language yourself or try «Retry»; the details are in the diagnostics.", "Elige el idioma a mano o prueba «Reintentar»; el detalle está en el diagnóstico."),
    "Error.link.invalid.Title": ("That is not a link", "Eso no es un enlace"),
    "Error.link.invalid.Help": ("Paste the address of a YouTube or Twitch video, for example https://www.youtube.com/watch?v=…", "Pega la dirección de un vídeo de YouTube o Twitch, por ejemplo https://www.youtube.com/watch?v=…"),
    "Error.link.unsupported_site.Title": ("Only YouTube and Twitch links are accepted", "Solo se aceptan enlaces de YouTube o Twitch"),
    "Error.link.unsupported_site.Help": ("Clipper downloads single videos from YouTube and Twitch.", "Clipper descarga vídeos sueltos de YouTube y de Twitch."),
    "Error.link.playlist.Title": ("It's a playlist", "Es una lista de reproducción"),
    "Error.link.playlist.Help": ("Add its videos one by one.", "Añade los vídeos uno a uno."),
    "Error.link.live.Title": ("It's a live stream", "Es un directo"),
    "Error.link.live.Help": ("Add it once it has ended and been saved.", "Añádelo cuando termine y quede grabado."),
    "Error.link.protected.Title": ("This video is protected", "Este vídeo está protegido"),
    "Error.link.protected.Help": ("Videos with copy protection can't be downloaded.", "Los vídeos con protección anticopia no se pueden descargar."),
    "Error.link.unavailable.Title": ("This video is not available", "Este vídeo no está disponible"),
    "Error.link.unavailable.Help": ("It's private, asks to sign in or has been deleted. Clipper never uses your account or your browser's cookies.", "Es privado, pide iniciar sesión o se ha borrado. Clipper nunca usa tu cuenta ni las cookies del navegador."),
    "Error.link.check_failed.Title": ("The link could not be read", "No se pudo leer el enlace"),
    "Error.link.check_failed.Help": ("Check the connection and try again; the details are in the diagnostics.", "Comprueba la conexión y vuelve a intentarlo; el detalle está en el diagnóstico."),
    "Error.link.download_failed.Title": ("The audio could not be downloaded", "No se pudo descargar el audio"),
    "Error.link.download_failed.Help": ("Clipper looked for a newer downloader. Try «Retry» later; the details are in the diagnostics.", "Clipper ha buscado una versión nueva del descargador. Prueba «Reintentar» más tarde; el detalle está en el diagnóstico."),

    # ---------------------------------------------------------------- diagnostics events
    "Event.source.added": ("Source added ({kind})", "Fuente añadida ({kind})"),
    "Event.source.removed": ("Source removed: {name}", "Fuente quitada: {name}"),
    "Event.source.item_ready": ("File ready: {name}", "Archivo listo: {name}"),
    "Event.source.item_watched": ("New file in the watched folder «{source}»: {name}", "Archivo nuevo en la carpeta vigilada «{source}»: {name}"),
    "Event.source.duplicate_skipped": ("«{name}» not added: its audio is already in «{source}»", "«{name}» no se añade: su audio ya está en «{source}»"),
    "Event.source.language_detected": ("Language detected in {name}: {language}", "Idioma detectado en {name}: {language}"),
    "Event.source.language_chosen": ("Language chosen by hand in «{source}»: {language}", "Idioma elegido a mano en «{source}»: {language}"),
    "Event.source.origin_lost": ("A watched folder is not available", "Una carpeta vigilada no está disponible"),
    "Event.source.origin_back": ("A watched folder is available again", "Una carpeta vigilada vuelve a estar disponible"),
    "Event.link.tool_updated": ("yt-dlp updated to a signed release", "yt-dlp se ha actualizado a una versión firmada"),
    "Event.link.tool_update_failed": ("yt-dlp could not be updated; the installed one stays", "No se pudo actualizar yt-dlp; sigue el instalado"),

    # ---------------------------------------------------------------- the Sources tab (41 B)
    "Sources.Duration.Hours": ("{hours} h {minutes} min", "{hours} h {minutes} min"),
    "Sources.Duration.Minutes": ("{minutes} min", "{minutes} min"),
    "Sources.Duration.HoursSeconds": ("{hours} h {minutes} min {seconds} s", "{hours} h {minutes} min {seconds} s"),
    "Sources.Duration.MinutesSeconds": ("{minutes} min {seconds} s", "{minutes} min {seconds} s"),
    "Sources.Kind.File": ("Video or audio file", "Archivo de vídeo o audio"),
    "Sources.Kind.Folder": ("Folder", "Carpeta"),
    "Sources.Kind.Link": ("Link", "Enlace"),
    "Sources.Kind.YouTube": ("YouTube link", "Enlace de YouTube"),
    "Sources.Kind.Twitch": ("Twitch link", "Enlace de Twitch"),
    "Sources.Kind.Episode": ("Episode", "Episodio"),
    "Sources.State.Waiting": ("Waiting", "En espera"),
    "Sources.State.WaitingTools": ("Waiting for the audio tools", "Esperando las herramientas"),
    "Sources.State.Downloading": ("Downloading the audio", "Descargando el audio"),
    "Sources.State.Copying": ("Copying the audio", "Copiando audio"),
    "Sources.State.Detecting": ("Detecting the language…", "Detectando idioma…"),
    "Sources.State.WaitingModels": ("The language waits for the models", "El idioma espera a los modelos"),
    "Sources.State.Ready": ("✓ Ready to prepare", "✓ Lista para preparar"),
    "Sources.State.Failed": ("Failed", "Falló"),
    "Sources.Folder.Ready": ("{ready} of {total} ready", "{ready} de {total} listos"),
    "Sources.Header.Count.One": ("{count} source", "{count} fuente"),
    "Sources.Header.Count.Other": ("{count} sources", "{count} fuentes"),
    "Sources.Header.Meta": ("{duration} · {size} of audio in the project", "{duration} · {size} de audio en el proyecto"),
    "Sources.Header.Drop": ("Drop files or folders here, or paste a link", "Arrastra aquí archivos o carpetas, o pega un enlace"),
    "Sources.Column.Source": ("Source", "Fuente"),
    "Sources.Column.Type": ("Type", "Tipo"),
    "Sources.Column.Duration": ("Length", "Duración"),
    "Sources.Column.Language": ("Language", "Idioma"),
    "Sources.Column.State": ("State", "Estado"),
    "Sources.Watched": ("watched", "vigilada"),
    "Sources.Watched.Tooltip": ("While Clipper is open, new files in this folder are added on their own.", "Mientras Clipper está abierto, los archivos nuevos de esta carpeta se añaden solos."),
    "Sources.Unavailable": ("not available", "no disponible"),
    "Sources.Unavailable.Tooltip": ("The folder can't be found. What was copied stays ready, and Clipper watches it again when it comes back.", "No se encuentra la carpeta. Lo copiado sigue listo y Clipper vuelve a vigilarla cuando aparezca."),
    "Sources.Unknown": ("—", "—"),
    "Sources.Mixed": ("several languages", "varios idiomas"),
    "Sources.Doubtful.Tooltip": ("The detected language is not certain: check it in the preview.", "El idioma detectado no es seguro: compruébalo en la vista previa."),
    "Sources.New": ("new", "nuevo"),
    "Sources.Menu.More": ("More actions", "Más acciones"),
    "Sources.Menu.Preview": ("Preview and range", "Vista previa y tramo"),
    "Sources.Menu.Retry": ("Retry", "Reintentar"),
    "Sources.Menu.OpenOrigin": ("Open the original folder", "Abrir la carpeta original"),
    "Sources.Menu.Remove": ("Remove source", "Quitar fuente"),
    "Sources.Duplicate": ("«{name}» was not added: its audio is the same as {item}, in «{source}».", "«{name}» no se ha añadido: su audio es el mismo que {item}, de «{source}»."),
    "Sources.Skipped.One": ("{count} file is not video or audio and was not added: {name}.", "{count} archivo no es vídeo ni audio y no se ha añadido: {name}."),
    "Sources.Skipped.Other": ("{count} files are not video or audio and were not added, such as {name}.", "{count} archivos no son vídeo ni audio y no se han añadido, como {name}."),
    "Sources.Tools.Title": ("The audio tools are downloading with the models", "Las herramientas de audio se descargan con los modelos"),
    "Sources.Tools.Text": ("Your sources are kept and start copying as soon as FFmpeg, Deno and yt-dlp are installed.", "Tus fuentes se guardan y empiezan a copiarse en cuanto estén FFmpeg, Deno y yt-dlp."),
    "Sources.Tools.Show": ("See Models", "Ver Modelos"),

    # ---------------------------------------------------------------- empty project (42 C)
    "Sources.Empty.Title": ("Add the first source", "Añade la primera fuente"),
    "Sources.Empty.Text": ("A video or audio file, a folder, or a YouTube or Twitch link. Clipper copies only the audio into the project and detects its language.", "Un archivo de vídeo o audio, una carpeta o un enlace de YouTube o Twitch. Clipper copia solo el audio al proyecto y detecta el idioma."),
    "Sources.Empty.Drop": ("Drop files or a folder here", "Arrastra aquí archivos o una carpeta"),
    "Sources.Empty.Refused": ("Playlists, live streams and protected videos can't be added.", "Las listas de reproducción, los directos y los vídeos protegidos no se pueden añadir."),

    # ---------------------------------------------------------------- add a source (42 A)
    "Sources.Add.Button": ("Add source", "Añadir fuente"),
    "Sources.Add.Title": ("Add source", "Añadir fuente"),
    "Sources.Add.Files": ("Choose files…", "Elegir archivos…"),
    "Sources.Add.Folder": ("Choose folder…", "Elegir carpeta…"),
    "Sources.Add.PasteLink": ("Paste a link", "Pegar un enlace"),
    "Sources.Add.PickFiles": ("Choose video or audio files", "Elige archivos de vídeo o audio"),
    "Sources.Add.PickFolder": ("Choose a folder with videos or audio", "Elige una carpeta con vídeos o audios"),
    "Sources.Add.Filter": ("Video and audio", "Vídeo y audio"),
    "Sources.Add.FilterAll": ("All files", "Todos los archivos"),
    "Sources.Add.FilesTitle": ("Files", "Archivos"),
    "Sources.Add.FilesText": ("Video or audio. Each file is a source.", "Vídeo o audio. Cada archivo es una fuente."),
    "Sources.Add.FolderTitle": ("Folder", "Carpeta"),
    "Sources.Add.FolderText": ("Its videos and audio, also the ones that appear later.", "Sus vídeos y audios, también los que aparezcan después."),
    "Sources.Add.LinkTitle": ("Link", "Enlace"),
    "Sources.Add.LinkText": ("One YouTube or Twitch video.", "Un vídeo de YouTube o Twitch."),
    "Sources.Add.LinkLabel": ("Link", "Enlace"),
    "Sources.Add.LinkHint": ("https://www.youtube.com/watch?v=…", "https://www.youtube.com/watch?v=…"),
    "Sources.Add.Checking": ("Checking the link…", "Comprobando el enlace…"),
    "Sources.Add.CardMeta": ("{site} · {uploader}", "{site} · {uploader}"),
    "Sources.Add.CardAudio": ("Only the audio is downloaded, about {size}.", "Se descargará solo el audio, unos {size}."),
    "Sources.Add.CardAudioUnknown": ("Only the audio is downloaded.", "Se descargará solo el audio."),
    "Sources.Add.DropHint": ("You can also drop files or folders on the page.", "También puedes arrastrar archivos o carpetas a la página."),
    "Sources.Add.Confirm": ("Add source", "Añadir fuente"),

    # ---------------------------------------------------------------- remove a source (41 sheet, case 8)
    "Sources.Remove.Caption": ("Remove source", "Quitar fuente"),
    "Sources.Remove.Question": ("Remove «{name}»?", "¿Quitar «{name}»?"),
    "Sources.Remove.Text": ("Its audio copy ({size}) goes to the Recycle Bin. Your original files are not touched.", "Su copia del audio ({size}) va a la Papelera de reciclaje. Tus archivos originales no se tocan."),
    "Sources.Remove.TextNothing": ("No audio has been copied yet. Your original files are not touched.", "Todavía no tiene audio copiado. Tus archivos originales no se tocan."),
    "Sources.Remove.Action": ("Remove source", "Quitar fuente"),

    # ---------------------------------------------------------------- preview, range and language (43 A)
    "Sources.Detail.SubtitleFile": ("{kind} · {origin} · {duration} · audio in the project: {size}", "{kind} · {origin} · {duration} · audio en el proyecto: {size}"),
    "Sources.Detail.SubtitleLink": ("{kind} · {origin} · {duration} · audio in the project: {size}", "{kind} · {origin} · {duration} · audio en el proyecto: {size}"),
    "Sources.Detail.Language": ("Audio language", "Idioma del audio"),
    "Sources.Detail.DoubtTitle": ("Check the language", "Comprueba el idioma"),
    "Sources.Detail.DoubtText": ("{language} is heard in {agree} of {total} pieces spread over the audio. Listen a little and confirm or change it.", "En {agree} de {total} trozos repartidos por el audio se oye {language}. Escucha un poco y confírmalo o cámbialo."),
    "Sources.Detail.DoubtNoSpeech": ("No clear speech was heard in the pieces listened to. Choose the language.", "No se oye voz clara en los trozos escuchados. Elige el idioma."),
    "Sources.Detail.Confirm": ("It's {language}", "Es {language}"),
    "Sources.Detail.Range": ("Range", "Tramo"),
    "Sources.Detail.Whole": ("All the content", "Todo el contenido"),
    "Sources.Detail.Part": ("Only a range", "Solo un tramo"),
    "Sources.Detail.Use": ("{part} of {whole} will be used", "Se usarán {part} de {whole}"),
    "Sources.Detail.Zero": ("0:00", "0:00"),
    "Sources.Detail.Play": ("Play or pause (space bar)", "Reproducir o pausar (barra espaciadora)"),
    "Sources.Detail.From": ("From", "Desde"),
    "Sources.Detail.To": ("to", "hasta"),
    "Sources.Detail.Hint": ("Drag the blue edges to choose the range. The space bar plays and pauses.", "Arrastra los bordes azules para elegir el tramo. La barra espaciadora reproduce y pausa."),
    "Sources.Detail.PlayFailed": ("This audio can't be played on this PC.", "Este audio no se puede reproducir en este equipo."),

    # ---------------------------------------------------------------- the project
    "Project.Sources.Count.One": ("{count} source", "{count} fuente"),
    "Project.Sources.Count.Other": ("{count} sources", "{count} fuentes"),
    "Project.Sources.Next": ("Preparing the voices comes in a coming version of Clipper; your sources are ready for it.", "La preparación de las voces llega en una próxima versión de Clipper; tus fuentes ya quedan listas para ella."),
    "Project.Sources.Show": ("See the sources", "Ver las fuentes"),

    # ---------------------------------------------------------------- the tools on the Models page (D77)
    "Models.Tools.Name": ("Tools", "Herramientas"),
    "Models.Tools.Text": ("Copy the audio of your sources and download links · yt-dlp updates itself", "Copian el audio de tus fuentes y descargan enlaces · yt-dlp se actualiza solo"),
    "Models.Tools.TileText": ("Copy the audio and download links", "Copian el audio y descargan enlaces"),
}

# The languages Whisper detects (Engine Contracts.SourceLanguages), in each interface language.
LANGUAGES = {
    "af": ("Afrikaans", "Afrikáans"), "am": ("Amharic", "Amárico"), "ar": ("Arabic", "Árabe"), "as": ("Assamese", "Asamés"),
    "az": ("Azerbaijani", "Azerí"), "ba": ("Bashkir", "Baskir"), "be": ("Belarusian", "Bielorruso"), "bg": ("Bulgarian", "Búlgaro"),
    "bn": ("Bengali", "Bengalí"), "bo": ("Tibetan", "Tibetano"), "br": ("Breton", "Bretón"), "bs": ("Bosnian", "Bosnio"),
    "ca": ("Catalan", "Catalán"), "cs": ("Czech", "Checo"), "cy": ("Welsh", "Galés"), "da": ("Danish", "Danés"),
    "de": ("German", "Alemán"), "el": ("Greek", "Griego"), "en": ("English", "Inglés"), "es": ("Spanish", "Español"),
    "et": ("Estonian", "Estonio"), "eu": ("Basque", "Euskera"), "fa": ("Persian", "Persa"), "fi": ("Finnish", "Finés"),
    "fo": ("Faroese", "Feroés"), "fr": ("French", "Francés"), "gl": ("Galician", "Gallego"), "gu": ("Gujarati", "Guyaratí"),
    "ha": ("Hausa", "Hausa"), "haw": ("Hawaiian", "Hawaiano"), "he": ("Hebrew", "Hebreo"), "hi": ("Hindi", "Hindi"),
    "hr": ("Croatian", "Croata"), "ht": ("Haitian Creole", "Criollo haitiano"), "hu": ("Hungarian", "Húngaro"), "hy": ("Armenian", "Armenio"),
    "id": ("Indonesian", "Indonesio"), "is": ("Icelandic", "Islandés"), "it": ("Italian", "Italiano"), "ja": ("Japanese", "Japonés"),
    "jw": ("Javanese", "Javanés"), "ka": ("Georgian", "Georgiano"), "kk": ("Kazakh", "Kazajo"), "km": ("Khmer", "Jemer"),
    "kn": ("Kannada", "Canarés"), "ko": ("Korean", "Coreano"), "la": ("Latin", "Latín"), "lb": ("Luxembourgish", "Luxemburgués"),
    "ln": ("Lingala", "Lingala"), "lo": ("Lao", "Lao"), "lt": ("Lithuanian", "Lituano"), "lv": ("Latvian", "Letón"),
    "mg": ("Malagasy", "Malgache"), "mi": ("Maori", "Maorí"), "mk": ("Macedonian", "Macedonio"), "ml": ("Malayalam", "Malayalam"),
    "mn": ("Mongolian", "Mongol"), "mr": ("Marathi", "Maratí"), "ms": ("Malay", "Malayo"), "mt": ("Maltese", "Maltés"),
    "my": ("Burmese", "Birmano"), "ne": ("Nepali", "Nepalí"), "nl": ("Dutch", "Neerlandés"), "nn": ("Norwegian Nynorsk", "Noruego nynorsk"),
    "no": ("Norwegian", "Noruego"), "oc": ("Occitan", "Occitano"), "pa": ("Punjabi", "Panyabí"), "pl": ("Polish", "Polaco"),
    "ps": ("Pashto", "Pastún"), "pt": ("Portuguese", "Portugués"), "ro": ("Romanian", "Rumano"), "ru": ("Russian", "Ruso"),
    "sa": ("Sanskrit", "Sánscrito"), "sd": ("Sindhi", "Sindi"), "si": ("Sinhala", "Cingalés"), "sk": ("Slovak", "Eslovaco"),
    "sl": ("Slovenian", "Esloveno"), "sn": ("Shona", "Shona"), "so": ("Somali", "Somalí"), "sq": ("Albanian", "Albanés"),
    "sr": ("Serbian", "Serbio"), "su": ("Sundanese", "Sundanés"), "sv": ("Swedish", "Sueco"), "sw": ("Swahili", "Suajili"),
    "ta": ("Tamil", "Tamil"), "te": ("Telugu", "Telugu"), "tg": ("Tajik", "Tayiko"), "th": ("Thai", "Tailandés"),
    "tk": ("Turkmen", "Turcomano"), "tl": ("Tagalog", "Tagalo"), "tr": ("Turkish", "Turco"), "tt": ("Tatar", "Tártaro"),
    "uk": ("Ukrainian", "Ucraniano"), "ur": ("Urdu", "Urdu"), "uz": ("Uzbek", "Uzbeko"), "vi": ("Vietnamese", "Vietnamita"),
    "yi": ("Yiddish", "Yidis"), "yo": ("Yoruba", "Yoruba"), "zh": ("Chinese", "Chino"), "yue": ("Cantonese", "Cantonés"),
}
for code, names in LANGUAGES.items():
    TEXT["Lang." + code] = names


def add(file_name, index):
    path = CATALOGS / file_name
    text = path.read_text(encoding="utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    for key, values in TEXT.items():
        if f'name="{key}"' in text:
            continue
        value = escape(values[index])
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
    if not lines:
        return 0
    marker = "</root>"
    position = text.rindex(marker)
    text = text[:position] + newline.join(lines) + newline + text[position:]
    bom = path.read_bytes().startswith(b"\xef\xbb\xbf")
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines)


if __name__ == "__main__":
    print("Strings.resx:", add("Strings.resx", 0))
    print("Strings.es.resx:", add("Strings.es.resx", 1))
