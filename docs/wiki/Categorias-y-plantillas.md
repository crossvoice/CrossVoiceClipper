Las categorías dicen qué busca Clipper en tus fuentes: un tipo de frase («sígueme», «gracias») o un tipo de sonido (una risa, un grito). Las categorías viven en **plantillas**, que gestionas una sola vez en la página **Categorías** y usas en cualquier proyecto.

![Animación: plantillas y categorías](images/demo-categorias-es.gif)

## Plantillas

![La página Categorías y plantillas](images/31A-categories-es.png)

Una plantilla es una lista de categorías con nombre. Cada proyecto usa una plantilla, elegida al crearlo.

Clipper trae dos plantillas, marcadas **De serie**:

- **Game communication**: 18 avisos y sonidos cortos de juego, como yes, no, help, sorry y laugh, además de cry, scream y effort.
- **Squire Boy**: 29 categorías, los comandos del Profile Squire Boy de CrossVoice Overlay (sus comandos Personal, Tactical y Emote, más Battlecry), con Scream y Effort.

Las plantillas de serie se editan, pero no se renombran ni se eliminan. Para hacer una tuya, pulsa **Nueva plantilla** y empieza **Vacía** o como **Copia de otra plantilla**, o usa **Duplicar** en la plantilla que estás viendo. También puedes darle una lista a [el asistente](El-asistente), que te hace el borrador de la plantilla entera, o pedirle que la [busque en una wiki](El-asistente#una-plantilla-desde-una-wiki). Tus plantillas se marcan como **Tuya**, y su menú **...** te deja renombrarlas o eliminarlas.

Si una versión posterior de Clipper trae una versión nueva de una plantilla de serie que has editado, eliges **Usar la de Clipper** (sustituye tus cambios, también en los proyectos que la usan) o **Mantener la mía**.

## Categorías

Selecciona una categoría para editarla. Cada cambio se guarda al escribir y llega al momento a todos los proyectos que usan la plantilla.

- **Nombre**: también es el nombre que llevan los clips al exportarlos (mira más abajo).
- **Tipo**:
  - **Frase**: una frase hablada.
  - **Sonido especial**: eliges cuáles: risas, gritos, llantos y quejidos, suspiros y esfuerzos.
  - **Frase o sonido**: cualquiera de las dos cosas.
- **Qué busca**: la intención de la frase, en una o dos oraciones.
- **Ejemplos**: frases que sí entran (**+ Añadir ejemplo**).
- **No incluye**: lo que no entra. Descríbelo con palabras normales, sin nombrar otras categorías.

Puedes escribir los textos en tu idioma. El modelo local de Clipper los traduce al inglés para clasificar; esa traducción nunca se muestra.

**Añadir categoría** añade una a la plantilla; **Quitar de la plantilla** la quita. Quitarla pide confirmación y no se puede deshacer: los proyectos que usan la plantilla dejan de buscar esa categoría.

## Sugerencias

![Una categoría nueva con la lista de sugerencias](images/31A-new-category-es.png)

Una categoría nueva, que aún no tiene definición, muestra **Sugerencias**: 50 categorías ya hechas en seis grupos, con sus textos en español e inglés. Busca o filtra por grupo y pulsa **Usar** para rellenar la categoría con una. **Deshacer** la devuelve como estaba. Una sugerencia que la plantilla ya tiene no se ofrece.

## Una categoría que ocupa varias oraciones

Normalmente cada clip es una oración. Marca **Puede ocupar varias oraciones** para citas y frases largas: las oraciones seguidas del mismo personaje con pausas cortas se clasifican juntas, siempre dentro de la duración máxima de un clip.

## Activar y desactivar categorías en un proyecto

En **Ajustes del proyecto**, en **CATEGORÍAS**, cada categoría de su plantilla tiene un interruptor. Desactiva las que no quieras en este proyecto; al menos una queda activa. Pasa el ratón por una categoría para ver qué busca. **Activar todas** las vuelve a activar todas.

Una categoría que añadas después a la plantilla empieza activa en todos los proyectos que la usan. Las categorías en sí solo se crean y se editan en la página **Categorías**.

## Cambiar la plantilla de un proyecto

1. Abre **Ajustes del proyecto**.
2. En **PLANTILLA**, pulsa **Cambiar plantilla**.
3. Elige la plantilla nueva; la ventana te explica qué hace el cambio.
4. Pulsa **Cambiar plantilla**.

Después del cambio, todas las categorías de la plantilla nueva quedan activas; desactiva las que no quieras. Si se elimina la plantilla de un proyecto, el proyecto conserva sus fuentes y ajustes, y le eliges otra plantilla en **Ajustes del proyecto**.

Los clips ya extraídos conservan su categoría. Para buscar las categorías nuevas en una fuente, usa **Volver a extraer** en [Extracción](Extraccion).

## Los nombres pasan a ser los nombres de exportación

El nombre de una categoría nunca se traduce, porque es el nombre que llevan los clips fuera de Clipper:

- En los archivos de audio, forma parte del nombre de cada archivo: `Personaje_categoriaN_texto.ext`, con las palabras de un nombre juntas y sin tildes, por ejemplo `SenorNu_FollowMe3_follow_me.wav`.
- En un Profile de CrossVoice Overlay (`.cvo`), cada categoría activa del proyecto se convierte en una Voiceline con ese nombre, y sus clips son sus variantes.

Elige nombres que quieras ver en tu soundboard. Consulta [Exportar](Exportar).

Cuando las plantillas digan lo que quieres, [crea tu primer proyecto](Tu-primer-proyecto).

*[English](Categories-and-templates)*
