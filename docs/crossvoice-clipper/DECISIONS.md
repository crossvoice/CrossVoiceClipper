# Current decisions

My decisions in the order they were made (D1, D2, ...). Each states the date, what
was decided and why. A later decision that supersedes an earlier one says so explicitly.

## D1 · 2026-11-18 · New project from the prototype

I create CrossVoice Clipper as a new project in
`%USERPROFILE%\CrossVoiceClipper`, starting from the prototype
`%USERPROFILE%\CVSoundboard`, with its own Git repository.

Reason: renaming the prototype folder in place would force every episode to be
prepared again, because its preparation fingerprint includes absolute model paths.
The prototype stays as a read-only reference. Basis:
[prototype assessment](../origin/PROTOTYPE-ASSESSMENT-20261118.md).

## D2 · 2026-11-18 · Working structure like CrossVoice

I set up a working structure similar to CrossVoice's:

- persistent state documents;
- product and architecture specifications;
- a documentation authority index.

It is kept proportionate for a project that is just starting: short living
specifications, brief decisions and a separate chronology.

## D3 · 2026-11-18 · Scope of the first version

The first version covers multi-voice sources: several characters in the same source,
as in series. It also covers special non-speech categories, such as laughter, screams
and crying, as well as speech phrases. D35 lists the special sounds.

## D4 · 2026-11-18 · Positioning

CrossVoice Overlay is the problem and CrossVoice Clipper is a solution: not the only
one, because the Overlay community is free to produce audio however it likes.
Clipper fills that gap and can also serve other third-party applications.

## D5 · 2026-11-18 · Technology and architecture close to CrossVoice Overlay

Technology and architecture stay as close as possible to CrossVoice Overlay:

- C# on .NET 10;
- a WPF desktop client;
- a GUI-independent Engine that owns the reusable semantics, with the desktop as a client;
- the same engineering practices.

Open technical question, to be settled by measurement in the first technical slice:
how to host the audio models that the prototype ran in Python (Whisper, ECAPA, AST,
laughter detection). The options are ONNX inside .NET or a separate inference process
behind an Engine contract, as llama-server already is. D42 sets how it is settled: both
options are measured in slice S1.

## D6 · 2026-11-18 · Start from scratch

The first version migrates nothing from the prototype: no projects, preparations,
reviews or published clips. The prototype keeps working with its own projects.

## D7 · 2026-11-18 · Incremental distribution

Start small, the way CrossVoice Overlay was built: each slice leaves a cumulative,
runnable local candidate. Installer builds come later, once the candidates mature.

## D8 · 2026-11-18 · Two export paths

Clipper exports both:

- a CrossVoice Overlay Profile (`.cvo`) ready to import;
- a folder of WAV files with a catalog, usable by third-party applications.

Extended by D17: exports go through global profiles in any audio format.

## D9 · 2026-11-18 · Documentation language

Repository documentation, code and commit messages are in English, as in CrossVoice.
The initial
commit, written in Spanish before this decision, stays as it is.

## D10 · 2026-11-18 · Interface languages

The first version's interface is in Spanish and English. All user-facing text goes
through resource catalogs with stable keys from the start, so more languages can be
added later with CrossVoice Overlay's incremental translation workflow.

## D11 · 2026-11-18 · Global models

Models belong to the application, not to each project:

- one model library;
- one active model selection and one set of load settings for every project;
- no per-project override.

The prototype kept them per project. D22 defines what happens to pending clips when
the active model changes.

## D12 · 2026-11-18 · Global categories with templates

Categories are managed globally, with several template profiles: named sets of
categories. When a project is created, it uses the template selected at that moment.
The prototype kept categories per project.

Open, to settle in the categories slice: whether a later change to a global category
or template reaches projects that already exist. Resolved by D21.

## D13 · 2026-11-18 · Characters and voices stay per project

Each project defines its own characters and confirms their voices, as in the
prototype. There is no global voice library.

## D14 · 2026-11-18 · Global audio settings with per-project override

Audio settings, such as background noise reduction, have an application-wide default
that a project may override when its audio needs it.

## D15 · 2026-11-18 · Voice recognition threshold per voice

Each voice (character) of a project has its own recognition threshold: minimum
similarity and margin against other voices. It starts from an application-wide default,
so a hard voice can be tuned without touching the others. In the prototype I
lowered Mando's minimum to 0.50.

## D16 · 2026-11-18 · Global library folder

Clips are stored under one library root folder chosen in the application settings,
with one subfolder per project. The prototype let each project choose its output folder.

## D17 · 2026-11-18 · Global export profiles in any audio format

Exports are configured through global export profiles that can be chosen when
exporting any project. A profile can produce any audio format (WAV, FLAC, Opus or
others), and there is also the `.cvo` Profile for CrossVoice Overlay.

This extends D8: the third-party export is no longer limited to WAV. D26 fixes the
file naming, so it is not part of a profile.

## D18 · 2026-11-18 · Automatic language per source

The transcription language is detected automatically for each source, as in the
prototype, and the user can correct it by hand when detection is wrong.

## D19 · 2026-11-18 · Clip duration limit as a global setting

The maximum clip duration is an application-wide setting with a default of 10 s.
Extraction and review respect it. The prototype had a fixed under-10 s rule.

## D20 · 2026-11-18 · Lossless masters in WAV and Opus for Overlay

Each clip's master in the library is a WAV file, 48 kHz mono, as in the prototype:
immediate reading and editing, and compatible with everything.

- The `.cvo` export uses the audio format Overlay loads by default, Opus.
- When a library exported as WAV is dragged into Overlay, Overlay converts it itself,
  as it does today.

## D21 · 2026-11-18 · Versioned category templates with explicit update

Category templates are versioned. A project keeps the template version it was created
with. When the template changes, the project shows that a new version exists, and the
user decides whether to update after seeing what the update affects.

This resolves the question left open in D12.

## D22 · 2026-11-18 · Model changes keep and mark pending clips

When the active global model changes (D11), pending clips classified with the previous
model are kept and marked with the model that classified them. Reclassifying them is an
explicit action, per project.

## D23 · 2026-11-18 · Overlay Profile mapping

In a `.cvo` export, each category becomes an Overlay command and its clips become that
command's variants. How variants are played (alternating or not) is Overlay's
responsibility, not Clipper's.

## D24 · 2026-11-18 · Automatic publication of safe clips only

Clips that pass every control (voice, category, boundaries, background) are published
to the library automatically. Doubtful clips wait for my review. This is the
prototype's policy.

## D25 · 2026-11-18 · Source types in the first version

The first version accepts, as the prototype did:

- local video or audio files;
- folders;
- individual YouTube or Twitch links, downloaded locally. Playlists, live streams and
  DRM content are excluded.

## D26 · 2026-11-18 · Fixed export file naming

Exported audio files use the prototype's fixed naming pattern: character, category,
number and the clip's text, with the extension of the chosen format. For example,
`Mando_follow21_now_come_with_me.wav`.

Export profiles therefore set the target and the audio format, but not the file
naming. This narrows D17.

## D27 · 2026-11-18 · One character per `.cvo`, on one page

When exporting a `.cvo`, the user chooses which character to export, and all of that
character's commands go on a single page. Arranging pages is left to the user, inside
Overlay.

## D28 · 2026-11-18 · Built-in category templates

The application ships two category templates.

1. **Game communication:** the prototype's categories, as used in its Collinfurze
   project: yes, no, help, insult, intimidate, sorry, laugh, thanks, friendl, retreat,
   hold, hello, follow, battle and respect. The prototype's rules explicitly keep
   «friendl» as a category name, and it is kept here too unless I decide
   otherwise.
2. **Squire Boy:** the commands of CrossVoice Overlay's Squire Boy Profile, read from
   my export `Test - Squire Boy.cvo` (format version 8):
   - Personal: Yes, No, Sorry, Thanks, Hello, Laugh, Welcome, Help, Confused;
   - Tactical: Follow Me, Attack, No ammo, Defend, Reviving, Revived, Enemy, Retreat,
     Someone died;
   - Emote: Taunt, Mock, Cheers, Agreement, Bye, Sit, Whinging, Friendly;
   - Independent slot: Battlecry.

The Profile only carries command names. Each category's definition still has to be
written.

## D29 · 2026-11-18 · Built-in export profiles

The application ships four export profiles:

- CrossVoice Overlay (`.cvo`, Opus audio);
- WAV 48 kHz;
- FLAC;
- Opus / OGG.

The three audio-folder profiles include the catalog.

## D30 · 2026-11-18 · Catalog in JSON and CSV

An audio-folder export writes its catalog twice: as JSON, complete and versioned, for
programs, and as CSV for spreadsheets.

## D31 · 2026-11-18 · NVIDIA, AMD and Intel GPUs

Clipper targets NVIDIA, AMD and Intel GPUs.

- Only NVIDIA can be tested on my PC, but AMD and Intel are not abandoned
  because of that.
- Acceleration on each vendor depends on what the local model runtime supports in each
  scenario.
- The design stays vendor-neutral; qualification evidence states the vendor it was
  measured on.

## D32 · 2026-11-18 · Clip text translation

The first version translates each clip's text with the local model into the interface
language, Spanish or English. Translation helps to search and understand clips from
other languages. A failed translation never stops an extraction.

## D33 · 2026-11-18 · Error reports with consent

Clipper's error reports go out only with the user's consent, as Overlay's do in its beta, and never include audio, transcripts or
voice profiles. This was the one exception to Clipper's local-only processing until D197, since which Clipper sends no report: the user
posts the copied diagnostics on GitHub.

## D34 · 2026-11-18 · Independent application linked from Overlay

Clipper is an independent application, with its own installer and its own section on
the CrossVoice website. Overlay can link to it. Each application evolves at its own pace.

## D35 · 2026-11-18 · Special sounds in the first version

The first version detects four groups of non-speech vocal sounds:

- laughter;
- screams;
- crying and whimpering;
- sighs and effort sounds (grunts, panting).

This makes D3's «laughter, screams, crying, and more» concrete.

## D36 · 2026-11-18 · Per-project category switches

After creation, a project can turn the categories of its template on and off. Creating
or editing categories only happens in the global category management (D12).

## D37 · 2026-11-18 · Review screen as in the prototype

The first version's review screen works like the prototype's: a full clip-by-clip
editor, driven with the mouse. This replaces the assessment's proposal of
keyboard-first, batch review.

## D38 · 2026-11-18 · Guided model download with recommended models

On first start, a guided assistant shows which models are needed, their size and the
GPU memory they use, and downloads them verified.

- It offers a list of recommended models that I have tried. One example is the
  Qwen 3.5 model already installed, light and suited to this task.
- The list can change when a better model appears, for example a future Qwen 4, so it
  is maintained data, not a fixed rule.

## D39 · 2026-11-18 · Overlay's visual language with a blue accent

Clipper uses CrossVoice Overlay's visual language (colors, typography, components and
copy style), so the two applications read as one family. The one difference is the
accent: Overlay's characteristic pink becomes **blue**, which evokes editing.

I set no preference about color themes, so they follow Overlay's visual
language unless decided otherwise. D53 sets the reference: the latest published
version of Overlay.

## D40 · 2026-11-18 · One extraction queue per project

Each project has its own extraction queue, and only the open project is processed, as
in the prototype.

## D41 · 2026-11-18 · New-version notice like Overlay

Once per start, Clipper checks the CrossVoice website for a newer version and, if there
is one, shows a notice with a Download action. It never installs anything by itself.
This follows CrossVoice Overlay's behavior.

## D42 · 2026-11-18 · Model hosting decided by measurement

I have no preference between the two model-hosting options (D5). The first
technical slice measures both against the same criteria, and the result decides:

- ONNX Runtime with DirectML, whisper.cpp and llama.cpp, all from .NET;
- a separate Python inference process with the prototype's models.

The criteria are accuracy against the prototype, GPU memory, latency, installation
cost and vendor neutrality (D31).

## D43 · 2026-11-18 · Category definitions drafted from the prototype's suggestions

I draft and review the definitions of the built-in templates' categories
(D28). They start from the prototype's 50 category suggestions
(`assets/category-suggestions.v1.json` in the prototype), where one fits. Each
suggestion carries a definition, examples, exclusions and aliases, in Spanish.
Categories without a suggestion, such as Sit or Whinging, are written from scratch.

## D44 · 2026-11-18 · The recommended list covers the LLM only

The recommended model list (D38) covers the language model used for classification and
translation, starting with Qwen 3.5. The audio models (speech recognition, speaker
embeddings and sound events) are fixed by each Clipper version.

## D45 · 2026-11-18 · Encoding of the built-in export profiles

- **Opus** (the `.cvo` profile and the Opus / OGG profile) uses the same parameters as
  CrossVoice Overlay's own conversion.
- **WAV and FLAC** are lossless, 48 kHz mono, the same as the master (D20).

## D46 · 2026-11-18 · Minimal `.cvo` content

A `.cvo` generated by Clipper contains only the character's page and its slots with
their variants (D23, D27). Shortcuts, appearance and the other data an Overlay export
normally carries are not generated; the user completes them in Overlay after importing.

The export contract must confirm that Overlay accepts such a Profile, and which fields,
if any, it requires.

## D47 · 2026-11-18 · Error reports marked as Clipper

Clipper's error reports (D33) name the application as Clipper. Until they existed, diagnostics stayed local. Superseded by D197.

## D48 · 2026-11-18 · Catalog fields

The catalog of an audio-folder export (D30) carries, per clip:

- file;
- character;
- category;
- text;
- translation;
- source;
- start and end in the source;
- duration;
- approval (person or system);
- model that classified it;
- date;
- SHA-256 fingerprint.

## D49 · 2026-11-18 · First-version acceptance

The first version is accepted when two real projects work end to end:

- one with a local audio or video source, such as Mandalorian;
- one with a link source, such as Escape from Tarkov.

End to end means from the source to a `.cvo` imported into Overlay and listened to by
me, without blockers. Mandalorian's previous source files no longer exist, so
that project needs its sources again.

## D50 · 2026-11-18 · A simpler layered structure

The solution has three main projects, plus tests:

- **`CrossVoiceClipper.Engine`:** domain, use cases, pipeline and infrastructure
  (storage, media, models, exports, reports) as internal layers in folders and
  namespaces. It stays GUI-independent (D5).
- **`CrossVoiceClipper.Host`:** the long-lived Engine process with the local API and
  progress events.
- **`CrossVoiceClipper.Desktop`:** the WPF client, which talks only to the Host's API.

I preferred this to the finer split CrossVoice Overlay uses (separate Core,
Persistence, Audio, Localization and Reporting projects).

## D51 · 2026-11-18 · Overlay's conventions, not its code

Clipper takes CrossVoice Overlay's conventions and styles without depending on its
code. Each application evolves at its own pace (D34).

A change Overlay needs for Clipper, such as accepting a minimal `.cvo` (D46) or
Clipper-marked reports (D47), is a separate task made in the CrossVoice
repository under that repository's own rules.

## D52 · 2026-11-18 · Visual design proposals before building

Visual design is drawn as PNG mockups, in two stages:

- **an initial visual design phase before S0**, covering the main screens, to fix the
  visual direction;
- **inside each slice with interface work**, before implementing it, the slice's
  screens are drawn and settled.

## D53 · 2026-11-18 · Mockups as HTML rendered to PNG

I produce the mockups as HTML rendered to PNG:

- exact colors, typography and components of CrossVoice Overlay's visual language,
  with the blue accent (D39);
- editable and versioned in the repository, with their HTML sources;
- two or three alternatives per screen.

The visual reference is the **latest published version of Overlay**, not Overlay's
older mockups, which may be out of date. At the time of this decision, that version
is installer 0.15.01 (CrossVoice commit `f1c07205`, 2026-11-17). Its look is taken from
the source at the published commit and from the installed application.

## D54 · 2026-11-18 · Roadmap and specifications settled

I settle:

- the [roadmap](ROADMAP.md), with slice SD and slices S0–S11;
- the [Product Design](../source/product/product-design.md) 0.12;
- the [Technical Architecture](../source/technical/technical-architecture.md) 0.12.

Work starts with slice SD (visual direction). Later changes
to these documents follow the usual rules: a decision first when the meaning changes.

## D55 · 2026-11-18 · Screens chosen in the SD mockups

I choose one alternative per screen in the
[SD mockups](../design/sd-visual-direction-20261118/README.md):

| Screen | Choice |
| --- | --- |
| 01 Projects | B · list with a side panel that shows the selected project's next step |
| 02 Project overview and navigation | A · tabs under the project banner, in work order |
| 03 Sources | A · source list with per-source detail (episodes, language, range) |
| 04 Voices | A · characters and sample confirmation; no separate single-voice shortcut |
| 05 Extraction | B · totals on top and the stages of each episode |
| 06 Review | A · pending list and editor, as in the prototype (D37) |
| 07 Library and export | A · library table with an export panel always visible |
| 08 Categories and templates | A · templates first, with the template's categories and the category editor |

These choices, with the [visual system](../design/visual-system/VISUAL-SYSTEM.md), are the
reference for the screens built in later slices. Each slice still draws its own
detailed mockups before it builds them (D52). Screens 09 (models page and first-start
download) and 10 (export profiles) are still to be settled.

## D56 · 2026-11-18 · Slice SD done

I settle SD screens 09 (models page and first-start download, which coexist)
and 10 (export profiles), and close slice SD. The
[visual system](../design/visual-system/VISUAL-SYSTEM.md) and the screens chosen in D55
are now the visual reference for slices S0–S11. Each slice with interface work still
draws its own detailed mockups before building them (D52).

## D57 · 2026-11-18 · Windows only

After weighing Linux support, I keep Clipper a Windows-only application.
Linux and macOS are out of scope for the first version and are not prepared for:

- the desktop stays WPF (D5, D50), with Overlay's WPF conventions copied as they are
  (D39, D51);
- Windows-only technologies are allowed where they fit, such as DirectML among the
  model-hosting options measured in S1 (D42);
- no cross-platform abstraction is built for a platform that is not targeted;
- the installer, the version notice and acceptance are Windows only (S10, S11).

Reasons: CrossVoice Overlay, the main consumer of Clipper's exports, runs only on
Windows, and only Windows can be tested on my hardware. Consequence I accept:
supporting Linux later would mean rebuilding the desktop client, while
the Engine and the Host would mostly carry over.

**Superseded by D140 (2026-12-08):** Linux enters through a web client, before S11.

## D58 · 2026-11-18 · Screens and behavior chosen in the S0 mockups

I choose one alternative per screen in the
[S0 mockups](../design/s0-foundation-20261118/README.md):

| Screen | Choice |
| --- | --- |
| 11 First start: language and library | A · language and library folder on one panel |
| 12 Projects with no projects | B · the 01 B layout with an inline name field and a library panel |
| 13 Create and rename | A · a dialog, reused for rename (F2) |
| 14 Delete | A · a confirmation window, with «Cancelar» as the default button |
| 15 Settings | B · grouped rows; the library folder change uses dialog C |
| 16 Errors and diagnostics | A · a banner on the page, with diagnostics in a separate window |
| 17 Empty project, opened | B · every tab in work order, with the ones not built yet disabled |

I also settle the behavior drawn with the mockups:

- **Unique names:** two projects cannot share a name, because each project's subfolder
  carries its name.
- **Rename:** the subfolder takes the new name. If Windows blocks it (for example an
  open file), nothing changes and a typed error says why.
- **Delete:** the project's subfolder goes to the Windows Recycle Bin. When the folder
  is too large for the Recycle Bin, Clipper warns before acting, since Windows would
  delete it permanently.
- **Library folder change:** two options, either move the projects to the new folder
  (copy, verify, then remove from the old one) or use the new folder as it is and leave
  the current projects where they are. «Importar biblioteca» in 01 B is covered by the
  second option.
- **Diagnostics:** local events are kept for 7 days.

## D59 · 2026-11-18 · Corrections from the first S0 check, and the loading screen

After trying the S0 candidate, I change:

- **Version in the caption:** the version shows in the window caption next to the name,
  as in Overlay, and not in Settings. Settings' Help group keeps a «Licencias de
  terceros» row.
- **One way to create the first project:** with no projects, the page offers only the
  empty state's name field. The header's «Crear proyecto» button appears with the first
  project.
- **Flags in the language selectors:** each language shows its flag next to its native
  name, with the same flag images as Overlay.
