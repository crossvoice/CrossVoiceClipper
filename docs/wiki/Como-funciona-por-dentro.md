Clipper es un programa libre, y esta página cuenta de qué está hecho: sus partes, los modelos que usa, qué hace con un vídeo y dónde guarda las cosas. También cómo compilarlo y cómo participar. Para usarlo no hace falta saber nada de esto.

Si quieres más detalle, pregúntale a [el asistente](El-asistente#preguntarle-por-clipper): lleva dentro el código y los documentos de tu versión.

## Las partes de Clipper

- El motor (`CrossVoiceClipper.Engine`, en C# con .NET 10) hace todo el trabajo: los proyectos, la cola de extracción, la Biblioteca y las exportaciones.
- El servidor local (`CrossVoiceClipper.Host`) une el motor con las pantallas. El programa de Windows habla con él por una tubería con nombre y el navegador por `127.0.0.1`, en un puerto libre que da el sistema cada vez. Nadie de fuera de tu equipo puede entrar.
- Las pantallas son dos: el programa de escritorio de Windows (WPF) y la versión para el navegador (React y TypeScript), que es la de Linux. Las dos usan el mismo motor.
- El proceso de audio (`src/inference`, en Python) ejecuta los modelos que oyen: transcripción, voces, sonidos y ruido.
- llama-server, de llama.cpp, ejecuta el modelo de lenguaje.

Python, llama-server, los modelos y las herramientas de audio se descargan en el [primer inicio](Primer-inicio); lo demás viene en el instalador.

## Los modelos y programas que usa

| Para qué | Qué usa |
| --- | --- |
| Transcribir y saber el idioma | Whisper large-v3-turbo, con faster-whisper y CTranslate2 |
| Reconocer quién habla | ECAPA-TDNN, con SpeechBrain y PyTorch |
| Oír risas, gritos, música y otros sonidos | AST, con Transformers y PyTorch |
| Quitar el ruido y la música de fondo | MossFormer2_SE_48K, con PyTorch |
| Quitar el eco de la sala, si lo activas | dereverb_room, un BS-RoFormer, con PyTorch |
| Clasificar, traducir, componer frases y hablar contigo | Qwen4-35B-A3B o Qwen 3.5 4B, o el modelo que importes, con llama.cpp |
| Leer los vídeos y escribir los clips | FFmpeg |
| Descargar los enlaces de YouTube y Twitch | yt-dlp, con Deno |

Todos funcionan en tu equipo, y los modelos en tu tarjeta gráfica. La versión y la licencia de cada uno están en **Ajustes**, en **Ver licencias**.

## De un vídeo a un clip

1. FFmpeg copia el audio al proyecto. Tu archivo no se toca.
2. Whisper escribe lo que se dice, con el momento de cada palabra. Después vuelve a escuchar los tramos que se quedaron sin palabras, donde suele haber frases en voz baja o con música encima, y Clipper se queda solo con lo que parece dicho de verdad.
3. El modelo de voces convierte cada frase en una huella. Con las muestras que tú asignas en [Voces](Voces), Clipper decide de quién es cada una y cuáles son dudosas. A un personaje que aún no se reconoce lo busca cerca de las frases que dicen su nombre.
4. El modelo de lenguaje lee las frases y las pone en las categorías de tu plantilla. Una segunda pregunta comprueba cada una; si no lo confirma, el clip queda en dudosos. Cuando tu tarjeta gráfica tiene sitio, responde hasta cuatro de estas preguntas a la vez.
5. Clipper busca el silencio que rodea cada frase, corta ahí, quita el eco si lo activaste y el ruido si hace falta, y guarda el clip en la [Biblioteca](La-Biblioteca).
6. Con la composición automática activada, Clipper compara cómo suenan las frases que un personaje dijo en una misma escena, el modelo de lenguaje elige las uniones que tienen sentido, y Whisper vuelve a escuchar cada frase montada para comprobar que dice su texto (consulta [El Compositor](El-Compositor)).

## Dónde guarda las cosas

- Los ajustes, las plantillas y los modelos, en `%LOCALAPPDATA%\CrossVoiceClipper` en Windows y en `~/.local/share/CrossVoiceClipper` en Linux.
- Cada proyecto, en su carpeta dentro de la carpeta de la biblioteca, con su propia base de datos (SQLite) y sus clips en WAV.

## El código y sus documentos

El código está en [GitHub](https://github.com/CrossVoice/CrossVoiceClipper), con licencia Apache 2.0. En `docs/` están los documentos con los que se ha hecho: el diseño, la arquitectura técnica y cada decisión con sus razones. Están en inglés.

Cada instalación lleva una copia del código y de los documentos de su versión, para que el asistente te conteste con lo que hace la tuya, sin conexión.

## Compilarlo

Hacen falta el SDK de .NET 10 y Node 24 con npm 11. Desde la carpeta del código:

```
dotnet build CrossVoiceClipper.slnx -c Release
dotnet run --project tests/CrossVoiceClipper.Tests -c Release --no-build
cd src/CrossVoiceClipper.Web
npm ci
npm run build
```

La segunda orden pasa las pruebas. En Linux se compila `tests/CrossVoiceClipper.Tests/CrossVoiceClipper.Tests.csproj` en lugar de la solución entera, porque el programa de escritorio es solo de Windows. El `README.md` del código explica el resto, también cómo probarlo sin tocar tus datos.

## Cómo participar

- Un problema: cuéntalo desde Clipper como explica [Problemas e informes](Problemas-e-informes), o en [las incidencias de GitHub](https://github.com/CrossVoice/CrossVoiceClipper/issues).
- Una idea: escríbela también como incidencia. Di qué quieres conseguir, no solo el botón que echas en falta.
- Una traducción: si tu idioma suena raro, di en una incidencia el texto que ves y cómo debería ser.
- Un cambio en el código: cuenta antes en una incidencia qué quieres cambiar, y luego envía la propuesta (*pull request*) con sus pruebas.

*[English](How-it-works-inside)*
