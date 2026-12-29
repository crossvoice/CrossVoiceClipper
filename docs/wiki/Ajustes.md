Clipper tiene dos tipos de ajustes: los **Ajustes** globales, comunes a todos tus proyectos, y los **Ajustes del proyecto** de cada uno. La página **Modelos**, también global, elige el modelo de lenguaje.

## Ajustes globales

Abre **Ajustes** en el menú lateral.

![La página de Ajustes globales](images/161A-settings-es.png)

### Idioma

El idioma de la interfaz, que es también el idioma al que se traducen los clips. Abre la lista y escribe para encontrar un idioma por su propio nombre, por su nombre en el idioma de la interfaz o en inglés; un clic o Intro lo elige, y el cambio se aplica al momento. Clipper tiene los 30 idiomas de CrossVoice Overlay, y en árabe sus ventanas se leen de derecha a izquierda. El español y el inglés están escritos a mano; los demás idiomas los traduce un modelo de lenguaje y lo dicen en una línea bajo la lista hasta que un hablante nativo los haya leído. Con Qwen4-35B-A3B, el asistente te contesta en el idioma en que le escribes, elijas el que elijas aquí; con Qwen 3.5 4B, solo en español e inglés. Los clips extraídos antes del cambio reciben su nueva traducción la próxima vez que la cola de extracción no tenga otra cosa que hacer. Qwen 3.5 4B solo los traduce al español, inglés, francés, italiano, los dos portugueses, rumano, ruso, tailandés, vietnamita, indonesio y los dos chinos: en los demás idiomas cada clip se queda con su texto original hasta que uses Qwen4-35B-A3B.

### Reducción de ruido de fondo

Limpia la música y los ruidos detrás de la voz antes de cortar un clip. Viene **Activada**. Cada proyecto puede seguirla o cambiarla (más abajo). Si está desactivada, los clips con ruido de fondo esperan como dudosos en la Biblioteca.

### Igualar el volumen de los clips

Hace que todos los clips suenen igual de fuertes, al escucharlos en la Biblioteca y al exportarlos: los que se cortaron flojos suben y los que se cortaron fuertes bajan. El audio original de cada clip no cambia, así que al desactivarlo vuelven a sonar como se cortaron. Viene **Activado** y vale también para los clips que ya tenías. Cada proyecto puede seguirlo o cambiarlo (más abajo).

Después de cambiarlo, la siguiente exportación vuelve a escribir los archivos con el nuevo volumen y los mismos nombres. Un `.cvo` que ya importaste en Overlay no cambia hasta que lo exportes y lo importes otra vez.

### Igualar el tono de los clips

Hace que los clips de un mismo personaje se parezcan más entre sí al escucharlos en la Biblioteca y al exportarlos. Cada escena colorea la voz a su manera: en una suena aguda y fina, en otra grave y retumbante. Clipper mide el tono de cada clip y lo acerca, con un ecualizador, al tono habitual del personaje. En una frase compuesta lo hace trozo a trozo. Viene **Desactivado** y vale para todos los proyectos.

- No quita el eco de una habitación (para eso está el ajuste de abajo) ni convierte un susurro en un grito.
- Un clip muy corto se corrige menos, porque dice poco de cómo suena su escena.
- Hace falta que el personaje tenga al menos cinco frases de un segundo o más. Los sonidos especiales, como una risa, se quedan como están.
- El audio original de cada clip no cambia: al desactivarlo vuelven a sonar como se cortaron.
- Con contexto, o mientras cambias un clip en el editor, oyes el audio de la fuente con su tono original.

La primera vez que escuchas o exportas a un personaje, Clipper tarda un momento en medir su tono. Después de activarlo o desactivarlo, la siguiente exportación vuelve a escribir los archivos con los mismos nombres.

### Quitar el eco de la sala en los clips

Los clips que se corten a partir de ahora suenan más secos, como grabados de cerca, y así se parecen más los de sitios distintos. Viene **Desactivado** y vale para todos los proyectos.

