La primera vez que abres Clipper, una guía corta de tres pasos lo prepara: primero el idioma y la carpeta de la biblioteca, después la descarga del motor y los modelos, y por último qué buscar, las plantillas de categorías. Solo lo haces una vez.

## Paso 1: idioma y carpeta de la biblioteca

1. **Idioma.** Elígelo en la lista, donde puedes escribir para encontrarlo. Clipper empieza con el primero de los idiomas de Windows que tiene (o de los de tu navegador, en la versión del navegador), y el cambio se aplica al momento. También es el idioma al que se traduce el texto de cada clip.
2. **Carpeta de la biblioteca.** Aquí cada proyecto tiene su propia subcarpeta, con las fuentes descargadas, los clips maestros en WAV y su catálogo. Una temporada de una serie puede ocupar varios GB, así que si tienes otro disco con más espacio, elígelo ahora.
3. Pulsa «Continuar».

Puedes cambiar las dos cosas más tarde en [Ajustes](Ajustes).

## Paso 2: descarga los modelos

Clipper trabaja sin conexión: el motor y los modelos se descargan una vez, se comprueban y se guardan en tu equipo. La tabla muestra cada descarga con su tamaño, su progreso y su estado.

- **No hace falta esperar.** La descarga sigue mientras usas Clipper, y puedes seguirla en «Modelos», en el menú lateral, que muestra su porcentaje. Ya puedes crear proyectos y añadirles fuentes; para extraer clips hacen falta el motor y los cuatro modelos de audio.
- **Espacio en disco.** Con el modelo de lenguaje recomendado, la descarga es de unos 34 GB y ocupa unos 38 GB una vez instalada; deja unos 40 GB libres en el disco de la carpeta de datos de Clipper (consulta [Instalar](Instalar)). Con Qwen 3.5 4B, el más ligero, que Clipper sugiere a un PC con menos de 32 GB de memoria, son unos 8 GB y 13 GB. Si no cabe, Clipper muestra «No hay espacio suficiente en el disco …» con cuánto liberar; libéralo y pulsa «Reintentar».
- **Si se corta la conexión.** La descarga se detiene y continúa sola donde se quedó cuando vuelve la conexión, también después de cerrar Clipper.
- **Cada archivo se comprueba** al descargarse; uno incorrecto se borra y se descarga otra vez. Cuando todo está instalado, Clipper comprueba el motor en tu tarjeta gráfica.

El modelo de lenguaje se puede cambiar más tarde en «Modelos». Pulsa «Continuar».

## Paso 3: qué buscar

![El paso 3 del primer inicio con las dos plantillas de serie](images/132B-first-start-templates-es.png)

Cada proyecto parte de una plantilla de categorías: qué frases y sonidos busca Clipper en tus fuentes. El paso muestra las dos plantillas de serie, **Game communication** (llamadas cortas de juego, risas, gritos y esfuerzo) y **Squire Boy** (los comandos del Profile Squire Boy de CrossVoice Overlay), con sus primeras categorías. Elige con cuál empezar y pulsa «Continuar»: Clipper abre **Categorías** con esa plantilla seleccionada, para que la revises o la ajustes (consulta [Categorías y plantillas](Categorias-y-plantillas)).

Mientras no tengas ningún proyecto, Categorías muestra «Empieza por aquí.» con **Crear el primer proyecto**, que abre **Proyectos** con esa plantilla elegida (consulta [Tu primer proyecto](Tu-primer-proyecto)). Después, Clipper se abre siempre en Proyectos.

## Tarjeta gráfica

![La página Modelos durante la descarga, con la lista de tarjetas gráficas](images/21A-models-downloading-es.png)

Clipper comprueba tu tarjeta NVIDIA antes de descargar nada. La página «Modelos» muestra el resultado en «Tarjeta gráfica»:

- **Compatible:** la tarjeta aparece en la lista y todo funciona.
- **Varias tarjetas:** la lista te deja elegir cuál usa Clipper. Las tarjetas que no pueden ejecutar Clipper no aparecen, y una línea debajo las nombra.
- **Por debajo del mínimo:** la tarjeta muestra «por debajo del mínimo» en ámbar, con el aviso «Tu tarjeta gráfica está por debajo del mínimo». Clipper está pensado para una NVIDIA GeForce RTX 3070 o superior; con una tarjeta más antigua, o con menos de 8 GB de memoria, puede ir más lento o quedarse sin memoria de GPU. Aun así puedes descargar los modelos y probar; si algo falla, lo verás en el diagnóstico.
- **Sin tarjeta compatible:** Clipper muestra «Clipper necesita una tarjeta gráfica compatible» y no empieza ninguna descarga. Necesita una tarjeta NVIDIA de la serie GeForce GTX 16 o RTX 20 en adelante. Si ya tienes una, instala o actualiza su controlador y reinicia Clipper. Mientras tanto puedes crear proyectos.

## Qué puede fallar

- **«El motor de los modelos no pasó la comprobación»:** actualiza el controlador de la tarjeta gráfica y pulsa «Reintentar»; los detalles están en el diagnóstico.
- **«No se pudo descargar …»:** el servidor no entregó el archivo. Vuelve a intentarlo más tarde.
- **El modelo de lenguaje no se carga:** cierra otras aplicaciones que usen la GPU, como un juego, o cambia a Qwen 3.5 4B en «Modelos», que necesita menos memoria. Si el modelo recomendado no cabe entero en tu tarjeta, se carga igualmente con parte en la memoria del sistema, y extraer va más lento.

Para todo lo demás, consulta [Problemas e informes](Problemas-e-informes).

*[English](First-start)*