- **Loading screen (screen 18 B):**
  - Overlay's cold-start splash, with its «shuffling layers» animation and the same
    behavior. The live layer is in Clipper's blue (from a light tint of the accent through
    `#58A6FF` to `#3694FF`) and draws the bars of Clipper's own logo, over a background with
    a faint blue glow.
  - The 30 phrases drafted in the
    [S0 mockups](../design/s0-foundation-20261118/README.md#18-loading-screen) are taken
    as drafted: Overlay's phrases that are not about Overlay, plus Clipper's own.
  - No minimum time: as in Overlay, it closes as soon as the main window is ready, even
    though a normal start shows it for only about 0.2 s.

## D60 · 2026-11-18 · Slice S0 done

I try the S0 candidate (`artifacts/candidates/s0`, version 0.1.0) with the D59
corrections and the loading screen, and close slice S0. Its code, tests, tools and
documents are the base that S1 and later slices extend.

## D61 · 2026-11-18 · GPU processing only

By design, Clipper processes audio and runs its models on the GPU only. There is no CPU
processing path.

- A PC without a compatible GPU gets a clear message that Clipper needs one, instead of
  a slow fallback.
- Vendor neutrality stays (D31): NVIDIA, AMD and Intel GPUs are all valid.
- S1's measurement drops its CPU configurations.
- In the S1 mockups, the «no acceleration, works on the processor» problem becomes the
  «a compatible GPU is needed» message.

Reason: the S1 measurement showed the whole chain about 25–30 times slower on a 16-core
CPU than on the RTX 5090. A large project would take many hours. Part of that figure is
estimated, because the LLM was not run on the CPU.

## D62 · 2026-11-18 · Minimum GPUs

Clipper's minimum GPUs are:

- **NVIDIA:** GeForce RTX 3070 or newer;
- **AMD:** Radeon RX 7000 series or newer.

Intel GPUs are out of scope: Intel is not worth it. This replaces
the Intel part of D31; NVIDIA and AMD stay.

- The floor is about the GPU generation. A card at or above it has at least 8 GB.
- **The LLM fits that memory:** the recommended model is Qwen 3.5 4B (D44), which I
  have tried and find light and well suited to the task. In S1 it used 2.8–3.6 GiB, so
  option A fits an 8 GB card with the LLM loaded during the audio stages (about 5.8 GiB).
  Heavier models stay optional and are flagged when they do not fit.
- Cards below the floor get the same «a compatible GPU is needed» message as a PC without
  a GPU (D61). Whether a card below the floor is refused outright or only warned is
  decided with the installer (S11).
- No card at the floor can be tested on my PC, which has an RTX 5090 and the
  Ryzen's integrated AMD GPU. Qualifying the floor needs access to an RTX 3070 and an
  RX 7000 card.

Reason: the S1 measurement and the hardware floor of option B (report §2.6). This sets
the GPUs Clipper is designed and qualified for. The NVIDIA floor was first set at the RTX
3080 and lowered the same day to the RTX 3070 (8 GB), since Qwen 3.5 4B fits.

## D63 · 2026-11-18 · Model hosting: option B

I chose option B of D42 for quality, after reading the
[S1 measurement report](reports/S1-MODEL-HOSTING-20261118.md), which favored option A.

Clipper hosts its models in a separate, long-lived Python inference process with the
prototype's models and calls, behind an Engine contract:

- **transcription:** faster-whisper (CTranslate2) with large-v3-turbo, float16 on CUDA, batched
  with its own Silero VAD;
- **voices:** SpeechBrain ECAPA on PyTorch;
- **special sounds:** AST and the laughter ResNet on PyTorch;
- **LLM:** llama.cpp's llama-server as its own long-lived process, with Qwen 3.5 4B as the
  recommended model (D44);
- **processes:** the Host starts and supervises both processes, so there is still no
  process per action. The protocol is JSON messages, which cost 0.2–1.2 ms per request
  in S1.

Reasons:
- the best transcription on the S1 fixtures: no hallucinations, and the engine I
  already validated in the prototype;
- about 4–5 times faster than option A on NVIDIA;
- the same voices, special sounds and LLM as option A.

Accepted costs:
- a Python environment with PyTorch for CUDA: about 3.5 GB to download and up to 8.3 GB
  on disk, which the provisioning can try to trim;
- NVIDIA through CUDA, which needs a driver of the 570/572 series or later;
- on AMD, transcription needs a CTranslate2 built for ROCm and covers only part of the
  RX 7000 cards and no RX 9000 (report §2.6). How AMD fits D62 is still open.

The ONNX exports and whisper.cpp from option A are not used. The report keeps their
evidence.

## D64 · 2026-11-18 · NVIDIA only in the first version

With option B (D63), transcription on AMD would need a CTranslate2 that Clipper builds for
ROCm, covering only part of the RX 7000 cards and no RX 9000, with no Radeon card available
to test it. I decide:

- the first version supports NVIDIA only: GeForce RTX 3070 or newer (D62);
- AMD support is left for a later version, once CTranslate2 with ROCm on Windows matures and
  covers recent Radeon cards. It is not prepared for in the first version beyond keeping
  vendor-specific code in the inference process;
- this replaces the AMD part of D62 and, for the first version, of D31. D62's NVIDIA floor
  and D61's GPU-only processing stay;
- a PC without a supported NVIDIA card gets the «a compatible GPU is needed» message.

## D65 · 2026-11-18 · Screens chosen in the S1 mockups

I choose one alternative per screen in the
[S1 mockups](../design/s1-models-20261118/README.md):

| Screen | Choice |
| --- | --- |
| 21 Models page | A · cards: the active model strip with «Liberar memoria», the recommended LLM cards, «Importar modelo…», the verified audio models and the model folder |
| 22 First-start model step | B · «Continuar» works at once; the download goes on in the background with its progress in the navigation, and projects can be created meanwhile |
| 23 Problems | A · S0's rule (16 A): a banner for what affects the whole download or Clipper, and the row state for one model |

The chosen screens are redrawn before they are built: the provisioning of option B's
Python environment, the final sizes, and the NVIDIA-only message of D64.

## D66 · 2026-11-18 · Behavior of the S1 screens

I settle the open questions of the S1 screens (D65):

- **Import:** «Importar modelo…» is in S1, as drawn in 21 A, to use an LLM file already on
  the PC. An imported model is marked as not tried by CrossVoice.
- **LLM loading:** the LLM loads when an extraction starts or with «Cargar ahora», and stays
  loaded until «Liberar memoria» or until Clipper closes.
- **Model folder:** fixed under the application data in the first version.
- **Removing an LLM:** a downloaded LLM that is not active can be removed to recover space.
- **Recommended list:** it starts with Qwen 3.5 4B only. Other models join once I have
  tried them (D38).

## D67 · 2026-11-18 · S1 screens redrawn, and the GPU check

I settle the redrawn S1 screens (21 A, 22 B with B2, 23 A). They show:

- option B's «Motor de los modelos» (3,7 GB);
- the real sizes: 8,4 GB to download and about 13 GB on disk;
- Qwen 3.5 4B at about 3,3 GB of GPU memory;
- an imported model with «Usar» and «Quitar».

I also choose the technical rule for the minimum GPU (D62): an NVIDIA card of the
Ampere generation or later (compute capability 8.6 or more) with at least 8 GB, and a driver
recent enough for the inference engine. The rule admits the RTX 3050 8 GB, 3060, 3060 Ti and
4060 as well, which are slower than the RTX 3070 but have enough memory. It does not depend
on a list of model names.

## D68 · 2026-11-18 · Slice S1 done

I try the S1 candidate (`artifacts/candidates/s1`, version 0.2.0) and close
slice S1:
- the first-start model download;
- the Models page;
- loading and releasing the LLM;
- importing GGUF files.

Its model store, provisioning, inference process and llama-server runtime are the base that
S2 and later slices extend.

My check also showed two display defects, corrected after closing the slice, with no
effect on data or models (see the [experiment log](EXPERIMENT_LOG.md)):
- errors in the Diagnostics window from the busy bar's animation;
- the used space counting hard-linked imported models.

## D69 · 2026-11-18 · Screens chosen in the S2 mockups

I choose one alternative per screen in the
[S2 mockups](../design/s2-categories-20261118/README.md):

| Screen | Choice |
| --- | --- |
| 31 Categories and templates | A · three columns: templates, the template's categories as grouped chips with draft marks, and the category editor; publishing from the bar under the template |
| 32 Create a project | B · one card per template in the create dialog, with its version, count and first categories; the empty Projects page keeps one way to create the first project, with a template list (32 C) |
| 33 Project categories and audio | B · a last «Ajustes del proyecto» tab with the template and its version, the category switches and the audio override |
| 34 Template update | B · a page comparing the two versions, with the effect on the project per row; the user ticks which new categories to switch on |
| 35 Global settings | B · a «Procesado» group with a five-step voice strictness scale («Personalizar» shows the two values) and a 2–30 s duration slider |

The state sheets of 31 and 33 apply to the chosen alternatives.

## D70 · 2026-11-18 · Behavior of the S2 screens and the definitions settled

I settle the behavior of the S2 screens (D69) as drawn in points 1–11 of the
[S2 mockups](../design/s2-categories-20261118/README.md#proposed-behavior);
point 12 is answered by D71:

- **Built-in templates are read-only** and are updated by Clipper versions; changing one means
  duplicating it, and a copy no longer receives those updates.
- **A category belongs to one template;** duplicating makes an independent copy.
- **Draft and publish:** edits go to a draft that saves itself, and «Publicar versión N» creates
  the next version. No project changes until the user updates it (D21).
- **Each project keeps its own copy** of its template version with its switches, so editing or
  deleting a template never breaks a project. Projects from earlier candidates choose a template
  once. At least one category stays on.
- **Names are not translated** (export names and `.cvo` commands). Built-in definitions,
  examples and exclusions exist in Spanish and English; a user's own text shows as written.
  Which text classifies is measured and decided in S5.
- **Updates and clips:** a removed category's clips stay, marked as retired; a renamed category
  exports under its new name, which also gives a new Overlay command on the next `.cvo` export;
  a redefined category's pending clips are marked for explicit reclassification, extending D22
  from model changes to definition changes.
- **Exclusions describe what does not belong** without naming other categories.
- **Settings:** noise reduction on by default with a per-project override (D14); a voice
  strictness default of minimum similarity 0.65 and margin 0.10, tuned per voice in S4 (D15);
  a maximum clip duration of 10 s, from 2 to 30 s, global only (D19). The roadmap's S2 wording
  that listed the duration limit among project overrides is corrected.

I also settle every open point of the
[definitions draft](reports/s2-category-definitions/REVIEW.md) (D43): friendl and Friendly mean
friendship and reassurance; Welcome is the reply to thanks; Someone died covers any death;
Revived covers both being back up and having revived someone; Sit is sitting down or resting;
Taunt dares and Mock ridicules; laugh and Laugh take only wordless laughter; Whinging also takes
wordless sobbing.

## D71 · 2026-11-18 · Built-in categories for every special sound group

The built-in templates get categories for the special sounds that had none, so no detection of
S6 is left without a category (this changes D28):

- **Game communication:** `cry` (crying and whimpering), `scream` (screams of pain, fear or
  shock) and `effort` (sighs and effort sounds), after its 15 categories: 18 in total.
- **Squire Boy:** `Scream` and `Effort` in the Emote group; laughter, war screams and crying
  already have Laugh, Battlecry and Whinging: 29 in total.

Squire Boy therefore has two commands more than Overlay's Squire Boy Profile.

## D72 · 2026-11-18 · Built-in templates are editable

After trying the S2 candidate, I make the built-in templates editable. This
replaces the first point of D70, which kept them read-only:

- **Editing:** the categories of «Game communication» and «Squire Boy» are edited like a user
  template's, in a draft that saves itself and is published as a new version. They still cannot
  be renamed or deleted, because Clipper recognizes them by them, and they can still be
  duplicated.
- **Improvements from Clipper:** when a later Clipper version brings a new version of a built-in
  template, it is published on its own if the user never edited that template. If the user did,
  Clipper keeps the user's version and asks: «Usar la de Clipper» publishes Clipper's version as
  the next one, and «Mantener la mía» keeps the user's until a further Clipper version.
- As with any version, no project changes until the user updates it (D21).

## D73 · 2026-11-18 · Category page in the prototype's arrangement, with its suggestions

After trying the S2 candidate, I adopt the prototype's Categories arrangement and
tools. This refines screen 31 A (D69):

- **Arrangement:** templates stay on the left. On the right, the selected template's categories
  sit across the whole width as chips, with «Buscar categoría…», the count and «+ Añadir
  categoría»; the selected category's editor sits below them, with its fields on the left and
  its examples and exclusions on the right. When the window is short, the chips and the editor
  scroll together instead of squeezing the editor.
- **Chip «x»:** every chip carries an «x» that removes the category from the draft, as the
  «Quitar de la plantilla» button does.
- **Suggestions:** a new category opened without a definition shows the prototype's 50 category
  suggestions on the editor's right: a search, a group filter and a list with «Usar». «Usar»
  fills the category's name, type, sounds and texts in Spanish and English; «Deshacer» puts back
  what it had. Suggestions the template already has (by name or alias) are not listed. The
  suggestions are Engine data, translated from the prototype's catalog.

## D74 · 2026-11-18 · Categories have no groups in the interface

Looking at the new arrangement, I drop «Grupo» to save space: every template's
categories form one list, in template order. The Categories page shows no group titles and the
editor and «Añadir categoría» no group field; a project's switches and the version comparison
show no groups either. This replaces the grouped chips of 31 A and 33 B (D69) and the group of
the category definition (D70). The Engine keeps the optional group a stored category may carry,
so nothing stored is lost, but the Desktop no longer shows or sets it.

## D75 · 2026-11-18 · Slice S2 done

I try the rebuilt S2 candidate (`artifacts/candidates/s2`, version 0.3.0) and close
slice S2:
- global category templates with versions, self-saving drafts and publishing;
- the built-in «Game communication» and «Squire Boy», editable, with Clipper's later versions
  (D72);
- the Categories page in the prototype's arrangement, with suggestions, a chip «x» and no
  groups (D73, D74);
- creating projects with a template, the «Ajustes del proyecto» tab and the template update;
- the processing settings.

Its templates, project copies and settings are the base that S5 classification and the later
slices read.

## D76 · 2026-11-18 · Sources keep a lossless audio copy in the project

At the start of slice S3, I chose that every source keeps its own audio inside
the project's folder instead of working on the original file. Clipper extracts only the audio,
lossless, as 48 kHz mono FLAC (about 120–140 MB for a 40-minute episode). The original can then
be moved, deleted or disconnected without stopping anything, which fixes the prototype's
disconnected source that blocked every other source. Link sources also keep only the audio; the
downloaded video is deleted once its audio is copied.

## D77 · 2026-11-18 · yt-dlp updates itself, verified

YouTube changes often and a fixed yt-dlp stops working within weeks; since November 2025
yt-dlp also needs Deno for YouTube. I choose that Clipper uses the official
`yt-dlp.exe` and updates it from its official releases, verifying the signed checksums they
publish, at most once a day or when a link fails. It is the only piece that updates outside a
Clipper version. FFmpeg and Deno stay pinned and verified like the models (S1).

## D78 · 2026-11-18 · Folder sources are watched

I choose that a folder source follows its folder: while Clipper is open, new files that
appear in the folder are added to the source without asking. Clipper does not run in the
background to watch folders when it is closed. The details are drawn with the S3 mockups.

## D79 · 2026-11-18 · S2 corrections after a review

A review of the D72–D74 changes, run after S2 was done (D75), found 11 issues, all
fixed. The behavior that changes:

- **«Deshacer»** after «Usar» puts back the category's name, type, sounds and texts, and offers
  the suggestions again. It shows only while the category is new in the draft; publishing,
  discarding or taking Clipper's version ends it.
- **«Usar la de Clipper»** asks for confirmation when it would discard unpublished changes,
  like «Descartar cambios». «Descartar cambios» says that a waiting Clipper version may be
  published in its place.
- **A waiting Clipper version** is published on its own once the user's edits are gone (the
  draft discarded, at once or before the next start), as if they had never been made (D72).
- **A group alone is not a change** (D74): it marks no category as changed and needs no
  publishing.

## D80 · 2026-11-18 · Screens chosen in the S3 mockups, and their behavior

I choose one alternative per screen in the
[S3 mockups](../design/s3-sources-20261118/README.md):

| Screen | Choice |
| --- | --- |
| 41 Sources tab | B · one table, folders unfolding into their episodes, the language changed in the row; a file's preview and range open in a side panel |
| 42 Add a source | A · a dialog with Archivos, Carpeta and Enlace, the link checked before it is added; with C for a project that has no sources yet |
| 43 Preview, range and language | A · the waveform with blue edges to drag and the range's times in two fields |

The sheet of states of 41 applies to the chosen alternative. I also settle the ten
points of behavior drawn in that README: one source per file, folders with their subfolders,
links checked and refused with a reason; the audio copy (D76); identity by audio content;
the stages up to «Lista para preparar»; language detected from five pieces, «poco seguro» when
they disagree, never replacing a hand choice; a range for a single file or link; watched folders
that add finished files and delete nothing on their own (D78); a removed source's copy to the
Recycle Bin; FFmpeg, Deno and yt-dlp downloaded with the engine (D77); missing space as a page
banner.

## D81 · 2026-11-19 · A doubtful language means the clear pieces disagree

Trying the S3 candidate on a project of 25 episodes, I saw «poco seguro» on 6 whose clear
pieces all said English. Long music and action stretches left only one or two pieces at 0.7 or
more, and the built rule wanted three in agreement. That was stricter than D80, which marks a
language as «poco seguro» when the pieces disagree. I chose:

- a file's language is doubtful only when no piece is clear, or when the clear pieces disagree
  (the most given language has under 75 % of them); one clear piece with nothing against it is
  enough;
- the mark is worked out from each file's stored counts, so files detected before this change
  follow it without being listened to again.

Alternative considered: listening to five more pieces when fewer than three are clear.

## D82 · 2026-11-19 · A project can change its category template

In the S3 check, I missed changing the category template of a project already created.
I chose:

- **Categories after a change:** the project takes the new template with all its categories on,
  as when a project is created; the switches it had start over.
- **Screen:** a «Cambiar plantilla» button in the Template card of «Ajustes del proyecto» opens a
  dialog with the template cards of «Crear proyecto» (32 B), without the project's own, and says
  what the change does before it is made. It reuses settled screens, so no mockup was made
  (I waived D52 for this change).
- **Scope:** built inside S3, as a correction from my check.

## D83 · 2026-11-19 · Category templates without versions

In the S3 check, I find that versions add unneeded complexity: editing a category on the
Categories page meant reviewing every project. I decide:

- **Edits apply at once:** templates have no versions, drafts or «Publicar versión N». Every edit
  is saved as it is typed and reaches every project that uses the template. A category added to a
  template starts on in its projects; a removed category is removed from them. Removing one asks
  first, because it cannot be undone.
- **No update page:** the template update with its comparison (screen 34 B, D69) goes.
- **None left on:** when a project is left with none of its template's categories on, all of them
  are turned on.
- **Deleted template:** a project whose template was deleted shows, in «Ajustes del proyecto», the
  banner a project from before S2 shows, to choose another template; it keeps its sources and
  settings.

This replaces D21 (versioned templates with an explicit update) and resolves D12's question in the
other direction. It supersedes these parts of earlier decisions:

- D70: «Draft and publish», and «Each project keeps its own copy of its template version».
  «Updates and clips» stays, applied when a category is edited: a removed category's clips stay,
  marked as retired; a renamed one exports under its new name; a redefined one's pending clips are
  marked for explicit reclassification.
- D72: built-in templates are still edited and not renamed or deleted, and a later Clipper still
  improves an unedited one on its own or asks; there is no draft, and «Usar la de Clipper» replaces
  the user's categories in the projects too.

A category being written can be incomplete (no definition yet): classification (S5) leaves it out
until it is complete. Existing templates keep their latest content, a draft's when there was one.

## D84 · 2026-11-19 · Slice S3 done

Slice S3, «Sources and acquisition», is done; I tried the candidate
`artifacts/candidates/s3-fix` (0.4.0) with the changes of my check (D81–D83). It covers:

- file, folder and link sources with a 48 kHz mono FLAC copy in the project (D76), a yt-dlp that
  updates itself, verified, with FFmpeg and Deno pinned (D77), and watched folders (D78);
- screens 41 B, 42 A with C and 43 A with their behavior (D80);
- the doubtful-language rule (D81);
- a project that changes template (D82), and category templates without versions (D83).

## D85 · 2026-11-19 · A single-voice source is answered with one question in Voces

At the start of slice S4, I settled a conflict between D55 («04 A, no separate
single-voice shortcut») and the roadmap and Product Design («for a single-voice source one question
is enough»): the question exists, inside the Voices tab of screen 04 A, not on a separate screen.

- When Clipper hears a single voice in a source, the user listens to a few samples and answers
  «¿Todo el audio de esta fuente es de X?».
- «Sí» attributes the whole source to that character by human confirmation. As in the prototype,
  none of its samples becomes a reference.
- «No» goes on to confirming samples per character.

D55's choice of 04 A stands; only its «no separate single-voice shortcut» is superseded by this
question inside 04 A.

## D86 · 2026-11-19 · Confirmed voices serve the whole project

At the start of slice S4, I chose that a project's confirmed references recognize
any source of that project (D13): a new source, such as a new episode in a watched folder (D78), is
ready for extraction without asking again. A source asks for confirmation only when it carries a lot
of speech that the confirmed voices do not recognize. Alternative considered: confirming every
source before its extraction.

## D87 · 2026-11-19 · Screens chosen in the S4 mockups, and their behavior

I choose one alternative per screen in the
[S4 mockups](../design/s4-voices-20261119/README.md):

| Screen | Choice |
| --- | --- |
| 51 Voices tab | A · characters on the left and «Muestras por asignar», each sample with «¿Quién habla?» and one chip per character, «No es de la lista» and «Varias voces o no se entiende» |
| 52 Single-voice question | A · a card in the Voices tab, with the source under «Por confirmar» |
| 53 Preparation in Fuentes | A · the stage and percentage per row, and a column with the characters heard and the speech nobody recognizes |
| 54 Graphics card | B · the card's name in the Models page's active strip becomes a list when more than one card is compatible |

The character detail with its strictness and live count, and the sheet of states, apply to the
chosen alternative. I also settle the twelve points of behavior drawn in that README,
with their numbers (the single-voice share, the minimum of 3 references, the quarter of unrecognized
speech and the 24 samples) subject to the fixture measurement; a change to any of them is recorded
as a decision before it is fixed.

## D88 · 2026-11-19 · A voice strictness scale that recognizes

The fixture measurement of S4 ([report](../../.local/evidence/s4-20261119/measure/report.md), scripts in
`research/s4-voices/`) found that the default of D70, a minimum similarity of 0.65 with a margin of
0.10, recognizes only 3.5 % of a character's phrases: the voice fingerprints of short phrases resemble
each other little even for one person (median 0.44). I chose a new five-step scale:

| Step | Minimum similarity | Margin |
| --- | --- | --- |
| Muy permisiva | 0.25 | 0.05 |
| Permisiva | 0.30 | 0.08 |
| Normal (default) | 0.35 | 0.10 |
| Estricta | 0.40 | 0.13 |
| Muy estricta | 0.45 | 0.16 |

«Personalizar» allows a minimum similarity from 0.10 to 0.70; the margin keeps 0.00 to 0.40. Values
already saved move to the equivalent step of the new scale; nothing recognized voices before S4, so no
result changes. On the fixtures, with five references, Normal recognizes 71 % of a character's phrases,
with no phrase given to another character and 0.3 % of unknown voices accepted.

This supersedes D70's voice strictness default (0.65 and 0.10). The rest of D70 stands.

## D89 · 2026-11-19 · What is heard is decoded exactly by the Host

During my check of candidate s4, the samples of «Muestras por asignar» did not match their
text, and some played only effects or music. Measured on my project
([evidence](../../.local/evidence/s4-20261119/playback-seek/README.md)): the stored times and texts
are right, but WPF's `MediaPlayer`, through Windows' FLAC decoder, lands 11 to more than 20 seconds away
from the requested time in a long copy while reporting that time. The S3 preview seeks the same way.
The prototype never had this problem because it played a short WAV written for each clip.

I choose to correct both places: the Host decodes the exact piece with FFmpeg and the Desktop
plays it from memory, so the sample and the preview sound at the times they show. No audio file is
written (D87 point 12 stands), and `MediaPlayer` no longer plays project audio.

## D90 · 2026-11-19 · Checking a character happens in its own page; no per-file notice

Checking candidate s4.1 on Mandalorian, I confirmed three samples of Mando and saw every one of
the 25 files appear under «Por confirmar» with «voz que no reconoce nadie» (D86): in a series where only
one character is wanted, he never holds more than a third of an episode's speech.

I first drew a «Por confirmar» entry per recognized character in the left panel, with its
options (its doubtful phrases first, then a few already attributed to it, answered with
the usual chips, closed with «Está bien así»; [mockups 55 A, B and C](../design/s4-check-20261119/README.md)).
Then, looking at the character's own page in the running app, I preferred it, because its
suggestions renew as samples are confirmed, and dropped the left-panel entry. The decision:

- the left panel gets no entry per character and no entry per file: the notice «voz que no reconoce
  nadie» goes away. «Muestras por asignar» and the single-voice questions stay under «Por confirmar»;
- the check lives in each character's page, among its suggestions, which learn from every answer:
  first its doubtful phrases, most alike first, then a few phrases already attributed to it from
  different files, marked as such;
- «Es <personaje>» makes a suggestion a reference; «No» marks it «No es de la lista», which is stored and
  teaches Clipper not to confuse that voice with the character; another suggestion takes its place;
- a phrase marked «No es de la lista» is not suggested again to the characters that existed when it was
  marked, but a character added later is suggested it again if it resembles that character: a new
  character starts its confirmations from zero, leaving out only the phrases confirmed for other
  characters. A review of the changes refined this for «No» said on a suggestion: the answer remembers
  whose suggestion it was, so only that character is not suggested it again, and a character that
  already existed (one still short of references, say) can still be offered a phrase of its own voice
  that someone rejected from another character's list. Removing a character keeps the «No es de la
  lista» said on its suggestions. The last «No» of a character's page can be undone («Deshacer»).

This supersedes D86's notice for files with more than a quarter of unrecognized speech, D87's reading of
it in the 51 sheet (case 4), and the earlier rule that «No» on a suggestion stores nothing. The rest of
D86 stands: confirmed voices serve the whole project.

## D91 · 2026-11-19 · A strictness that adjusts itself, shown as a meter

Checking candidate s4.2, I wanted a meter of how well a character is recognized that rises
as samples are confirmed, with a strictness that adjusts itself. After a fixture measurement
([mockups and numbers](../design/s4-meter-20261119/README.md)) I chose screen 56 A and added:

- **Automatic strictness.** Each character's minimum similarity is set by Clipper from the answers:
  the value, between 0.20 and 0.65, that best separates its references, each held out from the others,
  from the voices marked «No es de la lista» (the most references passing minus the most rejected
  voices passing; on a tie, the higher value), and Settings' minimum while there is no rejection; the
  margin is Settings'. «Fijarla a mano» keeps the five steps and «Personalizar»; «Volver a automática»
  undoes it. The first rule, just above the most similar rejected voice, kept precision at
  0.99–1.00 on the fixtures, but on my own answers on Mandalorian (28 references of Mando, 11
  rejections, some as alike as 0.53 while his held-out references have a median of 0.45) it would have
  raised the minimum to 0.55 and cut Mando from 1,200 recognized phrases to 456. I
  chose this balanced rule instead (0.36 there; about Normal on the fixtures)
  (`research/s4-voices/my_answers.py`). A review of the change then bounded it: the search stays
  within D88's scale (0.25 «Muy permisiva» to 0.45 «Muy estricta»), and when no value separates the
  references from the rejections at all it keeps Settings' minimum; measured again, the fixtures and
  my answers give the same results within those bounds.
- **The meter (56 A).** The character's strictness block becomes «Seguridad al reconocer a X»: of the
  project's phrases that look like the character (recognized or doubtful), the share already decided;
  the rest would go to review; 100 % when nothing like it is left undecided. Three zones: Aprendiendo,
  Casi listo, Seguro. The left panel shows it in the character's state. It follows the real recall on
  the fixtures (correlation 0.79–0.86).
- **Always in sight.** The meter stays at the foot of the character's page, outside the list that
  scrolls, so it is not lost after each answer.
- **Fewer suggestions.** Since they renew with every answer, the page shows 3 doubtful phrases and 1
  already attributed instead of 6 and 3.
- **My notes from s4.2:** «Por confirmar» goes above «Personajes» in the left panel; a
  suggestion gets a third answer, «No está claro», for a phrase that may be the character under heavy
  noise: stored as «Varias voces o no se entiende» (neither a reference nor «No es de la lista»), with
  «Deshacer» like «No».

This supersedes D88 and D15 in one respect: a character follows the automatic strictness instead of
Settings' step unless it is fixed by hand. Settings' values remain the starting point and the margin.

## D92 · 2026-11-19 · Answers next to the phrase, and «Es X, con ruido»

Checking candidate s4.3 on Mandalorian, I make two changes to a character's suggestions:

- **Answers next to the phrase.** The tag and the answers sat at the far right of each row while its
  play button is at the far left, so the mouse crossed the panel for every phrase. They go under the
  phrase, next to the play button, as «Muestras por asignar» does with «¿Quién habla?».
- **«Es X, con ruido».** Some phrases are the character under heavy background noise; «No está claro»
  does not say that, and I do not want it read as «unsure whether it is X». The new answer
  makes the phrase the character's (it counts for X and leaves the suggestions) without making it a
  reference, so the noise does not bend X's voice, and marks it noisy for extraction: S5 decides whether
  such clips go out with noise reduction or to review. «No está claro» stays for a phrase that cannot be
  told; it never taught recognition anything, it only left the phrase out.

## D93 · 2026-11-19 · The meter shows learning

Checking candidate s4.4, I felt that the more samples were confirmed, the lower the meter went.
Replaying my 36 answers on Mandalorian in their order (`research/s4-voices/replay_stability.py`,
`.local/evidence/s4-20261119/measure/my-replay-s4.4.txt`): D91's meter rose from 74 % to 83 % by 8
references and then slipped to 80 % at 20, because each new varied reference widens the character's
voice and brings more phrases close to the limit (doubtful 239 → 306), while recognition itself stayed
put (about 1,240 phrases, minimum about 0.37). What kept rising was stability: the share of the phrases
recognized now that the last 5 answers did not change, from 79 % to 97 %.

I choose:

- **The bar is «Aprendizaje».** Of the phrases recognized as the character now, the share that the last
  5 answers of the project left as they were (recognized before and now); until there are 5 answers
  since the character was recognized it reads «Aprendiendo». Zones, provisional: under 80 % «Aprendiendo»,
  under 95 % «Casi listo», then «Aprendido».
- **Its percentage on the bar**, as a label at the needle (my note from s4.4).
- **The decided share stays in the text:** «De lo que se parece a X, Clipper ya decide el 80 %; 306
  dudosas irían a revisión».
- The left panel shows «Se reconoce · 97 % aprendido».

This supersedes D91's meter definition (the share decided); the rest of D91 stands.

## D94 · 2026-11-19 · Suggestions first, the meter's number, and samples that end whole

Checking candidate s4.4, I make three more changes, built with D93:

- **Suggestions above the references.** Every confirmation added a reference above the suggestions, which
  slid out of sight. Between scrolling after each answer and reordering, I chose to put
  the suggestions first and to fold the references to one line («12 referencias · Ver») until opened,
  so nothing moves while answering.
- **The meter's number on the bar**, as a label at the needle («82 %»).
- **Samples that end whole.** Samples ended too early and too dry («Good job ki…» for «kid»): the
  transcription's word ends fall a little before the sound ends. Measured on 80 of my phrases
  (`research/s4-voices/phrase_tails.py`): speech goes on after the stored end by a median of 0.04 s, 0.10 s
  at p75 and 0.26 s at p90; a tail of 0.25 s covers 90 %. A sample plays from 0.10 s before its start to
  0.25 s after its end, never into the neighbouring phrase or past the file, with a short fade in and out;
  the stored times do not change, and S5 refines the clips' own edges.

## D95 · 2026-11-19 · Slice S4 done

Slice S4, «Preparation and voices», is done: I trained Mando on Mandalorian in candidate
`artifacts/candidates/s4.5` (0.5.5) and removed only «Buscar más muestras», which candidate
`artifacts/candidates/s4.6` (0.5.6) does with no other change. It covers:

- preparation of every ready source of the open project, one file at a time (D87 screens 53 A);
- the Voices tab (51 A) with «Por confirmar» first, «Muestras por asignar» and the single-voice question
  inside it (D85, 52 A); voices that serve the whole project (D86); the graphics card in Models (54 B);
- exact listening decoded by the Host, in the samples and in the S3 preview (D89), with samples that
  end whole (D94);
- checking a character in its own page, with no per-file notice (D90); the suggestions first, answered
  next to the phrase with «Es X», «Es X, con ruido», «No está claro» and «No», with «Deshacer» (D90–D92,
  D94);
- the strictness scale (D88) and the automatic strictness (D91), with the learning meter at the foot of
  the page (D93, D94).

## D96 · 2026-11-19 · Special sounds join slice S5

Before slice S5 opens, I considered detecting the special sounds of D35 (laughter, screams, crying
and whimpering, sighs and effort sounds) by the categories of the active template, inside the work of
S4. Detecting them in the closed S4 would give only a list, since clips, review and publication come
with S5's extraction, and would reopen a closed slice. I chose to join them to S5:

- S5 becomes «Speech and special-sound extraction». Preparation gains a sound-detection step next to
  transcription and voices; the extraction queue produces speech clips and special-sound clips together,
  attributed to characters and mapped to the active template's categories (Laugh, Battlecry, Whinging and
  the like), so classification, review and publication are built once for both.
- The sound-detection model is chosen by a fixture measurement before it is built, as the voice models
  were; attributing a non-speech sound to a character is measured too.
- Slice S6 is absorbed into S5; the installer slice (S11) depends on S5 instead.

This changes the roadmap's order of D3/D35's special sounds, not what they are.

## D97 · 2026-11-19 · S5's results are heard in a read-only Library

At the start of slice S5, since review and the library come in S7, I chose where the
clips of an extraction are heard: the project's «Biblioteca» tab is enabled in S5, read-only. It lists
the project's published and pending clips with their character, category, text and translation, and
plays them. S7 completes it with the review editor (SD 06 A), the library's search and the export panel
(SD 07 A). Alternatives considered: a list of each source's clips inside the Extraction tab, or a button that opens
the clips folder in Windows Explorer.

## D98 · 2026-11-19 · The user starts a project's extraction, then it goes on by itself

At the start of slice S5 I decided: «Extraer» in the Extraction tab starts the project's queue with its
prepared sources, once the user is satisfied with the voices. After that, a source that becomes
prepared, such as a new episode in a watched folder (D78), joins the queue by itself. Only the open
project is processed (D40). Alternatives considered: extraction starting as soon as a source is prepared and some
character is recognized, or choosing every source to extract by hand.

## D99 · 2026-11-19 · Noise reduction is built in S5

At the start of slice S5, I chose to give the «Reducción de ruido» setting (D14, on by
default since S2, with no effect yet) its effect in S5, which also settles how D92's «con ruido»
phrases go out:

- clips with background noise and clips of phrases marked «con ruido» are cleaned when noise reduction
  is on for the project;
- a cleaned clip is published when its voice is still recognized after cleaning and the other controls
  pass; otherwise it goes to review;
- the prototype's DeepFilterNet is the reference; the model and how it is applied are chosen by the
  fixture measurement. It runs on the GPU like every model (D61): the prototype's Windows executable
  runs on the processor, so it is not taken as it is.

Alternatives considered: deferring noise reduction and sending such clips to review uncleaned.

## D100 · 2026-11-19 · Special-sound fixtures: public data and a short check by me

At the start of slice S5, since the fixtures hold only five laughs: the sound-detection model
(D96) is chosen on public labeled sets of vocalizations, mixed into the real fixture excerpts at known
times. Each set is downloaded only after I check its name, license and size, and only into
the ignored `.local/` folder. Then I listen to about 40 detections from my own sources
(Mandalorian, Tarkov, Squire Boy) and mark each one yes or no, as a check on real material. Neither the
audio nor the labels go into Git. Alternatives considered: only public data, or only my labels
(100–150 clips).

During the measurement I judged Mandalorian a poor source of special sounds and picked two
videos of Escape From Tarkov boss voice lines («Big Pipe» and «Birdeye»), each taken alone, not as their
playlist (D25), for the check; they may later become a test project. VocalSound's official download link
was disabled by Dropbox when it was fetched, so the public data is ASVP-ESD and the NonverbalTTS shards.

## D101 · 2026-11-19 · Classification in English, with «none» and a verification pass

The S5 measurement ([report](reports/S5-MEASUREMENT-20261119.md) §2) settles which text classifies (D70):
with the recommended Qwen 3.5 4B, each category's English texts classify better than its Spanish ones in
every variant. So I classify in English, with the translation coming after:

- the LLM gets each category's English definition, examples and exclusions, or the user's own text when the
  category has no English; the interface keeps showing and editing the texts in its own language;
- the answer «none» is explicit, and a verification pass checks every categorized line alone against its
  category's definition (the prototype's second pass); a line the first pass categorizes and the
  verification rejects goes to review, so it is not lost;
- thinking stays off (it overflowed the context and took minutes per batch);
- the clip's text is translated into the interface language afterwards, as its own step that never stops
  an extraction (D32).

An English version of a category the user wrote only in Spanish, translated once by the local LLM, may
classify better than the user's text; it is measured before it is built.

## D102 · 2026-11-19 · A special sound publishes by itself only with a certain character

The S5 measurement (report §3, §4) shows that a special sound is found reliably where transcription heard no
words (16 of 16 in my check), that laughter and screams get the right group but sighs and
whimpers are confused, and that a voice fingerprint cannot tell whose a wordless sound is (33 % with four
characters, chance 25 %). I chose the report's recommendation:

- a special sound publishes by itself only when its source was answered as one voice (D85) and its group is
  laughter or screams, the other controls passing (D24);
- every other special sound goes to review with the character and category its context suggests: the
  answered source's character, or the character of the recognized phrases right around it; a sound with
  neither asks who;
- a fingerprint alone never attributes a special sound.

Alternatives considered: every special sound to review, or publishing also by the surrounding phrases (not measurable
with the data at hand).

## D103 · 2026-11-19 · Noise reduction with MossFormer2_SE_48K

D99 left the noise-reduction model to the fixture measurement. Published figures did not separate the two
candidates, so I measured both ([report](reports/S5-MEASUREMENT-20261119.md) §5):

- **MossFormer2_SE_48K** (Alibaba ClearerVoice-Studio, Apache-2.0, 48 kHz, PyTorch on the GPU) removed more
  noise than DeepFilterNet3 at every level (SI-SDR +8 to +12 dB against +4 to +8), kept the voice closer to
  the clean line, did not worsen transcription, and kept my «con ruido» phrases as close to Mando
  as before;
- in my blind listening of 23 phrases it was chosen 17 times, DeepFilterNet3 6 and the original
  never.

S5 therefore uses MossFormer2_SE_48K for D99's noise reduction. It joins the model catalog as a fixed audio
model of this version (a 222 MB checkpoint, D44); its model code (Apache-2.0) runs in the inference
process, which gains two small packages (`einops`, `rotary-embedding-torch`). DeepFilterNet3 is not used,
which also avoids adding CUDA 13 libraries next to PyTorch's CUDA 12.

## D104 · 2026-11-19 · A category without English is translated for classification

Following D101, the S5 measurement ([report](reports/S5-MEASUREMENT-20261119.md) §6) translated the
built-in categories' Spanish texts into English with the local LLM: classified with them, 77 of 166 clips
came out right, against 71 with the Spanish texts and 85 with the hand-written English. I chose
to translate: a category the user wrote without English (definition, examples, exclusions) is translated
into English by the local LLM for classification only, and the translation is kept until its text
changes. The user keeps seeing and editing the category in the language it was written in; the
translation is never shown or exported.

## D105 · 2026-11-19 · Screens chosen in the S5 mockups, and their behavior

I choose one alternative per screen in the [S5 mockups](../design/s5-extraction-20261119/README.md):

| Screen | Choice |
| --- | --- |
| 61 Extraction tab | A · four totals and one row per source with its stages Preparar, Clasificar, Limpiar ruido and Publicar (SD 05 B refined), with the shared «before Extraer» panel and sheet of states |
| 62 Library, read-only | A · filters, a table of clips and the chosen clip's detail with «Cómo se decidió» (SD 07 A without its export panel) |

I chose 62 A above all because it is where the prototype's direct editing belongs (D106). The
twelve points of behavior drawn in that README stand as written.

## D106 · 2026-11-19 · Clips are edited in the Library; no separate Review tab

Choosing 62 A, I wanted to recover the prototype's direct editing in the Library: listening with
context, trimming by dragging the edges, splitting into fragments with their own character and category,
joining with the next clip, deleting and undoing, as in my screenshot of the prototype's «Biblioteca».
I chose:

- the editor comes in S7, as planned, but inside the Library (screen 62 A), not on a screen of its own;
  S5's Library stays read-only (D97);
- there is no separate «Revisión» tab: pending clips are a filter of the Library and are reviewed in the
  same editor, as in the prototype.

