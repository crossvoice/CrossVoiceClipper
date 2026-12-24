Un proyecto es una biblioteca de clips: sus fuentes, sus personajes y las categorías que busca. Esta página te lleva desde un proyecto vacío hasta unas fuentes listas para el paso de [Voces](Voces). Revisa antes las categorías ([Categorías y plantillas](Categorias-y-plantillas)): el proyecto parte de una de sus plantillas.

![Animación: crear un proyecto y añadir fuentes](images/demo-proyecto-es.gif)

## Crea un proyecto

![La ventana Crear proyecto con las plantillas de categorías](images/13A-create-es.png)

1. En la página **Proyectos**, pulsa **Crear proyecto**.
2. Escribe un **Nombre**. La portada se genera con sus iniciales; más adelante puedes ponerle una imagen y cambiar el nombre con **Renombrar**.
3. En **Plantilla de categorías**, elige qué buscará el proyecto:
   - **Game communication** (de serie): avisos cortos de juego como sí, no, ayuda o perdón, además de risas, llantos, gritos y esfuerzos.
   - **Squire Boy** (de serie): los comandos del Profile Squire Boy de CrossVoice Overlay.
   - Cualquier plantilla tuya, marcada como **Tuya**.
4. Pulsa **Crear proyecto** (o Intro).

Mientras no tengas ningún proyecto, la propia página **Proyectos** tiene el nombre y la plantilla, con **Ver las plantillas en Categorías** para volver a ellas; **Crear el primer proyecto** en Categorías la abre con esa plantilla ya elegida.

El proyecto tiene su propia carpeta dentro de la carpeta de tu biblioteca, con el mismo nombre, así que dos proyectos no pueden llamarse igual. Puedes cambiar la plantilla y desactivar categorías sueltas más tarde en **Ajustes del proyecto** (consulta [Categorías y plantillas](Categorias-y-plantillas)).

## Añade fuentes

Abre la pestaña **Fuentes** del proyecto y pulsa **Añadir fuente**. Puedes añadir:

- **Archivos**: archivos de vídeo o audio. Cada archivo es una fuente.
- **Carpeta**: sus vídeos y audios. La carpeta queda **vigilada**: mientras Clipper está abierto, los archivos nuevos que aparezcan en ella se añaden solos.
- **Enlace**: un vídeo de YouTube o Twitch. Clipper comprueba el enlace y descarga solo el audio.

También puedes arrastrar archivos o carpetas a la página, o pegar un enlace.

Conviene saber:

