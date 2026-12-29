Exportar convierte los clips publicados de un proyecto en algo que puedes usar: un Profile de CrossVoice Overlay (`.cvo`) listo para importar, o una carpeta de archivos de audio con un catálogo para cualquier otra aplicación. Se exporta desde la pestaña **Exportación** del proyecto, con un perfil de exportación que indica el destino y el formato de audio.

![Animación: exportar un .cvo y una carpeta de audio](images/demo-exportar-es.gif)

## Perfiles de exportación

Los perfiles de exportación son comunes a todos los proyectos. Los ves todos en **Exportación**, en el menú lateral.

![La tabla de perfiles de exportación](images/82B-profiles-es.png)

Cuatro vienen de serie y no se pueden editar:

| Perfil | Destino | Audio |
| --- | --- | --- |
| **CrossVoice Overlay** | CrossVoice Overlay (`.cvo`) | Opus con los parámetros de Overlay, 48 kHz mono |
| **WAV 48 kHz** | Carpeta de audio | WAV, sin pérdida, 48 kHz mono |
| **FLAC** | Carpeta de audio | FLAC, sin pérdida, 48 kHz mono |
| **Opus / OGG** | Carpeta de audio | Opus con los parámetros de Overlay, 48 kHz mono |

### Crear los tuyos

1. En **Exportación**, en el menú lateral, pulsa **Nuevo perfil**, o **Duplicar** en uno que ya exista.
2. Ponle un **Nombre**.
3. Elige el **Destino**: una carpeta de audio o CrossVoice Overlay (.cvo).
4. Para una carpeta de audio, elige el **Formato**: WAV, FLAC, Opus, MP3, OGG Vorbis o AAC (.m4a).
5. En los formatos con pérdida, elige la **Calidad** (de 32 a 320 kbps) y la **Frecuencia** (48 o 44,1 kHz; Opus siempre es de 48 kHz).
6. Pulsa **Crear**.

Las exportaciones son siempre mono, como los clips. Los nombres de archivo y el catálogo son fijos y no se pueden cambiar. Tus perfiles se pueden cambiar más tarde con **Editar**, o eliminar; las carpetas que exportó un perfil eliminado se quedan donde están.

## Exportar un Profile de CrossVoice Overlay (.cvo)

![Exportar un .cvo: la página de Overlay que se creará](images/81B-export-cvo-es.png)

Un `.cvo` lleva siempre **un personaje en una página**, con el estilo Classic de Overlay:

- Cada categoría activa en el proyecto se convierte en una voiceline, y los clips de ese personaje en ella son sus variantes.
- Una categoría sin clips de ese personaje queda como una voiceline vacía que puedes llenar en Overlay.
- Si el proyecto tiene portada, el Profile la lleva, la misma para todos sus personajes. **Así se verá en Overlay** la enseña antes de exportar, y en Overlay puedes cambiarla o quitarla.
- Los atajos, la apariencia y el resto del Profile se completan en Overlay. Overlay decide cómo se reproducen las variantes.

Pasos:

1. Abre el proyecto y elige la pestaña **Exportación**.
2. Elige el perfil **CrossVoice Overlay**.
3. Elige el **Personaje**. La lista muestra cuántos clips publicados tiene cada uno.
4. Revisa **Lo que se generará** a la derecha: la página, sus voicelines y cuántas variantes lleva cada una, y lo que **QUEDA FUERA O VACÍO**.
5. Pulsa **Exportar** (el botón muestra el nombre del archivo, por ejemplo *Exportar Mando.cvo*).

Para otro personaje, exporta otro `.cvo`.

### Importarlo en CrossVoice Overlay

1. Pulsa **Abrir la carpeta** para encontrar el `.cvo`.
2. En CrossVoice Overlay, importa el archivo. Aparece como un Profile nuevo y se abre en el Workspace, donde le pones atajos y apariencia.

Si importas otra vez el mismo `.cvo`, Overlay crea otro Profile; no actualiza el que importaste antes.

## Exportar carpetas de audio

Elige un perfil de carpeta de audio (WAV 48 kHz, FLAC, Opus / OGG o uno tuyo) y, en **Personajes**, todos los personajes o solo uno. Luego pulsa **Exportar**.

### Nombres de archivo

Los nombres siguen un patrón fijo: `Personaje_categoríaN_texto.ext`, por ejemplo `Mando_follow3_stay_close.wav`.

