Respuestas cortas a las preguntas más habituales.

## ¿Qué tarjetas gráficas funcionan?

Solo tarjetas NVIDIA, en esta versión. Clipper hace todo su trabajo en la tarjeta gráfica y nunca recurre al procesador.

- **Recomendada:** una GeForce RTX 3070 o superior.
- **Funciona con un aviso:** las tarjetas más antiguas de la serie GeForce GTX 16 o RTX 20 en adelante, y las que tienen menos de 8 GB de memoria. Clipper muestra «por debajo del mínimo»; puede ir más lento o quedarse sin memoria de GPU. Consulta [Primer inicio](Primer-inicio).
- **No funciona:** las tarjetas NVIDIA anteriores (serie GeForce GTX 10 y anteriores).

Mantén al día el controlador de NVIDIA.

## ¿Funciona con gráficas AMD o Intel, o en un Mac?

- **AMD:** todavía no; está previsto para una versión posterior.
- **Gráficas Intel:** no son compatibles.
- **macOS:** no es compatible. Clipper funciona en Windows 10 y 11 y en Ubuntu 24.04 y 26.04.

## ¿Sale algo de mi equipo?

El audio, las transcripciones, los perfiles de voz y los clips nunca salen de él. Clipper no envía informes de errores. Sus únicos contactos con la red son:

