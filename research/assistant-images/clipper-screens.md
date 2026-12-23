# CrossVoice Clipper: map of the screens

Dark desktop app; the browser version has the same pages and labels. Texts are «Spanish» / «English»; a capture shows one language.

## The window, top to bottom

- **Title bar** (thin top strip): left «CrossVoice Clipper» and the version (e.g. 1.1.0), sometimes a blue new-version notice with «Descargar» / «Download». Right: «Salir de CrossVoice Clipper» / «Exit CrossVoice Clipper», then –, ▫, ×.
- **Side menu** (left column): logo; «Categorías» / «Categories», «Proyectos» / «Projects», «Modelos» / «Models» (blue «N %» while models download), «Exportación» / «Export», «Ajustes» / «Settings». The current item has a blue box; «Proyectos» stays selected inside a project. Bottom: «Incidencias» / «Issues» (red number = new errors) and «Tus fuentes. Tus clips.» / «Your sources. Your clips.».
- **Main area**: the page. A red **global banner** may top it, with «Reintentar» / «Retry» and «Ver en el diagnóstico» / «View in diagnostics».
- **Assistant** (right edge): closed, a narrow strip with a speech-bubble button and vertical «Asistente» / «Assistant»; open, a panel. Some captures have no strip.
- **Footer** (thin bottom strip): centre «Consejo:» / «Tip:», a bulb and a rotating general tip. Right, the status «CrossVoice Clipper · …»: the open project's name, «N proyectos» / «N projects», «Gestión global» / «Global settings», «Extrayendo {project}» / «Extracting {project}» or «Descargando modelos N %» / «Downloading models N %».

## Global pages

Uppercase eyebrow, large title, subtitle, blue button top right.

- **Proyectos / Projects** (eyebrow «TU BIBLIOTECA» / «YOUR LIBRARY»): «Crear proyecto» / «Create project», «Buscar un proyecto» / «Search for a project», table «Proyecto, Fuentes, Voces, Clips, Por revisar, Estado, Actividad» / «Project, Sources, Voices, Clips, To review, State, Activity». Row: cover with initials, name, state chip, «⋯».
- **Categorías y plantillas / Categories and templates** (eyebrow «GESTIÓN GLOBAL» / «GLOBAL MANAGEMENT»): left «Plantillas» / «Templates», cards tagged «De serie» / «Built-in» or «Tuya» / «Yours». Right: the template's category tags, «Añadir categoría» / «Add category»; below, editor «CATEGORÍA» / «CATEGORY» («Nombre», «Tipo», «Ejemplos» / «Name», «Type», «Examples») with red «Quitar de la plantilla» / «Remove from the template».
- **Modelos / Models**: strip «MODELO DE LENGUAJE ACTIVO» / «ACTIVE LANGUAGE MODEL»; «Modelo de lenguaje» / «Language model» cards («✓ Activo» / «✓ Active»); tiles of the audio models.
- **Exportación / Export**: «Perfiles de exportación» / «Export profiles», a table of profiles.
- **Ajustes / Settings** (eyebrow «GESTIÓN GLOBAL»): groups «GENERAL», «PROCESADO» / «PROCESSING», «BIBLIOTECA» / «LIBRARY», «AYUDA» / «HELP»; rows such as «Reducción de ruido de fondo» / «Background noise reduction» with a switch.
- **Incidencias / Issues** opens a separate window «Diagnóstico · CrossVoice Clipper» / «Diagnostics · CrossVoice Clipper»: filters «Todo / Errores / Avisos» / «All / Errors / Warnings», event rows, «Informar en GitHub» / «Report on GitHub».

## An open project

- Top left: «← Proyectos» / «← Projects».
- **Banner** (blue-bordered box): cover at left; name; line «Creado {fecha} · Biblioteca\{carpeta} · {plantilla} · {tamaño}» / «Created … · Library\… · {template} · {size}»; state chips: «Vacío» / «Empty» or «N fuentes» / «N sources», «● Preparando N de M» / «● Preparing N of M», «● Extrayendo N de M» / «● Extracting N of M», «● En pausa · N de M» / «● Paused · N of M», amber «● Voces por confirmar» / «● Voices to confirm». Right: «Renombrar» / «Rename», or «Pausar» / «Pause», «Reanudar» / «Resume», red «Cancelar» / «Cancel», «Ver en la Biblioteca» / «View in the Library»; last «⋯».
- **Tabs** (blue underline = current; a number badge may follow): «Resumen» / «Summary», «Fuentes» / «Sources», «Voces» / «Voices», «Extracción» / «Extraction», «Biblioteca» / «Library», «Compositor», «Exportación» / «Export», «Ajustes del proyecto» / «Project settings».

