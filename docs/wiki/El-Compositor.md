![Animación: pedir frases y montar una en el Compositor](images/demo-compositor-es.gif)

El Compositor hace **frases compuestas**: frases nuevas que un personaje nunca dijo enteras, montadas solo con trozos de lo que sí dijo en tus fuentes. Clipper puede componerlas solo al final de una extracción, o puedes pedirlas tú en la pestaña **Compositor** del proyecto. Todo pasa en tu equipo, con el modelo de lenguaje local.

![El Compositor con tres propuestas y el inventario del personaje](images/157C-composer-es.png)

## Qué es una frase compuesta

- Cada **pieza** de una frase compuesta es algo que el personaje dijo en una de tus fuentes. Clipper nunca pone en su boca una palabra que no dijo.
- La composición automática une partes de una misma escena que suenan parecido, de dos a cuatro. En el Compositor, las piezas son tramos cortados donde hay una pausa real antes y después, y pueden venir de cualquier fuente.
- Solo se usan las frases cuya voz Clipper reconoce con seguridad como del personaje, además de los clips que publicaste con ese personaje. Una frase con la voz dudosa se queda fuera, para que no acaben en su boca palabras de otro personaje.
- Una frase compuesta siempre va marcada como compuesta: **Compuesta** en la Biblioteca, `composed` en el catálogo exportado y `_compuesta` en el nombre del archivo.
- Llega a la Biblioteca como **dudosa** y nunca se publica sola. La escuchas y la apruebas o la rechazas como cualquier clip (consulta [La Biblioteca](La-Biblioteca)).

La primera vez que activas la composición, Clipper te recuerda que las frases compuestas no son cosas que la persona dijo: no las presentes como reales, y ten en cuenta que compartirlas puede ir contra la ley donde la persona tiene derechos sobre su voz. Las marcas te ayudan a distinguir las compuestas de las reales en tu propia Biblioteca y en lo que exportas; cualquiera puede quitarlas, así que no son una protección.

## Composición automática

Con la **Composición automática** activada, Clipper compone frases para cada personaje y cada categoría activa cuando termina de extraer los archivos del proyecto. Viene desactivada; actívala en [Ajustes](Ajustes), o solo para un proyecto en **Ajustes del proyecto**.

![La fila Frases compuestas después de los archivos en la pestaña Extracción](images/155A-composition-es.png)

