La Biblioteca es donde viven todos los clips de un proyecto. Los clips que pasan todas las comprobaciones se publican solos; los dudosos esperan ahí como pendientes hasta que los mires. Los revisas, corriges y apruebas en la misma pestaña: no hay una pantalla de revisión aparte. Abre un proyecto y elige la pestaña **Biblioteca**.

![Animación: revisar clips en la Biblioteca](images/demo-biblioteca-es.gif)

## Pendientes, publicados y rechazados

Cada clip tiene un estado:

- **Publicado**: listo para exportar. Pasó todas las comprobaciones, o lo aprobaste o editaste tú.
- **Pendiente**: te espera. La columna **Estado** de la tabla dice por qué, por ejemplo «Voz dudosa», «La categoría no está clara», «Bordes dudosos» o «Sonido: falta saber de quién es».
- **Rechazado**: lo rechazaste. Nunca se exporta ni vuelve con una extracción posterior, pero puedes recuperarlo.

Solo se exportan los clips publicados (consulta [Exportar](Exportar)).

## Filtros y búsqueda

Encima de la tabla:

- **Todos**, **Publicados**, **Pendientes** y **Rechazados**, cada uno con su número.
- **Todos los personajes** y **Todas las categorías**, para quedarte con un personaje o una categoría.
- **Frases y sonidos**, **Frases** o **Sonidos especiales**.
- **Buscar en el texto o la traducción**: encuentra un clip por sus palabras, sin importar mayúsculas ni tildes.

El separador entre la tabla y el editor se arrastra hacia los dos lados, para ensanchar uno u otro. Su posición se guarda.

## El editor de clips

![La Biblioteca con un clip pendiente abierto en el editor](images/71A-editor-pendiente-es.png)

Elige un clip en la tabla y el editor de la derecha lo muestra: su texto, su fuente y su momento, su duración, el modelo que lo clasificó, su forma de onda, su personaje y su categoría, y **CÓMO SE DECIDIÓ**, las comprobaciones que pasó o no.

### Escuchar con contexto

1. Pulsa **Escuchar** para oír el clip.
2. Pulsa **Con contexto** para ver y oír lo que hay antes y después: 5 s a cada lado.
3. Usa **‹** y **›** (**Añadir 5 s antes** / **Añadir 5 s después**) para ver más, hasta 30 s alrededor del clip.

### Recortar

Arrastra los bordes azules de la forma de onda para acortar el clip. En **Con contexto** también puedes alargarlo hacia el audio de alrededor, siempre que no pase de la duración máxima que fijas en [Ajustes](Ajustes).

![Recortar un clip con su contexto](images/72-recortar-con-contexto-es.png)

### Dividir

1. Pon el cursor donde quieras el corte y pulsa **Dividir aquí**. Aparece una marca de corte.
2. Arrastra una marca para moverla o haz clic derecho sobre ella para quitarla. **Quitar los cortes** las quita todas.
3. Cada fragmento tiene su propia fila con su personaje y su categoría.
4. Pulsa **Aprobar los N fragmentos** para guardarlos como clips separados.

### Unir

**Unir con el siguiente** une el clip con el siguiente de la misma fuente. Solo funciona si el siguiente empieza 1,5 s después como mucho, es del mismo personaje, es del mismo tipo (dos frases o dos sonidos) y juntos no pasan de la duración máxima. Si no se pueden unir, el botón aparece desactivado y te dice por qué. **Volver a separar** deshace la unión antes de guardarla.

### Cambiar el personaje o la categoría

Usa las listas **Personaje** y **Categoría**. Un clip necesita los dos para aprobarse; en un sonido del que aún no se sabe de quién es, el editor te pide que elijas de quién es.

### Aprobar, saltar o rechazar

- **Aprobar y siguiente** publica el clip con tus cambios y pasa al siguiente.
- **Saltar** lo deja pendiente y sigue.
- **Rechazar** lo manda a **Rechazados**. Los cambios sin guardar de ese clip se pierden.
- En un clip publicado, **Guardar cambios** guarda lo que has editado.

Lo que editas en un clip pendiente es un borrador hasta que lo apruebas. Si sales del clip, del proyecto o de Clipper con un borrador, Clipper te pregunta si quieres descartarlo. Si falla al guardar, tus cambios se quedan, con **Reintentar** y **Descartar los cambios**.

Guardar un recorte o una división de un clip al que se le limpió el ruido de fondo puede tardar unos segundos, porque el ruido se vuelve a limpiar en la tarjeta gráfica.

### Deshacer

**Deshacer** (con el número de pasos) revierte el último cambio guardado de ese clip, de uno en uno. También funciona después de cerrar y volver a abrir Clipper; el historial se guarda 7 días.

## Recuperar clips rechazados

![Un clip rechazado con su botón Recuperar](images/73-rechazados-es.png)

1. Elige **Rechazados**.
2. Elige el clip.
3. Pulsa **Recuperar**. Vuelve a estar pendiente y puedes aprobarlo.

## Reclasificar los pendientes tras cambiar de modelo

Si cambias el modelo de lenguaje activo en **Modelos**, o editas el texto de una categoría, algunos pendientes se clasificaron con el anterior. La Biblioteca muestra entonces un aviso con **Reclasificar**. También puedes usar el botón **⋯** del proyecto (**Más acciones**) con la Biblioteca abierta y elegir **Reclasificar los pendientes…**.

Al reclasificar, cada clip conserva sus bordes y su personaje y se le pregunta de nuevo al modelo activo. Los que ahora se confirman se publican solos; los demás siguen pendientes con su nuevo motivo. Los clips que revisaste no se tocan. Solo se hace en el proyecto abierto.

## Volver a extraer toda la Biblioteca

Para rehacer todos los clips de un proyecto, por ejemplo con un modelo nuevo, usa **⋯** > **Volver a extraer toda la Biblioteca…**. La confirmación siempre ofrece dos opciones:

- **Conservar lo que revisaste**: los clips que aprobaste, editaste o rechazaste se quedan como están; solo se rehacen los automáticos.
- **Borrar todo**: se borran todos los clips con su audio, también los que revisaste, y las fuentes se extraen de nuevo. No se puede deshacer.

Pulsa **Volver a extraer** para empezar. Clipper primero carga el modelo de lenguaje para comprobar que funciona; si no se puede cargar, te dice por qué y no se borra nada. El avance se ve en la pestaña [Extracción](Extraccion).

## Consejos

- Una extracción o una reclasificación nunca cambia lo que aprobaste, editaste o rechazaste.
- Un clip rechazado sigue rechazado aunque vuelvas a extraer su fuente.
- Tus correcciones no entrenan a Clipper.

*[English](The-Library)*