D37 stands (a clip-by-clip editor like the prototype's); this places it in the Library and supersedes the
separate review screen of SD 06 A (D55) and the roadmap's «Review» wording. The prototype's lessons still
apply: a save failure must never trap the user in the editor, and the category filter must not become a
row of buttons for every category.

## D107 · 2026-11-19 · Slice S5 done

Slice S5, «Speech and special-sound extraction», is done; I ran candidate
`artifacts/candidates/s5.1` (0.6.1) on my Mandalorian project. `s5.1` is `s5`
(0.6.0) with the corrections of my first check (whole file names, files queued for preparation, the totals'
texts and the prototype's model console inside the active row). It covers:

- preparation version 2: words with their times per phrase and the sound model run over each file (D96,
  D100);
- the Extraction tab (61 A, D105): «Extraer» starts the project's queue, which then takes later files by
  itself (D98), with its four stages, Pause, Resume and Cancel, «Reintentar», «Volver a extraer» and the
  «Modelo local» box;
- classification with English category texts, «none» and a check (D101), categories without English
  translated once (D104), special sounds published by themselves only with a certain character (D102),
  noise reduction with MossFormer2_SE_48K (D99, D103), automatic publication of safe clips only (D24),
  masters and translation;
- the read-only Library (62 A, D97), with editing in S7 and no «Revisión» tab (D106).

Notes I made on `s5.1` outside S5's scope are kept for later slices (NEXT_STEPS): the list should
follow the active row, and «pocos clips» in my project. My review of the pending clips, false positives
included, is still to come, and is the first real check of a special sound's attribution in sources with
several voices (D102).

## D108 · 2026-11-19 · A rejected clip goes to a «Rechazados» filter

At the start of slice S7 I decided: a clip the user rejects in the Library keeps its audio and moves to a
«Rechazados» filter, from which it can be recovered, like the prototype's «Clips descartados». A rejected
clip is never exported, and extracting its file again does not bring it back. Alternatives considered: deleting it with
its audio, with undo only while the Library stays open.

## D109 · 2026-11-19 · Extracting a whole Library again offers both choices

At the start of slice S7, for my wish to delete a project's Library and extract it again, for
example with another model: the confirmation offers both choices every time, keeping the clips the user
reviewed (approved, edited or rejected) or deleting everything, each with its counts. Alternatives considered: always
keeping what was reviewed, or always deleting everything.

## D110 · 2026-11-19 · Corrections in the Library do not teach the Clipper in S7

At the start of slice S7, I chose: approving or correcting a clip changes only that clip; voices keep learning
in Voces (S4). My review is replayed by scripts, as in S4, to decide which classification, check or
publication rules change («pocos clips», D102). Learning from the review stays a later item. Alternatives considered:
approved clips and character corrections becoming voice samples, or category corrections given to the local
model as examples.

## D111 · 2026-11-19 · Screen 71 A: the Library's detail becomes the editor

From the [S7 mockups](../design/s7-library-editing-20261119/README.md) I choose 71 A: S5's Library (62 A)
keeps its table on the left and its right panel, widened, holds the clip editor (waveform with its edges, «Clip /
Con contexto», listening and editing buttons, character and category, «Cómo se decidió» in one line, and the
actions). Alternatives considered: 71 B (the editor below the table, full width) and 71 C (a list of clip cards with a large
editor, like the prototype). The shared sheets 72–74 apply as drawn in the style of A.

## D112 · 2026-11-19 · The editor's behavior, with the prototype's context

I settle the sixteen points of behavior drawn in the
[S7 mockups](../design/s7-library-editing-20261119/README.md). Point 2 was first aligned with the prototype, so
seconds before and after a clip can be recovered as there: «Con contexto»
opens 5 s on each side, «‹» and «›» add 5 s more up to 30 s per side, and the edges can be dragged anywhere in
that context within the duration limit (D19). Among the sixteen points: saving cuts again from the project's audio
copy and cleans a cleaned clip again; clips the user reviewed (approved, edited or rejected) survive any extraction
or reclassification, including «Volver a extraer» of one file; undo keeps every saved change's previous version in
the project, also across a restart, with retention left to S9; a failed save never traps the user; and
reclassifying publishes the clips that now pass every control.

## D113 · 2026-11-19 · A divider between the Library's table and the editor

Looking at screen 71 A, I add a line between the clips table and the editor that can be dragged left
and right to make one panel wider and the other narrower. The Library gets that divider; each panel keeps a minimum
width so neither disappears, and the position chosen is kept for the next time the Library opens.

## D114 · 2026-11-20 · A category can span several sentences

In my check of `s7`, I made a «Thomas Sowell» project with one category, «quote», from a video of 50 quotes.
24 of its 43 quotes are said in several sentences with short pauses («When you want to help people, you tell them the
truth. When you want to help yourself, you tell them what they want to hear.»), while extraction makes one unit per
sentence (§12, built for game lines), so each sentence became a clip of its own. I chose an option per
category, «Puede ocupar varias oraciones»: for such a category, consecutive sentences of the same character with
pauses under 1 s form one unit, within the duration limit (D19), and the language model chooses the part that does the
category. Categories without it keep one sentence per unit, as now. Alternatives considered: always joining consecutive sentences
for every category, or leaving the joining to the editor's «Unir con el siguiente».

## D115 · 2026-11-20 · Slice S7 done

Slice S7, «Editing in the Library», is done; I checked candidate `artifacts/candidates/s7` (0.7.0)
and then `artifacts/candidates/s7.1` (0.7.1) with my projects, and the quotes of my «Thomas Sowell» project
extracted again with `s7.1` all came out well. `s7.1` is `s7` with
the corrections of my first check: each word goes to the language model with its number and the part it gives is
widened to whole sentences, and a category can span several sentences (D114). It covers:

- the editor in the Library (71 A, D111) with the sixteen behavior points and the prototype's context (D112):
  listening with context, approve, reject and recover (D108), trim, split and join, a character and category per
  fragment, and undo across restarts with the previous masters kept in the project;
- the draggable divider between the table and the editor (D113);
- search, explicit reclassification of the pending clips (D22), and extracting the whole Library again with the
  choice to keep what was reviewed (D109);
- project schema 7, and categories that can span several sentences (D114).

My review is not used to teach the Clipper in S7 (D110). Replaying my answers by scripts to decide whether
classification, the check or publication change, the «pocos clips» note, and the attribution of special sounds in
multi-voice sources (D102) stay open items in NEXT_STEPS.

## D116 · 2026-11-20 · The `.cvo` keeps one page, in the Classic style

At the start of slice S8, after the [contract check](reports/S8-CVO-CONTRACT-20261120.md) found that
CrossVoice Overlay accepts any number of Voicelines on a page but its Tactical style refuses a page with more than
12, and that my own Squire Boy Profile uses pages of 9, I kept D27. A Clipper `.cvo` holds one
character on a single page, its categories as Voicelines (Overlay's term for a command) with their clips as
variants, and nothing else. Its appearance selects the Classic style only, so Overlay never opens it in a style
the page cannot use. Alternatives considered: pages of 9 in template order, like Squire Boy, or pages of 12, the Tactical
maximum.

## D117 · 2026-11-20 · Exports go to one global export folder

At the start of S8 I decided: an export profile sets the kind of target and the audio format (D26), not a location.
Exports go to one export folder set in the settings, by default `Documentos\CrossVoice Clipper\Exportaciones`, with
a subfolder per project and profile (`<Project>\<Profile>`). The Export panel shows it and lets the user change
it. Alternatives considered: choosing a folder (or a `.cvo` file) at every export, or exporting inside the project's folder in
the library.

## D118 · 2026-11-20 · Exporting again synchronizes the folder

At the start of S8 I decided: exporting a project again with the same audio-folder profile leaves the folder equal to
the Library. Each clip keeps its file name and number across exports, new clips are added, and the files of clips
that are no longer published are removed, only among the files Clipper itself wrote there, which its catalog
lists. Alternatives considered: only adding, as the prototype did, or a new folder with the date for every export.

## D119 · 2026-11-20 · File names join the words of a name

At the start of S8 I decided, for D26's `Character_categoryN_text.ext` with names that have spaces or accents: the
character's and the category's words are joined and accents are dropped, so `Señor Ñu` and `Follow Me` give
`SenorNu_FollowMe3_follow_me.wav`. The `_` then separates only the character, the category with its number and
the text. Alternatives considered: a hyphen between words (`Senor-Nu_Follow-Me3_…`) or underscores, as in the prototype
(`Senor_Nu_Follow_Me3_…`), where the parts can no longer be told apart. This settles the NEXT_STEPS item on
category names with spaces.

## D120 · 2026-11-20 · Screens chosen in the S8 mockups

From the [S8 mockups](../design/s8-exports-20261120/README.md) I choose 81 B and 82 B: a project exports
from a tab of its own, «Exportación», after «Biblioteca», with the profiles as cards, the character, the
destination and a preview of the Overlay page the `.cvo` creates; and the global export profiles page is a table
of every profile whose «Editar» opens the profile in a dialog with «Guardar». Alternatives considered: 81 A (an Export tab in
the Library's panel, closest to SD 07 A), 81 C (a dialog from the Library) and 82 A (list and detail, as SD 10).
The shared sheets 83 and 84 apply as drawn in the style of A.

## D121 · 2026-11-20 · The S8 behavior, with empty Voicelines and long clips in the `.cvo`

I settle the sixteen points of behavior drawn in the [S8 mockups](../design/s8-exports-20261120/README.md)
with two changes. Point 3: every active category of the project becomes a Voiceline in the `.cvo`, also one with
no published clip of that character, which stays empty to be filled in Overlay («Voicelines vacías»); drawn
first: leaving such categories out. Point 4: clips longer than 10 s are not left out of the `.cvo`; Overlay
itself flags them when needed, so Overlay's import shows them for trimming (contract
check); drawn first: leaving them out and listing them. The other fourteen points stand as written: only
published clips, Overlay's Opus, variants named after their files, stable numbers, synchronizing with the Recycle
Bin, a catalog CSV with «;» in Spanish, profiles of the user's own in six formats, and exports in the background.

## D122 · 2026-11-20 · Slice S8 done

Slice S8, «Exports», is done; I checked candidate `artifacts/candidates/s8` (0.8.0) with my data.
I exported my «Thomas Sowell» project as a `.cvo`
and imported it into Overlay: the package was accepted and staged, and Overlay held it for review because 12 of its 40
quotes last more than 10 s, Overlay's gameplay limit, which D121 point 4 let into the `.cvo`. Overlay's «Review
imported Profile» did not show the staged Profile, which I take to a separate CrossVoice Overlay task (D51). The
`.cvo` was not completed inside Overlay in this check. Covered: the export profiles and the export folder (D117), the
Exportación tab (81 B) and the profiles page (82 B) (D120), audio folders synchronized with their catalog (D118), the
`.cvo` of D116 and D121, names with joined words (D119), project schema 8 and application schema 7. What the `.cvo` does with clips over 10 s stays open in NEXT_STEPS.

## D123 · 2026-12-06 · Corrections after S8 in candidate s8.1

After S8 I imported a language model split into two files and wondered whether it would extract better. I chose
to fix the import before measuring models. My check of `s8.1`
then showed that a model llama-server cannot load had emptied my Mandalorian Library («Volver a extraer toda la
Biblioteca» deleting everything, in `s8`) and failed every file of the queue; I chose to fix both now,
in s8.1. So `s8.1` imports every part of a split model, loads the model before a whole Library is deleted,
and pauses the queue once with the reason when the model does not load. Alternatives considered: measuring the models first, or
leaving the two failures for a later slice.

## D124 · 2026-12-06 · llama.cpp b13030 for Qwen4, in candidate s8.2

The pinned llama.cpp b12503 cannot read Qwen4's tokenizer. After finishing my check of `s8.1`,
I chose to update at once and downloaded `llama-b13030-bin-win-vulkan-x64.zip` (36.9 MB,
the official release of 2026-12-06, the first builds with Qwen4 came on 2026-12-03). Only the `engine.llama` package
changes, so installed PCs download llama-server again and run the engine check again (about 30 s, during which
preparation and extraction wait); the recommended model stays Qwen 3.5 4B, and Qwen4 stays an imported model the
CrossVoice team has not tried (D38, D66). Alternatives considered: waiting until `s8.1` was checked.

## D125 · 2026-12-06 · Retry every failed source at once, in candidate s8.3

Before extracting Mandalorian with Qwen4, I chose to measure the models first. The measurement showed Qwen4
classifies at least as well as Qwen3.6 ([report](reports/S8.2-MODEL-CLASSIFICATION-20261206.md)). Then I found no way
to relaunch the extraction: my 25 files had failed in `s8`, and a finished extraction offers only each row's
«Reintentar», while «Volver a extraer toda la Biblioteca» is disabled with an empty Library. I chose a button that retries
them all, in s8.3. The project banner of a finished extraction with failed files shows «Reintentar las N
fuentes». It puts every failed file back in the queue, leaves the extracted ones alone, and tries the language model
again as «Reanudar» does. It follows the banner's existing buttons, so no mockup alternatives were made. Alternatives considered:
leaving only the per-row action.

## D126 · 2026-12-07 · Candidate s8.3 done

I closed candidate `artifacts/candidates/s8.3` (0.8.3) after extracting my Mandalorian project with it; the
clips were good. `s8.3` is cumulative over `s8.1` and `s8.2`, so it closes the
corrections after S8: models split into several files and models that do not load (D123), llama.cpp b13030 (D124), and
retrying every failed source at once (D125). My judgment is about the 315 clips Qwen4-35B-A3B made of Mandalorian (106
published, 209 to review). Qwen4 stays an imported model the CrossVoice
team has not tried, and the recommended model stays Qwen 3.5 4B (D124). The candidate had already been committed as
`8b0a006`. The 4B's regression with the current prompt stays open in NEXT_STEPS.

## D127 · 2026-12-07 · The Library's undo history is kept 7 days

At the start of slice S9 I decided, for D112 point 10: an edit stays in the history, with the masters it replaced, for 7
days. After that it can no longer be undone, and its row and its `clips\history\<edit>\` folder are removed. Alternatives
considered: 30 days, or keeping it while the project exists with a «Vaciar historial» button in the settings.

## D128 · 2026-12-07 · Acquisition stays with the open project

At the start of S9 I decided (NEXT_STEPS, D40): sources go on downloading and copying only while their project is open,
as now. Nothing competes for the disk or the graphics card with the project being worked on. Alternatives considered: downloading
and copying in the background for every project, with detection, preparation and extraction kept to the open one.

## D129 · 2026-12-07 · A file with several audio tracks asks which one when it is added

At the start of S9 I decided: when a file brings several audio tracks, for example English and Spanish, the dialog that
adds it lists them and the user chooses one. Until S9 the first track was always copied (§10). Alternatives considered: taking the
main track with a choice of language for the whole source in its row, or keeping the first track.

## D130 · 2026-12-07 · The classifier's prompt may change in S9 if no model gets worse

At the start of S9 I decided, for the recommended Qwen 3.5 4B classifying worse than in S5 (s8.2 measurement): if the
measurement finds the cause, the classifier may change within S9 when the 4B improves and Qwen4-35B-A3B and
Qwen3.6-35B-A3B do not get worse on the same data. Alternatives considered: measuring only and asking before any change.

## D131 · 2026-12-07 · Screen 91 A: the audio track is a step inside «Añadir fuente»

From the [S9 mockups](../design/s9-robustness-20261207/README.md) I choose 91 A: when files or a folder bring
several audio tracks, the «Añadir fuente» dialog stays open with «Pista de audio», one row per track with its language,
channels, title, «pista principal» and «Escuchar»; dropping or pasting such files opens the same dialog at that step. I
settle as written the eleven points of behavior drawn there (a folder chosen by language, later files following it, the
main track when a file lacks the language, the choice kept on the source, links keeping the main audio) and the nine
notices and messages of sheet 93. Alternatives considered: 91 B (a dialog of its own with a card per track) and 91 C (one row per file
with «Para todos»).

## D132 · 2026-12-07 · Slice S9 done

Slice S9, «Robustness, retention and performance», is done, with candidate `artifacts/candidates/s9` (0.9.0). I
checked the audio track step with two generated test videos (one with an English and a Spanish track, one with English
only), and it worked as intended. In the [sheet of the 116 error messages](reports/S9-ERROR-MESSAGES-20261207.md),
no message was changed. Covered: the retention
sweeps with the undo history kept 7 days (D127), acquisition with the open project (D128), the library move journal and its
recovery, no full hashing again of unchanged originals or verified downloads, the classifier's sentence format (D130), the
audio track chosen when adding (D129, D131), «Ver diagnóstico» instead of technical text in error messages, and project
schema 9. Commit `11806cf`. The quiet voices' second pass stays open in NEXT_STEPS.

## D133 · 2026-12-07 · Clipper is published on GitHub and on the website, not on Steam

At the start of slice S10 I decided: Clipper will not be on Steam. Its source code goes to a public GitHub
repository, open to everyone, and its installer is offered both on the CrossVoice website and as GitHub releases. This
widens D34 (its own installer and its own section on the website stay). The repository, its license and what must stay
out of a public repository are S11 work (NEXT_STEPS). Alternatives considered: only the downloads on GitHub with private code, or code
and downloads only on GitHub.

## D134 · 2026-12-07 · Error reports need no account

At the start of S10 I decided ([audit](reports/S10-AUDIT-20261207.md) §3): Clipper links nothing (no Steam, no tester account) to report
an error, and an optional contact email is how an answer arrives. Since D197 a report is a GitHub issue, answered there. Alternatives
considered: linking with Steam as Overlay does, or reading Overlay's own link on the same PC (against D51).

## D135 · 2026-12-07 · Reports are written as in Overlay, with Clipper's areas and the last 7 days

At the start of S10 I decided:

- **Where:** as in CrossVoice Overlay: an item at the bottom of the sidebar opens the diagnostics window, whose
  «Enviar informe» opens the report form. The S10 mockups draw it.
- **What it carries** besides what the user writes: the version of Clipper, of Windows and the graphics card, and the errors
  and warnings of the diagnostics of the last 7 days, with the names (projects, files, characters) and the paths replaced and
  the tools' error texts left out. Never audio, transcripts or voice profiles (D33). The whole report is shown before it is sent.
- **Areas:** Clipper's own. A technical problem: Sources, Voices, Extraction, Library, Exports, Models and graphics card,
  Settings, Performance and startup, Other. A suggestion: Interface, Feature request, Accessibility, Other feedback.

Alternatives considered: only the events the user picks, or only the text and the versions; only «problem or suggestion» without areas.

## D136 · 2026-12-07 · The version notice reads the latest GitHub release

At the start of S10 I decided, after D133: once per start Clipper reads, anonymously, the latest release published in its GitHub
repository; when it is newer, the notice offers «Descargar», which opens that release's page. It never downloads or installs
anything. This replaces D41's source (the CrossVoice website); the notice itself stays as D41 describes it. Alternatives considered: a
`latest.json` on the website, as Overlay does.

## D137 · 2026-12-07 · S10's final check sends one real report

At the start of S10: the final check sends one real test report and I see it arrive. Superseded by D197.

## D138 · 2026-12-07 · Screens 101 A, 102 B and 103 A, with their behavior

From the [S10 mockups](../design/s10-reports-20261207/README.md) I choose 101 A (the bottom sidebar item becomes
«Incidencias» with the number of new errors and opens the diagnostics window, whose footer gains «Enviar informe»), 102 B (the
report form on the left and «Lo que se enviará» always on the right, with the replaced names marked) and 103 A (the version notice
next to the version in the caption, with «Descargar»). I settle as written the twelve points of behavior drawn there and the nine
cases of sheet 104. Alternatives considered: 101 B («Informes» with the button on top), 102 A (one column with a summary) and C (two steps),
103 B (a banner) and C (the footer). The form and its sending are superseded by D197 and D199.

## D139 · 2026-12-08 · Slice S10 done

Slice S10, «Error reports and version notice», is done, with candidate `artifacts/candidates/s10` (0.10.0). I tried the
candidate with my data and the test release file, and sent one test report from `s10` and saw it arrive (D137). The client then
learned to cut texts between whole characters and the candidate was rebuilt; that rebuild sent no second report. Covered: «Incidencias» with its count and «Enviar informe» (101 A),
the report form with what will be sent (102 B), the replacement of names and paths and the removal of tools' texts (D33, D135),
reports without an account (D134), the list of sent reports, and the version notice from the latest GitHub release (103 A, D136),
which reads a real address only once S11 creates the repository. Commit `caf9272`.

## D140 · 2026-12-08 · A Linux and web version before S11, keeping the Windows desktop app

After S10 I decided to make a version of Clipper that runs on Linux in a web format, keeping the current Windows desktop
app, and cross-platform when the web installation is chosen ([plan](reports/LINUX-WEB-PLAN-20261208.md), from the
[audit](reports/LINUX-WEB-GUI-AUDIT-20261207.md)). I chose to do it **before S11**, so the installer and the first
release are built once for both. This supersedes D57 (Windows only):

- one Engine and one Host for every installation, with small platform adapters where Windows and Linux differ;
- the WPF desktop stays the Windows app (D5, D50), on its named pipe;
- a web client served by the Host, on 127.0.0.1, is the installation for Linux and an option on Windows;
- exports keep Windows' file-name rules, because Overlay runs on Windows;
- macOS stays out of scope.

Whether both clients are kept for good, or the web client also replaces WPF on Windows inside a native window, is decided
at the end of the web parity slices. Alternatives considered: the Linux and web milestone after S11.

## D141 · 2026-12-08 · The web client in React and TypeScript

At the start of the Linux and web milestone I decided: the web client is written in React with TypeScript, Vite and
Playwright, as CrossVoice Overlay's own web tools (D51). Its types are generated from the Host's contracts, and its text
catalogs from the `.resx` catalogs with the same keys. Alternatives considered: Blazor.

## D142 · 2026-12-08 · Linux is tested on my second PC

At the start of the Linux and web milestone: Clipper on Linux is tested on my other PC, with an NVIDIA RTX
3080 and Kubuntu, once I have installed it. Everything that can be tested on Windows, including the web client, is tested
on this PC with the RTX 5090. Alternatives considered: WSL2 on this PC, or Linux on a second disk of this PC.

## D143 · 2026-12-08 · Ubuntu LTS, as a tar.gz

At the start of the Linux and web milestone I decided: the Linux version targets Ubuntu LTS (24.04 and 26.04, Kubuntu
included), as a tar.gz with a script that adds the launcher to the menu. Other distributions may work and are not tested.
Alternatives considered: Fedora as well, or an AppImage.

## D144 · 2026-12-08 · Work goes on when the browser leaves

At the start of the Linux and web milestone, considering what happens when a phone's browser is minimized:
the work runs in the Host on the PC, not in the browser. Minimizing the browser, locking the phone or closing the tab stops
nothing; a page that comes back reconnects and shows the current state. The Host stops by itself only when its work is
done and no tab has been open for a while. Alternatives considered: pausing the work when the last tab closes, as the desktop app does.

## D145 · 2026-12-08 · Other devices later

At the start of the Linux and web milestone I decided: in this milestone the web client opens only on the same PC
(127.0.0.1). Using Clipper from a phone or another PC, with its own encryption and pairing, is decided later. Alternatives considered:
a phone view to follow the progress in this milestone, or the whole of Clipper from other devices.

## D146 · 2026-12-08 · Slices L0 and L1 done

Slice L1, «Portable Engine and Host», is done with candidate `artifacts/candidates/l1.1` (0.11.0), and slice L0,
«Linux bench», with its [report](reports/L0-LINUX-BENCH-20261208.md). I checked `l1` on Windows with my data;
`l1.1` is the same product with two test fixes found on Linux. On my Kubuntu PC, set up from the
[setup steps](reports/L0-KUBUNTU-SETUP-20261208.md), I ran over SSH `l1.1`'s suite (269 passed, none failed, 16 for
Windows only), the Linux engine's download, install and GPU check, and S5's chain on my Tarkov videos (215 clips); the
Linux clips are not listened to yet. Covered: the Engine, the Host and the tests on `net10.0` with their platform adapters (Technical
Architecture §17), Windows' name rules on every OS, the model catalog per OS, the loopback transport beside the named pipe, the
suite on both OSes, and the bench: Kubuntu 26.04.1 with an RTX 3080 Ti, reached over SSH with a key made for it. Left for
later: Ubuntu 24.04, the Trash in the desktop's file manager and a link download on Linux (NEXT_STEPS). Commit `a110a2a`.

## D147 · 2026-12-08 · Screens 121 A, 122 A and 123 A for the web client

From the [L2 mockups](../design/l2-web-20261208/README.md), after the [L2 audit](reports/L2-AUDIT-20261208.md): the folder browser
served by the Host is a window with places (121 A); reconnecting is a banner on top, and a closed Clipper replaces the page (123 A).
For a second client on the same data folder on Windows, I decided not to allow a second instance and to say so: it is
refused with a notice that says where Clipper is open, with a button to go there and «Cerrar» (122 A). Alternatives considered: switching from
one client to the other in the notice (122 B), or going to the open one without a notice (122 C).

## D148 · 2026-12-08 · The web client's behavior in L2

I settle the eleven behavior points of the L2 mockups as written: the launcher (a shortcut on Windows, a script on Linux
until S11); one Clipper per data folder, and a second launch of the browser version opens another tab; a launch address that
works once, for 60 s; several live tabs; closing the tab stops nothing and Clipper closes by itself after 5 minutes without tabs and
without work (D144's «a while»); reconnecting by itself, and «se ha cerrado» after 10 s without an answer; the folder browser's
places and checks; opening a folder in the system's file manager; in L2 the web client has Projects and Models only, and every other
section comes with its L3 slice; the first start's language from the browser; errors as in the desktop, the diagnostics window
with Incidencias in L3.7.

## D149 · 2026-12-08 · Slice L2 done

Slice L2, «Web client foundation», is done, with candidate `artifacts/candidates/l2` (0.12.0) and `l2-linux.tar.gz`
(Technical Architecture §18). On Windows, with my data, I opened the desktop app, the browser version from `Desktop.exe --web`
with my projects, Projects and Models in the browser, and both 122 A notices, which showed. On my
Kubuntu PC `clipper-web.sh` opened Firefox on the first start and the real model download began from the browser. Tests:
the suite on Windows (294 passed) and on Linux (282 passed), none failed, and the 19 Playwright checks on both. Covered: the web
client with first start, Models and Projects, the Host serving it with the one-time launch address, one Clipper per data folder
with the 122 A notices, the web Host's own stop, the folder browser, the events on a WebSocket, the long calls, the Windows shortcut
and the Linux launcher, generated types and catalogs. No hands-on check: Projects and the folder browser on Linux, the
end of the Linux download, the 123 A screens. Left for later in NEXT_STEPS: a used launch address's page, the Windows launcher's
language, a library change with projects from the web client (L3.1). Commit `730539c`.

## D150 · 2026-12-08 · Screen 131 A: a project in the browser shows the tabs it has

From the [L3.1 mockups](../design/l3.1-web-20261208/README.md), after the [L3.1 audit](reports/L3.1-AUDIT-20261208.md): the browser
opens a project («Abrir proyecto», a double click or Enter in Projects) on a project page with the desktop's hero, and its tab bar shows
only the tabs the browser has: in L3.1 «Resumen» (folder, dates and space, without the buttons of steps that are not there yet) and
«Ajustes del proyecto». Each later L3 slice adds its tab in the desktop's order. Alternatives considered: every tab with the later ones disabled
(131 B), or «Ajustes del proyecto» as a dialog from Projects until L3.2 (131 C).

## D151 · 2026-12-08 · Ajustes in the browser: General, Procesado and Biblioteca in L3.1

At the start of L3.1 I decided: the browser's Ajustes shows the desktop's General (language), Procesado (35 B) and Biblioteca (the path
with «Cambiar carpeta», the space with «Abrir en el Explorador») groups. The export folder comes with Exportación (L3.6), Incidencias
with L3.7 and the third-party licenses with S11, when the notices are written. Alternatives considered: the export folder and a licenses page served
by the Host now.

## D152 · 2026-12-08 · The web client's behavior in L3.1

I settle the eight behavior points of the L3.1 mockups as written: Categorías and Ajustes join the sidebar; Categorías works as
31 A, and a pending edit is also saved when the tab closes or reloads; an edit shows in every tab, and between two tabs editing the same
category the last saved text stays; opening a project as in the desktop; **opening a project in the browser does not open it in the
Engine in L3.1** (no acquisition, no extraction going on, never stopping another project's work; decided again in L3.2 and L3.4); «Ajustes
del proyecto» as 33 B with «Cambiar plantilla»; Ajustes as D151; the library changes from Ajustes, and Projects' library panel keeps only
«Abrir en el Explorador», as the desktop's.

## D153 · 2026-12-08 · One click opens a project, without Projects' side panel

In my check of `l3.1`, I find a double click to open each project awkward, and Projects' side panel redundant, since the
project's page already has those options; the desktop app changes the same way. In Projects, in the browser and in
the desktop app, one click on a row opens its project; the side detail (01 B's right panel with «Abrir proyecto», «Renombrar»,
«Eliminar» and the project's facts) goes, since the project's page has rename, open folder and delete. Enter on a focused row opens it,
F2 and Delete still act on the focused row. A project that cannot be read does not open: its row offers its folder and delete, and its
tooltip says why. The tip «Doble clic en un proyecto para abrirlo» is no longer shown. This changes 01 B (D58) and D152's point on
opening a project; the empty Projects page keeps its library panel.

## D154 · 2026-12-08 · The browser version closes 30 s after its last tab

In the same check, I find 5 minutes too long before the browser version closes by itself. Given the drawback that a
connection cut longer than the wait (the PC suspending, the browser freezing a tab) finds Clipper closed, I chose 30 seconds rather
than 10 s, 1 minute or keeping 5 minutes. The other conditions stay (D144, D148 point 5): no tab, no call in flight, no launch address
waiting and no work running. This changes the time of D148 point 5.

## D155 · 2026-12-08 · Slice L3.1 done

Slice L3.1, «Categories, templates and settings» in the web client, is done, with the rebuilt candidate
`artifacts/candidates/l3.1` (0.13.0) and `l3.1-linux.tar.gz` (Technical Architecture §19). I checked it on
Windows with my data: Categorías in the browser, one click opening a project without Projects' side panel (D153) and the browser
version's 30 s (D154). Tests: the suite on Windows (294 passed) and on the Kubuntu PC (282 passed), none failed, and the 31
Playwright checks on both. Covered: Categorías (31 A), a project's page with «Resumen» and «Ajustes del proyecto» (131 A, 33 B), Ajustes
(D151), the behavior of D152 with D153 and D154, in both clients where D153 applies. No hands-on check on the Kubuntu PC. Left in
NEXT_STEPS: two tabs editing different text fields of one category, a refused name sent while the tab closes, and what «open a project»
means in the browser (L3.2, L3.4). Commit `e4902ee`.

## D156 · 2026-12-08 · Screen 141 A: the tab that opens a project takes the work

From the [L3.2 mockups](../design/l3.2-web-20261208/README.md), after the [L3.2 audit](reports/L3.2-AUDIT-20261208.md): in the browser,
opening a project works on it, as in the desktop (the Engine opens it, so its sources are acquired, watched and prepared, D128). If another
tab showed another project, that project waits, and its tab says so with «Trabajar aquí», which takes the work back. Closing a tab stops
nothing (D144); a tab that goes back to Projects lets its project stop only when no other tab shows it. This replaces D152's point that the
browser never opens a project in the Engine. The desktop app does not change. Alternatives considered: asking before pausing a working project (141 B),
or the working project keeping the work while another opens only to look (141 C).

## D157 · 2026-12-08 · Screen 142 A: Clipper's folder window for files and folders, and a drop uploads

From the same mockups: «Archivos» and «Carpeta» in «Añadir fuente» open Clipper's folder window (121 A), which gives real paths, so files
are added as in the desktop (several at a time with Ctrl or Shift, only video and audio listed). Files dropped from the file manager onto the
page, which the browser gives without a path, are uploaded: Clipper keeps each until its audio copy is made (D76), then deletes it; such a
row has no original's folder to open. A dropped folder shows how to add it with «Carpeta». Alternatives considered: no upload at all (142 B), or the
browser's own file window uploading «Archivos» (142 C).

## D158 · 2026-12-08 · The web client's behavior in L3.2

I settle the eight behavior points of the L3.2 mockups as written: Fuentes between Resumen and Ajustes del proyecto as 41 B with
S4's columns, a project with a template opening on it, and Resumen with the «Añadir fuentes» step; «Añadir fuente» as 42 A and 42 C with 91
A's track step; the preview as 43 A with the audio playing in the browser; opening as D156; Ctrl+V with a link; the row's menu (Reintentar,
Abrir carpeta, Quitar to the Recycle Bin or the Trash); several tabs on one project moving together; the 41 sheet's page conditions. As built, the
Resumen step is the desktop summary's own «Ver las fuentes» (the desktop has no «Añadir fuentes» step there).

## D159 · 2026-12-08 · Slice L3.2 done

Slice L3.2, «Sources» in the web client, is done, with candidate `artifacts/candidates/l3.2` (0.14.0) and `l3.2-linux.tar.gz`
(Technical Architecture §20). Tests: the suite on Windows (299 passed) and on the Kubuntu PC (287
passed), none failed, and the 39 Playwright checks on both. Covered: Fuentes (41 B with 53 A's columns, 42 C), «Añadir fuente» (42 A with
91 A), the preview (43 A) with the audio played in the browser, the tab that opens a project taking the work (D156), files and folders
through Clipper's folder window and dropped files uploaded (D157), the behavior of D158. No hands-on check
on the Kubuntu PC. Left in NEXT_STEPS: a reload taking the work back, a deleted copy of an uploaded source, a Linux rename during
an upload. Commit `9b4db21`.

## D160 · 2026-12-08 · The web client's Voces in L3.3, without mockups

After the [L3.3 audit](reports/L3.3-AUDIT-20261208.md): the desktop settles every screen of S4 (51 A, 52 A, 56 A with D85–D94) and
the browser leaves no screen open between alternatives, so no mockups are drawn. I settle
the seven behavior points of the audit as written: Voces between Fuentes and Ajustes del proyecto with the
character count as its badge (in the warning color when the voices need the user), the hero's «Voces por confirmar» and Resumen's «Ver
las voces»; the tab as the desktop's; the samples played in the browser one at a time with D94's margins and fade; «Añadir personaje» and
«Renombrar» in a dialog, «Quitar personaje» with its confirmation; several tabs on one project moving together, keeping what is being
typed; a tab whose project waits for another tab (D156) still answering, only the preparation waiting; the 51 sheet's conditions (the
audio models missing, the audio engine restarted). The Engine, the Host and the desktop app do not change.

## D161 · 2026-12-08 · Slice L3.3 done

Slice L3.3, «Preparation and voices» in the web client, is done, with candidate `artifacts/candidates/l3.3` (0.15.0) and
`l3.3-linux.tar.gz` (Technical Architecture §21). I checked Voces on Windows with my data and listened to samples; they
sound as in the desktop version. I first expected «Otras 10» in «Muestras por asignar» to bring
candidates like the selected character (Mando); I found that Mando's own page already proposes phrases like him and kept the
behavior as it is, so nothing changes. Tests: the suite on Windows (299 passed) and on the Kubuntu PC
(287 passed), none failed, and the 47 Playwright checks on both. Covered: Voces (51 A with 52 A and 56 A) with the behavior of D160. No
hands-on check on the Kubuntu PC. Commit `0a4ef83`.

## D162 · 2026-12-09 · The web client's Extracción in L3.4, without mockups

After the [L3.4 audit](reports/L3.4-AUDIT-20261209.md): the desktop settles S5's Extraction screen (61 A with the 61 sheet, D105, D107,
s5.1's «Modelo local» box, S7's following list, s8.1's model banners, s8.3's retry of every failed file) and the browser leaves no screen
open between alternatives, so no mockups are drawn. I settle the six behavior points of the
audit as written: Extracción between Voces and Ajustes del proyecto without a badge, the hero's extraction pill
and Pausar, Reanudar, «Reintentar las N fuentes» and Cancelar in Renombrar's place while it runs, and the footer's «Extrayendo»; the tab
as 61 A with every S5 behavior; «Ver en la Biblioteca» not shown until L3.5 brings the Library; a tab whose project waits for another tab
(D156) showing its queue as it was left, with the pill «● En espera · 3 de 9» instead of «Extrayendo», no «Extrayendo» in the footer, and
its buttons keeping the choice for when the project works again; several tabs on one project moving together, the box included; nothing
more for other projects' queues (no list of waiting queues on Projects). With this the Engine is fixed where only the browser
could reach it: pausing or cancelling a project's extraction stops the running file only when it is that project's.

## D163 · 2026-12-09 · Slice L3.4 done

Slice L3.4, «Extraction» in the web client, is done, with candidate `artifacts/candidates/l3.4` (0.16.0) and `l3.4-linux.tar.gz`
(Technical Architecture §22). I extracted one video («Ratcha») in the browser version on Windows and on the Kubuntu PC: Windows gave 5
published and 13 to review, Linux 12 and 37, in about the same time. My comparison found the same preparation, phrases and
special sounds on both, and different language models (my imported Qwen4-35B-A3B-UD-IQ2_M on Windows, the recommended Qwen 3.5 4B on
Linux) and slightly different answers in Voces, so not an OS difference. Knowing that, I closed it as it is, to look closer in the Library slice.
Tests: the suite on Windows (300 passed) and on the Kubuntu PC (288 passed),
none failed, and the 51 Playwright checks on both. Covered: Extracción (61 A with the 61 sheet) with the behavior of D162 and the Engine's
fix. Commit `0cd308f`.

## D164 · 2026-12-09 · The web client's Biblioteca in L3.5, without mockups

After the [L3.5 audit](reports/L3.5-AUDIT-20261209.md): the desktop settles S7's Library (71 A with the sheets 72–74, D111–D114, s8.1's
model load before a whole-Library re-extraction) and the browser leaves no screen open between alternatives, so no mockups are drawn.
I settle the six behavior points of the audit as written:
Biblioteca between Extracción and Ajustes del proyecto with every non-rejected clip as its badge, the hero's «Ver en la Biblioteca» after
a finished extraction with clips (L3.4's withheld button, D162 point 3), and «Reclasificar los pendientes…» and «Volver a extraer toda la
Biblioteca…» in the «⋯» menu while the Library shows; the tab as 71 A with every S5 and S7 behavior and the draggable divider (D113),
whose place each browser remembers; the waveform drawn as the desktop's, a right click on a cut mark removing it; a draft asking before it
is lost inside Clipper with the desktop's question, while closing or reloading the browser tab gets the browser's own leave warning;
several tabs on one project moving together, each keeping its own draft, and a tab whose project waits for another tab (D156) editing
clips, its reclassification or whole-Library re-extraction running when the project works again; nothing in S7's rules changes. The
Engine and the Host do not change.

## D165 · 2026-12-09 · Slice L3.5 done

Slice L3.5, «The Library» in the web client, is done, with candidate `artifacts/candidates/l3.5` (0.17.0) and `l3.5-linux.tar.gz`
(Technical Architecture §23). Tests:
the suite on Windows (300 passed) and on the Kubuntu PC (288 passed), none failed, and the 55 Playwright checks on both. Covered: Biblioteca
(71 A with the sheets 72–74) with the behavior of D164 and the browser's check of a clip another tab changed. Commit `fee6e38`.

## D166 · 2026-12-09 · The web client's Exportación in L3.6, without mockups

After the [L3.6 audit](reports/L3.6-AUDIT-20261209.md): the desktop settles S8's screens (81 B with sheet 83, 82 B with its dialog, the
export folder in Ajustes of sheet 83 case 7, D120–D122) and where the global profiles live (a side navigation item), and opening the
exported folder works as Ajustes' «Abrir en el Explorador» already does in the browser, so no mockups are drawn. I settle
the six behavior points of the audit as written: Exportación between Biblioteca
and Ajustes del proyecto without a badge, «Exportación» in the side navigation between Modelos and Ajustes, and the export folder in
Ajustes' Biblioteca group; the tab as 81 B with every S8 behavior; the profiles page and dialog as 82 B; the export folder chosen in
Clipper's folder window (121 A), «Abrir la carpeta» opening the PC's file manager through the Host, and no download of the `.cvo` through
the browser; several tabs showing the same running export, a tab whose project waits for another tab (D156) exporting as usual, and leaving
the tab or the browser not stopping an export; nothing in S8's rules changes except D167.

## D167 · 2026-12-09 · A `.cvo` warns only of clips over Overlay's 10 minutes

At the start of L3.6, about the open NEXT_STEPS item on clips over 10 s in a `.cvo` (D121 point 4), I noted that
CrossVoice Overlay no longer has a 10 s limit: the limit is now 10 minutes. Overlay's source agrees (read-only, commit `aba88143f`
there: `GameplayAudioLimits.MaximumFrames` is 10 minutes at 48 kHz, C6-APO01, superseding its earlier 10 s). So a `.cvo` keeps every
published clip as D121 point 4 says, and its «Quedan fuera» counts only clips longer than Overlay's current limit, 10 minutes, which no
Clipper clip reaches (D19 caps clips at 30 s); the text says 10 min. This settles the NEXT_STEPS item: no listing or leaving out is
needed. It changes the Engine's limit and the text in both clients.

## D168 · 2026-12-09 · The browser version closes 10 s after its last tab

During my check of L3.6 I lowered the wait after the last web tab closes. A web Host now stops by itself 10 seconds after the last tab closed with no work running, instead of D154's 30 seconds;
the rest of D144 and D154 stands (work still keeps it running; a tab that reloads or reconnects within the time keeps it).

## D169 · 2026-12-09 · Slice L3.6 done

Slice L3.6, «Exports» in the web client, is done, with candidate `artifacts/candidates/l3.6.2` (0.18.2) and `l3.6.2-linux.tar.gz`
(Technical Architecture §24). In my first check of `l3.6` an export seemed to do nothing (it
was done at once) and Explorer opened behind the browser; `l3.6.1` brought the window to the front and kept «Abrir la carpeta» for written
destinations, and `l3.6.2` added the 10 s close of D168.
Tests: the suite on Windows (300 passed) and on the Kubuntu PC (288 passed), none failed; Playwright 59 on the Kubuntu PC and 58 of 59 on
Windows, the one failure the inherited L2 models check, which passed on rerun. Covered: Exportación (81 B with sheet 83), the profiles page
(82 B), the export folder in Ajustes, with D166–D168. Commit `4ee3ade`.

## D170 · 2026-12-09 · The web client's Incidencias in L3.7: a page, with the report form as a dialog

After the [L3.7 audit](reports/L3.7-AUDIT-20261209.md): in the Desktop the diagnostics and the report form are windows of their own,
which the browser does not have. For where they show, I choose A: «Incidencias» opens a page of the shell (`#/issues`),
selected in the sidebar, with the diagnostics window's content (16 A with S10's «Enviar informe»), and «Enviar informe» opens the
report form (102 B) as a large modal dialog over it, with the privacy notice and the sent reports as small dialogs over the form. Alternatives
considered: both as dialogs (B), or mockups first. I settle the other behavior points of the audit as written:
«Incidencias» at the bottom of the sidebar with the count of new errors (101 A), the moment they were last seen kept per browser;
Ajustes gains «Ayuda» with «Diagnóstico», «● N errores hoy» and «Ver diagnóstico» (the licenses wait for S11, D151); the diagnostics
and the form with every S9 and S10 behavior, «Abrir carpeta de registros» through the Host, the OS row named «Linux» on Linux; the
version notice read by the Host once per start (the Desktop process reads it for the WPF app; the browser version has none) and shown
next to the version at the bottom of the sidebar, «Descargar» opening the release page in a new browser tab; the footer tips become
the Desktop's whole list, with a Linux form of the Recycle Bin tip; nothing in S9's or S10's rules changes.

## D171 · 2026-12-09 · Slice L3.7 done, and both clients are kept

Slice L3.7, «Incidencias, reports and the version notice» in the web client, is done, with candidate `artifacts/candidates/l3.7`
(0.19.0) and `l3.7-linux.tar.gz` (Technical Architecture §25). Tests: the suite on Windows (301 passed) and on the Kubuntu PC (289 passed), none failed, and the 63 Playwright checks on both.
Covered: «Incidencias» as a page with its count, the report form as a dialog, Ajustes' «Ayuda» and the version notice read by the Host,
with D170. With L3.7 the milestone L3 «Web parity» ends. At its end I decided which clients stay (D140): the WPF desktop app stays the Windows app, and the web client stays the Linux app and an option on Windows; the web client does
not replace WPF inside a native window.

## D172 · 2026-12-09 · S11 is split into six slices

After the [S11 audit](reports/S11-AUDIT-20261209.md), I adopt its split (§8): S11.1 «Release readiness» (the
application icon, the third-party notices, Ajustes' licenses row in both clients, removing the unused laughter ResNet, the used launch
address page, the Windows launcher's language, the Desktop's export loop on a removed character), S11.2 «Windows installer», S11.3
«Linux package», S11.4 «Public repository and CI», S11.5 «Website section and Overlay's link» (a separate task in the CrossVoice
repository, D51) and S11.6 «First-version acceptance». Each has its own candidate and closing check (D7). Alternatives considered: a different split.

## D173 · 2026-12-09 · The public repository keeps the history, rewritten

At the start of S11 I decided (audit §3.3): the public repository keeps the commits, rewritten before the first push so that every
author is my GitHub no-reply address and the local paths and names that must stay out (audit §3.2) are replaced in every
version of every file; the scan of the rewritten history, not only of the last tree, is the evidence I check before the
push. Alternatives considered: a fresh history with one initial commit, or publishing the code only.

## D174 · 2026-12-09 · The Windows installer is Inno Setup, per user and self-contained; below the GPU floor Clipper warns

At the start of S11 I decided (audit §2.1): the Windows installer is made with Inno Setup, installs per user (no UAC) and carries .NET
(self-contained), so nothing else is installed first. A graphics card below the floor of D62 (RTX 3070) is warned and the user may go
on, instead of getting the «a compatible GPU is needed» page; this settles what D62 left to S11. Alternatives considered: refusing below the floor,
or another installer tool or a per-machine install.

## D175 · 2026-12-09 · Clipper's code is licensed under Apache-2.0, with a NOTICE file

At the start of S11 (audit §3.4), after a comparison of MIT, Apache-2.0 and GPL-3.0 and of what each asks of someone who
redistributes Clipper commercially, I chose Apache-2.0 with a NOTICE. The public repository carries the Apache License 2.0 as `LICENSE` and a
`NOTICE` file with Clipper's attribution (its name, «Copyright 2026 CrossVoice», the original author and the original repository's
address once it exists), which any redistribution must reproduce (Apache-2.0 §4d). The license grants no right to the CrossVoice name
(§6). Ajustes' licenses show the NOTICE beside the third-party notices. I then considered adding a clause requiring a visible
attribution to CrossVoice Clipper, its repository and its author in any redistributed derivative; since an added condition makes the
license a modified Apache (not OSI-approved, incompatible with other licenses) and GPL-3.0 §7(b) is the standard way to require it,
I kept Apache-2.0 unmodified with that attribution in the NOTICE. Alternatives considered: MIT, GPL-3.0 (with or without a §7(b) attribution term),
or a modified Apache-2.0.