- **Resumen**: centre panel; right «Detalles» / «Details».
- **Fuentes**: blue «Añadir fuente» / «Add source», table «Fuente, Duración, Idioma, Preparación, Voces que se oyen» / «Source, Length, Language, Preparation, Voices heard». A folder row has a chevron and green «vigilada» / «watched». Preparation: «✓ Preparado» / «✓ Prepared», red «No se pudo preparar» / «Couldn't be prepared», «Transcribiendo» / «Transcribing» with a bar.
- **Voces**: left «PERSONAJES» / «CHARACTERS» (avatar, name, state such as «✓ Se reconoce» / «✓ Recognized» or «● Faltan muestras» / «● Needs more samples») and «POR CONFIRMAR» / «TO CONFIRM». Right: «Sugerencias de {name} · 1 de 3» / «Suggestions for {name} · 1 of 3»; the moment's video; «Este momento» / «This moment» with numbered answers; bottom a bar «Aprendiendo → Estable» / «Learning → Settled».
- **Extracción**: before the run, blue «Extraer» / «Extract» and «Antes de empezar» / «Before you start». Running: tiles «FUENTES EXTRAÍDAS, CLIPS PUBLICADOS, CLIPS POR REVISAR, TIEMPO RESTANTE» / «SOURCES EXTRACTED, CLIPS PUBLISHED, CLIPS TO REVIEW, TIME LEFT». One row per file: name; four stages «Preparar, Clasificar, Limpiar ruido, Publicar» / «Prepare, Classify, Clean noise, Publish» (✓ green done, ● blue current, ○ grey waiting); right a status («Clasificando · 62 %», «14 publicados · 5 dudosos» / «Classifying · 62 %», «14 published · 5 doubtful») and a link («Volver a extraer» / «Extract again»).
- **Compositor**: «Pedir frases al modelo local» / «Ask the local model for lines», «Propuestas» / «Proposals»; right an inventory.
- **Exportación**: left «Perfil de exportación» / «Export profile» radio cards and «Personaje» / «Character»; right «Lo que se generará» / «What will be generated»; bottom blue «Exportar {file}» / «Export {file}».
- **Ajustes del proyecto**: «PLANTILLA» / «TEMPLATE», «CATEGORÍAS» / «CATEGORIES» (switch chips), «AUDIO»; lists «Como en Ajustes (activada)» / «As in Settings (on)».

## The Library tab

- **Left panel**: «Clips | Cobertura» / «Clips | Coverage»; filters «Todos N | Publicados N | Dudosos N | Rechazados N» / «All | Published | Doubtful | Rejected»; «Buscar en el texto o la traducción» / «Search the text or the translation» and four lists, often cut short («Todos…», «Todas l…» / «All cha…», «All cat…»).
- **Table** «Clip, Personaje, Categoría, Estado» / «Clip, Character, Category, State»: ▶, quoted words with the translation under them (or a sound with «Sin palabras» / «No words»); character, maybe «(propuesto)» / «(proposed)»; category as a small blue monospace tag; «✓ Publicado» (green), «● Dudoso» (amber) or «✕ Rechazado». The selected row is blue.
- **Editor** (right, past a draggable divider): ▶ and quoted text; «… · Clasificado por {model}» / «… · Classified by {model}»; state chip and reason; maybe blue «Volumen igualado · +N dB» / «Volume evened out · +N dB»; waveform with blue edges; «Clip | Con contexto» / «Clip | With context»; «Escuchar, Dividir aquí, Unir con el siguiente, Deshacer» / «Listen, Split here, Join with the next, Undo»; lists «Personaje», «Categoría»; «Aprobar y siguiente» (blue), «Saltar», red «Rechazar» / «Approve and next», «Skip», «Reject»; «CÓMO SE DECIDIÓ» / «HOW IT WAS DECIDED» with ✓/⚠ lines.
- Under the editor: «Publicados por categoría» / «Published by category», cells «category · count».

## The assistant panel

- **Header**: «Asistente» / «Assistant», a scope tag (the project's name, or «Todo Clipper» / «All of Clipper»), «+», ×.
- **Conversation**: your messages are blue bubbles at right; answers are plain text. Cards: an action card (hand icon, title, «Cancelar» / «Cancel» + blue button); a plan «N de M pasos hechos» / «N of M steps done»; a red card for deletions; «Lo que ha mirado · N consultas» / «What it looked at · N lookups».
- **Bottom**: the box «Pregunta algo o pide que lo haga…» / «Ask something or tell it to do it…»; under it the **permission button** (hand icon + option, e.g. «Preguntar cada vez ⌄» / «Ask every time ⌄») and a send arrow; last line «{model}, en tu equipo. Puede equivocarse.» / «{model}, on your PC. It can be wrong.». The button opens «Acciones en Clipper» / «Actions in Clipper»: «Desactivado / Preguntar cada vez / Revisión automática» / «Off / Ask every time / Automatic review».

## Dialogs

- Some captures show only the dialog: a rounded dark box on near-black, no title bar, side menu or footer. With the window, everything under the title bar is darkened.
- Either a blue uppercase eyebrow over a big title («NUEVO PROYECTO» + «Crear proyecto» / «NEW PROJECT» + «Create project») with «Intro para confirmar · Esc para cancelar» / «Enter to confirm · Esc to cancel», or a small caption strip («Biblioteca», «Extracción») over a bold question and radio cards. × top right; «Cancelar» / «Cancel» and a primary button bottom right (red in «Eliminar proyecto» / «Delete project»).

## Easy to confuse

- Title bar (version, «Salir…») is at the top; «Consejo:» and the status are in the footer. The tip says nothing about the current state.
- Chip vs button: chips are small outlined capsules, often starting with ●, ✓ or ✕ (states). Buttons are larger rectangles, often with an icon; primary ones are filled blue. Tab badges are small numbers in circles.
- A faded button is disabled; amber text beside it (e.g. «Elige el personaje» / «Choose the character») says why.
- «Exportación» / «Export» is a side-menu page (profiles) and a project tab (export this project).
- «Ajustes» / «Settings» (global) vs «Ajustes del proyecto» / «Project settings» (this project only).
- «Biblioteca» / «Library» is a tab; a dialog captioned «Biblioteca» came from it; «TU BIBLIOTECA» is the Projects eyebrow.
- A doubtful clip's **reason line** is the grey text under «● Dudoso» in the State column (beside the chip in the editor), e.g. «La categoría no está clara» / «The category isn't clear», «Voz dudosa» / «Doubtful voice». It belongs to that row.
- Red «Cancelar» in the banner cancels the extraction; in a dialog it only closes it.
