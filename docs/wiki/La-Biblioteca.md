La Biblioteca es donde viven todos los clips de un proyecto. Los clips que pasan todas las comprobaciones se publican solos; los dudosos esperan ahí hasta que los mires. Los revisas, corriges y apruebas en la misma pestaña: no hay una pantalla de revisión aparte. Abre un proyecto y elige la pestaña **Biblioteca**.

![Animación: revisar clips en la Biblioteca](images/demo-biblioteca-es.gif)

## Dudosos, publicados y rechazados

Cada clip tiene un estado:

- **Publicado**: listo para exportar. Pasó todas las comprobaciones, o lo aprobaste o editaste tú.
- **Dudoso** (**● Dudoso**): te espera. La columna **Estado** de la tabla dice por qué, por ejemplo «Voz dudosa», «La categoría no está clara», «Bordes dudosos» o «Sonido: falta saber de quién es».
- **Rechazado**: lo rechazaste. Nunca se exporta ni vuelve con una extracción posterior, pero puedes recuperarlo, o borrarlo del todo.

Solo se exportan los clips publicados (consulta [Exportar](Exportar)).

## Filtros y búsqueda

Encima de la tabla:

- **Todos**, **Publicados**, **Dudosos**, **Rechazados** y **Compuestas**, cada uno con su número. **Compuestas** muestra solo las frases compuestas (consulta [El Compositor](El-Compositor)).
- **Todos los personajes** y **Todas las categorías**, para quedarte con un personaje o una categoría.
- **Frases y sonidos**, **Frases** o **Sonidos especiales**.
- **Todos los motivos** muestra los motivos que tienen los clips dudosos, como «Voz dudosa» o «La categoría no está clara», y deja los clips con el que elijas. Un clip puede tener varios motivos; la columna **Estado** muestra el primero.
- **Buscar en el texto o la traducción**: encuentra un clip por sus palabras, sin importar mayúsculas ni tildes.

Debajo del editor, **Publicados por categoría** muestra cuántos clips publicados tiene cada categoría activa: los que llevaría un `.cvo`. Con **Todos los personajes** los suma todos; si eliges un personaje, cuenta los suyos. Haz clic en una categoría para ver solo sus clips; en **Todas las categorías** vuelves a verlos todos.

El separador entre la tabla y el editor se arrastra hacia los dos lados, para ensanchar uno u otro. Su posición se guarda.

## Ordenar la tabla

![La Biblioteca ordenada por una columna, con su flecha](images/227A-library-order-es.png)

Haz clic en la cabecera de una columna (**Clip**, **Personaje**, **Categoría** o **Estado**) para ordenar la tabla por ella: un clic la ordena de la A a la Z, otro de la Z a la A, y un tercero vuelve a **Más recientes primero**, el orden de siempre, con lo último que se extrajo arriba. La columna que ordena lleva una flecha, y al pasar el ratón por una cabecera se ve qué hará el siguiente clic.

- **Clip** ordena por las palabras del clip, sin importar mayúsculas, tildes ni los signos del principio, como «¡» o «¿». Los sonidos sin palabras van detrás.
- **Personaje** y **Categoría** ordenan por el nombre. Los clips sin personaje o sin categoría van siempre al final.
- **Estado** pone primero los dudosos, juntos por su motivo, y luego los publicados; el segundo clic pone primero los publicados.

El orden se aplica a lo que muestran los filtros y se queda al cambiarlos o al buscar. Cada proyecto guarda el suyo, también al cerrar Clipper, y en el navegador se ve el mismo. Si un cambio mueve un clip, por ejemplo al aprobarlo con la tabla ordenada por **Estado**, el clip pasa a su sitio y **Aprobar y siguiente** sigue con el que estaba debajo.

## Clips y Cobertura

**Clips**, arriba a la izquierda, es la tabla que describe esta página. **Cobertura** muestra en cambio qué categorías tiene cada personaje.

![La vista Cobertura con los clips de una celda](images/156B-coverage-es.png)

