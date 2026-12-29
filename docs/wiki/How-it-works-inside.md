Clipper is free software, and this page says what it is made of: its parts, the models it uses, what it does with a video and where it keeps things. Also how to build it and how to take part. You need none of this to use it.

For more detail, ask [the assistant](The-assistant#asking-about-clipper-itself): it carries the code and the documents of your version.

## The parts of Clipper

- The engine (`CrossVoiceClipper.Engine`, in C# with .NET 10) does all the work: the projects, the extraction queue, the Library and the exports.
- The local server (`CrossVoiceClipper.Host`) joins the engine and the screens. The Windows app talks to it over a named pipe and the browser over `127.0.0.1`, on a free port the system gives each time. Nobody outside your PC can get in.
- The screens are two: the Windows desktop app (WPF) and the browser version (React and TypeScript), which is the one on Linux. Both use the same engine.
- The audio process (`src/inference`, in Python) runs the models that listen: transcription, voices, sounds and noise.
- llama-server, from llama.cpp, runs the language model.

Python, llama-server, the models and the audio tools are downloaded at the [first start](First-start); the rest comes in the installer.

## The models and programs it uses

| What for | What it uses |
| --- | --- |
| Transcribing and telling the language | Whisper large-v3-turbo, with faster-whisper and CTranslate2 |
| Recognizing who speaks | ECAPA-TDNN, with SpeechBrain and PyTorch |
| Hearing laughs, screams, music and other sounds | AST, with Transformers and PyTorch |
| Removing background noise and music | MossFormer2_SE_48K, with PyTorch |
| Removing the room's echo, if you turn it on | dereverb_room, a BS-RoFormer, with PyTorch |
| Classifying, translating, composing lines and talking to you | Qwen4-35B-A3B or Qwen 3.5 4B, or the model you import, with llama.cpp |
| Reading the videos and writing the clips | FFmpeg |
| Downloading YouTube and Twitch links | yt-dlp, with Deno |

They all run on your PC, and the models on your graphics card. The version and license of each are in **Settings**, under **View licenses**.

## From a video to a clip

1. FFmpeg copies the audio into the project. Your file is not touched.
2. Whisper writes what is said, with the moment of each word. Then it listens again to the stretches left without words, where there are often quiet lines or lines under music, and Clipper keeps only what seems to have really been said.
3. The voices model turns each phrase into a voice print. With the samples you assign in [Voices](Voices), Clipper decides whose each one is and which are doubtful. It looks for a character it doesn't recognize yet near the phrases that say the name.
4. The language model reads the phrases and puts them in your template's categories. A second question checks each one; if it is not confirmed, the clip stays doubtful. When your graphics card has room, it answers up to four of these questions at the same time.
5. Clipper looks for the silence around each phrase, cuts there, removes the echo if you turned that on and the noise when needed, and keeps the clip in the [Library](The-Library).
6. With automatic composition on, Clipper compares how the sentences a character said in one same scene sound, the language model chooses the joins that make sense, and Whisper listens again to each line made to check that it says its text (see [The Compositor](The-Compositor)).

## Where it keeps things

- The settings, the templates and the models, in `%LOCALAPPDATA%\CrossVoiceClipper` on Windows and in `~/.local/share/CrossVoiceClipper` on Linux.
- Each project, in its folder inside the library folder, with its own database (SQLite) and its clips in WAV.

## The code and its documents

The code is on [GitHub](https://github.com/CrossVoice/CrossVoiceClipper), under the Apache License 2.0. `docs/` has the documents it was made with: the design, the technical architecture and every decision with its reasons. They are in English.

Every installation carries a copy of its own version's code and documents, so the assistant answers with what yours does, offline.

## Building it

You need the .NET 10 SDK and Node 24 with npm 11. From the code's folder:

```
dotnet build CrossVoiceClipper.slnx -c Release
dotnet run --project tests/CrossVoiceClipper.Tests -c Release --no-build
cd src/CrossVoiceClipper.Web
npm ci
npm run build
```

The second command runs the tests. On Linux, build `tests/CrossVoiceClipper.Tests/CrossVoiceClipper.Tests.csproj` instead of the whole solution, since the desktop app is Windows only. The code's `README.md` explains the rest, also how to try it without touching your data.

## Taking part

- A problem: report it from Clipper as [Troubleshooting and reporting](Troubleshooting-and-reporting) explains, or in [GitHub's issues](https://github.com/CrossVoice/CrossVoiceClipper/issues).
- An idea: write it as an issue too. Say what you want to achieve, not only the button you miss.
- A translation: if your language reads oddly, say in an issue which text you see and how it should be.
- A change in the code: first say in an issue what you want to change, and then send the pull request with its tests.

*[Español](Como-funciona-por-dentro)*
