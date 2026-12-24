CrossVoice Clipper turns audio or video into a library of short voice clips, sorted by character and category. Give it files, a folder, or a YouTube or Twitch link, tell it who speaks, and it transcribes the audio, tells the voices apart, classifies every line and cuts the clips. It is free and open source (Apache-2.0), and it runs on Windows and Linux.

![From extraction to review in seven steps: extract, watch the progress, open the Library, listen, trim and approve a clip](images/demo-extraer-revisar-en.gif)

## What it does

- Finds **speech phrases** and **special sounds**: laughter, screams, crying and whimpering, sighs and effort.
- Publishes the clips it is sure about on its own; doubtful ones wait for you in the Library, where you can listen, trim, split, join and fix them.
- Composes new lines from runs of words each character really said between pauses, always marked as composed, in the Compositor or on its own after an extraction.
- Explains how it is used, answers questions about your projects and the series and games they come from, and does what you ask, with your permission, in a panel that opens on any page. See [The assistant](The-assistant).
- Makes every clip sound equally loud, without changing its original audio.
- Exports a [CrossVoice Overlay](https://over9th.com/crossvoice/) Profile (`.cvo`), or audio files (WAV, FLAC, Opus, MP3, OGG Vorbis, AAC) with a JSON and CSV catalog for any other use.
- Keeps everything on your PC. Audio, transcripts, voice profiles and clips never leave it.

## What it needs

- Windows 10 or 11 (x64), or Ubuntu 24.04 or 26.04 (x64).
- An NVIDIA graphics card. An RTX 3070 or better is recommended; older cards from the GeForce GTX 16 or RTX 20 series onward work with a warning.
- About 40 GB free for the engine and the models, which Clipper downloads at its first start, and 32 GB of system memory for the recommended language model (with less, Clipper suggests a lighter one that needs about 15 GB).

Download it from the [latest release](https://github.com/crossvoice/CrossVoiceClipper/releases/latest).

## How it works

1. **Check the categories** on the «Categories» page: they say what Clipper looks for, and every project starts from one of their templates. See [Categories and templates](Categories-and-templates).
2. **Create a project** and add your sources: files, a folder or a link. Clipper prepares them in the background.
3. **Say who speaks** in the «Voices» tab: one question for a single-voice source, or a few samples per character when there are several.
4. **Extract**: press «Extract» and Clipper cuts the clips for every character and category.
5. **Review** the doubtful clips in the «Library» tab: approve, reject, trim or fix them.
6. **Compose**, if you want, new lines in the «Compositor» tab. See [The Compositor](The-Compositor).
7. **Export** them as an Overlay Profile or as audio files with their catalog.

## Pages

1. [Home](Home)
2. [Installing](Installing)
3. [First start](First-start)
4. [Categories and templates](Categories-and-templates)
5. [Your first project](Your-first-project)
6. [Voices](Voices)
7. [Extraction](Extraction)
8. [The Library](The-Library)
9. [The Compositor](The-Compositor)
10. [Exporting](Exporting)
11. [The assistant](The-assistant)
12. [Settings](Settings)
13. [Using it in the browser](Using-it-in-the-browser)
14. [How it works inside](How-it-works-inside)
15. [Troubleshooting and reporting](Troubleshooting-and-reporting)
16. [FAQ](FAQ)

*[Español](Inicio)*