- Las palabras del nombre de un personaje o una categoría van juntas y sin tildes (`Señor Ñu` queda `SenorNu`).
- `N` es el número del clip dentro de su personaje y su categoría. Un clip conserva su número cada vez que exportas.
- El texto son las palabras del clip en minúsculas. Los sonidos especiales no llevan texto.
- Una frase compuesta (consulta [El Compositor](El-Compositor)) lleva `_compuesta` antes de la extensión.

### El catálogo

Cada carpeta de audio lleva también `catalog.json` y `catalog.csv`, con una entrada por archivo: archivo, personaje, categoría, texto, traducción, fuente, inicio y fin en la fuente, duración, aprobación (por ti o por el sistema), el modelo que lo clasificó, fecha y la huella SHA-256 del archivo. Úsalos para cargar los clips en cualquier otra aplicación. La entrada de una frase compuesta va marcada además como `composed` y lista sus `pieces`: la fuente, el inicio, el fin y las palabras de cada una.

El CSV usa `;` y coma decimal con Clipper en español, y `,` y punto decimal en inglés, para que se abra bien en una hoja de cálculo.

## Solo se exportan los clips publicados

Los dudosos y los rechazados nunca salen. Los clips publicados de una categoría que desactivaste en el proyecto también quedan fuera. El recuadro **QUEDA FUERA O VACÍO** te dice cuántos. Si quieres incluir los dudosos, revísalos antes en [La Biblioteca](La-Biblioteca).

## El volumen de los clips

Los clips se exportan como los oyes en la Biblioteca. Con **Igualar el volumen de los clips** activado, que es como viene, todos suenan igual de fuertes, en un `.cvo` y en una carpeta de audio. Si lo cambias en [Ajustes](Ajustes) o en **Ajustes del proyecto**, la siguiente exportación vuelve a escribir los archivos con sus mismos nombres.

Lo mismo pasa con **Igualar el tono de los clips**, que viene desactivado y se cambia en [Ajustes](Ajustes): los clips salen con el tono con el que los oyes.

## La carpeta de exportación

Todas las exportaciones van a una carpeta de exportación; dentro, una carpeta por proyecto y, dentro de ella, una por perfil. Por defecto es `CrossVoice Clipper\Exportaciones`, dentro de tu carpeta Documentos (con Clipper en inglés se llama `Exports`), y se crea con la primera exportación. Se cambia en [Ajustes](Ajustes) (o con **Cambiar**, en **Destino**); cambiarla no mueve lo ya exportado. No puede estar dentro de la carpeta de la biblioteca.

## Volver a exportar

![Volver a exportar una carpeta: lo que cambia](images/81B-export-folder-es.png)

Si vuelves a exportar con el mismo perfil, la carpeta queda igual que la Biblioteca. Antes de exportar, la vista previa muestra lo que cambiará:

- los clips nuevos se añaden;
- los clips que editaste se reescriben con su mismo número;
- los archivos de clips que ya no están publicados van a la Papelera;
- el resto sigue igual.

Los archivos que no escribió Clipper no se tocan nunca, y un archivo que cambiaste fuera de Clipper se deja como está. Un `.cvo` exportado de nuevo sustituye al anterior, que va a la Papelera.

**EXPORTACIONES ANTERIORES**, en la pestaña **Exportación** del proyecto, enseña lo que ya has exportado de él. La tabla de perfiles dice cuándo se usó cada uno en **Último uso**.

## En una ventana estrecha o vertical

En una ventana estrecha o más alta que ancha, la pestaña **Exportación** va en una columna, en el orden en que se elige: el perfil, el personaje y el destino, lo que se generará, y los botones para exportar y abrir la carpeta; debajo, la página de Overlay o los cambios en la carpeta, cada cosa con su propia altura. En **Colocación**, al final de la fila de pestañas, **Lo que se generará primero** pone la vista previa arriba.

## Qué puede fallar

- **Un archivo está en uso**: un catálogo abierto en una hoja de cálculo o un clip abierto en un reproductor detiene la exportación antes de cambiar nada. Ciérralo y pulsa **Reintentar**.
- **Cancelar** deja la carpeta como estaba: lo nuevo se escribe aparte y se coloca al terminar.
- **Hay otra exportación en marcha**: solo se exporta una cosa a la vez. La extracción sigue mientras tanto.
- **No hay clips publicados que exportar**: aprueba antes algunos clips en la Biblioteca.

*[English](Exporting)*
