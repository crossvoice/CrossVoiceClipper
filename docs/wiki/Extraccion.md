La extracción convierte tus fuentes preparadas en clips. Clipper busca en cada fuente las frases y los sonidos que encajan en tus categorías, los recorta, los comprueba y los publica o los deja para que los revises en [la Biblioteca](La-Biblioteca).

![Animación: una extracción de principio a fin](images/demo-extraccion-es.gif)

## Antes de empezar

Abre la pestaña **Extracción**. Antes de la primera vez muestra lo que se va a usar: las fuentes preparadas, los personajes reconocidos, las categorías activas y si la reducción de ruido está activada, además de una estimación del tiempo en tu tarjeta gráfica.

**Extraer** está disponible cuando:

- hay al menos una fuente preparada;
- hay al menos un personaje reconocido (consulta [Voces](Voces));
- están instalados los modelos de audio y el modelo de lenguaje (consulta la página **Modelos**).

Consejo: cuanto mejor conozca Clipper cada voz, más clips se publican solos. El medidor de aprendizaje de **Voces** te dice cuándo una voz está lista. Puedes seguir confirmando voces durante la extracción: cuenta para las fuentes que aún no se han extraído.

## La cola

![La pestaña Extracción mientras se extrae un proyecto](images/61A-extrayendo-es.png)

Cada proyecto tiene su propia cola. Pulsa **Extraer** y Clipper procesa las fuentes preparadas una a una, solo mientras el proyecto está abierto. Si abres otro proyecto, el trabajo se detiene; sigue cuando vuelves a abrir este.

Cada fuente pasa por cuatro etapas: **Preparar**, **Clasificar**, **Limpiar ruido** y **Publicar**. Los recuadros de arriba cuentan **FUENTES EXTRAÍDAS**, **CLIPS PUBLICADOS**, **CLIPS POR REVISAR** y **TIEMPO RESTANTE**. En la fuente que se está clasificando, **Ver el modelo** abre un recuadro con las respuestas del modelo local a medida que las escribe, en inglés; **Ocultar el modelo** lo cierra.

## Pausar y cancelar

Los botones del encabezado del proyecto controlan la cola:

- **Pausar** se detiene al momento. **Reanudar** sigue desde donde se quedó, también después de cerrar Clipper.
- **Cancelar** pregunta antes. Las fuentes terminadas conservan sus clips; la que estaba en curso vuelve a quedar sin extraer, y las fuentes nuevas ya no entran solas hasta que vuelvas a pulsar **Extraer**.

## Fuentes que entran después

Una vez pulsado **Extraer**, las fuentes que añadas después, o que terminen de prepararse más tarde, entran solas en la cola y se marcan como **nuevo**. Una carpeta vigilada funciona igual.

Los cambios que hagas después en Voces o en las categorías no vuelven a extraer una fuente por sí solos. Para aplicarlos a una fuente, usa **Volver a extraer** en su fila: sustituye sus clips pendientes y conserva los publicados. Una fuente que falla muestra **Reintentar**.

## Reducción de ruido

Con la reducción de ruido activada, se limpian los clips con música o ruido detrás y las frases que marcaste «con ruido» en Voces. Después de limpiarlos, la voz se comprueba otra vez con su personaje. Los sonidos especiales (risas, gritos…) nunca se limpian.

Con ella desactivada, esos clips quedan pendientes. La reducción de ruido está activada por defecto; cada proyecto puede cambiarla en **Ajustes del proyecto**, y el valor por defecto está en [Ajustes](Ajustes).

## Traducción

![Una extracción terminada](images/61A-terminada-es.png)

Después de extraer una fuente, el texto de cada clip se traduce con el modelo local al idioma de la interfaz (cuando la fuente está en otro idioma). Se hace después y nunca para la extracción. Si una traducción falla, se queda el texto original.

## Clips seguros y clips dudosos

- **Los clips seguros se publican solos**: la voz se reconoce, la categoría se confirmó, los bordes están limpios, la transcripción es segura, el clip cabe en la duración máxima y no tiene ruido de fondo o se limpió.
- **Los dudosos quedan pendientes** en la Biblioteca, con el motivo (por ejemplo, voz dudosa, la categoría no está clara o demasiado largo), para que los apruebes, los arregles o los rechaces.
- **Los sonidos especiales** se publican solos solo cuando la fuente se respondió como una sola voz y el sonido es una risa o un grito. Los demás esperan, con el personaje que habla justo antes o después como propuesta.

Cuando la cola termina, **Ver en la Biblioteca** te lleva a los clips. Solo se exportan los clips publicados.

La extracción nunca cambia lo que ya aprobaste, editaste o rechazaste, y un clip rechazado nunca vuelve.

## Qué puede fallar

- **«Faltan modelos para extraer»**: instálalos en la página **Modelos**.
- **«El modelo de lenguaje no cabe en la memoria de la tarjeta gráfica»**: cierra otras aplicaciones, como un juego, o elige un modelo más pequeño en la página **Modelos**.
- **«Clipper necesita una tarjeta gráfica compatible para extraer»**: esta versión necesita una tarjeta gráfica NVIDIA. Consulta [Instalar](Instalar).
- **Las frases de un personaje no dan clips**: el personaje aún no se reconoce; dale al menos 3 referencias en [Voces](Voces).

*[English](Extraction)*
