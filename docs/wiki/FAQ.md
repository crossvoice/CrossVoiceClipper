Short answers to the questions that come up most often.

## Which graphics cards work?

NVIDIA cards only, in this version. Clipper does all its work on the graphics card and never falls back to the processor.

- **Recommended:** a GeForce RTX 3070 or better.
- **Works with a warning:** older cards from the GeForce GTX 16 or RTX 20 series onward, and cards with less than 8 GB of memory. Clipper shows «below the minimum»; it may be slower or run out of GPU memory. See [First start](First-start).
- **Does not work:** older NVIDIA cards (GeForce GTX 10 series and earlier).

Keep the NVIDIA driver up to date.

## Does it work with AMD or Intel graphics, or on a Mac?

- **AMD:** not yet; support is planned for a later version.
- **Intel graphics:** not supported.
- **macOS:** not supported. Clipper runs on Windows 10 and 11 and on Ubuntu 24.04 and 26.04.

## Does anything leave my PC?

No audio, transcripts, voice profiles or clips ever leave it. Clipper sends no error reports. Its only network contacts are:

- the download of the engine, the models and the tools at the [first start](First-start), and of another language model if you choose one later, from their public hosts;
- an anonymous check for a newer release on GitHub, once per start;
- the YouTube or Twitch links you add yourself, which it downloads to your PC;
- the update of the tool that downloads those links (yt-dlp): only when you use a link, and at most once a day, or once an hour if a link fails;
- the pages and searches for an [assistant's template](The-assistant#a-template-from-a-wiki) or a question about the series, the game, its characters or its actors, with the permission of **Internet, to search wikis and pages** you choose: wikis first, and Steam's guides and other pages only when you let it; never sites whose rules don't let a program read them, with no keys or accounts, with the search's words (taken from your messages in that conversation and from the pages it reads), the page's title or address and nothing of your projects, except what you write yourself;
- Clipper's page on GitHub (its releases and its issues), when you ask the assistant about them and with that same permission. It carries no word of yours.

The language model that classifies the clips, proposes lines and runs [the assistant](The-assistant) works on your PC: what you write to it does not leave it, except the words it uses when it searches the internet.

When you want to report a problem, «Report on GitHub» copies the diagnostics, with names and paths replaced and never audio or transcripts, for you to paste into a GitHub issue yourself. See [Troubleshooting and reporting](Troubleshooting-and-reporting).

## Are composed lines marked, and are they made on my PC?

Yes to both. A composed line is built only from runs of words the character really said between pauses, and it is always marked: **Composed** in the Library, `composed` in the catalog and `_compuesta` in the file name. It arrives doubtful and is never published by itself. The local language model proposes it on your PC; nothing is sent anywhere. Don't present composed lines as things the person said. See [The Compositor](The-Compositor).

## Which languages does the interface have?

In 30: Spanish and English, written by hand, and 28 more translated by a language model, which say so under the list. The first start takes the first of your system's languages that Clipper has (or of your browser's) and you can change it at any time in [Settings](Settings). Each clip's text is translated into that same language.

## What happens in a narrow window or on a vertical screen?

Below 1150 pixels wide, the bar on the left shows only its icons, and each section's name appears when you rest the mouse on it; the project tabs that do not fit go under **More**. The window can be made as narrow as 720 × 600. The desktop program opens again with the size, position and monitor it had, and maximized when it does not fit.

The pages with two panels (Summary, Sources with a file open, Voices, Extraction before it starts, the Library, the Compositor, Export and Categories) put them one above the other when they do not fit side by side; with **Layout**, at the end of the row of tabs or beside **New template**, you choose how they go and which comes first. Tables become rows, each control in **Settings** goes under its text and no dialog is wider than the window. In a low window, the whole project page scrolls. See [The Library](The-Library), [Voices](Voices) and [Exporting](Exporting).

## Do I need CrossVoice Overlay?

No. Clipper exports [CrossVoice Overlay](https://over9th.com/crossvoice/) Profiles (`.cvo`) if you use Overlay, but it also exports plain audio files (WAV, FLAC, Opus, MP3, OGG Vorbis, AAC) with a JSON and CSV catalog that any other application can use. See [Exporting](Exporting).

## Can I use it offline?

Yes, once the first start has downloaded and checked the engine and the models. After that, files and folders on your PC are processed without a connection. You only need the internet to add YouTube or Twitch links, to download a different language model, for the release check, and for what the assistant looks up on the internet: a template from a wiki, which you can paste to it offline, or a fact about the series.

## Where are my clips?

- **In the library:** the folder you chose at the first start (you can change it in [Settings](Settings)). Each project has its own subfolder with its sources, the WAV master clips and their catalog. Inside Clipper, you see them in the project's «Library» tab.
- **Exported files:** in the export folder set in [Settings](Settings), with a folder per project and another per export profile. Until you change it, it is `CrossVoice Clipper\Exports` inside your Documents folder.

Uninstalling Clipper never deletes the library.

## Do I have the same episode twice?

Clipper checks it for you: it compares what is said in each project's files and marks in **Sources** the ones that are the same episode under another name or in another quality, or that are already inside another, with **Left over** on the copy worth leaving out. See [Repeated sources](Your-first-project#repeated-sources). Another dubbing of the same episode is not found: it says other words.

## What is the license?

Clipper is free and open source under the Apache License 2.0: you can use, copy and modify it. Its source code is on [GitHub](https://github.com/crossvoice/CrossVoiceClipper). The CrossVoice name and logo are not covered by the license. The licenses of the components it includes or downloads are in «Settings» › «Licenses». What it is made of and how to take part: [How it works inside](How-it-works-inside).

*[Español](Preguntas-frecuentes)*