- En la pestaña [Extracción](Extraccion), la fila **Frases compuestas** va después de los archivos, con sus etapas **Inventario**, **Proponer**, **Montar** y **A la Biblioteca**. Debajo, **Composición por personaje** muestra las palabras, los tramos cortables y las frases de cada personaje.
- Clipper busca frases de un personaje dichas en una misma escena, a menos de un minuto una de otra, y se queda con las parejas que suenan parecido en tono, altura, volumen y fondo. Las une de dos maneras: dos frases enteras con una pausa en medio, tan larga como las que hace ese personaje, o dos frases que comparten una palabra, pasando de una a otra dentro de ella.
- Una frase puede llevar hasta cuatro partes y también una palabra que el personaje dijo sola, como *Absolutely*, antes, después o en medio de sus frases. Todas las partes tienen que sonar parecido entre sí, no solo las que se tocan. Una frase hecha solo de palabras sueltas no se compone.
- El modelo de lenguaje lee las posibles frases y elige las que tienen sentido. Las de más de dos partes las lee dos veces, y solo quedan las que da por buenas las dos. De las mismas palabras en otro orden, se hace una. Cada una va a la categoría cuya descripción cumple o, si no cumple ninguna, a la que ya tenga una de las frases que la forman. Las que no encajan en ninguna, o no caben en la suya, no van a la Biblioteca: se quedan en el [inventario](#el-inventario) del Compositor.
- Al montarlas se quedan fuera las que se dijeron con mucho ruido detrás, las uniones que se notarían y las que, al volver a escucharlas, ya no dicen su texto.
- Hace hasta las **Frases por categoría** de Ajustes para cada personaje y categoría. Se descartan las frases casi iguales a otra.
- Un proyecto hecho de audios sueltos de una sola frase no tiene escenas, así que no recibe frases automáticas. En el Compositor puedes montarlas tú.
- Rechazar una frase compuesta deja libre su sitio, y Clipper compone otra para ese personaje y esa categoría.
- **Volver a componer**, en la fila **Frases compuestas**, quita las frases dudosas de la composición automática, también las que hizo una versión anterior de Clipper, y compone otras. En **De quién** eliges **Todos los personajes** o uno solo. Las aprobadas, las rechazadas, las que enviaste desde el Compositor y todos los clips reales se quedan. Puedes pedirlo cuando todos los archivos están extraídos, también mientras Clipper compone o en pausa; en pausa, se reanuda solo.
- **Ver el modelo**, en esa fila, muestra las frases que el modelo local leyó en esta sesión, con su nota, y por qué cada una se usó o se quedó fuera.

## Pedir frases

Abre la pestaña **Compositor** del proyecto. En **Pedir frases al modelo local**:

1. Elige el **Personaje**.
2. En **Qué quieres que diga**, describe la frase, por ejemplo un chiste o una forma de despedirse.
3. Pulsa **Proponer**.

![La consola en directo del modelo local mientras propone frases](images/168A-composer-live-es.png)

Mientras el modelo trabaja, el panel muestra su consola en directo: cada ronda, cada idea y frase que escribe, y el resultado o la nota de revisión de cada frase con su motivo, en inglés. Encima ves la ronda, el tiempo y cuántas frases buenas lleva.

Al terminar aparecen las **Propuestas**. Cada una muestra sus piezas subrayadas, la nota de 0 a 10 que le pone el propio modelo con su motivo, y cuántas piezas tiene. En cada propuesta:

- ▶ la reproduce.
- **Ajustar** la abre en el editor (más abajo).
- **A la Biblioteca** la guarda como dudosa y sin categoría: eliges la categoría al publicarla.

**Más** pide otras frases para la misma petición.

### Mientras se atiende una petición

![El encabezado del proyecto con una petición en pausa](images/composer-banner-paused-es.png)

Componer y extraer se turnan la tarjeta gráfica. Mientras **Proponer** trabaja, el encabezado del proyecto muestra la petición (por ejemplo «Componiendo · ronda 2 de 3») con **Pausar** o **Reanudar** y **Cancelar**, en todas las pestañas. Una extracción que estaba en marcha espera en pausa y sigue sola cuando termina la petición.

- **Pausar** detiene el modelo al momento y libera la tarjeta gráfica. **Reanudar** vuelve a pedir al modelo el paso que cortó; las rondas anteriores se conservan.
- **Cancelar** descarta la petición: no se propone ninguna frase.

## El editor

![El editor con dos piezas y una palabra que falta](images/158A-editor-es.png)

**Ajustar**, o **Escribir yo la frase** al pie del panel, abre el editor en lugar de las propuestas.

- **Frase**: cambia el texto, o escribe el tuyo, y pulsa **Montar**. Clipper lo corta en tramos que el personaje dijo entre pausas.
- **Piezas** muestra cada pieza con su fuente y su momento. Las flechas cambian de toma: cuando el personaje dijo las mismas palabras en varios sitios, cada sitio es una toma, la más limpia primero, con su porcentaje de **Limpieza**. ▶ escucha la pieza sola.
- **Recambios** muestra las demás tomas de una pieza con su nota; **Usar** encaja una en su sitio.
- Una palabra que el personaje no dijo entre pausas se marca en rojo, y la frase no se puede guardar mientras esté. Cámbiala, búscala en el inventario o, si el personaje sí la dijo dentro de un tramo más largo, pulsa **Usar** en uno de los tramos que aparecen debajo: el tramo ocupa el lugar de esas palabras.
- **Escuchar** reproduce la frase entera y **A la Biblioteca** la guarda como dudosa y sin categoría. **Volver a las propuestas** regresa a la lista.

### Bordes

![Arrastrar los bordes de una pieza sobre su forma de onda](images/162C-edges-es.png)

**Bordes**, en una pieza, abre su forma de onda, al estilo del editor de clips de la Biblioteca, con **Clip** y **Con contexto**. Arrastra los bordes azules: al soltar, la frase se vuelve a montar.

- Un borde se mueve **hacia dentro** con libertad, mientras a la pieza le quede un poco de audio.
- En **Con contexto**, un borde se mueve **hacia fuera** como mucho 0,5 s más allá del borde propio de la pieza, para que no se cuele otra frase.
- **Restablecer** devuelve los bordes a su sitio.

## El inventario

![El inventario con sus pestañas Frases y Palabras](images/169A-inventory-es.png)

El panel de la derecha, o el de debajo en una ventana estrecha (**Colocación** lo cambia), es el inventario del personaje: solo lo que se puede montar, en frases enteras, tramos y, con la composición automática, frases unidas.

- **Frases** muestra todos los tramos, con ▶ y **+** para añadirlo a la frase donde está el cursor. Ordénalos por **más cortas primero**, **más largas** o **A–Z**.
- Con la composición automática activada, en **Frases** están también las **unidas**: de dos a cuatro partes que el personaje dijo en una misma escena, juntas con una pausa o dentro de una palabra. Una marca debajo dice cómo está hecha cada unión, y **unidas primero** las pone arriba. Son las de la Biblioteca, menos las que rechaces, y las que suenan bien pero no encajaban en ninguna categoría.
- Una unida se añade con **+** como cualquier otra y suena entera, tal como se hizo: no tiene otras tomas ni bordes. **Proponer** no las usa.
- **Palabras** muestra las palabras cortadas entre pausas; un clic añade una a la frase.
- La búsqueda filtra la pestaña que se ve.
- **Mostrar también las N palabras que solo dijo en habla seguida**, al pie, añade atenuadas las palabras que el personaje solo dijo dentro del habla seguida. No se pueden usar solas.

![Las frases unidas del inventario, con la marca que dice cómo se unió cada una](images/D319-inventory-es.png)

![La pestaña Palabras agrupada por tipo](images/171A-words-by-kind-es.png)

En **Palabras**, las palabras se agrupan por tipo: **Nombres**, **Verbos**, **Adjetivos**, **Pronombres** y **Otras**, cada uno con su número y su color. El modelo local las ordena la primera vez que abres la pestaña, leyendo cada palabra en una frase en la que el personaje la dijo; después solo ordena las nuevas. Mientras el proyecto está extrayendo, las palabras se quedan en una sola lista hasta que no se esté extrayendo.

## Conviene saber

- Nada sale de tu equipo: el modelo, el inventario y el montaje son locales.
- Un personaje aparece en el Compositor cuando tiene palabras dichas con voz segura. Extrae primero los archivos del proyecto.
- El Compositor necesita el modelo de lenguaje local; elige o descarga uno en la página **Modelos**.
- Las frases compuestas solo se exportan después de publicarlas, como cualquier clip (consulta [Exportar](Exportar)).

*[English](The-Compositor)*
