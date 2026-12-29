En la pestaña **Voces** le dices a Clipper quién habla en tus fuentes. Clipper nunca decide una voz por su cuenta: solo lo que confirmas sirve para reconocer a un personaje, y una frase que nadie reconoce no da ningún clip.

![Animación: confirmar voces](images/demo-voces-es.gif)

El panel izquierdo muestra tus **PERSONAJES** con su estado y, debajo, lo que te espera en **POR CONFIRMAR**.

## Una fuente con una sola voz

![La pregunta de una sola voz para una fuente](images/52A-question-es.png)

Cuando todo el audio de una fuente parece una sola voz (un paquete de voces, una recopilación de un personaje), Clipper te hace una sola pregunta en vez de pedirte que confirmes muestras:

1. Escucha las muestras que te enseña.
2. En **¿Todo el audio de esta fuente es de…?**, escribe el nombre del personaje (o elige uno que ya exista).
3. Pulsa **Sí, todo es de…**. Toda la fuente pasa a ser de ese personaje, sin necesidad de referencias.

Si oyes más de una voz, pulsa **No, hay más voces** y asigna muestras. Puedes cambiar la respuesta cuando quieras con **Cambiar la respuesta**.

La respuesta vale solo para esa fuente. Para reconocer al mismo personaje en otras fuentes, dale también referencias (mira más abajo).

## Varias voces: muestras por personaje

![Una muestra cada vez, con el vídeo del momento y sus otras frases](images/165B2-sample-es.png)

**Muestras por asignar** muestra frases variadas de las fuentes preparadas, de una en una («Muestras por asignar · 1 de 16»):

- **A la izquierda, el vídeo del momento**: desde 3 s antes de la frase hasta 3 s después, cortado de tu archivo original. **Reproducir** lo reproduce (si aún se está preparando, basta con pulsarlo una vez: empieza en cuanto está), **Repetir la muestra** vuelve a poner la frase y **Abrir en mi reproductor** abre el archivo original en el reproductor de tu sistema (busca el momento que aparece bajo el vídeo). Si la fuente no tiene vídeo, suena su audio.
- **A la derecha, Este momento** muestra en orden todas las frases de esos segundos. La muestra es la fila resaltada, con las respuestas grandes. Las demás frases tienen las mismas respuestas, así que, si la muestra resulta ser de otra persona, puedes marcar igualmente al personaje que buscas en una frase de al lado. ▶ en una frase la muestra en el vídeo.

Para responder a una frase:

1. Escúchala.
2. En **¿Quién habla?**, elige el personaje, o bien:
   - **+ Otro personaje** para crear uno nuevo con esa frase;
   - **No es de la lista** para una voz que no te interesa (también ayuda: Clipper aprende a no confundirla);
   - **Varias voces o no se entiende** cuando no lo tienes claro.
3. Haz clic otra vez en la misma respuesta para quitarla. Las teclas numéricas responden a la muestra.

Responder nunca cambia la tarjeta. **Confirmar y siguiente** (o Intro) pasa a la muestra siguiente, con su vídeo ya preparado. **Saltar** y **Anterior** se mueven sin responder, y **Deshacer** revierte tu última respuesta.

Las muestras llegan en un orden que aprende de tus respuestas: primero, las voces que tus respuestas aún no conocen; después, las que se parecen a frases que ya contestaste, de un personaje que ya se reconoce o a las que dijiste **No es de la lista**. Nunca salen dos seguidas de la misma voz si otra puede ir en medio. Así encuentras antes los personajes que te faltan.

