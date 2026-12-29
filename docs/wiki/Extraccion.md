La extracción convierte tus fuentes preparadas en clips. Clipper busca en cada fuente las frases y los sonidos que encajan en tus categorías, los recorta, los comprueba y los publica o los deja para que los revises en [la Biblioteca](La-Biblioteca).

![Animación: una extracción de principio a fin](images/demo-extraccion-es.gif)

## Antes de empezar

Abre la pestaña **Extracción**. Antes de la primera vez muestra lo que se va a usar: las fuentes preparadas, los personajes reconocidos, las categorías activas y si la reducción de ruido está activada, además de una estimación del tiempo en tu tarjeta gráfica.

**Extraer** está disponible cuando:

- hay al menos una fuente preparada;
- hay al menos un personaje reconocido (consulta [Voces](Voces));
- están instalados los modelos de audio y el modelo de lenguaje (consulta la página **Modelos**).

Consejo: cuanto mejor conozca Clipper cada voz, más clips se publican solos. La pestaña **Voces** te dice cuándo un personaje no necesita más. Puedes seguir confirmando voces durante la extracción: cuenta para las fuentes que aún no se han extraído.

## La cola

![La pestaña Extracción mientras se extrae un proyecto](images/61A-running-es.png)

Cada proyecto tiene su propia cola. Pulsa **Extraer** y Clipper procesa las fuentes preparadas una a una, solo mientras el proyecto está abierto. Si abres otro proyecto, el trabajo se detiene; sigue cuando vuelves a abrir este.

Cada fuente pasa por cuatro etapas: **Preparar**, **Clasificar**, **Limpiar ruido** y **Publicar**. Los recuadros de arriba muestran:

- **FUENTES EXTRAÍDAS**.
- **CLIPS PUBLICADOS**, con los clips publicados de cada personaje en una columna junto al total.
- **CLIPS POR REVISAR**: los clips reales dudosos que esperan en la Biblioteca.
- **Compuestas**, con la composición automática activada: las frases compuestas hasta ahora, que llegan como dudosas.
- **TIEMPO RESTANTE**, con el tiempo que lleva trabajando junto a su título. Al principio es una estimación; cuando el proyecto ha extraído unos diez minutos de habla, sigue el ritmo de tu propio equipo. Cuando la cola termina, el recuadro pasa a **TIEMPO TOTAL**: el tiempo que estuvo trabajando, sin contar las pausas ni el tiempo con Clipper cerrado.

En la fuente que se está clasificando, **Ver el modelo** abre un recuadro con las respuestas del modelo local a medida que las escribe, en inglés; **Ocultar el modelo** lo cierra.

## Pausar y cancelar

Los botones del encabezado del proyecto controlan la cola:

- **Pausar** se detiene al momento. **Reanudar** sigue desde donde se quedó, también después de cerrar Clipper.
- **Cancelar** pregunta antes. Las fuentes terminadas conservan sus clips; la que estaba en curso vuelve a quedar sin extraer, y las fuentes nuevas ya no entran solas hasta que vuelvas a pulsar **Extraer**.

## Fuentes que entran después

Una vez pulsado **Extraer**, las fuentes que añadas después, o que terminen de prepararse más tarde, entran solas en la cola y se marcan como **nuevo**. Una carpeta vigilada funciona igual.

Los cambios que hagas después en Voces o en las categorías no vuelven a extraer una fuente por sí solos. Para aplicarlos a una fuente, usa **Volver a extraer** en su fila: sustituye sus clips dudosos y conserva los publicados. Una fuente que falla muestra **Reintentar**.

**Volver a extraer** también busca frases que se habían escapado, en las fuentes preparadas con la versión 1.2.0 o una anterior: antes de extraer, Clipper escucha otra vez los tramos que se quedaron sin palabras. Tus respuestas en Voces se conservan. Se hace una sola vez por fuente; las que añadas ahora ya lo llevan.

## Dónde empieza y dónde acaba un clip