## D176 · 2026-12-09 · Screens 111 A, 112 A, 113 B and 114 A

From the [S11.1 mockups](../design/s11.1-release-20261209/README.md): the application icon is the sidebar's brand mark on a dark tile
(111 A), for the Desktop's exe and windows, the Start menu and the shortcuts, the installer, the Linux menu entry and the browser tab;
the licenses are a list (Clipper's Apache-2.0 license with its NOTICE, «Incluido en Clipper» and «Se descarga al primer inicio», each
with its version, license and «Ver texto», and «Copiar todo») in a dialog in the browser and in a window in the Desktop, which until now
opened the text file in the system's editor (112 A); a used or expired launch address gets a page with Clipper's look that says why and
how to open a new tab on Windows and on Linux, still refused (113 B); a graphics card below the floor gets a permanent amber warning and
works as a compatible one (114 A, D174). Alternatives considered: the blue wave (111 B) or the clip (111 C), the text in a new tab (112 B), plain text
(113 A), blocked until «Probar de todos modos» (114 B).

## D177 · 2026-12-09 · Slice S11.1 done

Slice S11.1, «Release readiness», is done, with candidate `artifacts/candidates/s11.1` (0.20.0) and `s11.1-linux.tar.gz`
(Technical Architecture §26). Tests: the suite on Windows
(303 passed) and on the Kubuntu PC (290 passed), none failed; Playwright 67 on the Kubuntu PC and 66 of 67 on Windows, the one failure an
inherited L3.2 check's own race, which passed on rerun. Covered: the application icon (111 A), Clipper's Apache-2.0 license and NOTICE with
the licenses in both clients (112 A), a card below the floor warned and Pascal refused (114 A, D174), the launch page (113 B), the
launchers' saved language, the Desktop's export loop fixed and the laughter ResNet removed (D176).

## D178 · 2026-12-09 · Installer screens 115 B, 116 A, 117 A, 118 B, 119 A and 120 B

From the [S11.2 mockups](../design/s11.2-installer-20261209/README.md), drawn after the [S11.2 audit](reports/S11.2-AUDIT-20261209.md), I kept:

- the wizard is always dark, Inno's dark style on Clipper's surface color `#141416` with its own title bar (115 B);
- the Apache-2.0 license is an informational page with no acceptance (116 A);
- the shortcuts are two optional tasks: the desktop shortcut, ticked by default, and «CrossVoice Clipper en el navegador», not ticked by
  default (117 A);
- on an update, the progress page says that Clipper was closed and that the data and the library are not touched (118 B);
- the finish page has one ticked checkbox, «Abrir CrossVoice Clipper» (119 A);
- the uninstaller's confirmation is Clipper's own window with an unticked «Borrar también los datos de Clipper» (120 B).

Both clients are always installed; the options choose shortcuts only. Alternatives considered: light (115 A) or following Windows (115 C), Inno's
license page with «Acepto» (116 B), the three-way «¿Cómo quieres usar Clipper?» (117 B), Inno's plain progress (118 A), a second finish
checkbox for the browser (119 B), or a separate Yes/No question after the confirmation (120 A).

## D179 · 2026-12-09 · The installer speaks Clipper's saved language

With the S11.2 mockups I decided: the installer and the uninstaller use the language saved in Clipper, when there is one, and Windows'
language otherwise. Inno chooses its language before any script runs, so Clipper keeps the installed copy's language value (`Inno Setup:
Language` in its per-user uninstall key) equal to the saved language. An update then opens in that language through Inno's
`UsePreviousLanguage`. A first install, with no Clipper installed, uses Windows' language. Alternatives considered: Windows' language always.

## D180 · 2026-12-09 · My real install is a clean first start

With the S11.2 mockups I decided: my one real install of the S11.2 setup uses the installed Clipper's own data folder
(`%LOCALAPPDATA%\CrossVoiceClipper`) and shows the real first start, which downloads the engine again. My candidate data in
`.local/my-check-s1` is not copied or touched. Alternatives considered: copying the candidate data into the installed data folder. I also installed Inno Setup 6.7.3 with winget in user scope (done 2026-12-09).

## D181 · 2026-12-09 · The options page asks how to use Clipper (117 B)

Changed right after D178, while the installer was being built, to 117 B. This supersedes
D178's 117 A. The options page asks «¿Cómo quieres usar Clipper?»:

- «En su ventana» puts «CrossVoice Clipper», the desktop app, in the Start menu;
- «En el navegador» puts «CrossVoice Clipper en el navegador» there instead;
- «Las dos» puts both.

«Poner los accesos también en el escritorio», ticked by default, repeats them on the desktop. Both clients are always installed. An
update starts from the previous choice. With «En el navegador» alone, the finish page's checkbox opens the browser version. Alternative
dropped: the two checkboxes of 117 A.

## D182 · 2026-12-09 · With no browser tab open, the desktop app takes over

During my check of the 0.21.0 setup, I opened the browser version, closed its tab, and 10 s later the desktop app did not open.
The browser version was still downloading the engine of the first start. D144 keeps a web
Host running while it has work, so the desktop app showed «abierto en el navegador» (122 A). I chose that the desktop app takes
over.

Opening the desktop app while the browser version runs with **no tab open** (no call in flight, no launch address waiting for its
browser) now stops the browser version's Host and opens the desktop app on the same data folder. The work goes on there: the engine's
download resumes, and an extraction resumes as after any stop (S9). With a tab open, the desktop app still says that Clipper is open in
the browser (122 A).

This narrows D144: work still goes on when the browser leaves, until the desktop app is opened. The web Host's own stop 10 s after its
last tab with no work (D168) is unchanged. Alternatives considered: keeping D144 as it was.

## D183 · 2026-12-09 · Slice S11.2 done

Slice S11.2, «Windows installer», is done, with the setup `CrossVoiceClipper-0.21.2-windows-x64-setup.exe` (SHA-256 `16e2d0dd1744fd8a1ea3d2c84b7eed64f0d04da31470b699f78b4d09cc0e5961`).
What I checked:

- I installed 0.21.0, then 0.21.1 and 0.21.2 over it;
- I saw the wizard;
- after closing the browser tabs, the desktop app took over (two `host.handed_over` in my diagnostics, the desktop's Host started half a
  second later).

Tests: suite 307 passed, 0 failed, 7 skipped; Playwright 67 of 67; the silent installer checks 54 of 54.

## D184 · 2026-12-09 · The Linux program goes to `~/.local/opt/crossvoice-clipper`

At the start of S11.3 I decided ([audit](reports/S11.3-AUDIT-20261209.md) §5.1): `install.sh` puts the program in
`~/.local/opt/crossvoice-clipper` (or a folder given to it), apart from the data folder `~/.local/share/CrossVoiceClipper`, so no two
folders side by side differ only in case and a hyphen. Alternatives considered: `~/.local/share/crossvoice-clipper`.

## D185 · 2026-12-09 · The Linux scripts speak Clipper's saved language

At the start of S11.3 I decided (audit §5.2): `install.sh` and `uninstall.sh` use the language saved in Clipper when there is one, read
by the package's Host from the data folder, and the system's language otherwise (Spanish for `es*`, English for the rest), as the Windows
installer does (D179). Alternatives considered: always the system's language.

## D186 · 2026-12-09 · `install.sh` also asks about a desktop shortcut

At the start of S11.3 I decided (audit §5.3): besides the menu entry, `install.sh` asks «¿Poner también un acceso en el escritorio? [S/n]»,
yes by default, as the Windows installer offers its desktop shortcuts (D181). Alternatives considered: the menu entry only.

## D187 · 2026-12-09 · The Ubuntu 24.04 check runs in `bwrap`

At the start of S11.3 I decided (audit §5.4): the Ubuntu 24.04 start check runs Canonical's `ubuntu-base-24.04` root file system with
`bwrap` on the Kubuntu PC, as the normal user, with nothing installed on the system. It is stated as a container check (glibc 2.39, no
GPU, no 24.04 desktop). Alternatives considered: podman installed with `sudo`.

## D188 · 2026-12-09 · Slice S11.3 done

Slice S11.3, «Linux package», is done, with `crossvoice-clipper-0.22.0-linux-x64.tar.gz` (SHA-256
`38cf026c3febfeb6ab2c6b067b2a84150635e575db5b874e8ee1e06097df505f`), installed and updated on the Kubuntu PC; I looked at
the menu entry with its icon, the desktop shortcut and the three test projects in Dolphin's Trash. Tests: suite 308 passed on Windows and 294 on Kubuntu, none failed;
Playwright 67 of 67 on both; `Test-LinuxPackage.sh` 55 of 55; `Test-Ubuntu2404.sh` 8 of 8; the link and Trash check passed with my installed
copy.

## D189 · 2026-12-09 · Releases are signed with my Certum certificate, locally

At the start of S11.4 ([audit](reports/S11.4-AUDIT-20261209.md) §5, S11 audit §9 item 6) I decided, since I already
have a Certum signature: Clipper signs as Overlay does (C6-SIGN01): the Certum cloud certificate in the SimplySign virtual card,
selected by its thumbprint from the current user's store, one `signtool` call for all files (one SimplySign prompt), SHA-256 digests and
Certum's RFC 3161 timestamp. Signed: Clipper's own PE files and any unsigned third-party PE file in the Windows program, then the setup
and its uninstaller. Microsoft's files are left as they are. Built and checked first with a throwaway self-signed certificate. Alternatives considered:
unsigned for the first version, or a signing service.

## D190 · 2026-12-09 · The repository is `CrossVoice/CrossVoiceClipper`

At the start of S11.4 I decided (S11 audit §9 item 7): the public repository is `CrossVoiceClipper` in the GitHub organization
`CrossVoice`, so `UpdateCheck.RepositoryLatest` is `https://api.github.com/repos/CrossVoice/CrossVoiceClipper/releases/latest`. Only Clipper's rewritten copy is ever pushed there; Overlay's
repository is never touched (D51). Alternatives considered: my personal account.

## D191 · 2026-12-09 · Release drafts are made by Actions with the Linux package, the signed Windows setup is added from this PC

At the start of S11.4 (S11 audit §9 item 8) I first chose drafts built by GitHub Actions on a tag, then, since SimplySign needs my
interactive login and cannot sign in GitHub, a mixed approach. A tag `v*` makes a draft release with the Linux tar.gz and its SHA-256, built by
Actions; the Windows setup is built and signed on this PC by `Build-Release.ps1` and uploaded to that draft as a manual
step. Publishing stays a manual click. Alternatives considered: everything built here, or unsigned drafts from Actions.

## D192 · 2026-12-09 · The first version is 1.0.0, after `1.0.0-rc.N` pre-releases

At the start of S11.4 I decided (S11 audit §9 item 9): pre-releases `1.0.0-rc.1`, `rc.2`… (GitHub pre-releases, which the version notice
does not read), then 1.0.0. Alternatives considered: another scheme.

## D193 · 2026-12-09 · The public repository is authored as Mateo

At the start of S11.4 (S11 audit §9 items 10 and 12, audit §2) I decided how the public repository is published.
In the public repository:

- every commit's author and committer is «Mateo <crossvoice@over9th.com>»; I use that address instead of a
  GitHub no-reply address, knowing it is public in every commit and links to my profile only if
  verified in my GitHub account (this replaces D173's no-reply address);
- `docs/`, `research/` and local scripts are removed from every rewritten commit; the code keeps
  its history;
- the current documents and research enter
  in one commit on top; local scripts and notes are never
  published;
- the real-app captures that show local paths have them covered; the prototype's captures do not travel (they exist only in removed
  history);
- the remaining local paths, the Kubuntu PC's user and address are replaced as the audit's §2.2 lists.

This working repository keeps the original record until the push. Alternatives considered: publishing the code
only, or rewriting every version.

## D194 · 2026-12-09 · After the first push, the working folder adopts the public history

At the start of S11.4 I decided (audit §2.4): at the push, this folder's `main` becomes the public history,
the old history stays in a local branch `private/history-before-public` that is never pushed, and this repository's Git identity becomes
`Mateo <crossvoice@over9th.com>` (D193). Alternatives considered: keeping both lines and rewriting before every push.

## D195 · 2026-12-09 · D189–D194 hold for every later push

The rules of D189–D194 (the signed
Windows setup, only Clipper in `CrossVoice/CrossVoiceClipper`, the author `Mateo <crossvoice@over9th.com>` as the only
author, the files that are never published, and the scan with zero findings before a push) apply to every push, not only
the first.

## D196 · 2026-12-09 · Slice S11.4 done

Slice S11.4, «Public repository and CI», is done: `crossvoice/CrossVoiceClipper` is public with its rewritten history (commit `6f71648`),
CI passes on Windows and Linux, and releases are signed with my Certum certificate (checked `Valid` and timestamped on a test setup).
Tests: suite 308 passed, 0 failed, 7 skipped; Playwright 67 of 67 with Firefox; `Test-Installer.ps1` 56 of 56 on the signed setups.
SmartScreen on a downloaded setup and the first release stay for S11.6.

## D197 · 2026-12-09 · Reports go through GitHub, and Clipper sends none

With the code public, Clipper stops sending error reports. In a slice of its own before S11.6, S11.4b
([audit](reports/S11.4b-AUDIT-20261209.md)), «Enviar informe» becomes «Informar en GitHub»: Clipper copies the diagnostics, with names
and paths replaced as before, to the clipboard and opens a new issue in `crossvoice/CrossVoiceClipper`, with no data in the address.
GitHub only, with a plain «Copiar» for anyone who wants to paste the text elsewhere; no email address in the window. Nothing about the
former report server stays in Clipper's code, documents, tests, mockups or tools. This supersedes the sending part of D33, D47, D134,
D135 and D138; the diagnostics, the replacer and the version notice stay. Alternatives considered: keeping the sending with limits,
or also offering an email address.

## D198 · 2026-12-09 · The public repository starts again from one commit

The public history still held the sending code and its documents, so the GitHub repository is deleted and published again with one
commit holding S11.4b's clean tree, which leaves nothing of the old server on GitHub, its Actions logs included. The 37 commits
published until then and the earlier private history stay only on this PC and are never pushed. D193–D195 hold for the new
repository. Alternatives considered: rewriting the 37 commits, or cleaning only the current tree.

## D199 · 2026-12-09 · «Informar en GitHub» shows the text as copied

From the S11.4b [mockups](../design/s11.4b-github-20261209/README.md) I went with 121 B: the window shows the exact text that goes to
the clipboard, in English, with «Copiar» and «Copiar y abrir GitHub», and sheet 122 as drawn. The browser version does the same in a
dialog over «Incidencias». Alternatives considered: 121 A, the former form's preview; 121 C, copying at once without a window.

## D200 · 2026-12-10 · Slice S11.4b done

Slice S11.4b, «Report on GitHub», is done, with candidate `artifacts/candidates/s11.4b` (0.24.0) and `s11.4b-linux.tar.gz` (Technical
Architecture §30). I tried «Informar en GitHub» in the candidate with my data: the copied text holds none of my names or paths, and
«Copiar» and «Copiar y abrir GitHub» work. Tests: suite 305 passed, 0 failed, 7 skipped; Playwright 67 of 67 with Firefox. Publishing
the repository again from one commit (D198) is the next step.

## D201 · 2026-12-10 · The public history is published again, rewritten

After publishing the repository again from one commit (D198), I chose to publish the whole history instead, rewritten: every commit
keeps its date, author and message, and nothing of the former report server stays in any version of any file or in any message. In the
rewritten commits before S11.4b, the sending code, its tests and its renders are left out (so those commits do not build as they
are), the documents are left out (they enter with S11.4b, as the documents entered in one commit at S11.4, D193), and addresses,
formats and the privacy notice's server details are replaced. The last commit's tree is the one published from one commit. This
supersedes D198's single commit.

## D202 · 2026-12-10 · S11.6's opening choices

At the start of S11.6 ([audit](reports/S11.6-AUDIT-20261210.md)) I decided:

- the GPU and model measurements assigned to S11 (an 8 GB card, two compatible cards, the RTX 3070 floor of D62) cannot run on my
  RTX 5090 and RTX 3080 Ti; they stay as known limits after the first version, and 1.0.0 ships without them;
- the tools' download links (FFmpeg, Deno, yt-dlp, D77) stay as they are for 1.0.0; hosting the pinned builds in Clipper's releases
  comes after the first version;
- the setup is not checked on a clean PC without .NET: it is self-contained (D174), Windows Sandbox is off here, and the check is
  recorded as not run;
- the Linux package's container check on Ubuntu 24.04 (D187) and the install on the Kubuntu PC stand for 1.0.0, without a 24.04 desktop.

`Directory.Build.props` carries `1.0.0` for every release candidate and for 1.0.0 itself, because the release workflow compares the
tag's numbers with it; the pre-release suffix comes from the tag. Alternatives considered: measuring on borrowed hardware before
1.0.0, hosting the tools first, turning on Windows Sandbox.

## D203 · 2026-12-10 · The first version is accepted on 1.0.0-rc.1

I accepted the first version on `1.0.0-rc.1`, installed from its GitHub release page:

- on Windows, over my earlier install: SmartScreen showed my name as the publisher; installing again with Clipper open showed the setup's notice
  and closed it; my five projects and my library were left as they were;
- A1: a new project from four local folders of Mandalorian, 25 files, 170 clips exported; A2: a new project from a YouTube link,
  39 clips exported; A3: a new project from a link on the Kubuntu PC, updated over SSH from 0.22.0 with the release's own `install.sh`,
  9 clips exported; I imported each `.cvo` into Overlay and listened to it, and Overlay's own import code accepts all three;
- the first link I tried is age-restricted: yt-dlp asks to sign in, and Clipper refuses it as it should, but its message («private,
  asks to sign in or deleted») does not name the reason. A message of its own comes after 1.0.0, without a new release candidate.

1.0.0 is tagged on the commit that closes S11.6, from the same code as rc.1. Alternatives considered: a second release candidate with
the age-restricted message first.

## D204 · 2026-12-10 · S11.5's choices: Clipper's page on the CrossVoice website

At the start of S11.5 ([audit](reports/S11.5-AUDIT-20261210.md)) I decided:

- Clipper gets a page of its own on the CrossVoice website (`/clipper/`), with a strip on Overlay's Home and a link in the header and
  the footer; from the [mockups](../design/s11.5-website-20261210/README.md) I kept 125 B (Clipper's blue inside the site's header and
  footer) and 126 A (the strip under the compatibility logos);
- the page links straight to the current release's Windows setup and Linux package, with version, size and SHA-256 from a
  `clipper.json` in the website, plus «all versions on GitHub»; each Clipper release updates it and needs a website release;
- the page is in the website's 30 languages, AI-translated, and says Clipper's interface is Spanish and English;
- the page does not present Clipper as only for Overlay: its exports serve any use;
- the link inside Overlay waits for Overlay's next installer, as an Overlay task of its own with its own mockups.

The work is done in the CrossVoice Overlay repository under its rules (D51). Alternatives considered: a band on Overlay's Download page
only, links to `releases/latest` only, Spanish and English only, the link inside Overlay in this slice.

## D205 · 2026-12-10 · S11.5 is done: Clipper's page is on the CrossVoice website

I checked Clipper's page at `https://over9th.com/crossvoice/clipper/`, published by the website release website23 (C6-CLIPPERWEB01
in the CrossVoice repository, D204), and closed S11.5. The link inside Overlay's application stays an Overlay task for its next
installer, and S11.5b stays open. Alternatives considered: keeping S11.5 open until Overlay's in-app link ships.

## D206 · 2026-12-10 · W1's choices: the wiki as a user's guide in English and Spanish

At the start of W1 ([audit](reports/W1-AUDIT-20261210.md)) I decided: the 13 pages of the audit (§2) with a sidebar in that order,
each in English and Spanish, with «Categories and templates» before the first project since a project starts from a template; real screens rendered off-screen with `tools/ui-render` in the page's language; the pages kept in
`docs/wiki/` with the code and copied to the wiki repository at each publication, which is a push of its own. Alternatives
considered: English only, no screenshots, pages kept only in the wiki.

## D207 · 2026-12-10 · W1 is done: the user's guide is in the wiki

I read the published wiki (`https://github.com/crossvoice/CrossVoiceClipper/wiki`) and closed W1: 13 pages in English and Spanish,
categories before the first project, real screenshots and a short animation at the top of every section page, the README linking to
it. A release that changes what a page describes updates that page in `docs/wiki/` and publishes the wiki again. Alternatives
considered: keeping W1 open for a native review of the Spanish pages.


## D208 · 2026-12-10 · N1's choices: Categories before Projects

At the start of N1 ([audit](reports/N1-AUDIT-20261210.md)) I decided, for both clients:

- the side menu reads Categorías, Proyectos, Modelos, Exportación, Ajustes;
- every start after the first one still opens Projects, where the daily work is;
- the first start gets a third step, «Qué buscar» (132 B of the [mockups](../design/n1-categories-first-20261210/README.md)): the
  templates as cards, the suggested one chosen; «Continuar» opens Categories with the chosen template selected. Steps 1 and 2 read
  «paso N de 3»;
- Categories shows a welcome strip while there is no project (131 A), with «Crear el primer proyecto», which opens Projects with the
  selected template chosen;
- the empty Projects page says a project starts from a template of Categorías and links to them (133 A).

Alternatives considered: opening on Categories at every start, or only while there is no project; two first-start steps ending on
Categories (132 A); a permanent «Crear proyecto con esta plantilla» button (131 B) or nothing new on Categories (131 C); the template's
link beside its list (133 B) or the empty page as it was (133 C).

## D209 · 2026-12-10 · N1 is done: Categories before Projects

I followed the new order from a first start with the candidate `n1` on Windows, with a throwaway data folder: the third step, Categories
with the chosen template and its welcome strip, the first project with that template, and the menu with Categorías first. N1 is
done. The Linux candidate is not checked; the guide's screenshots and animations, the release and the wiki's publication come with
the next release. Alternatives considered: keeping N1 open until the release.

## D210 · 2026-12-10 · The Windows engine carries the Visual C++ runtime

torch, CTranslate2, ONNX Runtime and llama.cpp import `msvcp140.dll` and `vcomp140.dll`, which Windows does not include; the engine
worked only where the Microsoft Visual C++ Redistributable was already installed, as on most gaming PCs
([audit](reports/DLL-AUDIT-20261210.md)). The program now ships Visual Studio's app-local runtime files, 14.50, pinned by their
SHA-256 (`tools/release/Copy-VcRuntime.ps1`), and the Host copies them next to the engine's `python.exe` and `llama-server.exe` when
they are missing or older, so an engine installed by 1.0.0 gets them too. Alternatives considered: running Microsoft's installer (the
setup is per user, without UAC), and leaving it to the Redistributable a PC already has.

## D211 · 2026-12-10 · The S7 review replay leaves the roadmap; N2 designs the phrase composer

Replaying my S7 review by scripts to decide rule changes (D110, «pocos clips») is cancelled for now and leaves the next actions; the
observations behind it stay in NEXT_STEPS. The next slice is N2, «Phrase composer», which starts with an audit of its scope and
phases and then mockups of its screens (ROADMAP). Alternatives considered: keeping the replay before N2, and S11.5b first.

## D212 · 2026-12-11 · The phrase composer composes during extraction; video goes to N3

From the [N2 audit](reports/N2-AUDIT-20261210.md) and its [mockups](../design/n2-phrase-composer-20261210/README.md). The composer's
main function is an automatic pass: after a project's files are extracted, the local model proposes lines for every character and
every active category, up to 3 each, made only of runs of words the character said anywhere in the project's sources, in any phrase whose voice is recognized as the character with the certainty a clip needs to publish on its own, whether or not the phrase fits a category (a GBNF grammar; phrases with a doubtful voice are left out), and Clipper
montages them and writes them into the Library as **pending** composed clips, always marked «Compuesta», in the Library, the catalog
(`composed`, its pieces) and the file name (`_compuesta`). The pass is a global setting, off by default, with a per-project override, as
noise reduction (D14). The composer tab asks the model on request with only the character and what I want said, no category (157 C, after 157 A put a category beside the request, which could contradict it); its lines go to the Library pending and without a category, which I choose when I publish them; typing a line is secondary. A piece is any run of words, a single
word included, whose edges fall on a real pause in its source (the measurement found faster-whisper's word times 100–200 ms off); the
inventory lists every word and marks which can be cut; a forced aligner is measured afterwards as its own step. Composed clips are stored
apart from `clips`. Screens: 155 A (the pass as a last row in Extracción), 156 A and B (the «Compuestas» filter and a «Cobertura» view in
the Library), 157 C (proposals as cards, no category). A video made from a composition is slice N3: read on demand from each source's original file or,
for a link, only the needed sections downloaded (D76 unchanged); the source's format and Instagram's 9:16; optional subtitles and
CrossVoice Clipper logo; a visible «compuesta» mark on by default that can be turned off, and always in the metadata. Alternatives
considered: typing a line as the main function (151–153), composed clips in a list of their own (153 B), composed clips published on
their own when clean, a video copy kept per source, and video inside N2.

## D213 · 2026-12-11 · The composer's undrawn details; the notice and the marks

For the N2 candidate, the details the chosen screens leave out ([mockups](../design/n2-phrase-composer-20261210/README.md) 158–161):
«Ajustar» and «Escribir yo la frase» open an editor in place of the proposals in the Compositor's left panel, with the line, «Montar»,
the pieces as the Library's rows with their takes and the words the character never said between pauses marked (158 A); a composed
clip without a category shows a «Categoría» dropdown in its detail and «Aprobar y siguiente» waits for one (159 B); the settings are the
«Composición automática» row after noise reduction in Ajustes and a «Composición» group in Ajustes del proyecto with the same three
choices as noise reduction (161 A and B). The notice about composed lines (160) appears once, only when I turn on the global setting,
and it does not present the marks as a protection: a mark in the name, the catalog or the Library is like a fence round a field, anyone
can take it off, all the more in open-source code. The marks stay because they keep composed lines apart from real ones in my own
Library and exports; the notice says that, and what the lines are. Alternatives considered: the editor as a dialog (158 B), a category
dialog on «Aprobar» (159 A), the notice on the Compositor's first opening, and a notice saying the marks cannot be removed.

## D214 · 2026-12-11 · Takes cleanest first, swapped like building blocks

When the same words were said in several places, each place is a take of one piece. Takes are ordered by how clean they are: the
voice against the floor of the pauses around it, and the music or effects S5's sound model heard behind it (D96), as a score from 0 to
100; the surer transcription only breaks a tie. The montage uses the cleanest. In the Compositor's editor (158 A) each piece has
«Recambios», its other takes cleanest first with their score, ▶ and «Usar», so a piece is swapped like a building block; the Library's
detail keeps 156 A's arrows, in the same order. Alternatives considered: the surest transcription first (the first build), and the take
whose loudness is closest to its neighbours' (audit §2, not built).

## D215 · 2026-12-11 · The length and pieces of a composed line

A composed line is limited only by Overlay's 10 minutes (D167), not by the clip duration limit of extraction (D19), and ▶ plays it
whole. The automatic pass keeps soundboard lines: one short sentence of 3 to 15 words. A request in the Compositor gets lines as long
as it needs (a joke has a setup and a punchline, up to about 40 words). A line the model proposes has two to four different pieces in
the pass and up to six in a request, at most one single word among them in the pass and two in a request, so a line is a few phrases
joined, not loose words strung together; the same piece never comes twice, and a «word» without a letter (a number Whisper heard) is
never a piece. The model is asked for six lines and three are kept. Alternatives considered: 3 to 12 words for every line, and the clip
duration limit for composed lines.

## D216 · 2026-12-11 · The forced aligner comes into N2

My check of the N2 candidates found many pieces that say nothing, or something else («it» from «There it is», «the» that says «where
the»), because faster-whisper's word times are off. Stricter pauses and voice checks lowered them, but only a forced aligner places
each word in the audio. It is measured first with the S1 fixtures' known joins, as Whisper was (audit §5 B), and, if it holds, used to
cut, which also lets words said only in fluent speech into the inventory. Alternatives considered: the aligner as a step after N2.

## D217 · 2026-12-11 · Composing again, rejected lines replaced, no near repeats

«Volver a componer», a link in Extracción's «Frases compuestas» row with a confirmation, removes the automatic pass's pending lines with
their masters, builds the inventory again and composes every character and category anew; approved and rejected lines, the lines sent
from the Compositor and every real clip stay, and nothing is extracted again («Volver a extraer toda la Biblioteca» would extract the
real clips again). Rejecting a line of the pass frees its place, and its character and category are composed again at once without it.
A line whose words nearly repeat another of the same character and category (one holds all the other's words, or they share 60 % of
them) is left out, as is one nearly repeating another of the same answer in the Compositor. Alternatives considered: starting over
through «Volver a extraer toda la Biblioteca», removing rejected lines too, and keeping near repeats to reject by hand.

## D218 · 2026-12-11 · Up to 100 lines per category, while there are new ones

The automatic pass no longer stops at 3 lines per character and category (D212): it composes up to 100, as long as the model finds new
ones. It goes round every pair, about three lines at a time and the pairs with fewest lines first, so every category grows together; a
pair is done when a step gives no new line (a repeat, a near repeat, a line already proposed or rejected) and is tried again when its
inventory changes or a line of it is rejected. The lines «Volver a componer» removes are never proposed again. Alternatives considered:
3 per category, and no limit at all.

## D219 · 2026-12-11 · The composer's fixes from my listening

From listening to the candidate's lines: a piece keeps up to 100 ms of its pause before its first word and 150 ms after its last (never
past two thirds of the pause), from the pause's edges found at twice its own floor, so a soft ending (an «m», an «-ly») is no longer cut, and a piece ends only at a pause of at least 200 ms (or the end of the audio):
a word another follows within 200 ms is in connected speech and sounds clipped alone («get some training», «and so»);
every line of the pass is checked against its category's definition by the model, as a classified clip is, and one that does not fit is
left out, so a category with little material gets fewer lines that fit (the grammar holds a line to the character's fragments, not to a
meaning: written word by word, a line can start towards an idea the fragments do not have and be forced elsewhere); Ajustes has «Frases
por categoría», at least 3, 100 by default, with no maximum; «Ver el modelo» on the «Frases compuestas» row shows every request in this
session with the lines the model wrote and why each was used or left out; and each piece's edges can be moved by hand, 20 ms a step and at
most 500 ms from its take's, in the composed detail and the editor. Alternatives considered: a larger margin alone, no check, and a
grammar that lets the model write nothing.

