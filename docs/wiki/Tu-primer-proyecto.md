Un proyecto es una biblioteca de clips: sus fuentes, sus personajes y las categorías que busca. Esta página te lleva desde un proyecto vacío hasta unas fuentes listas para el paso de [Voces](Voces). Revisa antes las categorías ([Categorías y plantillas](Categorias-y-plantillas)): el proyecto parte de una de sus plantillas.

![Animación: crear un proyecto y añadir fuentes](images/demo-proyecto-es.gif)

## Crea un proyecto

![La ventana Crear proyecto con las plantillas de categorías](images/13A-create-es.png)

1. En la página **Proyectos**, pulsa **Crear proyecto**.
2. Escribe un **Nombre**. La portada se genera con sus iniciales, y puedes cambiar el nombre más adelante con **Renombrar**.
3. En **Plantilla de categorías**, elige qué buscará el proyecto:
   - **Game communication** (de serie): avisos cortos de juego como sí, no, ayuda o perdón, además de risas, llantos, gritos y esfuerzos.
   - **Squire Boy** (de serie): los comandos del Perfil Squire Boy de CrossVoice Overlay.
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
- Un archivo cuyo audio es el mismo que el de una fuente que ya está en el proyecto no se añade otra vez.
- **Vista previa y tramo**, en el menú **...** de una fuente, te deja escucharla y usar solo una parte.

### Archivos que salen de una carpeta vigilada

El proyecto guarda su propia copia del audio de cada archivo, así que un archivo que sacas de una carpeta vigilada se sigue usando. Su fila dice **Ya no está en la carpeta**, y la fila de la carpeta los cuenta. Despliega la carpeta para filtrar sus episodios por **Todos**, **En la carpeta**, **Ya no están** o **Excluidos**, marca los que quieras (Mayús+clic selecciona un intervalo) y elige:

- **Mantener y no avisar más**: siguen como hasta ahora, sin el aviso.
- **Excluir del proyecto…**: dejan de prepararse y extraerse, sus voces no cuentan y no se vuelven a copiar si vuelven a la carpeta. Sus frases y clips se guardan, e **Incluir de nuevo** lo deshace.
- **Quitar del proyecto…**: se borran su copia de audio, sus frases y sus clips, también los publicados, junto con las frases compuestas que usan sus piezas. No se puede deshacer.

## La preparación empieza sola

![La pestaña Fuentes con la preparación de cada archivo](images/53A-preparacion-es.png)

En cuanto añades una fuente, Clipper detecta su idioma y la prepara en segundo plano, un archivo cada vez: la transcribe, analiza las voces y detecta los sonidos especiales. La columna **Preparación** muestra cómo va cada archivo, y **Voces que se oyen**, a quién se ha reconocido hasta ahora.

- Revisa la columna **Idioma**. Si el idioma detectado no es el correcto o no es seguro, cámbialo ahí.
- No hace falta esperar a todos los archivos: las muestras de la pestaña Voces aparecen en cuanto se prepara el primero.
- Solo se prepara el proyecto abierto. Si abres otro proyecto, el trabajo se detiene y sigue cuando vuelves.
- Si los modelos aún se están descargando tras el primer inicio, tus fuentes esperan y empiezan solas cuando termina la descarga.
- Un archivo que muestra **No se pudo preparar** se puede volver a intentar con **Reintentar** en su menú **...**.

## Las pestañas del proyecto

- **Resumen**: el siguiente paso del proyecto, sus voces y sus clips de un vistazo.
- **Fuentes**: lo que añades y cómo va su preparación.
- **Voces**: quién habla en las fuentes. Consulta [Voces](Voces).
- **Extracción**: la cola que convierte las fuentes en clips. Consulta [Extracción](Extraccion).
- **Biblioteca**: todos los clips, para revisarlos y editarlos. Consulta [La Biblioteca](La-Biblioteca).
- **Compositor**: frases nuevas hechas con lo que dijo cada personaje. Consulta [El Compositor](El-Compositor).
- **Exportación**: un Perfil de CrossVoice Overlay o archivos de audio. Consulta [Exportar](Exportar).
- **Ajustes del proyecto**: la plantilla, las categorías activas, la reducción de ruido y la composición automática de este proyecto.

## Qué puede fallar

- **No se acepta un nombre**: otro proyecto ya lo usa, o lleva caracteres que un nombre de carpeta no admite.
- **No se acepta un enlace**: es una lista de reproducción, un directo o un vídeo protegido. Usa el enlace de un solo vídeo.
- **No se prepara nada**: revisa la página **Modelos**; la preparación necesita los modelos del [primer inicio](Primer-inicio).

*[English](Your-first-project)*