Clipper busca en el sonido dónde empieza y dónde acaba la voz, y corta ahí: no deja siempre el mismo margen. Si en un borde puede quedar un trozo de otra cosa, vuelve a escuchar el clip y quita ese trozo solo cuando es muy corto (menos de 0,15 segundos) o cuando es una palabra de la frase de al lado. Si lo que ocurre es que una palabra del clip queda a medias, lo alarga hasta que se oye entera. Si dos voces suenan a la vez, no se pueden separar: ajusta ese borde a mano en [la Biblioteca](La-Biblioteca).

Las fuentes que ya extrajiste con la versión 1.2.0 o una anterior conservan su corte. Para darles este sin extraerlas otra vez, usa **Solo volver a cortar** (consulta [la Biblioteca](La-Biblioteca)).

## Frases compuestas

![La fila Frases compuestas después de los archivos](images/155A-composition-es.png)

Con la composición automática activada (consulta [Ajustes](Ajustes)), después de los archivos aparece la fila **Frases compuestas**. Cuando los archivos están extraídos, Clipper compone frases nuevas para cada personaje y categoría activa uniendo partes que dijo en una misma escena y que suenan parecido, y las manda a la Biblioteca como dudosas. Hasta entonces la fila dice **Después de los archivos** o **En cola**, y al final **Terminada**.

- **Composición por personaje**, debajo, muestra las palabras, los tramos cortables y las frases compuestas de cada personaje.
- **Volver a componer** quita las frases dudosas de la composición automática, de todos los personajes o de uno, y compone otras.
- **Ver el modelo** muestra las frases que el modelo local leyó, con su nota, y por qué cada frase se usó o se quedó fuera.

Consulta [El Compositor](El-Compositor) para saber qué son las frases compuestas y cómo pedirlas tú. Mientras pides frases en el Compositor, o [el asistente](El-asistente) escribe el borrador de una plantilla, la extracción espera en pausa y sigue sola después.

## Reducción de ruido

Con la reducción de ruido activada, se limpian los clips con música o ruido detrás, también los que tienen siseo o ruido de sala, y las frases que marcaste «con ruido» en Voces. Después de limpiarlos, la voz se comprueba otra vez con su personaje. Los sonidos especiales (risas, gritos…) nunca se limpian.

Con ella desactivada, esos clips quedan como dudosos. La reducción de ruido está activada por defecto; cada proyecto puede cambiarla en **Ajustes del proyecto**, y el valor por defecto está en [Ajustes](Ajustes).

## Traducción

![Una extracción terminada](images/61A-finished-es.png)

Después de extraer una fuente, el texto de cada clip se traduce con el modelo local al idioma de la interfaz (cuando la fuente está en otro idioma). Se hace después y nunca para la extracción. Si una traducción falla, se queda el texto original. Qwen 3.5 4B no traduce a todos los idiomas: en [Ajustes](Ajustes) tienes a cuáles, y en los demás los clips se quedan con su texto original.

## Clips seguros y clips dudosos

- **Los clips seguros se publican solos**: la voz se reconoce, la categoría se confirmó, los bordes están limpios, la transcripción es segura, el clip cabe en la duración máxima y no tiene ruido de fondo o se limpió.
- **Los dudosos esperan** en la Biblioteca, con el motivo (por ejemplo, voz dudosa, la categoría no está clara o demasiado largo), para que los apruebes, los arregles o los rechaces.
- **Los sonidos especiales** se publican solos solo cuando la fuente se respondió como una sola voz y el sonido es una risa o un grito. Los demás esperan, con el personaje que habla justo antes o después como propuesta.

Cuando la cola termina, **Ver en la Biblioteca** te lleva a los clips. Solo se exportan los clips publicados.

La extracción nunca cambia lo que ya aprobaste, editaste o rechazaste, y un clip rechazado nunca vuelve.

## Qué puede fallar

- **«Faltan modelos para extraer»**: instálalos en la página **Modelos**.
- **«El modelo de lenguaje no cabe en la memoria de la tarjeta gráfica»**: cierra otras aplicaciones, como un juego, o elige un modelo más pequeño en la página **Modelos**.
- **«Clipper necesita una tarjeta gráfica compatible para extraer»**: esta versión necesita una tarjeta gráfica NVIDIA. Consulta [Instalar](Instalar).
- **Las frases de un personaje no dan clips**: el personaje aún no se reconoce; dale al menos 3 referencias en [Voces](Voces).

*[English](Extraction)*