## D220 · 2026-12-11 · The composer's fixes from my check of `n2.8`

- **The lines per category in use.** The Extracción box says them from Ajustes, not a fixed 100. The setting is disabled while automatic
  composition is off.
- **Pauses are shown.** A paused queue with lines still due shows «En pausa» on the «Frases compuestas» row, instead of «Después de los
  archivos».
- **The composed counts have no target.** «125 de 700» read as unfinished when the pass was done. The tile and each character's row show
  only the lines composed, and the character's bar moves while composing and is full when done.
- **A Compositor request plans first.** «A joke about anything» came back as fragments strung together with no sense, so before each line
  the model writes freely, as «idea: …», what the line means to say (a joke's setup and punchline), then builds the line from the
  fragments under the grammar. «Ver el modelo» shows the idea above its line.
- **The model reviews a request's lines.** Every usable line gets a score of 0 to 10 and a reason from the model; the best three of at
  least 6 are proposed, and none when none is, with the scores in «Ver el modelo».
- **Unsure words stay out.** A word faster-whisper gives a probability under 0.5 is never part of a run.
- **Longer requested lines.** A request's line may have up to 12 pieces, three of them single words.
- **No piece repeats another.** A line where one piece's words are inside another piece of it is left out. A line that starts repeating itself
  («great job kid great job kid …») ends where the repeat starts. Each request gets a new seed.
- **Edges are dragged (162 C).** A piece's edges are dragged on its waveform, in the style of the Library's clip editor: «Clip» and «Con
  contexto», the same handles, «Escuchar», within 500 ms of its take's edges. The buttons of `n2.8` are gone.

My acceptance of the Compositor waits for the first joke that makes me laugh. Alternatives considered: a separate planning request before
the grammar one, a larger model only, and 162 A (it hides the audio outside the piece) and B.

## D221 · 2026-12-11 · Time worked, and the moment's video in Voces

From my check of `n2.10` on a new project:

- **The time left comes back.** With composition on, «Compuestas» had taken the place of «Tiempo restante» in Extracción (155 A drew
  four tiles), so the time left was gone. It is a fifth tile again.
- **«Tiempo total» when the queue is done.** That tile then shows the time the queue spent working, on the files and on the composed
  lines. It does not count pauses, or time with Clipper closed, so a night with the PC off does not inflate it.
- **«10 más» at the end too.** In «Muestras por asignar», the button is also after the last sample, not only at the top.
- **The moment's video in Voces (163 A).** When I am not sure who speaks, I used to find the source file and the time by hand. Now ▶ on a
  sample or suggestion shows its video on the right, from 3 s before to 3 s after, cut from the original file with FFmpeg into a format
  both clients play, with «Repetir la frase» and «Abrir en mi reproductor». A source without video says so.

Alternatives considered: the video under the sample, or in a floating window (163 B and C, not drawn); counting the total time from
«Extraer» to the end.

## D222 · 2026-12-11 · Each piece cleaned on its own and at one loudness

From my check of `n2.11`: in «You're not joking, you look so... Fat.» the last piece could not be heard, although it plays fine in
«Bordes»; and in «Daddy let you down, you take special care of him.» the first piece was quiet and the second loud.

- **Each piece is cleaned on its own.** Cleaned as one line, MossFormer2 took the last piece, said in another voice and another scene, for
  noise and erased it. Cleaned alone, it keeps it.
- **One loudness.** Each piece's voiced level is brought to the median of the line's pieces, never more than 12 dB either way, and the
  line is scaled down if it would clip. So a whispered piece and a shouted one sound like one line.
- **Old lines stay as they are.** The lines already composed keep their masters until they are montaged again: «Volver a componer», a
  take or an edge.
- **While the queue works**, the time tile also says the time worked so far, beside its label.
- **The Compositor proposes as many lines as Ajustes says.** A request proposes up to «Frases por categoría» lines (at least 3), not
  three, asking the model for more rounds as needed (at most 20). When no line reaches the review's bar (6), the best three are shown
  anyway with their score and reason, instead of an empty list («asking for help» for Dr. Evil gave nothing).
- **A request's words point at their fragments.** The fragments holding a word of the request are named first in the prompt («bastard
  phrases» left «bastard» out, though Dr. Evil says it in several runs).
- **What I publish counts as sure.** A phrase of a clip I published with a character enters that character's inventory, even when
  recognition found its voice doubtful: in «Austin Powers Qwen4», 260 of Dr. Evil's 374 clips carried «Voz dudosa». Composing with doubtful
  voices too was left out, since it can put another character's words in his mouth.
- **The moment's video follows the list.** When I answer a sample or suggestion, the video moves to the next one, prepared but not playing,
  and its row is marked.

Alternatives considered: cleaning the whole line and checking afterwards that no piece lost its voice; a fixed loudness target instead of
the line's median.

## D223 · 2026-12-11 · The moment's other phrases can be answered (164 A)

Confirming voices for a new series, I often find that the sample's phrase is said by someone else, so I answer «No está en la lista».
But the character I am looking for speaks in the same seconds, in another phrase that never comes up as a sample, so I lose it. Under
the moment's video, «Otras frases de este momento» now lists every phrase of those seconds, each with ▶ (the video jumps to it) and the
same «¿Quién habla?» answers as a sample, so I mark the character there.

Alternatives considered: the phrases as segments of the video's bar, answered one at a time (164 B).

## D224 · 2026-12-11 · One sample at a time in Voces (165 B, iterated)

Confirming voices with the moment's video, answers went to the wrong card more than once:
- every answer teaches recognition, so the suggestions are worked out again and come back reordered after a delay, and the cards move
  under the mouse;