- Clipper copia solo el audio al proyecto. Tus archivos originales nunca se tocan, tampoco al quitar una fuente.
- Las listas de reproducción, los directos y los vídeos protegidos no se pueden añadir.
- Si un archivo trae varias pistas de audio (por ejemplo, varios idiomas), Clipper te pregunta cuál tiene las voces que quieres.
- Un archivo cuyo audio es el mismo que el de una fuente que ya está en el proyecto no se añade otra vez. El mismo capítulo con otro nombre o en otra calidad sí entra: consulta [Fuentes repetidas](#fuentes-repetidas).
- **Vista previa y tramo**, en el menú **...** de una fuente, te deja escucharla y usar solo una parte.
- Una carpeta puede tener hasta 1.000 archivos de audio y vídeo, más que una serie entera. Si tiene más, **Añadir fuente** te lo dice: elige una subcarpeta, o añade sus archivos por partes con **Archivos**.
- Una carpeta de la propia biblioteca de Clipper, como la carpeta de clips de otro proyecto, no puede ser una fuente: Clipper trataría cada clip como un episodio nuevo. Elige la carpeta con los vídeos o audios originales.
- Una carpeta con muchísimos archivos aparece plegada; despliégala para ver sus archivos.

### Archivos que salen de una carpeta vigilada

El proyecto guarda su propia copia del audio de cada archivo, así que un archivo que sacas de una carpeta vigilada se sigue usando. Su fila dice **Ya no está en la carpeta**, y la fila de la carpeta los cuenta. Despliega la carpeta para filtrar sus episodios por **Todos**, **En la carpeta**, **Ya no están** o **Excluidos**, marca los que quieras (Mayús+clic selecciona un intervalo) y elige en el botón **⋯** de la carpeta lo que quieres hacer con los seleccionados. Al lado del filtro ves cuántos llevas:

- **Mantener los seleccionados y no avisar más**: siguen como hasta ahora, sin el aviso.
- **Excluir los seleccionados…**: dejan de prepararse y extraerse, sus voces no cuentan y no se vuelven a copiar si vuelven a la carpeta. Sus frases y clips se guardan, e **Incluir de nuevo los seleccionados** lo deshace.
- **Quitar los seleccionados…**: se borran su copia de audio, sus frases y sus clips, también los publicados, junto con las frases compuestas que usan sus piezas y las muestras de voz que asignaste de ellos. Clipper te dice antes cuántos son. No se puede deshacer.

Para un solo archivo, usa el botón **⋯** de su fila o un clic derecho en ella: **Excluir del proyecto…** y **Quitar del proyecto…** actúan solo sobre ese archivo, y la papelera roja de la fila que señalas también lo quita. Un archivo que quitas no vuelve a entrar mientras siga en la carpeta vigilada; si lo quieres otra vez, añádelo con **Añadir fuente** > **Archivos**.

**Quitar la carpeta entera…**, al final del **⋯** de la carpeta, quita todos sus archivos a la vez. Tus archivos originales no se tocan nunca.

### Fuentes repetidas

![Los archivos repetidos de un proyecto, en grupos](images/214A2-filter-es.png)

Clipper reconoce un archivo repetido por su audio solo si es exactamente el mismo. El mismo capítulo puede llegar con otro nombre, en otra calidad, recortado o dentro de otro vídeo, y entonces se prepararía y se extraería dos veces. Por eso, una vez preparados, Clipper compara lo que se dice en los archivos del proyecto:

- Debajo del nombre de un archivo ves lo que repite y cuánto: lo mismo que otro archivo (el mismo capítulo), dentro de otro (una escena o un corto que ya está entero en un capítulo) o que contiene a otro. El porcentaje es la parte de lo que dice el más corto que también dice el otro.
- La copia que Clipper dejaría fuera lleva **Sobra**, y la que se queda, **Se queda**. Se queda la que tiene más clips publicados; si ninguna tiene, la que dice más (la entera, la que se entiende mejor); y si siguen igual, la primera de la lista.
- La fila de la carpeta cuenta cuántos sobran. Al desplegarla, el filtro **Repetidos** los agrupa: en cada recuadro, el archivo que se queda y debajo sus copias, una o varias. La casilla de arriba marca solo los que sobran, para que se quede uno de cada; si prefieres quedarte con otro, márcalos tú. Luego, en el **⋯** de la carpeta, **Excluir los seleccionados…** o **Quitar los seleccionados…**.
- Un archivo o un enlace que añadiste suelto se excluye desde su menú **...** con **Excluir del proyecto…**, y vuelve con **Incluir de nuevo**.
- Excluir no borra nada: los clips que ese archivo ya dio se quedan en la Biblioteca y se exportan como hasta ahora. Si también quieres quitarlos, usa **Quitar del proyecto…**.
- Los resúmenes, los recopilatorios y los avances, que solo comparten partes con otros capítulos, no se marcan: no sobran.
- No se compara un archivo que aún no tiene nada transcrito, ni uno en el que casi no se habla, como una canción. Otro doblaje del mismo capítulo tampoco se encuentra, porque dice otras palabras.

También puedes preguntárselo al asistente: consulta [El asistente](El-asistente#fuentes-repetidas).

## La preparación empieza sola

![La pestaña Fuentes con la preparación de cada archivo](images/41B-sources-es.png)

En cuanto añades una fuente, Clipper detecta su idioma y la prepara en segundo plano, un archivo cada vez: la transcribe, analiza las voces y detecta los sonidos especiales. La columna **Preparación** muestra cómo va cada archivo, y **Voces que se oyen**, a quién se ha reconocido hasta ahora.

- Revisa la columna **Idioma**. Si el idioma detectado no es el correcto o no es seguro, cámbialo ahí.
- No hace falta esperar a todos los archivos: las muestras de la pestaña Voces aparecen en cuanto se prepara el primero.
- Solo se prepara el proyecto abierto. Si abres otro proyecto, el trabajo se detiene y sigue cuando vuelves.
- **Pausar**, en el banner del proyecto y en todas sus pestañas, detiene la copia, la preparación y la extracción de este proyecto hasta que pulses **Reanudar**. Los archivos que esperaban dicen **En pausa**.
- Si los modelos aún se están descargando tras el primer inicio, tus fuentes esperan y empiezan solas cuando termina la descarga.
- Un archivo que muestra **No se pudo preparar** se puede volver a intentar con **Reintentar** en su menú **...**.

## Las pestañas del proyecto

- **Resumen**: el siguiente paso del proyecto, sus voces y sus clips de un vistazo.
- **Fuentes**: lo que añades y cómo va su preparación.
- **Voces**: quién habla en las fuentes. Consulta [Voces](Voces).
- **Extracción**: la cola que convierte las fuentes en clips. Consulta [Extracción](Extraccion).
- **Biblioteca**: todos los clips, para revisarlos y editarlos. Consulta [La Biblioteca](La-Biblioteca).
- **Compositor**: frases nuevas hechas con lo que dijo cada personaje. Consulta [El Compositor](El-Compositor).
- **Exportación**: un Profile de CrossVoice Overlay o archivos de audio. Consulta [Exportar](Exportar).
- **Ajustes del proyecto**: la plantilla, las categorías activas, la reducción de ruido, el volumen igualado de los clips y la composición automática de este proyecto.

En una ventana estrecha, las pestañas que no caben van a **Más**, que muestra el nombre de la pestaña abierta cuando es una de ellas.

## Ponle una portada

Un proyecto muestra sus iniciales hasta que le pones una imagen. Pasa el ratón por la portada del proyecto abierto y haz clic en el lápiz, o elige **Editar portada…** en su botón **⋯** o en el de su fila en **Proyectos**.

1. Suelta una imagen PNG o JPEG en el cuadro, pégala con Ctrl+V o pulsa **Elegir imagen…**. Puede ocupar hasta 16 MB; la original no se modifica.
2. Arrástrala para encuadrarla y usa la rueda del ratón o **Zoom** para acercarla. **Mostrar imagen completa** la deja entera, aunque no sea cuadrada.
3. Pulsa **Guardar portada**. **Quitar portada** vuelve a las iniciales.

La portada también va en los `.cvo` que exportes del proyecto (consulta [Exportar](Exportar)).

## Duplica un proyecto

![Elegir las partes que se lleva la copia de un proyecto](images/185A2-duplicate-es.png)

**Duplicar…**, en el botón **⋯** de la fila de un proyecto, con un clic derecho en ella o en el **⋯** del proyecto abierto, crea otro proyecto con las partes que elijas. Sirve para probar otra plantilla con los mismos episodios, o para guardar un proyecto como está antes de un cambio grande.

1. Escribe el **Nombre** de la copia, o deja el que propone.
2. Marca lo que se lleva:
   - **Fuentes**: con su audio, su idioma y su preparación, así que no hay que transcribir nada otra vez. Una carpeta vigilada queda vigilada en los dos proyectos.
   - **Ajustes del proyecto**: la plantilla con sus categorías activas, la portada, la reducción de ruido, el volumen de los clips y la composición. Si no los llevas, eliges ahí mismo la plantilla de la copia.
   - **Voces confirmadas**: los personajes con sus referencias, tus respuestas y su exigencia. Van solo con las fuentes.
   - **Clips de la Biblioteca**: con tu revisión y las frases del Compositor. Está sin marcar de entrada y necesita las otras tres partes; sin ellos, la copia hace sus clips cuando pulsas **Extraer** en ella.
3. Pulsa **Duplicar**. Cuando termina, **Abrir la copia** te lleva a ella.

El original no cambia, y si estaba trabajando, sigue. En el mismo disco los dos proyectos comparten los archivos de audio, así que la copia ocupa poco; borrar uno no afecta al otro. Las exportaciones no se copian.

## Abrir, renombrar o eliminar un proyecto

En **Proyectos**, un clic en una fila abre el proyecto, y **Buscar un proyecto** lo encuentra por su nombre. El botón **⋯** al final de cada fila, o un clic derecho en la fila, abre **Abrir**, **Renombrar**, **Editar portada…**, **Duplicar…**, **Abrir carpeta en el Explorador** y **Eliminar proyecto…**; la papelera roja de la fila que señalas también lo elimina. La carpeta de un proyecto eliminado va a la Papelera de reciclaje tras una confirmación. **Eliminar proyecto…** dentro de un proyecto lo cierra antes, así que su trabajo se detiene.

También valen las teclas, con una fila elegida: Intro la abre, F2 la renombra y Supr la elimina, con la misma confirmación.

## Qué puede fallar

- **No se acepta un nombre**: otro proyecto ya lo usa, o lleva caracteres que un nombre de carpeta no admite.
- **No cabe la copia de un proyecto**: el diálogo dice cuánto ocupará y cuánto queda. Quita los clips, o libera espacio en el disco de la biblioteca.
- **No se acepta un enlace**: es una lista de reproducción, un directo o un vídeo protegido. Usa el enlace de un solo vídeo.
- **No se prepara nada**: revisa la página **Modelos**; la preparación necesita los modelos del [primer inicio](Primer-inicio).

*[English](Your-first-project)*
