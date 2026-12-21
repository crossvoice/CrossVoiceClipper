Cuando algo falla, Clipper te dice dónde ha pasado y anota los detalles técnicos en su diagnóstico, que se queda en tu equipo. Esta página explica dónde mirar, cómo informar de un problema en GitHub, cómo te enteras de una versión nueva y qué hacer con los problemas más habituales.

## Incidencias

![El botón Incidencias al pie del menú lateral, con errores nuevos](images/101A-incidencias-es.png)

**Incidencias** está al pie del menú lateral. Cuando se han anotado errores desde la última vez que miraste, muestra cuántos. Púlsalo para abrir la ventana de diagnóstico. También puedes abrirla desde **Ajustes** > **Ver diagnóstico**, o con **Ver en el diagnóstico** en un mensaje de error.

## La ventana de diagnóstico

La ventana muestra lo que ha pasado en los últimos 7 días, lo más reciente primero:

- **Todo**, **Errores** y **Avisos** filtran la lista.
- Elige una entrada para ver sus **Detalles técnicos** debajo.
- **Abrir carpeta de registros** abre la carpeta con los archivos de registro.
- **Copiar detalles** copia la entrada elegida.
- **Informar en GitHub** prepara un informe (más abajo).

El diagnóstico se guarda solo en tu equipo, durante 7 días. Clipper no envía informes de errores.

## Informar en GitHub

![La ventana de diagnóstico con Informar en GitHub](images/101A-diagnostico-github-es.png)

Si crees que has encontrado un fallo, puedes contarlo en el repositorio público de Clipper en GitHub. Clipper prepara el texto; lo publicas tú.

1. En la ventana de diagnóstico, pulsa **Informar en GitHub**.
2. Lee el texto que se copiará. Está en inglés, para quien lo lea, y contiene la versión y el idioma de Clipper, tu sistema operativo, tu tarjeta gráfica y los errores y avisos de los últimos 7 días.
3. Pulsa **Copiar y abrir GitHub**. El texto pasa al portapapeles y se abre una incidencia nueva en el navegador. (**Copiar** solo lo copia.)
4. Pega el texto en la incidencia, escribe encima qué ha pasado y qué estabas haciendo, y publícala. Necesitas una cuenta de GitHub para publicarla.

Lo que el texto nunca lleva:

- audio, transcripciones, textos de clips ni perfiles de voz;
- los nombres de tus proyectos, archivos y personajes ni las rutas de tu equipo: se sustituyen por palabras neutras como *project* o *file*;
- la salida de las herramientas que usa Clipper, que se quita.

Las incidencias de GitHub son públicas, así que revisa el texto antes de publicarlo. Si no se puede copiar, Clipper te lo dice y no abre GitHub; selecciona el texto y cópialo a mano.

También puedes abrir una incidencia directamente en [github.com/crossvoice/CrossVoiceClipper/issues](https://github.com/crossvoice/CrossVoiceClipper/issues).

## El aviso de versión nueva

Una vez en cada inicio, Clipper comprueba de forma anónima si hay una versión más nueva en GitHub. Si la hay, la barra de título muestra «Hay una nueva versión disponible» junto a la versión, con **Descargar**, que abre la página de esa versión en el navegador. Clipper nunca descarga ni instala nada por su cuenta: instala la versión nueva como se explica en [Instalar](Instalar). Los demás contactos de Clipper con la red están en [¿Sale algo de mi equipo?](Preguntas-frecuentes#sale-algo-de-mi-equipo).

## Problemas habituales

### «Este vídeo no está disponible»

El enlace lleva a un vídeo privado, que pide iniciar sesión o que se ha borrado. Los vídeos con restricción de edad también piden iniciar sesión, así que reciben este mismo mensaje. Clipper nunca usa tu cuenta ni las cookies del navegador, así que no puede descargarlos. Si tienes el vídeo como archivo, añade el archivo.

Otros mensajes de enlaces:

- **Es una lista de reproducción**: añade los vídeos uno a uno.
- **Es un directo**: añádelo cuando termine y quede grabado.
- **Este vídeo está protegido**: los vídeos con protección anticopia no se pueden descargar.
- **Solo se aceptan enlaces de YouTube o Twitch**.
- **No se pudo descargar el audio**: Clipper busca solo una versión nueva del descargador. Prueba **Reintentar** más tarde.

### Tu tarjeta gráfica está por debajo del mínimo

Clipper está pensado para una NVIDIA GeForce RTX 3070 o superior. Con una tarjeta más antigua (GeForce GTX 16 o RTX 20) o con menos de 8 GB de memoria muestra este aviso: puedes descargar los modelos y probar, pero puede ir más lento o quedarse sin memoria de GPU. Si algo falla, lo verás en el diagnóstico.

Si Clipper dice que necesita una tarjeta gráfica compatible, no ha encontrado una tarjeta NVIDIA que pueda usar, o su controlador es demasiado antiguo. Instala o actualiza el controlador de NVIDIA (en Windows, el 572.61 o posterior; en Linux, el 570.124.06 o posterior) y reinicia Clipper. Esta versión solo admite tarjetas NVIDIA: AMD llegará más adelante, y las gráficas Intel y macOS no están admitidos.

### No se pudo cargar el modelo de lenguaje

Lo normal es que el modelo no quepa en la memoria de la tarjeta gráfica. Cierra otras aplicaciones que usen la tarjeta, como un juego, y vuelve a intentarlo, o cambia a Qwen 3.5 4B en **Modelos**, que necesita menos memoria. Un modelo recomendado que no cabe entero en la tarjeta se carga igualmente, con parte en la memoria del sistema, y su tarjeta avisa de que irá más lento. Un modelo importado también puede no funcionar con esta versión de Clipper; usa otro, por ejemplo el recomendado. La página Modelos se explica en [Ajustes](Ajustes).

### Una fuente no se pudo extraer

«No se pudo extraer» quiere decir que algo falló dos veces al extraer esa fuente; las demás siguen. Pulsa **Reintentar** en su fila de la pestaña [Extracción](Extraccion). Otros mensajes de fuentes:

- **No se encuentra el original**: el archivo se movió o su unidad no está conectada. Vuelve a conectarla y pulsa **Reintentar**.
- **Sin audio**: el archivo no tiene pista de audio o está dañado.
- **No hay espacio en (disco) para copiar el audio**: libera espacio o mueve la carpeta de la biblioteca en [Ajustes](Ajustes); la copia sigue sola cuando haya sitio.
- **Faltan las herramientas de audio**: se descargan con los modelos. Sigue su descarga en **Modelos**.

Si un problema se repite, cuéntalo en GitHub como se explica arriba.

*[English](Troubleshooting-and-reporting)*
