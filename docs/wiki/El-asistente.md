El asistente es un panel a la derecha de cualquier página. Le preguntas cómo se usa Clipper, de qué está hecho o cómo van tus proyectos, o le pides que haga algo, con tus palabras. Usa el mismo modelo de lenguaje que la extracción, en tu equipo, y solo sale a internet para [buscar en wikis y páginas](El-asistente#preguntarle-por-la-serie-o-el-juego), con el permiso que elijas.

## Abrirlo

- Pulsa la pestaña **Asistente** del borde derecho, o **Ctrl + J**. Se cierra con la **×** o con las mismas teclas.
- Arrastra su borde izquierdo para cambiar el ancho; Clipper lo recuerda. Con doble clic en el borde vuelve al normal. En una ventana estrecha se abre encima de la página.
- La etiqueta junto a su nombre dice sobre qué responde y actúa: el proyecto abierto, o **Todo Clipper**.
- La conversación sigue contigo de una página a otra. **+** empieza otra, y al cerrar Clipper no se guarda ninguna.
- Recuerda toda la conversación hasta entonces, también si cambias de proyecto: sabe de cuál era cada respuesta, y lo que haga lo hace en el que tienes abierto.

## Preguntarle

![Una pregunta sobre un personaje, con las cifras que cuenta Clipper](images/194A-coverage-es.png)

Pregúntale como en un chat, sobre cómo se usa Clipper o sobre tus proyectos:

- «Confunde a dos personajes, ¿qué hago?»
- «¿Cómo llevo los clips a Overlay?»
- «¿Qué le falta a Mando?»
- «¿Por qué hay tantos dudosos?»

Sigue el hilo, así que puedes preguntarle después «¿y si no me deja?» o volver a algo que le preguntaste al principio. En una conversación muy larga deja fuera lo más antiguo, antes si tu tarjeta gráfica tiene poca memoria. Qwen 3.5 4B, al responderte, solo tiene en cuenta tus últimas preguntas. Con Qwen4-35B-A3B te contesta en el idioma en que le escribes, cualquiera de los 30 que tiene Clipper, aunque Clipper esté en otro; los botones los nombra como los ves en la pantalla. Si le pides un idioma («contéstame en francés»), sigue en él hasta que le pidas otro. En todos acierta con lo que le pides casi tanto como en español e inglés.

Qwen 3.5 4B solo contesta en español e inglés. Si le escribes en otro idioma, o se lo pides, te contesta en inglés y te lo dice; los botones, las tarjetas y los demás textos de Clipper siguen en el idioma de tu pantalla. Otro modelo que importes contesta en español, en inglés, en el idioma que hayas elegido para Clipper y en cualquiera que le pidas.

La respuesta aparece mientras la escribe. **Parar** la corta, y lo que ya había escrito se queda.

La primera pregunta puede tardar, porque carga el modelo; las siguientes responden en unos segundos. Mientras tanto ves las secciones de la guía que encajan con lo que has preguntado. Puedes preguntar mientras Clipper extrae: espera su turno y la extracción sigue. Si el modelo se cargó solo para responderte, sale de la memoria a los 10 minutos de la última pregunta o al cerrar el panel.

## De dónde salen sus respuestas

- **Cómo se usa Clipper** lo saca de esta guía, que va dentro del programa. Debajo de la respuesta, **En la guía** enlaza las secciones que ha usado: pulsa una para leerla ahí mismo.
- **Las cifras las cuenta Clipper** en ese momento. Si las palabras no coinciden con la tarjeta de cifras, fíate de la tarjeta. Sus enlaces te llevan a la página o a la Biblioteca ya filtrada.
- **Las palabras son del modelo**, y puede equivocarse. Clipper comprueba cada frase antes de enseñarla: si nombra un botón que no existe o una cifra que nadie ha contado, la quita y te lo dice.

Si la guía no explica algo, te lo dice. De lo que no es Clipper, tus proyectos ni las series y juegos de los que salen no habla. Sin ningún modelo de lenguaje, el panel sigue buscando en la guía.

La tarjeta de cifras y **En la guía** no salen cuando mira tus proyectos por sí mismo: consulta la sección siguiente.

## Mirar tus proyectos (en prueba)

![Una respuesta con la lista de lo que miró el asistente](images/222-answered-es.png)

Con **Qwen4-35B-A3B**, cuando Clipper puede darle 32.768 tokens de contexto o más (lo decide al cargarlo, según la memoria de tu tarjeta gráfica), el asistente mira tus proyectos él mismo antes de responder, como el mismo modelo en un programa de chat que le da herramientas. Está en prueba: todavía se equivoca más de lo que debería.

- Consulta las tablas de tus proyectos y de Clipper, lee lo que se dice en un archivo, pide a Clipper la comparación de lo que se dice en los archivos y busca en esta guía. Todo eso solo lee; para cambiar algo, te enseña su tarjeta como siempre.
- Mientras mira, el panel dice **Mirando tu proyecto** y enseña cada consulta en una fila: lo que ha mirado y lo que ha encontrado («14 filas», «212 frases»), cuántas lleva y una última fila mientras piensa o comprueba la respuesta. **Parar** lo detiene entre dos consultas: lo que ha mirado se queda, pero no responde.
- Antes de enseñarte la respuesta, la comprueba con lo que ha mirado, y solo puede quitarle palabras. Por eso la respuesta sale entera, no mientras la escribe. La comprobación de cada frase de Clipper no se aplica aquí: las cifras son las que ha encontrado el modelo, que puede sumarlas o leerlas mal. Si algo importa, míralo en su página.
- Si una respuesta habla de una tarjeta o de algo hecho que no existe, Clipper se lo dice al modelo para que la prepare o lo quite. Lo que hay lo dicen siempre las tarjetas, no sus palabras.
- Debajo de la respuesta queda la lista de lo que ha mirado.
- Mira 30 veces como mucho antes de preguntarte si sigue: **Sigue, 30 más**, o **Responde con lo visto**. El número se cambia en la página **Modelos**, en **Consultas del asistente**, y vale también para internet, cada uno con su cuenta. Sin límite para con **Parar**, o cuando mira casi lo mismo una y otra vez.

## Preguntarle por Clipper

Con el mismo modelo y el mismo contexto, sabe también qué es Clipper: su versión, los programas y modelos que lleva dentro y para qué usa cada uno, sus licencias, qué modelo de lenguaje tienes puesto y qué tarjeta gráfica usa. No lo recuerda: lo mira en el programa que tienes instalado.

- «¿cómo lo hace por dentro?»: cada instalación lleva el código y los documentos de su versión, y el asistente busca en ellos sin conexión. Debajo de la respuesta salen los archivos de donde la ha sacado; cada uno se abre en GitHub por las líneas que ha leído. Consulta [Cómo funciona por dentro](Como-funciona-por-dentro).
- «¿hay una versión nueva?», «¿alguien más tiene este problema?»: lo mira en la página de Clipper en GitHub, con el permiso de internet que elijas. No sale ninguna palabra tuya.

## Preguntarle por la serie o el juego

También responde sobre las series, los juegos, los personajes, los actores, los capítulos y los doblajes de tus proyectos: «¿el mismo actor interpreta a Data y a Lore?». Lo busca en internet, con el permiso que elijas, en las wikis que un programa puede leer, Wikipedia entre ellas.

- Cada dato lleva al lado la página de donde sale. Clipper comprueba que sus palabras están en ella, y si no están no te lo enseña. Lo que no encuentra te lo dice, y no lo rellena de memoria.
- Si el dato explica algo de tu proyecto, te lo cuenta: un mismo actor que pone la voz a dos personajes deja más frases dudosas entre ellos.
- No sale nada de tu proyecto. Si preguntas «¿quién interpreta a cada personaje de este proyecto?», te dice qué nombres tendrías que escribir tú, con una pregunta de ejemplo.

## Preguntar con imágenes (en prueba)

![Una pregunta con tres imágenes numeradas y su respuesta](images/251-answered-es.png)

Puedes pegar una captura en la caja (Ctrl + V, por ejemplo después de Windows + Mayús + S), soltar imágenes encima del panel o elegirlas con el botón de imagen, y preguntar por ellas: por una pantalla de Clipper, un aviso, o algo de tus proyectos que se ve en ellas. Está en prueba: a veces lee mal un detalle pequeño o dice de una imagen algo que está en otra.

- Caben hasta **10** en una pregunta, cada una con su número, y la respuesta las nombra por él («la segunda imagen»). Con el modelo repartido entre la tarjeta gráfica y la memoria del sistema, caben **4**. PNG o JPG, de hasta 16 MB y 8192 píxeles por lado. Una pregunta lleva imágenes o un texto pegado, no los dos: lo último que pegas ocupa el sitio de lo otro, que puedes recuperar.
- Solo **Qwen4-35B-A3B** lee imágenes, con su lector de imágenes, que se descarga con el modelo (0,9 GB de los 27,5). Si ya tenías el modelo, Clipper descarga solo el lector, y mientras tanto el modelo sigue funcionando. La primera imagen después de cargar el modelo tarda unos segundos más, porque Clipper lo arranca otra vez con el lector; luego sigue listo hasta que se libera la memoria del modelo.
- El modelo ve cada imagen entera y se acerca a una parte para leer lo que es pequeño. Mientras tanto el panel dice **Mirando las imágenes** y enseña cada vez que se acerca y cada búsqueda en esta guía.
- Las imágenes solo las lee el modelo de tu equipo: no salen a internet ni van a las búsquedas en las wikis ni al diagnóstico, y no se guardan en el disco. Se olvidan con **+** o al cerrar Clipper.
- Si con imágenes le pides hacer algo, te enseña su tarjeta y siempre te pregunta, también en **Revisión automática**. Si le pides buscar en una wiki, responde con lo que muestran las imágenes: para buscar, pregúntale sin ellas.
- Un clic en una imagen de tu pregunta la abre más grande; ← y → pasan de una a otra.

## Pedirle cosas

![Un plan con una marca en cada paso, antes de cambiar nada](images/196B-plan-es.png)

Puede hacer casi todo lo que haces tú: activar o quitar categorías y escribir lo que va en cada una, extraer, aprobar, rechazar o borrar clips, exportar, crear o cambiar un perfil de exportación, añadir personajes, cambiar ajustes o la carpeta de la biblioteca, crear, duplicar o eliminar proyectos… Antes de hacer algo te enseña una tarjeta con lo que va a cambiar.

- **Varias cosas a la vez** salen como un plan, con una marca en cada paso. Quita la marca de lo que no quieras y pulsa el botón una vez.
- **Los clips** salen en la tarjeta con ▶ y su marca. El asistente no los ha oído: los escuchas y decides tú.
- **Deshacer** queda al lado de lo que se puede deshacer. Si después has cambiado lo mismo a mano, no lo toca y te lo dice.
- **Lo que borra** va siempre solo, en una tarjeta roja que dice qué se pierde y si va a la Papelera. Siempre te pregunta.
- La definición de una categoría sale escrita en la tarjeta, en cuadros que puedes corregir antes de guardarla. Si pides una categoría que Clipper no tiene entre sus sugerencias, la tarjeta trae también su texto.
- Una frase del Compositor («que Nora diga que se va a dormir») la prepara al momento y te la enseña con ▶ y su nota. Marcas las que quieres y van a la Biblioteca.
- Borrar clips va en dos pasos, como a mano: primero los rechaza, y los rechazados los borra en otra tarjeta.

Duplicar, cambiar el texto de una categoría que ya existe, los perfiles, la carpeta de la biblioteca y las frases del Compositor necesitan **Qwen4-35B-A3B** con 32.768 tokens de contexto, como mirar tus proyectos.

Si le pides solo ver algo («enséñame los dudosos de Mando»), abre la página sin preguntar.

## Una plantilla desde una lista

![El borrador de una plantilla con una de sus categorías abierta](images/208A-row-es.png)

Pega en el cuadro la lista de lo que quieres encontrar en un juego o en una serie y pídele la plantilla: «crea una plantilla con esto». Vale una lista, un párrafo o una página copiada, hasta 12.000 caracteres. Con unas palabras en cada nombre acierta más: `retirada: pide a los demás que se replieguen`.

1. De tu texto salen hasta 40 categorías, una en cada fila. Las que Clipper ya tiene entre sus sugerencias están listas al momento; las demás las escribe el modelo una a una. **Parar** guarda lo que haya, y el resto se puede escribir más tarde.
2. Pulsa una fila para ver y cambiar su nombre, su tipo y sus textos. Si no es lo que querías, di con unas palabras qué es y pulsa **Escribir otra vez**. El triángulo amarillo señala lo que conviene mirar: dos categorías casi iguales, un sonido sin decir cuál o un nombre que no cabía.
3. Quita la marca de las que no quieras. También puedes pedirle los cambios con palabras: «junta las dos de la definitiva en una».
4. Pulsa **Crear plantilla**. Hasta entonces es un borrador, que no toca tus plantillas ni tus proyectos. **Descartar** lo tira.

El borrador se guarda: si cierras Clipper, te espera en el asistente. Hay uno a la vez. Mientras el modelo escribe, la extracción se queda en pausa y luego sigue sola.

## Una plantilla desde una wiki

![El asistente pregunta antes de buscar en las wikis](images/221-asks-es.png)

Pídele la plantilla de un personaje o de un juego: «hazme una plantilla con las frases de Octane, de Apex Legends». No hace falta que le digas dónde buscar, y también puedes darle la dirección de una página. El asistente busca primero en las wikis: mira en Wikidata cuáles son las de ese juego, lee entera la página que tiene las frases y escribe el borrador con las situaciones en que se dicen.

1. Con **Preguntar cada vez** te pregunta una vez antes de buscar. Pulsa **Buscar**, o **No buscar** y no sale nada.
2. Luego busca y lee solo. Cada petición sale en una lista con una marca de adónde ha ido (**Wiki**, **Steam** o **Web**), sus palabras o su título y lo que ha devuelto, con una fila más mientras piensa o escribe. **Parar** lo detiene, y no hace borrador.
3. Sale el borrador de siempre, encima de la lista, y lo revisas y lo creas como el de una lista. Al pie dice de qué páginas viene, con su sitio y su licencia. Las frases del juego no se copian: los ejemplos se escriben nuevos.

No hace falta que repitas de qué juego hablas: para buscar lee lo que has escrito en la conversación y lo que encontraron sus búsquedas anteriores. Si con eso no sabe qué juego o qué personaje es, te lo pregunta antes de buscar, y sigue cuando se lo dices, sin volver a pedirte permiso.

Si las wikis no tienen sus frases, la lista se para con una pregunta: **Buscar en otras páginas** busca en las guías de Steam del juego y en las páginas que nombran las wikis, y **No, pegaré el texto** acaba ahí. Lo pregunta siempre, también en **Revisión automática**.

Lee cualquier wiki, también una que no conoce, si sus normas dejan que un programa la lea, y de cualquier otra página mira antes su robots.txt. Nunca lee Fandom, Reddit ni 101soundboards, cuyas normas no lo permiten, ni las páginas de un buscador. No necesita claves ni cuentas, y no cuesta nada. Cada petición lleva solo las palabras de la búsqueda, que saca de tus mensajes en esa conversación y de las páginas que lee, el título o la dirección de la página, y el nombre de Clipper con su página. No lleva nada de tus proyectos, salvo lo que escribas tú: al buscar no lee lo que te ha contado de ellos, ni un texto que hayas pegado.

Mira 30 veces como mucho antes de preguntarte si sigue: **Sigue, 30 más**, o **Escribe con lo leído**. Ese número se cambia en la página **Modelos**, en **Consultas del asistente**: 30, 50, 100, 200 o **Sin límite**. Sin límite no repite una búsqueda y para cuando busca casi lo mismo una y otra vez; **Parar** lo detiene siempre. Leer otra parte de una página que ya ha leído no cuenta.

Si una página no deja que un programa la lea, o dice que no, te lo dice y no lo intenta de otra forma: **Abrir en el navegador** te lleva a ella y **Pegar el texto** te deja el cuadro listo para pegarla. Si las frases están en una wiki que Clipper no puede leer, te dice cuál y **Abrir en el navegador** te lleva a su búsqueda. Si no las encuentra en ningún sitio, **Buscar en el navegador** abre tu navegador con la búsqueda ya escrita, para que elijas tú la página. Con internet desactivado te ofrece **Pegar el texto**. No se inventa las categorías.

También puedes preguntarle qué hay en las wikis: «¿qué juegos tienen líneas de voz que podamos utilizar?». Te responde con lo que ha encontrado, con enlaces a sus páginas, y te ofrece hacer la plantilla de uno.

## Fuentes repetidas

![La tarjeta con los archivos repetidos que sobran](images/215A-card-es.png)

Pregúntale «mírame las fuentes y dime cuáles están repetidas» o «¿tengo algún capítulo dos veces?». Lo que se repite no lo decide el modelo: es la comparación de Clipper de lo que se dice en cada archivo, la misma que ves en **Fuentes** (consulta [Tu primer proyecto](Tu-primer-proyecto#fuentes-repetidas)). El asistente te la cuenta y te enseña una tarjeta con los archivos que sobran:

- Cada archivo lleva su marca, lo que repite y cuánto. Quita la marca de los que quieras conservar y pulsa **Excluir**.
- La tarjeta de una pregunta siempre espera a que la pulses, aunque esté en **Revisión automática**: solo has preguntado.
- Si se lo pides («excluye los repetidos», o «exclúyelos» después de la lista), sale la misma tarjeta, y en **Revisión automática** se hace sola, porque se puede deshacer; entonces te dice qué archivos ha excluido. Si solo preguntas qué pasaría al excluirlos, te contesta y la tarjeta espera.
- **Deshacer** los vuelve a incluir. Excluir no borra nada: sus clips se quedan en la Biblioteca.
- Te dice también lo que no ha podido comparar: los archivos que aún no tienen nada transcrito. Otro doblaje del mismo capítulo no lo encuentra, porque dice otras palabras.

## Quitar o excluir archivos

![La tarjeta roja que quita archivos, con los clips que se pierden de cada uno](images/298-remove-es.png)

Pídele que quite del proyecto uno o varios archivos de tus fuentes, por su nombre o con una regla: «borra las fuentes que empiecen por TMP, con sus clips», «quita los que acaben en 720p», «excluye los que lleven tráiler en el nombre». Con **Qwen4-35B-A3B** y 32.768 tokens de contexto vale cualquier cosa que los distinga: «los que duren menos de 6 minutos», «los que no hayan dado ningún clip», «los de la carpeta Entrevistas que estén en inglés». Clipper busca los archivos en todas las fuentes del proyecto; el modelo solo escribe la regla.

- **Quitar** borra su copia de audio, sus frases y sus clips, también los publicados, y no se puede deshacer. Siempre sale una tarjeta roja que espera a que la pulses, también en **Revisión automática**. Tus archivos originales no se tocan, y un archivo quitado no vuelve a entrar mientras siga en la carpeta vigilada.
- La tarjeta dice cuántos clips se pierden y cuántos están publicados, y cuántas muestras de voz asignadas, en total y de cada archivo; al quitar una marca, el total baja. Dice también en qué carpeta está cada uno si puede haber dudas. Quita la marca de los que quieras conservar y pulsa **Quitar**.
- También dice si lo mismo se queda en otro archivo del proyecto, y en cuál, o si no hay otra copia y se pierde con sus clips. Si no se ha podido comparar, porque aún no está transcrito o casi no se habla en él, o si quedan otros por transcribir, dice que no se sabe.
- **Excluir** no borra nada: sus frases y sus clips se quedan, y se puede deshacer. Su tarjeta también espera a que la pulses, aunque esté en **Revisión automática**, para que veas qué archivos coge. Para volver a contar con ellos, pídele que los incluya de nuevo o pulsa **Deshacer**.
- Si le dices cuáles se quedan («quédate solo con los de Faro y borra el resto»), coge todos los demás, y nunca uno que lo lleve. Si no está seguro de cuáles quieres conservar, no toca ninguno y te pregunta qué llevan en el nombre.
- Después de una pregunta sobre unos archivos («¿cuáles acaban en TMP?», «¿cuántos duran menos de 6 minutos?»), «exclúyelos» o «bórralos» son esos mismos.
- Los que empiezan por unas palabras no son los que acaban en ellas. El final se mira sin la extensión, salvo que la digas («los que acaben en .mp4»). Si la regla empieza o acaba con un signo, como `[TMP]`, solo coge los nombres que lo tienen tal cual.
- Si ningún archivo cumple la regla, te lo dice y no quita otros en su lugar. Si solo preguntas qué pasaría al quitarlos, te contesta y no quita nada.

A mano se hace en **Fuentes**, archivo por archivo o con los que marques: consulta [Tu primer proyecto](Tu-primer-proyecto#archivos-que-salen-de-una-carpeta-vigilada).

## Qué puede hacer sin preguntarte

![El menú con los permisos del asistente](images/198-permission-es.png)

El botón de la mano, bajo el cuadro donde escribes, abre las **Acciones en Clipper**:

| Opción | Qué hace |
| --- | --- |
| **Desactivado** | Solo responde |
| **Preguntar cada vez** | Confirmas cada acción antes de que se haga. Es la opción inicial |
| **Revisión automática** | Lo que se puede deshacer va solo, menos excluir archivos por su nombre o volver a incluirlos; el resto te lo pregunta |

Si pegas un texto con lo que le pides, te pregunta siempre, aunque esté en **Revisión automática**: lo que diga ese texto no lo has escrito tú. Lo mismo en las primeras preguntas después de cambiar de proyecto en la misma conversación: la tarjeta te enseña qué haría, en el que tienes abierto. También te pregunta antes si le escribes en francés, neerlandés, polaco, checo, eslovaco, finés, griego, árabe o tailandés: en esos idiomas hace algo distinto de lo que le pides más a menudo que en español o, si la categoría que nombras no existe, toma otra por ella.

Debajo, en el mismo menú, está **Internet, para buscar en wikis y páginas**, que se elige aparte:

| Opción | Qué hace |
| --- | --- |
| **Desactivado** | Nada sale de tu equipo: para una plantilla, pegas el texto, y las preguntas sobre la serie se quedan sin contestar |
| **Preguntar cada vez** | Te pregunta una vez antes de buscar. Es la opción inicial |
| **Revisión automática** | Busca sin preguntar, con las reglas de Clipper, y acaba con el borrador, o cuando te pregunta de qué juego hablas: la siguiente plantilla vuelve a preguntar. Antes de ir más allá de las wikis, o de pasar del límite de consultas, pregunta igual. Mientras dura, una etiqueta azul lo dice junto al botón de la mano |

Depende también del modelo de lenguaje que uses:

- **Qwen4-35B-A3B**, el recomendado, tiene las tres opciones, también las de internet.
- **Qwen 3.5 4B** solo responde, y con menos palabras: te enseña las cifras y las secciones de la guía. No acierta lo bastante para conversar ni para actuar. También escribe borradores de plantillas, pero peor, sobre todo en español, y los cambios los haces tú en cada fila.
- **Otro modelo importado** siempre pregunta. Con él, y con Qwen 3.5 4B, internet solo puede preguntar.

## Lo que no hace

- No busca en internet más que para una plantilla, una pregunta sobre la serie o el juego, o la página de Clipper en GitHub, y solo donde las normas de cada sitio dejan leer a un programa. Nunca lee las páginas de un buscador.
- Cortar y unir clips y la portada se hacen a mano: hay que oírlo o verlo. Te lo dice y te abre la página.
- No da recetas, ni el tiempo, ni nada que no tenga que ver con Clipper y tus proyectos.

*[English](The-assistant)*