- la descarga del motor, los modelos y las herramientas en el [primer inicio](Primer-inicio), y la de otro modelo de lenguaje si lo eliges después, desde sus servidores públicos;
- una comprobación anónima de si hay una versión nueva en GitHub, una vez en cada inicio;
- los enlaces de YouTube o Twitch que añades tú, que descarga a tu equipo;
- la actualización de la herramienta que descarga esos enlaces (yt-dlp): solo cuando usas un enlace, y una vez al día como mucho, o una por hora si un enlace falla;
- las páginas y búsquedas para una [plantilla del asistente](El-asistente#una-plantilla-desde-una-wiki) o una pregunta sobre la serie, el juego, sus personajes o sus actores, con el permiso de **Internet, para buscar en wikis y páginas** que elijas: primero en wikis, y en las guías de Steam y otras páginas solo si se lo dejas; nunca en sitios cuyas normas no dejan leer a un programa, sin claves ni cuentas, con las palabras de la búsqueda (sacadas de tus mensajes en esa conversación y de las páginas que lee), el título o la dirección de la página y nada de tus proyectos, salvo lo que escribas tú;
- la página de Clipper en GitHub (sus versiones y sus incidencias), cuando le preguntas al asistente por ellas y con ese mismo permiso. No lleva ninguna palabra tuya.

El modelo de lenguaje que clasifica los clips, propone frases y mueve [el asistente](El-asistente) funciona en tu equipo: lo que le escribes no sale de él, salvo las palabras que use cuando busca en internet.

Cuando quieras informar de un problema, «Informar en GitHub» copia el diagnóstico, con los nombres y las rutas sustituidos y nunca audio ni transcripciones, para que tú lo pegues en una incidencia de GitHub. Consulta [Problemas e informes](Problemas-e-informes).

## ¿Las frases compuestas van marcadas y se hacen en mi equipo?

Sí a las dos cosas. Una frase compuesta se monta solo con tramos de palabras que el personaje dijo de verdad entre pausas, y siempre va marcada: **Compuesta** en la Biblioteca, `composed` en el catálogo y `_compuesta` en el nombre del archivo. Llega como dudosa y nunca se publica sola. La propone el modelo de lenguaje local en tu equipo; no se envía nada a ningún sitio. No presentes las frases compuestas como cosas que la persona dijo. Consulta [El Compositor](El-Compositor).

## ¿En qué idiomas está la interfaz?

En 30: español e inglés, escritos a mano, y otros 28 traducidos por un modelo de lenguaje, que lo dicen bajo la lista. El primer inicio toma el primero de los idiomas de tu sistema que Clipper tiene (o de los de tu navegador) y puedes cambiarlo cuando quieras en [Ajustes](Ajustes). El texto de cada clip se traduce a ese mismo idioma.

## ¿Qué pasa en una ventana estrecha o en una pantalla vertical?

Por debajo de 1150 píxeles de ancho, la barra de la izquierda muestra solo sus iconos, y el nombre de cada sección aparece al dejar el ratón encima; las pestañas del proyecto que no caben van a **Más**. La ventana puede estrecharse hasta 720 × 600. El programa de escritorio vuelve a abrirse con el tamaño, la posición y el monitor que tenía, y maximizado si no cabe.

Las páginas con dos paneles (Resumen, Fuentes con un archivo abierto, Voces, Extracción antes de empezar, la Biblioteca, el Compositor, Exportación y Categorías) los ponen uno encima del otro cuando no caben al lado; con **Colocación**, al final de la fila de pestañas o junto a **Nueva plantilla**, eliges cómo van y cuál va primero. Las tablas pasan a filas, cada control de **Ajustes** va bajo su texto y ningún diálogo es más ancho que la ventana. En una ventana baja, la página del proyecto entera se desplaza. Consulta [La Biblioteca](La-Biblioteca), [Voces](Voces) y [Exportar](Exportar).

## ¿Necesito CrossVoice Overlay?

No. Clipper exporta Profiles de [CrossVoice Overlay](https://over9th.com/crossvoice/) (`.cvo`) si usas Overlay, pero también exporta archivos de audio normales (WAV, FLAC, Opus, MP3, OGG Vorbis, AAC) con un catálogo JSON y CSV que puede usar cualquier otra aplicación. Consulta [Exportar](Exportar).

## ¿Puedo usarlo sin conexión?

Sí, una vez que el primer inicio ha descargado y comprobado el motor y los modelos. A partir de ahí, los archivos y las carpetas de tu equipo se procesan sin conexión. Solo necesitas internet para añadir enlaces de YouTube o Twitch, para descargar otro modelo de lenguaje, para la comprobación de versiones y para lo que el asistente busca en internet: una plantilla de una wiki, que sin conexión puedes pegarle, o un dato de la serie.

## ¿Dónde están mis clips?

- **En la biblioteca:** la carpeta que elegiste en el primer inicio (puedes cambiarla en [Ajustes](Ajustes)). Cada proyecto tiene su propia subcarpeta con sus fuentes, los clips maestros en WAV y su catálogo. Dentro de Clipper los ves en la pestaña «Biblioteca» del proyecto.
- **Archivos exportados:** en la carpeta de exportación de [Ajustes](Ajustes), con una carpeta por proyecto y otra por perfil de exportación. Mientras no la cambies, es `CrossVoice Clipper\Exportaciones` dentro de tu carpeta Documentos.

Desinstalar Clipper nunca borra la biblioteca.

## ¿Tengo el mismo capítulo dos veces?

Clipper lo comprueba por ti: compara lo que se dice en los archivos de cada proyecto y marca en **Fuentes** los que son el mismo capítulo con otro nombre o en otra calidad, o los que ya están dentro de otro, con **Sobra** en la copia que conviene dejar fuera. Consulta [Fuentes repetidas](Tu-primer-proyecto#fuentes-repetidas). Otro doblaje del mismo capítulo no lo encuentra: dice otras palabras.

## ¿Qué licencia tiene?

Clipper es gratuito y de código abierto, con la licencia Apache 2.0: puedes usarlo, copiarlo y modificarlo. Su código fuente está en [GitHub](https://github.com/crossvoice/CrossVoiceClipper). El nombre y el logotipo de CrossVoice no están cubiertos por la licencia. Las licencias de los componentes que incluye o descarga están en «Ajustes» › «Licencias». De qué está hecho y cómo participar, en [Cómo funciona por dentro](Como-funciona-por-dentro).

*[English](FAQ)*