- Cada fila es una categoría y cada columna un personaje.
- Cada celda dice, por ejemplo, «9 +4 +38»: los clips reales publicados del personaje en esa categoría, **+** sus clips reales dudosos (en ámbar) y **+** sus frases compuestas dudosas (en violeta). La leyenda de arriba dice lo mismo.
- Pulsa una celda para ver sus clips a la derecha, todos menos los rechazados. Una frase compuesta se puede aprobar o rechazar ahí mismo; un clip real dudoso se revisa en **Clips**.

## El editor de clips

![La Biblioteca con un clip abierto en el editor](images/71A-library-es.png)

Elige un clip en la tabla y el editor de la derecha lo muestra: su texto, su fuente y su momento, su duración, el modelo que lo clasificó, su forma de onda, su personaje y su categoría, y **CÓMO SE DECIDIÓ**, las comprobaciones que pasó o no.

Si el proyecto iguala el volumen de los clips (consulta [Ajustes](Ajustes)), una etiqueta azul dice cuánto se sube o se baja el clip, por ejemplo «Volumen igualado · +21 dB». Lo oyes así, también con contexto, y así se exporta. Si en Ajustes se iguala también el tono, el clip se oye y se exporta con el tono igualado; con contexto, con el de la fuente.

Debajo de las comprobaciones, una frase muestra también las razones del propio modelo local, en inglés tal como las escribió: **Modelo: «…»**, por qué eligió la categoría, y **Comprobación: «…»**, lo que dijo su comprobación de esa categoría. Los clips que se clasificaron antes de que Clipper guardara estas razones dicen «Sin razón guardada: se clasificó antes de esta versión»; las reciben cuando los reclasificas o los vuelves a extraer. Si eliges otra categoría a mano, las razones dejan de mostrarse, porque explican la elección del modelo.

### Escuchar con contexto

1. Pulsa **Escuchar** para oír el clip. Si antes haces clic en la forma de onda, empieza en ese punto. Cuando termina o lo paras, el cursor vuelve al inicio del recorte, y la vez siguiente empieza desde ahí.
2. Pulsa **Con contexto** para ver y oír lo que hay antes y después: 5 s a cada lado. Si al clip se le limpió el ruido de fondo, lo oyes limpio también con su contexto, igual que se guardará.
3. Usa **‹** y **›** (**Añadir 5 s antes** / **Añadir 5 s después**) para ver más, hasta 30 s alrededor del clip.

### Recortar

Arrastra los bordes azules de la forma de onda para acortar el clip. En **Con contexto** también puedes alargarlo hacia el audio de alrededor, siempre que no pase de la duración máxima que fijas en [Ajustes](Ajustes). El cursor de reproducción acompaña al borde, así que **Escuchar** reproduce el clip tal como lo has dejado, y limpio si se le limpió el ruido. Un clic sobre un borde, sin arrastrarlo, pone ahí el cursor sin recortar nada: así lo llevas justo al inicio del recorte. El borde solo se mueve cuando arrastras.

![Recortar un clip con su contexto](images/72-context-es.png)

### Dividir

1. Pon el cursor donde quieras el corte y pulsa **Dividir aquí**. Aparece una marca de corte. Si escuchas antes de cortar, el cursor vuelve al inicio del recorte: haz clic otra vez donde quieras el corte.
2. Arrastra una marca para moverla o haz clic derecho sobre ella para quitarla. Un clic sobre una marca, sin arrastrarla, pone ahí el cursor. **Quitar los cortes** las quita todas.
3. Cada fragmento tiene su propia fila con su personaje y su categoría.
4. Pulsa **Aprobar los N fragmentos** para guardarlos como clips separados.

### Unir

**Unir con el siguiente** une el clip con el siguiente de la misma fuente. Solo funciona si el siguiente empieza 1,5 s después como mucho, es del mismo personaje, es del mismo tipo (dos frases o dos sonidos) y juntos no pasan de la duración máxima. Si no se pueden unir, el botón aparece desactivado y te dice por qué. **Volver a separar** deshace la unión antes de guardarla.