- the video had already jumped to the next card of the old list, which then disappeared (Zoidberg's «5G chips»);
- with answers on the left and on the right, two panels compete.

So a sample or suggestion is shown one at a time, the moment's video on the left. Beside it, «Este momento» is one list of every phrase
of those seconds in time order. The sample or suggestion is one row of that list, highlighted, with large answers and keys 1–4. The other
phrases have the same «¿Quién habla?» answers, so there is one place to answer.

Answering never changes the card. «Confirmar y siguiente» (or Enter) moves to the next card, the one the Engine gives after the answers,
and the video is always that card's. There are «Saltar», «Anterior» and «Deshacer».

Alternatives considered: the single card with the video on the right (165 A); the other phrases as a separate list under the video (165 B);
advancing as soon as the sample is answered.

## D225 · 2026-12-12 · «Volver a componer» for one character

In Futurama, Zoiberg got 53 composed lines against Bender's 155: recognition doubts 96 % of his clips, so his inventory is small. To
compose his again after approving his clips, «Volver a componer» would have thrown away Bender's 155 pending lines too. Its dialog now
has «De quién»: every character, as before, or one character, whose pending lines of the pass alone are removed and composed again, with
his tried categories, his inventory and his removed lines handled as before; the others' lines stay.

Alternatives considered: a button per character in «Composición por personaje»; waking the queue on its own when a clip is published.

## D226 · 2026-12-12 · «Volver a extraer toda la Biblioteca…» for one character

In Futurama (158 episodes), recognition doubts 96 % of Zoiberg's clips because Clipper had not learnt his voice. Once I confirm more of
his samples in Voces I want his clips made again, without redoing Bender's and without the 2.5 h of a whole re-extraction. The dialog
now has «De quién»: every character, as before, or one. For one character only «Conservar lo que revisaste» applies: in every
extracted file, the phrases that are his now (sure or doubtful) and the phrases of his automatic clips are extracted again exactly as an
extraction does, and his automatic clips are replaced; other characters' clips, reviewed clips and composed lines are not touched. It
runs through the queue like any extraction, and a restart goes on with it.

Alternatives considered: «Borrar todo» for one character; deleting his clips up front, as the whole Library does; reclassifying his
clips without extracting them again (it would not pick up the phrases newly his).

## D227 · 2026-12-12 · The time left from this PC's own pace

Re-extracting Futurama's whole Library showed «quedan 42 h» where the first extraction of the same 158 files had taken 2 h 34 min: the
time left used a fixed 75 s per minute of speech. It now learns from this project's own files: each whole file extracted adds its time
and its speech to two counters, and once they hold ten minutes of speech the time left uses that pace; before, the fixed guess.

Also from that run:
- **«Volver a extraer toda la Biblioteca» resets the time worked**, for every character or one, so «llevas» and «Tiempo total» count that
  extraction only. It had shown «llevas 2 h 36 min» at its start.
- **«Frases compuestas» says «En cola» while files are still queued**, and hides «Volver a componer» until they are done.

Alternatives considered: one pace for every project on this PC; measuring the GPU at the start.

## D228 · 2026-12-12 · Clips per character while extracting, and «Cobertura» without scrolling sideways

- **Clips per character (166 A).** While extracting, the «Clips publicados» tile shows each character's published clips in a column on
  its right, beside the total.
- **«Cobertura» turned (167 A).** The Library's coverage table had a column per category and needed horizontal scrolling. Now it has a
  row per category and a column per character, so it grows downwards only. Each cell keeps «real +composed» and opens its clips.

Alternatives considered: a bar split by character, or chips with the pending clips too (166 B, C); a compact table with slanted headers
and a heat map, or a card per character (167 B, C).

## D229 · 2026-12-12 · The Compositor's live console (168 A)

While the Compositor waits for the model, which can take minutes with many lines wanted, the panel showed only «Pidiendo frases al modelo
local…». Now it shows the model's live console, as the Extraction tab does:
- each round as it starts;
- each idea and line the model wrote;
- each line's outcome or review score with its reason;
- above it: round N of M, the time elapsed, and how many good lines so far out of the wanted ones.

When the request ends the proposals replace it, and «Ver el modelo» keeps the whole record.

Alternatives considered: proposal cards appearing as they come (168 B); a summary by stage with counters (168 C).

## D230 · 2026-12-12 · One «sure voice» everywhere, and a meter that does not claim accuracy

From my Futurama data, read only:
- **Doubtful voice by length.** Bender has 3,034 clips; a doubtful voice is far more common in short ones (89 % under 1 s, 43 % over 4 s).
- **Composed lines from doubtful phrases.** 51 of his 256 composed lines used a piece from a phrase whose clip the Library shows with
  «Voz dudosa». At least one such phrase, «mom thanks for the crystal», is not Bender at all.

The inventory took recognition's present answer, while the Library kept the doubt of its own extraction. So:
- **The inventory leaves out any phrase whose clip is pending with a doubtful voice,** unless I published it.
- **The pass removes its pending lines built from such phrases**, without retiring them, and composes those pairs again.
- **The doubt is right, so the thresholds stay.**

The voices meter said «100 % aprendido» for Bender while some of his references were Zoidberg's lines. It measures how little my last
answers still change what is recognized, not whether the references are right. It now says «estable», and its text says so. I check
the references it lists as least like the others myself; Clipper changes none on its own.

Alternatives considered: recognizing the Library's clips again with the present references; lowering the doubt threshold.


## D231 · 2026-12-12 · A decision answers only its clips, and the Library is read once per change

In my Futurama project (7,290 clips, 448 composed) «Aprobar y siguiente» took 13.6 s and every view of the Library 12.3 s. Measured on
a copy, the Library read rebuilt a character's inventory check, and read every clip again, for each composed line; and each decision
answered the whole Library (5.4 MB) and then the clients read it again on `clips.changed`. So:
- **The Library is built in one pass:** one inventory per character, the clips read once, the characters without their phrases.
- **A decision that keeps the same clips** (approve, reject, recover, the undo of one of them, approving a composed line) answers those
  clips only, with the whole Library's counters and choices (`partial: true`). A split, a join or a new composed line answers the whole
  Library, as before.
- **Revisions:** every `clips.changed` and every Library read carries a count, started from the Host's start time so a restarted Host never
  counts below an earlier one. A client reads the Library again only when the event is
  newer than what it shows; a partial answer counts only when no other change came in between, so another tab's change is still read.
- **The inventory is kept while the same phrases make it,** so an approval that leaves a character's phrases as they were does not build
  it again; the extraction's composition box reads Ajustes once.

Alternatives considered: clients patching rows from the event's clip ids; a request for given clips; caching every phrase's words.

## D232 · 2026-12-12 · The Compositor builds jokes from whole lines, with the context the card allows

On my Futurama copy the Compositor's jokes scored 0–2: the model saw about 6,000 characters of the shortest runs and built lines from
two-word scraps. The grounded prompt raised the mean to about 2, gave the first lines of 6–8, and halved the pieces per line. I listened to
both and chose the grounded one. So, for Compositor requests:
- **The model sees** the character's long, complete lines first (characteristic and varied), a short glue list «rhythm, not meaning», ★
  punchlines and three worked examples, picked once per character from its own lines («Preparando el material de …»).
- **Ideas first:** each idea builds toward a punchline from the list; the runs holding its words are retrieved from the whole inventory,
  then the lines are written with the grammar. The review names the part that fails (situation, escalation, turn, sense), and the next
  round sees it.
- **Cheap fixes from the measurement:** the punchlines already used in the session go back as «already used», and a line does not open
  with the character's own name unless the request names it.
- **The context:** a load tries 32,768 tokens and steps down (16,384, 8,192) while the model runs out of memory or leaves the card less
  than 4.5 GiB for the inference process, down to the model's own 4,096, where the Compositor keeps its earlier prompt. The context that
  fitted is remembered per model and card, and recorded in the diagnostics.
- **The automatic pass keeps its prompt:** its lines are short and bound to a category, it makes hundreds of calls in the background, and
  nothing measured shows it fails as the jokes did.

Alternatives considered: a fixed larger context (it would break 8 GB cards and the default Qwen 3.5 4B with the inference process);
showing every run longest first without the ideas step; fixed examples written for one character.

## D233 · 2026-12-12 · The Compositor's inventory shows only what can be montaged (169 A)

The inventory panel listed every word a character said, most of them grey (said only in fluent speech, never a piece), and a typed
«thank» only said «Bender no la dijo entre pausas». I chose 169 A, «Frases y palabras»:
- **Only what can be montaged:** «Solo lo que se puede montar: N frases enteras, M tramos», and a switch between «Frases» (every run,
  each with ▶ and + into the line at the caret, shortest first, longest first or A–Z) and «Palabras» (the words cut between pauses; a
  click inserts one). The search filters the tab shown. At the foot, a switch also shows the words said only in fluent speech, dim and
  not insertable.
- **«Usar» on a missing word:** its row lists up to three runs that say it, each with ▶ and «Usar». A run stands for the longest stretch
  of the line's words around the missing one that it says in a row, without case or punctuation; «Usar» puts the run's text in that
  stretch's place and the line is montaged again. With no such run the row keeps its help.
- **Read once per change:** the runs come with the inventory (estimated at a few hundred kilobytes for Futurama's Bender) and the
  clients read it again only when its version changes, not on every refresh (D231's lesson).

Alternatives considered: 169 B, a panel that follows the line being typed; 169 C, the inventory grouped by size with a popover for a
grey word.

## D234 · 2026-12-12 · A per-project classifier decides doubtful phrases between characters

When one actor plays several characters the fingerprint puts them close, and the lead rule leaves most of their phrases doubtful (my
«Rick and Mory»: Morty 41 % decided). Measured on a copy of it (EXPERIMENT_LOG, two entries of 2026-12-12), a classifier over the
fingerprint and a few style values decided 96–98 % of held-out answers with one wrong character; when I listened, its twelve
«doubtful → character» samples were right and all three of its «none of the two» were Rick or Morty, two of them under loud noise.
So, inside recognition and with no change to any page:
- **Style per phrase:** 36 values from the audio copy (pitch median, 10th and 90th percentile, range and jump; voiced share,
  periodicity, spectral centroid, tilt and share above 3 kHz; 13 MFCC means and spreads), on the CPU. Speaking rate is left out: it
  told nothing. They are stored with the phrase and its label (project schema 11); a background thread at low priority works them out
  for the open project, file by file, ten minutes of audio per FFmpeg read, and goes on where it was after a restart.
- **The classifier:** multinomial logistic regression (L2, C 0.3, balanced classes) over the standardized fingerprint and style,
  trained on my answers (references and «con ruido» for their character, «No es de la lista» for none) whenever recognition is
  rebuilt. It is sure from a threshold chosen by cross-validation over the answered files: the lowest, from 0.50, whose held-out error
  among the phrases it gives a character is at most 2 %.
- **The rule:** what recognition decides stays. A phrase it leaves doubtful becomes the classifier's character when the classifier is
  sure of one. When the classifier says «none» or is unsure, the phrase stays doubtful: the «none» class learned from 69 rejections
  took noisy and clean phrases of the two characters, so it never rejects.
- **The minimum:** two characters with at least 8 answered phrases each, and 8 «No es de la lista», from at least two files. Cutting
  the answers to N per class, held out by episode: at 5 the rule made up to 4 wrong characters, from 8 on at most 2 (under 2 %).
  Below it, or with one character, recognition is exactly as before.

Alternatives considered: the classifier deciding every phrase, «none» included (it rejected the two characters' noisy phrases); the
Engine's scores plus style instead of the fingerprint (fewer decided); the 10 pitch and spectrum values alone (93 % against 98 %).

## D235 · 2026-12-12 · Episodes that left a watched folder: a filter and a selection (170 C), kept unless I remove them

I moved seasons 7–9 of «Rick and Mory» out of its watched folder (another cast confuses the voice profiles). The project keeps its own
copy of every file, so they stayed «Lista» and were still used; the only way out was removing the whole source. I chose 170 C,
«Filtro y selección», with the shared dialog of the 170 mockups:
- **Detection:** a scan of the watched folder (when it changes and when the project opens) that listed it marks the files no longer at
  their place as «Ya no está en la carpeta», and clears the mark of a file that is back. An unreachable folder or drive never gets to
  that point, and an empty listing marks nothing (a drive coming back can list nothing for a moment), so nothing is marked wholesale.
  The folder's row says «● N ya no están en la carpeta». Nothing is ever deleted on its own.
- **The filter and the selection:** an unfolded folder has «Todos · En la carpeta · Ya no están · Excluidos» (a partition: an excluded
  file counts only as excluded), a check box per episode, a select-all for what the filter shows and Shift+click for a range, which is
  how a season is taken. A bar with the selection's phrases, clips and composed lines, counted by the Host in one query, offers:
  - **«Mantener y no avisar más»:** the files stay as they are, still listed under «Ya no están», and stop counting as a notice. A
    file that comes back and leaves again is told again.
  - **«Excluir del proyecto…»** (asks first): the file is not acquired, prepared, extracted or recognized, its phrases are no pieces
    of composed lines, and it is not copied again when it comes back (its row stays, so the folder's scan knows it). Its audio copy,
    phrases, clips and composed lines are kept. «Incluir de nuevo» undoes it.
  - **«Quitar del proyecto…»:** the dialog counts what they hold and keeps them by default; «Quitarlos del proyecto» deletes their
    audio copy (to the Recycle Bin), phrases, clips (published ones too) and the composed lines that use their pieces, in one
    transaction, as a source's removal does. Other files' references and clips are not touched. It cannot be undone.
- **Stored as item flags** (`item_flags`, schema 5): no migration. The copies are recycled after the Engine's lock is released (D231).

Alternatives considered: 170 A, a notice with a menu on the source; 170 B, the folder as a tree of seasons with check boxes;
deleting files gone from the folder automatically; a search by name prefix to pick a season.

## D236 · 2026-12-12 · N2 is done: the phrase composer and what my use of it asked for

I used the candidates up to `n2.24` on my real projects (Futurama, Rick and Morty): composed lines in the Library, the Compositor's
proposals and its live console, Voces one card at a time with the moment's video, the inventory of what can be montaged, and the files
gone from a watched folder. N2 is done with `n2.24` (the suite, 360, and the 81 Playwright checks pass). Not checked: the Linux candidate.
Left after N2: the cut rule (e) «fin de frase», measured but waiting for my listening, and the items in NEXT_STEPS. No tag and no release
come with it. Alternatives considered: keeping N2 open until a joke made me laugh (D220), until the cut rule was decided, or until the
next release.

## D237 · 2026-12-12 · Between characters: a suggestion's «No» counts against its character only, and the classifier is sure from 0.80

Amends D234. On `n2.24`, in «Rick and Mory», the more answers I gave, the more phrases were doubtful: Morty's «Clipper ya decide» went
72 % → 50 % and his phrases for the Compositor 5,012 → 3,958 over 98 answers. Replaying my answers on a copy (EXPERIMENT_LOG, «Voces: why
doubts grew on n2.24»), two causes:
- **The threshold from cross-validation** jumped 0.79 → 0.96–0.99 when four «No es de la lista» from S01E08 entered: the same actor's other
  voices, which the classifier calls Morty with confidence, keep the held-out error near 2 % at every threshold, so the rule climbed. No
  held-out answer got the wrong character from 0.65 up.
- **A «No» on a character's suggestion counted as «none of the list»** for every character. One, on a Rick suggestion, was Morty's line,
  and it held back the lead of every Morty-like phrase.

I listened to four sets:
- the five answers the diagnosis named: the «No» on Rick's suggestion is Morty; three S01E08 answers are neither, as I had said; the
  fourth sounds like Morty, unsure;
- C′ (characters only, no «none»): 3 of 16 right; without «none» every voice of the show lands on Rick or Morty;
- A + B (that «No» left out everywhere, fixed 0.80): 11 of 16; the classifier at 0.80 6 of 7 (its miss a mixed phrase), recognition with
  the answers left out 5 of 9;
- A′ + B (that «No» against its own character only): 15 of 16 of the phrases it adds to B; the miss is neither character.

So:
- **A «No» on X's suggestion means «not X».** It counts in X's lead when X is the likeliest character and in X's automatic strictness,
  and in no other character's. The classifier leaves it out: it is no «none» sample. A «No es de la lista» from «Muestras por asignar»
  stays «none of the list» for everyone.
- **The classifier is sure from a fixed 0.80**, close to the 0.73–0.78 whose changes I first listened to. The minimum (two recognizing
  characters with 8 answers each, 8 «No es de la lista», two files) and the rest of D234 stay: it decides only between characters, and
  «none» or unsure leaves a phrase as recognition decided it. Answers that say nothing no longer keep the classifier out on their own.

On the copy with my 320 answers: Rick 10,151 sure and 2,639 doubtful (79 %), Morty 4,895 and 2,732 (64 %), against 71 % and 50 % on
`n2.24`; held out by file, 94.3 % of character answers decided, none wrong, 5 of 79 rejections given a character (as on `n2.24`).

Alternatives considered: a suggestion's «No» left out everywhere (it also dropped what those answers rightly say against other voices);
characters only, with no «none» class (C′); 0.90 as the fixed threshold (89 % of held-out character answers decided against 94 %, 4 rejections given a character against 5); keeping
the cross-validation with a stability guard.

## D238 · 2026-12-13 · Extracting or composing, never both: the Compositor's request in the project banner

«Proponer» in the Compositor could not be stopped while the local model worked, and it ran beside a running extraction, both on the GPU.
Extracting and composing now take turns, and a request is stopped as an extraction is:
- **One at a time.** A request that starts while the project's extraction runs pauses it, and resumes it when the request ends, however
  it ends. An extraction I had paused stays paused. «Extraer» or «Reanudar» while a request runs leaves the extraction paused until then.
- **The banner is the request's.** While it runs, the project banner shows «Componiendo · ronda 2 de 3» or «Composición en pausa · ronda 2
  de 3», with «Pausar» or «Reanudar» and «Cancelar» in the place and style of the extraction's, on every tab; the extraction's pill and
  buttons come back when it ends. The same in both clients.
- **«Pausar» frees the GPU.** The model cannot hold a half-written answer, so «Pausar» cuts the running call and «Reanudar» asks it again
  from its start; what earlier rounds wrote and reviewed is kept. The live console says «En pausa · el modelo local no está trabajando».
- **«Cancelar» keeps nothing**: no lines are proposed and the request leaves no entry in the model's log, as if «Proponer» had not been
  pressed.

Alternatives considered: two groups of buttons in the banner, one per job, and buttons that change with the tab; both let the two jobs
race for the GPU. A «Pausar» that waits for the running call to end keeps the GPU busy for tens of seconds.

## D239 · 2026-12-13 · A piece's edges move in freely

Amends D219. A piece's edges, dragged by hand in «Bordes» (the Compositor's editor and a composed clip in the Library), stayed within 0.5 s
of the take's own edges both ways. Trimming «You'll be fine.» towards «be fine.» stopped half way. Now an edge moves **in** as far as the
piece keeps 80 ms, from the left and from the right; **out** it still goes at most 0.5 s past the take's own edge, so a piece does not
take in another phrase's voice. The Engine accepts such a piece as the run it was cut from; both clients follow the same rule.

## D240 · 2026-12-13 · «Dudoso», not «pendiente»; «Cobertura» counts the doubtful real clips

A clip that waits for my review is called **«dudoso»** («doubtful») everywhere in the interface, in both languages and both clients:
the Library's filter («Dudosos 12») and a clip's state («● Dudoso»), Extracción's rows, the notices, Exportación and the Compositor
(a composed line arrives «como dudosa»). The state itself keeps its name in the code and the contracts (`Pending`).

In «Cobertura» each cell said the character's published clips and its composed lines waiting; the real clips waiting were not there.
Now a cell reads «9 +4 +38»: the published clips, **+ the doubtful real clips in amber** (the colour of a doubtful clip's state) and
+ the doubtful composed lines in violet; the legend says «Clips reales · +dudosos · +compuestas dudosas» in the same colours, the
cell's heat counts all three, and its clip list holds every clip of the cell but the rejected ones. Approving or rejecting from that
list stays for composed lines; a doubtful real clip is reviewed in the clips view as before.

Alternatives considered: one violet «+» adding both kinds, and both «+» in violet; either hides how many real clips wait.

## D241 · 2026-12-13 · The model's reasons kept with each clip, and the Library filtered by reason

Reviewing doubtful clips, I want to read why the language model chose a category and why its check did not confirm it, and to take the
doubtful clips one reason at a time («Voz dudosa», «La categoría no está clara»…).
- **The reasons are kept.** The model already writes a short reason (at most 20 words, in English) when it classifies and when it checks;
  they only showed in the «Modelo local» console while extracting. Each speech clip now keeps both (project schema 12), and the Library's
  detail shows them under «Cómo se decidió»: «Modelo: «…»» and «Comprobación: «…»». Clips classified before say «Sin razón guardada: se
  clasificó antes de esta versión»; extracting or reclassifying them again fills them. Choosing another category by hand leaves them
  behind, since they explain the model's category.
- **A filter by reason.** Beside «Frases y sonidos», «Todos los motivos» lists the reasons the doubtful clips have, in the state
  column's order, and keeps the clips that have the one chosen (a clip may have several; the column shows the first).

No mockup: a text under an existing section and one more list in the filters' row, in the place and style of the others.

## D242 · 2026-12-13 · The Compositor's loose words by kind, tagged by the local model

Building a line piece by piece is easier when the loose words are grouped. From the [171 mockups](../design/n2-phrase-composer-20261210/README.md)
I chose A with C's colours: «Palabras» shows a section per kind, Nombres, Verbos, Adjetivos, Pronombres and Otras (adverbs,
prepositions, interjections, numbers…), each with its count and its colour (blue, green, amber, violet, grey), and each word in its
kind's colour; the words said only in fluent speech come last, as before.

The kinds come from the active language model, each word asked with a line the character said it in, since a word's kind depends on
its use. Measured on my Futurama copy with Qwen4-35B-A3B (EXPERIMENT_LOG): Bender's 282 cuttable words in 11.6 s, Zoiberg's 35 in
1.4 s; read by hand, the kinds follow the lines («can» a noun in «trash can», «act» a verb in «you should act better»), with odd cases
only where the transcription is odd. They are kept in the project by word, so a read after that takes under 0.1 s and only words new
to the inventory go to the model. The model is asked only when «Palabras» shows, never while the project's queue is working (D238);
then the words stay in one list with «Las palabras se ordenan por tipo cuando no se esté extrayendo».

Alternatives considered: a word list shipped with Clipper (instant and without the GPU, but blind to each show's own words and to a
word's use, and one list per language); sections without colours (171 A) and a filter by kind (171 B).

## D243 · 2026-12-13 · The corrections after N2 are done

D238–D242 are done with candidate `n2.27`: I used it on my real projects and saw the Compositor's words by kind in the Desktop. What
stays after N2 is in NEXT_STEPS: the suggestions that keep proposing one other voice, the cut rule (e) waiting for my listening, and
the Compositor's small items.

## D244 · 2026-12-17 · Qwen4-35B-A3B-UD-IQ2_M is the recommended model; where it does not fit the card, its experts stay in system memory

The recommended Qwen 3.5 4B leaves too much to review. My «Rick and Mory» extracted again with it left 9,440 doubtful clips, against
3,527 with my imported Qwen4-35B-A3B-UD-IQ2_M, and on S5's labeled data it publishes 32 clips wrong for 71 right, where Qwen4 publishes
14 wrong for the same 71. A friend's PC at Clipper's floor (RTX 3070 with 8 GB, 32 GB of system memory) gets the 4B's results. Qwen4
takes 13.7 GiB of a card; with llama.cpp's `--cpu-moe` its experts stay in system memory, the card holds 2.1 GiB, inside the 3.5 GiB an
8 GB card leaves the language model, and the server takes about 20 GB of system memory. It then classifies about 4 times slower than
on the card, with the same answers (EXPERIMENT_LOG, 2026-12-17).

- Unsloth's Qwen4-35B-A3B-UD-IQ2_M, two files of 15.09 GB and 11.52 GB (26.6 GB), is the recommended model on every card, in place
  of the 4B (D44's list keeps one recommended model).
- Where it does not fit whole on the card with the room the inference process needs (`LlmContext.ReserveBytes`), Clipper keeps its
  experts in system memory by itself, and Models says the extraction will be slower on that card. The screens come with M1's mockups.
- Qwen 3.5 4B stays in the catalog as an optional model, lighter and faster, without the recommended mark.

Alternatives considered: Qwen4's UD-Q4_K_XL (more cautious, not better, with 9 GiB more; EXPERIMENT_LOG); Qwen4 recommended only where
it fits whole and the 4B elsewhere; recommending it everywhere without a notice; taking the 4B out of the catalog.

## D245 · 2026-12-17 · After an update with the 4B active, a notice offers the recommended model

A PC that updates with Qwen 3.5 4B as its active model gets a notice that offers downloading the recommended model (26.6 GB) and
making it active; if I decline, the 4B stays active. The screen comes with M1's mockups.

Alternatives considered: nothing beyond the recommended mark in Models; switching by itself, which downloads 26.6 GB without asking.

## D246 · 2026-12-17 · Under 32 GB of system memory, Clipper warns and suggests the 4B

With its experts in system memory Qwen4 needs about 20 GB of it, measured on a PC with 32 GB; with 16 GB it would page to disk or not
load. On a PC with less than 32 GB, the first start and Models say the recommended model needs 32 GB and suggest Qwen 3.5 4B. The
screens come with M1's mockups.

Alternatives considered: no check, with 32 GB only written as the floor; offering no model in its place.

## D247 · 2026-12-17 · M1's screens: 172 A, 173 A, 174 B, 175 A

From the [M1 mockups](../design/m1-recommended-model-20261217/README.md):

- **172 A:** on a card the recommended model does not fit whole, an amber note inside its card in Models: «En esta tarjeta no cabe
  entero: parte del modelo irá a la memoria del sistema y extraer será unas 4 veces más lento.»
- **173 A:** at the first start on such a card the recommended model stays chosen, with the same note and «¿Prefieres velocidad?»,
  whose «Descargar Qwen 3.5 4B en su lugar» switches the download to the 4B.
- **174 B:** under 32 GB of system memory, the recommended model's card says it needs 32 GB and how much this PC has, and the 4B is
  marked «Sugerido para este PC»; at the first start the 4B is the one downloaded, and the recommended model shows «No se descarga»
  with «Descargarlo igualmente».
- **175 A:** after an update with the 4B active, a dialog at start, once: «Ahora no» keeps the 4B; «Descargar y usar» downloads the
  recommended model while the 4B stays active, and makes the new one active when its download ends, so extraction never waits for
  26.6 GB. On a card it does not fit whole the dialog carries 172's note.

Alternatives considered: 172 B (a band in the active-model strip) and C (a chip and the loaded state); 173 B (two choices side by
side); 174 A (a warning above the list); 175 B (a band in Projects) and C (only in Models, with a dot in the menu).

## D248 · 2026-12-17 · M2 opens for large projects, on M1's candidate

A tester's project with about 70,000 clips loads its Library very slowly, and a folder of tens of thousands of audio files added as a
source (another project's clips folder, on the tester's PC and on mine) kept a project busy with no way to pause it. On a synthetic
copy ten times my Futurama copy, opening the project held the Engine 42.6 s to recognize the voices, and again after some decisions;
the Library's answer is 49.5 MB (EXPERIMENT_LOG, 2026-12-17). So M2 opens now, on M1's candidate (`a07c40a`) before M1 is accepted,
since the tester checking M1 is the one with the large project:

- **Speed:** recognition, the Library and the Desktop's table keep up with a project ten times larger, measured with D231's run.
- **Folders:** a very large folder, or one inside Clipper's library, is not added without a word; the work on the sources can be
  paused; a project can be deleted from Proyectos without a hidden key, and from inside while it works.
- **Screens first** (D52): 176–179, both catalogs.

M1's acceptance stays its own step; M2's candidate carries M1.

## D249 · 2026-12-17 · M2's screens and targets: 176 D, 177 A, 178 B, 179 A with B

From the [M2 mockups](../design/m2-large-projects-20261217/README.md) and the [audit](reports/M2-AUDIT-20261217.md) §4:

- **176 D:** a folder of more than 1,000 audio and video files is not added. «Añadir fuente» counts the folder and, above 1,000,
  says «Esta carpeta tiene demasiados archivos» with the limit, a subfolder or «Archivos» in parts as the way forward, and only
  «Cancelar» and «Elegir otra carpeta…». I chose not to allow it rather than any of A, B or C, so D was drawn after them.
- **177 A:** a folder inside Clipper's library (its root or any project's folder) is refused with what it holds, for example the
  clips of «Rick and Mory», with only «Cancelar» and «Elegir otra carpeta…».
- **178 B:** one «Pausar» in the project banner, on every tab, pauses the work on the sources and the extraction together;
  «Reanudar» undoes it.
- **179 A with B:** Proyectos gets a ⋯ button at the end of each row and the same menu on a right click, with a bin on the hovered
  row: «Abrir», «Renombrar», «Abrir carpeta en el Explorador», «Eliminar proyecto…».
- **Targets** on the 70,000-clip copy, Release, this PC, with D231's run: opening the project within 5 s; a decision within 1 s and
  the Desktop's reads after it within 2 s; a trivial call never waiting more than 1 s while the Library is read.

Alternatives considered: 176 A (confirm), B (added paused) and C (only the first 500); 177 B (warned, then allowed); 178 A (in
Fuentes) and C (per folder); limits of 2,000 and 5,000 files; tighter targets (2 s, 0.5 s, 1 s).

## D250 · 2026-12-18 · In Voces, «Personajes» comes before «Por confirmar»

Trying candidate `m2` on a project of 147 prepared files, dozens of single-voice questions (D85) filled «Por confirmar» and pushed my
characters out of sight. With many sources each file that is nearly one voice no character recognizes asks once, so the list grows with
the project. The left panel now shows «Personajes» first and «Por confirmar» («Muestras por asignar» and the questions) below it, in
both clients. This supersedes my s4.2 note in D91 («Por confirmar» above «Personajes»). Which entry is selected when the tab opens does
not change. No mockups: the screen keeps its two groups, swapped.

Alternatives considered: one row «Archivos de una sola voz» under «Muestras por asignar» that goes through the questions one by one; the
first 5 questions with the rest folded behind «Ver las N restantes».

## D251 · 2026-12-21 · One loudness for the clips (180 A), on by default

Going through my published clips, some samples sounded much louder than others. Composed lines even out their own pieces (D222), but
nothing evened out one clip against another: the [measurement](reports/M3-LOUDNESS-20261221.md) found 25 dB between the quietest and
the loudest tenth of the fixture clips, and 17 dB in a test copy of my Mandalorian Library. From the
[M3 mockups](../design/m3-clip-loudness-20261221/README.md) I chose 180 A:

- **Automatic, a setting.** «Igualar el volumen de los clips» («Even out the volume of clips», the words Overlay uses for its own
  switch) sits beside noise reduction in Ajustes → Procesado, and each project follows it or sets its own in «Ajustes del proyecto»,
  as D14 does for noise reduction.
- **Heard and exported.** The Library and the Compositor's preview play every clip levelled, and every export writes it so: audio
  folders, WAV 48 kHz too (no longer a copy of the master while levelled), and the `.cvo`.
- **The rule (sheet 181).** Each clip's integrated loudness, as BS.1770-4 measures it (Overlay's own measurement), is brought to
  −20 LUFS, at most 24 dB up, down without limit, and never past a sample peak of −1 dBFS. −20 LUFS is the highest target about nine
  clips in ten reach without a limiter.
- **A gain, not new masters.** The masters stay as they were cut (D20), so switching it off brings every clip back as it was.
- **Every clip, old and new.** Clips already published are levelled in the Library at once; the next export writes the audio folders
  and the `.cvo` again, keeping names and numbers (D118). A `.cvo` already imported into Overlay stays as it was until it is exported
  and imported again.
- **On by default**, in the projects I already have too.
- The Library's detail says by how much, «Volumen igualado · +21 dB», and context audio plays with the clip's own gain.

Alternatives considered: 180 B (a volume per clip in the editor as well) and 180 C (only when exporting); levelling only the clips
cut from now on; off by default, as Overlay's own switch; −16 LUFS, Overlay's target, which most clips reach only with a limiter, and
−23 LUFS.

## D252 · 2026-12-21 · M3 is done: one loudness for the clips

I listened to candidate `vol1`, and the evened-out volume sounds right. D251's rule stays as it is: −20 LUFS, at most 24 dB up, a sample
peak at most −1 dBFS, on by default. Not covered by this: a levelled `.cvo` played in Overlay beside its other sounds, and the Linux
candidate on the Kubuntu PC.

## D253 · 2026-12-21 · Duplicating a project by parts (185 A, 186 A)

Trying another template on the same episodes meant a new project: adding the sources, waiting for their audio copies and their
transcription, and confirming every voice again. From the [M5 mockups](../design/m5-duplicate-project-20261221/README.md) I chose:

- **185 A:** «Duplicar…» in the row's «⋯» menu, its right click and the open project's «⋯» opens a dialog with the copy's name and
  one mark per part, each saying what it carries and how much there is:
  - «Fuentes»: the files, folders and links with their audio copies, range, track, language and preparation, and the files left out; a
    watched folder is watched in both projects;
  - «Ajustes del proyecto»: the template and its switches, the cover (D254), noise reduction, «Igualar el volumen de los clips» and
    composition. Without them the copy's template is chosen in the same row and the rest follows Ajustes;
  - «Voces confirmadas»: the characters with their strictness, references and answers. They go only with their sources: without
    «Fuentes» they cannot be marked;
  - «Clips de la Biblioteca»: the clips with their review and the Compositor's lines. Off at first, and it needs the other three.
- **Never copied:** the exports and their numbering.
- **186 A:** the dialog shows the copy's progress with «Cancelar», and ends with what the copy has, «Cerrar» and «Abrir la copia».
- **Disk:** on one drive both projects share the audio copies' files, so a copy takes about the size of its database; on a drive that
  cannot share them they are copied whole, and the dialog says how much.

Alternatives considered: 185 B (by purpose) and C (inside «Crear proyecto»); the clips always left out, or marked at first; 186 B (the
copy as a row of Proyectos while it is made); 187 A and B (the voices without their sources, with or without a piece of audio for each
reference).

## D254 · 2026-12-21 · The Library's grid and project covers (182 B, 183 A, 184 A)

M4, two small changes to the interface, from the [M4 mockups](../design/m4-library-covers-20261221/README.md):

- **182 B, the Library's grid.** «Publicados por categoría» is a panel of its own under the clip editor, in Clipper's look and always in
  sight: Exportación's grid is the quickest way I have to see how many variants each category has. It counts what a `.cvo` would hold,
  published clips with a character and a category switched on in the project, and follows the character filter: one character's, or
  everyone's together. A click on a category filters the Library by it, exactly as its list does, and the list is where the filter is
  taken off.
- **The editor's actions higher up.** «Guardar cambios», «Aprobar y siguiente», «Saltar» and «Rechazar» sit just below Personaje and
  Categoría, near «Escuchar», «Dividir aquí» and «Unir con el siguiente», instead of at the bottom of the panel.
- **183 A, a cover for each project, as Overlay's Profiles have.** A pencil on the banner's cover and «Editar portada…» in both «⋯» menus
  open a panel that takes a PNG or JPEG image chosen, dropped or pasted, frames it by dragging and zooming, and shows how it will look.
  «Quitar portada» goes back to the initials.
- **184 A, the cover goes in the `.cvo`.** Every `.cvo` of a project with a cover carries it as the Profile's cover, the same for all its
  characters; Overlay can change it or take it off. This amends D46 for the cover: without one, the `.cvo` stays as it was.

Alternatives considered: 182 A (Exportación's own cells inside the editor's panel) and C (category chips with their counts); 183 B (the
file dialog and a cut by the center, without a panel) and C (a group in «Ajustes del proyecto»); 184 B (a switch in Exportación) and C
(no cover in the `.cvo`).

## D255 · 2026-12-21 · One assistant for all of Clipper, in a panel on the right (194 A, 196 B, 197 A)

The [M6–M8 study](reports/M6-M7-ASSISTANT-STUDY-20261221.md) had three uses of the local language model, each in its own place: templates in
Categorías, a help assistant, and its actions. The first screens of the template (188–193) made it plain that I do not want one more option in
Categorías: I want one assistant on every page, that acts on my workspace. From the
[assistant's mockups](../design/assistant-panel-20261221/README.md):

- **A panel on the right of every page,** in both clients, beside the page and not over it. Its left edge is dragged with the mouse to give it its
  width, which Clipper remembers. It keeps the conversation from one page to another, and says which project it is about.
- **194 A:** closed, it is a narrow tab on the right edge, always in sight. Ctrl + J opens and closes it too.
- **196 B:** a request with several actions becomes a plan, one card with a mark for each step. One press does the marked ones in order, and each
  shows its result and, where there is a way back, its «Deshacer».
- **197 A:** a template is one of the things I ask for, with a pasted list. Its draft is reviewed inside the panel, a row for each category that opens
  to show and change the rest, and changes can be asked for in words. Only «Crear plantilla» makes it a template.

**The order.** Earlier the same day it was templates, help, actions. With one panel it is, in the study's names:

1. the panel with its actions (M8) and the questions about the project (M7.2);
2. the template from a pasted list (M6.1);
3. the guide (M7.1);
4. wiki pages and searches for a template (M6.2).

What the study says of the model stays: one slot and one turn at a time, a question waits for the batch being classified, a template pauses the
extraction, and answers are bound by a schema or a grammar.

Alternatives considered: 188–193, a template of its own in Categorías; 194 B (a button in the title bar); 196 A (each action confirmed on its
own card); 197 B (the draft reviewed in the centre of the window); the template or the guide before the actions.

## D256 · 2026-12-21 · What the assistant may do, and its permission

**Everything I can do in Clipper,** with a permission menu in the box where I write (198), chosen apart from the internet's (D257):

| Mode | What happens |
| --- | --- |
| «Desactivado» | It only answers |
| «Preguntar cada vez», the default | Every action waits on its card until I press its button |
| «Revisión automática» | What «Deshacer» takes back goes by itself and shows it; the rest asks |

- **Three kinds of action (sheet 200):** what can be undone; what takes time or is decided by listening, such as extracting, exporting, approving
  clips or saying who speaks, which always asks; and what deletes, which always asks on a card of its own that says what is lost and whether
  it goes to the Recycle Bin, never as one more step of a plan.
- **The model proposes, Clipper checks.** The model gives an action and its values; the Engine checks them against the project, writes the card's
  words and checks again when I press.
- **My confirmation is still what makes a voice sample or an approval true,** as Product Design's second principle asks: the assistant only carries out
  the one I name and confirm.
- «Revisión automática» comes once the study's 60 requests (§4.4) show that the model picks the right action. They grow with the actions
  the study left out, deleting among them.

This widens the study's §4.1, which never offered deleting, reviewing clips, answering in Voces, or changing the models, the library folder and the
language.

Alternatives considered: the study's narrower list; that list with clips and voices, without deleting; a mode that allows everything without
asking.

## D257 · 2026-12-21 · The permission for the assistant's internet requests

Reading wiki pages and running searches for a template (M6.2) has the same three modes, in the same menu and chosen apart from the actions:

- **«Desactivado»:** only the text I paste; nothing can go out.
- **«Preguntar cada vez»,** the default once M6.2 exists: each request waits with its site and its exact words until I press its button.
- **«Revisión automática»:** the model writes the searches and picks the pages, Clipper's fixed rules check each request, and what falls outside them
  asks. It ends with that template's draft.

The rules, what goes out and where to are the study's §2.5, §2.6 and §2.8. Until M6.2 is built nothing changes: Clipper's network contacts are
the ones it has today, and the documents that list them change with M6.2.

Alternatives considered: only pasted text; asking for every request with no other mode; an automatic mode that stays on; a fourth mode that
allows everything.

## D258 · 2026-12-21 · M4 is done: the Library's grid and project covers

I tried candidate `m4` and it is right as it is. D254 stays: the grid of published clips by category under the Library's editor, the
decision just below Personaje and Categoría, a project's cover, and that cover in every `.cvo`. Not covered by this: a `.cvo` with its
cover imported in Overlay by hand, a photo from a phone or an image pasted from a browser in the Desktop, and the Linux candidate on the
Kubuntu PC.

## D259 · 2026-12-21 · The language model's extra memory: 1 GB, and a choice in Modelos (202 A)

llama-server keeps the prompts it has already read in system memory, up to 8,192 MiB by default, and Clipper left it at that. That
memory fills up in every extraction, mostly with checks, of which only the short start they all share is used again, and on a 32 GB PC it
competes with the part of Qwen4 that stays in system memory (D244).

- **1 GB for every model** (2 GB since D266). Against 8 GB it frees 6 to 7 GiB. With Qwen4's experts in system memory it saves about 40 s of the 888 s an
  extraction's classification takes without it, and 8 GB about 61 s; with the model whole on the card the difference is 2 % or less.
- **«Memoria extra» in Modelos,** the second line of the active model's strip: Nada, 1, 2, 4 or 8 GB, for whichever model is active. A
  loaded model keeps the memory it was loaded with until its next load, and the line says so; nothing running is stopped.
- Its text says what each side gives: more memory classifies a little faster, less leaves more RAM for other programs.
- The value changes a few answers (10 to 38 of 460 in the measurement) with no clear direction, so two measurements are only comparable
  with the same value.

Alternatives considered: no extra memory, or 8 GB as until now; a row in Ajustes (201 A, B and C); a row of its own under the models (202 B);
a list next to the graphics card (202 C).

## D260 · 2026-12-21 · M5 is done: duplicating a project

Candidate `m5` is right as it is. D253 stays: a copy by parts, with the clips apart and off at first, its progress in the dialog, and voices only
with their sources. Not covered by this: a library on a drive that cannot share files between projects, a full disk on Linux, and the Linux
candidate on the Kubuntu PC.

## D261 · 2026-12-21 · The assistant's clips, its memory and its context

What the assistant's first part (D255, D256) still left open, on its [sheets 203 and 204](../design/assistant-cards-20261221/README.md):

- **The clips to approve, reject or change are listed on the card** (203 A), each with ▶, its text, its length and its mark. The button says how many are left.
- **The single actions** and what they leave in the card's place are as drawn (204): done with «Deshacer», under way with «Parar», changed meanwhile, or
  deleting.
- **A model loaded only for a question leaves the memory ten minutes after the last one, or when the assistant's panel closes,** whichever comes first. A
  model that something else uses stays.
- **A conversation starts again with «+» or when Clipper closes.** It stays from page to page and from project to project, but the model is only
  told the last exchanges of the project in front, and nothing is kept on disk.
- **Which model may act comes from the measurement** ([report](reports/M8-MEASUREMENT-20261221.md)): Qwen4 IQ2_M has the three permissions, Qwen 3.5 4B
  only answers, and any other imported model always asks.

Alternatives considered: the card saying only how many and opening the Library filtered to them (203 B); the model kept until «Liberar memoria», or
released at each answer; a conversation that starts again when I change projects; one kept on disk until «+».

## D262 · 2026-12-21 · The assistant talks as in a chat, about Clipper

From trying candidate `m8` with the interface in English and writing to it in Spanish:

- **It answers in the language I write in,** Spanish or English, its cards too, whatever the interface's. Asked for one («¿me hablas en español?»), it keeps
  to it. A page keeps the name it has on the screen. Done after `m8`, in no candidate yet.
- **It should answer as the same model does in a chat program such as LM Studio, kept to Clipper's scope:** in its own words, as long as the answer needs,
  with the text appearing while it writes, and knowing how Clipper works. For anything else it says, naturally, that it is not its subject.
- **That comes with the guide (M7.1),** since what is missing is knowing how Clipper is used. No candidate until then: M8 is not done without it.
- **The panel closes with «×»,** not with an arrow.

What does not change: an action is always one of Clipper's, on its card, with its permission (D256), and a figure is only one that Clipper counted (D255).

Alternatives considered: a candidate with only the language corrected; the free conversation without the guide.

## D263 · 2026-12-21 · The assistant is tried whole, in one candidate

No candidate until every part of the assistant is built: I want to try it all at once. This goes further than D262, which waited only for the guide.

- **The order of what is left:** the guide and the conversation (M7.1), the template from a pasted list (M6.1), and wiki pages and searches (M6.2). The guide
  goes before the template, which changes D255's order: what I missed when trying `m8` is there.
- **Each part ends when it is built, its checks pass and its measurement is inside its bars,** and the next one starts without a candidate of its own. What
  only I can judge in each part is kept in one list, for the candidate at the end (ROADMAP, «The whole assistant»).
- **M8 stays open** until that candidate is right to me, and the other three parts are done with it.
- **One part at a time:** they change the same files of the panel, its requests and its texts.

`m8` stays as it was built, with the panel and the actions alone.

Alternatives considered: a candidate for each part; one with M7.1 and another at the end; the template before the guide.

## D264 · 2026-12-21 · The guide changes with Clipper, and a check watches its names

The assistant answers from the guide (M7.1), so a page left behind would teach something wrong. D207 updated the pages with each release; now:

- **Any change in what Clipper does or shows updates the guide's pages it touches, in Spanish and English, in the same change,** a small correction
  included. A part is not done while its pages say something else.
- **A check of the suite fails** when the guide names a button, a page or an option that is not in the catalogs, or links to a section that is not
  there. It does not know whether an explanation is still true: that is read with each change.
- **The whole guide was gone over on 2026-12-21** against the code, and what was out of date is corrected.
- **The screenshots and the public wiki** still follow each release (D207).

Alternatives considered: going over the guide only before each release; the check without the rule.

## D265 · 2026-12-21 · Where the guide is read, and how an answer says where it comes from (205 B, 206)

From the [mockups](../design/assistant-guide-20261221/README.md) of what the panel's sheets had not drawn, for M7.1:

- **205 B: a section of the guide unfolds in the conversation,** where its link is, and folds again. I do not leave what I am talking about; a long section makes the
  conversation longer.
- **206, as drawn:** the answer appears while it is written, with «Parar», which keeps what was already there; under it go the sections it used; and when Clipper leaves out a
  sentence that it could not check, it says so.
- **The sections the search finds show at once** while the model loads or waits for the extraction (sheet 199), and they are all there is with no model downloaded.

Alternatives considered: 205 A, in the panel, in the conversation's place, with a way back; 205 C, a window in the centre with the whole guide and its index, which covers
the page where I would follow the steps.

## D266 · 2026-12-21 · The language model's extra memory: 2 GB

The value of D259 was measured for the extraction, before there was a conversation. A question to the assistant makes three requests, and what llama-server keeps of
them takes 1.05 GB, so with 1 GB each one pushed out the next one and everything was read again ([measurement](reports/M7.1-MEASUREMENT-20261221.md) §6).

- **2 GB for every model.** An answer starts in 1.6 s instead of 2.5 s with the model whole on the card, and in about 13 s instead of 24 s with part of it in system memory.
- **It costs** up to 1.5 GB more of system memory while the model is loaded, which on a 32 GB PC competes with the part of Qwen4 that stays there.
- «Memoria extra» in Modelos keeps its five values, and whoever had chosen one keeps it.

Alternatives considered: staying at 1 GB, with 2 GB as a choice; 1.5 GB, which is enough too but is not one of the values.

## D267 · 2026-12-21 · The draft of a template, in its list and in the conversation (208 A, 209 A)

From the [mockups](../design/assistant-template-20261221/README.md) of what sheet 197 A had not drawn, for M6.1:

- **208 A: a category unfolds in the list,** with its name, kind, texts and what is worth a look, as a section of the guide does. The neighbours stay in sight; an open row makes the card longer.
- **209 A: the draft waits in the conversation,** as one more answer. It moves to the latest answer that shows it, and after closing Clipper an empty conversation begins with it.
- **207 and 210, as drawn:** the rows fill one by one with «Parar», the extraction waiting; a pasted text goes apart from what I write; what is left to write, what failed, created and discarded.
- **Two of its own rules, from the [measurement](reports/M6.1-MEASUREMENT-20261221.md):** Qwen 3.5 4B writes drafts, and the card says that the recommended model writes better, but it neither chooses among Clipper's suggestions nor changes a draft
  from what I write. And creating and discarding are always my own press, even when I say it in words.

Alternatives considered: 208 B, one category at a time in the list's place, with arrows; 209 B, a strip above the box with the draft always one press away.

## D268 · 2026-12-21 · The assistant works on my projects by itself, as the model does with tools (M7.3)

I want to ask it anything about my projects, as I would ask the same model in a chat program that gives it tools. «Look at all my sources and tell me which are repeated» showed that it cannot: Clipper hands it a fixed
summary, chosen from a list of topics, and it answers from that alone. Adding that question to the list, and then the next one, keeps it limited.

- **It looks things up by itself.** Clipper gives the model ways to read the project: its sources and files, what is said in them, the clips, the characters, the categories, the settings, the exports, the guide. The model decides
  what to look at, looks again if it needs to, and answers. No list of questions decides what may be asked.
- **Clipper counts and compares when the model asks for it.** A project's text does not fit in the model's context (about half a million tokens in my Futurama project, against 8,192 to 32,768), so it searches, reads by parts and
  asks for sums. A figure is still one that Clipper worked out (D255).
- **Reading needs no permission; changing does.** Whatever it finds, an action stays on its card, with the permission I chose (D256), and the internet has its own (D257).
- **Repeated sources are the first test, not a function apart.** I have sources with different names that are the same episode, and Clipper only recognizes the very same audio (D80). The model asks Clipper to compare what is
  said in the files and proposes excluding the ones left over, which can be undone.
- **Its place is after M6.1 and before M6.2,** with the rules of D263. M6.2's searches then become one more way to look things up.

It goes further than D262, which gave it a free conversation but not a free look, and changes the study's choice of a grammar over tool calls (§4.3), made when no request needed several steps.

Alternatives considered: a topic for repeated sources and others as they come up; putting the whole project in the context, which does not fit.

## D269 · 2026-12-21 · M7.3 waits, and M6.2 goes next

The [trial](reports/M7.3-TRIAL-20261221.md) of an assistant that looks at my projects by itself (D268) did not reach the bars written before it: with read-only queries, Qwen4 IQ2_M answered 35 of 60
open questions right where 51 were asked, and showed 14 figures that are not so where 2 were allowed. Thinking, Qwen 3.5 4B and a 27B model did not get there either.

- **M7.3 is left for later,** not dropped: D268 stays what I want. The assistant stays as M6.1 left it.
- **M6.2 goes next,** from M6.1's code, and then the whole assistant's candidate (D263).
- **A later attempt** makes sense once a model that fits Clipper's PCs chains steps well enough. It starts from the code set aside, and is measured through the Engine on the 64 questions kept unread for it.
- **Comparing what is said in my sources,** which finds every repeat, stays inside the plan of M7.3: it does not become a function of its own now.

Alternatives considered: making that comparison a function of its own in Fuentes now.

## D270 · 2026-12-21 · Clipper finds my repeated sources by itself, before M6.2 (M7.4)

Once M7.3 was left for later, I still had the problem that started it: sources with different names that are the same episode, which Clipper takes as new because it only
recognizes the very same audio (D80), so they are prepared and extracted again and give the same clips twice. The comparison of what is said in them works without the model
([trial](reports/M7.3-TRIAL-20261221.md) §5), so I want it now, as a function of Clipper's, before M6.2. **This replaces the last point of D269;** its other points stand: M7.3
waits for a model that chains steps well enough, and M6.2 comes after this part.

- **What it finds:** the files of a project that are the same episode under another name, or that hold part of another, by the runs of five words their transcriptions share.
- **The rule is Clipper's:** fixed thresholds, set from the trial's figures and checked on copies of my projects, say which pairs are the same, and which copy is proposed to keep.
  The model never decides it; it only tells Clipper's result.
- **Where it shows:** Fuentes marks those files and how much they repeat, and the assistant answers about them with Clipper's own list, and proposes on a card excluding the
  ones left over.
- **Excluding** is «Excluir del proyecto» (D235): it can be undone and keeps phrases and clips. Clipper never removes a source by itself, and through the assistant it goes on its
  card with the permission I chose (D256).
- **What it cannot compare is said:** files not transcribed yet, and another dubbing, whose words are other.
- **Its place:** M7.4, after M6.1 and before M6.2, with the rules of D263: no candidate of its own, and what only I can judge waits for «The whole assistant».

Alternatives considered: keeping the comparison inside M7.3's plan, as D269 said.

## D271 · 2026-12-22 · Repeated sources in Fuentes and in the assistant (214 A, 215 A)

From the [mockups](../design/m74-repeats-20261222/README.md) of M7.4 (D270):

- **214 A: each file says what it repeats, in its row.** Under its name, «Lo mismo que «…» · 91 %», «Está dentro de «…» · 96 %» or «Contiene «…»»; the copy Clipper would leave out
  has «Sobra», and the one that stays says so. The folder's row says how many are left over, and its filter gets «Repetidos», where the select-all and «Excluir del proyecto…» do the rest.
  Parts in common are not marked there.
- **215 A: the assistant's card lists the files,** each with its mark, what it repeats and how much, as the clips of 203 A, and says what could not be compared.
- **216, as drawn:** the done card with «Deshacer» says that the clips stay in the Library and in exports; an order goes by itself with «Revisión automática», a question always
  waits for my press; nothing repeated and files not transcribed are said.
- **Which copy stays:** the one with the most published clips, then the most clips, then the one that says the most, then the first in Fuentes. A file inside another is left
  over while the longer one stays.
- **A file of its own can be excluded too,** from its «⋯» in Fuentes, so Clipper's choice can always be carried out. This widens D235, which only excluded a folder's files;
  «Mantener y no avisar más» and «Quitar del proyecto…» stay a folder's.

Alternatives considered: 214 B, a strip above the table; 214 C, the pairs in a panel beside it; 215 B, the pairs as figures and a card without marks; 215 C, a step for each file;
keeping the copy that says the most without looking at my clips, or always the first in Fuentes; excluding only a folder's files.

## D272 · 2026-12-22 · Clipper goes to a wiki only for a template, with the permission I choose

This is the network decision that D257 left for M6.2, from the study's §2.8 draft and the wikis' own rules read before building it ([audit](reports/M6.2-AUDIT-20261222.md) §2).

- **What for.** To write a template with the local model, Clipper can read wiki pages and run searches in wikis. No other part of Clipper uses it.
- **The permission,** in the assistant's menu and chosen apart from the actions': «Desactivado» (nothing goes), «Preguntar cada vez» (the default) and «Revisión automática», which lasts for one
  template and ends with its draft, or without one; the next template asks again. Only a model measured for it may have «Revisión automática»; any other asks.
- **Clipper's fixed rules,** not the model's: only wikis of Clipper's list; a wiki that says no (402, 403, 429) is not asked again for that template, and never another way; at most
  8 requests for a template (3 searches and 5 pages); searches of 80 characters at most. What falls outside them asks, in every mode.
- **What goes out:** the search's words or the page's title, and Clipper's name with its public page (`CrossVoiceClipper/<version> (https://github.com/CrossVoice/CrossVoiceClipper)`).
  (D297: since then from what I wrote in the whole conversation and what its earlier searches found.) The model writes the searches from my message alone and picks pages by their numbers: it never sees a project, and a page it reads never reaches the words that go next. Never audio,
  transcripts, clips, voice profiles, the names of my projects or characters, or anything about the PC.
- **How:** from the Host, `GET` and https only, no cookies or credentials, 10 s and 2 MB, gzip, one request at a time; a redirect only inside the same site; never an address on the PC
  or its local network, checked when it connects. The diagnostics record the site and the outcome, never the words.
- **Where:** Wikipedia in English and Spanish and the wikis of wiki.gg, whose rules for programs let Clipper read them through their API; their `robots.txt` is for crawlers, and
  Clipper only sends the few requests I asked for or allowed. Fandom, and the wikis whose rules refuse a program, are not on the list: their text is pasted.
- **What comes back** is text for the local model: the page's sections, the marked ones going to the draft as a pasted text does, which keeps the pages' addresses, the wiki and its
  licence. The game's lines are never copied into the examples.

Clipper's network contacts are now the downloads of its models and tools, the links I add as sources, the anonymous check for a new release, and these requests. D197 stands: Clipper
sends no reports.

Alternatives considered: only pasted text; asking for every request with no other mode; an automatic mode that stays on for every template; a fourth mode that allows everything.

## D273 · 2026-12-22 · M6.2's screens: one question for a template, and any wiki of wiki.gg

From the [mockups](../design/m62-wikis-20261222/README.md) of M6.2:

- **«Preguntar cada vez» asks once for the template,** not for each request: «¿Busco en Apex Legends Wiki para esta plantilla?» with «Buscar» and «No buscar», and a line with
  what would go out. After the press its requests go as in «Revisión automática», with the same rules, and what falls outside them asks again. What I care about is the answer, not
  each request. This changes D257's «Preguntar cada vez», where each request waited on its own card.
- **219 A:** one card lists the requests as they go, each with its kind, words or page, site and result, how many of the 8 have gone, and «Parar».
- **218 A:** in that same card, a search's results unfold with «Leer», and each page read shows its sections, the ones with lines marked; they go to the draft.
- **220, as drawn:** a wiki that does not let a program read it says so, with «Abrir en el navegador» and «Pegar el texto»; with the internet off nothing goes and the answer
  offers «Pegar el texto»; the draft keeps its pages with their wiki and licence.
- **The list of wikis** is Wikipedia in English and Spanish and seven wikis of wiki.gg checked one by one, for searching, plus the address of any other wiki of wiki.gg that I
  give it, since wiki.gg's Automation policy holds for all its wikis; its licence is the one the wiki states when its page is read.

Alternatives considered: 217 A, a card for each request with its words to change; 217 B, the request written out letter by letter; 218 B, a card for each step; 219 B, the
requests as the steps of a plan; a closed list of wikis; Wikipedia alone.

## D274 · 2026-12-22 · The model searches and reads the wikis by itself, with tools (221 A)

After M6.2's two measurements ([first run](reports/M6.2-MEASUREMENT-20261222.md), [set B](reports/M6.2-TOOLS-20261222.md)): with Clipper's fixed way no template of set B was
right, and the same model, searching and reading by itself with tools, made 8 of 9 right with nothing made up. M6.2's web part is rebuilt that way:

- **The model searches and reads by itself:** two tools, a search and a page read, with thinking; it reads each page whole, in parts, and writes the draft from the situations it
  read. There are no sections to mark and no «Leer». The question for the template (D273), «Parar», «Pegar el texto» and the draft with its pages stay.
- **30 requests at most for a template;** the parts of a page already read are not requests. Beyond them, the model answers with what it read. A request outside Clipper's rules is
  not sent and the model is told so, without asking me.
- **The wikis it may search:** Clipper's list and any wiki of wiki.gg, whose Automation policy holds for all its wikis. Fandom and the wikis whose rules refuse a program stay out.
- **221 A:** the card lists each search and page as it goes, how many of the 30 are used, and «Parar»; when it ends, the draft with its pages and the list under it.
- **A template of a game's or a character's lines with no list in the message** goes to the wikis when the internet's permission lets it, and offers «Pegar el texto» when it is
  off, in place of categories the model makes up from the message alone.

This changes D272's limits (8 requests, 3 searches, 5 pages, a request outside them asked) and D273's 218 A and 219 A. Only the words the model writes and the pages' names go
out, never anything of a project, as D272 says.

Alternatives considered: the five corrections of the first run to Clipper's fixed way; 221 B, one line of what it does with the requests folded; 20 or 12 requests; Clipper's list
alone; the model's own categories when the internet is off.

## D275 · 2026-12-22 · M7.3's later attempt starts from every table, after M6.2

The [third trial](reports/M7.3-TABLES-20261222.md) of the assistant that looks at my projects by itself (D268) did not reach the bars either. With every table, M7.4's
comparison, a file by parts and 30 looks, Qwen4 IQ2_M with thinking answered 49 of 64 new questions right (58 leniently), and said 6 figures and 7 other things that are
not so, where 2 of each were allowed. But it found what it was asked in most questions, in a few seconds, and no request read more than 19,727 tokens: the second trial's
misses came mostly from its limits, the views and the 12 looks, and not from the model or the context.

- **M7.3 starts again from every table,** as the trial's `tables` way: every table of the open project and of the app, explained once in the instructions; another
  project's when it is named; M7.4's comparison; a file by parts; 30 looks; 32,768 tokens. This changes where D269's later attempt starts.
- **Before anything is built,** what it says that is not so comes down to the bars. Clipper's check of each sentence (Technical Architecture §37.4) might take out some of
  it, though a right number in the wrong place passes that check. That is measured outside the program on new questions first, then through the Engine on new questions too.
- **After M6.2,** whose model searches and reads the wikis by itself with tools (D274): the next attempt uses that same loop of tool calls.
- **It does not hold up the whole assistant's candidate** (D263), which follows M6.2.
- D269's other points stay: M7.3 is not built now.

Alternatives considered: leaving D269 as it is; building now, with the floor PC's limits.

## D276 · 2026-12-22 · M7.3 is built, with the total's bar lowered after seeing set D

D275's first part, outside the program on 64 new questions ([report](reports/M7.3-CHECK-20261222.md)), did not reach its bars. With rules for what an answer may say
and a second request in which the model checks its answer against what it looked at, and can only take words out, Qwen4 IQ2_M with thinking answered 53 of 64 right
(55 leniently), with 1 figure and 2 other things that are not so. I build it anyway.

- **The bars on what is not so stay:** at most 2 figures and at most 2 other things that are not so.
- **The total's bar drops to 50 of 64, strict,** for the run through the Engine. I lowered it after seeing set D's result, not before it.
- **Why:** a half answer, or one that says it cannot tell, does not mislead; missing by two is within one run's chance; and with the bar where it was, the
  assistant would go on saying that it does not know.
- **The groups, the language and ending by itself** are reported, but they are not bars it has to pass.
- **Through the Engine,** with M6.2's loop of tool calls (D274) and the model's own check of its answer, which can only take words out, measured on 64 new
  questions (set E), written and checked as set D's. Set B, the 64 D269 kept for this run, is no longer unread: M7.3's second trial ran it four times and it
  was graded, and 15 of its questions were the ones the chat program answered. The bars of that run are written in `research/m73-lookups` before it.
- **Running round in circles** with nearly the same looks, and half answers, may be worked on, only on the set for writing the instructions.
- **If the panel changes,** for example to show that it is looking while I wait, its mockups come first and I choose. I chose 222 A, the list of looks: each
  look a row as it goes, with what it found and «Parar», a last row while it checks its answer, and the list under the answer.
- **The whole assistant's candidate (D263) waits for it,** so that all of it is tried together. This changes D275's last point.

Alternatives considered: not building it until D275's bars are reached; lowering the bars on what is not so as well.

## D277 · 2026-12-22 · M7.3 goes into the candidate as a trial, without Clipper's check of each sentence

Through the Engine, M7.3 did not reach D276's bars. On set E it answered 43 of 64 right (48 leniently), with 7 figures and 1 other thing that are not so; without
Clipper's check of each sentence, 47 (51), with 6 and 1. Set E outside the program, with set D's harness, gave 48 (53) without that check and 45 (50) with it, with
4 figures either way; set D outside gave 53 (55) and 50 (52), with 1 and 0 ([report](reports/M7.3-ENGINE-20261222.md), section 9). Set E is harder than set D, and
22 of its 64 questions came out differently between the two runs, so one run says little question by question.

- **It goes into the next candidate as a trial,** with the panel of 222 A and the panel's note that it can be wrong, although D276's bars were not met. I judge it
  by hand there, with my own questions.
- **If it does not convince me, it comes out before any public release.**
- **Clipper's check of each sentence (`AssistantCheck`, Technical Architecture §37.4) does not run on its answers.** In both runs of set E it took out right answers
  (4 through the Engine, 3 outside) and no figure that is not so. For these answers only, this changes the rule of D255, as D262 and D268 restate it, that a figure
  is only one that Clipper counted: its figures come from the queries Clipper runs for it, but the model may add them up or read them wrong. M7.1's answers keep
  the check.
- **The model's own check stays:** the second request in which it checks its answer against what it looked at, and can only take words out.
- **A change still goes to the first request's cards (M8),** as until now. On set E those cards missed all four, and that is part of what I judge.

Alternatives considered: parking M7.3 as D269 did; keeping Clipper's check on its answers; another run of set E before deciding.

## D278 · 2026-12-22 · Voces brings first what my answers do not know yet

Confirming voices in «The simpsons», «Muestras por asignar» kept offering the characters I had settled and the voices I had said «No» to,
and Zoiberg's suggestions in «Futurama» kept proposing Nixon's head. Replaying my answers on copies of both projects
([measurement](reports/VOICES-SUGGESTIONS-20261222.md)), recognition's own doubt about a character named my next answer only 31–64 % of the
time, while my nearest answers named it about 91 % of the time. So:

- **What my answers know of a phrase:** the nearest answer (a reference, «con ruido» or any «No») when at least 0.5 alike; otherwise, the
  nearest at 0.35 or more, 4 of the 5 nearest that agree. A character still learning (fewer than 3 references) counts as not known.
- **«Muestras por asignar»:** each file's first 24 varied samples, in the files' turns, come first when my answers do not know their voice,
  then those they name a recognized character or a «No»; then the rest of the phrases, as before. Never two of one voice in a row while
  another can come between. «Otras 10» goes on where the first read stopped.
- **The cards are samples still to answer:** answered samples are listed with them but no longer count among the 24 (or each «Otras 10»).
- **A character's suggestions** leave out a doubtful phrase my nearest answers name a «No» that counts against it (D237) or another
  character.

On the replays, the next 10 cards went from 3.4 to 6.9 of 10 not known yet in «The simpsons» and from 0.2 to 8.6 in «Futurama»; the
voices already turned down from 2.4 to 0.3 and from 9.8 to 0.8; Zoiberg's suggestions that are him from 48 % to 65 %. The characters already
confirmed among the next cards fell from 3.6 to 2.3, not by the half I wanted. A read costs 18 ms more.

Alternatives considered: the confirmed characters' doubtful phrases at the end (they held other characters: 15 of 52 voices new to me);
the nearest answer at 0.5 alone; 4 of 5 agreeing at 0.30.

## D279 · 2026-12-22 · A voice I keep saying «No» to, offered once as a possible new character (225 A2, 226)

One actor plays several characters, so a character I am still missing can sound like one I have, and D278 puts its samples last. The «No»
I give it sit together: grouped, they are Lisa and the news reader in «The simpsons», Nixon's head and the Professor in «Futurama». So:

- **Offered:** 3 «No» or more («No es de la lista», or «No» on a character's suggestions), in 2 files or more, whose fingerprints are 0.5 alike
  on average, appear under «Por confirmar» as «Una voz que sigues rechazando»; when every «No» was on one character's suggestions, its page
  says «Has dicho N veces que no era X».
- **225 A2:** its page shows its «No» phrases with the moment's video, as the deck does (D224); ▶ takes the video to a phrase. Then the name:
  «Crear personaje con estas N frases» makes its «No» the new character's references (a name that is already a character's adds them to
  that character), or «No me interesa».
- **226:** after naming, «X creado con sus N frases como referencias · Deshacer» gives the «No» back and removes a character the naming
  created; «No me interesa» is kept with the project (and with its voices when the project is duplicated) and the voice is offered again
  only when three more «No» of it come.

Alternatives considered: 225 A without the video; a card in the deck (225 B); a strip above the samples (225 C); no «Deshacer».

## D280 · 2026-12-22 · «Escuchar» starts where I clicked, and the next time at the trim's start

Reviewing clips, I clicked on the waveform and «Escuchar» played the clip from its start: with the clip as it is, it played the master whole, and the playhead
counted only with a draft or with context. And after a play the playhead went back to where that play had started, so a click held for every play after it.
Now, in both clients (Technical Architecture §13):

- **A click on the waveform** is where the next «Escuchar» starts, with the clip as it is too (its master from there).
- **When it ends or I stop it,** the playhead goes back to the trim's start, and the next «Escuchar» starts there unless I click again.
- **The playhead's other rules stay:** it goes with a trimmed edge; one put outside on purpose, to hear the context, stays when an edge moves, until it is played;
  an end moved while the clip sounds is where it stops.
- **«Dividir aquí» cuts at the playhead,** so a cut after listening needs a click again where it goes.
- **A click on an edge is a click:** any press within 9 px of a trim edge or a cut mark took it, even with no movement, so the playhead could hardly be put
  at the trim's start. Now a press there moves the edge or the mark only once the pointer has moved 4 px (Windows' own drag distance), in both clients; let
  go before that, the playhead goes onto that edge or mark and nothing is trimmed. A click on the start edge is how I put it at the trim's start.

Alternatives considered: the playhead staying where the sound stopped, as in an audio editor; going back to where the play started, as before, which kept a
click for «Dividir aquí»; a click that starts the sound at once; a click by an edge putting the playhead where the pointer was rather than on the edge; a
smaller grab zone around the edges.

## D281 · 2026-12-22 · A cleaned clip is heard cleaned with its context, and its cleaning is ready before I save

With «Con contexto», or with a trimmed draft, a cleaned clip sounded with its background noise: the editor played the audio copy as it is, while its save cleans
it. And saving a trim of a cleaned clip took seconds. Measured on a copy of one of my projects ([log](EXPERIMENT_LOG.md), 2026-12-22): the save itself takes
about 0.3 s; the seconds were the inference process starting with PyTorch and the cleaning model, 2.5 s, and 11 s when PyTorch's files were not yet in the
PC's memory. In both clients (Technical Architecture §13):

- **Heard as it will be saved:** a cleaned clip's draft and its context go through the save's own cleaning, from the playhead to where the sound stops, asked
  for in one piece (up to two minutes, so no seam between two cleanings is heard). Heard from the trim's start, the clip is the master its save writes, sample
  for sample; from another point, nearly the same. A
  clip that was not cleaned is heard from the copy as it is, as it is saved. The waveform still shows the copy as it is.
- **The cleaning ready before the save:** when the editor shows a cleaned clip, Clipper loads the cleaning model and runs it once, unless an extraction or a
  preparation is using the inference process. Each clip shown puts off the process's release while I review, so the model keeps about 0.25 GB of the card
  meanwhile. A save then takes about 0.3 s; only one within the first seconds after the first cleaned clip is shown, while the process starts, waits for
  the rest of that start.
- **The screen is not freed during the save:** at about 0.3 s it was not needed.

Alternatives considered: cleaning only the clip and leaving its context as it is; cleaning in the player's 4 and 15 s pieces, with a seam at each; going on to
the next clip while the save finishes behind; keeping the cleaning model loaded the whole time Clipper is open.

## D282 · 2026-12-22 · The Library is ordered by a click on a column's header (227 A)

I want to order the Library by a column, as any list of files, by clicking its header. From the [mockups](../design/library-order-20261222/README.md):

- **227 A: an arrow, three clicks.** Clip, Personaje, Categoría and Estado can be clicked: the first click orders from A to Z (Estado: the doubtful clips first), the second
  from Z to A (Estado: the published ones first), the third goes back to «Más recientes primero», the order without a click (the newest extraction first, each file's clips in
  the order they are said, the composed lines last). The column that orders has its title in white with ↑ or ↓; a header under the pointer shows ↕, and its tooltip says what the
  next click gives.
- **228, as drawn:** what has no value goes last in both directions (no character, no category or one retired from the template), and sounds without words go after the clips with
  words, by their name; clips with the same value keep the order they had without a click; the order applies to what the filters and the search show and stays when they change;
  in an order that a decision changes, «Aprobar y siguiente» goes to the clip that was below the approved one when I pressed.
- **Clip** is ordered by its words without case, accents or what opens them («¡», «¿», quotes); **Estado** puts the doubtful clips together by the reason the table shows, in the
  order of «Todos los motivos».
- **Each project keeps its order,** in the project, so the Desktop and the browser show the same and it stays after Clipper closes. A tab or client that already shows the Library
  takes a new order with its next whole read of it.
- **Where:** each client orders the clips it already holds, after its filters. The Library is read whole (§32), so the Engine reads nothing new for it and only keeps the column
  and its direction.

Alternatives considered: 227 B, two clicks and a line that says the order, with «×»; 227 C, a short menu under each header with orders of its own («Como en la plantilla», «Como
en Voces», «Por fuente y tiempo»); the order lasting only while the project is open, as the filters; one order for every project, kept by each client; ordering in the Engine's read.

## D283 · 2026-12-23 · A template's search may go beyond Clipper's wikis, level by level, with my permission

Trying the candidate, Mordhau's voice lines were out of reach (they are on its Fandom wiki) and «qué juegos tienen líneas de voz que podamos utilizar?» used its 30 requests and could
only end with a template or with nothing. I want the search to have freedom, in an order of preference, and to go further only when I allow it. From the
[audit](reports/M6.2-WEB-AUDIT-20261223.md):

- **The order:** first any wiki, wherever it is, through its API, with Wikidata saying which are a game's wikis; then other pages, as text: Steam's guides for the game, searched by
  their words, and pages that the wikis or my message name. When neither has them, «Buscar en el navegador» opens my own browser with the search written: I choose a page and
  paste its text.
- **No charge and no key:** every source is open to a program without an account, a card or a key of mine. No general search engine is used: none offers a key every copy of
  Clipper could share, and my browser does that search, by me.
- **Going further asks:** when a level finds nothing, Clipper asks me before the next, in every mode; within a level it goes as D273 and D274 say.
- **A site's own rules still decide:** one whose rules refuse a program is never read, through its API, a search's result or any other way, and the answer says so and offers its
  address, «Abrir en el navegador» and «Pegar el texto». Fandom's terms refuse any program without its written permission, so Fandom stays out; so do Reddit and 101soundboards.
- **What goes out does not change:** search words the model writes from my message and the pages read, page names and addresses; never
  anything of a project. A page's text only feeds the draft I review; nothing in it can make Clipper act.
- **The request limit is mine:** 30 by default, 30 at least, or «Sin límite», in Modelos with the language model's other options. When it is reached, Clipper asks whether to go on. With no limit, it never repeats a search
  and stops a run of nearly the same ones, as M7.3 learned.
- **A question is answered:** a question about what the wikis have gets an answer from what was read, with its pages, and the offer of a template, not only a template or nothing.
- **Now, before the rest:** the instructions' example of a wiki.gg host is «<game>.wiki.gg», not a real wiki the model copies; and when the lines are on a site Clipper does not
  read, the answer says where, with «Abrir en el navegador», which opens a wiki's page as that wiki's search for its title.

- **The screens** ([mockups](../design/m62-web-20261223/README.md)): 233 A, the question to go further, and the one at the limit, in the list of requests; 234 B, the limit
  as a scale under the language model's extra memory in Modelos, since it is the model's option; 235 A, a mark on each row (Wiki, Steam, Web); 236 B, a question's answer in a
  short paragraph with its pages. The audit's §9 as recommended: Miraheze read as wiki.gg, an unknown wiki by its `robots.txt`, one question to go beyond the wikis, the
  limit asked in every mode.

This replaces D272's and D273's limits on where Clipper may read: Clipper's list and wiki.gg are now the first level, not the whole.

After the first run ([measurement](reports/M6.2-D283-MEASUREMENT-20261223.md)), the same day: a question about which games or characters have voice lines needs the web, so the
first request's reason `internet` says so, the first change to M8's first request since M7.4 left it as measured; M8's 200 requests were measured again with it. And when Wikidata
names no wiki of wiki.gg for a game, `wikis()` says that many moved there under another name.

Alternatives considered: staying with Clipper's list and wiki.gg; reading Fandom through its API, which answers a program, against its terms; a web search engine with a key of
my own (Brave Search API, with a card) or a free one that trains on what it gets (Tavily); Marginalia's shared key, which is often at its limit; 233 B, an answer with its
buttons under the list; 233 C, how far asked once at the start; 234 A, a number with «Sin límite»; the limit in Ajustes; 235 B, by levels; 235 C, by site; 236 A, a list with
a button for each template;
going further by itself in «Revisión automática».

## D284 · 2026-12-23 · Clipper fits a vertical or narrow window, as Overlay does

On my vertical monitor (2560 × 1080 turned, a maximized window of 1080 × 2512) Clipper hangs off the screen and every page is cut, while
CrossVoice Overlay fits it. From the [audit](reports/VERTICAL-WINDOW-AUDIT-20261223.md), which lists every screen, panel and dialog of both
clients (§3), and its choices 5 to 9:

- **The window's minimum is 720 × 600,** as Overlay's 725 × 640, in both clients. Below it the web page scrolls sideways instead of hiding
  its right side.
- **The Desktop remembers its window:** its size, position, monitor and whether it is maximized, adapted to the monitors present; the first
  start opens maximized when 1600 × 900 does not fit. As Overlay's window placement.
- **Overlay's steps:** from 1400 as today; from 1150 to 1400 the sidebar at 156 with smaller margins; under 1150 a 64-pixel bar of icons with
  each name in its tooltip, margins of 24 and 16, the project's buttons under its name when they do not fit beside it, and the footer with
  its status only under 1000.
- **The project's tabs** come closer together, and the ones that do not fit go into «Más».
- **The same rules everywhere,** decided only by the window's size and shape: what sits side by side goes one above the other when it does
  not fit; tables put their secondary columns in a second line; a panel is as tall as its content and what has a fixed shape keeps it; a
  dialog is never wider than its window (web) or its monitor (Desktop) less a margin, and its body scrolls; the Library's «Cobertura» table
  is the one thing that scrolls sideways, inside its panel. Nothing is cut: the page scrolls down. The assistant stays beside a page while
  the page keeps its own minimum, and goes over it otherwise.
- **Three slices,** each in both clients: V1 the window and the shell; V2 the three screens I showed, the Library, Voces and Exportación,
  with the way panels are arranged; V3 everything else, the first start and every dialog. V1 with V2 first, then V3. They go into the
  whole assistant's candidate (D263), as 227 A did.
- **A check renders every page** at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600, in Spanish and English, and fails on anything cut:
  `tools/ui-render --narrow` for the Desktop, a Playwright pass for the web.

Alternatives considered: a minimum of 900 × 640; keeping 1180 × 720 and fixing only what is cut at that width; steps of Clipper's own; the
Desktop opening at 1600 × 900 every time; the tabs scrolling sideways with arrows, or in two rows; all three slices at once.

## D285 · 2026-12-23 · The Library, the navigation, Voces and Exportación in a tall window (240 A, 241 A, 244 B, 245 B)

From the [mockups](../design/vertical-window-20261223/README.md) (choices 1 to 4 of the audit):

- **240 A, with 240 B in a narrow window wider than tall.** In a window taller than wide, the Library's table goes on top at the whole
  width with its four columns and its filters in two rows; the editor below, its waveform as wide as the page; «Publicados por categoría»
  below the editor. The line between the table and the editor is dragged up and down and kept. In a window too narrow for the editor
  beside the table but wider than tall, the table and the clip are shown one at a time: a click opens the clip in the whole page, with
  «Volver a la lista», where it is in the list and «Anterior» / «Siguiente»; «Aprobar y siguiente» opens the next clip. As Overlay keeps its
  portrait arrangement and its compact deck apart.
- **241 A.** Under 1150 the sidebar is Overlay's bar of icons; the assistant's tab stays on the right and, open, goes over the page from
  the right at its whole height when the page would keep less than its minimum.
- **244 B: the panels arrange themselves, and I can choose.** In a window taller than wide, two panels that sit side by side go one above
  the other by themselves, in Voces the voices on top and the samples below. Every page with two panels also has «Colocación»: by the
  window, side by side, one above the other, and which goes first; Clipper keeps the choice for that page. It holds for the Library, Voces,
  Fuentes with a file open, Extracción before starting, the Compositor, Exportación, Resumen and Categorías.
- **245 B.** Exportación in one column, in the order things are chosen: the profile, the character and the destination, what will be
  generated, then «Exportar» and «Abrir la carpeta», and the Overlay page's preview below them with its cells at their own height.
- **242, 243, 246 and 247 as drawn:** the window's steps, the global pages and the first start, the other project tabs, the dialogs and the
  assistant's parts.
- **A low window.** Where the page under the project's tabs would be lower than the least it is used at (380; the Library in a narrow page
  480; Voces one above the other 600), the project's page scrolls as a whole and its header goes up out of sight, instead of squeezing the
  page until its list shows no row (found while building V2).
- **Found while building V3.** A file opened in Fuentes sits beside the table at 600 (the web's width) instead of over the table's right
  side, so «Colocación» can put it beside or below; Proyectos as rows keeps each project's state on the right and says its voices, clips
  and clips to review in words under its name and sources; Categorías' «Colocación» sits beside «Nueva plantilla»; a dialog is never wider
  or taller than its window's monitor less 48 (the web's than the window less 32).

Alternatives considered: 240 B alone; 240 C, side by side with the list in two lines; 241 B, the assistant below the page; 241 C, a bar on
top with a menu; 244 A, the arrangement by the window only; 244 C, dragging a panel by its handle; 245 A, the buttons at the end; 245 C, two
columns, nothing stretched.

## D286 · 2026-12-22 · Clipper in Overlay's 30 languages, in five slices

I want Clipper in the languages CrossVoice Overlay ships, the assistant's answers included. From the [audit](reports/LANGUAGES-AUDIT-20261222.md)
(§10, choices 1, 9 and 12):

- **All of Overlay's 30**, so 28 new ones: French, German, Italian, Portuguese of Brazil and of Portugal, Dutch, Polish, Czech, Slovak,
  Hungarian, Romanian, Swedish, Danish, Norwegian Bokmål, Finnish, Greek, Ukrainian, Japanese, Korean, simplified and traditional Chinese,
  Hindi, Thai, Vietnamese, Indonesian, Turkish, Arabic and Russian. The same list as Overlay's `languages.json`, with its codes, native
  names and flags. This goes further than D10, which kept the first version in Spanish and English.
- **Five slices** (audit §9): I1 the foundation with one pilot language; I2 the other left-to-right languages; I3 right to left, for
  Arabic; I4 the assistant and the clips' translations in the other languages; I5, only if I want it later, the guide in a first group.
- **Arabic waits for its own slice,** with its mockups, and is not offered before it.
- **The order:** I1 starts now, while I try the whole assistant's candidate, since it does not touch the assistant; I4 comes after that
  candidate is right to me (D263), since it changes the same files and M8's first request.

Alternatives considered: a first group of languages; Arabic left out; every slice after the assistant's candidate.

## D287 · 2026-12-22 · How the other 28 languages are translated, checked and disclosed

From the audit (§5, choices 2, 3 and 10):

- **Translated during development by a large language model, outside Clipper,** from the English, the Spanish and a context per key, with
  Overlay's record per entry (source and translation hashes) and its statuses: each entry checked for meaning when it is written
  (`ai-reviewed`), a separate read of warnings, deletions, limits, permissions and privacy texts (`context-reviewed`), `native-reviewed`
  only with a name and a date. Overlay's translations of the words both products share are the term sheet. Nothing of it runs on my
  graphics card. Spanish and English stay hand-written.
- **The checks are automatic, in the suite:** the same keys, placeholders, plural forms, protected names and units in every catalog, no
  undisclosed English, no letter outside the language's script, and every screen drawn in every language for cut text.
- **New texts reach the other 28 before each release.** A slice adds its texts in Spanish and English, as today; the other catalogs show
  English for them and the catalog check lists them as stale until the release's batch. A release does not ship a language as complete
  with anything missing.
- **In the program,** a missing key in one of the 28 shows the English and is counted in Diagnostics; under the language selector, one line
  in that language says that its translation was made by a language model and has not been read by a native speaker.
- **Fonts:** Windows' and the system's own fonts for the scripts Noto Sans lacks, with each window's language set; the Kubuntu PC is checked
  in I1. Bundling a font is a download, decided apart if that check finds a gap.

Alternatives considered: Clipper's own local model as the translator; native speakers; every slice translating its texts into the 28.

## D288 · 2026-12-22 · The guide and the assistant in other languages

From the audit (§6, §7, choices 4 to 8 and 11), for I4:

- **The guide stays in Spanish and English,** and the assistant answers from it in any language, naming buttons and pages as the screen
  does, through the catalogs. D264 keeps holding for the two languages.
- **Clipper tells a message's language by its own tables:** the script first, then each language's letters and everyday words, the
  interface's language for what a line cannot tell (Brazil or Portugal, Danish or Norwegian, Czech or Slovak).
- **Changing the language by asking takes all 30.** That value is in the grammar every first request shares, so M8 is measured again with
  both models, Spanish and English included, as the other languages need anyway. The instructions and answer lines of Spanish and English
  keep their bytes.
- **The sentence check in the other languages** keeps its figure rule, its script rule made per language, and the model's own check that
  can only take words out, as M7.3's; it is measured, not written as claim patterns per language.
- **A language whose measurement does not meet its bars** is answered in English with a line that says so, until it does; this is decided
  per language and per model.
- **The clips are translated into any interface language,** with each language named in the prompt and Whisper's codes compared by their
  base language; a sample per language measures it.

Alternatives considered: the guide translated whole, or in a first group now; a downloaded language-identification model; the model deciding
the language; changing the language by asking only in Spanish and English; claim patterns per language; answering anyway marked unmeasured;
clips translated only into Spanish and English.

**2026-12-23:** I chose to write I4's code ahead, on I1's tree, without measuring it (Technical Architecture §45). Before its measurements, the
assistant answers in Spanish, in English, in the language chosen for Clipper and in any of the 30 I ask for in the chat, which the conversation keeps;
this replaces, until then, answering an unmeasured language in English. A message written in another language without asking for it gets an English
answer and a line that says how to have its own. One of the 30 without a catalog of Clipper's is answered in, with its buttons and cards in Clipper's
language. The action that changes the language takes the languages Clipper ships, so it reaches the 30 as their catalogs come; the register in each
answer line is the glossary's, and a language gets its own with its catalog.

## D289 · 2026-12-22 · Export names in other scripts, and a clip's translation after a language change

From the audit (§3.4, choices 13 and 14), for I2:

- **Export file names keep the letters of the name's own script** when it is not Latin, so a character named in Japanese or Russian is not
  exported as «Character»; Latin names are written as D119 says. This amends D119 for those scripts.
- **One translation per clip,** translated again after a language change, as today: a real user rarely changes language, and the project's
  schema does not change.

Alternatives considered: a transliteration; the clip's number alone; one translation kept per language.

## D290 · 2026-12-23 · I1's screens: Overlay's list with a search (229 A, 230 A)

From the [mockups](../design/i1-languages-20261222/README.md):

- **229 A: Overlay's list with a search,** in Ajustes: the field shows the flag and the language's own name; it opens a list of the 30 in
  Overlay's order with a search box on top that takes the keys at once; each row has its flag, its own name and, in grey, its name in the
  interface's language; typing filters by the name in its language, in the interface's, in English and by its code.
- **230 A: the same list in the first start's step 1,** set to Windows' or the browser's language.
- **231, as drawn:** the line under the selector for a language a model translated, in that language; where the first start's language
  comes from; a text not translated yet shown in English and counted in Diagnostics.
- **The behaviour points of the mockups' README stand as written:** a change applies at once; Overlay's order; the search ignores case and
  accents; the keyboard; no «Automático».
- **The pilot language of I1 is German,** the one with the longest words, so the layout checks find the most.

Alternatives considered: 229 B, a window with every language at once; 229 C, the list in two groups by how each language was made; 230 B, a
page of its own before step 1; French as the pilot.

## D291 · 2026-12-23 · I2's and I3's choices of detail: the installer, the Linux scripts, the templates, units and right to left

What I settled while writing I2 and I3 (Technical Architecture §46 and §47), within D286 and D287:

- **The installer in every language Inno Setup can show:** its own messages where Inno Setup ships them, and for the seven it lacks (Greek,
  Hindi, both Chinese, Vietnamese, Indonesian, Romanian) a messages file of mine, translated from its `Default.isl` as the catalogs are. One
  file, `installer-texts.json`, holds every language's texts of the installer, the uninstall window and the Linux scripts, and a script writes
  what each of them reads, so a language is added in one place.
- **The Linux scripts read their lines from `messages.txt`,** with the system's locale resolved as Clipper resolves it and English for a line a
  language lacks; English and Spanish stay written in the scripts, so a copy without the file still speaks them.
- **The built-in templates go to version 2** with every language's texts, so a template not edited takes them on its own and an edited one
  offers them (D21, D70); the classification keeps reading the English.
- **Time units are written as each language abbreviates them** («мин», «分», «δευτ.»); the technical units (GB, dB, LUFS, kHz, %) stay as they
  are. The singular of a language whose «one» covers other numbers writes the number.
- **Right to left as Overlay does it:** the whole window mirrored by its language, and what runs in time or is a picture (waveforms, a
  moment's video, covers, the gauge) kept left to right, as audio editors do. Digits are always European ones, as Overlay draws its values, and
  a text someone wrote (a question, an answer, a clip's words) takes the direction most of its letters are written in.
- **Arabic without mockups of its own:** I looked at its screens drawn off screen instead (`tools/ui-render`), against Overlay's mirrored layout.

Alternatives considered: the installer in Inno Setup's languages only; the Linux scripts with every language written inside; the templates'
new languages without a new version; English time units everywhere; mirroring the waveforms too.

## D292 · 2026-12-23 · I paste screenshots in the assistant and ask about them

I want to paste a screenshot into the assistant, or drop an image on it, and ask about Clipper or about one of my projects. From the
[audit](reports/ASSISTANT-IMAGES-AUDIT-20261222.md), with the box of 248 A ([mockups](../design/assistant-images-20261222/README.md)):

- **The route:** the first request reads the question's words alone, as M8 measured it; an image alone is a question, never an action, and makes no first request. An order still becomes its
  cards, and with images they always ask, also in «Revisión automática»: the request that chose the action did not see the images. Anything else is answered with the images
  (D293). What the words would search in the wikis is answered with the images too, and says that a search in the wikis goes without them.
- **Never to:** the wikis or their searches, a template's draft, the first request, the diagnostics, the events, «Informar en GitHub», a project or any file. llama-server
  only gets them as `data:` addresses Clipper writes, never an address or a path. The events say how many, their size in pixels and the zooms.
- **Kept in memory only:** each image goes to the Engine as I add it, written again as a PNG with only its pixels, within 4,096 pixels a side and 16 MiB; the question names them.
  The images of the conversation's last question with images stay whole, so «Reintentar» can ask with them again; earlier ones are kept at 1,280 pixels, for the panel only.
  «+» and closing Clipper forget them.
- **A pasted text and images do not go together:** the last one takes the other's place, which can be brought back.
- **A question about an earlier image needs it pasted again:** a later question hears that the earlier one had images, not the images themselves, since that is what was
  measured.

Alternatives considered: an image turn that never acts; giving the first request the images; keeping every image whole for the next questions.

## D293 · 2026-12-23 · Up to 10 images, answered with `zoom` and the guide, as a trial below their bars

The [measurement](reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md) passed one image a question with the model's own tool to look again (set J: 56 of 60, 2 and 2, at
the limits), and not several: set K 31 of 40 with 5 and 3, set L 34 with 4 and 3 with a map of the screens and 35 with 2 and 3 without it, where 2 and 2 were allowed. I build
several from the start, as M7.3 went into the candidate (D276, D277).

- **The loop as measured** (`trial3.py`, with `trial4.py`'s retry): the images numbered in my question's own message at 1,024 tokens each, the turn's language by name,
  and two tools, `zoom(image, left, top, right, bottom)` in thousandths, which shows that part at its own size, and the guide's search; thinking on, temperature 0.3, 8,192
  tokens a step, 10 steps and 6 zooms at most. A call llama-server cannot read is asked again without thinking, then without tools; a last answer that is empty or a call is
  asked once more in words. It runs on any context, also where M7.3's loop does not.
- **Without the map of Clipper's screens:** it did not bring down what is said of the wrong place (4 with it, 2 without, on the same questions), the other mistakes were the same
  (3 and 3) and so was the median time (11.3 s and 11.6 s), and it costs about 2,000 tokens a question: two images on the floor's 8,192. The one answer of 87 s without it came
  from a run without the retry, which Clipper's loop has.
- **No check after it:** neither Clipper's check of each sentence nor the model's own, as measured; D277's reasons hold.
- **It goes into the candidate as a trial,** with the panel's note that it can be wrong. I judge it there by hand; if it does not convince me, several images come down to one
  before any public release.
- **Through the Engine,** 40 new questions with `project` and `order` among them, kept unread, with the same bars, before it leaves the trial.

Alternatives considered: one image a question first, which passed; the map of the screens.

## D294 · 2026-12-23 · Ten a question, fewer on a smaller context

- **10 a question** at 32,768 tokens, where 10 images took 10,063 tokens; with a smaller context, what fits after 4,096 tokens for the rest of the question, at 1,024 an
  image: 4 at the floor's 8,192, where 5 fitted and 8 were refused. The panel knows it before the model loads (the card says whether the model and its reader fit whole).
- **251 A:** a numbered thumbnail for each image, in the box with its «×» and in my question in a row above the words; a click opens the one clicked over the conversation, with
  «‹ ›». In a low window the box's thumbnails scroll past a quarter of the panel, and the viewer's image is as tall as leaves its buttons and note in sight (D284).

Alternatives considered: 251 B, the images at the message's width two by two.

## D295 · 2026-12-23 · Qwen4's image reader comes with the model, and loads only when an image comes (250 A)

- **Only Qwen4-35B-A3B reads images,** with its F16 image reader (`mmproj-F16.gguf`, 899,283,200 bytes) at the model's own revision; a file
  imported by hand that is the catalog's Qwen4 IQ2_M gets it and uses it too. Qwen 3.5 4B and any other imported model read none, and the box says so.
- **It comes in the model's package (250 A):** Modelos says «Archivo, con el lector de imágenes» and its size, 27.5 GB where it was 26.6; it is downloaded, counted and removed
  with the model. A PC that already has the model fetches only the 0.9 GB.
- **The model does not wait for it:** while the reader is missing or on its way, or the PC has no network, the model extracts and answers as before, and only questions with images
  wait. So the reader has no part in what says that the model is ready.
- **Qwen 3.5 4B's package does not change.** 250 A drew it with a reader too (3.3 GB instead of 2.6), before the measurement: it does not read images well enough (45 and 41 of 60),
  so its reader would be 0.67 GB nobody uses.
- **Loaded only when an image comes:** llama-server starts again with `--mmproj` and `--image-max-tokens 1024` under the question's own turn, so the extraction waits, and keeps
  it until the model is released. llama.cpp's fit counts it, and Clipper adds its 1.4 GiB to what the model needs on the card to decide whether it fits whole.
- **M8's first request does not change with it loaded:** its 200 requests gave the same 200 answers, byte for byte.

Alternatives considered: 250 B, a package of its own fetched the first time I paste an image; loading it always with the model; keeping it in system memory on the floor (9.5 s an
image there against 2.6 s on the card).

## D296 · 2026-12-23 · What each language model does in each language

From I4's [measurement](reports/I4-MEASUREMENT-20261223.md) I decided the four points its §7 left open:

- **Qwen4 answers in the message's language,** any of the 30, without being asked for it and whatever Clipper's language is. One asked for in the chat is
  kept until another is asked for, as before. English with a line that says so is left for a language Clipper does not have. A question with images (D292) goes the same way,
  though those answers were measured in Spanish and English only.
- **«Revisión automática» asks first when the message is in French, Dutch, Polish, Czech, Slovak, Finnish, Greek, Arabic or Thai.** With Qwen4, more actions than
  in Spanish would have gone by themselves there without being asked for, in all or on something else when what I name does not exist. It goes by the language the message is written in, not
  the one it is answered in; one that does not tell («ok») goes by the message before. The nine are the same for every model. In the other languages it goes
  as before, and the permission stays the one I chose. An order with images asks in every language (D292). The internet's permission is another one and does not change.
- **Thai is there since D298's measurement,** later the same day: asked to turn off a category that does not exist («reload»), it turned off another one («retreat») by itself in both runs, which Spanish never
  did. It is the same rule, measured again with the first request as D298 left it.
- **Qwen 3.5 4B answers in Spanish and English only.** A message in another language gets an English answer and a line that says so and which model does
  answer in it, also when it is Clipper's language or the message asks for it: one in three of its answers there came in English anyway. Clipper's own
  texts in the answer (cards, buttons, notes, figures, the guide's sections) stay in the screen's language. A language it was asked for and does not answer in
  does not hold the conversation: the next message in Spanish is answered in Spanish, and the request counts again with a model that answers in it. A
  template drafted from such a message is written in English.
- **A clip's translation:** with Qwen4 into every language, as before. With the 4B only into the ones where it got 40 lines of 50 or more with their
  meaning: Spanish, French, Italian, both Portuguese, Romanian, Russian, Thai, Vietnamese, Indonesian and both Chinese. In the other 17 the model is not asked
  and the clip keeps its own words. Translations already saved are not touched. A clip left without one is translated when a model that does it becomes the
  active one: at once in the open project, if its extraction is not paused or cancelled, and in another when I open it. «Extracción» says that the clips are
  translated only when they are.

What stays as it was, because nothing was measured of it:

- **English as the target of a translation:** every model translates into it.
- **An imported model that is not the recommended one's file:** it answers in Spanish, in English, in Clipper's language and in any asked for in the chat, and in
  English with I4's line otherwise; it always asks before acting; it translates into every language. The recommended model's own file, imported by hand,
  counts as the recommended one.
- **A category's own texts,** which are translated into English to classify and never shown, are not a clip's translation: every model translates them.

This replaces, for the assistant, D288's rule on a language that does not meet its bars and its note of 2026-12-23; for the 4B, D32 holds in the languages above.

Alternatives considered: Qwen4 only in the five languages that meet every bar to the letter; asking first in the 14 where an action went by itself more than once
or on something else than what was named; the 4B answering in Clipper's language or in the one asked for, as before; the clips' translation only where every bar is met.

## D297 · 2026-12-23 · The assistant remembers its whole conversation, also when it searches

Trying candidate `asistente.2`: after a Mordhau template made from Steam I asked «de donde podría sacar las voicelines del juego?», and it searched Apex Legends' and Deep Rock
Galactic's wikis and answered that my message did not name the game. A search knew my message alone (D272), and an answer only the last questions of the same project. A
conversation with the assistant has to keep its context until I close it.

- **It remembers the whole conversation until «+» or until Clipper closes,** also when the project changes. Each earlier answer goes with the project it was about when that is not the
  one open now, so one's figures are not taken for the other's.
- **A search on the internet knows what I wrote in the conversation and what the earlier searches found:** the template that came out, the answer, the pages. It is not told what the
  assistant said about my projects, their names, or a text I pasted, so nothing of them can end up in a request. This replaces D272's «from my message alone». The names I type
  myself may be used in a search, and the permission's card says so; a few lines pasted in the message's box are part of what I write.
- **When it still does not know which game or character I mean, it asks me before it looks anything up,** in place of trying wikis. My reply goes on with that search, with the permission it
  had; a message about something else ends it. «Revisión automática» ends when it asks, as with a draft.
- **An action never lands on another project because of an earlier message.** It is always the open one's, and while the last questions include one asked with another project
  open, «Revisión automática» asks first.
- **In a very long conversation the oldest part is left out,** sooner on a card with less memory, and the model knows that it is missing.

What stays as it was: the first request, which chooses between an action and an answer, is given the last three exchanges, as it was measured (M8, I4); the permission for the
internet, its modes and Clipper's rules (D272, D283); nothing of a conversation is kept when Clipper closes.

Alternatives considered: remembering only the open project's questions, as until now; giving a search the whole conversation with the assistant's answers, which would put my projects' figures
and names within reach of a request; asking for the game in every search that does not name it, although the conversation does.

## D298 · 2026-12-23 · The assistant removes and excludes single files, by name or by a rule

Trying candidate `asistente.2` I asked the assistant to delete from a project every source whose name starts with a tag, with their clips. It looked eight times, answered that it could not
delete anything itself because it only reads the project, showed an internal id and explained the way by hand. It could remove a whole source, but not some files of a folder.

- **Two more actions, on files:** remove from the project, and exclude, with «Incluir de nuevo» as the opposite of the second. By name, or by a rule in words: the ones that start with, end
  with or have something in their name, and the ones that do not. Clipper finds the files that the rule takes; the model never writes the list out. «Starts with» does not take the ones that
  end with it, and a rule that finds nothing takes nothing.
- **Removing always asks,** on the deletion card there is (200, D256), also in «Revisión automática», since it cannot be undone. The card lists the files, each with its mark, its clips and
  how many of them are published, and says how much is lost in all, with the composed phrases that use their pieces.
- **The card says which files have another copy that stays,** by M7.4's comparison, and which do not, so what they say is lost with their clips. Of a file that could not be compared it says
  that it is not known, never that there is no copy.
- **Every action on files that the model names or gives a rule for waits for its card, whatever the mode:** removing, excluding and including again. Excluding went by itself at first, since it has «Deshacer»; in the
  measurement the model wrote another rule than the one asked about, and files I had not meant would have been left out without my seeing them. The repeated files (D271) stay as they were: Clipper picks
  those by comparing them, not the model. The menu says it under «Revisión automática»: «Lo que se puede deshacer va solo, salvo con los archivos que nombres; el resto te lo pregunta».
- **What was understood is what counts.** In each order that failed in the measurement, the model's own line of what was asked was right («remove sources ending in [OLD]») and what it wrote after it was
  not. Clipper reads the order from that line, and when it cannot, asks the model for the files alone. The first request's text did not change, so what was measured of it holds.
- **«Exclúyelos», «bórralos»** after a question about some files are the files Clipper found for it, by the same rule, not by one the model writes again. If it found none, there is nothing to exclude, and it says so.
- **«Keep only these and delete the rest»** is one rule turned round. A card that would take a file that has what must stay, or a whole source that holds one, is never shown: when Clipper is not sure which
  ones stay, it touches none and asks what their names have.
- **An answer never says that it can only read, or that it cannot delete, when there is an action for it,** and never shows an internal id: what the assistant can do is now also in what it
  is told when it looks at my projects and at images, and Clipper takes the ids out of its answers. Two answers of the 391 measured still denied one, so Clipper also takes out a sentence that does,
  in Spanish and English; in the other languages it is not looked for.

What stays as it was: a removed file does not come back from its watched folder (D299); a whole source keeps its own card; the way by hand.

Alternatives considered: only the names, which makes the model write out 21 of them, and one wrong or missing would not be seen; the rule with a question for each file; excluding in place of
removing, which would not do what I ask for; and, for what failed in the measurement, changing the first request again, which would have to be measured again in the 28 languages.

## D299 · 2026-12-23 · Each file of a folder is removed from its own row, and the repeated ones are shown in groups

Trying candidate `asistente.2` I could not remove one file of a folder: the only «Quitar» in a «⋯» took the whole folder, and the bar with the selection's actions was at the bottom, out
of sight in a long list. «Repetidos» was confusing too: it listed 27 files, its box took 15, and nothing said which copy went with which.

- **Every file has what a project's row has (179 A with B):** a bin on the row under the pointer, a «⋯» and the same menu on a right click, with «Excluir del proyecto…» and «Quitar del
  proyecto…» for that file alone. On a selected file the menu also offers the same for the whole selection.
- **The folder's «⋯» acts on the selected files** and ends with «Quitar la carpeta entera…», named so, whose question says how many files, phrases and clips go with it. This replaces
  170 C's bar (D235); the number selected is beside the filter.
- **«Repetidos» shows groups:** in a frame, the file that stays, with «Se queda», and its copies under it, with «Sobra»; one file can have several copies. The filter counts the ones left
  over, the box takes those, and any file can be ticked instead. This replaces 214 A's plain list (D271). A ticked copy that becomes the one that stays is unticked, so «Quitar los
  seleccionados» never takes the last one by itself.
- **A file I remove stays out while it is still in the watched folder.** Until now the folder's next scan brought it back and prepared it again. It comes in again if it leaves the folder
  and returns, or if I add it with «Archivos».
- **Unchanged:** removing files deletes the composed lines that use their pieces (D235); removing a whole source keeps them, since they have their own audio.

Alternatives considered: only the ones left over in «Repetidos», which hides what each one repeats; the ones that stay above and the ones left over below; pairs, which repeat the
file that stays when it has two copies; keeping the bar, fixed at the top.

## D300 · 2026-12-24 · One limit for everything the assistant looks up

Trying candidate `asistente.3`, the 30 looks into my projects were fixed, and the setting in Modelos was only for the internet.

- **One setting, «Consultas del asistente», for both** (254 A): 30, 50, 100, 200 or no limit, in its place in Modelos. What I had chosen for the internet stays.
- **Each place has its own list and its own count** (255 A). At the limit it asks in both: go on with as many more, or answer with what it saw. Without a limit the list only says how many it has made.
- The guard against going round in circles stays, with a limit or without one. Images stay at 10.

Alternatives considered: the setting on the assistant's panel, or in both places; one count for the internet and the project together, which stops a question halfway for a reason I would not see.

## D301 · 2026-12-24 · The assistant knows Clipper itself, and each installation carries its code

Asked which engines Clipper uses, it did not name them, and it told me to look at the page Modelos to know which language model was answering me.

- **A sheet the program writes** says what Clipper is: version, components, licenses, what each one does, whether it is installed, the model in use by the name on the screen, the graphics card. It comes from the same files as
  Licencias, so there is nothing to keep up to date twice.
- **Each installation carries the code and the documents of its version,** some 3 MB, and the assistant searches them offline. Which documents go in is a list, so a private note of mine never
  does: the suite and the release stop if one gets in.
- **A technical answer names its files,** and each one opens on GitHub at the lines it read (259 A), in the commit that has them.
- **Its releases and issues are read on GitHub** with the internet's permission and no word of mine.
- **A page of the guide** says how Clipper works inside, how to build it and how to take part.

Alternatives considered: only the guide, which cannot say what the code does; searching the code on GitHub, which needs an account and may be of another version.

## D302 · 2026-12-24 · What was only done by hand, and deleting clips

- **The assistant duplicates a project, writes a category, handles my export profiles, changes the Library's folder and asks the Compositor for lines.** Each has its card, with rows that say what will be done (258). A category's text is
  written in boxes that I can correct on the card itself (256 C), also when a new category has no suggestion of Clipper's. The Compositor's lines come on a card of the conversation, with ▶ and their marks (257 A).
- **Clips can be deleted, only rejected ones** (252 C, 253 A): one by one beside «Recuperar», or all the ones the filter shows. A short question and no undo. So none goes without having been decided twice, and the Library needs no new way of marking
  several. The assistant takes the same two steps.
- **A deleted clip does not come back** when its source is extracted again. Its audio goes to the Recycle Bin. A longer phrase around it is another clip and can come out. Making the whole Library again with «Borrar todo» starts
  from nothing, so there it can, and its question says so.
- Projects go to version 13 of their database: an earlier Clipper no longer opens them.
- **Cutting and joining stay by hand,** since they need the ear, and so does the cover.

Alternatives considered: deleting any clip from the table with several marked (252 A, B); undoing the deletion, which would keep the audio I wanted gone.

## D303 · 2026-12-24 · A card is made by an order, never by what the answer says

I asked it to delete the sources under 6 minutes. It counted 182, and when I said «esos» it answered that it had prepared a red card. There was none.

- **The model that looks at my projects orders with tools,** and gives the files or the clips with a query, so anything a query can tell apart will do: length, folder, language, no clips. Clipper runs the query, makes the list and shows the card.
  Before, files could only be told apart by their names.
- **What it orders is checked at once,** and a wrong order goes back to the model while it can still put it right. When there is an order, its words are not shown: the card says what there is.
- **«Esos» are the files of the message before,** by the same query. Two files with one name in two folders are told apart before there is a card.
- **What the first request understood goes to a card only if I said it.** A rule with words that are not mine, a language, or files out of the folder I named are looked for in the project.
- **No answer may speak of a card, a button or something done when there is none.** A short request reads every answer for that, in whatever language it is; the model is told once, and after that the sentences go. No list of words, which would be needed for each
  language.
- **The card and Fuentes' dialog say the voice samples that go with the files,** and the totals follow the marks.

Alternatives considered: more rules in the first request, which would have to be measured again in 28 languages; only telling the model not to, which was not enough.

## D304 · 2026-12-24 · The internet for the series and games of my projects

- **It answers about the characters, actors, episodes and dubbings of what my projects come from,** by D283's route, with the same permission. Recipes and the weather are still not its business.
- **Each fact has its page beside it** (259 A). Clipper looks for the fact's words on the page, and does not show it without them. What it does not find it says; it does not answer from memory.
- **When a fact explains something of the project, Clipper says it:** one actor with two of its characters leaves more doubtful phrases between them.
- **Nothing of a project goes out** (260 B). If a question needs my characters' names, the answer says which ones I would have to write, with an example. The search does not start without a name written by me.
- **A site that refuses a program is not read in a copy either.** In the measurement, refused by Fandom, the model read the Wayback Machine's copy of its wiki; Clipper now takes that address for the wiki's own.

Alternatives considered: a button that shows the names and sends them (260 A); all the facts first and their pages at the end, which does not say which fact is on which page.

## D305 · 2026-12-24 · An update of a project happens whole or not at all

Opening a project of an earlier Clipper updates its database, and nothing was kept of the earlier one while it was done. From 1.0 that is four steps, each stored on its own, so a
failure or a power cut between two of them left the project in a version that no published Clipper opens and only the newest can finish.

- **All the steps are one.** While they run, what they change is kept beside the project's database; when the last one is done, that copy goes by itself. If one fails, or Clipper or the PC
  stops halfway, the next opening puts the database back as it was, and starts again.
- **Nothing stays afterwards,** so there is no way back to the earlier Clipper once a project is updated; the guide says it.

Alternatives considered: a copy of each database kept beside it, which takes as much disk again and is of no use once the update is done.

## D306 · 2026-12-24 · In Voces, one press of ▶ is enough

Confirming samples, ▶ sometimes answered late or only after several presses. Four things lost a press:

- while the card's video was being cut (0.2 to 1.6 s that day), it played the audio alone without the button changing, and the next press stopped it;
- while an answer was saved, the dark veil over the card took the press;
- after showing another tab and coming back, the card's video was closed, and stayed so until the next card;
- the next card's video was only cut on passing to it.

So, in both clients and also on the page of a voice I keep saying «No» to:

- **Pressed before the video is there, it plays as soon as it is,** and the button says «Pausa» at once; another press takes it back.
- **Pressed while an answer is saved, it is the next card's.** Nothing else of the card can be used meanwhile, as before.
- **While I look at a card, the next one's video is cut.** If an answer changes which one is next, that cut is given up.
- **Back from another tab, or after renaming the project, the card's video is opened again.**
- **What was asked of a card goes with it:** passing to another card, hearing another phrase or choosing another character forgets it, and a video still being cut makes way for the one shown.
- A card I do not ask to play stays paused (D224).

**Added the same day, after trying it in `asistente.5`:** ▶ could still take about 10 seconds in the Windows client. It was a fifth thing, and the worst: with the video already shown at its first picture, Windows' player often
stayed still for as long as the video lasts (Technical Architecture §11). Closing each card's video, which came with `asistente.4`, brought it. It also left every video from the second card on at half volume.

Alternatives considered: playing every card by itself when it is shown, which D224 leaves to me.

## D307 · 2026-12-24 · A character I have not found is looked for where the others say the name

Confirming samples I did not come across the characters I wanted: the samples show each file's voices in turns, and a character that speaks little in a series of many files may not come up in hundreds of them. Whoever is
called usually answers, and the text already says where each name is said.

- **On the character's own page, among its suggestions** (sheet 261, option A; 262): the same cards, one at a time. The ones from near the name say so, and the phrase that says it is marked in «Este momento».
- **On by itself while the character has fewer than 3 references,** and off by itself once the voice is recognized. What I set by hand stays, for each character; asking for what it would do by itself leaves it to itself.
- **The name looked for is the character's without its title** or an everyday word of it («Will»), which people say for other things; if it is hardly said as I wrote it, the one a letter away that is said much more. I can set others, up to 5.
- **It says when nobody says the name,** and takes me to the samples.
- **It confirms nothing by itself:** each phrase is still mine to answer.

Alternatives considered: choosing between the three likeliest voices, with three phrases each (261 B), where one wrong answer gives three wrong references; a list of every place where the name is said (261 C); a filter in
«Muestras por asignar».

## D308 · 2026-12-24 · On a character's page, every row offers the characters in the same order

Confirming the suggestions of a character, the card had that character first, but the other phrases of the moment had the characters in the project's order, so on each of them I had to look for the one I was after.

- **On a character's page, that character goes first on every row,** and the others follow in the project's order, as on the card. Among «Muestras por asignar», where nobody is suggested, every row keeps the project's order.
- **A character created meanwhile is offered on the card at once,** as on the other rows; in the Windows client it waited for the next card.

## D309 · 2026-12-24 · The next public version is 1.2.0, with both trials of the assistant in it

After trying candidate `asistente.7` I publish everything since 1.1.0 (M1 to M9, the 30 languages, the vertical window, and D305 to D308):

- **The number is 1.2.0.** Projects are updated and kept, as from 1.0 to 1.1.
- **The assistant that looks at my projects by itself stays** (D277), with the panel's note that it can be wrong. It is still below its bars, so the guide and the release notes call it a trial and say that its
  figures are to be checked.
- **Several images in a question stay** (D293), up to 10, also as a trial: with one image it passed its bars and with several it did not, and the notes say so.
- **The record of the translations keeps each check's text once.** `translation-state.json` was 54 MB, nearly all of it the same 13 texts repeated in its 99,212 entries, and GitHub warns from 50 MB. Now they are in a list and each
  entry names its own by its place: 17 MB, with the same records. The two versions of the file above 50 MB stay in the history, since GitHub only refuses from 100 MB.

Alternatives considered: 2.0.0; taking either trial out until it passes its bars; leaving the record as it was; writing the history again without the large versions.

## D310 · 2026-12-25 · The repository shows what Clipper does before anything is read

The README had no picture, and a link to the repository was shared with GitHub's generic card.

- **The README shows the guide's animation** «From extraction to review» after its first paragraph.
- **That animation is one made-up project from start to end:** «Orbit Patrol», with Captain Vega and Nox. Its seven screens came from three test
  projects named after a series, and one of them showed a source that could not be extracted. Now they come from one check of the web client
  (`tour.spec.ts`), so they are taken again whenever the screens change.
- **The repository's social preview is 263 A** ([mockups](../design/social-preview-20261225/README.md)): what Clipper does on one side and,
  on the other, four clips with their line, character and category. It tells the most without opening the link.

Alternatives considered: the clips cut out of an audio's wave (263 B), without the lines themselves; the icon, the name and one line (263 C),
the easiest to read in a small card and the one that explains least.
## D311 · 2026-12-25 · The model classifies several requests at the same time

Extracting a series of 753 episodes was going to take about 24 hours, and 95 % of that was the language model classifying lines, one request after another, with the card at half its power.

- **Up to four requests go together,** each with five lines as before, when the model is whole on the card with room for it (32,768 tokens of context); two with 16,384; one, as before, on a smaller card.
- **What I ask goes first and alone,** as before: a question to the assistant or a request to the Compositor waits a few seconds at most.
- **Nothing is extracted again because of it.** An extraction paused in 1.2.0 goes on where it was.
- **I accept that a line in doubt can come out differently** from one at a time, as long as as many lines are right: the card rounds differently when it works out several at once.

Alternatives considered: more lines in each request, which saves 8 % at most, since nearly all the time goes in writing the answers, and mixes more lines in one reading; eight requests together, a little faster (2.4 times instead of 2) but with
half the room for each; asking no reason for the lines without a category, which changes how the model decides and would need its own measurement.

## D312 · 2026-12-27 · What was left without words is listened to again

In my project of 57 films, lines I know are not in any clip, not even in doubt. The transcription's voice detector had left them out, so nobody heard them: in six films with subtitles, one sentence in five is not in the transcript.

- **Every preparation listens again** to the stretches without words, without that detector, and keeps only what passes three rules: the model is sure of the words, the sound model hears someone speak there, and it is not a scrap of a
  sentence already written.
- **I accept some invented or misheard lines** in exchange: about three in four of the added ones match the subtitles, against five in six of the first pass.
- **Nothing is prepared or extracted again because of the update.** A file prepared before gets the second pass with «Volver a extraer», and only what is new is worked out: its phrases, my answers and its published clips stay.
- **The projects keep their format,** so 1.2.0 can open them afterwards.

It closes what stayed open in S9: that version of the idea would have prepared every file of every project again.

Alternatives considered: a lower threshold in the voice detector, which recovers 24 to 53 of the 160 sentences lost in Gran Torino, where listening
to the gaps recovers 91 before the rules; each stretch transcribed by itself, without the speech around it, with less recovered and more made
up; a button of its own for the second pass, one more thing to know about when «Volver a extraer» is already what I use when I miss clips.

## D313 · 2026-12-27 · A clip is cleaned for the noise it has, not only for music or effects

With the second pass (D312) my clips had much more noise than usual. Clipper cleaned a clip only when the sound model named music or an effect behind it. Hiss or a noisy room passed as clean, and then a quiet clip was brought up to the
loudness of the others, noise and all.

- **Each clip's own noise is measured,** and it is cleaned when the voice stands less than 20 dB over it, whichever pass its line comes from.
- **After cleaning, the same check as always:** if the voice is no longer recognized as the character's, the clip waits in doubt.
- **With noise reduction off nothing changes.**
- **Nothing is extracted again because of the update.** The clips already made change with «Volver a extraer».

Alternatives considered: cleaning only what the second pass adds, which leaves the same noise in the other lines, where it already was; cleaning every clip, simpler, but it processes voices that have nothing behind them; going back on the
second pass, which would lose the lines again.

## D314 · 2026-12-27 · Voces says when to stop confirming

I kept confirming phrases without knowing when to stop. The box at the foot of a character's page gave how many phrases would be recognized and how many are doubtful, and I read the doubtful ones as work left. They never reach zero, and they go up
and down with the automatic strictness.

- **The box says it first** (screen 264 A): how many references are missing, that my answers still change what is recognized, or, in green, that I can stop with that character. The figures go under it, and a button goes on to the character that needs
  answers, or to Extracción.
- **The list on the left says it for all of them** (264 C): a bar of ten steps for each character, «No necesita más» or «Sigue por aquí», and at the foot how many are ready, with «Ir a Extracción».
- **Enough is** 10 references with the meter at 90 % or more, or 40 whatever the meter says, or nothing left to answer. A character whose voice comes from a whole source of its own is ready.
- **It is advice.** Nothing is blocked: I can extract before, and go on confirming after.
- **The meter is corrected.** Confirming a phrase the character already had counted as a change, so one with few phrases could never get near 100 %. Its green zone now starts at 90 %, where the rule does.
- **Two texts go,** since they said nothing about when to stop: «Clipper ya decide el N %», and «Con esta exigencia, en todo el proyecto», which stays only for a character known by a whole source of its own, asked for nothing. The doubtful phrases lose their amber, and the advice «5 o más» becomes «10 o más».

Alternatives considered: a card once a character has enough (264 B), which cannot be missed but stops the rhythm of answering; the meter at 95 %, which asks for 22 references instead of 16 to recognize the same; 20 references whatever the meter says,
which recognizes a little less with more answers.

## D315 · 2026-12-28 · «Ya puedes parar» stays, and the bar only goes up with my answers

Trying D314 on a series of 62 files, one «No es de la lista» took «Ya puedes extraer» back to «Sigue: aún está aprendiendo», and confirming a scene of the same character took the bar from 91 % to 82 %. The bar was the share of what is recognized that my
last five answers left as it was, so it goes down each time an answer teaches something: doing it well looked like going back.

- **Once a character has enough, it stays so** whatever the next answers change; only taking answers back, under 10 references, withdraws it. (With fewer than 10 and nothing left to answer, something new to answer does too.) The rule of D314 does not change: it was always measured by its first moment.
- **The bar says how far I am from enough:** a tenth for each reference up to 10, a little more for each one until the answers settle, and full when I can stop. «Tu avance con X» in place of «Cuánto se ha asentado el reconocimiento de X».
- **How much my last answers change** is still in the rule, and is only told where it helps: in «Sigue: aún está aprendiendo».
- **The figures say whose they are.** With every character ready they are everyone's, and I took them for this one's.
- **Extracción's list** shows the same figure, now «Avance» and not «Aprendizaje», and says «Lista» when Voces says that I can stop.
- **It does not know whether I am right.** Confirming someone else's phrases fills the bar too, as it could before; the references are there to be listened to again.

Alternatives considered: keeping the old bar and withdrawing the notice only under 80 %, which still goes down when I confirm; asking for 95 %, or for several answers in a row, which recognizes 3 points more at most; no bar at all, since the steps of the
list already say it, which leaves the page without what I look at while answering.

## D316 · 2026-12-28 · «Igualar el tono de los clips», a setting, off by default

With every episode of a series extracted, the clips of one character sound like different recordings: flat, sharp, boomy, by the scene each comes from. On a soundboard that breaks the character, and a composed line changes tone from piece to piece. I heard clips of
mine with and without the correction, one beside the other, and I want it.

- **What it does.** An equalizer brings each clip's tone closer to its character's usual one; in a composed line, piece by piece. Heard in the Library and the Compositor, and exported so, WAV 48 kHz and `.cvo` included.
- **A switch in Ajustes → Procesado,** under the volume's, **off by default**: it changes how every clip sounds, so I turn it on. It is one for every project; the volume's has a choice for each project, and this one has not until I miss it.
- **The masters do not change** (D20), as with the volume (D251): off, every clip sounds as it was cut, and nothing has to be extracted again.
- **The character's tone is kept** and taken again only when its clips have doubled, so extracting one more file does not write every export again.
- **What it does not do:** take a room's echo away, or bring a whisper and a shout together. The setting and the guide say the first.

Alternatives considered: matching each clip to its scene and not to itself, which measured no better and needs every phrase of the file; choosing in the Compositor pieces that already sound alike, which only helps the third of the pieces with
another take; a radio effect over everything, which hides the differences by making every clip worse; doing it when a clip is cut, which would need extracting again to undo it.

## D317 · 2026-12-28 · Composed lines are joined inside one scene

The lines Clipper composed at the end of an extraction were made of loose pieces from any episode, and they sound like a construction: «I simply respect (pause) the way (pause) you do it.» I listened to the same lines with the takes that match best, with pauses that follow what is said, with the pitch brought closer and with
one room for all, and none flows. What gives a line away is the change from one sample to the next, and almost every join crossed episodes. Joined inside one scene, ten of eleven sound right.

- **What it does.** The automatic composition only joins two parts a character said in one scene, where the two sound alike. Two joins: two whole sentences with the character's own pause between them, and two sentences that share a word, changed from one to the other inside it.
- **The model reads, it no longer writes.** Clipper looks for the possible lines and compares their sound; the language model keeps the ones that make sense and gives them a category; one it finds none for takes the category its own phrase already has. Before it wrote with loose pieces, and nothing of how they sound entered in it.
- **What is left out:** a part said over loud noise, a join that would be heard, and a line that, listened to again, no longer says its words.
- **The lines I already have stay.** «Volver a componer» replaces the pending ones, as before; it can be asked for while the pass composes or is paused too, and in pause it goes on by itself (2026-12-29).
- **The Compositor does not change:** a line I type, or ask for, needs words that may not be in one scene, so it is still made of loose pieces.
- **What it costs:** lines are shorter, of two parts, and a joke that needs five fragments is only for the Compositor. A project made of single-line audio files has no scenes, and gets no automatic lines.

Alternatives considered: whole phrases of different scenes, which still change room and mood at the join; bringing pitch and room closer, which sounds worse; only the join with a pause, which leaves out half of the lines, and the ones where I cannot find the join.

## D318 · 2026-12-28 · «Quitar el eco de la sala en los clips», a setting, off by default

D316 brings the tone of the clips closer and leaves the room. A local model takes the room out without spoiling the voice. On the clips I heard the difference is small, and it is one more thing that makes two clips alike.

- **A switch in Ajustes → Procesado, off by default,** one for every project.
- **Its model is downloaded only when I turn it on** (118 MB): who does not use it does not carry it.
- **It works when a clip is cut,** before the noise reduction: it applies from then on, and the clips I have do not change.
- **On without its model yet,** clips are cut with their echo and Ajustes says so; an extraction does not wait for it.

Alternatives considered: doing it when a clip is played or exported, as D316 does, which would need the model and the card for each one; including it in the audio package, 118 MB for everyone for something off by default.

## D319 · 2026-12-29 · The lines joined inside a scene are part of the Compositor's inventory

D317 leaves hundreds of joined lines unmade that read well and sound well, only because no category of the project takes them. The Compositor has no categories, and its inventory was only made of the runs between two pauses.

- **They are added to the inventory that is there,** in «Frases», as rows like the others, with ▶ and +. A small mark under the line says how it is joined, and they can be put first. No new screen.
- **Which ones:** the ones the Library has already, and every other that reads well and passes the same checks of noise, join and words. A line I rejected or removed is not offered.
- **In a line I type** one is a single piece with its own sound, never cut nor joined again; it has no other takes nor edges to drag. Alone, it goes to the Library as it is.
- **What it costs:** the automatic composition takes longer and the project takes more room, since each line is made and listened to beforehand. They are only there with automatic composition on.
- **«Volver a componer» makes them again** too, except the ones a line of mine in the Library uses. A project already finished makes the ones it lacks when it is opened, without reading its lines again.
- **«Proponer» does not use them:** the model still writes with loose pieces.

Alternatives considered: making each line when ▶ is pressed, which takes no room but offers lines that turn out not to work; a separate tab for them, one more place to look in for the same thing.

## D320 · 2026-12-29 · Joined lines of up to four parts, and with a word said alone

Listening to the lines of `escena.2`, all of them had two parts, always of sentences, and the joins themselves are the best so far. The same joins can go on to a third part, and a character also says words alone («Absolutely.», «Understand?») that fit before or after a sentence of the same scene.

- **From two to four parts.** A sentence entered by one join is left by the next, inside a word or with a pause. Everything of D317 applies to the whole line: one scene, and every part like all the others in tone, pitch, loudness and background, also the ones that do not touch.
- **A word said alone** can go before, after or between sentences. Not one left hanging («I...»).
- **Read twice.** With more joins there are more places to break: the language model's score lets through one broken line in four among those of three parts. They need 8 instead of 7, and a second reading, line by line and sentence by sentence, that has to be sure.
- **Their own place in the queue,** so they take none from the lines of two parts: up to 600 more for the model to read of each character, and 200 with a word said alone.
- **One order of the same words.** «Understand? His car is parked out front. He'll know what it's about.» works in three orders; the one that reads best is made.
- **Everything goes to the inventory,** and to the Library what a category takes, as in D319. A project with no voice category active had no joined lines at all; now it has them, in the inventory alone.

Alternatives considered: five parts, which on two characters gave four different lines, one of them in six orders; lines of loose words alone, of which a whole series has two possible ones, both over noise; a middle part that is only the word both share, which tells nothing new.

## D321 · 2026-12-29 · The next public version is 1.3.0

After trying the candidates since 1.2.0 on projects of mine I publish what they have, D311 to D320 and the corrections noted after 1.2.0:

- **The number is 1.3.0.** The format of the projects does not change, so 1.2.0 opens them afterwards and there is nothing to copy before updating.
- **What is already extracted stays as it is.** The lines left without words, the noise of each clip and the room's echo act when a clip is cut, so an earlier project needs «Volver a extraer» to have them, and the
  release notes say so. It can keep the clips I reviewed.
- **What changes the sound of a clip is off by default** (D316, D318), and so is automatic composition, as it was.
- **The echo's model is downloaded only by who switches it on.** The audio package is the one of 1.2.0, so updating downloads nothing.

Alternatives considered: 1.2.1, too little for a tab that changes what it says and lines that did not exist; extracting every project again by itself, hours of the card without asking.

## D322 · 2026-12-29 · Every clip is cut where its voice starts and ends

With a series extracted, the composed lines had a better cut than the clips of one phrase. They were cut by two rules: a composed line looks for its edges in the sound, and a clip left 0.10 s before its first word and 0.25 s after its last one, whatever was there. The transcription's times are often one or two tenths off, so one clip in three
started with silence and one in six with the end of something else.

- **One rule for both,** in the sound: up to 50 ms before the voice starts, and 350 ms after the last word, less when something else comes and more when the word is still sounding. The joins inside a composed line do not change.
- **A second listening of the doubtful ones only.** When another sound runs into an edge, the clip is transcribed on its own. A word that is not its phrase's goes only if the piece is under 150 ms or is what the phrase beside it says. I listened to it: an «Ohh» of the same character before «Sure, yeah, thanks.» belongs there, and the «Who» of the next phrase does not.
- **It also gives back a word cut short.** The first pass over the whole series cut the last word of some clips in a consonant («stu·pid»), where the transcription ended it too soon and the next phrase was near. When the clip alone lacks one of its own words, the edge goes on to the first pause where it is heard whole.
- **What it cannot do:** two voices at once. That edge is adjusted by hand.
- **The clips I have can be cut again without extracting:** «Solo volver a cortar», in the dialog that extracts the Library again, for everybody or one character. They keep their text, category and my decision. The ones I cut by hand, the rejected ones, sounds and composed lines do not change.
- **It rewrites their masters,** which D20 said never happens: it is asked for, the audio they come from is still in the project, and the cut before is not kept, except the sound a «Deshacer» would bring back.
- **Nothing is extracted again by itself:** what I have keeps its cut until I ask.
- **It goes into 1.3.0** (D321), prepared and not published yet.

Alternatives considered: other fixed margins, which leave out what one clip needs and another does not; hearing every clip twice, when nearly half have no doubt; taking off any extra word heard, which also took words of the same character; cutting everything again on updating, which changes clips nobody asked to change.