- La primera vez que lo activas, Clipper descarga su modelo (118 MB). Hasta que esté en tu equipo, los clips se cortan con su eco; la descarga está en **Modelos**.
- Funciona al cortar: al extraer, al mover los bordes de un clip y en las frases que se compongan. Los clips que ya tienes no cambian. Para rehacer los automáticos sin eco, usa **Volver a extraer toda la Biblioteca** (consulta [La Biblioteca](La-Biblioteca)); **Volver a extraer** en una sola fuente rehace los dudosos y conserva los publicados.
- La diferencia suele ser pequeña. Se nota más cuanto más retumba la sala.

### Composición automática

Compone frases nuevas para cada personaje y categoría al terminar una extracción, uniendo partes que el personaje dijo en una misma escena y que suenan parecido. Llegan a la Biblioteca como dudosas y siempre van marcadas como compuestas (consulta [El Compositor](El-Compositor)). Viene **Desactivada**, y cada proyecto puede seguirla o cambiarla (más abajo). La primera vez que la activas, Clipper te explica qué son las frases compuestas antes de seguir.

### Frases por categoría

Cuántas frases compuestas como mucho para cada personaje y categoría. Mínimo 3; 100 por defecto. Solo está disponible con la composición automática activada, y también fija cuántas frases propone una petición en el Compositor.

### Exigencia al reconocer una voz

El punto de partida de cada voz nueva que crees: **Muy permisiva**, **Permisiva**, **Normal**, **Estricta** o **Muy estricta**. Cuanto más estricta, menos clips de otra persona se cuelan, pero se escapan más frases del propio personaje. Cuanto más permisiva, más frases del personaje encuentra, pero manda más clips a revisión.

Pulsa **Personalizar** para fijar tú el **Parecido mínimo** y la **Ventaja sobre otras voces**. Después, cada voz ajusta su propia exigencia con tus respuestas en [Voces](Voces).

### Duración máxima de un clip

Ningún clip la supera, ni al extraer ni al recortar en la Biblioteca. De 2 a 30 s; 10 s por defecto. Se aplica a las extracciones nuevas.

### Carpeta de la biblioteca

La carpeta que guarda una subcarpeta por proyecto. Para cambiarla:

1. Pulsa **Cambiar…** y elige o escribe la carpeta nueva.
2. Elige qué hacer con tus proyectos:
   - **Moverlos a la nueva carpeta**: se copian, se comprueban y solo entonces se quitan de la carpeta actual.
   - **Dejarlos donde están y usar la nueva carpeta tal cual**: verás los proyectos que ya tenga la carpeta nueva; los actuales se quedan donde estaban y puedes volver a ella cuando quieras.
3. Confirma con **Mover y cambiar** o **Usar esta carpeta**.

Si en la carpeta nueva ya existe un proyecto con el mismo nombre, Clipper te avisa; renómbralo o elige otra carpeta. Si falla una mudanza, todo vuelve a su sitio.

### Espacio

Cuántos proyectos tienes, el espacio que ocupan y el espacio libre del disco. **Abrir en el Explorador** abre la carpeta de la biblioteca (en Linux, **Abrir en el gestor de archivos**).

### Carpeta de exportación

Adonde van todas las exportaciones, con una carpeta por proyecto y otra por perfil dentro. Pulsa **Cambiar…** para elegir otra. Cambiarla no mueve lo ya exportado. Consulta [Exportar](Exportar).

### Ayuda

**Ver diagnóstico** abre la ventana de diagnóstico (consulta [Problemas e informes](Problemas-e-informes)), y **Ver licencias** muestra la licencia de Clipper y la de cada componente de otros autores que incluye o descarga.

## La página Modelos

![La página Modelos durante la descarga](images/21A-models-downloading-es.png)

Abre **Modelos** en el menú lateral. Los modelos valen para todos los proyectos.