### Cambiar el personaje o la categoría

Usa las listas **Personaje** y **Categoría**. Un clip necesita los dos para aprobarse; en un sonido del que aún no se sabe de quién es, el editor te pide que elijas de quién es.

### Aprobar, saltar o rechazar

Los botones están justo debajo del personaje y la categoría:

- **Aprobar y siguiente** publica el clip con tus cambios y pasa al siguiente.
- **Saltar** lo deja dudoso y sigue.
- **Rechazar** lo manda a **Rechazados**. Los cambios sin guardar de ese clip se pierden.
- En un clip publicado, **Guardar cambios** guarda lo que has editado.

Lo que editas en un clip dudoso es un borrador hasta que lo apruebas. Si sales del clip, del proyecto o de Clipper con un borrador, Clipper te pregunta si quieres descartarlo. Si falla al guardar, tus cambios se quedan, con **Reintentar** y **Descartar los cambios**.

Al guardar un recorte o una división de un clip al que se le limpió el ruido de fondo, el ruido se vuelve a limpiar en la tarjeta gráfica. Clipper prepara la limpieza en cuanto muestras un clip limpio, así que guardar suele tardar menos de medio segundo; solo justo después de abrir Clipper puede tardar unos segundos más.

### Deshacer

**Deshacer** (con el número de pasos) revierte el último cambio guardado de ese clip, de uno en uno. También funciona después de cerrar y volver a abrir Clipper; el historial se guarda 7 días.

## Frases compuestas

![Una frase compuesta abierta en el editor, con sus piezas y sus bordes](images/156A-composed-es.png)

Una frase compuesta lleva la marca **Compuesta** en la tabla y llega como dudosa, con el motivo «Compuesta: escúchala antes de publicarla». Su editor muestra:

- **Frase compuesta · N piezas**, y si la propuso el modelo, se pidió en el Compositor o se escribió allí.
- Cada pieza con su fuente, su momento y la frase de la que se cortó. En las que salen del Compositor, las flechas (**Toma anterior** / **Toma siguiente**) cambian de toma, la más limpia primero. ▶ escucha la pieza sola.
- En una frase de la composición automática, cada pieza después de la primera dice cómo se unió: con una pausa, o dentro de una palabra. Todas son de la misma escena, así que no tienen otras tomas ni bordes que arrastrar.
- **Bordes**, en una pieza de las demás, para arrastrar sus bordes sobre la forma de onda, como en el Compositor: hacia dentro con libertad, hacia fuera como mucho 0,5 s en **Con contexto**. Al soltar, la frase se vuelve a montar.
- Un recordatorio de que el personaje nunca dijo la frase entera y de que se exporta con `composed` en el catálogo y `_compuesta` en el nombre.
- **Categoría**: una frase enviada desde el Compositor no tiene («Compuesta: elige su categoría al publicarla»); elige una antes de **Aprobar y siguiente**.
- **Ajustar en el Compositor** la abre en el editor del Compositor.

Aprobar y rechazar funcionan como en cualquier clip. Consulta [El Compositor](El-Compositor).

## Recuperar clips rechazados

![Un clip rechazado con su botón Recuperar](images/73-rejected-es.png)

1. Elige **Rechazados**.
2. Elige el clip.
3. Pulsa **Recuperar**. Vuelve a estar dudoso y puedes aprobarlo.

## Borrar clips rechazados

Un clip que no quieres ni entre los rechazados se borra del todo. Solo se borran los rechazados: así ninguno se va sin que lo hayas decidido dos veces.

- Uno solo: ábrelo en **Rechazados** y pulsa **Borrar**, al lado de **Recuperar**.
- Todos a la vez: con el filtro **Rechazados** puesto, el botón de la derecha de la barra borra los que se ven. Si has filtrado por un personaje o una categoría, o has buscado algo, solo esos.

