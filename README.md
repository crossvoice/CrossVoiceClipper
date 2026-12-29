# CrossVoice Clipper

I built CrossVoice Clipper to turn audio or video into a library of short voice clips per character and category: speech
phrases, and special sounds such as laughter, screams or crying. Point it at files, a folder, or a YouTube or Twitch link, tell it
who speaks, and it transcribes, separates the voices, classifies every line with a local language model and cuts the clips. Safe
clips are published on their own; doubtful ones wait for review in the Library, where you can listen, trim, split, join and fix
them. An assistant, with the same local model, explains how Clipper is used, answers about your projects and does what you ask it, with
your permission.

![From extraction to review in seven steps: extract, watch the progress, open the Library, listen, trim and approve a clip](docs/wiki/images/demo-extraer-revisar-en.gif)

Clips are exported as a [CrossVoice Overlay](https://over9th.com/crossvoice/) Profile (`.cvo`), or as audio files in any format with a
JSON and CSV catalog for other applications.

**Everything runs on your PC.** Audio, transcripts, voice profiles and clips never leave it. Clipper sends no error reports: besides
downloading its models and tools (at the first start, or when you switch on something that needs one) and the links you add as sources, its network contacts are an anonymous check for a
newer release on GitHub and, only when you ask the assistant for a template or a question about voice lines and with the permission you
choose, a few requests to wikis, and to Steam's guides and other pages if you let it, that carry only the search's words, taken from what
you wrote in that conversation, and the pages' titles or addresses.
«Informar en GitHub» copies the diagnostics, with names and paths replaced and never audio or transcripts, for you to paste into a
GitHub issue yourself.

**How to use it:** the [user's guide in the wiki](https://github.com/crossvoice/CrossVoiceClipper/wiki), in English and Spanish
([español](https://github.com/crossvoice/CrossVoiceClipper/wiki/Inicio)), walks through installing, voices, extraction, the
Library and exporting, with short animations of each step.

## Download

The installers are on the [releases page](https://github.com/CrossVoice/CrossVoiceClipper/releases):

- **Windows 10 or 11 (x64):** `CrossVoiceClipper-<version>-windows-x64-setup.exe`. It installs for your user only, with no
  administrator rights, and carries everything it needs. The Windows app and its installer are signed.
- **Linux (Ubuntu LTS, x64):** `crossvoice-clipper-<version>-linux-x64.tar.gz`. Unpack it and run `./install.sh`; Clipper opens
  in your browser on `127.0.0.1`.

Each file has a `.sha256` beside it.

**What it needs:** an NVIDIA graphics card, an RTX 3070 or better recommended (older cards from the GTX 16 or RTX 20 series work with a
warning), 32 GB of system memory and about 40 GB free for the engine and the models, which Clipper downloads at its first start from their
public hosts. With less memory it suggests a lighter language model, which needs about 15 GB free.

**Languages:** the interface comes in 30. I write the Spanish and the English; the other 28 are translated by a language model and no
native speaker has read them yet, so a correction is welcome as an issue.

## Build from source

The .NET 10 SDK and Node 24 with npm 11.

```powershell
dotnet build CrossVoiceClipper.slnx -c Release
dotnet run --project tests/CrossVoiceClipper.Tests -c Release --no-build
cd src/CrossVoiceClipper.Web; npm ci; npm run build
```

On Linux build `tests/CrossVoiceClipper.Tests/CrossVoiceClipper.Tests.csproj` instead of the whole solution: the WPF desktop app is
Windows only, and the Host with the web client is what runs on Linux.

The web client's checks run against a real Host with the tests' fakes (Playwright, Firefox or Chromium):

```powershell
cd src/CrossVoiceClipper.Web
$env:CLIPPER_TESTS_EXE = "$PWD\..\..\tests\CrossVoiceClipper.Tests\bin\Release\net10.0\CrossVoiceClipper.Tests.exe"
npx playwright test
```

`tools/candidate/Build-Candidate.ps1` builds a runnable local candidate, and `tools/release/Build-Release.ps1` the Windows setup and
the Linux package. Data goes to `%LOCALAPPDATA%\CrossVoiceClipper` (Windows) or `~/.local/share/CrossVoiceClipper` (Linux);
`CROSSVOICE_CLIPPER_DATA` points it elsewhere for an isolated run.

| Folder | Content |
| --- | --- |
| `src/CrossVoiceClipper.Engine` | The engine: domain, application and infrastructure, with the contracts its clients use |
| `src/CrossVoiceClipper.Host` | The local API, over a named pipe for the desktop app or loopback HTTP for the browser |
| `src/CrossVoiceClipper.Desktop` | The Windows desktop app (WPF) |
| `src/CrossVoiceClipper.Web` | The web client (React and TypeScript), served by the Host on 127.0.0.1 |
| `src/inference` | The local inference process (transcription, voices, noise reduction) |
| `tests/CrossVoiceClipper.Tests` | The maintained tests, as a console program |
| `tools/` | Candidate and release builds, localization, UI checks |
| `docs/` | My working record: product design, technical architecture, decisions, state and reports |

## Documents

| Start with | Content |
| --- | --- |
| [Wiki](https://github.com/crossvoice/CrossVoiceClipper/wiki) | The user's guide, in English and Spanish |
| [Product Design](docs/source/product/product-design.md) | What Clipper is for |
| [Technical Architecture](docs/source/technical/technical-architecture.md) | Components, contracts and principles |
| [Decisions](docs/crossvoice-clipper/DECISIONS.md) | Every decision I took, with its reasons |
| [State](docs/crossvoice-clipper/PROJECT_STATE.md) | What exists and with what evidence |
| [Roadmap](docs/crossvoice-clipper/ROADMAP.md) | How the first version was built, slice by slice |

## License

Apache License 2.0, see [LICENSE](LICENSE) and [NOTICE](NOTICE). Third-party components and the tools Clipper downloads at its first
start are listed with their licenses in [THIRD-PARTY-NOTICES.txt](src/CrossVoiceClipper.Desktop/THIRD-PARTY-NOTICES.txt) and in
Clipper's Settings. The CrossVoice name and logo are not covered by the license.