Cada frase que confirmas se convierte en una **referencia** de ese personaje. Un personaje se reconoce a partir de **3 referencias**; con 10 variadas o más, mejor. Mientras le falten, sus frases no se reconocen ni se extraen como suyas. Clipper te dice cuándo parar: mira [más abajo](#cuándo-parar).

Las voces confirmadas se reconocen en todas las fuentes del proyecto, también en las que añadas después. Las voces no se comparten entre proyectos.

## Una voz que sigues rechazando

![Una voz rechazada varias veces, ofrecida como personaje nuevo](images/225A2-new-voice-es.png)

Cuando dices **No es de la lista**, o **No** en las sugerencias de un personaje, al menos tres veces y en dos archivos o más a frases que suenan a la misma voz, Clipper te la ofrece una vez en **POR CONFIRMAR** como **Una voz que sigues rechazando**. Suele ser un personaje que aún no has creado, o el mismo actor poniendo voz a otro personaje.

1. Escucha sus frases: ▶ en una la muestra en el vídeo del momento, como en las muestras.
2. Si es un personaje que quieres, escribe su nombre en **Nombre del personaje** y pulsa **Crear personaje con estas 7 frases**: esas frases pasan a ser sus referencias y el personaje ya se reconoce. Con el nombre de un personaje que ya existe, sus frases se añaden a ese personaje.
3. Si no te interesa, pulsa **No me interesa**: sus frases siguen como **No es de la lista** y no te la vuelve a ofrecer, salvo que le digas **No** tres veces más.

Después de crear el personaje, **Deshacer** devuelve sus frases a como estaban.

## Añadir un personaje

Pulsa **Añadir personaje** y escribe el **Nombre del personaje**. El nombre se usa en los nombres de los archivos exportados (por ejemplo `Mando_hello1_…`), así que no se puede repetir en el proyecto ni llevar caracteres que un nombre de archivo no admite.

En cuanto lo creas, Clipper empieza a buscarlo donde los demás dicen su nombre (mira el apartado siguiente).

Para renombrar o quitar un personaje, usa el botón **...** de su página. **Quitar personaje…** deja de usar sus referencias y devuelve esas muestras a **Muestras por asignar**; no se borra ningún audio.

## Encontrar a un personaje por su nombre

![Una sugerencia cerca de donde se dice el nombre](images/261A-name-search-es.png)

A quien llaman suele contestar. Por eso, mientras un personaje tenga menos de 3 referencias, su página busca su voz cerca de los sitios donde alguien dice su nombre, en todas las fuentes preparadas. En el panel izquierdo pone **Se busca donde dicen su nombre**.

- Las sugerencias llegan de una en una, como las demás: primero, la voz que más se repite cerca de su nombre. Debajo de cada una pone de dónde sale («Voz repetida en 4 archivos»), y en **Este momento** la frase que dice el nombre lleva **aquí dicen su nombre**. Respóndelas igual: con 3 que sean suyas, Clipper ya reconoce su voz.
- **Buscar donde dicen su nombre**, arriba, está activado al principio y **se apaga solo** en cuanto se reconoce la voz, porque desde ahí las sugerencias salen de ella. Puedes encenderlo o apagarlo a mano cuando quieras, en cada personaje. Si lo apagas a mano antes de las 3 referencias, se queda apagado.
- Al lado pone qué nombre se busca: el del personaje sin tratamientos (de *Señor Zorn*, *Zorn*). Si casi nadie lo dice tal como lo escribiste, se busca el que se escribe casi igual y se dice mucho más. Con **Cambiar** pones otros, hasta 5: un mote, un apellido, o cómo lo escribe la transcripción. Si no dejas ninguno, vuelve al suyo.
- Si nadie dice su nombre, la página lo dice: prueba con un mote o un apellido, o pulsa **Ver las muestras** para buscarlo en **Muestras por asignar**.

En los idiomas en los que un nombre cambia de terminación según la frase, añade también las otras formas con **Cambiar**.

## Sugerencias para confirmar o rechazar

![La página de un personaje con una sugerencia y tu avance con él](images/51-character-es.png)

En cuanto un personaje se reconoce, su página te va sugiriendo frases que pueden ser suyas, primero las dudosas. Llegan de una en una, como las muestras («Sugerencias de *nombre* · 1 de N»), con el vídeo del momento y sus otras frases. En todas ellas, el personaje de la página es el primero de **¿Quién habla?**. Responde a cada una:

- **Es *nombre***: es suya y pasa a ser una referencia.
- **Es *nombre*, con ruido**: es suya, pero se oye con mucho ruido o música (mira más abajo).
- **No está claro**: no lo distingues.
- **No**: no es suya.

Después pulsa **Confirmar y siguiente**. **Deshacer** revierte tu última respuesta. Clipper aprende de cada respuesta, así que unos minutos aquí son más clips que luego se publican solos.

Cuando dices **No** a una sugerencia, las frases que suenan igual dejan de sugerirse a ese personaje, para que no te proponga una y otra vez la misma voz (pasa cuando un actor pone voz a varios personajes).

## La exigencia y el medidor

La exigencia decide cuánto tiene que parecerse una frase a un personaje para contar como suya. Más estricta: menos frases de otra persona, pero se escapan más suyas.

- Por defecto, la exigencia es **automática**: se ajusta sola con tus respuestas.
- **Fijarla a mano** la fija a tu gusto; **Volver a automática** la devuelve a automática. El punto de partida de cada voz nueva está en [Ajustes](Ajustes).

Al pie de la página, **Tu avance con *nombre*** muestra cuánto te falta para poder parar: un 10 % por cada referencia hasta la décima, algo más con cada una mientras Clipper aún aprende, y llena cuando ya puedes parar. Empieza cuando se reconoce al personaje. Contestar nunca la baja; solo baja si quitas respuestas.

La barra no sabe si las referencias son correctas: si confirmas frases de otra persona, sube igual, y Clipper las aprende como suyas. Conviene volver a escuchar las que parezcan fuera de lugar y corregirlas.

## Cuándo parar

![La página de un personaje que ya no necesita más respuestas](images/264-enough-es.png)

El recuadro de al lado de la barra dice si el personaje necesita más respuestas:

- **A *nombre* le faltan 2 referencias**: aún no se reconoce su voz; con 3 empieza.
- **Sigue: 6 de 10 referencias**: ya se reconoce. Busca frases distintas: tranquilo, gritando, susurrando, de lejos.
- **Sigue: aún está aprendiendo**: tus últimas respuestas todavía cambian más de 10 de cada 100 frases suyas.
- **Ya puedes parar con *nombre***, en verde: tiene 10 referencias o más y tus últimas respuestas ya casi no cambian lo que se reconoce, o tiene 40, o no queda nada suyo por contestar. Se mantiene aunque sigas confirmando. **Seguir con…** te lleva al personaje al que más le ayudan tus respuestas.
- **Ya puedes extraer**: todos tus personajes están listos. **Ir a Extracción** te lleva allí.

Debajo, el recuadro indica cuántas frases del proyecto se reconocen como suyas, o como de **Todos los personajes** cuando ya están listos. Esas cifras suben y bajan mientras contestas, porque la exigencia se reajusta. Las dudosas no son trabajo pendiente en esta pestaña: nunca llegan a cero, y las decides en [la Biblioteca](La-Biblioteca).

En el panel izquierdo, cada personaje tiene una barra de 10 pasos, uno por referencia, con **No necesita más** o **Sigue por aquí** debajo. Al pie pone cuántos personajes están listos.

Es un consejo: puedes extraer antes y seguir confirmando después. Si solo tienes un personaje y quieres afinar más, confirma 8 frases de otro: Clipper aprende a distinguirlos.

## Marcar frases con ruido

Usa **Es *nombre*, con ruido** para una frase que claramente es del personaje pero lleva detrás música fuerte, efectos u otro ruido. Sigue siendo suya, pero no enseña su voz, así que nunca empeora el reconocimiento. Con la reducción de ruido activada, estas frases se limpian al extraer (consulta [Extracción](Extraccion)).

## En una ventana estrecha o vertical

En una ventana más alta que ancha, los personajes van arriba, varios por fila, y las muestras debajo; arrastra la línea entre los dos para dar más alto a la lista, y Clipper lo recuerda. En **Colocación**, al final de la fila de pestañas, puedes elegir **Una al lado de otra** o **Una encima de otra**, y **Las muestras primero**. En una ventana baja, la página del proyecto entera se desplaza para que las muestras tengan sitio.

## Qué puede fallar

- **No encuentras a un personaje**: créalo y abre su página, que lo busca donde dicen su nombre (mira más arriba, en el apartado de encontrar a un personaje por su nombre).
- **Un personaje dice «Faltan muestras»**: confírmale más frases en **Muestras por asignar** hasta que tenga 3 referencias.
- **Se reconoce a la persona equivocada**: responde **No** a sus sugerencias o fija a mano una exigencia más estricta.
- **Se reconocen muy pocas frases**: confirma referencias más variadas (distintos tonos, frases fuertes y suaves).
- **Te falta un personaje que suena como otro que ya tienes**: sus frases salen al final de las muestras y en las sugerencias del otro. Respóndeles **No** allí; con tres, Clipper te lo ofrece en **POR CONFIRMAR** para que le pongas nombre.

*[English](Voices)*