Clipper pregunta antes cuántos son. Su audio va a la Papelera, pero en Clipper no se puede deshacer, y volver a extraer la fuente no los trae otra vez. Lo que ya habías exportado se queda en su carpeta hasta la próxima exportación.

## Reclasificar los dudosos tras cambiar de modelo

Si cambias el modelo de lenguaje activo en **Modelos**, o editas el texto de una categoría, algunos dudosos se clasificaron con el anterior. La Biblioteca muestra entonces un aviso con **Reclasificar**. También puedes usar el botón **⋯** del proyecto (**Más acciones**) con la Biblioteca abierta y elegir **Reclasificar los dudosos…**.

Al reclasificar, cada clip conserva sus bordes y su personaje y se le pregunta de nuevo al modelo activo. Los que ahora se confirman se publican solos; los demás siguen dudosos con su nuevo motivo. Los clips que revisaste no se tocan. Solo se hace en el proyecto abierto.

## Volver a extraer toda la Biblioteca

Para rehacer todos los clips de un proyecto, por ejemplo con un modelo nuevo, usa **⋯** > **Volver a extraer toda la Biblioteca…**. En **De quién** elige **Todos los personajes** o uno solo. La confirmación ofrece tres opciones:

- **Conservar lo que revisaste**: los clips que aprobaste, editaste o rechazaste se quedan como están; solo se rehacen los automáticos.
- **Solo volver a cortar**: no se extrae nada. Cada clip se queda con su texto, su categoría y tu decisión, y solo se ajusta dónde empieza y dónde acaba, siguiendo la voz. Sirve para los clips extraídos con la versión 1.2.0 o una anterior, que se cortaban a una distancia fija de las palabras. No cambian los que cortaste, dividiste o uniste a mano, los rechazados, los sonidos ni las frases compuestas. El corte que tenían no se guarda.
- **Borrar todo**: se borran todos los clips con su audio, también los que revisaste, y las fuentes se extraen de nuevo. No se puede deshacer. Empieza de cero, así que pueden volver a salir también los clips que habías borrado.

**Borrar todo** es solo para todos los personajes. Si conservas lo que revisaste de uno solo, sus frases se vuelven a extraer en todas las fuentes, también las que ahora se reconocen como suyas después de confirmar más de su voz, y se sustituyen sus clips automáticos. Los clips de los demás personajes y las frases compuestas no se tocan.

Pulsa **Volver a extraer**, o **Volver a cortar**, para empezar. Para extraer, Clipper primero carga el modelo de lenguaje para comprobar que funciona; si no se puede cargar, te dice por qué y no se borra nada. El avance se ve en la pestaña [Extracción](Extraccion).

## En una ventana estrecha o vertical

En una ventana más alta que ancha, como un monitor girado, la tabla va arriba a todo el ancho y el editor debajo; arrastra la línea entre los dos para dar más alto a uno u otro, y Clipper lo recuerda. Si la ventana es demasiado estrecha para tener el editor al lado pero más ancha que alta, la lista y el clip se ven de uno en uno: pulsa un clip para abrirlo en toda la página, y **Volver a la lista**, **Anterior** y **Siguiente** te llevan de vuelta o al clip de al lado. En una tabla estrecha, el estado de cada clip aparece bajo su texto, y en una ventana baja la página del proyecto entera se desplaza para que la lista siga enseñando clips.

**Colocación**, al final de la fila de pestañas, elige cómo se colocan los dos paneles: **Según la ventana**, **Una al lado de otra** o **Una encima de otra**, y si va **La lista primero** o **El clip primero**. Clipper lo recuerda para esta página; donde no caben uno al lado del otro, van uno encima del otro.

## Consejos

- Una extracción, una reclasificación o una composición nunca cambia lo que aprobaste, editaste o rechazaste.
- Un clip rechazado sigue rechazado aunque vuelvas a extraer su fuente.
- Tus correcciones no entrenan a Clipper.

*[English](The-Library)*