- **Modelo de lenguaje activo**: el modelo que clasifica y traduce las frases, con tu tarjeta gráfica y la memoria de GPU que usa. **Cargar ahora** lo carga por adelantado (si no, se carga al empezar una extracción, al pedir frases en el Compositor o al preguntar al asistente) y **Liberar memoria** lo descarga, por ejemplo antes de jugar.
- **Memoria extra**, en la misma franja: cuánta memoria del PC (RAM) puede usar el modelo para no volver a leer sus instrucciones en cada tanda de frases. Con más memoria clasifica un poco más rápido; con menos, queda más RAM libre para otros programas. Lo recomendado son 2 GB. Con menos, el asistente tarda más en empezar a contestar: hasta el doble si el modelo no cabe entero en tu tarjeta gráfica. Con más, solo se nota, y poco, al extraer en ese mismo caso. Si el modelo ya está cargado, el cambio se aplica la próxima vez que se cargue.
- **Consultas del asistente**, debajo: cuántas veces mira el asistente como mucho antes de preguntarte si sigue: 30, 50, 100, 200 o **Sin límite**. Vale para tus proyectos y para internet, cada uno con su cuenta. Con **Sin límite** para con **Parar** o cuando ya no encuentra nada nuevo. Las imágenes son aparte: caben 10 en una pregunta.
- **Modelo de lenguaje**: se usa uno a la vez. Los recomendados los ha probado el equipo de CrossVoice; pulsa **Descargar y usar** o **Usar** para cambiar. Con menos de 32 GB de memoria del sistema, Clipper marca el más ligero como **Sugerido para este PC**. Si un modelo no cabe entero en tu tarjeta, lo avisa: parte irá a la memoria del sistema y extraer será unas 4 veces más lento. **Quitar** borra la copia de un modelo para liberar espacio.
- **Hay un modelo recomendado nuevo**: si una versión nueva de Clipper recomienda otro modelo y tu PC tiene memoria para él, te lo ofrece una vez al abrirse. Con **Descargar y usar** sigues con el de ahora hasta que termina la descarga; con **Ahora no** se queda como está, y puedes cambiarlo aquí cuando quieras.
- **¿Ya tienes otro modelo?**: **Importar modelo…** usa un modelo de lenguaje `.gguf` que ya esté en tu equipo. CrossVoice no lo ha probado, así que los resultados pueden variar.
- **Incluido con esta versión de Clipper**: el motor de los modelos, los modelos de audio (transcripción, reconocimiento de voces, sonidos especiales, reducción de ruido) y las herramientas que copian el audio y descargan enlaces. Llegan y se actualizan con cada versión de Clipper; no hace falta elegirlos.

Después de cambiar el modelo de lenguaje, puedes reclasificar los dudosos con el nuevo desde [La Biblioteca](La-Biblioteca).

## Ajustes del proyecto

Abre un proyecto y elige la pestaña **Ajustes del proyecto**.

![Los ajustes propios de un proyecto](images/33B-project-settings-es.png)

### Plantilla

Las categorías del proyecto salen de una plantilla y siguen sus cambios. **Cambiar plantilla** muestra las demás plantillas y lo que hace el cambio; después, todas las categorías de la plantilla nueva quedan activas. Las plantillas y las categorías se crean y editan en **Categorías**, en el menú lateral (consulta [Categorías y plantillas](Categorias-y-plantillas)).

### Interruptores de categoría

Activa o desactiva cada categoría de la plantilla para este proyecto. Pasa el ratón por una categoría para ver qué busca. **Activar todas** las vuelve a activar todas. Al menos una queda activa, y una categoría que se añada después a la plantilla empieza activa.

Los clips de una categoría desactivada no se exportan.

### Audio

**Reducción de ruido de fondo** solo para este proyecto: **Como en Ajustes**, **Activada en este proyecto** o **Desactivada en este proyecto**.

**Igualar el volumen de los clips** solo para este proyecto, con las mismas tres opciones: **Como en Ajustes**, **Activado en este proyecto** o **Desactivado en este proyecto**.

### Composición

**Composición automática** solo para este proyecto, con las mismas tres opciones: **Como en Ajustes**, **Activada en este proyecto** o **Desactivada en este proyecto**.

*[English](Settings)*
