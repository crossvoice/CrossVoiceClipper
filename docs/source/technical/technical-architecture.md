---
title: "CrossVoice Clipper — Technical Architecture"
version: "0.89"
status: "Settled on 2026-11-18 (D54); updated with D57, D58, D61–D67, D69–D94, D96–D106, D108–D112, the S0, S1, S2, S3 and S4 designs, the S5 design as built, the S7 design as built, D114, D116–D121, the S8 design as built, s8.1's split-model import and model failures, s8.3's retry of every failed file, the S9 design as built (D127–D131), and the S10 design as built (D133–D138), D140–D141 (Windows and Linux), the L1 design as built and checked on Linux (§17), the L2 web client as built (§18, D147, D148), the L3.1 web parity for S2 (§19, D150–D154), the L3.2 web parity for sources (§20, D156–D158), the L3.3 web parity for voices (§21, D160, done D161), the L3.4 web parity for extraction (§22, D162, done D163), the L3.5 web parity for the Library (§23, D164, done D165), and the L3.6 web parity for exports (§24, D166) with Overlay's 10-minute limit (D167) and the 10 s close (D168), done D169, and the L3.7 web parity for Incidencias, reports and the version notice (§25, D170, done D171, both clients kept), and the S11.1 release readiness (§26, D172–D176), and the S11.2 Windows installer (§27, D178–D182, done D183), and the S11.3 Linux package (§28, D184–D187, done D188), and the S11.4 public repository, CI and signing (§29, D189–D195, done D196), and S11.4b «Informar en GitHub» (§30, D197–D199), and the N2 phrase composer (§31, D212–D220), and the moment's video in Voces (§11, D221), with D222, and M1's recommended Qwen4 with llama.cpp's fit (§8, D244–D247) and its extra memory (§8, D259), and M2's large projects (§32, D248, D249), and M3's one loudness for the clips (§33, D251), and M4's Library grid and project covers (§34, D254), and M5's project duplication (§35, D253), and M8's assistant (§36, D255, D256, D261, D262), and M7.1's guide and conversation (§37, D262, D265, D266), and M6.1's template from a pasted list (§38, D267), and M7.4's repeated sources (§39, D270, D271), and M6.2's wiki pages and searches for a template, the model with tools (§40, D272–D274), and M7.3's assistant that looks at my projects by itself, as a trial (§41, D268, D275–D277), and the Voces suggestions from what my answers know, with a voice I keep turning down offered as a possible new character (§11, D278, D279), and the Library's player: «Escuchar» from a click, a cleaned clip heard as it is saved and its cleaning ready before the save (§13, D280, D281), and the Library ordered by a header (§42, D282), and a template's search beyond Clipper's wikis, with the address of lines it cannot read (§40, D283), and Clipper in a vertical or narrow window (§43, D284, D285), and CrossVoice Overlay's 30 languages, Arabic right to left, with the assistant answering in them (§44–§47, D286–D291), images with a question (§48, D292–D295), the conversation's memory (§49, D297), files removed one by one and shown in groups (§10, §39, D299), and removed or excluded by the assistant (§50, D298), and a second pass over what was left without words (§53, D312), and one tone for a character's clips (§56, D316), and composed lines joined inside a scene (§31, D317), and the room's echo taken out (§57, D318), and one cut for every clip, found in its sound (§58, D322)"
date: "2026-11-18"
---

# CrossVoice Clipper — Technical Architecture

Living specification of components, contracts and technical principles. My decisions
are cited as D1, D2, and so on (see [DECISIONS](../../crossvoice-clipper/DECISIONS.md)).
The rest comes from the lessons in the
[prototype assessment](../../origin/PROTOTYPE-ASSESSMENT-20261118.md) and was settled
with this version (D54).

## 1. Stack (D5)

As close as possible to CrossVoice Overlay:

- Windows and Linux (D140, supersedes D57's Windows only):
  - the WPF desktop stays the Windows client, on its named pipe;
  - a React and TypeScript web client (D141), served by the Host on 127.0.0.1, is the installation for Linux and an
    option on Windows;
  - the Engine and the Host are cross-platform .NET (`net10.0`) since L1, with small platform adapters where Windows and
    Linux differ (§17); the Desktop stays `net10.0-windows`;
- C# on .NET 10;
- a GUI-independent Engine that owns the reusable semantics, with the desktop as a
  client and no private reimplementation of Engine behavior;
- three main projects, plus tests (D50):
  - `CrossVoiceClipper.Engine`, with domain, use cases, pipeline and infrastructure as
    internal layers in folders and namespaces;
  - `CrossVoiceClipper.Host`, the long-lived Engine process with the local API;
  - `CrossVoiceClipper.Desktop`, the WPF client;
- no code dependency on Overlay: its conventions and styles are copied (D51);
- CrossVoice Overlay's engineering practices: slices with cumulative candidates,
  a review of every diff and qualification by consumed dependency.
- CrossVoice Overlay's visual language and WPF component conventions, with a blue accent
  in place of Overlay's pink (D39). The reference is Overlay's latest published
  version, and screens are drawn as PNG mockups, one kept, before they are built (D52, D53).

**Model hosting (D63):** S1 measured both hosting options of D42 on the same fixtures
([report](../../crossvoice-clipper/reports/S1-MODEL-HOSTING-20261118.md)). I chose,
for transcription quality, a separate long-lived Python inference process with the
prototype's models and calls, behind an Engine contract:

- **transcription:** faster-whisper (CTranslate2) with large-v3-turbo, float16 on CUDA,
  batched with its Silero VAD;
- **voices:** SpeechBrain ECAPA on PyTorch;
- **special sounds:** AST and the laughter ResNet on PyTorch;
- **LLM:** llama.cpp's llama-server, as its own long-lived process;
- **processes:** the Host starts, supervises and restarts both processes. A native abort
  in a model stops only that process, never the Host and its library operations. Requests
  and answers are JSON messages, which cost 0.2–1.2 ms per request in S1.

The audio models are fixed by each Clipper version. Only the LLM is chosen from the
recommended list (D44).

**Accepted costs (D63):**
- a Python environment with PyTorch for CUDA, provisioned by the download assistant
  (about 3.5 GB to download);
- NVIDIA through CUDA, which needs a driver of the 570/572 series or later;
- NVIDIA only in the first version (D64); AMD waits for CTranslate2 with ROCm on Windows to
  mature.

Processing runs on the GPU only (D61): there is no CPU inference path, and a PC without a
compatible GPU is told so. The first version supports an NVIDIA GeForce RTX 3070 or newer
only (D62, D64), with at least 8 GB of GPU memory; AMD comes later, and Intel is out of
scope.

## 2. Principles

1. **Code, data and models kept apart.**
   - Code lives in the repository.
   - Data lives under one library root chosen in the settings, with one subfolder per
     project (D16).
   - Models live in their own model store.
   - Nothing that belongs to the user lives in the repository.
2. **Identity by content.** Jobs, caches and signatures are identified by a fingerprint
   of their content: input audio, model revision, and the settings that affect the
   result. Never by absolute paths. Stored paths are relative to the library folder.

   *Lesson:* in the prototype, moving the folder forced every source to be prepared again.
3. **A long-lived Engine.** One local Engine process with an API and progress events.
   The desktop is a client: it does not spawn a process per action.
4. **Two storage scopes,** each with versioned migrations and transactional writes,
   instead of loose JSON files mixed with one database per job:
   - **application scope:**
     - the model library, the active model and its load settings (D11);
     - the recommended model list, maintained as versioned data that can be updated
       without changing code (D38);
     - the category catalog and its templates, without versions (D12, D83);
     - the audio defaults (D14);
     - the clip duration limit (D19);
     - the voice threshold default (D15);
     - the library root (D16);
     - the export profiles (D17);
   - **project scope:** one database per project, in the project's subfolder of the
     library root, with:
     - sources and their detected or corrected language (D18);
     - voices and their thresholds (D13, D15);
     - the template it uses, followed as it is now, with per-project on/off switches
       (D12, D36, D82, D83);
     - the audio override (D14);
     - jobs and clips.

   Changing the global model, a template's categories or a project's template can change
   classification results. Each result records the model revision and the category
   definitions it used, so the affected pending clips are identified, not silently reused:
   - after a model change, pending clips are kept, marked with their model, and
     reclassified only on an explicit per-project request (D22);
   - after a category is redefined or removed, its pending clips are marked for explicit
     reclassification or as from a retired category (D70, D83).
5. **Retention from day one.** Every cache, task or temporary file has a cleanup policy.
   Nothing grows without bound.
6. **Typed errors.** The Engine returns error codes that the interface turns into clear,
   localized messages. Technical diagnostics are kept and shown in a separate panel.
   - A condition that blocks a page shows a banner there; an error in an action shows at
     the action itself (D58).
   - Every event goes to the local diagnostics window with its code and technical
     details, and is kept for 7 days (D58).
   - Clipper sends no error report. «Informar en GitHub» copies the diagnostics, with names and paths
     replaced and never audio, transcripts or voice profiles, for the user to paste into a public GitHub
     issue (D33, D197); §16 and §30.
7. **A staged pipeline with caching.** Each stage (acquire, prepare, detect, classify,
   translate, publish, export) declares its inputs, and its result is reused while those
   inputs do not change.
   - Translation into the interface language is a non-blocking stage: a failure leaves
     the clip untranslated and the extraction continues (D32).
   - Each project has its own extraction queue; only the open project is processed (D40).
   - Link sources are downloaded locally before preparation (D25).
   - Detection covers speech and four groups of non-speech sounds: laughter, screams,
     crying and whimpering, and sighs and effort sounds (D35).
   - Publication applies the controls: clips that pass every one are published, and
     the rest wait for review (D24).
8. **Version notice (D41, D136).** Once per start, the desktop reads the latest release of Clipper's
   GitHub repository and shows a notice with a Download action. It sends no user data and never
   installs anything (§16).
9. **Model provisioning (D38).** Models are downloaded on first start by a guided
   assistant that shows their size and GPU memory and verifies each download (for
   example by SHA-256, as the prototype did).
10. **Localization from the start (D10).** User-facing text comes from resource catalogs
   with stable semantic keys. Spanish and English ship first; the catalogs follow
   CrossVoice Overlay's conventions so more languages can be added incrementally.
11. **Proportionate tests:**
    - Engine tests without real models for the logic;
    - integration tests with synthetic fixtures;
    - real data or a hands-on check where it matters.

## 3. Contracts inherited from the prototype

Proven contracts that are kept:

- A catalog with provenance for every clip, with masters in 48 kHz mono WAV (D20; the
  prototype used PCM16). Clips respect a global maximum duration, 10 s by default (D19).
- Strict separation between user-confirmed references and automatic assignments.
- A backup before every destructive edit, and a verifiable Undo.
- Exclusive reservation of output file names, never reusing retired numbers.

## 4. Masters and exports (D8, D17)

- **Masters (D20):** each clip keeps one 48 kHz mono WAV master in the project folder.
  Edits work on the master; exports never modify it. Clips are heard and exported at one
  loudness as a gain over the master, never written into it (D251, §33).
- **Export profiles:** global and named. Each profile sets:
  - the target: an audio folder with a catalog, or a `.cvo` Profile;
  - the audio format (WAV, FLAC, Opus or another) and its encoding parameters.

  The built-in profiles encode Opus with CrossVoice Overlay's conversion parameters,
  and WAV and FLAC lossless at 48 kHz mono (D45).

  File naming is fixed for every profile (D26): `Character_categoryN_text.ext`, as in
  the prototype, with exclusive name reservation.

  Built-in profiles (D29): CrossVoice Overlay (`.cvo`), WAV 48 kHz, FLAC and Opus / OGG.

  Transcoding uses the store's FFmpeg (§14).
- **CrossVoice Overlay Profile (`.cvo`):** follows Overlay's Profile and CVO
  capability/version rules, with audio in Opus, Overlay's default format (D20).
  - One export holds one character, chosen by the user. Each category switched on in the project becomes
    a Voiceline (Overlay's command), empty when the character has no clip of it, and its clips become variants,
    all on a single page in the Classic style (D23, D27, D116, D121).
  - Clipper does not define how variants play or how pages are arranged; that belongs
    to Overlay.
  - A WAV export dragged into Overlay is converted by Overlay, so Clipper does not
    duplicate that conversion.
  - The Profile contains only the page and its slots with variants. Shortcuts,
    appearance and other Profile data are not generated; the user completes them in
    Overlay (D46).
  - The import contract was checked in S8 ([report](../../crossvoice-clipper/reports/S8-CVO-CONTRACT-20261120.md)):
    manifest 7 with Profile 8 and Ogg Opus audio; §14 has the details.
- **Audio folder and catalog (D30, D48):** an application-neutral catalog written
  twice, as versioned JSON for programs and as CSV for spreadsheets. Each entry has:
  - file, character and category;
  - text and translation;
  - source, start and end in the source, and duration;
  - approval and classifying model;
  - date and SHA-256.

## 5. Prototype stack, for reference

Python 3.13 engine with faster-whisper, SpeechBrain ECAPA, AST/ResNet, llama-server
with GGUF models and DeepFilterNet; WPF on .NET 10; NVIDIA GPU with CUDA. D63 keeps its
models and calls in a separate inference process. Its per-action processes, path-based
identities and loose state are not kept.

## 6. Components

Layers and dependencies (D50). Each layer only depends on the ones above it in this list:

| Project | Internal layer | Responsibility |
| --- | --- | --- |
| `CrossVoiceClipper.Engine` | Domain | Projects, sources, voices, categories and templates, clips, and their rules; no I/O |
| | Application | Use cases, the staged pipeline, per-project queues and content identities |
| | Infrastructure | Storage (SQLite), media (FFmpeg, link download), the clients of the Python inference process and llama-server (D63), exports (`.cvo`, audio, catalog), error reports and localization resources |
| `CrossVoiceClipper.Host` | — | Long-lived process that hosts the Engine and exposes the local API and progress events |
| `CrossVoiceClipper.Desktop` | — | WPF client (MVVM) of the Host's API; never reaches the infrastructure directly |

## 7. Foundation design (slice S0)

What slice S0 built, and what later slices extend:

- **Engine surface for clients.** The Engine assembly exposes `Contracts` (the API
  records, typed error codes, event codes and the project-name folder preview) and
  `Client` (the Host client). The Desktop references only these two namespaces; a
  maintained test checks it. `Domain`, `Application` and `Infrastructure` stay internal
  layers.
- **Local API.** The Host serves HTTP over a named pipe restricted to the current
  Windows user, so no network port opens. Since L1 it can serve the same API on loopback HTTP instead, with its own
  protections, for a browser on the same PC (§17); the Desktop keeps the pipe. Requests and answers are JSON; failures are
  `ApiErrorDto` records with a code, named arguments and technical detail. Progress and
  change events go out as server-sent events on `/api/events`. Every Engine call is
  serialized, so a rename never races a delete or a library move.
- **Process lifetime.** Each Desktop starts its own Host next to it, with a pipe name
  unique to that Desktop process and the Desktop's process ID. The Host stops when its
  Desktop exits. If the event stream ends and the Host no longer answers, the Desktop
  records it, restarts the Host once, and then offers Retry. One start runs at a time, and
  a Host that still answers is reused, never killed: it may be in the middle of a library
  move. A typed error that stops the Host from starting, such as a database from a newer
  Clipper, is written to `diagnostics\host-startup-error.json`, and the Desktop shows it.
  One Desktop runs per application data folder.
- **Loading screen (D59).** While the Host starts and the first page loads its data, the
  Desktop shows the loading screen on its own UI thread. The main window shows once the
  first page is ready or a banner says why it cannot. That wait is bounded: 20 s for the
  Host's start and then 10 s for the first page. The loading screen then fades out and
  hands the foreground to the main window. Its phrases start in the Windows language and
  switch to the saved language once the Host has read it. It never delays or blocks the
  start, and a failure inside it is ignored and recorded in diagnostics. If its thread
  cannot start, the main window shows at once, as before.
- **Storage.**
  - Application data lives in `%LOCALAPPDATA%\CrossVoiceClipper` (on Linux `~/.local/share/CrossVoiceClipper`, §17), or in
    the folder named by `CROSSVOICE_CLIPPER_DATA` for isolated runs. It holds `clipper.db` (settings:
    language, library root, first start) and `diagnostics\`.
  - Each project is a subfolder of the library root with a `clipper-project.db` file.
    The project list is the set of such subfolders, so a library folder used «as it is»
    shows its projects. Each project has a GUID identity inside its database, kept
    across renames and moves. Unreadable or duplicated project folders are listed with
    their problem, never hidden.
  - When two folders share one identity (a copy made outside Clipper), the folder whose
    name matches its stored name keeps it. If that does not single one out, every copy is
    flagged and the user chooses.
  - SQLite connections are not pooled, so no file stays open and folders can be renamed,
    moved or deleted. Each database applies its pending versioned migrations in one transaction,
    all or none (D305): SQLite's rollback journal is the copy kept meanwhile, so one that fails or
    is interrupted leaves the database as the earlier Clipper had it. A schema newer than it knows
    is refused.
  - Every SQLite failure becomes the typed `storage.failed`, so the caller can undo what
    it already changed. Reads open read-write when the file allows it, so SQLite can roll
    back a journal left by an interrupted write.
- **Projects (D58).** Names are validated by the Engine, unique ignoring case, and also
  unique by folder name. Characters Windows does not allow, and reserved device names,
  change only in the folder name. Rename moves the folder first, then updates the
  database, and undoes the move if the update fails for any reason; an undo that fails is
  recorded with the folder's path. A case-only rename goes through a temporary name.
- **Delete (D58).** Before deleting, the Engine compares the folder size with the
  volume's maximum Recycle Bin size and its «delete immediately» setting, read from the
  current user's Recycle Bin registry settings. A folder that fits goes to the Recycle Bin
  through the shell, which still warns if Windows would delete permanently anyway. A fixed
  volume without Recycle Bin settings counts as having one; removable and network volumes
  do not. A folder that does not fit is deleted only on an explicit permanent request. A
  permanent delete first moves the folder aside, which fails as a whole if a file inside
  is open, so a blocked delete changes nothing. Anything left after the delete is
  recorded with its path.
- **Library folder change (D58).**
  - *Switch:* the root changes to the chosen folder as it is.
  - *Move:* within one volume each project folder is moved; across volumes each is copied
    and verified by size and SHA-256.
  - The root changes only after every project is in place. A failure, including a failure
    to save the new root, undoes the moves or copies made so far. A project that cannot
    be put back is recorded with its path and the call returns `library.move_partial`.
    Old copies are removed last; one that cannot be removed is recorded, not lost.
  - Nested roots, including drive roots, and name conflicts are refused before anything
    moves.
  - The client gives a move no time limit.
  - A move interrupted by a closed Clipper is put right at the next start from a journal (S9, §15).
- **Diagnostics (D58).** One JSON line per event in daily files, kept 7 days. Errors are
  recorded by the Host as they are returned. The Desktop records its own events, such as
  the Host stopping, and sends them when the Host is reachable. A Desktop error that
  happens before the Host answers also goes to `diagnostics\desktop-errors.log`. The
  library becoming unreachable, or reachable again, is recorded once per change.
- **Localization (D10).** The Desktop's catalogs are `Strings.resx` (English, neutral) and
  `Strings.es.resx`, with stable semantic keys. Typed errors map to
  `Error.<code>.Title` and `.Help`, events to `Event.<code>`. Maintained tests check:
  - key and placeholder parity between the two catalogs;
  - that every key used exists;
  - that every code has its text;
  - that the XAML has no public literal text.
- **Visual system.** The Desktop's `Theme\` dictionaries implement the accepted visual
  system with the S0 components (D56, D58). Theme resource keys are unique; a maintained
  test checks it.
- **Tests and candidates.** `tests/CrossVoiceClipper.Tests` is a console program, like
  Overlay's qualification tests. Each test uses its own temporary folders, a fake Recycle
  Bin and, for the API, a real Host on a unique pipe. `tools/candidate/Build-Candidate.ps1`
  builds, runs the tests and publishes the Desktop and the Host into one folder.

## 8. Models and the LLM runtime (slice S1)

What slice S1 built on option B (D63–D67):

- **Model catalog.** `Infrastructure/Models/model-catalog.json`, embedded in the Engine, pins
  every file: its URL, size and SHA-256. `tools/models/build_catalog.py` builds it from
  `tools/models/catalog-source.json`. Since L1 the engine and the tools are built per OS and the audio models and the LLMs are
  shared (§17). The catalog holds:
  - the engine:
    - a portable CPython (python-build-standalone);
    - the inference environment, as 43 exact wheels resolved from
      `src/inference/requirements.in` with a hashed lock;
    - llama.cpp's Vulkan llama-server, build b13030 since s8.2 (D124; b12503 before, which could not read
      Qwen4's tokenizer);
  - the three audio models;
  - the recommended LLM, since M1 Qwen4-35B-A3B UD-IQ2_M in two parts of 15.09 GB and 11.52 GB (D244), with
    `minSystemMemoryBytes` 30 GiB (D246), and Qwen 3.5 4B Q4_K_S as an optional one (D44, D66; the recommended one before M1).
    `build_catalog.py --only llms` resolves the LLMs again and keeps every package.

  The download is about 8.7 GB with the 4B and 33.7 GB with Qwen4 and its image reader (§48.5; computed from the catalog), and about 13 GB and 38 GB stay on
  disk once installed. The catalog is versioned data; changing a pinned file changes the package's fingerprint.
- **Model store.** A fixed folder, «models» under the application data (D66). A package
  counts as installed only when its marker records the catalog fingerprint it was installed
  from. Files alone never count, so a half-installed package is never taken as ready.
- **Download.** Every file goes to «name.part», resumes with HTTP Range, and is verified by
  size and SHA-256 before it is renamed into place. A wrong file is deleted, and a complete
  file left by an earlier run is verified again, not trusted.
  - A lost connection waits 20 s and resumes on its own, as many times as needed. A connection
    that sends no data for 60 s counts as lost.
  - A full disk is reported as missing space.
  - Other HTTP failures and failed checks stop with a typed error until Retry.
  - It runs in the background (screen 22 B). An unfinished download resumes when Clipper
    starts again, off the Host's start, so a GPU check that fails or hangs never stops
    Clipper from starting.
  - A pause holds until the user resumes, also across restarts. It also stops pip.
- **Installation.** The Python archive and the llama-server archive are extracted into a
  staging folder and swapped in. pip then installs the wheels offline:
  `--no-index --find-links <verified wheels> --require-hashes`, so nothing is fetched at
  install time and every file must match the lock.
  - pip and the inference process run isolated from the user's Python and pip settings
    (`-I`, `--isolated`, and no `PYTHON*` or `PIP_*` variables).
  - The wheels' marker includes Python's fingerprint, because a new Python means installing
    them again.
- **Engine check.** The inference process starts, then loads and runs each audio model once
  on the GPU with synthetic audio, and reports the device. Once it passes, the download
  archives are deleted (retention).
- **Processes (D63).**
  - **The inference process:** `src/inference/clipper_inference.py`, shipped next to the Host,
    speaks JSON lines over stdin/stdout. Slice S1 uses it for the engine check; later slices
    add the processing operations and its supervision.
  - **llama-server:** runs on a free loopback port with a random API key, so programs that do
    not know the key cannot use it. Programs of the same Windows user can read the key from
    its command line; that is accepted for a loopback-only server.
    - «Cargar ahora» starts it, and «Liberar memoria» stops it or cancels a load in progress
      (D66).
    - The GPU memory shown is read from Windows' per-process GPU counters.
    - A server that dies after loading is shown as failed.
    - A server that exits before it is ready gives its reason from the end of its log (s8.1):
      `unsupported` when this llama.cpp cannot read the model («unknown pre-tokenizer type»,
      «unknown model architecture»), `memory` when it did not fit, else `start`.
    - **Card or system memory (M1, D244).** A model whose GPU need (the catalog's figure, or an imported model's measured or
      estimated one) leaves the card at least `LlmContext.ReserveBytes` (4.5 GiB) loads whole with `-ngl 99`, as before M1.
      One that does not loads with llama.cpp's fit, `--fit on --fit-target <MiB>` and no `-ngl` (llama.cpp refuses to fit a
      layer count given to it): the margin is the reserve less what the inference process holds on the card at that moment,
      never under 1 GiB, and llama.cpp keeps that much free, putting a MoE model's experts in system memory first. A whole load
      that runs out of memory at every context loads again from the largest with the fit. The runtime says so
      (`PartlyInSystemMemory`), `models.llm_loaded` records the margin (`fit_margin`), and an imported model's measured GPU
      memory is kept only from a whole load. Measured on the RTX 5090 with Qwen4 IQ2_M: whole 13.8 GiB; with all its experts in
      system memory 2.1 GiB of the card, about 20 GB of system memory, and classification about 4 times slower (EXPERIMENT_LOG,
      2026-12-17).
    - **Extra memory (M1, D259, D266).** llama-server keeps the prompts it swaps out of its slot in system memory, so a prompt that comes
      back is not read again; its own limit is 8,192 MiB. Clipper always gives it one with `--cache-ram`: 2,048 MiB, or what «Memoria
      extra» in Modelos says (`LlmExtraMemory`: 0, 1,024, 2,048, 4,096 or 8,192; `llm_extra_memory_mib` in the application's
      database). It is read when a load starts; a loaded model keeps its own (`LlmRuntimeDto.ExtraMemoryMib`), and
      `models.llm_loaded` records it (`extra_memory`). What saves time is the classification's instructions coming back after each
      chunk of 20 lines is checked; of a check, only the start every check shares (some 120 tokens) does. A question to the
      assistant needs 1.05 GB for its three requests to come back (§37). Measured in EXPERIMENT_LOG, 2026-12-21.
  - **Job object:** both processes belong to a Windows job object that kills them when the
    Host exits for any reason, so no orphan keeps GPU memory.
- **LLMs (D66).**
  - **Recommended LLMs** come from the catalog.
  - **Imported LLMs** must be GGUF files. They are hard-linked into the store when they are
    on the same drive and copied otherwise, and identified by their content hash, never by
    their path. The original file is never touched. The store's used space leaves out such a
    link while the original still exists, since both names share the same data.
  - **Split models (s8.1).** llama.cpp opens the first file of a model split into
    `name-00001-of-0000N.gguf` and finds the others next to it by those exact names
    (`GgufParts`). Choosing any part imports every part, each with its own name; a missing
    part refuses the import (`models.import_part_missing`). The identity hashes the parts
    in order, so a model in one file keeps the hash of that file. The size is the sum of the
    parts, the name drops the part suffix, and the model is on the PC only while every part
    is in the store; otherwise its card says «Faltan archivos» and it can be removed. Reading
    and hashing run before the lock that activation and removal take, and an import that
    fails while the parts go into the store leaves no files there. Parts are recognized by
    their names only: a renamed part is taken as a model of its own and fails when it loads.
  - **Removal:** an LLM that is not active can be removed.
  - **Active LLM:** one for every project (D11), stored in the application settings. When the
    stored one no longer exists, the recommended one is active. Activating a recommended model
    that is not on the PC downloads it.
    - **M1 (D245–D247).** On a PC with less system memory than the recommended model's `minSystemMemoryBytes` (read with
      `GC.GetGCMemoryInfo().TotalAvailableMemoryBytes`), the default is the first other catalog model it has the memory for,
      marked `SuggestedForThisPc` (174 B). At its start after the update, a PC that never stored its active model keeps the
      4B when the 4B's files, or part of them, are there (`KeepPreviousDefaultLlm`). A PC with the 4B active and the memory
      for the recommended model gets `OfferRecommended` until it answers (`llm_offer_dismissed`, 175 A): «Descargar y usar»
      stores the model in `llm_pending_active`, provisioning downloads it after the active one, which keeps working, and
      activates it when it is there; activating any model clears that, and activating another than the recommended one
      answers the offer. Each model says whether it is `SlowerOnThisCard` on the shown card (172 A, 173 A).
  - **Serialized changes:** activate, import and remove are serialized among themselves, as
    the S0 calls are. A recommended model cannot be removed while a download runs.
- **GPU check (D62, D64, D67).** nvidia-smi reports the name, memory, driver and compute
  capability.
  - **Compatible:** an NVIDIA card with compute capability 8.6 or more and at least 8 GB, and
    a driver of version 572.61 or later (570.124.06 on Linux, §17).
  - **Not compatible:** no download starts, and the page says what is missing.
- **API.**
  - **Endpoints:** `/api/models` (overview), `/api/models/start` and `/pause`,
    `/api/models/llms/{id}/activate`, `/api/models/llms/import`,
    `DELETE /api/models/llms/{id}`, and `/api/models/llm/load` and `/release`; since M1
    `/api/models/llms/{id}/download-and-use`, `/api/models/offer/dismiss` (175 A) and `/api/models/extra-memory` (202 A).
  - **Events:** `models.changed`, and `models.progress` with the downloaded and total bytes.
- **Measured live on my PC** (RTX 5090), from an empty folder:
  - download, installation and engine check in 3 min 39 s;
  - Qwen loaded in 7.8 s with 2.9 GB of GPU memory;
  - a final store of 13.0 GB.

## 9. Categories, templates and settings (slice S2)

What slice S2 built (D69–D75, D79), as my check of S3 changed it: templates have no
versions or drafts and projects follow them as they are (D83), and a project can change its
template (D82).

- **One content shape.** A template's categories are a JSON list of `CategoryDto`. Each category
  has:
  - a stable `Id` inside its template;
  - a `Name`, which is the export name, so it is file-safe and unique ignoring case;
  - an optional `Group`, kept from earlier contents; the Desktop neither shows nor sets it
    (D74), so a template's categories form one list in template order;
  - a `Kind` (phrase, special sound, or either) with its `SoundGroups` (D35);
  - its `Texts`: `es` and `en` for built-in categories, or one text under `*` written by the user.
    Editing a bilingual text turns it into the user's own, starting from the interface language
    (D70).
- **Built-in templates.** `Infrastructure/Categories/builtin-templates.json`, embedded in the
  Engine and built by `tools/categories/build_builtin.py` from the definitions I settled.
  Each carries an explicit version.
  - Built-in templates are edited like user templates; only rename and delete return
    `template.read_only` (D72).
  - On start, the Engine adds a built-in template it does not have yet, and puts back this
    Clipper's categories when a built-in template has none and is unedited. A newer Clipper
    version of one it has applies on its own when the user never edited it; otherwise it waits in
    `builtin_pending`, shown as `TemplateSummaryDto.BuiltInUpdate`, until the user takes it
    («Usar la de Clipper» replaces the user's categories, in the projects too) or keeps their own
    (asked again only by a further version).
  - `builtin_edited` is set by any edit that leaves the template different from this Clipper's
    version of it, and cleared when it is equal again or when Clipper's version is applied. The
    content of an older Clipper version is not kept, so edits undone after a newer version waits
    still leave the choice to the user.
  - `AppStore.ApplyBuiltIn` writes the categories and the built-in state in one statement.
  - A test pins a hash of each built-in template's content per version, so the content cannot
    change without a new version.
  - `EngineOptions.BuiltInTemplates` replaces the embedded set for tests.
- **Category suggestions (D73).** `Infrastructure/Categories/category-suggestions.json`, embedded:
  the prototype's 50 suggestions in six groups, each with a name, kind, sounds, aliases, a label
  and texts in `es` and `en`. Applying one to a category sets its name, kind, sounds and
  bilingual texts; the name must stay unique. The Desktop offers them for a category without a
  definition, as a new one is.
- **Application storage** (`clipper.db`): `templates` holds id, name, built-in flag, the template
  it was copied from, its current categories (`content`) and, for built-in templates,
  `builtin_version`, `builtin_edited` and `builtin_pending` (D72). Migrations 3 and 4 created
  versions and drafts; migration 5 (D83) keeps one content per template, a draft's when there was
  one and otherwise the latest version's, marks a built-in template edited when it had a draft or
  a version the user published, and drops `template_versions` and `template_drafts`.

  A user template starts empty or as a copy of another template's categories, which keep their
  ids. Every edit is stored at once; one that changes nothing writes nothing. A category can be
  incomplete for a while (no definition yet, or a sound category without sounds): classification
  (S5) leaves it out until it is complete. A template that projects use keeps at least one
  category (`template.last_category`, counted from the library at that moment); a removal is
  recorded in diagnostics. Renaming a template also writes its new name into its projects.
  Deleting a template leaves the projects that use it without one.
- **Project storage** (`clipper-project.db`):
  - `project_template`: one row with the template id, the name it had and when it was chosen
    (migration 4, D83). Migrations 2 and 3 held a copy of a template version and its number;
    migration 4 keeps them, unread, in `legacy_version` and `legacy_content`, because a project
    whose template was deleted in S2 has those categories nowhere else. Choosing another template
    drops them;
  - `category_switches`: one row per switched category; a missing row means on;
  - `project_settings`: the noise reduction override.

  A project database of schema 1 (S0, S1) reads as a project without a template; any older schema
  reads without migrating and migrates on its first write.
- **A project's categories (D36, D83).** They are its template's current categories with its
  switches (`ProjectSwitches.Enabled`): a category added to the template starts on, a removed one
  is gone. When none of them is on, all are. After any change of which categories a template has
  (an edit, or Clipper's version of a built-in template), every project that uses it is tidied
  (`TidyProjects`): with none on before or after, its switches are cleared, so a category added
  later does not switch the others off again; otherwise the switches of categories that are gone
  go, so a category that comes back starts on. A project that cannot be written then is tidied
  when it is next opened. At least one category stays on (`project.last_category`). A project whose template was deleted
  (`ProjectTemplateDto.TemplateDeleted`) has no categories and chooses another template.
- **Choosing and changing a template (D82).** `SetProjectTemplate` serves a project without a
  template, one whose template was deleted, and a change to another one: the switches start
  over, so all the new template's categories are on. The same template changes nothing. A template
  without categories cannot be chosen (`template.empty`).
- **Processing settings.** Application settings keys:
  - noise reduction (on by default);
  - voice minimum similarity, 0.30–0.95 (0.65);
  - margin, 0.00–0.40 (0.10);
  - clip maximum seconds, 2–30 (10).

  `VoiceStrictness` defines the five steps of the scale in Contracts.
- **Suggested template.** Creating a project, or choosing a template for one, remembers it, and the
  next create proposes it while it exists and has categories; otherwise Game communication.
- **API.**
  - `/api/templates`, `/api/templates/{id}` with `/name`, `/categories`, `/categories/{cid}`,
    `/categories/{cid}/suggestion`, `/builtin-update/accept` and `/builtin-update/keep`;
  - `/api/categories/suggestions`;
  - `/api/projects/{id}/categories`, `/categories/{cid}`, `/categories/enable-all`, `/template`
    (choose or change) and `/audio`;
  - `/api/projects/suggested-template` and `/api/settings/processing`.

  `ProjectDto` carries the template's summary. Event: `templates.changed`, also when a project
  changes template. The texts of retired codes (publishing, drafts, the update) stay in the
  catalogs so older diagnostics still read.
- **Desktop.**
  - `CategoriesView` (31 A, D73): the chips across the whole width, with a name search and an
    «x» on each, and the editor below them: fields on the left, examples or, for a new category,
    the suggestions on the right. The right column scrolls as one page, with the wheel passed to
    the page wherever the pointer's own list cannot scroll further, and the editor fills the
    height the chips leave. The editor saves after a 600 ms pause and sends only the fields that
    changed, so a refused name never blocks the definition. Before «Usar», «Deshacer»,
    «Usar la de Clipper» or a removal replace a category's content, the editor saves what is
    pending and then saves nothing more (`FreezeAsync`, `Thaw` on failure or cancel). Removing a
    category asks first, naming how many projects stop looking for it (D83).
  - `ProjectSettingsView` is the «Ajustes del proyecto» tab (33 B), with «Cambiar plantilla»
    (`ChangeTemplateDialog`, D82) and, for a project without a template or whose template was
    deleted, a banner to choose one. The template update page (34 B) is gone (D83).
  - The create dialog and «Cambiar plantilla» show template cards (32 B, the `Clipper.TemplateCard`
    template), and the empty Projects page a template list (32 C).
  - Settings gains the «Procesado» group (35 B).
- **Off-screen renders.** `tools/ui-render` lays out the Desktop's real views in never-shown
  `HwndSource`s. They are bound to the real view models and a Host running in the same process,
  with isolated data, so screens are checked off-screen, without opening a window.

## 10. Sources and acquisition (slice S3)

What slice S3 built (D25, D76–D80):

- **Sources.** A project's sources live in its database (migration 3): `sources` (kind, name,
  origin, position, the source's hand-chosen language, the range) and `source_items` (one row per
  file). The origin, a path or a link, is provenance only. A file source has one item; a folder
  source has one item per video or audio file, with its path relative to the folder; a link has
  one item. Projects from S2 read with no sources and migrate on their first write, so S2's own
  reader refuses a project that S3 has written.
- **Identity by content (D80 point 3).** An item's identity is the SHA-256 of its decoded audio
  (48 kHz mono 16-bit samples), unique in the project. Before a local file is copied, the SHA-256
  of its bytes is compared with the files already there, so the very same file is not even
  decoded again. Inside a watched folder, a file whose original is gone from its old path keeps
  its row under the new name (moved or renamed). Another duplicate inside a folder stays as a
  hidden row (`Duplicate`) that points to its twin, so watching never adds it again, and goes on
  if the twin's source is removed; a file or link source that repeats audio is dropped. Either way
  the Desktop is told where the audio already is (`sources.duplicate`). A folder inside, or
  holding, another folder source is refused.
- **The audio copy (D76).** FFmpeg decodes the chosen audio track once (the first until S9; §15, D129), through
  `aresample=48000` and a mono downmix, into two outputs: the FLAC copy and the raw samples on its
  standard output. The Engine hashes those samples and keeps their loudness, one byte per 10 ms,
  for the waveform. Copies are staged in `work\sources\<item>` under the application data, and
  placed in the project's `sources\<audio hash>.flac` (and `.peaks`) in one step of the Engine's
  lock, so a rename or a library move never sees half of it. The work folder is emptied at every
  start; an item caught in the middle of a copy starts again.
- **Acquisition.** One worker, one file at a time, for the open project only (D40, D78): opening
  a project starts it, going back to the projects list or opening another project stops it, and
  the file being copied waits until the project is open again. States: `Waiting`, `Downloading`
  (links), `Copying`, `DetectingLanguage`, `WaitingForModels`, `Ready` and `Failed` with its code.
  - The worker changes only its own columns, on the row as it is at that moment, so a hand
    choice or a rename made during a copy is kept.
  - A failure stays in its file, and the file is not picked again for 30 s even when its failure
    could not be stored. A file still being written by another program waits 5 s. A full disk,
    whether FFmpeg, Windows or SQLite reports it, is a page condition (`source.disk_full`) that
    retries every 30 s. Files of a watched folder that cannot be reached wait for it.
  - Any failure inside the worker ends that run and schedules another, so it never stays stopped.
  - «Reintentar» sets a source's failed files waiting again, and copies again a file whose copy was
    deleted outside Clipper.
- **Language (D18, D80 point 5).** Up to five pieces of 30 s, centered on evenly spread points,
  are cut as 16 kHz mono WAV and sent to the inference process's `detect_language` operation
  (faster-whisper's `detect_language` with its VAD). A piece counts at 0.7 or more; the language
  is the one most counted pieces give. It is doubtful when no piece counts or when that language
  has under 75 % of the counted pieces (D81): one clear piece with nothing against it is enough.
  The mark is worked out from the stored counts each time sources are read, so files detected
  under an earlier rule follow the current one. Measured on the S1 excerpts: the first 30 s of the
  Russian Tarkov excerpt read English at 0.51, five pieces read Russian in 4 of 4 counted.
  Detection runs while the copy is still in the work folder; without the audio models a copied
  file waits (`WaitingForModels`) and is detected once they are installed. A hand choice, for the
  file or for the whole source, is never replaced by detection.
  - The inference process starts on the first request and stops after 3 minutes without one, so
    the transcription model does not keep GPU memory. Each request carries an id that the process
    echoes; a request that is cancelled or times out, or a reply with another id or another number
    of pieces, stops the process, so a late reply is never read as another file's language. Since
    S4 one supervisor serves every processing operation (§11).
  - The process reads the pieces with soundfile: faster-whisper 1.2.1's own decoder passes
    `metadata_errors` to `av.open`, which the pinned av 19.0.2 no longer accepts.
- **Links (D25, D77).** `yt-dlp -J` reads a link before it is added: `_type` playlist or
  multi_video, `is_live` or a live `live_status`, `has_drm`, and an extractor other than YouTube,
  Twitch VOD or Twitch clip are refused with their reason (`link.*`). A link outside YouTube or
  Twitch is refused before yt-dlp runs. The download takes `bestaudio/best` into the work folder,
  then the audio is copied like a file and the download deleted. yt-dlp always runs with
  `--ignore-config --no-cache-dir --no-cookies --no-cookies-from-browser --no-playlist --no-js-runtimes
  --js-runtimes deno:<pinned deno> --no-remote-components --ffmpeg-location <pinned ffmpeg>
  --use-extractors youtube,youtube:tab,twitch:vod,twitch:clips`, so no other extractor ever runs on
  a link («youtube:tab» recognizes playlists to refuse them). The user's proxy settings apply.
- **Tools (D77).** FFmpeg 9.0.2 (gyan's GPLv3 essentials build, the only Windows build with
  permanent versioned links), Deno 2.9.8 and yt-dlp 2026.10.26 are packages of the model catalog
  (group `tools`), downloaded first, before the engine, and verified like the models. Only
  ffmpeg.exe, ffprobe.exe and FFmpeg's license are extracted; the downloads are deleted once
  installed. The tools are not part of the engine check's fingerprint, so adding them did not
  check the engine again. `build_catalog.py --only` resolves just the named packages and keeps
  every other pin as it is. Installing over an installed part moves the old folder aside as a
  whole first: a tool in use keeps its folder complete and the install fails until it is retried.
- **yt-dlp's signed update (D77).** yt-dlp's own `-U` checks the file against the release's
  checksums but not their signature, so Clipper updates it itself: the latest release's
  SHA2-256SUMS must carry a valid OpenPGP signature (BouncyCastle) by yt-dlp's release key,
  embedded in the Engine with its fingerprint `AC0CBBE6848D6A873464AF4E57CF65933B5A7581`
  (checked against keys.openpgp.org and keyserver.ubuntu.com), and the new yt-dlp.exe must match
  its signed line before it replaces the old one. It runs at most once a day, before a link is
  read or downloaded, and after a failure at most once an hour, followed by one more attempt; never
  while a yt-dlp runs. A failed update is recorded and the installed yt-dlp stays.
- **Watched folders (D78, D80 point 7).** A `FileSystemWatcher` per folder source of the open
  project, with subfolders. A change is followed by a scan: a new file is added once its size and
  time stayed the same for the settle time (3 s) and it opens for reading. One scan per folder runs
  at a time, and the folder is listed outside the Engine's lock. Opening a project scans its
  folders first. A watcher's buffer overflow only scans again. A folder that cannot be reached is
  marked on its source and looked for every 30 s; when it comes back it is scanned again and its
  files that failed for it go on. Nothing is deleted on its own.
- **Files that left a watched folder (D235, 170 C).** A scan that listed the folder marks the files
  no longer at their place with the `gone_from_folder` item flag (`item_flags`, schema 5) and clears
  it for a file that is back, with «Mantener y no avisar más» (`gone_kept`); an unreachable folder
  never gets that far and an empty listing marks nothing. `excluded` leaves a file out of every use
  (the worker, preparation, extraction, recognition, the composer's inventory) while it stays listed
  and its copy, phrases and clips are kept; its row keeps the folder's scan from adding it again.
  `SourceItemDto` carries `gone`, `goneKept` and `excluded`, `SourceDto` the notice count
  (`goneNotice`). Removing files moves their copies aside, then in one transaction deletes the
  composed lines with a piece of theirs and their rows (foreign keys take the rest), sweeps the
  masters and recycles the copies after the Engine's lock is released. Their counts (phrases, clips,
  published clips, composed lines) come from one query over `json_each`, for a source of any kind.
- **A removed file stays out (D299).** A file removed while it is still in its folder would be new
  again at the next scan. The same transaction keeps its path in the project's settings
  (`removed_files:<source>`), and the scan skips the ones listed there. A path leaves the list when
  a scan that listed something no longer finds its file, so one that comes back is new, or with its
  source. A duplicated project keeps the list when it keeps the sources.
- **Removing a source (D80 point 8).** Its audio copies are moved aside in the project folder
  first; if one is in use, the ones moved go back and nothing is removed (`source.remove_blocked`).
  Then its rows go in one transaction, and the copies go to the Recycle Bin, or are deleted when
  they do not fit there.
- **API.**
  - `/api/projects/{id}/sources` (list, add), `/sources/{sid}` (remove), `/sources/{sid}/retry`,
    `/sources/{sid}/language`, `/sources/{sid}/range` and `/sources/items/{iid}/waveform`;
  - D235: `/sources/{sid}/items/keep`, `/items/exclude`, `/items/impact` and `/items/remove`, each with
    the item ids of a folder source;
  - `/api/projects/{id}/close` and `/api/links/check`.

  `ProjectDto` gains the source count. Events: `sources.changed`, `sources.progress` (per file,
  every 250 ms at most) and `sources.duplicate`.
- **Desktop.**
  - `SourcesView` (41 B) is the «Fuentes» tab, where a project with a template opens: one table,
    folders unfolding into their episodes, the language changed in the row, and the 41 sheet's
    page conditions. A project with no sources shows 42 C. Files and folders can be dropped on the
    tab, and Ctrl+V with a link opens the add dialog on it.
  - `AddSourceDialog` (42 A) checks a link 600 ms after typing stops.
  - The preview panel (43 A) draws the copy's loudness with the `Waveform` control (range edges
    to drag, a playhead, a click to move it), plays exact pieces of the copy decoded by the Host
    (§11, D89; WPF's `MediaPlayer` played it until my S4 check), and saves the range 450 ms
    after the last change.
  - The Models page and the first-start download show the tools as one row, «Herramientas».
  - A refresh updates the rows in place, so an open list or the focus stays. A language list
    commits its choice when it closes (a key on a closed list opens it), and a ✓ confirms a
    doubtful language in its row.
  - The preview closes when the tab or the page changes, and before a source is removed or the
    project renamed or deleted, so its open file never blocks them.
  - After the Host restarts, the open project is opened again; an open waits for the last close.
  - D235 (170 C): an unfolded folder has its filter, a check box per episode (Shift+click for a
    range, a select-all for what is shown) and the shared `RemoveSourceItemsDialog`; the web client
    has the same.
  - D299: every file has its bin (on the row under the pointer) and its «⋯», also on a right click,
    with keeping, excluding and removing it alone; on a selected file, the selection's actions too.
    The folder's «⋯» has the selection's actions and «Quitar la carpeta entera…», whose question
    counts what goes with it (not the composed lines that use its pieces, which stay, as they did).
    The number selected is beside the filter; 170 C's bar is gone. With «Repetidos», a selected copy
    that becomes the one that stays leaves the selection, so removing it always leaves one.

## 11. Preparation and voices (slice S4)

What slice S4 built (D13, D15, D85–D88). The numbers marked «measured» come from the fixture
measurement in `research/s4-voices/` (report in `.local/evidence/s4-20261119/measure/report.md`).

- **The inference supervisor.** `InferenceHost` owns the one inference process for language
  detection and preparation, one request at a time: it starts the process on the first request and
  again after it died, stops it after 3 minutes idle, and stops it after any request that is
  cancelled, times out, fails or gets a reply that does not fit, so a late reply is never read as
  another request's. Long requests send progress lines (`{"id", "progress"}`, no `ok`) before their
  reply. A change of graphics card starts a new process on the next request.
- **Inference operations.** `transcribe` returns a WAV's segments with their words and times
  (batched large-v3-turbo with its VAD, beam 5, no conditioning on earlier text, the prototype's
  settings); `embed` returns one L2-normalised SpeechBrain ECAPA fingerprint (192 floats, base64) per
  span. The process keeps one model in GPU memory at a time: asking for the other releases it.
  Measured on an RTX 5090: transcription 0.20 s and fingerprints 0.10 s per minute of audio; peaks of
  3.5 GiB and 0.8 GiB, 3.7 GiB with both loaded, so one at a time leaves room for the language model on
  an 8 GB card (not measured on such a card).
- **Preparation (D87 points 1, 2, 11).** One worker, one file at a time, for the open project only
  (D40), once a file is ready (S3). It copies the project's FLAC to `work\prepare\<item>` (emptied at
  every start), cuts the range (single files and links only) as 16 kHz mono WAV, transcribes it in the
  file's hand-chosen or detected language, splits each segment's words into phrases (a pause over
  0.45 s, a sentence end followed by at least 0.04 s, or a run over 8.5 s; 0.12–10 s kept), takes a
  fingerprint per phrase of at least 0.4 s and, for phrases over 3.5 s, of their first and last 1.8 s
  to mark mixed voices (cosine under 0.50). Phrase times are stored in the copy's time.
  - **Second pass (D312, §53).** What the transcription left without words is transcribed again without its VAD, and what passes the
    rules joins the phrases before the fingerprints.
  - **Identity.** A preparation records the hash of the audio, the range, the language, the
    transcription and voice model fingerprints and the pipeline version. A file whose stored identity
    differs is prepared again; moving the library or renaming a file changes none of them. Changing a
    range or a language cancels the file's running preparation and queues it again.
  - **Failures.** A failed file waits 2 s and is prepared once more, the process having been stopped
    with the failed request; the Voices tab names it meanwhile (sheet case 3) while that file exists and
    is not prepared. A second failure for the same identity stores it as failed (`voice.prepare_failed`)
    until «Reintentar», which S3's retry now also covers. A full disk waits 30 s without counting as a
    failure; a failure that cannot be stored, or comes before the file's identity is known, waits 30 s.
    A file waiting for its retry wakes the worker when its wait ends.
  - **Switching and changes.** A job registers itself only if its project is still the open one, so a
    switch either drops it or cancels it. A range or language change cancels the running file only when
    its identity changed. The project's audio copy is copied inside the Engine's lock, as S3's language
    detection does, so a rename never meets it half read.
- **Voice groups and samples (D87 point 3).** Phrases are grouped by average linkage on cosine
  distance, by the nearest-neighbour chain in O(n²) (the same groups as the full tree; above 4,000
  phrases an even subset is grouped and the rest join their nearest phrase). Groups merged up to 0.48
  (prototype) choose the samples: the best-supported group first, then the farthest; per group a
  central sample, a short one, then other styles, 12 s apart, 0.6–7 s, no mixed voices, at most three
  per group and 24 in all; the rest follow longest first, ten more when those run out. The order is stored as each
  phrase's sample rank. A group over 600 phrases is sampled evenly for this. «Muestras por asignar»
  shows 24 samples still to answer at a time across the files (the answered ones are listed with them, outside that count, D278), each
  file taking its turn in its own order, then reordered by what my answers know (below); one file's samples alone show when the file
  asks for voices.
- **Single-voice question (D85, D87 point 6).** The share of the speech held by the largest group,
  with groups merged up to 0.80, is stored with the preparation: measured 0.90–1.00 for single-voice
  files and 0.34–0.75 for mixed ones, where groups at 0.48 split one voice into 14–56. A file asks when
  that share is at least 0.85, nobody answered for it, the user did not decline, and the confirmed
  voices leave more than a quarter of its speech unrecognized. «Sí» stores an answer: every phrase of
  the file is that character's, with no reference. A character whose references resemble the file's
  centroid at least by its strictness is proposed by name.
- **Recognition (D86, D88).** Worked out from the stored fingerprints, never by running a model, and
  cached per project until a label, a voice, an answer, a preparation, a range, a language, a removal
  or Settings' strictness changes it, or the sources change (a signature of their files, states, names
  and languages). A phrase is, in order: its label's character (none for «No es de
  la lista» or «Varias voces»); its file's answered character; or, by fingerprint, the character whose
  reference centroid it resembles most when that cosine reaches the character's minimum and leads the
  next character, or the closest «No es de la lista» sample, by its margin. A «No es de la lista» said on
  a character's suggestion means only «not this character» (D237): it counts in that character's lead,
  when it is the likeliest, and in its automatic strictness, and in no other character's. Only characters with at
  least 3 references recognize. A phrase that is a character's likeliest and comes within 0.10 of its
  minimum without passing is doubtful (S5 sends such clips to review). No file asks for voices because
  of its unrecognized speech (D90); the Sources column still shows it when some character is
  recognized and more than a quarter of a file's speech is nobody's.
- **Between characters (D234).** Each phrase with a fingerprint also has a style (`VoiceStyle`, 36 values from 16 kHz audio:
  YIN pitch median, 10th and 90th percentile, range and jump in semitones over 100 Hz; voiced share; periodicity; spectral centroid,
  tilt and share above 3 kHz; 13 MFCC means and spreads; NaN when not measurable). A background thread below normal priority works
  them out for the open project (after each preparation, and once for phrases prepared before): per file, windows of at most ten
  minutes read by FFmpeg outside the Engine's lock (counted like a sample being played), each window stored in one transaction;
  a file whose copy cannot be read is left for the session with a warning in the diagnostics. Recognition then trains
  `VoiceClassifier` on the answered phrases with a style (references and «con ruido» for their character; «No es de la lista» from
  «Muestras por asignar» and answers for characters that cannot recognize count as none; a «No» on a suggestion is left out, D237):
  multinomial logistic regression, L2 with C 0.3, balanced classes, standardized inputs with missing values at the training median,
  L-BFGS; it is sure from a fixed probability of 0.80 (D237).
  It exists only with two recognizing characters with 8 answers each and 8 «No es de la lista» from at least two files. A phrase
  recognition leaves doubtful for its likeliest character becomes the classifier's character when the classifier is sure of one;
  nothing else changes (its «none» never rejects). The last four classifiers are kept by what they were trained on.
- **What my answers know (D278).** `NearestAnswers` compares a phrase nobody answered with my answers (references, «con ruido» and
  every «No», never «Varias voces»): the nearest names its voice when at least 0.5 alike; otherwise, when the nearest is at least 0.35
  alike, 4 of the 5 nearest that name the same voice. Measured on copies of two projects against each next answer: about 91 % right,
  where recognition's own doubt was right 31–64 % of the time. In «Muestras por asignar» (`PoolOrder`) each file's first 24 varied samples
  come first when my answers name no voice for them or a character with fewer than 3 references; then those they name a recognized
  character or a «No»; then the files' other phrases, as before. `VoiceSpread` keeps one voice from coming twice in a row (fingerprints
  0.5 alike, or one character named for both) while another can come between, holding at most 8 back. The answer for each sample is
  kept with the recognition; the order depends only on the samples before, so a longer read begins as a shorter one.
- **A voice I keep turning down (D279).** `NewVoiceGroups` groups every «No» with a fingerprint by average linkage at 0.5 on cosine
  (`VoiceGrouping`); a group with 3 «No» not set aside, in 2 files or more, is offered in `ProjectVoicesDto.NewVoices` (`NewVoiceDto`:
  an id from its first «No», all its «No», its files, its 6 most central phrases to hear, the characters on whose suggestions «No» was
  said, how many were «No es de la lista»). `NameNewVoice` turns those «No» into references of a new character (or of the one named) in
  one transaction (`ProjectStore.SetLabels`); `UndoNewVoice` puts them back as they were, and removes a character the naming created
  when nothing else is its (the last naming per character is kept in memory while Clipper runs); `SetAsideNewVoice` adds their phrase
  ids to the project setting `voices_new_aside`, kept with the voices when a project is duplicated. Routes:
  `POST /api/projects/{id}/voices/new/name`, `POST …/voices/{voiceId}/new/undo`, `POST …/voices/new/aside`. Both clients show the group
  under «Por confirmar» and its page (225 A2) with the moment's video of the phrase chosen (the Desktop's `MomentVideo`, the web's
  `NewVoicePanel`).
- **Suggestions (D90, D91).** A character's page suggests, first, up to 3 phrases nobody holds that come
  within 0.10 of its minimum, most alike first, leaving out a phrase my nearest answers name a «No» that counts against that character
  (on its suggestions, or in «Muestras por asignar» once it existed) or another character (D278); then 1 phrase already attributed to it, the least alike
  of a file, marked «Ya es de X». Never a labeled phrase, an unstable one or one of an
  answered file, except a «No es de la lista» phrase: it is suggested to a character unless it was
  rejected from that character's own suggestions, or, when marked in «Muestras por asignar», unless the
  character already existed then. «Es X» stores a reference; «No» stores «No es de la lista» with the
  character it was said for (`phrase_labels.voice_id`, read only for this), and «Deshacer» removes it;
  «No está claro» stores «Varias voces o no se entiende» (D91), and «Es X, con ruido» stores the label
  kind `Noisy` with the character (D92): the phrase is that character's for recognition, counts and
  the Sources column, but not a reference, so it never shapes the voice or the automatic strictness;
  S5 reads the mark to decide how such clips go out. Both have «Deshacer». The answers sit under the
  phrase, next to its play button (D92).
- **Near the name (D307).** While a character has fewer than 3 references (or its search is on by hand), its suggestions also bring what is said near the phrases that say its name, from the
  text and the fingerprints already prepared: nothing is transcribed or fingerprinted again, and no language model takes part.
  - *The name* (`SpokenName`): whole words, whatever the case, accents or hyphens (inside a word only in scripts without spaces). A character's own (`OwnName`) is the first word of its name said 10 times or more (`NameSaidEnough`), without fillers,
    titles, or an everyday word (one written in lower case more often than not: «Will»); with none, the word one letter away that is said 10 times more, written with a capital more often than not (`NameSpelling`); with none, the first
    word said at all, titles and everyday words last. My own names are looked for as written.
  - *Around each one* (`NearName.Cards`): up to 4 phrases before and 4 after, within 20 s, of 1 to 7 s, and not of the voice group that says the name. Names said within a minute are one moment.
  - *The voices* (`NearName.Voices`): up to 1,500 of those phrases, compared with each other and with 1,500 from anywhere; alike from 0.5 of cosine (`SameVoice`). The voice in the most moments, against how many there would be
    by how often it is heard anywhere, goes first; up to 3 voices take turns, each one's from different files first, then the phrases nearest the name whose voice does not come back. 24 cards at most.
  - *Left out:* what is answered or not a suggestion already, and another character's voice, or one I said «No» to, only from 0.5 of likeness: before a voice is confirmed, recognition gives its phrases to whoever it resembles a little.
  - *Kept* with the recognition (`Recognition.Named`), so it is worked out once until an answer, a source or a name changes. With one or two references, the suggestions by likeness go first.
  - *In both clients:* the switch, the names and «Cambiar» (`NameSearchPanel`, `NameSearch`), the phrase that says the name marked in «Este momento», and under the card in how many files or moments its voice comes back.
    `PUT /api/projects/{id}/voices/{vid}/named` sets the switch and the names; `VoiceDetailDto.Named` and `PhraseDto.Named` carry the rest.
    The deck's keys wait while a button or the field of the names has the keyboard, and get it back afterwards: in the Desktop, `VoicesView` itself can have it, since WPF takes it from what is switched off or gone.
  - *Limit:* a name whose ending changes with the sentence is only found in the forms given.
- **Strictness (D15, D88, D91).** A character without its own values follows the automatic strictness:
  `AutoStrictness.Minimum` takes each reference's cosine to the centroid of the others and every «No es
  de la lista» fingerprint's cosine to the whole centroid, and picks the minimum between 0.25 and 0.45
  (D88's scale), by hundredths, that maximizes the share of references passing minus the share of
  rejections passing (the higher on a tie); with no rejection, fewer than 2 references, no value that
  separates them at all, or fingerprints of another length, it is Settings' minimum. The margin
  is Settings'. It is worked out with the recognition, so every label and Settings' change moves it.
  «Fijarla a mano» stores own values on D88's scale (a custom minimum from 0.10 to 0.70); both null go
  back to automatic. Settings saved under the S2 scale move once to the step in the same place
  (`voice_scale` = 2). A count of what a strictness would recognize is computed without storing it.
- **The meter (D91, D93, D94, D315).** `VoiceDto.Learning`, how settled it is: recognition is also worked out without
  the project's last 5 answers (`Recognition.Previous`, built only when a character is recognized), and
  it is the share of the phrases recognition gives the character by itself now that it also gave it
  then (1 minus the changed over those now; references, «con ruido» and answered sources never change and
  are left out, and a phrase it already had and I confirmed did not change either, D314); null until the character was recognized before those
  answers («aprendiendo»). `VoiceDto.Security`, no longer shown (D314): of
  the phrases recognition decides by itself (no label, no answered file), those recognized as the
  character over those recognized or doubtful for it; 1 when none is left undecided. The Desktop shows
  «Tu avance con X», the bar of §55 (`VoiceDto.Progress`), with its percentage at the needle, green at its end once it is full (only the ends are named),
  pinned at the foot of the character's page outside the list that scrolls, with the
  character's state in the left panel, where the characters come first and «Por confirmar» below them (D250). In the page the suggestions
  come first and the references fold to one line until opened (D94).
- **Listening margins (D94).** `PhraseDto.PlayStartMs`/`PlayEndMs`: 0.10 s before the phrase and 0.25 s
  after it, never into the previous or next phrase of the file nor past its ends (measured: speech goes
  on past the stored end by 0.26 s at p90). The Desktop plays that window with a 30 ms fade in and
  out; the stored times stay.
- **Storage.** Project schema 5: `preparations` (identity, state, language, speech, largest share),
  `phrases` (span, text, quality, fingerprint, mixed mark, group, sample rank), `voices` (name unique
  without case, own strictness or null), `phrase_labels` (the user's confirmation with its own span,
  text and fingerprint, so a reference survives a file prepared again), `source_answers` and
  `item_flags` («No, hay más voces»; candidate s4's «No me interesa» may remain, unread since D90). All
  reference their file with cascading deletes, so a removed source takes its phrases, references and
  answers; removing a character takes its references and answers in one transaction and keeps the
  «No es de la lista» said on its suggestions, for no character. S3's reader refuses a project S4 has written.
  Schema 11 (D234) adds `phrases.style` and `phrase_labels.style` (36 floats each) and a partial index of the phrases still without one.
  Schema 14 (D307) adds `voices.named_on` (null while the search near the name is left to itself) and `voices.named_words` (my names; null, the character's own).
- **Characters.** Names are trimmed, 1–40 characters, without characters a file name cannot hold or a
  reserved device name (CON, NUL…), and unique in the project, since they name exported files (D26).
  «+ Otro personaje» and «Sí, todo es de X» with a new name create the character in the same
  transaction as the label or answer; with a character's name they use that character. A label whose
  phrase comes back in a new preparation takes its new fingerprint.
- **Graphics card (D87 point 10).** nvidia-smi reports every NVIDIA card with its UUID. With more than
  one compatible card the user chooses one (stored by UUID); the inference process gets
  `CUDA_VISIBLE_DEVICES=<uuid>` and llama-server `--device VulkanN`, found in its `--list-devices` by
  the card's name and its place among cards of that name. A chosen card that is no longer present, or
  is the only compatible one, is ignored; the name is matched exactly up to « (», so a «3070 Ti» is not
  a «3070». Choosing releases a loaded language model and stops the inference process if it is idle;
  a running one moves on its next request. Only parsing is tested: no PC with two compatible cards was
  available.
- **API.**
  - `/api/projects/{id}/voices` (read with `pool` and `item`, add), `/voices/{vid}` (read, remove),
    `/voices/{vid}/name`, `/voices/{vid}/named` (D307), `/voices/{vid}/strictness`, `/voices/{vid}/count`,
    `/phrases/{pid}/label`, `/sources/items/{iid}/answer`, `/sources/items/{iid}/decline-single`,
    and `/api/models/gpu` (`/sources/items/{iid}/dismiss` went with D90).
  - `SourceItemDto` gains the preparation state, percent and error, and the voices heard;
    `ModelsDto` gains every card and the chosen one. Events: `voices.changed` and
    `preparation.progress` (stage and percent, every 250 ms at most).
  - `/sources/items/{iid}/audio?start=&length=` (D89) returns a piece of the copy as raw 48 kHz mono
    16-bit samples, at most 30 s, empty past the end of the file (`source.audio_failed` when FFmpeg
    fails).
- **Listening (D89, D87 point 12).** Windows' FLAC decoder, behind WPF's `MediaPlayer`, lands seconds
  to tens of seconds away from a requested time in a long copy (the copies have no seek table) while
  reporting that time. The Engine therefore decodes each piece with FFmpeg's exact input seek, outside
  its lock, into memory; whole milliseconds are whole samples, so consecutive pieces join sample for
  sample. The Desktop's `PcmPlayer` plays them through Windows' wave output: a 4 s first piece, then
  15 s pieces fetched ahead, its position read from the device, its events posted to the UI thread.
  The Voices samples (from a phrase's start to its end) and the S3 preview (play, pause, a click on the
  waveform, the range's end) use it. Nothing is written to disk and no file is held open between pieces.
- **One sample at a time (N2, 165 B2, D224).** «Muestras por asignar» (the samples nobody answered, 10 more when they run out) and a
  character's suggestions are shown one card at a time, in both clients. The card's moment is on the left: `/sources/items/{iid}/moment?start=&end=`
  cuts the window from 3 s before to 3 s after the phrase (`MomentRules.ContextMs`, clamped to the file) from the **original** file (a folder's
  file or a file chosen on this PC; never the audio copy) with FFmpeg: input seek, the first picture stream that is not a cover image, the
  source's audio track, `libx264 -preset veryfast -crf 28` at most 640 px wide in yuv420p, AAC 128 kb/s stereo, `+faststart`. The MP4 goes to
  `work/moments` in the data folder, named by file, track, window and the original's size and time, so asking again is immediate; the newest
  24 stay (`MomentsKept`), one cut runs at a time. While a card is looked at, the client asks for the next one's (D306), and cancels that request when an answer changes which one is next, and a card's own when it is passed before its video is there; a cut already made is given without waiting for one under way, and a cut given up
  leaves a `.part.mp4` of its own name, which the next cut removes. ▶ pressed while a card's video is on its way, or while an answer is saved (then for the next card), is kept and plays it when it is there; the
  veil over a locked deck lets the mouse through, and what must wait is refused by its command. Leaving the tab closes the video, and entering it opens it again. The Desktop plays its path with WPF's `MediaPlayer` drawn through a `VideoDrawing` (`MomentPlayer`: a cut Windows refuses is opened again in a new player, where it was, and the card says so only at the third refusal, with Windows' code in the diagnostics; the next card closes it at once, so it never gets the refusal of the one before; closing puts WPF's player back at half volume and without scrubbing, so both are set again **before** each video is opened: scrubbing turned on with the video already open left ▶ stuck on the first picture for as long as the video lasted); the web
  client plays `/moment/video?start=&end=` (`video/mp4`, with ranges). It is shown paused at its start, with its first picture (the Desktop plays a muted instant and pauses at 0, with scrubbing on): «Reproducir», «Repetir la
  sugerencia/muestra», «Abrir en mi reproductor» (`/sources/items/{iid}/open-original`: the original, never a path from the request, opened
  with the system's program for it from its start). Without a video the card says why and «Reproducir» plays the audio copy:
  `voice.video_none` (an audio file), `voice.video_link` (a link keeps only its audio), `voice.video_missing` (moved, a drive not connected,
  or an upload of the web client, deleted once copied), `voice.video_failed`, or a player that cannot show H.264. On the right, «Este momento»
  is every phrase of the file's current preparation that overlaps the window, in time order. The window is 3 s each side of the phrase, and each edge that falls inside a phrase moves out to that phrase's start or end, with 150 ms of quiet that never reaches another phrase and at most 6 s further (`MomentRules`); the video is cut from the same window, so it plays exactly the phrases listed, none of them cut (`/moment/phrases`, `MomentPhrasesDto`), read
  again with every refresh. The card's phrase is a highlighted row of it with its answers numbered 1–n (keys 1–n); a character's suggestion offers its four quick answers first («Es X», «Es X, con ruido», «No está claro», «No»), then the project's other characters and «+ Otro personaje», and the moment's other rows offer the characters in that same order, the page's own first (D308), so a phrase of someone else in that moment becomes that character's reference from the card itself; the other phrases have ▶
  (the video from that phrase's start) and the samples' «¿Quién habla?». Every answer is a label through `/phrases/{pid}/label`, saved at
  once and shown at once; the shown answer stays until a load of the moment's phrases started after the Host stored it brings it back
  (each load is numbered), so a load already on its way never takes it back. An answer never changes the card: «Confirmar y siguiente» (Enter), enabled once the card has an answer, locks the deck, waits for the
  tab's refreshed list (and the character's suggestions, worked out again after the answers) and shows its first card not confirmed or
  skipped in this visit. «Saltar» (→) and «Anterior» (←, a history of 20) move without answering; «Hecho: … · Deshacer» clears the last
  confirmed card's answer and shows it again. Keys never act while a text field, a list or a slider has the keyboard.

## 12. Extraction, special sounds and the read-only Library (slice S5)

What slice S5 builds (D96–D106). The numbers marked «measured» come from the fixture measurement in
`research/s5-extraction/` ([report](../../crossvoice-clipper/reports/S5-MEASUREMENT-20261119.md)).

- **Preparation, version 2.** The pipeline version moves to `s5-prepare-1` and the sound model joins the
  models a preparation depends on, so every file is prepared again once; labels survive it, as S4 designed
  (they keep their own span, text and fingerprint). Three things are added to a preparation:
  - each phrase keeps its words with their times and probabilities (`phrases.words`, JSON, in
    milliseconds of the audio copy), which classification and cutting need;
  - after the fingerprints, the inference operation `sounds` runs AST over the prepared WAV in windows of
    2 s moved by 1 s, in batches of 32, and returns per window the four special-sound groups (the highest of
    each group's labels: laughter = Laughter, Baby laughter, Giggle, Snicker, Belly laugh, Chuckle; screams =
    Screaming, Battle cry; crying and whimpering = Crying, Baby cry, Whimper, Wail/moan, Groan; sighs and
    effort = Sigh, Grunt), speech, music (labels naming music) and effects (the prototype's list). They are
    stored per file (`sound_windows`, float32 rows), about 0.75 s per audio minute (measured);
  - a stage «Detectando sonidos» after «Analizando las voces» in the Sources tab.
- **Special sounds (D96, D102).** Worked out at extraction from the stored windows, never by running a
  model again: a run of windows whose best group reaches 0.15, anchored on its strongest wordless window,
  one where words with probability 0.5 or more cover at most a tenth of it (measured: windows with no
  transcribed words at 0.15 or more held a special sound in my check 16 of 16 times, windows with
  words 2 of 4); a run without such a window is speech. The sound is the stretch between the confident words
  around that window (at least 0.3 s, at most the duration limit around it) and its group the best group of
  the run's wordless windows. Its edges are clean when no word, however unsure, crosses them or ends or starts
  within 0.06 s outside them, so a sound against a word waits (`edges`). It maps to the project's active categories that take
  that group (D71): a `sound` category first, then a `speechOrSound` one, in template order; with none on,
  nothing is kept. Its character comes from context only: the answered character of a single-voice source
  (certain), or the recognized character of the phrases within 1.5 s before or after it when they agree
  (proposed). A voice fingerprint is never used (measured: chance with four characters).
- **The queue (D40, D98).** «Extraer» stores `extraction = started` in the project's settings; the worker
  then takes, one file at a time and only for the open project, every prepared file whose stored
  extraction does not match its current identity (the preparation's identity and `s5-extract-1`; later
  changes in Voces or in the categories do not extract a file again by themselves, README point 3), so a
  source prepared later joins by itself and is marked «nuevo» when it was added after «Extraer».
  «Extraer» needs a prepared file, a recognized character (by references or an answered source), the audio
  work ready and, with the real classifier, the active language model downloaded. Pause stores `paused`
  and stops the running file at once; what the language model already answered for it (in calls of 20 units for each request it answers at the same time, §52)
  is kept, also across a restart since S9 (§15), so resuming goes on from there (README point 2), and noise
  reduction and the masters run again. Cancel removes the setting and stops new files until «Extraer».
  Opening another project stops the job, and reopening resumes it the same way. «Liberar memoria» while the
  queue uses the language model pauses it, so the model is not loaded again by itself; activating another
  model or choosing another card starts the running file again, never failing it. The queue is woken when
  the audio work becomes ready. «Volver a extraer» extracts a file again from the start. A file whose
  extraction fails is tried once more after 2 s; a second failure stores it failed until «Reintentar» (S4's
  contract), on its row or, for every failed file at once, in the project banner (s8.3, D125). Each file goes through four stages shown in the Extraction tab (61 A): Preparar (S4's
  preparation and the sounds), Clasificar, Limpiar ruido and Publicar.
- **Units and classification (D101, D104).** A unit is a phrase of a recognized character (by label,
  answered source or recognition) or a phrase recognition finds doubtful for its likeliest character; a phrase
  that ends unfinished (a comma, colon or dash, or an English or Spanish function word) joins the very next
  phrase of the file when it is the same character's, starts within 1.5 s and the pair fits the duration
  limit; a phrase nobody holds in between keeps them apart. Phrases nobody holds give no clip. Units go to
  the active LLM (llama-server, loaded by the queue, kept while more files are on their way, being added,
  prepared or waiting to be tried again, and released when the queue pauses or ends) in batches of 5, with
  the previous and next phrase as context: temperature 0, thinking off, a strict JSON schema whose answer
  names the line first and then a category id or `none`, with the first and last word of the part that does
  it (the whole unit by default); an answer naming a category that was not offered is asked again. Since S9 (D130, §15) a
  line goes as its text and only a line of several sentences also as its numbered sentences; until S9 each word
  went with its number («0:Hello»). Either way the part the model gives is widened to whole sentences
  (`ExtractionRules.SnapToSentences`), because the model miscounts long lines: in my check of `s7`, 21
  of 45 clips stopped 1–3 words early. A category that can span several sentences (D114) is asked in a pass of
  its own, with units of consecutive phrases of the same character whose pauses are under 1 s (or an unfinished
  phrase within 1.5 s), within the duration limit (`ExtractionRules.SpanningUnits`); the other categories keep
  one sentence per unit. The offered categories are the project's active `speech`
  and `speechOrSound` categories whose text is complete, described by their English definition, examples
  and exclusions; a category whose text is only the user's own gets an English translation made once by the
  LLM and kept in the application database by the hash of its text (D104); when the LLM cannot translate it,
  the user's text is used and the translation is asked again for the next file. Every categorized part is then
  checked alone against its category's definition (`fits` true or false). An answer that does not fit the
  schema is asked again twice with the error; a batch that still fails is classified unit by unit, and a unit
  that fails keeps its phrase as a pending clip without category.
- **A language model that does not load (s8.1).** The queue remembers the failure for the model the file
  tried (`LlmFailure`, in memory) and pauses the project's queue once; the file stays due and is not failed,
  and later requests fail at once instead of starting llama-server again. A load cancelled by «Liberar
  memoria» or by closing Clipper is a cancellation, never a failure. Once a file is prepared and a character
  recognized, the Extraction tab's blocked banner says why, in red, with «Ir a Modelos»: `llmUnsupported`,
  `llmMemory` or `llmFailed`; `CanStart` stays true, because «Extraer» and «Reanudar» try the model again.
  Activating a model and a load that works clear it too, and the Models page gives the same reason
  (`LlmRuntimeDto.ErrorReason`). In my check of s8.1 a model the pinned llama.cpp could not read
  failed all 25 files, with 76 loads in 90 s.
- **Cutting.** A phrase is judged by its first word's start minus 0.10 s and its last word's end plus 0.25 s
  (D94's measured listening margins), never into the previous or next word: it is too long (`tooLong`) only when its words
  alone are over the duration limit (D19), and its edges are clean when no word of another part lies within 0.06 s of them.
  Where its clip starts and ends is found in the sound since D322 (§58). A special sound keeps its own stretch.
- **Controls and publication (D24, D102).** A speech clip publishes by itself when its voice is recognized
  (not doubtful; a doubtful character is stored as proposed), its category passed the verification, its edges are clean, its phrase's quality is at least
  −1.0 and its words' mean probability at least 0.65, it fits the limit, and it is clean of background or
  was cleaned with its voice still recognized. A special sound publishes by itself only from an answered
  single-voice source and for laughter or screams, with clean edges. Every other clip is pending with its
  reasons (`voice`, `category`, `edges`, `transcription`, `tooLong`, `background`, `uncategorized`,
  `soundWho`, `soundGroup`), shown in the Library as «Cómo se decidió».
  Since project schema 12 (D241) a clip also keeps the language model's own words: `clips.model_reason`, why it chose the category, and
  `clips.check_reason`, why its check confirmed it or not (`ClipDto.ModelReason`, `CheckReason`; null for clips classified before, sounds
  and composed lines). Reclassification replaces them; an edit keeps them while the category stays. The Library shows them under «Cómo se
  decidió», in English as the model wrote them, and filters doubtful clips by one reason (`Reasons` contains it).
- **Noise (D99, D103, D313).** Background is the highest music and effects score of the windows a clip covers
  (the prototype's thresholds: music 0.20, effects 0.30), and, with noise reduction on, a voice less than 20 dB over the clip's own noise (§54). With noise reduction on for the project, a clip
  with background or from a phrase marked «con ruido» is cut with 0.5 s of context at 48 kHz, cleaned by the
  inference operation `denoise` (MossFormer2_SE_48K, vendored code, about 3 % of the audio's duration on the
  RTX 5090, measured), trimmed, and its voice checked again with a new fingerprint against its character
  (S4's matcher), when the character has at least three references; a character known only by an answered
  source is not checked. Special sounds are never cleaned (the model is a speech enhancer). With noise
  reduction off, such a clip is pending (`background`).
- **Masters (D20).** Each clip is cut by FFmpeg's exact seek from the project's audio copy (or from its
  cleaned version) into `clips\<clip id>.wav` in the project folder: 48 kHz mono PCM16, a 10 ms fade at each
  end. Its SHA-256 is stored; masters never change in S5. Only the masters of the clips a file stores are
  written, each just before its row, so «Volver a extraer» never writes over a kept published clip's master,
  and a replaced pending clip that is not stored again loses its master.
- **Translation (D32).** After a file is stored, its clips' texts are translated into the interface language
  by the LLM in batches, when the source's language differs; a failed translation leaves the original and
  never stops the queue. Clips still without a translation in the interface language (a pause or failure
  during their translation, or another interface language since) are translated when the running queue has
  nothing else to do, each tried once per session and model; with Qwen 3.5 4B only into some languages (D296, §45); the Library shows only translations in the interface
  language.
- **Storage.** Project schema 6: `phrases.words`, `sound_windows`, `extractions` (identity, state, counts,
  error) and `clips` (span, kind, text, translation and its language, character, category, state, reasons,
  the classifying or detecting model, cleaned, master file, SHA-256, phrase ids, date). Clips go with their
  file (cascade); removing a character leaves its clips without character, pending. The application database
  gains `category_translations` (D104). S4's reader refuses a project S5 has written.
- **API.** `/api/projects/{id}/extraction` (read) with `/start`, `/pause`, `/resume`, `/cancel`, `/retry-failed`
  (s8.3: every failed file back in the queue, as its row's «Reintentar» does; extracted files untouched), and
  `/sources/items/{iid}/reextract` (replaces a file's pending clips and keeps the published ones);
  `/api/projects/{id}/extraction/items/{iid}/console` (a file's «Modelo local» box: the model's activity and its
  latest finished responses, up to 60 per file, kept across a restart while the file is not stored, S9);
  `/api/projects/{id}/clips` (every clip with its names and the filters' options; the Desktop filters by state,
  character, category and kind) and `/clips/{cid}/audio?start=&length=` (raw 48 kHz mono 16-bit samples read
  straight from the master WAV, at most 30 s, like S4's source audio). Events: `extraction.changed`,
  `extraction.progress` (stage and percent, every 250 ms at most), `extraction.console` (a box changed) and
  `clips.changed`.
- **Desktop.** The Extraction tab (61 A): the «before Extraer» panel, four totals (counted from the clips as
  they are now) and one row per file with its stages, «Reintentar» on a failed file and «Volver a extraer» on
  an extracted one; Pause, Resume and Cancel in the project banner, and «Reintentar las N fuentes» there when a
  finished extraction has failed files (s8.3, D125); the time left is estimated at about 75 s
  per minute of speech (measured live on the RTX 5090 with Qwen 3.5 4B). Names get room for the part that
  tells a series' files apart, with the whole name on hover; only one file is prepared at a time, so the
  others say «En cola para preparar». The row of the file being extracted opens a «Modelo local» box (the
  prototype's model console, chosen in my check of `s5`): the model's activity (loading,
  classifying, checking the categories, translating) and each finished response as it came, a classification
  of group n of N or a check, each line's fragment, category or «ninguna», the model's literal reason (in
  English) and, for checks, whether it fits the definition; an answer asked again shows as such. A click
  closes it, and the next files keep it closed until it is opened again; a finished file closes its box and
  can open it again while the Clipper runs. The totals read «Clips publicados» (passed every control) and
  «Clips por revisar» (waiting in the Library). The Library tab (62 A): filters by state,
  character, category and kind, the clips table and the chosen clip's detail with «Cómo se decidió» (a clip whose
  category left the template shows «Categoría retirada»); clips
  play through S4's `PcmPlayer`. The grey «Revisión» tab goes (D106).

## 13. Editing in the Library (slice S7)

What slice S7 builds (D106, D108–D112), on S5's Library (§12). The behavior is the sixteen points of the
[S7 mockups](../../design/s7-library-editing-20261119/README.md) (D112); screen 71 A (D111).

- **States.** A clip is `Published`, `Pending` or `Rejected` (D108). A clip the user approved or edited is
  `Published` and marked `reviewed`; a rejected clip is `Rejected` and `reviewed`; «Recuperar» makes it
  `Pending` and not reviewed again. A pending clip is never reviewed: its edits are a draft in the Desktop
  until «Aprobar» (or «Rechazar») stores them. Approving or editing clears the clip's reasons (the user's
  decision replaces the automatic one); a rejected clip keeps them.
- **One save per decision.** `POST /api/projects/{id}/clips/{cid}/save` carries the draft: the edges (start
  and end in milliseconds of the audio copy), the cut marks, each fragment's character and category, the next
  clip to join, and whether to publish. The Engine checks it (edges inside the source, every fragment at least
  0.12 s and within the duration limit, D19; the joined clip is the next of the same file and kind, starts at
  most 1.5 s after the end and has the same character; publishing needs a character and an active category
  that fits the kind on every fragment) and applies it in one transaction: the old rows go to the edit
  history, the new ones are stored. A save that changes only the character, category or state updates the row
  in place; a save that does not change the audio keeps the clip's text, phrases and translation. `reject`,
  `recover` and `undo` are their own calls; «Rechazar» rejects the clip as it is stored, so a draft is dropped.
- **Audio.** A save that changes the audio cuts each fragment again from the project's audio copy (D76) with
  the 10 ms fades (§12); a clip that was cleaned is cut with 0.5 s of context, cleaned by `denoise` and
  trimmed, as at extraction (D103), on the graphics card. Its id comes from its new span (`ExtractionRules.ClipId`), so the master file is new. Texts come from
  the words of the file that fall inside each fragment (`phrases.words`, so a clip lengthened into its context
  gains the words there); a special sound keeps no text. A text that did not change keeps its translation and a
  join puts both translations together; any other translation is cleared and made by the queue's idle
  translation (§12) the next time the queue runs, so an edit never loads the language model by itself. The audio
  work must be ready, as for extraction (`models.not_ready` otherwise). Measured on a copy of my project
  (707 clips): a trim of an uncleaned clip about 130 ms; of a cleaned one 3.3 s the first time (the inference
  process starts) and about 0.2 s afterwards. Measured again on 2026-12-22 on a copy of another project (40 cleaned
  clips): the cut, the cleaning and the trim take about 0.3 s together, and the seconds before them are the inference
  process starting with PyTorch and the cleaning model (2.5 s, 11 s when PyTorch's files are not in the PC's memory).
  So the cleaning is made ready while I look at a cleaned clip (D281): when the editor shows one
  (not rejected, not composed), the client calls `POST /clips/cleaning`, and the Engine loads the cleaning model and
  runs it once on a second of test audio (`warm` in the inference process; that first pass also sets up the card's
  kernels), unless the queue or a preparation is running or another request holds the process
  (`InferenceHost.RequestIfIdleAsync`), so it never waits behind nor interrupts their work. Each clip shown puts off
  the process's release (§12) while I review; the model holds about 0.25 GB of the card (its peak in the engine
  check) besides PyTorch's own. A failure is left for the save to report.
- **History and undo (D112 point 10).** Each stored decision is one row of `clip_edits` (per file, cascading
  with it): its kind, the full rows it replaced (JSON) and the ids it produced. Replaced masters move to
  `clips\history\<edit>\`. «Deshacer» on a clip undoes the latest edit that produced it: its products go
  (rows and masters) and the replaced rows and masters come back; it is refused, with a typed error, when one of
  those products was edited again later, or when a clip made since by an extraction holds the same words. History
  survives restarts and is kept 7 days (D127, §15). The masters sweep (§12) only looks at `clips\*.wav`;
  it also removes the history folders of edits that no longer exist (a removed source), and a file's extraction
  drops the history of the pending clips it replaces (a recovered clip extracted again starts with nothing to
  undo).
- **Extraction keeps what the user decided (D108, D112 point 9).** A file's extraction replaces only its
  pending clips; published and rejected ones stay, and a new clip that overlaps a kept one by more than half is
  not stored, so a rejected clip never comes back.
- **The whole Library again (D109).** `POST /clips/reextract` with `keepReviewed`: it deletes every clip
  that is not reviewed (or every clip and the history, with `keepReviewed: false`), keeps every edit a remaining
  clip can still be undone through (the whole chain back, through splits and joins), removes the masters,
  clears every extraction record and starts the queue (`extraction = started`), which extracts every file again
  with the active model. The counts the confirmation shows come from the Library's data. The active language
  model is loaded first (s8.1, `IClipClassifier.PrepareAsync`), with «Cargando el modelo de lenguaje…» in the
  dialog: one that cannot load refuses the request with its reason, shown in the dialog, and nothing is deleted
  (in my check a whole Library was emptied with a model that could not load).
- **One character's part of the Library again (D226).** The same call with `voiceId` (only with `keepReviewed`; «Borrar todo» is for
  every character) deletes nothing up front: every file extracted as it is now gets its extraction record cleared and an entry in the
  project setting `reextract_scope` (the file's extraction identity and the characters asked, so a restart goes on and a file prepared
  again since is extracted whole), and the queue runs as usual, with its rows, pause, cancel and time worked. Such a file is extracted by
  the same pipeline with a phrase filter: the phrases recognition gives that character now (sure or doubtful) plus every phrase of an
  automatic clip (not reviewed) that is that character's, said or proposed, or that holds a phrase already taken, until nothing is added;
  every other phrase counts as nobody's, so it gives no unit while its words still guard the edges. Special sounds whose character is not
  one asked are left out. The store replaces exactly the file's automatic clips of the scope (published by themselves or pending) and keeps
  every other clip, so other characters, reviewed clips and composed lines stay; a character added while the file runs starts it again.
  «Volver a extraer» on a file, and the whole Library, drop its entry. The time left counts only the asked characters' speech.
- **Only cut again (D322).** The same call with `onlyCut`, for every character or one: §58.
- **Reclassification (D22, D70, D83).** A pending, unreviewed speech clip is due when the model that
  classified it is not the active language model, or when the text of its category changed since: each clip
  now stores the hash of its category's text at classification (`category_hash`; clips from S5 have none and
  are only marked by model). `POST /clips/reclassify` stores `reclassify = requested` in the project's
  settings; the extraction worker takes it when no file is due, loads the language model as the queue does,
  classifies each due clip's words alone (batches of 5, with the previous and next phrase, the check as in
  §12), keeps its edges and character, and decides again: the category reasons follow the new answer and the
  other reasons stay; a clip that now passes every control publishes (D112 point 12); «none» leaves it pending
  without category. Progress goes with the Library's data (done and total), and `clips.changed` after each
  batch. Only the open project is reclassified, like extraction (D40).
- **Storage.** Project schema 7: `clips.reviewed`, `clips.category_hash`, the `Rejected` state, and
  `clip_edits`. An S5 reader refuses a project S7 has written. Reading one clip's master looks the clip up by
  its id instead of reading every clip (I noticed the prototype was slow from one clip to the next):
  0.4 ms instead of 3 ms per piece on my 707 clips.
- **API.** `/api/projects/{id}/clips` gains each clip's `reviewed`, `due` (reclassification) and undo steps,
  the counts of rejected and due clips, the reclassification's progress, the project's characters and the
  active categories with their kind (the editor's choices). New calls: `/clips/{cid}/save`,
  `/clips/{cid}/reject`, `/clips/{cid}/recover`, `/clips/{cid}/undo`, `/clips/reclassify` and
  `/clips/reextract`; each save returns the clips it produced so the Desktop shows them at once. A decision that keeps the same clips
  (approve, reject, recover, the undo of one of them) answers only those clips with the whole Library's counters and choices
  (`partial`), and the client puts them in place; a split or a join answers the whole Library (D231). Every Library read and every
  `clips.changed` carries a revision, so a client already holding a change does not read the Library again for it. Context audio
  is S4's `/sources/items/{iid}/audio` (FFmpeg's exact decode of the copy, at most 30 s a piece). `ProjectDto`
  gains the number of voices.
- **Desktop (71 A).** A divider between the table and the editor drags both ways, each panel with a minimum
  width, and its position is kept (D113). The Library's right panel is the editor: S3's `Waveform`, extended with the context
  around the clip, the original edges as dashed lines, cut marks and a joined clip; «Clip / Con contexto»;
  «‹» and «›» (5 s more per side, up to 30 s); Escuchar (the clip, or from the playhead with context), Stop,
  «Dividir aquí», «Unir con el siguiente» (disabled with its reason), «Deshacer (n)» (with a draft, «Deshacer»
  drops the draft first); the character and
  category, or one row per fragment; «Cómo se decidió» in one line («Revisado por ti» for a reviewed clip); and
  «Aprobar y siguiente», «Saltar» and «Rechazar», or «Guardar cambios» on a published clip and «Recuperar» on a
  rejected one. A failed save shows its error at the action with «Reintentar» and «Descartar los cambios»;
  leaving a clip, the tab or the Clipper with a draft asks whether to discard it. The filters gain
  «Rechazados» and a search over the text and translation (client side, ignoring case and accents); the
  reclassification notice and «⋯» → «Reclasificar los pendientes…» and «Volver a extraer toda la Biblioteca…»
  (D109's dialog). Moving between clips stays fast: the master's waveform is read straight from its WAV and
  cached, the next clips' waveforms are read ahead, context is decoded only when shown, and a save applies the
  clips it returns without waiting for a refresh. Measured through the pipe on my 707 clips: choosing a
  clip about 2 ms, the Library about 33 ms, 13 s of context 38 ms, approving 80 ms, undoing 51 ms. «Escuchar» starts
  where the playhead is drawn: where a click on the waveform put it, or the trim's start (D280). It
  plays the master while the clip is as stored, from the playhead; with a draft or with context it plays the audio
  copy from the playhead to the clip's end, or to the end of what is shown when the playhead is past the clip. When
  it ends or is stopped, the playhead goes back to the trim's start, where the next «Escuchar» starts unless a click
  puts it elsewhere; «Dividir aquí» cuts at the playhead, so a cut after listening needs a click again. A press on a trim
  edge or a cut mark (within 9 px of it) moves it only once the pointer has moved 4 px, Windows' own drag distance, in
  both clients; let go before that, it is a click that puts the playhead on that edge or mark, so a click on the start
  edge puts it exactly at the trim's start, and nothing is trimmed. The playhead
  goes with the edges: at the clip's start it stays at the start when that edge moves, and one that an edge leaves
  outside goes back to the start; one put outside on purpose, to hear the context, stays until it is played. An end
  moved while the clip sounds is where it stops. A cleaned clip's draft and context are heard as its save will clean
  them (D281; a clip is cleaned when it or the clip joined to it was): the client asks once for the
  whole stretch from the playhead, `GET …/sources/items/{iid}/audio?clean=true`, up to two minutes in one piece, and
  plays it in the player's pieces, so no seam between two cleanings is heard; the Engine cuts and cleans it with the
  save's own steps (`CutMasterAsync`: 0.5 s more on each side, `denoise`, the stretch trimmed with the master's 10 ms
  fades). Heard from the trim's start, where the playhead goes after each play, the clip is the master its save writes,
  sample for sample (measured); from elsewhere its cleaning starts half a second before that point, so it is nearly the
  same, and a split is saved as fragments cleaned one by one. `denoise` cleans up
  to 32 s in one pass, as before, so every clip is cleaned as at extraction; longer audio in 32 s windows that
  overlap by 1 s, crossfaded there. A clip that was not cleaned is heard from the copy as it is, as it is saved; the
  waveform still shows the copy as it is. The Composer's «Con contexto» only draws its waveform, and its ▶ plays the
  montage, cleaned as it is stored (D222). The table drops 62 A's source and duration columns, which move to the editor's heading (71 A). Switching tabs keeps a
  draft; leaving the project or closing the Clipper with one asks first. The divider's position is kept in
  `desktop.json` in the data folder. The Extraction list scrolls to keep the running file in view until the user
  scrolls it, and the Projects card counts voices.

## 14. Exports (slice S8)

What slice S8 builds (D17, D26, D29, D30, D45–D48, D116–D121), checked first against Overlay's import in the
[contract check](../../crossvoice-clipper/reports/S8-CVO-CONTRACT-20261120.md). Screens 81 B and 82 B (D120) with
the sixteen behavior points of the [S8 mockups](../../design/s8-exports-20261120/README.md), points 3 and 4 changed
(D121).

- **Profiles (D17, D29).** Application table `export_profiles` (application schema 7): id, name, built in, target
  (`AudioFolder` or `Cvo`), format, bitrate (null when lossless), sample rate, position, last use. The Engine writes
  the four built-in profiles at every start (`overlay`, `wav-48`, `flac`, `opus-ogg`), keeping their last use; they
  are never edited or deleted (`export.profile_read_only`). A profile of the user's own has a name of 1–40 characters
  whose folder name no other profile uses, one of six formats (WAV, FLAC, Opus, MP3, OGG Vorbis, AAC in `.m4a`), a
  bitrate of 32–320 kbps for the lossy ones, and 48 or 44.1 kHz; Opus is always 48 kHz, and a `.cvo` profile always
  encodes Overlay's Opus; a name Windows reserves for devices (CON, NUL…) is refused. Exports are always mono, like the
  masters.
- **Encoding (D45).** `IExportEncoder`; the real one runs the store's FFmpeg (D77) with up to 24 clips per process:
  one FFmpeg reads the masters and writes each output with its own options. Opus is `libopus` at 96 kbps, VBR,
  complexity 10, 20 ms frames, the `audio` application, 48 kHz, written as Ogg Opus (`.opus`, as Overlay reads it):
  Overlay's own conversion parameters (Concentus in Overlay). WAV at 48 kHz is the master itself (a copy) unless the project levels its clips (D251, §33), FLAC is
  level 5. An encoding key (format, bitrate, rate) is stored with each exported file, so a changed profile writes its
  files again.
- **Names (D26, D119).** `ExportNames`: the character's and category's words joined, each word after the first in
  capitals, accents dropped (`Señor Ñu` → `SenorNu`, `No ammo` → `NoAmmo`), Latin letters without a decomposition
  mapped (ø, æ, ß, ł…), other letters dropped; a name with nothing left is its position (`Character3`, `Category5`, D121
  point 8), and two characters or categories whose joined names are the same get their positions too (`SenorNu2`,
  `SenorNu3`), so no two share a name in a folder. The clip's own text in lowercase ASCII words joined by `_`, cut at a
  whole word within 80 characters; a special sound has no text.
  A profile's folder is its name with characters a file name cannot hold turned into spaces (`Opus / OGG` →
  `Opus OGG`).
- **The export folder (D117).** Setting `export_folder`; while unset, `Documents\CrossVoice Clipper\Exportaciones`
  (`Exports` in English), stored by the first export so a later change of language does not move it. It cannot be the
  library or inside it (`export.folder_in_library`); a folder that holds the library is fine. An export goes
  to `<export folder>\<project folder>\<profile folder>`; a `.cvo` is `<character>.cvo` there. Changing the folder
  moves nothing.
- **The plan.** Shared by the preview and the export, under the Engine's lock. Only published clips with a character
  and a category switched on in the project go (D24, D108); pending clips and published clips of a category switched
  off or retired are counted apart. Clips are taken in source order (source, file, start). Per destination folder
  (its normalized path), project table `export_files` keeps each exported clip's number, file, master hash, encoding,
  written file's hash and catalog entry; `export_numbers` keeps the highest number ever given per character and
  category (project schema 8, with the history table `exports`). A clip keeps its own number; a clip edited in the
  Library inherits the number of the clip it came from, following S7's `clip_edits` back (the first product of a
  save, same character and category); a new clip takes the next number, so a number is never given to another clip.
  A file is new, written again (its name, master or encoding changed, or it is missing or changed on disk) or the
  same. Records of characters that still exist, outside the export, whose clip the export does not write are kept as
  they are; every other record not claimed leaves (a clip given to another character, a removed character). A leaving
  file goes when its hash is still the one Clipper wrote; otherwise it stays and is counted as changed outside Clipper.
  Hashes are cached by path, size and time, so a preview does not read every file while the Library changes. A file
  name this export needs that a kept record already uses blocks the export («names»).
- **An audio folder (D30, D48, D118).** Temporary files a stopped export left (`.<name>.clipper-tmp`) are swept; a
  file Clipper did not write with the name a clip needs stops the export before anything changes
  (`export.name_taken`). Every file the export will replace, rename or recycle, and both catalogs, must be free: a
  catalog open in Excel or a clip open in a player stops it with `export.file_in_use`, checked before encoding and again
  before the first move. New and changed files are written as `.<name>.clipper-tmp`. Then a journal of the files being
  put in place is stored in the project (`export_journal:<folder>`); a recorded file of a clip still exported that the
  user changed goes to the Recycle Bin first; the temporary files are moved into place, the catalog is written
  (temporary file, then move), and the files that go, checked again against Clipper's hash, are sent to the Recycle Bin
  in one operation (`IRecycleBin.RecycleFiles`), or deleted on a volume without one, since they are copies Clipper can
  write again (a failure there is logged and never fails the export). The journal is cleared with the export's
  record. A cancel or a failure before the first move leaves the folder as it was; a failure after it is
  `export.incomplete`, and the next export finishes the folder, since the journal marks the files already in place as
  Clipper's. FFmpeg is killed on a cancel and waited for, so its outputs can be deleted; only temporary files are
  deleted in the user's folders, folders only inside `data\work\export`.
- **The catalog (D30, D48, D121 point 13).** `catalog.json`: `format` `crossvoice-clipper-catalog`, `version` 1, the
  project, the profile, the audio encoding, the export time and one entry per file (clip id, file, character,
  category, number, kind, text, translation in the interface language with its language, source — the file, or the
  link of a link source —, start, end and duration in seconds of the source, approval `person` or `system`, the
  classifying model, the clip's date and the file's SHA-256). `catalog.csv` has the same columns, UTF-8 with a byte
  order mark, «;» and a decimal comma with the interface in Spanish, «,» and a point in English; a value Excel would read
  as a formula (starting with `-`, `=`, `+` or `@`) keeps an apostrophe in front.
- **A `.cvo` (D23, D27, D46, D116, D121).** One character on one page named after it, in a Profile named
  «Character · Project». Every category switched on in the project becomes a Voiceline in template order, also one
  with no published clip of the character, which stays empty to be filled in Overlay; its clips are the variants,
  named after their file name without extension, random selection, gain 1. Clips longer than Overlay's Gameplay limit go in
  too: Overlay's import leaves the Profile in review until they are trimmed. That limit was 10 s when S8 was built and is 10
  minutes since Overlay's C6-APO01 (D167), so «Quedan fuera» counts clips over 10 minutes, which no clip reaches (D19). `CvoWriter` writes what Overlay's current import reads:
  a non-solid 7z with LZMA2 (dictionary 1 MiB) and an uncompressed header, written with SharpCompress 0.50.5, the
  library and settings Overlay writes with (D51 forbids Overlay's code, not its libraries); `manifest.json` format 7
  with Profile format 8, every member (`path`, `length`, uppercase `sha256`, `required`, `role`), no entry for itself;
  `profile.json` format 8 with every member Overlay's codec requires, at a new Profile's defaults (processing, Overlay's
  default appearance with Noto Sans and the Classic style selected, `cover: null` (or the project's cover, D254, §34), behavior `AlwaysVisible`, no
  shortcuts, description, trims or tactical keys, since a description would need manifest 8); each variant as
  `audio/<asset id>.opus`. The package is read back and every entry's length and hash checked; then the previous `.cvo`
  is set aside, the new one moved into place (the old one put back if that fails), and the old one goes to the Recycle
  Bin. Opus files are encoded in `data\work\export`, deleted afterwards.
- **Running.** One export at a time in the Host, in the background (`exports.changed`, `exports.progress` at most
  every 150 ms); it does not stop extraction. Any failure ends it as failed with a typed code (`export.failed` for an
  unexpected one, `export.tools_missing` without FFmpeg) and frees the next export. A project remembers its last profile and character (`export_profile`,
  `export_voice`). The run's result stays in memory per project while the Host runs; the history is stored. The Host
  cancels a running export when it stops.
- **API.** `/api/exports/profiles` (GET, POST), `/api/exports/profiles/{id}` (PUT, DELETE), `/api/exports/folder`
  (GET, PUT), `/api/projects/{id}/export` (state), `/export/preview`, `/export/start` and `/export/cancel`. New error
  codes `export.*`.
- **Desktop.** «Exportación» in the side navigation opens the profiles table (82 B) with its dialog (name, target,
  format cards, quality, rate, the fixed names and catalog); the project's «Exportación» tab, after «Biblioteca»
  (81 B): the profiles as cards, the character (or every character for a folder), the destination with «Cambiar»
  (the global setting), on the right the Overlay page a `.cvo` creates (Overlay's Classic colors) or what changes in a
  folder, what stays out or empty, the export's progress with «Cancelar», its result with «Abrir la carpeta» and
  «Copiar ruta», a failure at the action with «Reintentar», and the previous exports. Ajustes gains the export folder
  with «Abrir» and «Cambiar…».
- **Checked against Overlay.** `research/s8-exports/OverlayImportCheck` loads the installed Overlay's own DLLs
  (read-only, by reflection) and runs the steps its Desktop import runs before staging a Profile: the container, the
  manifest version, `InspectRequired` for Profile 8 and the Opus decoding of every entry. My Squire Boy export
  passes it, and so does a `.cvo` of a copy of my Mandalorian project (72 variants, 31 Voicelines, 10 empty).
  The candidate review that follows in Overlay, and the import by hand, are not covered by it.
- **Reviewed.** A review of the S8 code found 13 issues (a clip given to another character broke the
  export's record, a failure after the first move left a folder blocked, an unexpected exception left the Engine
  «exporting», names that collide or have no Latin letters, previews hashing every file under the Engine's lock, and
  smaller ones); all are fixed as described above, each with a test.

## 15. Robustness, retention and performance (slice S9)

What slice S9 builds (D127–D131), from the [S9 audit](../../crossvoice-clipper/reports/S9-AUDIT-20261207.md); screen 91 A and sheets 92
and 93 of the [S9 mockups](../../design/s9-robustness-20261207/README.md).

- **Retention at a project's open** (`ClipperEngine.Retention.cs`, inside the Engine's lock, before its workers start). Edits older than
  7 days go with their `clips\history\<edit>\` folder (D127): the clip stays as it is and can no longer be undone that far. Then masters,
  history folders and audio copies (`sources\*.flac` and `.peaks`) that no row names go, and `.removed-*` folders a source removal left
  are recycled or deleted (D80 point 8), after the copies a row still names are moved back (a removal whose rows could not be
  deleted also moves them back at once). A database whose free pages are at least 16 MB and a quarter of the file is rewritten
  (`VACUUM`). Every sweep reads the database first and removes nothing when it cannot; a failure is recorded (`retention.failed`) and the
  open goes on. A project keeps its latest 20 exports.
- **Retention elsewhere.** Once per library root and run, a permanent delete cut short (`<name>.deleting-` and eight hexadecimal
  characters, exactly as Clipper names it) is finished in the background and a project caught in a case-only rename (`.renaming-`, the
  same way) gets its folder's name back (`project.restored`); a folder the user named with such a word is neither. At start, off the constructor and
  before any provisioning, the model store loses `*.old-*` and `*.staging` folders, imported-model folders that were never registered
  that hold a `.tmp` (a copy cut short; one without it may be the only copy of a model and is only recorded), `.tmp` copies in
  registered ones, the archives of installed packages (tools at once, the engine's once its check passed), partial downloads of
  files the catalog no longer has, and verification notes without their file. A day's diagnostics file stops at 10 MB with one
  `diagnostics.day_full` line; the tool logs in `diagnostics\models` are set aside as `.old` past 4 MB. yt-dlp runs with `--no-cache-dir`.
- **An interrupted library move.** Before anything moves, `library-move.json` in the data folder records the two folders, whether the
  move copies, and the projects. At the next start the stored root says how far it got: before the switch, projects already moved go back
  (one drive) or the copies made so far are deleted while their originals are intact (across drives); after it, the old copies are
  removed. Moves back happen before anything reads the library; deletes, which can be many gigabytes, run in the background. The
  Projects page says so once, when something was done (`LibraryDto.Recovery`, «Entendido» → `POST /api/library/recovery/dismiss`). A
  folder that cannot be reached, or a step that fails, keeps the journal for the next start; nothing here stops the Host from starting.
  A move uses the folders' rename only when both paths share a volume and a root (Windows refuses other renames), and copies otherwise.
- **Volume identity.** `Folders.SameVolume` compares the volume GUID of each folder's final path (or its nearest existing parent), so a
  volume mounted in a folder, a junction to another drive and a subst drive are told apart; when either cannot be told, a move copies.
  Free space is the real volume's (`GetDiskFreeSpaceEx`).
- **The Recycle Bin without Windows' prompt.** `WindowsRecycleBin` uses the shell's `IFileOperation` with no interface at all, on a thread
  of its own in a single-threaded apartment. Before each item is deleted, a progress sink cancels any item Windows would delete
  permanently (no `TSF_DELETE_RECYCLE_IF_POSSIBLE`), which is `recycle_bin.unavailable`: a project then offers its explicit permanent delete
  (D58, remembered for the run, so the dialog asks for it), and source copies and earlier export files, which Clipper can write again, are
  deleted. Live: a temporary folder went to the Recycle Bin and one on `\\localhost\c$` was refused and kept.
- **Hashing.** An original already hashed and unchanged since (same size and write time, `source_items.original_mtime`) is not read again:
  a retry or a copy interrupted by a restart no longer hashes a multi-gigabyte file every time; a new file is still hashed once, so the
  very same file is never decoded twice (D80 point 3). A download verified once keeps a note of its size, time and hash
  (`<file>.verified`) and is not verified again while unchanged.
- **The classifier's memory.** What the language model answered for a file not stored yet, and its «Modelo local» box, go to
  `extraction_memo` after each call (project schema 9), read, installed and stored under the Engine's lock with the
  classifier's version in its key, so a restart goes on from there and the box comes back with a line after the
  restored answers (`ExtractionConsoleDto.Restored`). The row goes when the file is stored, extracted again, tried again or the whole
  Library is extracted again; the source's cascade removes it with its file.
- **Classification (D130).** Lines go as their text, numbered sentences only when there are several, with the part as sentence numbers; an
  end one past the last number is read as an exclusive end. Measured on S5's fixtures: the recommended 4B publishes 71 right instead of
  57 with as many wrong, Qwen4 71 instead of 63, Qwen3.6 57 instead of 55 with 8 wrong instead of 13; on my «Thomas Sowell»
  copy 12 quotes span several sentences instead of 8
  ([report](../../crossvoice-clipper/reports/S9-CLASSIFIER-FORMAT-20261207.md)). The reason an answer was asked again goes to the
  diagnostics with the file; an answer cut at the token limit says so.
- **Audio tracks (D129, D131).** ffprobe reads a file's tracks (language tag, title, channels, the default one). `POST
  /api/projects/{id}/sources/tracks` reads what is about to be added (up to 200 files of a folder): nothing to ask, the shared tracks, or
  each language with how many files bring it; `POST /api/tracks/audio` decodes up to 30 s of a track to listen to. A source keeps its
  choice (`sources.audio_track`: a number and the language of that track); each file resolves it when copied (`AudioTracks.Resolve`): its
  track in that language, or its main track with `Fallback` (sheet 92 case 4), and keeps what it used (`source_items.audio_track`). Without
  a choice a file copies its first track, as before S9. The same file with another track is other audio; a duplicate by the original's
  hash needs the same track. Links keep the video's main audio.
- **Errors and notices (sheet 93).** A master that cannot be written in a save is `clip.disk_full` or `storage.failed`, never
  `unexpected`. «Reintentar» after a failed rejection or undo repeats that action. The Desktop's errors at an action are an `ErrorTextBlock`
  that adds «Ver diagnóstico» when the text names the diagnostics («Diagnostics.Word»); a failure outside any action shows the general
  banner (`desktop.background_failed`); a failed playback is recorded (`desktop.playback_failed`); a start failure shows the diagnostics
  folder without the exception's text; a placeholder nobody filled is dropped with its quotes instead of shown as «{name}»; an imported
  model shows the GPU memory measured at its last load (`LlmDto.GpuMemoryMeasured`); a restarted Host opens the open project again from
  any page. Install markers are replaced with a short retry, since Windows refuses to replace a file another reader has open (the
  intermittent «a new Python» test, 30 of 30 runs after the fix).
- **Storage.** Project schema 9: `extraction_memo`, `sources.audio_track`, `source_items.audio_track` and `source_items.original_mtime`. An
  S8 reader refuses a project S9 has written; an older project reads as it is and migrates on its first write.

## 16. Error reports and version notice (slice S10)

What slice S10 builds (D133–D138), from the [S10 audit](../../crossvoice-clipper/reports/S10-AUDIT-20261207.md); screens 101 A and 103 A
of the [S10 mockups](../../design/s10-reports-20261207/README.md). Since S11.4b (§30, D197) Clipper sends no report: what S10 gathers is
copied by «Informar en GitHub».

- **What leaves the diagnostics** (`ClipperEngine.Reports.cs`). `POST /api/reports/preview` gathers the PC facts (Clipper's version and
  language, the Windows version read from the registry or the Linux distribution, the graphics card the Models page shows) and the
  errors and warnings of the diagnostics of the last 7 days, newest first, at most 300, with their counts.
- **Replacement** (`ReportRedactor`). The known folders become `%USERPROFILE%`, `%LOCALAPPDATA%`, `%APPDATA%`, `%TEMP%`,
  `%CROSSVOICE_CLIPPER_DATA%`, «library» and «export folder»; every name the user gave or chose (projects and their folders, sources,
  files, links, characters, templates and categories of his own, export profiles), read from the library when the preview is gathered,
  becomes a numbered word («‹file 3›»), the same value with the same word throughout, as an argument, inside a detail or as part of a
  path; the parts of a path that are not Windows' or Clipper's own become folder and file words (a quoted path is taken whole; an
  unquoted one ends at a file's extension, or at the line's end or a punctuation mark for a folder, so a name with spaces is never half
  replaced); the Windows user and computer names are replaced; GUIDs and content hashes stay. An argument's kind comes from its key and
  the event's code; an argument the list does not know stays only when it is technical by its shape. Control characters, direction
  marks and half characters are left out, and a long detail is cut between whole characters.
- **What never leaves (D33).** The detail of any `extraction.`, `clip.`, `voice.` and `link.` event and of a few tool failures
  (`source.audio_failed`, `source.language_failed`, `source.no_audio`, `source.copy_failed`, `source.disk_full`, `export.failed`,
  `models.llm_load_failed`) is left out and the text says so, as is any detail that names llama-server, FFmpeg, ffprobe, yt-dlp, the
  inference process, a reply to a request, standard error or a Python traceback, or holds JSON text fields, whatever its code: the
  local model's errors can quote the lines it was given, so transcripts, and the tools' output carries titles and tags of the user's
  media. Information events, audio, voice data and the tool logs (`diagnostics\models`) are never read.
- **Desktop.** «Incidencias» (101 A) opens the diagnostics window and shows the errors recorded since it was last opened (`GET
  /api/diagnostics/errors?since=`, the moment kept in `desktop.json`); the diagnostics window's «Informar en GitHub» opens 121 B (§30).
  Closing the diagnostics window, and every refresh while it shows, marks its errors as seen.
- **Version notice** (`Engine.Client.UpdateCheck`, run by the Desktop; for the browser version the Host runs it, §25). Four seconds after the first page, one anonymous `GET` of the
  repository's latest release on GitHub's API (fixed user agent, no cookies, no credentials, 10 s, at most 256 KB), or of a test
  address or JSON file in `CROSSVOICE_CLIPPER_RELEASES_URL`. A newer `tag_name` shows the notice next to the version (103 A): higher numbers,
  or the same ones when the version in use is a trial of that release (1.2.0 for 1.2.0-rc.1); a draft or
  pre-release is never offered; «Descargar» opens the release's `html_url`, https only. The outcome goes to the diagnostics as
  information (`update.available`, `update.current`, `update.check_failed`). S11.4 set the repository (D190). With model and tool
  downloads and the links added as sources, it was Clipper's only network contact until M6.2, which adds the wiki requests of an
  assistant's template, with their own permission (§40, D272).

## 17. Windows and Linux (slice L1)

What slice L1 builds (D140, D142, D143, D145), from the [L1 audit](../../crossvoice-clipper/reports/L1-AUDIT-20261208.md). Nothing
changes for the Windows desktop: the WPF Desktop keeps `net10.0-windows` and its named pipe, and every Windows package of the model
catalog keeps its fingerprint.

- **Targets.** The Engine, the Host and the tests target `net10.0` (x64); the Desktop and `tools/ui-render` target
  `net10.0-windows`. With warnings as errors, the platform analyzer refuses any Windows-only API reachable on Linux; the Windows-only
  code is marked `[SupportedOSPlatform("windows")]` (the Recycle Bin, the GPU counters, the registry's Windows version) and is
  reached only behind `OperatingSystem.IsWindows()`. The analyzer does not see P/Invoke, so each `kernel32` call has its Linux branch.
- **Platform adapters** (`Infrastructure/Platform`, and an OS branch inside each class that has a tie; no generic layer):

  | Tie | Windows | Linux |
  | --- | --- | --- |
  | Children die with the Host | A job object (`ChildProcessJob`) | `setpriv --pdeathsig KILL` from one long-lived thread, since the signal follows the thread that started the child; the inference process also ends when its stdin closes. A missing or non-executable program fails before setpriv, as on Windows. Only the Host's own children: theirs (yt-dlp's FFmpeg, pip's helpers) end with their work |
  | Recycle Bin | The shell, as before (`WindowsRecycleBin`) | The freedesktop.org Trash (`FreedesktopTrash`): the home Trash for the home's mount, else `$topdir/.Trash/$uid` (sticky, not a link) or `$topdir/.Trash-$uid`; each item gets its `.trashinfo`; no size limit; a mount without a usable Trash is `recycle_bin.unavailable` |
  | Hard links, link counts | `CreateHardLink`, `GetFileInformationByHandle` | `link(2)`, `stat(2)` (`Posix`, x86-64 glibc) |
  | Same volume, free space, the «drive» in messages | Volume GUIDs, `GetDiskFreeSpaceEx`, the drive letter | The mount point of the real path (`realpath`, `/proc/self/mountinfo`; a bind mount is another mount, which rename does not cross) with its file system's device (`st_dev`: a btrfs subvolume is another one), `statvfs` through `DriveInfo`; the mount point alone names it in messages |
  | GPU | `nvidia-smi.exe` in System32, driver 572.61, GPU memory from the «GPU Process Memory» counters | `nvidia-smi` from `/usr/bin` or the `PATH`, driver 570.124.06 (NVIDIA's minimums for CUDA 12.8 Update 1), versions compared part by part; GPU memory from `nvidia-smi --query-compute-apps` |
  | Programs and archives | `python.exe`, `*.exe`, zip | `python/bin/python3`, no extension, tar.gz and tar.xz (`Archives`), execute bits set |
  | Python and CUDA | `PIP_CONFIG_FILE=NUL` | `/dev/null`, and the engine's `nvidia/*/lib` folders first on `LD_LIBRARY_PATH` |
  | llama-server's key | `--api-key` on the command line | `LLAMA_API_KEY` in its environment, since every Linux user can read a command line; its folder on `LD_LIBRARY_PATH` |
  | Default folders | `%LOCALAPPDATA%`, Documents | `~/.local/share`, XDG's documents folder (`user-dirs.dirs`) |
  | The OS the diagnostics name | The registry's Windows version | `/etc/os-release` and the kernel |

  File names follow Windows' rules on every OS (`ProjectName.IsInvalidNameChar`: its forbidden characters and the control
  characters), so a character named «Mando: S1» is refused on Linux too and every export can be copied to Overlay on Windows.
- **The report redactor** on Linux (only there, so Windows' text reads exactly as at S10) recognizes Linux paths, quoted
  or not («/» after no letter, digit, «/», «:» or «.», followed by a name, so URLs, «and/or» and fractions stay; also «~/…» and
  «file:///…»), replaces `$HOME`, `$XDG_DATA_HOME`, `$XDG_CONFIG_HOME`, `$TMPDIR` and
  `$CROSSVOICE_CLIPPER_DATA` on Linux as `%USERPROFILE%`… on Windows, keeps Linux's own folder names and joins a Linux path's parts
  with «/».
- **The model catalog per OS.** A platform package carries `"os": "windows"` or `"linux"`; the audio models and the LLMs carry none
  and are shared. Each OS reads only its own and the shared ones, in the same order, so the code is unchanged and the Windows
  fingerprints are S10's. Linux's (resolved 2026-12-08): python-build-standalone 20261026 for x86-64 Linux, 60 wheels (4.10 GB, torch
  2.8.0+cu128 manylinux with its `nvidia-*` CUDA wheels and triton) resolved by `tools/models/pip_linux.py`, which evaluates the
  requirements' markers for Linux, llama.cpp b13030's Ubuntu Vulkan build, BtbN's FFmpeg 9.0.2-branch month-end build
  (`autobuild-2026-10-31-12-59`), Deno 2.9.8 and `yt-dlp_linux` 2026.10.26; yt-dlp updates itself from the same signed checksums.
- **The loopback transport** (`LoopbackGate`), for the web client (L2) and the tests where named pipes do not exist. `--web`, and
  always on Linux: Kestrel listens on 127.0.0.1 only, on a port the system picks. A key of 32 random bytes is made at each start and
  given to a browser through a launch address the Host writes on its output as one JSON line (`{"web":…,"launch":"…"}`); since L2
  that address carries a one-time code instead of the key (§18). `/launch` answers with an `HttpOnly`, `SameSite=Strict` cookie named
  after the port (`clipper-<port>`) and a redirect that drops the code from the address. Every other request needs the cookie (`HostClient` sends it too); only the `Host` header `127.0.0.1:<port>` is
  accepted (DNS rebinding); a request with an `Origin` must come from the Host's own, and one with `Sec-Fetch-Site` must be
  `same-origin` or `none` (so the image and audio requests of a page on another port of 127.0.0.1 are refused); no CORS headers are sent; frames, sniffing and
  referrers are refused; a refusal is a bare 401 or 403. Limits: cookies are shared between the ports of 127.0.0.1, so any page
  served there that the user's browser opens receives it; no TLS; other devices are a later decision (D145). The one-time launch code, one Host per data folder and «already open in the
  other client» are L2's (§18).
- **Tests.** The suite runs on both OSes: on Windows its Hosts use a named pipe, as the Desktop does; elsewhere the loopback transport.
  Tests of what only Windows does (its Recycle Bin, volume GUIDs, `--live-recycle`, and a file open in another program blocking
  a rename or a move, which Linux allows) are marked and listed as skipped on Linux; the blocked rename, permanent delete and library
  move have Linux forms (a folder without write permission). Linux-only tests run the system calls themselves: volumes, links, real
  paths and free space, the Trash with the system's mount points, a child killed with the process that started it, a program that
  cannot start. The checks of the Desktop's source (catalogs, XAML, theme, layering) read the repository and run on Windows,
  where the Desktop is built. The suite runs as a normal user, not root.
- **The Linux build** (`Build-Candidate.ps1`): the Host and the test program for `linux-x64`, self-contained, with the inference
  script and the scripts of `tools/candidate/linux` (the suite, S1 and S5's live chains, the Host on loopback), as a tar.gz for the
  Kubuntu PC.
- **Checked on my Kubuntu PC (D142, 2026-12-08):** Kubuntu 26.04.1 with an RTX 3080 Ti: the suite (every system call above),
  the Linux engine's download, install and GPU check (glibc 2.43, the CUDA libraries from the wheels, llama.cpp on Vulkan), a
  Vulkan llama-server's GPU memory in nvidia-smi's compute processes, and S5's chain. Not checked: Ubuntu 24.04, the Trash in the
  desktop's file manager, a link download with Deno and yt-dlp.

## 18. The web client (slice L2)

What slice L2 builds (D141, D144, D145, D147, D148), from the [L2 audit](../../crossvoice-clipper/reports/L2-AUDIT-20261208.md) and the
[L2 mockups](../../design/l2-web-20261208/README.md). The WPF Desktop keeps its named pipe and its behavior; the browser is a second
client of the same Host and the same library.

- **The client.** `src/CrossVoiceClipper.Web`: React 19 with TypeScript, built by Vite, with the versions CrossVoice Overlay's web tools pins
  (Node 24, React 19.3, TypeScript 7.0, Vite 8.3, Playwright 1.64; D51). It is not in the solution: the candidate script runs `npm ci`
  and `npm run build` (type-check, then `dist`). No dependency beyond React; the icons are the Desktop's path data (`icons.tsx`),
  the styles the visual system's (`theme.css`, D56) with Noto Sans served from the page. It has the shell (the sidebar without a
  caption, the footer with the tips that apply to it, the page banner), the first start (11 A, 22 B), Models (21 A with 23 A, the
  graphics card choice, S5's noise reduction row) and Projects (01 B, 12 B, 13 A with 32 B, 14 A, 15 C, 16 A, S9's recovery notice,
  22 B2's note). Every other section, opening a project and the diagnostics window come with their L3 slice and are not shown
  (D148 point 9); in L2 the library could be changed from Projects' library panel, which L3.1 moved to Ajustes (§19). The view logic follows the Desktop's
  ViewModels one to one; product rules stay in the Engine (the folder-name preview of 13 A copies `ProjectName.ToFolderName` and is
  only a preview). Where the OS matters, the client reads it from the folder browser's separator: «Abrir en el gestor de archivos», the
  Trash's texts, a project's folder with «/», and an error's `Error.<code>.Linux.Help` where Windows' help would be wrong.
- **Generated types and catalogs.** `CrossVoiceClipper.Tests --generate-web` writes `src/generated/contracts.ts` from
  `Engine.Contracts` by reflection, with `HostClient.Json`'s rules (camelCase, enums by name, nullable fields as `| null`, a
  `WhenWritingDefault` field optional, the code classes and record constants as `as const` objects), and `strings.en.json` and
  `strings.es.json` from the `.resx` files with the same keys (D141). OpenAPI was not used: many answers go through `Results.Json`
  and bytes, which a document would lose. Maintained tests (Windows, which has the repository) fail when a generated file is stale,
  when the web code calls `t`, `tf` or `plural` with a key the catalogs lack, or when a `.tsx` file has public text between tags or
  in `title`, `placeholder`, `aria-label` or `alt` (§13). Web-only texts take keys of their own (`Web.*`, `Instance.*` and a few
  in existing sections), added by `tools/localization/l2_strings.py` and `l2_models_strings.py`. The text rules are the Desktop's:
  named placeholders, `.One`/`.Other` plurals, an unfilled placeholder dropped with its quotes.
- **Serving it.** A loopback Host serves `web/` beside it (`--web-root` names another build) after the transport's checks of §17:
  the built files from their own path (`/assets/*` kept for a year, since Vite names them by content), and the page for any other
  `GET` path except `/api/*`, always with `Cache-Control: no-store` and a content security policy that allows only its own origin
  (scripts, styles, fonts, images and `connect-src` from `'self'`, no frames, no `eval`). A Host on the named pipe serves no page.
- **One Clipper per data folder (D147, D148 point 2).** Each Host, on either transport, holds `host.lock` in the data folder open
  without sharing for its whole life (Windows refuses a second open; on Linux .NET takes an exclusive `flock`), so the system frees it
  however the Host ends; the file is never deleted, so two Hosts cannot lock two different files. A second Host waits up to 3 s for
  one that is ending (the desktop kills a stuck Host before starting its own), then refuses to start with `host.data_in_use` and the
  holder's client in «client». Beside the lock (0600 on Linux), `host.json` says who holds it (`InstanceNoteDto`: desktop or web, the
  process and its start time, and for the web Host its address and a launcher secret), replaced in one step (retried while a launcher
  reads it) and only for the user (0600 on Linux); the Host removes it when it ends. A note is current only while its process number
  still belongs to a process that started at the same time, and a web note only when that Host also answers its launcher with exactly
  204 (`ClipperInstance.FindAsync`, in the Engine's Client for the Desktop and the Host alike), so a later program on the same port is
  never taken for Clipper.
- **The launch (D148 points 1 and 3).** The launch address carries a code of 32 random bytes that works once, for 60 s
  (`/launch?code=…`, which replaces L1's key in the address); it sets the key's cookie and sends the browser to «/». The Host prints one
  at start. `/control/status` and `/control/launch` answer only a client that sends the launcher secret from the note and nothing a
  browser sends (`Origin`, `Sec-Fetch-*`); the second gives a new launch address, so opening the browser version again opens another
  tab of the running Clipper. A launcher opens only `http://127.0.0.1:<the note's port>/launch?code=…`, never another scheme, host or
  path (`CROSSVOICE_CLIPPER_NO_BROWSER=1` opens nothing, for checks). The launchers: on Linux `CrossVoiceClipper.Host --web --open` (from `clipper-web.sh` in L2, a menu entry
  in S11) opens a tab of the running web Host or becomes the Host and opens the default browser (`xdg-open`); finding the desktop it
  exits with code 4. On Windows the shortcut «CrossVoice Clipper en el navegador» runs `CrossVoiceClipper.Desktop.exe --web`: it opens a
  tab of the running web Host, or starts `Host --web --open` without a window behind the loading screen (18 B) until the note shows it,
  then exits; two quick launches wait for the first Host's note. Where the desktop app has the folder, it shows 122 A «CrossVoice Clipper ya está abierto en la app de escritorio» with
  «Ir a la app de escritorio» and «Cerrar»; the desktop app, finding the browser version (before or while its Host starts), shows
  «CrossVoice Clipper está abierto en el navegador» with «Abrir en el navegador» and «Cerrar» (only when the holder is the browser
  version; a desktop Host still ending after a crash shows the Host's banner with Retry). Neither switches clients (D147). The Host's
  command line is `HostProgram`, which the tests run in their own process.
- **The Host's own stop (D144, D148 point 5, D154).** A web Host stops by itself once, for 10 seconds (5 minutes until L3.1, D154; 30 seconds until L3.6, D168), no client has followed the events
  (each tab holds one), no API call has been in flight (a library move runs inside its request), no launch address is waiting for its
  browser and the Engine has had no work: a model download, acquisition, preparation, extraction, an export or a library move put right
  after a closed Clipper (`ClipperEngine.IsWorking`). It records `host.idle_stopped`. A stream that ends no longer counts, whichever side
  ended it, and every stream ends as soon as the Host starts stopping, so a tab says so at once (seen on Linux, where SIGTERM stops it in
  order). `--stay` keeps a web Host running (the headless `run-host.sh`); `CROSSVOICE_CLIPPER_IDLE_SECONDS` gives checks another time.
- **Long calls.** Firefox gives up on a request whose answer has not started after 300 s, and a library move or a model import across
  drives can take longer. With `X-Clipper-Long: 1` (the web client's only), `/api/library/change`, `/api/models/llms/import` and a
  project's `/duplicate` (M5, §35) answer 200 at once, write a space every 20 s while the work runs and end the body with `{"result":…}` or `{"error":ApiErrorDto}`, recorded as
  the error middleware records it; the work goes on if the tab leaves and counts as in flight until it ends. Without the header (the
  desktop) they answer as before. A library change whose connection drops waits for the reconnection and asks the library where it is.
- **Live tabs and reconnecting (D148 points 4 and 6, 123 A).** Every tab follows the events on a WebSocket, `/api/events/socket` (the
  same events as the desktop's `/api/events` stream, one text message each, behind the same checks). An event stream per tab would have
  used one of the browser's six connections per host, so a seventh tab could make no call. Tabs refresh what they show on the events the
  Desktop's shell uses, plus `settings.changed` for a language saved elsewhere, and a first start finished in another tab takes this one
  to Projects. When the stream drops, the tab
  shows «Reconectando con CrossVoice Clipper…», is inert (no clicks, no keys) and asks `/api/status` every second (each ask given up
  after 3 s); when it answers, the stream opens
  again and every page loads its data again. After 10 s without an answer, or a refusal (the session is gone), the page is replaced by
  «CrossVoice Clipper se ha cerrado» with how to open it again; a new Host has another address, so the old tab cannot follow it.
  «Volver a intentar» asks again for 10 s.
- **The folder browser (D147 121 A, sheet 124).** A browser gives no paths, so the Host lists them: `/api/files/places` (the personal
  folders that exist, from Windows' known folders or XDG's `user-dirs.dirs`, and the drives: Windows' fixed, removable and connected
  network drives, a network drive given at most 1 s; on Linux «/» and the real file systems mounted under `/media`, `/run/media` and
  `/mnt`), `/api/files/list` (a folder's folders and the files with the given extensions, folders first, hidden entries never: Windows'
  hidden or system attribute, a leading dot on Linux; each folder's folder count and emptiness within 400 ms per listing, a folder that
  cannot be opened marked so), `/api/files/folder` (a new folder by Windows' name rules on every OS, a name that differs only by case from
  one already there included) and `/api/files/reveal` (the
  system's file manager on a folder, or on a file's folder; nothing is ever opened with a program, since `xdg-open` would run a
  `.desktop` file). Failures are typed: `files.not_found`, `files.access_denied`, `files.name_invalid`, `files.exists`, `files.failed`.
  The web client shows it as a window with places, the path as clickable parts, «Nueva carpeta», a typed or pasted path (a missing one
  can be created where its parent exists) and the chosen path's facts from `/api/library/check`; in file mode it lists `.gguf` files
  for an import.
- **Tests.** C# tests of the lock and its note, the launcher's codes and control requests and what a launcher opens, the command line
  (the printed line, the own stop freeing the folder and its note, `--open` and code 4), the web Host's own stop with a waiting launch,
  streams ending with the Host, the WebSocket, the long calls, the served page and its policy, the folder browser on both OSes (a folder
  without permission on Linux, a case-only name) and the generators' freshness (with the literal scan's own check). The Playwright
  checks (`src/CrossVoiceClipper.Web/tests`) run each flow against a real Host with the tests' fakes (`CrossVoiceClipper.Tests
  --web-fixture <scenario> <data> <web root> <language>`: a GPU, an installer, a llama-server, downloads that never leave the process,
  a Recycle Bin inside the data folder; scenarios first-start, empty, projects, unavailable, ready, no-gpu; its input takes «drop» to end
  the event streams), in Spanish and English, seven tabs at once included, and save every screen: Firefox on Windows, as Overlay's web tools; Chromium on Linux, since
  Playwright's Firefox needs a library Kubuntu 26.04 lacks. The Linux build carries them with `run-web-checks.sh`.

## 19. Web parity: categories, templates and settings (slice L3.1)

What slice L3.1 builds (D150–D154), from the [L3.1 audit](../../crossvoice-clipper/reports/L3.1-AUDIT-20261208.md) and the
[L3.1 mockups](../../design/l3.1-web-20261208/README.md): S2's screens (§9) in the web client, on the Host's existing API; the Engine, the
Host and the Desktop are unchanged.

- **The shell** gains Categorías and Ajustes, and a project's page; the address keeps the page (`#/categories`, `#/settings`,
  `#/project/<id>`), so a reload stays on it. Exportación and Incidencias are still not shown (D148 point 9).
- **Categorías (31 A).** `categories/model.ts` ports `CategoriesPageViewModel` and `CategoryEditorViewModel` one to one: the 600 ms
  autosave sending only the changed fields, the saves chained so an older text never lands after a newer one, a refused name kept as
  typed while the rest saves, `freeze`/`thaw` around «Usar», «Deshacer», «Usar la de Clipper» and a removal, the half-second guard after a
  removal, the suggestions for a category without a definition. Two browser additions (D152): a pending edit is sent with
  `fetch(…, { keepalive: true })` on `pagehide` and when the tab hides; and on `templates.changed` an editor with nothing pending takes the
  stored category (another tab's edit), keeping a field that differs only by the spaces the Engine trims, while an editor with pending text
  keeps it (last save wins). Dialogs: `TemplateNameDialog`, `AddCategoryDialog` and a confirmation that runs its action itself
  (`confirm.tsx`, the Desktop's `ConfirmDialog`).
- **A project's page (131 A, D150).** The Desktop's hero (cover, meta, «Renombrar», F2, the «⋯» menu with rename, open folder and
  delete) and only the tabs the browser has: «Resumen» (folder, dates, space, without the buttons of later steps) and «Ajustes del
  proyecto» (33 B: the template with «Cambiar plantilla», the switches with «Activar todas» and `project.last_category`, the audio
  override, the banner of a project without a template or whose template was deleted, which opens on this tab). It opens from Projects with
  one click or Enter on a row (D153, in the browser and in the Desktop): Projects has no side detail any more, a project that cannot be read
  does not open and its row offers its folder and delete, with the reason in its tooltip. **The browser never calls `/api/projects/{id}/open` or `/close` in L3.1** (D152; since L3.2 the tab that opens a project takes the work, §20, D156):
  `SetOpenProject` cancels another project's acquisition, preparation and extraction, which two tabs on two projects would do to each
  other (D144), so «Abierto» and «Actividad» do not move for a project looked at in the browser; L3.2 and L3.4 decide what «open» means
  with several tabs.
- **Ajustes (15 B with 35 B, D151).** General (the language, which every tab follows through `settings.changed`), Procesado (the five
  steps and «Personalizar» with the two sliders, the 2–30 s duration, saved after a 400 ms pause, a value moved during a save kept) and
  Biblioteca (the folder with «Cambiar…» through the 15 C dialog and the folder browser, the space with «Abrir en el Explorador»).
  Projects' library panel keeps only «Abrir en el Explorador», as the Desktop's.
- **Generated contracts.** The generator also writes `double` and `bool` constants (`ProcessingLimits`' range) and a static list of a
  class's own records as JSON (`VoiceStrictnessSteps`), so the scale's steps are the Engine's.
- **Tests.** The `templates` scenario of `--web-fixture` seeds Squire Boy edited by the user and runs the Host as a later Clipper with
  Squire Boy 2 (D72), a user template «Tarkov PMC» and a project whose template was deleted. Playwright: Categories (search, add, autosave
  across a reload, a refused name, a suggestion and «Deshacer», removal, new, duplicate, rename and delete, keep or take Clipper's version),
  a pending edit kept when the tab reloads and two tabs following each other, a project (the summary, «Abierto» never set, switches, the last
  category, «Cambiar plantilla», the audio override, F2, the deleted template's banner, delete from the menu), Ajustes (the scale,
  «Personalizar», the duration, noise reduction, kept after a reload; the library through the folder browser; a language in two tabs), in
  Spanish and English, every L2 check replayed.

## 20. Web parity: sources (slice L3.2)

What slice L3.2 builds (D156–D158), from the [L3.2 audit](../../crossvoice-clipper/reports/L3.2-AUDIT-20261208.md) and the
[L3.2 mockups](../../design/l3.2-web-20261208/README.md): S3 and S9's sources (§10, §15) in the web client. The Desktop is unchanged.

- **«Open» with several tabs (141 A, D156).** Each page load names itself with a random id (`live.ts`), on its event socket
  (`/api/events/socket?tab=`) and on every call (`X-Clipper-Tab`). The Engine keeps which project each tab shows and when it last took
  the work (`ClipperEngine.Web.cs`, under the acquisition lock, never around the Engine's lock). `POST /api/projects/{id}/open` with a tab
  opens the project as the Desktop does (acquisition, watching, preparation and extraction for that project only, D128) and records the
  tab; `/close` with a tab forgets it, and stops the project only when it is the open one and no other tab shows it, in which case the
  project another tab took most recently is opened instead; `/view` records a tab again after a reconnection without taking the work; a
  tab is forgotten when its last socket ends (a reconnecting tab opens its new socket before the old one is seen to end), which stops
  nothing (D144). A tab opening the project already open only records itself, so the open's sweeps (§15) never run under that project's
  own workers. The client sends a tab's open, view and close one after another, so a close never overtakes its open, and a page asks for
  the open again until it worked once. Without a tab (the Desktop) open and close are as before. `SetOpenProject`
  raises `projects.open_changed`, and `GET /api/projects/open` says which project is open (`OpenProjectDto`); a project page whose
  project is not the open one shows «Clipper está trabajando en «X», abierto en otra pestaña» with «Trabajar aquí», which opens it again.
  As the Desktop's shell, the web shell leaves a project only when the tab goes back to Projects (other pages keep it open); a reload is
  a new tab and opens it again.
- **Fuentes (41 B, D158).** `sources/Sources.tsx` ports `SourcesViewModel`, `SourceRow` and `SourceFileRow` one to one: the table with
  folders unfolding into their episodes (a folder added while the page shows opens unfolded), the language list in the row (a choice
  for a single file or a whole folder, ✓ for a doubtful detection), the state cell (a pill, a bar from `sources.progress` or
  `preparation.progress`, or a line with a dot; a file copied from its main track says so), «Voces que se oyen», the row's menu
  («Vista previa y tramo», «Reintentar», «Abrir la carpeta original» through `/api/files/reveal`, «Quitar fuente» with its confirmation,
  the Trash's text on Linux), the page conditions (the tools still missing, a full disk, the duplicate notice, the files skipped), and
  42 C for a project without sources. The tab sits between Resumen and Ajustes del proyecto, and a project with a template opens on it;
  Resumen gains the Desktop's «Ver las fuentes». `sources/text.ts` ports `SourceText` (durations, states, tracks, the voices heard).
- **«Añadir fuente» (42 A with 91 A).** `sources/AddSourceDialog.tsx` ports the Desktop's dialog: «Archivos» and «Carpeta» open the
  folder window (121 A) and add real paths; a link is checked 600 ms after typing stops; files or a folder with several audio tracks stay
  at «Pista de audio» (one row per track or per language, «Escuchar» 10 s of the sample file's track). The folder window gains
  `multiple`: video and audio files only (`MediaExtensions`, a contracts class the Engine's `MediaFiles` is built from), chosen with
  Ctrl or Shift, the folder path still typed or pasted.
- **Dropped files (142 A, D157).** A browser gives a dropped file without its path, so each is sent as the body of `POST
  /api/projects/{id}/uploads?name=` (no size limit, an `XMLHttpRequest` for its progress bar) and kept as `<project>\uploads\<id>\<name>`;
  only a plain video or audio file name is taken (no path, none of Windows' device names), a cut upload leaves nothing; an upload goes on
  when the tab or the page changes, and if the page is gone by then its files are added with their first track. The paths are then added as file sources, after the same
  track probe. Such a source is marked `Uploaded` (no original folder to open). Its file is read under the project's current folder, when it is added and when it is copied, so
  a renamed or moved project still finds it, and goes once its copy is placed, when it is dropped as a duplicate or its source removed,
  and, if no source names it, after a day (at the project's open; folders being written are never swept). A dropped folder says to add it
  with «Carpeta». Ctrl+V with a link on the tab opens the dialog on it.
- **The preview (43 A).** `sources/Detail.tsx` ports `SourceDetailViewModel`: the copy's peaks (1,400 bins) drawn on a canvas
  (`Waveform.tsx`) with the range edges and the playhead as elements over it, «Todo el contenido» or «Solo un tramo» (the Desktop's
  starting range of a twentieth at each end), the two time fields, the range saved 450 ms after the last change (and when the panel
  closes), the language with the doubt's explanation, the track used, the space bar to play.
- **Playing audio.** `audio.ts` is the Desktop's `PcmPlayer` with Web Audio: pieces of 4 s of 48 kHz mono 16-bit samples asked from
  `/sources/items/{iid}/audio` or `/api/tracks/audio` while less than 2.5 s is scheduled, played back to back; L3.3 reuses it.
- **Tests.** C#: the tab rules (open, a second tab, back to Projects with and without another tab, a closed tab, the Desktop's calls), a
  project another tab took stopping its copy, the upload (kept, added, gone once copied or as a duplicate, a refused name or type, a path
  in the name, a renamed project, a removed source, a day unclaimed) and the Host's calls (the header, `/view`, a 40 MB upload past
  Kestrel's default limit, a socket's tab). Playwright: the `sources` scenario of `--web-fixture` (the tests' media, language and link
  fakes; a season folder, a file, a link, a file without audio, a file with two tracks; three projects): the table, a doubtful episode,
  retry, the preview with its range across a reload, remove, adding files, a folder, a link (refused and accepted), the track step, a
  dropped upload, Ctrl+V, 42 C with Resumen, and two tabs on two projects, in Spanish and English; every L2 and L3.1 check replayed (the
  L3.1 project check now expects «Fuentes» and the open of D156).

## 21. Web parity: preparation and voices (slice L3.3)

What slice L3.3 builds (D160), from the [L3.3 audit](../../crossvoice-clipper/reports/L3.3-AUDIT-20261208.md): S4's voices (§11) in the web
client, on the Host's existing API. The Engine, the Host and the Desktop are unchanged; no mockups were drawn, since the desktop settles
every screen (51 A, 52 A, 56 A) and I confirmed the behavior points (D160). The preparation itself was already in the browser
since L3.2 (Fuentes' 53 A states, the tab that opens a project takes the work, D156).

- **The tab.** «Voces» sits between Fuentes and Ajustes del proyecto, with the character count as its badge (in the warning color when the
  voices need the user: a single-voice question, a character with fewer references than needed and no answered source, or prepared files
  and no characters) and the hero's «Voces por confirmar»; Resumen gains «Ver las voces». `voices/model.ts` keeps the project's voices
  whatever tab shows, as the Desktop's `VoicesViewModel` does: read again on `voices.changed` and `sources.changed` for the project, and,
  while the tab shows, on `models.changed` and when `preparation.progress` reports a new stage, at most once every 400 ms, with calls
  that arrive during a read folded into one more; when the samples to assign run out, it asks for ten more.
- **Voices.tsx** ports `VoicesView` and its view models one to one: the left panel (`VoiceEntry`: the characters with their line and
  state, then «Por confirmar» with «Muestras por asignar» and the questions, D250), the default selection and the character to select once it
  exists (one just added or answered for by name), the 51 sheet's banners (the audio models missing, with the download percentage and «Ver
  Modelos»; the audio engine restarted); `PoolPanel`/`SampleRow` (the chips, the answer shown at once and confirmed by the next read, a
  click on the chosen chip clearing it, «+ Otro personaje» turning into a name field, the empty states); `CharacterPanel` (the suggestions
  first with «Es X», «Es X, con ruido», «No está claro» and «No», «Deshacer» back to the phrase's earlier label, the references folded,
  the answered sources with «Cambiar la respuesta», «⋯» with «Renombrar» and «Quitar personaje»; at the foot, outside what scrolls, the
  meter of D93 with its percentage at the needle and three zones, the decided share, the automatic strictness with «Fijarla a mano», the
  five steps, «Personalizar» with two sliders saved 400 ms after the last move, «Volver a automática», and the count); `QuestionPanel`
  (52 A, the name offered from the characters through a `<datalist>`, proposed from the suggested character until the user types).
  `VoiceNameDialog.tsx` adds and renames a character. Rows are React elements keyed by phrase, so an open name field, a focus or a slider
  being moved stay when another tab answers (the Desktop's `ListSync`).
- **Playing a phrase.** One phrase at a time from `PhraseDto.PlayStartMs` to `PlayEndMs` (D94), through L3.2's `audio.ts`, which gains the
  Desktop's optional 30 ms linear fade in and out (a last piece shorter than 1 s joins the one before, so the fade has room); a second
  click stops, another panel or leaving the tab stops it, a failure shows «No se pudo reproducir» under that phrase. A strictness slider
  moved just before leaving a character is still saved, and a failed save shows the stored values again. The preview and the
  track «Escuchar» play without a fade, as before.
- **Several tabs.** Two tabs on one project follow each other through the events; a tab whose project waits for another tab (D156) still
  answers, since labels, answers and strictness are stored and recognition is worked out from stored fingerprints (§11); only the
  preparation of new files waits.
- **Texts.** Every text was already in both catalogs for the desktop; L3.3 adds no key, and the generated contracts and catalogs did not
  change.
- **Tests.** The `voices` scenario of `--web-fixture` runs the Host with the tests' fake preparer (S4's `VoiceTests.FakePreparer`) and
  media: «Mandalorian» with a season folder of two episodes where three voices take turns and a one-voice interview, prepared before the
  Host starts, «Mando» with five references and answers enough for the meter, «Cara Dune» with one; «Escape from Tarkov» without sources.
  Playwright, in Spanish and English: the tab with its badge and pill, Resumen's button, a chip answered and cleared, «No es de la lista»,
  «+ Otro personaje» with a refused name and Escape, a new character, a sample played and stopped; a character's page (the
  meter, the count, «No» and «Deshacer», «Es X», the references unfolded and one removed, «Fijarla a mano» with a step, «Personalizar»,
  «Es X, con ruido» and «No está claro» with «Deshacer», a slider saved, «Volver a automática», rename with a taken name, remove,
  add); the single-voice question answered, «Cambiar la respuesta», «No, hay más
  voces», and two tabs on one project, one keeping a name being typed; the audio models missing (the `sources` scenario). Every L2, L3.1
  and L3.2 check replayed (the project checks now expect four tabs).

## 22. Web parity: extraction (slice L3.4)

What slice L3.4 builds (D162), from the [L3.4 audit](../../crossvoice-clipper/reports/L3.4-AUDIT-20261209.md): S5's extraction queue (§12) in
the web client, on the Host's existing API; no mockups were drawn, since the desktop settles the screen (61 A with the 61 sheet) and the
I confirmed the behavior points (D162). S5's read-only Library became S7's Library (D106) and comes whole in L3.5, with «Volver a extraer
toda la Biblioteca» (D109). The Desktop is unchanged.

- **The tab.** «Extracción» sits between Voces and Ajustes del proyecto, without a badge. `extraction/model.ts` keeps the project's extraction
  whatever tab shows, as the Desktop's `ExtractionViewModel` does: read again on `extraction.changed`, `sources.changed`, `voices.changed` and
  `clips.changed` for the project and on `models.changed`, and while the tab shows on `preparation.progress`, at most once every 400 ms with
  calls during a read folded into one more; `extraction.progress` moves one file's stage and percentage without a read (a stage the row does
  not know yet asks for one); every command's answer moves a stamp on, so a read that started before it is dropped.
- **Extraction.tsx** ports `ExtractionView` and its view models one to one: before «Extraer» the four lines (prepared files, recognized
  characters, active categories with the template, noise reduction), the blocked banner (a warning, red for `noGpu` and the three `llm*`
  reasons) with «Ir a Fuentes», «Ir a Voces» or «Ir a Modelos», the explanation, «Extraer» with the estimate and the error at the action, and
  «Antes de empezar» with each recognized character's learning; once started the four totals and one row per file with its name (whole on
  hover), «nuevo», the four stages, the right text, «Reintentar», «Volver a extraer» and «Ver el modelo». The «Modelo local» box opens by
  itself on the running file unless the user closed one, closes when the file is done, reads again on `extraction.console` while open, and
  keeps the newest response in sight unless the user scrolled up; the list follows the running file every 400 ms until the user scrolls it,
  and again once it is back in view (the Desktop's view code). `extraction/text.ts` ports `ExtractionText`, `ModelConsoleText`, `StageCell`
  and the row texts.
- **The hero and the footer.** The extraction pill and Pausar, Reanudar, «Reintentar las N fuentes» and Cancelar (which asks first, with
  «Seguir extrayendo» as the cancel button: `confirm.tsx` gains its text) take Renombrar's place while the queue runs; the «⋯» menu keeps
  Renombrar. The footer says «Extrayendo «X»» while the project shown is being extracted. «Ver en la Biblioteca» waits for L3.5.
- **A tab whose project waits (D156, D162 point 4).** Its stored queue does not move, since only the open project is extracted (D40): the
  pill reads «● En espera · N de M» (`Web.Extraction.Pill.Waiting`, the slice's only new text, added by `tools/localization/l34_strings.py`),
  the footer does not say «Extrayendo», and the rows read «En cola», since the Engine reports a running file only for the project it
  extracts. The buttons still work and keep the choice for when the project works again.
- **The Engine.** `PauseExtraction` and `CancelExtraction` stopped the running job whatever project it belonged to; the Desktop only pauses
  the open project, so it never mattered. They now stop it only when it is that project's (`StopExtractionJob`); the other callers (a model
  or card change, a library move, a source removed, an edit) still stop any job, as before.
- **Tests.** C#: pausing and cancelling a project that is not being extracted leave the running file alone. The `extraction` scenario of
  `--web-fixture` runs the Host with the tests' fake preparer, classifier and clip audio: «Mandalorian» with three episodes answered as
  Mando's, the classifier held at a gate the checks open with «release» on the fixture's input («hold» holds it again), the third episode
  failing until «mend»;
  «Escape from Tarkov» with one file. Playwright, in Spanish and English: the tab before «Extraer», «Extraer», the totals, rows and stages,
  the box opening by itself and closed, Pausar and Reanudar with the box kept closed, Cancelar asked and kept, the finished extraction with a
  failed file, the box of a finished file, «Reintentar la fuente», «Volver a extraer», the footer; two tabs on one project, and a tab whose
  project waits («En espera», paused there and resumed after «Trabajar aquí»). Every L2, L3.1, L3.2 and L3.3 check replayed (the project
  checks now expect five tabs).

## 23. Web parity: the Library (slice L3.5)

What slice L3.5 builds (D164), from the [L3.5 audit](../../crossvoice-clipper/reports/L3.5-AUDIT-20261209.md): S7's Library and its editor
(§13, on S5's Library of §12) in the web client, on the Host's existing API; no mockups were drawn, since the desktop settles the screen
(71 A with the sheets 72–74) and I confirmed the behavior points (D164). The Engine, the Host and the Desktop are unchanged.

- **The tab.** «Biblioteca» sits between Extracción and Ajustes del proyecto, with every clip that is not rejected as its badge.
  `library/model.ts` (`LibraryModel`, the Desktop's `LibraryViewModel`) lives with the project's page, not with the tab, so the Library is
  read whatever tab shows (it gives the badge) and a clip's draft stays while another tab shows; it is read again on `clips.changed` (only
  when the event's revision is newer than the shown Library's, D231) and `voices.changed` for the project and on `templates.changed`, `models.changed` and `projects.changed`, at most once every 600 ms with calls
  during a read folded into one more; a decision shows its answer at once. Waveforms are read only while the tab shows.
- **Library.tsx** ports `LibraryView` one to one: the state filter with its counts, the search over the text and the translation without
  case or accents, the character, category (with «Sin categoría» and «Categoría retirada») and kind lists, the D22 notice with «Reclasificar»
  or its progress, the table (play, text and translation, character, category chip, state with «· revisado» and the first reason), «Ningún
  clip con estos filtros» with «Buscar en todos», the note after a decision with «Deshacer» (8 s), and the empty Library with «Ir a
  Extracción». A divider between the table and the editor drags both ways with the Desktop's minimum widths (480 and 460); each browser
  keeps its place (`localStorage`, read and written inside try/catch), not the WPF app's `desktop.json`.
- **The editor.** `library/editor.ts` (`ClipDraft`, the Desktop's `ClipDetail` and `FragmentDraft`) keeps the draft: edges, cut marks with
  one character and category per fragment (shortest piece 120 ms), a join with the next clip of the same file (D112 point 5: 1,5 s, the
  same kind and character, within the duration limit), the view of the clip or of the audio copy around it («Con contexto», 5 s each side,
  «‹ ›» up to 30 s, stopping where the copy ends), the playhead, the hint of what is missing, the main action's text, «Deshacer» dropping a
  draft or undoing the last saved change, and the save request. `library/ClipWave.tsx` draws the Desktop's `Waveform` with S7's marks on one
  canvas (bars, blue range and edges, dashed original edges, amber cut marks, the ruler in seconds from the clip's start, the playhead) with
  the pointer captured while dragging; a right click on a cut mark removes it, and the browser's menu is kept from that spot only. Peaks come
  from the master while the view is the clip as it was, otherwise from the audio copy in pieces of at most 30 s; they are cached by key and
  the next two clips' masters are read ahead. One clip plays at a time with L3.2's player: a master from the table, the copy for a draft or
  with context, from the playhead and cleaned for a cleaned clip, as §13 says. A press on an edge or a mark drags it from 4 px; less is a
  click that puts the playhead on it (§13).
- **Decisions** are the Desktop's: one call each; a pending clip approved or rejected moves on to the next clip of the list, any other
  decision shows the first clip it produced; a failure stays at the action with «Reintentar» (a rejection or an undo repeats itself) and
  «Descartar los cambios». **Another tab** of the same project follows through `clips.changed`; since the Engine only refuses a clip that
  changes during the save itself (`clip.changed`), the browser also compares the clip a draft started from with the one it last read, and
  says `clip.changed` before saving over another tab's decision («Reintentar» then saves the draft over it). A tab whose project waits for
  another tab (D156) edits clips as usual; its reclassification or whole-Library re-extraction runs when the project works again.
- **The project's page.** The hero shows «Ver en la Biblioteca» after a finished extraction with clips (`ExtractionHeroButtons`, held back
  in L3.4); the «⋯» menu gains «Reclasificar los pendientes…» and «Volver a extraer toda la Biblioteca…» while the Library shows (disabled
  when there is nothing to do; `menu.tsx` gains disabled items). `ReextractLibraryDialog.tsx` ports D109's dialog with both choices and their
  counts, the active model and the load notice; once answered the Library shows its result and Extracción shows. **A draft** asks with the
  Desktop's question before another clip, a filter's first clip or the note's «Deshacer» replaces it, and before another page of the web
  client shows (the shell's leave guard, `App.tsx`); closing or reloading the browser tab gets the browser's own `beforeunload` warning.
- **Review.** A review of the changes found that the leave guard also stopped automatic navigation (now only the user's
  navigation asks; `showProjectsNow` for a project that is gone), that a reset did not read the waveform again, that a dropped draft whose
  clip left the list stayed, that a clip chosen while read ahead kept no waveform, that the playhead redrew every row (rows are memoized),
  that the list had no keyboard (Up and Down now choose), the play failure's text, a second question leaving the first unanswered
  (`confirm.tsx` answers it «no»), two refresh events, and fixture and check fragility; all addressed.
- **Texts.** None new: every text already existed for the desktop, so the generated catalogs did not change (no
  `tools/localization/l35_strings.py`).
- **Tests.** The `library` scenario of `--web-fixture` runs the Host with the tests' fake preparer, classifier and clip audio: «Mandalorian»
  extracted before the Host starts (two episodes answered as Mando's), with published clips, two pending, one rejected and one approved by the
  user, and the category «thanks» redefined after the extraction so its pending clip is due; «Cara Dune» without clips; «Escape from Tarkov»
  without clips. Playwright, in Spanish and English: the tab and its badge, the counts, filters and search with «Buscar en todos», a clip's
  meta and «Cómo se decidió», playing from the table, «Con contexto» and «›», trimming by dragging an edge and undoing the draft, splitting and
  removing a cut with a right click, a draft asking before another clip, the disabled join's reason, joining saved and undone from the note,
  approving and moving on, rejecting and recovering, reclassifying, the «⋯» menu and D109's dialog, the divider kept after a reload; two tabs
  on one project with a decision followed and a changed clip said before saving, the browser's leave warning, leaving the project with a
  draft, the empty Library, and the whole Library extracted again keeping what was reviewed. Every L2 and L3.1–L3.4 check replayed (the
  project checks now expect six tabs, and the extraction check sees «Ver en la Biblioteca»).

## 24. Web parity: exports (slice L3.6)

What slice L3.6 builds (D166), from the [L3.6 audit](../../crossvoice-clipper/reports/L3.6-AUDIT-20261209.md): S8's exports (§14) in the web
client, on the Host's existing API; no mockups were drawn, since the desktop settles the screens (81 B with sheet 83, 82 B with its dialog,
the export folder in Ajustes) and I confirmed the behavior points (D166). The Host and the Desktop's views are unchanged; the
Engine changes one limit (D167).

- **The tab.** «Exportación» sits between Biblioteca and Ajustes del proyecto, without a badge. `exports/Export.tsx` ports `ExportView` and
  `ExportViewModel` one to one and lives with the tab, as the Desktop's reads only while it shows: the state on opening and 300 ms after
  `exports.changed` (for the project or global), `clips.changed` or `voices.changed` of the project; the preview 120 ms after a change of
  profile or character, only the latest answer shown. A `.cvo` takes the chosen character, the project's last one, or the one with most
  published clips; a folder starts with «Todos los personajes», and a character chosen for a `.cvo` stays chosen when a folder profile is
  chosen, as in the Desktop. `exports.progress` moves the bar without a read. The result can be closed; a failure offers «Reintentar» and
  «Cambiar»; errors at the action are the export's refusals (`export.blocked`, an unavailable folder, a folder inside the library).
- **What the browser changes.** «Cambiar» opens Clipper's folder window (121 A, `files/FolderBrowser.tsx`) at the export folder or its
  nearest parent, and sets the same global folder as Ajustes (`PUT /api/exports/folder`). «Abrir la carpeta» asks the Host to open the PC's
  file manager (`POST /api/files/reveal`) on the finished export's folder or the destination, and waits until something was exported there
  (or the last result shows). On Windows the Host is not the foreground process, so a folder it opens came up behind the browser (my
  check of `l3.6`): `WindowsForeground` notes Explorer's folder windows before starting Explorer, waits up to 5 s for a new one and brings it
  to the front by joining the foreground window's input for a moment; this serves every «Abrir…» of the web client. «Copiar ruta» uses `navigator.clipboard`. The `.cvo` is not downloaded through the browser (D145). An export runs in the
  Host's export worker, so every tab of the project shows the same one, a tab whose project waits for another tab (D156) exports as usual,
  and leaving the tab or the browser does not stop it (it counts as work for D144).
- **The profiles page.** «Exportación» joins the side navigation between Modelos and Ajustes (`#/exports`). `exports/ExportProfiles.tsx`
  ports `ExportProfilesView` with its view model and `ExportProfileDialog`: the table with «De serie» or «Tuyo», target, format and last
  use, «Editar» for the user's own and «Duplicar» for any, «Nuevo perfil», the subtitle with the export folder and «Cambiar en Ajustes»;
  the dialog with the name (40 characters, «… copia» made unique for a duplicate), the target, the six formats, the quality (64–320 kbps, or
  «Sin pérdida»), the rate (48 or 44,1 kHz, Opus 48 only), «Mono», the `.cvo` note, the fixed names and catalog, a name error at the field,
  and «Eliminar» with the Desktop's question. `exports/text.ts` holds `ExportDisplay`'s texts.
- **Ajustes.** The Biblioteca group gains the export folder with «Predeterminada» or its note, «Abrir en el Explorador» («Abrir en el
  gestor de archivos» on Linux) and «Cambiar…» through the folder window.
- **D167.** `OverlayMaxClipMs` is 10 minutes, Overlay's current Gameplay limit per variant; `Export.Out.Long` names 10 min in both catalogs
  (`tools/localization/l36_strings.py`, which changes that one text). No other text is new.
- **Tests.** The `exports` scenario of `--web-fixture` runs the Host with L3.5's fakes and S8's fake encoder (each master copied with a
  prefix; «hold-export» and «release-export» on the input hold and free it): «Mandalorian» extracted before the Host starts, its first
  episode Mando's and its second Cara Dune's, exported once to «WAV 48 kHz» for every character, then one of Mando's clips rejected; the
  profile «MP3 para Discord»; the export folder inside the fixture's data; «Escape from Tarkov» without characters. Playwright, in Spanish
  and English: the tab's place, the cards with the last profile and every character, the folder's changes with one file to the Recycle Bin,
  a `.cvo`'s Overlay page with empty Voicelines and «Quedan fuera», another character, an export held with its progress in a second tab
  and cancelled there, a finished `.cvo` with «Copiar ruta» and the history, the folder exported again, the export folder changed through
  the folder window with a folder inside the library refused, Ajustes showing it, the profiles page with a new, an edited, a duplicated
  and a deleted profile and a taken name, «Cambiar en Ajustes», and a project with nothing to export. Every L2 and L3.1–L3.5 check
  replayed (the project checks now expect seven tabs). C#: S8's long-clip test now expects no clip over Overlay's limit (D167).

## 25. Web parity: Incidencias, reports and the version notice (slice L3.7)

What slice L3.7 builds (D170), from the [L3.7 audit](../../crossvoice-clipper/reports/L3.7-AUDIT-20261209.md): S9's diagnostics and S10's
reports and version notice (§15, §16) in the web client, the last screens of L3. No mockups were drawn: I chose where the
diagnostics and the form show (a page and a dialog) and confirmed the other behavior points (D170). The Engine's rules and the Desktop's
views are unchanged; the Host gains the version notice for the browser version.

- **«Incidencias».** The bottom of the sidebar gains «Incidencias» above the tagline, with the red count of errors recorded since this
  browser last showed it («99+» above 99) and the Desktop's tooltip (`GET /api/diagnostics/errors?since=`, read again 400 ms after
  `diagnostics.added`). The moment is kept per browser in `localStorage` (`clipper.issuesSeenUtc`): every tab of that browser shares it
  through the storage event, and another browser or the WPF app (`desktop.json`) keeps its own. Showing the page, every refresh while it
  shows and leaving it mark the errors seen, as the Desktop's window does.
- **The page** (`issues/Issues.tsx`, `#/issues`, selected in the sidebar) ports `DiagnosticsWindow`: «Todo», «Errores» and «Avisos» with
  their counts, the events newest first with time, icon, message and code (arrow keys move the selection), the selected event's
  «Detalles técnicos» written as the Desktop writes them (`issues/text.ts`), «Solo en tu equipo · 7 días», «Abrir carpeta de registros»
  (the PC's file manager through `POST /api/files/reveal` on `GET /api/diagnostics/folder`), «Copiar detalles» with `navigator.clipboard`
  and «Informar en GitHub» (§30). The Desktop's «solo se muestran los eventos de esta ventana» has no browser form: a tab without its Host shows
  123 A, and the browser records none of its own failures.
- **«Informar en GitHub»** (`issues/ReportDialog.tsx`): since S11.4b the Desktop's 121 B as a dialog over the page (§30). L3.7 had
  ported the report form, which went with the sending (D197).
- **Ajustes** gains «Ayuda» with «Diagnóstico», «● N errores hoy» (errors since local midnight) and «Ver diagnóstico», which shows
  «Incidencias». The licenses wait for S11 (D151).
- **The version notice.** The browser version has no Desktop process, so the Host reads the latest release for it (`UpdateNotice`,
  `GET /api/update` → `UpdateNoticeDto`): once per Host start, the first time a tab asks, with `UpdateCheck`'s rules and source
  (`ClipperHostOptions.UpdateSource`, by default the repository from S11 or `CROSSVOICE_CLIPPER_RELEASES_URL`), and records
  `update.available`, `update.current` or `update.check_failed` as information. Each tab asks four seconds after its first page; a newer
  release shows «Hay una nueva versión disponible: X» with «Descargar» next to the version at the bottom of the sidebar, which opens the
  release's https page in a new browser tab. The WPF app keeps its own check in the Desktop process (§16).
- **Tips.** The footer shows the Desktop's whole list; on Linux the Recycle Bin tip reads «Los proyectos eliminados van a la Papelera»
  (`Tip.3.Linux`). With `Report.Linux` these are the slice's only new texts (`tools/localization/l37_strings.py`).
- **Tests.** The `reports` scenario: the first start done, three projects, two errors that name «Mandalorian» and the library (one with a
  tool's text), a warning and an information event, a release file 1.0.0. Playwright, in Spanish and English: the count and its
  tooltip, the version notice and «Descargar», Ajustes' errors today and «Ver diagnóstico», the page's filters, selection, details and
  «Copiar detalles», a reload on `#/issues`, a second tab sharing the seen moment; S11.4b's dialog (§30). C#: the Host's notice (a newer
  release read once for three tabs and recorded once, the current one, a failed read, no source). «Abrir carpeta de registros» opening a
  real window is not checked (no automated UI driver).

## 26. Release readiness (slice S11.1)

What slice S11.1 builds (D172–D176), from the [S11 audit](../../crossvoice-clipper/reports/S11-AUDIT-20261209.md) and the
[S11.1 mockups](../../design/s11.1-release-20261209/README.md): what the installers and the public repository need before they are made,
and three open NEXT_STEPS items. Both clients change where noted; version 0.20.0.

- **The application icon (111 A).** The sidebar's brand mark on a dark tile, drawn once in `tools/icon/clipper.svg`;
  `tools/icon/build_icon.py` renders it with headless Edge and writes the Windows `.ico` (16–256 px,
  `src/CrossVoiceClipper.Desktop/Assets/clipper.ico`, the `ApplicationIcon` of the Desktop and the Host, so the Start menu, the shortcuts
  and the windows show it), the 256 px PNG for S11.3's Linux menu entry (`tools/icon/crossvoice-clipper.png`, in the Linux build) and the
  web client's `favicon.svg`.
- **Clipper's license (D175).** `LICENSE` (the Apache License 2.0, unmodified) and `NOTICE` (Clipper's attribution, which Apache-2.0 §4d
  makes every redistribution reproduce) at the repository's root, beside the program in the Windows candidate and in the Linux build. The
  original repository's address joins the NOTICE when S11.4 creates it.
- **The licenses (112 A).** One source, `Engine/Infrastructure/Licenses/third-party.json`: the components Clipper includes (each with its
  notice and the full license text Clipper ships: MIT, Apache-2.0 from `LICENSE`, the font's OFL) and those the first start downloads (each
  with its notice and its upstream address, since it is downloaded with its own license files). Upstream licenses were read from PyPI, Hugging
  Face and GitHub by `tools/licenses/check_upstream.py` (2026-12-09). `Licenses.Read()` gives `LicensesDto` (`GET /api/licenses`,
  `HostClient.LicensesAsync`) with Clipper's version, license, NOTICE and full text, both lists and `Notices`, the whole
  THIRD-PARTY-NOTICES.txt, which `--generate-web` writes into the Desktop's folder and a test keeps equal. Ajustes' row becomes «Licencias»
  in both clients: the Desktop's `LicensesWindow` (it no longer opens the text file in the system's editor) and the browser's
  `LicensesDialog`, with Clipper first among «Incluido en Clipper», «Se descarga al primer inicio», «Ver texto» inside the window and
  «Copiar todo».
- **A card below the GPU floor (D174, 114 A).** `GpuRequirement.Evaluate` now refuses only what the engine cannot run: no NVIDIA card
  (`NotFound`), a compute capability below 7.0 or not reported (`Unsupported`, new: the transcription asks CTranslate2 for float16, which
  needs 7.0, S1 report §2.6; so Pascal is refused, inferred from the libraries' documentation, not run), a driver too old (`DriverTooOld`). Under compute capability 8.6 or 8 GB the card is `BelowFloor` and `IsUsable`: the
  download, loading the language model, the extraction and the card choice work as with a compatible card. The refusal's help names the
  GeForce GTX 16 or RTX 20 series onward and recommends an RTX 3070. Both clients show the card's
  state in amber («por debajo del mínimo») and, while nothing more urgent shows, the permanent amber banner «Tu tarjeta gráfica está por
  debajo del mínimo», which leaves the first start's information in view. The engine's check after the download stays the real test.
- **The laughter ResNet is gone.** The prototype's laughter checkpoint, unused since S5 (D96), leaves `audio.sounds` and the inference
  script; the package is AST's three files (346,432,008 bytes). Its fingerprint changes, so a PC that installed it downloads AST again
  (only my two PCs, before the first release).
- **A used launch address (113 B).** A `/launch` with a used, expired or foreign code, or `/` without the cookie, that the user navigated to
  (`Sec-Fetch-Mode: navigate` or an HTML `Accept`) gets `LaunchPage`: Clipper's look, why the address no longer works and how to open a new
  tab on Windows and on Linux, in the browser's first language, with the same 403 or 401, no cookie, no script and a CSP that allows only its
  inline style. Its texts are the catalogs' `Launch.*` keys, read from the web client's generated catalogs embedded in the Host. Calls and
  launchers still get a bare refusal.
- **The launchers' language.** `Engine.Client.SavedLanguage` reads the saved language from the application database, read-only, before
  any Host; the Desktop's start (its loading screen and the 122 A notice) and `Desktop.exe --web` use it, and Windows' language only on a
  first start or an unreadable database.
- **The Desktop's export loop.** The Desktop's Exportación skips a character the Host refused as gone, as the browser does (review of L3.6):
  a removed character remembered as the last one no longer makes it ask for the preview every 120 ms.
- **Tests.** C#: the GPU rule (Turing below the floor, Pascal, Maxwell and a missing capability unsupported, an old driver first) and a
  download with a card below the floor; the launch page (Spanish and English, still refused, no cookie, calls and launchers bare); the saved
  language (none, saved, a broken database); THIRD-PARTY-NOTICES.txt equal to the data, every included component with its text, every
  downloaded one with its address. Playwright, in Spanish and English: the licenses dialog (both lists, «Ver texto» for Clipper and for
  FFmpeg, «Copiar todo») and a card below the floor (the `below-floor` scenario: the amber banner and state).

## 27. The Windows installer (slice S11.2)

What slice S11.2 builds (D174, D178–D181), from the [S11.2 audit](../../crossvoice-clipper/reports/S11.2-AUDIT-20261209.md) and the
[S11.2 mockups](../../design/s11.2-installer-20261209/README.md). Version 0.21.2, done (D183).

- **The build.** `tools/release/Build-Release.ps1` builds the solution and the web client, runs the suite, and publishes the Host and the
  Desktop **self-contained** for win-x64 into one folder (`artifacts/release/<version>/app`). That folder has one .NET runtime, the web
  client in `web\`, the inference script, LICENSE, NOTICE and THIRD-PARTY-NOTICES.txt, and no `.pdb`. The script then compiles
  `tools/release/clipper.iss` with Inno Setup 6.7 (`ISCC.exe`, per user or per machine) into
  `CrossVoiceClipper-<version>-windows-x64-setup.exe` and writes its SHA-256 beside it (`.sha256`, as sha256sum writes it). The setup is
  unsigned. `Build-Candidate.ps1` still makes the framework-dependent candidates.
- **The install.**
  - Per user (`PrivilegesRequired=lowest`, no UAC) into `{userpf}\CrossVoice Clipper`, which is
    `%LOCALAPPDATA%\Programs\CrossVoice Clipper`. The folder page is hidden.
  - A fixed `AppId` (`InstalledCopy.AppId`) ties every version to one install and one per-user uninstall entry.
  - Windows 10 1809 or later, x64.
  - The installer downloads nothing; the first start is the app's own.
  - `[InstallDelete]` empties `web\`, `inference\`, `es\` and `Fonts\` first, so a new version never mixes with an older one's files.
    It does so only in a folder that already holds Clipper's exe, so `/DIR` pointed at a shared folder empties nothing.
- **The pages (D178, D181).**
  - Inno's dark style on Clipper's surface color (`WizardStyle=modern dark includetitlebar`, `WizardBackColor=#141416`).
  - The side image and the corner image come from `tools/release/build_wizard_images.py`, at 100–200 %, from the icon of 111 A.
  - **Welcome:** on an update, it says «actualizar a <version>».
  - **License:** Apache-2.0 as an information page, skipped on an update.
  - **«¿Cómo quieres usar Clipper?»:** a page of Clipper's own.
    - En su ventana: «CrossVoice Clipper» in the Start menu.
    - En el navegador: «CrossVoice Clipper en el navegador», `Desktop.exe --web`.
    - Las dos: both entries.
    - «Poner los accesos también en el escritorio» repeats them on the desktop.
    - An update starts from the previous choice (`RegisterPreviousData`).
    - Silent installs take `/MODE=app|web|both` and `/NODESKTOP`.
  - **Progress:** on an update it says that Clipper was closed and that the data and the library are not changed.
  - **Finish:** «Abrir CrossVoice Clipper», or «… en el navegador» when only the browser was chosen.
  - Inno's visible Spanish texts are rewritten in «tú» (welcome, license, preparing, installing, finish, exit and uninstall
    progress). Its rarer error messages keep Inno's «usted». Clipper's own texts are the script's `[CustomMessages]` in Spanish and
    English.
- **The language (D179).**
  - A first install uses Windows' language: Spanish or English, English when Windows' is neither.
  - An update uses the installed copy's language (`UsePreviousLanguage`), read from `Inno Setup: Language` in the per-user uninstall
    key.
  - The Engine keeps that value equal to the saved language (`InstalledCopy.SyncLanguage`, Windows only) at each start, at the first start
    and when the language changes.
  - Only a Host that runs from the folder the key names (`Inno Setup: App Path`) writes it, so candidates and the tests never touch an
    installed copy's key.
  - The uninstaller's own language is the one of the last install or update. Clipper's uninstall window reads the key's value and shows
    its texts in that language; Inno's progress window keeps the uninstaller's.
- **Closing a running Clipper.**
  - Before files are replaced (`PrepareToInstall`) and before an uninstall, the script lists, through WMI, the
    `CrossVoiceClipper.Desktop.exe` and `CrossVoiceClipper.Host.exe` processes whose path is inside the install folder. A copy elsewhere,
    such as a candidate, is never touched.
  - An interactive setup asks first. It then asks each Desktop to close (`taskkill /PID`: the window closes and its Host stops) and
    waits up to 20 s.
  - A Desktop still open after that is never ended by an interactive setup, since a clip draft asks before closing. The setup stops with
    «Cierra CrossVoice Clipper y vuelve a intentarlo». A silent setup, with nobody to answer, ends it.
  - The Hosts left, which have no window (the browser version's), are ended at once with `taskkill /F /T`. The Host's job object takes
    the inference process and llama-server with it, and the Engine resumes interrupted work at the next start (§15).
  - Restart Manager (`CloseApplications`) is off.
- **Uninstall (D178 120 B).**
  - Windows' «Desinstalar» runs `unins000.exe /SILENT /CLIPPERUI`; the script rewrites `UninstallString` at the end of the install. It
    shows one window of Clipper's own: the question, that the library is not deleted, and an unticked «Borrar también los datos de
    Clipper». With /SILENT, Inno's own confirmation does not show.
  - It removes the program folder (and what Python wrote in `inference\`) and the shortcuts. **The library is never touched.**
  - With the box ticked, or `/REMOVEDATA` on a silent uninstall, it removes only what Clipper creates in its data folder: `models\`,
    `work\`, `diagnostics\`, `clipper.db*`, `desktop.json`, `host.lock`, `host.json` and `library-move.json`. The folder itself goes only
    when empty, so a library placed inside it survives.
  - Nothing is removed from a drive root or from a folder without `clipper.db`.
  - The data folder is the app's own: `CROSSVOICE_CLIPPER_DATA` when it holds a full path, else `%LOCALAPPDATA%\CrossVoiceClipper`.
  - Running `unins000.exe` directly, without /SILENT, shows Clipper's window and then Inno's own confirmation.
  - Windows 11's Settings asks once before running the uninstaller.
- **The desktop app takes over from a browser version without tabs (D182).**
  - On its start, when the data folder's note names a running web Host, the Desktop sends `POST /control/handover` with the
    launcher secret of the note (`ClipperInstance.HandOverAsync`), behind its loading screen.
  - The Host agrees (202) only with no tab on the event stream, no call in flight and no launch address waiting for its browser.
    It records `host.handed_over` and stops in order. The Desktop waits up to 30 s for its process to end, then starts its own
    Host, which resumes the work: the engine's download from `models_wanted`, an extraction as after any stop.
  - A web Host started by a launcher (`--open`) prints and opens one launch address, so nothing is left «waiting for a browser»
    once its tab has closed. Until 0.21.2 a second, unused one held off both the hand-over and the idle stop for 60 s.
  - Otherwise (409, no answer, still running) the Desktop shows 122 A as before. A browser cannot send it, as with every
    `/control` request.
- **Tests.**
  - C#: the hand-over refused with a tab open and with a launch address waiting, never from a browser, and accepted by a web Host
    without tabs, which stops, frees its note and records why.
  - C#: the installed copy's language value is written only from the folder the key names, only for Spanish or English, once.
  - `tools/release/Test-Installer.ps1`, silent, with test builds (`Build-Release.ps1 -TestBuild`: «CrossVoice Clipper Test», its own
    AppId, never a real install), a temporary install folder, data folder and library, and a Host from another folder running
    throughout. It covers:
    1. installing the older version;
    2. its Host starting with no .NET reachable;
    3. updating while that Host runs;
    4. uninstalling with and without the data;
    5. a folder without `clipper.db` left alone;
    6. the browser-only choice;
    7. the desktop shortcuts, made and removed within seconds.

    Not covered: a Desktop window closing during an update, and Clipper's uninstall window, which needs a person.

## 28. The Linux package (slice S11.3)

What slice S11.3 builds (D143, D184–D187), from the [S11.3 audit](../../crossvoice-clipper/reports/S11.3-AUDIT-20261209.md). Version 0.22.0, done (D188).
Nothing changes for the Windows clients; the Host gains one read-only command line flag.

- **The build.** `tools/release/Build-Release.ps1` makes both releases by default (`-SkipWindows`, `-SkipLinux`; `-AppDir` is Windows
  only). For Linux it publishes the Host **self-contained** for linux-x64 into `artifacts/release/<version>/linux/crossvoice-clipper-<version>-linux-x64/host`,
  with the web client in `host/web` and the inference script, and no `.pdb`. Beside it go `install.sh`, `uninstall.sh` and `README.txt`
  (from `tools/release/linux`, with Linux line ends), `VERSION`, LICENSE, NOTICE, THIRD-PARTY-NOTICES.txt and the 256 px icon of 111 A.
  `tools/release/build_linux_tar.py` writes `crossvoice-clipper-<version>-linux-x64.tar.gz`, since Windows' `tar.exe` records no
  execute bits: 0755 for folders, ELF programs (not shared libraries) and shell scripts, 0644 for the rest, owner root without user names,
  every entry and the gzip header at the last commit's time. Its SHA-256 goes beside it (`.sha256`, as sha256sum writes it). The
  unpacked folder runs where it is. `Build-Candidate.ps1` keeps the bench build with the tests.
- **Prerequisites.** Ubuntu 24.04 or 26.04 (Kubuntu included), x86-64; the NVIDIA driver 570.124.06+ (§17); `libvulkan1` and `libgomp1`
  (llama-server's Vulkan build needs OpenMP, found by the 24.04 check: Kubuntu 26.04 had it, ubuntu-base 24.04 does not); `libicu`, which the Host
  needs (`InvariantGlobalization` is off) and every Ubuntu desktop has. `install.sh` checks them and only warns, since it installs nothing
  with sudo and the app's first start already refuses a PC without a usable GPU.
- **`sh install.sh [--yes] [--desktop | --no-desktop] [<folder>]`**, as the user (root is refused):
  - The program goes to `~/.local/opt/crossvoice-clipper` (D184), or to `crossvoice-clipper` inside a folder given, apart from the
    data folder `~/.local/share/CrossVoiceClipper` (§17). Always a folder of its own, so an update or an uninstall never meets anything else.
    The given folder is resolved to its real path, so a symbolic link in it changes nothing below.
  - A `crossvoice-clipper` folder that exists must be empty or an installed Clipper holding only its own entries. `install.sh` writes
    `INSTALLED` into its copy: the version, then the copy's top-level entries; 0.22.0's first build wrote the version alone, and the
    package's fixed entries stand in for that list. A copy holding anything else is neither updated nor uninstalled; the script says so and
    changes nothing. An unpacked package, which has no `INSTALLED`, is never taken for an installed copy.
  - The copy goes to `<folder>.new-<pid>`, then the old folder is renamed aside, the new one renamed in and the old one removed, so a
    failed copy leaves the installed version as it was. Ctrl+C, a hang-up or a TERM removes the half-made copy and brings back a version
    already moved aside; a later install removes the `.new-*` and `.old-*` folders of one that was cut off. Only a folder that is an
    installed Clipper holding only its own entries is ever removed.
  - On an update, a Clipper running from the install folder is closed first. That is every process of the user whose `/proc/<pid>/exe`
    is inside the install folder, whatever data folder it uses, as the Windows setup lists them by path (§27). After asking, each gets
    SIGTERM. The Host stops in order (§18) and its children die with it (§17); the Engine resumes the work at the next start (§15). A
    process still running after 20 s stops the script. A copy elsewhere, such as a bench build, is never touched.
  - It writes `~/.local/share/applications/crossvoice-clipper.desktop`: `Name=CrossVoice Clipper`, `Comment` and `Comment[es]`, `Exec` the
    installed Host quoted as the Desktop Entry spec asks, with `--web --open` (§18), `Icon=crossvoice-clipper`, `Terminal=false`,
    `StartupNotify=false`, `Categories=AudioVideo;Audio;` and `X-CrossVoice-Clipper=true`, which marks the files the scripts may remove. The icon goes to
    `~/.local/share/icons/hicolor/256x256/apps/`. The menu is refreshed with `update-desktop-database` and, on KDE, `kbuildsycoca6`.
  - It asks «¿Poner también un acceso en el escritorio? [S/n]» (D186), yes by default on a first install and, on an update, yes when one
    exists. The shortcut is the same entry in XDG's desktop folder, executable, marked trusted for GNOME's desktop with `gio`.
  - It never touches the data folder or the library.
- **`sh uninstall.sh [--yes] [--remove-data | --keep-data]`**, copied into the install folder; from an unpacked package it refuses
  and names the installed one, and a copy holding anything else is refused as above. It first asks «¿Borrar también los datos de Clipper
  …? [s/N]», no by default, before anything is closed or removed, so Ctrl+C there changes nothing. With yes, a Clipper from another folder
  (a bench build) that holds the data folder, from its `host.json`, stops the script with nothing changed. It then closes a running Clipper
  as `install.sh` does. It removes the menu entry and the desktop shortcut (only files with Clipper's mark), the icon and the program. With yes, it removes only what Clipper creates in the data folder, as the Windows
  uninstaller does (§27), and the folder only when left empty. Nothing is removed in a folder without `clipper.db`, nor in `/` or `$HOME`.
  The library is never touched.
- **Their language (D185).** The root and x86-64 checks speak the system's language, before any program of the package runs. Then Clipper's saved language, read by the package's own Host with `--saved-language --data <folder>`
  (`SavedLanguage.Read`, read-only; it prints `es`, `en` or an empty line and starts nothing, since the shell has no `sqlite3`). Otherwise the
  system's: Spanish for `LC_ALL`, `LC_MESSAGES` or `LANG` starting with `es`, English otherwise. The texts are one table per script in both
  languages; the menu entry's comment follows the desktop's language.
- **The data folder** the scripts use is the Host's: `$CROSSVOICE_CLIPPER_DATA` (a relative one from the current folder), else
  `$XDG_DATA_HOME` (when absolute) or `~/.local/share`, plus `CrossVoiceClipper`.
- **Exec quoting.** Inside the quotes `"`, `` ` ``, `$` and `\` take a backslash, and the value's own escaping doubles every backslash
  again (four for a literal backslash); `%` is doubled.
- **Tests.**
  - C#: `--saved-language` prints nothing before a first start and the saved language after it, creating nothing and writing no note.
  - `tools/release/Test-LinuxPackage.sh`, on the Linux PC with `HOME` pointed inside a work folder under `~/clipper-bench`, so the real menu,
    desktop, data and library are never touched. Its 55 checks cover:
    1. the archive's modes, owner and contents, and the unpacked Host running;
    2. a first install with the system's language: menu entry valid by `desktop-file-validate`, icon, shortcut, no data folder created;
    3. an update from a newer package, data and library byte for byte unchanged, nothing left beside the install folder;
    4. the saved language over `LANG`;
    5. an update while the installed Host runs, which is closed and frees its note;
    6. a folder that is not Clipper refused, and the package's own `uninstall.sh` refused;
    7. uninstall keeping the data;
    8. uninstall removing it, with a library inside the data folder surviving;
    9. a data folder without `clipper.db` left alone;
    10. a folder with spaces given on the command line, its other files kept by an update and an uninstall;
    11. a file that is not Clipper's in the install folder, refused by both;
    12. a copy with the version alone in `INSTALLED` updated;
    13. a folder reached through a symbolic link, its running Host still closed;
    14. `--remove-data` refused while a Clipper from another folder holds the data;
    15. the questions in a pseudo-terminal (`script`): «n» to the shortcut, «n» to closing Clipper, then the data question and Enter.
  - `tools/release/Test-Ubuntu2404.sh` (D187): Canonical's ubuntu-base 24.04 root file system, checked against its SHA256SUMS, with
    `libicu74`, `libvulkan1`, `libgomp1` and curl added inside it, run with `bwrap` as an unprivileged user. It installs the package, starts the Host,
    opens its launch address and reads the page and `/api/status`, and runs the engine's Python imports, llama-server, FFmpeg, Deno and yt-dlp
    from a models folder mounted read-only, with the GPU passed through when present. This is a container check: glibc 2.39 and 24.04's libraries,
    the host's kernel and driver, no 24.04 desktop.
  - `tools/release/check_link_trash.py`: a live check with an installed package and a data folder whose `models/` is hard-linked. It
    adds a link to a project and waits for yt-dlp, with the pinned Deno Clipper always gives it, and FFmpeg to make the FLAC copy (the
    language waits for the audio models when that data folder has not provisioned them). It then deletes the project without «permanent»
    and reads its freedesktop.org Trash entry.

## 29. Public repository, CI and signing (slice S11.4)

What slice S11.4 builds (D189–D195), from the [S11.4 audit](../../crossvoice-clipper/reports/S11.4-AUDIT-20261209.md). Version 0.23.0.
Nothing changes for the user apart from the version notice now reading the real repository.

- **The repository.** `CrossVoice/CrossVoiceClipper` on GitHub (D190). `UpdateCheck.RepositoryLatest` is
  `https://api.github.com/repos/CrossVoice/CrossVoiceClipper/releases/latest`; GitHub's «latest» is the newest published release, never a
  draft or a pre-release, and until the first one it answers 404, recorded as information (§16). `CROSSVOICE_CLIPPER_RELEASES_URL` still
  overrides it, and the web fixture and the tests never read it (they pass their own source or none). NOTICE names the author and the
  repository's address (D175).
- **Signing (D189).** `tools/release/Sign-Files.ps1 -Mode real|test -Files …` signs in **one** `signtool` call (the Windows SDK's x64
  one, its SHA-256 printed): `real` picks the Certum certificate of the SimplySign virtual card by its SHA-1 thumbprint from the current
  user's store, with SHA-256 digests and Certum's RFC 3161 timestamp (`http://time.certum.pl`); `test` uses a throwaway PFX made by
  `New-TestCertificate.ps1` (OpenSSL, 60 days, never imported, in `.local/publish/test-cert`), with no timestamp. A file that is already
  signed is refused, and each file is checked afterwards (signer thumbprint; `Valid` and timestamped in real mode).
  `Build-Release.ps1 -Sign real -Thumbprint <sha1>` (or `-Sign test`) signs every PE file of `app\` that carries no signature (Clipper's
  own and the unsigned third-party ones such as `e_sqlite3.dll`; Microsoft's runtime files are already signed and left as they are),
  refuses to go on if any is left, then passes Inno Setup a `clipper` sign tool (`/DSigned=1`, `SignTool=clipper`,
  `SignedUninstaller=yes`) that calls `Sign-Files.ps1` for the uninstaller and the setup. `Test-Installer.ps1` checks that a signed
  setup installs an uninstaller and programs signed by the setup's own signer.
- **CI** (`.github/workflows/ci.yml`), on every push to `main`, every pull request and by hand, read-only permissions, actions pinned to
  commit hashes: on `windows-latest` the whole solution in Release (warnings are errors), the suite with `--evidence`, the web build and
  Playwright with Chromium against the Release test program (Firefox on Windows Server has no audio device, so a played clip never
  ends; Firefox runs on my PC); the checks resolve their temporary folder to its real path, since the runner names it in the short
  8.3 form; on `ubuntu-latest` the test project (Engine and Host; the WPF Desktop is
  Windows only), the suite, the web build and Playwright with Chromium. The results are kept 14 days as workflow artifacts. Nothing needs a
  GPU, a model or a model host.
- **Release drafts** (`.github/workflows/release.yml`, D191, D192), on a tag `v<major>.<minor>.<patch>[-suffix]`: the tag's numbers must
  equal `Directory.Build.props`'s version; `Build-Release.ps1 -SkipWindows` builds and tests the Linux package; `gh release create`
  makes a **draft** (a pre-release for a suffix such as `-rc.1`) with the tar.gz and its `.sha256`, with the job's own token
  (`contents: write` on that job only). The Windows setup is built and signed on the author's PC and added to the same draft; publishing
  is a manual click.
- **Checks of the repository's content.** `tools/publish/scan_history.py <repo> --private <patterns.json>` reads every blob reachable
  from every ref, every commit's identity and message and every ref name. Generic rules (user folders, Linux homes, emails, private IPv4
  addresses, tokens, keys, paths that must never be in history) and private patterns from a file outside Git (names,
  user names, whose values are never printed) apply to every version; rules marked `"scope": "tree"`
  apply to the last tree and to commit messages. Known invented examples are allowed by exact value. `tools/publish/check_workflows.py`
  parses the workflows and checks their triggers, permissions, pinned actions, expression contexts and the repository paths they name,
  since `actionlint` and `act` are not available here.

## 30. Report on GitHub (slice S11.4b)

What slice S11.4b builds (D197–D199), from the [S11.4b audit](../../crossvoice-clipper/reports/S11.4b-AUDIT-20261209.md) and screen 121 B
and sheet 122 of its [mockups](../../design/s11.4b-github-20261209/README.md). Version 0.24.0. Clipper sends no report: the sending code,
its routes, settings and texts are gone, and S10's preview and replacer (§16) remain.

- **The text** (`Engine.Client.ReportIssue`, and `issues/text.ts` `issueText` in the web client, which writes the same):
  English, for whoever reads the issue. A heading, one line, then one fenced code block with Clipper's version and the interface
  language, the OS, the graphics card with its memory and driver, the count of errors and warnings of the last 7 days, and one block
  per event: its UTC time, level and code, its English title on one line, its data on one line, and its detail (continued lines
  indented) or «‹a tool's text, left out›». The fence is longer than any run of backticks in the text, so nothing in it renders as
  Markdown or mentions a user. Control characters, direction marks and half characters are left out. The replaced words are asked in
  English («‹file 3›»). The newest events that fit in 60,000 characters go (GitHub refuses a body over 65,536), and the count line says
  «the newest N go».
- **Desktop** (`ReportWindow`, `ReportViewModel`, 121 B). The diagnostics window's «Informar en GitHub» opens it, modal and one at a
  time. It gathers the preview when it opens, shows the text read-only and selectable, the size, «Nunca se incluyen…» and «Las
  incidencias de GitHub son públicas»; «Copiar» puts it on the clipboard («Copiado» for two seconds); «Copiar y abrir GitHub» also opens
  `https://github.com/crossvoice/CrossVoiceClipper/issues/new?template=bug_report.yml` in the default browser and closes. When the
  clipboard fails, the text is selected, «No se pudo copiar» shows and GitHub is not opened; a preview that could not be gathered offers
  «Reintentar».
- **Web** (`issues/ReportDialog.tsx`). The same as a dialog over «Incidencias», with `navigator.clipboard.writeText` and a new browser tab
  (`noopener`).
- **The issue form** (`.github/ISSUE_TEMPLATE/bug_report.yml`): what happened, the steps, the diagnostics to paste and where Clipper runs;
  blank issues stay allowed for suggestions.
- **Network.** Besides model and tool downloads and the links added as sources, Clipper's contacts are the anonymous release check (§16)
  and, since M6.2, the wiki requests of an assistant's template (§40, D272). The address of the new issue carries no data.
- **Tests.** C#: the exact text for one preview, no card and no events, the 60,000-character cut keeping the newest, a fence longer than
  the text's backticks, titles and data on one line, control characters left out; the Host keeps only the preview route. Playwright, in
  Spanish and English: the text with the replaced words and the tool's text left out, «Copiar» (the clipboard's text checked with
  Chromium), «Copiar y abrir GitHub» opening the issue address and closing, a refused clipboard selecting the text without opening
  GitHub. ui-render: 101 A with the new button and 121 B in both languages, checked for the names it must not hold.

## 31. The phrase composer (slice N2)

What slice N2 builds (D212–D220), with the automatic pass as D317 leaves it, from the [N2 audit](../../crossvoice-clipper/reports/N2-AUDIT-20261210.md) and screens 155 A, 156 A
and B, 157 C, 158 A, 159 B, 160, 161 and 162 C of its [mockups](../../design/n2-phrase-composer-20261210/README.md). Clipper composes new lines
for a character only from runs of words the character said, montages them from the real audio and keeps them apart from real clips,
always marked. A composed line is a new sentence in a real voice; nothing in it is synthesized or retimed. Loose pieces are joined with a 10 ms
crossfade; the automatic pass joins inside one scene, where the ear does not hear it (D317).

- **The inventory** (`Domain/Composition`, `ClipperEngine.Composer`). A character's inventory takes every phrase of a current file whose
  voice recognition gives that character with the certainty a clip needs to publish on its own (labels, answered sources and sure matches;
  a doubtful voice and a phrase marked «con ruido» stay out, except a phrase of a clip published with that character, D222), in a category or not, with its words (`phrases.words`, S5). It is built
  from the stored data, one part per phrase (§32), and kept in memory while the same phrases make it and their files stay as they were
  prepared.
- **The cut rule** (audit §5 A). faster-whisper's word edges are 100–200 ms off, so a pause is looked for in the audio: the S3 peaks file
  (one byte per 10 ms frame of the 48 kHz copy) around each word edge, within 200 ms (350 ms before a phrase's first word and after
  its last) and never past the neighbouring words or phrases. A pause is at least 120 ms (longer than a consonant's closure) of frames at or below the phrase's level (its 90th-percentile peak) divided by 16 (about −24 dB); frames
  outside the audio count as quiet. A run is words `i..j` of one phrase (at most 10, within the clip limit, D19) with a pause before
  and after, and at least 80 ms of voice between them (frames above the quiet level), and 30 % of its words' span as faster-whisper
  times it (a word Whisper places in a silence otherwise gets two pauses in that one silence and a piece with no voice), and at most 1.6
  times that span plus 150 ms (more means the pauses are not the words' own and the piece says something else); its piece
  keeps up to 100 ms of the first pause and 150 ms of the second, never more than two thirds of either, measured from each pause's edges
  narrowed to where its frames reach twice its own median (a soft ending stays in the word, D219); a run ends only at a pause of
  at least 200 ms or the end of the audio, so a word another follows at once is never the end of a piece. A piece's edges can be dragged by hand
  up to 500 ms from its run's (162 C, D220); every piece a client sends back must be within that of one of the character's runs, and
  carries its run's words (`ComposedPieceRef.Key`), so an edge dragged towards a longer run of the same file still resolves to its own. A «word» without a letter (a number Whisper heard,
  «-11?») is never part of a run. A word is cuttable when it is a run on its own; the others can still be part of a longer run. Runs with the same words are takes of one piece, cleanest first (D214): a
  score of 0–100, the voice's level against the mean peak of the two pauses around it (0 at 6 dB, full at 30 dB) times one minus the
  stronger of the music and effects scores of S5's sound windows over it; the surer transcription breaks a tie. The inventory's signature is a hash of its run keys.
- **The grammar** (`Composition.Grammar`). llama-server's GBNF: `root` is six lines, `line ::= piece (" " piece){1,11}` (two to twelve runs: one run alone is a line the
  character said, not a new one, more made a category's lines loose fragments, D215, and a joke needs more, D220); for a request each
  line comes after a free `idea ::= "idea: " [^
]{1,300} "
"` where the model says what the line means and which fragments carry it
  (D220), `piece` is a
  trie of the runs' words (each word a quoted literal, a shared beginning one rule), lowercase and without punctuation; at most 4,000
  runs, the shortest first. A line the model writes is split back into the fewest runs that say it (`Composition.Segment`, dynamic
  programming over runs of up to 10 words); the same split serves a typed line, whose words no run says are listed as missing.
- **The model's side** (`IPhraseComposer`, `LlmPhraseComposer`). One chat request with the grammar for six lines (three are kept), temperature 0.6, thinking off; a short sentence of 3 to 15
  words for a category, as long as the request needs and no longer for a request (a joke usually two to five fragments, ending once its
  idea is said); a new seed each request; the
  prompt gives the character, the category's English texts (D101) or the request, a sample of up to 800 runs and the lines to avoid. The
  language model loads as for extraction (`LlmEndpointAsync`); one that cannot load raises s8.1's failure. This short prompt serves
  a request when the loaded context is the model's own 4,096 tokens.
- **The grounded Compositor** (D232, `PhraseComposer.Grounded.cs`). With a context of 8,192 tokens or more, a request is built from the
  material, not from a sample: the character's complete runs of four words or more (a whole phrase, or a sentence from its capital to its
  full stop), ranked by content words, the character's frequent words, an exclamation or question, takes and cleanness, at most two with
  the same first two words and none sharing most of its words with one already chosen, up to 48,000 characters as the context allows; a
  glue list of up to 60 vocatives, interjections and one-word answers marked «rhythm, not meaning»; and, from one call per character and
  inventory kept in memory, ★ on up to 24 runs that land as punchlines and three worked examples from its own runs. Each round makes two
  calls with that shared prefix: the ideas (six, each with a punchline bound by the grammar to the runs, the punchlines already used in the
  session listed as such), then, after the runs holding each idea's words are retrieved from the whole inventory (20 per idea, more of its
  words first), the lines with the request grammar. A line that opens with the character's name, when the request does not name it, loses
  it. The review gives the part that fails (`situation`, `escalation`, `turn`, `sense`, `none`) before its reason; it is stored apart
  (`ComposerLogLineDto.Part`), and the next round gets the earlier rounds' lines with their scores and reasons. `ExtractionOptions.ClassicComposer`
  keeps the short prompt for checks.
- **The language model's context** (D232, `LlmContext`). A load tries 32,768 tokens, then 16,384 and 8,192, while the model runs out of
  memory or leaves the card (its memory minus the server's, Windows' GPU counters or nvidia-smi) less than 4.5 GiB, and ends at the model's
  own context. The context that fitted is stored per model as `llm_context:<id>` with the card's name and memory, and the next load on the
  same card starts there; `models.llm_loaded` records it with the contexts that did not fit (`tried`). Measured on the RTX 5090: Qwen4-35B-A3B
  IQ2_M uses 16.2 GB at 32,768 tokens, Qwen3.8-27B Q6_K 25.1 GB. Since M1 a model that does not fit whole loads with llama.cpp's fit
  (§8) and tries no context above 8,192 (`LlmContext.FitContexts`): with part of the model in system memory a larger context costs more
  speed than it brings (Qwen4 IQ2_M at a floor card's room: 1,208 s at 32,768 tokens, 881 s at 8,192, the same answers), and 8,192
  still gives the grounded Compositor its prompt.
- **The montage** (`MontageAsync`). Each piece is cut from its file's copy (`IClipAudio.CutRawAsync`), cleaned on its own with
  MossFormer2 when the project cleans noise (D103; cleaned as one line, a piece in another voice could be erased, D222), brought to the
  line's loudness (`Composition.MatchLoudness`: the median of the pieces' voiced levels, ±12 dB, never clipping), joined in C# with a
  10 ms linear crossfade and faded at the ends, written as a float WAV, and trimmed to a 48 kHz PCM16 master with FFmpeg's fades. The copies are counted as decodes, so a move or a removal waits.
- **Storage** (project schema 10). `composed_clips`: id (`k` and 19 hex digits of the character and the pieces' files and edges, so the
  same montage is the same clip), character (`ON DELETE SET NULL`), category (null for a line from the Compositor until it is
  published), text and its key, translation, state (Pending, Published, Rejected), origin (`Pass`, `Request`, `Typed`), model, cleaned,
  master (`composed/<id>.wav` in the project folder), its SHA-256 and duration, the pieces as JSON (file, edges, words, phrase, the file's
  and source's names and origin, kept for when the source goes), reviewed and date. Extraction, reclassification, «Volver a extraer»
  and S9's retention never touch it; retention removes composed masters no row names.
- **The automatic pass** (`ComposeStepAsync`, `ClipperEngine.Scenes`, `Domain/SceneJoins`, 155 A, D317, D320). It joins from two to four parts a character said in one scene, where all of them sound alike. The runs, the grammar and the montage of loose pieces above serve the Compositor only; the Compositor has these lines too (D319).
  - **When.** A global setting, off by default, with a per-project override stored as `composition` in `project_settings` (D14's pattern). In the extraction worker, after a requested reclassification and before missing translations, once the open
    project's running queue has no file on its way, for each character whose signature (the revision of the rules, its phrases, the active speech categories with their texts, and the most lines per category) is not the one stored in `composition_tried`. Without an active speech category it makes lines too: they are the inventory's alone (D320).
  - **Sentences.** The phrases the inventory takes are split where a sentence ends, and one that goes on into the next phrase in the same breath is put together. Only words the transcription is sure of are used.
  - **Two kinds of join.** *Pause*: a sentence of three words or more, a pause, and one of two or more, each of 0.7 to 4 s, with 1.5 to 45 s between them in the file. *Word*: two sentences of three words or more that start under 60 s apart and share a word, with two words or more before it; the first
    goes up to that word, the second goes on from it, and the line says it once. The line has 4 to 14 words, and is never one the character already said, nor two sentences it said in a row anywhere. Sentences end with the marks of every script (`。`, `？`, `؟`, `।`…); «Mr.» and the like end none.
  - **A word said alone** («Absolutely.», D320) is a sentence too, from 0.2 s on, and goes in a *pause* join before or after another in either order; not one left hanging («I...»), nor two of them together.
  - **Longer lines** (`SceneJoins.Longer`, D320): a sentence entered by one join is left by the next, up to four parts, 18 words and 8 s. Between its two joins some of its own has to be heard, two words and 180 ms when both are inside a word. Any two of its sentences are under 60 s apart and as alike as two joined
    with a pause, also the ones that do not touch. It can come back to a sentence only further on in it, inside a word both times. A line already said, or a sentence with less in it, is none. At each length the 600 that sound best go on, in turns by how many of their joins are inside a word, with one sentence in 12 at most.
  - **The sound decides** (`scene_fit` in the inference process, numpy and scipy, no model; about 2 s for two characters). A shared word is compared in steps of 10 ms: 24 bands over 70 ms and the pitch, and the cut goes where the two takes are most alike; over 8.1, or with a pitch jump over 2.5 semitones, it
    is left out. Two sentences go together with 6.5 dB or less between their tones, 4 semitones between their pitches, and 5 dB between their loudness and between what is behind them. Of each character the 1,000 best of two parts stay, half of each kind when there are more, and apart from them up to 200 with a word said alone and 600 of more than two parts.
  - **The language model chooses.** It scores each line from 0 to 10, 20 in a request and 60 in a step: 7 is enough for a pause and 8 for a word, where at 7 it lets broken lines through, and for a line of more than two parts. Those are read again, alone (`WholeAsync`): whether the line is whole and natural, and whether each of its sentences is, one yes or no each; the least sure of the answers, by the model's own probability of «yes», has to reach 0.92. The classifier gives a category to the ones that pass; when it names one for only part of the line, the one that takes in most of it counts. A line it finds none for takes the category of a phrase of its own that has a sure one already: the longest that is a whole part of the line, or at least half of its words, and holds nothing outside it. Without either, the line is only for the Compositor's inventory. A line it gives no answer about is not scored: it is left for the next start. Scores, categories and why a line
    was left out are kept in the project (`composition_scene:<character>`), so only new lines are read again; with other categories, only the category is asked again.
  - **Making a line** (`scene_join`). The scene around its parts is read with 2 s on each side, 4 when its echo is taken out (§57), and cleaned whole. A pause lasts the character's own median between two sentences in a row (between 150 and 500 ms; 400 with fewer than 10 of them), 0.6 to 1.4 times that by how fast the
    two are said, and is made of the scene's own quiet. In a shared word the second wave is moved up to 7 ms to run with the first, each part is brought half way to the other's loudness, and they are faded over 12 ms. In a longer line each join is made on the sentence as the one before left it, with its loudness going from one to the other. The line starts and ends as the clip of one phrase does (§58).
  - **Left out for good:** a part the cleaning takes more than 2 dB off (`noisy`), a first sentence still sounding where it should end two waves under 0.5 of likeness at a voiced cut, or two joins of a sentence that leave nothing of it between them (`join`), and a line that, transcribed again, is more than one letter in six away from its text (`heard`).
  - **How many.** Up to `CompositionPerCategory` per character and category (at least 3, 100 by default), the best read first; a sentence is part of three lines at most; a line nearly repeating another of its category (one holds all the other's words, or they share 60 % of them) waits. Rejecting a line, or approving it
    with another character or category, lets another in (D217).
  - **In the inventory** (D319). With the Library's lines done, the others that read well (no category, a category without room, a line nearly the same as another, a sentence in three lines already) are made eight at a time with the same checks, best read first and, of those, the ones with fewer joins. Of the lines with more than two parts or a word said alone, one is made for the same words in any order (D320). Each is a `JoinedLine` of the character: its text, its pieces and its own sound in
    `composed/inventory/<id>.wav`, listed as JSON in `composition_inventory:<character>`, with no row in the Library. When a place in a category is freed, its line goes to the Library with the sound it has. «Volver a componer» drops them, except the ones a line of the Library made in the Compositor uses; opening the project or removing a source drops the ones whose file or sound is gone, and the sounds no line names.
    `SceneJoins.Revision` is in the pass's signature, so a project finished before makes them when it is opened, with the scores and categories it has.
  - **Stored** as the others, origin `Pass`, with its pieces, each after the first with its `Join` (`pause` or `word`). Its master is its sound: the editor plays it, and shows its pieces without takes or edges to drag, since another take would be another scene. A line of loose pieces made before stays as it was. A phrase of a doubtful voice (D230) takes its lines away, and none is made with it, unless it is also in a clip published with that character (D222).
  - **Watched and repeated.** One step at a time, so a pause or a cancel stops it at once (it borrows the queue's stop). Each step's lines, scores and outcomes are kept in memory, the latest 60 per project, and served by `GET composition/console` for «Ver el modelo». «Volver a componer» (`POST composition/recompose`,
    D217) removes the pass's pending lines with their masters and composes again: the lines joined inside a scene can come back, since a character has only so many, and the ones of loose pieces never do (`composition_retired`, D218); approved, rejected and the Compositor's lines and every real clip stay. `CompositionDto.PendingPass` counts the lines it would replace. Both clients offer it once every file is done and there are lines to replace, or the pass is done, whatever the pass is doing;
    asked for while the queue is paused with every file done, it goes on as «Reanudar» does, and after a cancel it waits for «Extraer».
  - **When it fails.** A model that does not load pauses the queue with its reason, as extraction does. A file that cannot be measured or a line that cannot be made is left out until Clipper starts again and the others go on (`composer.pass_failed`); when every file fails, or every line of three steps in a row,
    the character waits until then or until it says something new. A step measures a whole file, so moving or removing files stops it, and it is done again after. `ExtractionDto.Composition` gives the stage (Waiting, Inventory, Proposing, Montaging,
    Storing, Done, and Paused when the queue is paused with lines still due), the character, how many of its possible lines are settled, and each character's words, runs and composed lines.
- **The Compositor** (157 C, 158 A). `GET composer` (characters with an inventory, the active model, whether the model can be asked),
  `GET composer/voices/{id}/inventory`, `POST composer/propose` (three lines without a category, the ones shown before left out),
  `POST composer/cover` (a typed line), `POST composer/audio` (the whole montage of a line or a piece, raw PCM, not cleaned or stored) and
  `POST composer/save` (pending, without a category). Every piece a client sends back must be one of the character's current runs.
  The inventory panel (169 A, D233) shows only what the montage can cut: `InventoryDto.Phrases` lists every run with its best take
  (shortest first), `Whole` counts the runs some take of which is a whole phrase, and the words come with their cuttable mark. The
  clients show «Frases» (the runs, each with ▶ and + into the line at the caret, sorted shortest first, longest first or A–Z) and
  «Palabras» (the cuttable words, a click inserts one; a switch also shows the words said only in fluent speech, dim). `Version` (a hash
  of the words and each run's best take, also on `ComposerCharacterDto`) lets a client read the inventory again only when it changed.
  The lines joined inside a scene are among them (D319): `ListedJoins` takes the Library's (also approved, never rejected) and the inventory's own, leaves out a line rejected or removed, a file that is gone and a doubtful voice (D230), and keeps one of each text that is no run already. Each is an `InventoryRunDto` with `Join`: each of its joins (`Places`: its kind and the shared word),
  its length and its pieces, which a client plays and sends back together; `Joined` counts them, apart from `Runs`, and the version covers them. A typed line is cut in runs and joined lines, these of up to 18 words, the longest that fits first. The pieces in a row that are a joined line are one stretch of the montage: its whole sound, without taking its echo again nor cleaning it twice, and one stretch
  when the tone is evened (§56); `ComposedPieceRecord.JoinMs` keeps its length. Alone, it is stored as it is. «Proponer» and «Usar» only use runs.
  For a typed line with missing words, `ComposedLineDto.Swaps` offers up to three runs per missing word (`Composition.Swaps`): each stands
  for the longest stretch of the line's words around the missing one that it says in a row (words as compared), the runs that stand for
  more of the line first, then those with fewer words of their own, then the shorter; «Usar» puts the run's text in that stretch's place
  (lowercased inside the line, «I» kept, with the stretch's own closing stop when the line goes on) and the line is montaged again.
  While a request runs (D229, 168 A), the Engine keeps its live state per project in memory: the round of how many, the stage (writing or
  reviewing; for the grounded Compositor, D232, preparing a character's material once, writing the ideas, building the lines, reviewing),
  when it started, the lines wanted and how many reached the review's bar, and each round's lines so far with their outcome and
  score. It is replaced after each round is asked, written and reviewed, announced by `composer.progress` (data: project), read by
  `GET composer/progress` (`ComposerProgressDto`, not running when none runs) and dropped when the request ends, however it ends. The clients
  read it on that event while their request runs and show it as the model's live console in the proposals' place; the elapsed time is
  their own clock. No token is streamed: the console moves by round and review.
  The GPU does one thing at a time (D238): a request that starts while the project's extraction runs pauses it, and «Extraer» or «Reanudar»
  during a request leave it paused; the request resumes it when it ends, however it ends, unless it was paused before. While a request runs
  the project banner is the request's, with «Pausar», «Reanudar» and «Cancelar» in the extraction's place (`POST composer/pause`, `resume`,
  `cancel`, each answering `ComposerProgressDto`, whose `Paused` says it is held). «Pausar» cuts the model's running call, which runs again
  from its start on «Reanudar»; earlier rounds are kept. «Cancelar» ends the request with `ComposerProposalsDto.Cancelled` and no lines.
  The loose words' kinds (D242): `GET composer/voices/{voiceId}/word-kinds` answers `WordKindsDto` (each cuttable word's kind, `noun`,
  `verb`, `adjective`, `pronoun` or `other`, and `Tagged`). The kinds are kept by word in the project's settings (`word_kinds:<voice>`);
  only words not kept yet go to the active model, in batches of 40, each with a line the character said it in, under a grammar that
  allows only the five kinds. Nothing is asked with no model or while the project's queue works; the clients ask when «Palabras» shows.
- **In the Library** (156 A and B, 159 B). Composed clips are `ClipDto`s with `Composed`, `Pieces` (each with its takes) and `Origin`, an
  empty file id and edges 0 to their duration; their pending reason is `composed`; `ClipLibraryDto.Composed` counts them. Approving
  (`clips/{id}/save`) needs a speech category and publishes; rejecting and recovering work as for any clip; there is no undo.
  `clips/{id}/pieces` montages the clip again with other takes or dragged edges (a piece sent without its key takes the stored one; an edge goes out at most 0.5 s past its run's and in as far as the piece keeps 80 ms, D239). Coverage is computed by the clients from the list: each cell's published clips of the character and category,
  real or composed, and its pending composed lines. The take arrows act only on a pending composed clip.
- **The clients.** Desktop: `ComposerViewModel` and `ComposerView` (the Compositor and its editor), `ComposedTemplates` (the mark, the
  piece row with its takes and «Recambios»), `ComposerNoticeDialog`, and the composed parts of the Extraction, Library, Settings and project
  settings view models. Web: `composer/` (model, page, parts, notice) and the same pages. Both follow one behavior; the web's composer
  spec (Playwright, Spanish and English, the `composer` fixture scenario) and the Desktop's off-screen renders check it.
- **Exports** (audit §3). A published composed clip with a character and an active category is exported like a clip, numbered in its
  character and category's series (D118), with `_compuesta` before the extension; the catalog gains `composed` and `pieces` (source,
  start, end, words), and the CSV two columns; a `.cvo` variant is named after the file, so the mark reaches Overlay.
- **The notice** (160, D213). `ProcessingSettingsDto.ComposerNoticeSeen`, set by `POST settings/composer-notice`; the clients show it
  once, when the global setting is turned on.
- **Tests.** C#: the cut rule on synthetic peaks (a real pause where Whisper puts touching words, fluent speech, the clip limit), the
  inventory (counts, cuttable words, takes, the signature), the grammar and the split, the crossfade, the scene joins (sentences, both kinds, the limits heard, other scripts), the pass (off by default, lines per character
  and category stored apart, each read, made and listened to once, what fails left out, a rejected line never again, a model that does not load pausing the queue, the project override), the Compositor and approving with a category, the
  inventory's runs, whole phrases and version and «Usar» (D233), its joined lines played, typed, mixed, made again and swept (D319), and the
  export marks in the name, the JSON and CSV catalog and the `.cvo`.

## 32. Large projects (slice M2)

What slice M2 builds (D248, D249), from the [M2 audit](../../crossvoice-clipper/reports/M2-AUDIT-20261217.md) and screens 176 D, 177 A,
178 B and 179 A with B of its [mockups](../../design/m2-large-projects-20261217/README.md), so a project ten times my Futurama copy (68,868 clips,
642,320 phrases, 1,240 «No es de la lista») opens and is reviewed without the Engine's lock held for tens of seconds. Measured on that copy
in the [EXPERIMENT_LOG](../../crossvoice-clipper/EXPERIMENT_LOG.md) (2026-12-18).

- **Recognition gives the same answers, faster** (`Domain/VoiceRules`, `ClipperEngine.Voices`).
  - *The rejections laid out for speed* (`FingerprintSet`): the «No es de la lista» fingerprints are packed eight at a time, dimension by
    dimension, and four phrases are compared with each pack in one pass (AVX2 with FMA, the runtime's own `Vector256`; a plain multiply and
    add elsewhere). Reading the pack once for four phrases is what made it fast: one phrase at a time, the 830 KB of fingerprints came from
    the processor's second-level cache for every phrase. `System.Numerics.Tensors` would have added a package for the same arithmetic.
  - *Exact answers:* the single-precision sums only choose the candidates. Every fingerprint whose sum is within eight times the sum's
    error bound (`size × 2⁻²⁴ × |phrase| × |fingerprint|`) of the best one is compared again with `VoiceMath.Dot` in double precision, and
    the highest of those is the answer, so the maximum, the lead and every decision are the plain loop's to the last digit (a fingerprint
    of another length or holding a value that is not a number is compared one by one, as before). Checked phrase by phrase on copies of
    Futurama (64,232 phrases) and «Rick and Mory» (36,805, with the classifier of D234): nothing changed.
  - *Matched in parallel* on every core, in chunks.
  - *Each file read once per preparation:* recognition keeps each file's phrases (`FileVoices`) with a stamp of its preparation (identity,
    state, time) and of its style runs (D234); a rebuild reads the voices data without phrases and only the phrases of files prepared, or
    given their style, since, on several connections at once when there are many. A file's matches are kept for the answers they were
    worked out with (`SpaceKey`: the characters' strictness, every answer's fingerprint and style, Settings' values), for the last two sets
    of answers, so a file prepared later, a source renamed or a style run matches only what is new. A strictness only tried (D87 point 8)
    is not kept.
  - *The meter's earlier recognition* (D93) is built when the meter is read, as the phrases it gave each character, not as a second whole
    recognition with every rebuild; the extraction read works it out beside the characters' inventories.
- **Inventories by part** (`Domain/Composition.Part`, `Merge`, `ClipperEngine.Composer`). A character's inventory is put together from one
  part per phrase (its counted words and the runs cut from it), kept per file while the file stays as it was prepared, so publishing a clip
  or preparing a file cuts only the phrases that are new to it. The parts of every character are cut in one pass over their files, a few
  files per core, each core with one connection (`ProjectStore.Reader`, read through SQLite's memory map); only the chosen phrases' words
  are read and decoded. The characters' phrases are kept with the recognition in the inventory's order, and the inventory's key holds
  the phrases and their files' stamps. The clips an inventory reads come without their text (`ReadClipVoices`); a special-sound window
  lookup looks only at the windows that can overlap the span.
- **The Library read since a revision** (`GET …/clips?since=`, `GetClipsSince`). Every «clips.changed» (D231) records, in a journal of the
  last 512, what it touched (`ClipSelection`): some clips by id (a decision, a translation, a reclassified chunk), every clip of a file (its
  extraction, its translations) or every composed clip (the Compositor's pass); nothing (reclassification's progress); or it cannot say
  (a source removed, the whole Library extracted again). A read since a revision the journal still reaches answers only those clips, with
  the whole Library's counters, choices and revision (`Partial`, `ChangedItems`, `ChangedClips`, `ChangedComposed`); otherwise the whole
  Library. A partial read builds only the clips it answers; the counters and choices come from every record. A client reads since its
  revision on «clips.changed» and the whole Library for anything else (a tab opening, another event, the language), and merges a partial
  answer in time linear in its rows: a shown clip keeps its place when it comes again, a real clip of a changed file, a clip named as
  changed or (after a change of the composed lines) a composed one that did not come again is gone, new real clips go first and new
  composed ones last, as a whole read orders them.
- **The clients' tables.** The Desktop's `ListSync` works with a dictionary, and replaces the rows with one Reset
  (`ResettableCollection.ReplaceAll`) when more than 64 rows come or go or the survivors change order; the Library's table and «Cobertura»'s
  list use it, and the Library's table virtualizes with recycling. The web client draws only the rows in view (`windowing.ts`). In
  Fuentes, a folder of more than 200 files opens folded, its rows built only when it unfolds, in a list of its own that virtualizes (both
  clients).
- **Folders** (176 D, 177 A; `ClipperEngine.LargeProjects`). `CheckSourceFolder` (`POST …/sources/folder-check`) counts a folder's audio and
  video files and their bytes outside the Engine's lock, and says why it would be refused: `source.folder_too_large` above
  `SourceFolderLimit` (1,000), or `source.folder_in_library` when the folder or any folder above it is the library root or a project
  folder (found by its database, so a project of another library counts too), with that project's name. Adding a folder enforces both. A
  folder that holds the library (a parent of it) lists everything but the library, as does a watched folder's scan. A watched folder that
  grows past 1,000 files later is not limited.
- **One pause** (178 B). `PauseWork`/`ResumeWork` (`POST …/work/pause|resume`) set the project's `work_paused`: no file is copied, has its
  language detected, is prepared or given its style while it is set, and a running extraction pauses as its own «Pausar» does; the running
  copy and preparation stop where they are (they start that file again on «Reanudar»). The pause survives a restart. «Extraer» clears
  it. `ExtractionDto` carries `WorkPaused`, `Files` and `SourcesBusy` for the banner's pill («● Preparando N de M» or «● En pausa · N de M»),
  and a file still to copy, or whose preparation the pause stopped, says `Paused` («En pausa»). The banner's «Pausar»/«Reanudar» use them
  even while the extraction runs; a Compositor request still holds the banner (D238).
- **Deleting the open project** closes it first (`SetOpenProject(null)`: its copying, preparation, style and extraction stop) and waits up
  to 15 s for them to let go of its files. Proyectos' row menu (179 A with B) reuses the existing open, rename, folder and delete commands.
- **Measuring** (`--live-perf`, `--live-recognition`, `--live-kernel`): the 70,000-clip copy is reset from `pristine-fixed` before each run
  and uses an empty store of its own; `--live-fix-copy-identities` gives each repeated file of the copy the preparation identity of its
  made-up audio hash, which the copy of the audit lacked (only 158 of its 1,580 files counted as prepared).

## 33. One loudness for the clips (slice M3)

What slice M3 builds (D251): screen 180 A and sheet 181 of its [mockups](../../design/m3-clip-loudness-20261221/README.md), from the
[measurement](../../crossvoice-clipper/reports/M3-LOUDNESS-20261221.md).

- **The rule** (`Domain/ClipLevel`). A clip's level is its integrated loudness by ITU-R BS.1770-4 at 48 kHz: the K-weighting's two
  filters (the coefficients Overlay uses), summed per 100 ms, 400 ms blocks every 100 ms, an absolute gate at −70 LUFS and a relative one 10 LU below; a clip
  shorter than one block is measured as one block. Its gain brings it to −20 LUFS, at most 24 dB up, down without limit, and never so
  far that its sample peak passes −1 dBFS; silence and a clip under 100 ms keep 0 dB. Samples are held inside their range.
- **The setting.** The application's `level_volume` (`ProcessingSettingsDto.LevelVolume`, on by default) and the project's
  `level_volume` in `project_settings` (`PUT /api/projects/{id}/level` with `ProjectLevelRequest`; null follows Ajustes), shown in
  `ProjectCategoriesDto.LevelVolumeOverride` and `LevelVolumeDefault`. No schema changes.
- **A gain, never a master.** The masters stay as they were cut (D20). `ClipLevelCache` measures a master once while its file keeps
  its size and time (a master written again under the same id, by an extraction, has another), up to 100,000 entries; a 3 s master
  takes a few milliseconds.
- **Heard levelled.** `ReadClipAudio`, the clip audio of both clients and of composed lines, multiplies the samples it returns by the
  clip's gain while the project levels its clips. The waveform is drawn scaled to its loudest stretch, so it looks the same.
  `GET /api/projects/{id}/clips/{cid}/level` (`ClipLevelDto`: whether it is levelled, and the gain) feeds the detail's chip «Volumen
  igualado · +21 dB» and the gain the editor plays context audio with (the copy around the clip, or a draft), so a clip sounds the
  same with and without its context; a passage louder than the clip lowers the gain of its piece (at most 30 s), so context audio never
  passes −1 dBFS either. The Compositor's preview of a proposal is levelled from its own samples.
- **Exported levelled.** The export plan's `EncodeSpec` carries `Level`, which joins the encoding key (`…:lv1`, the rule's revision),
  so switching the setting, or a later change of the rule, writes every file again, keeping names and numbers (D118). Each `EncodeJob`
  carries its clip's gain, measured outside the Engine's lock after the FFmpeg check, in parallel and stopped by a cancel, and FFmpeg
  applies it with `-af volume=<gain>dB` before the profile's
  codec; a levelled WAV 48 kHz is written as PCM, no longer copied. A `.cvo`'s Opus files carry the gain and its variants keep gain 1,
  so Overlay's own «Igualar el volumen de los sonidos», when on, measures them again the same way and lifts them toward its −16 LUFS
  within the same peak ceiling.
- **Clients.** Ajustes → Procesado gains the switch beside noise reduction, «Ajustes del proyecto» → Audio the project's choice, and the
  Library's detail the chip, read when a clip is chosen and again when the Library tab shows, since the setting changes in other tabs
  (both clients); the web client also reads it again on «settings» and «projects» changes. Whole decibels round halves away from zero
  in both. Catalog keys `Settings.Level.*`, `Project.Level.*` and `Library.Level.*`.
- **Tests.** `LevelTests`: BS.1770-4's 1 kHz reference (−23.0 LUFS at amplitude 0.1), tones at 50 Hz, 100 Hz and 5 kHz against
  values from `research/clip-loudness`, whose filters are designed independently, the gates, the gain rule with sheet 181's cases,
  samples held in range, a clip heard levelled and as cut with the setting in Ajustes and in the project, and exports written levelled
  and written again when it is switched. The web checks cover the switch, the project's choice and the chip.

## 34. The Library's grid and project covers (slice M4)

What slice M4 builds (D254): screens 182 B, 183 A and 184 A of its [mockups](../../design/m4-library-covers-20261221/README.md).

- **The Library's grid** (182 B). Both clients count it from the clips they already hold, with no call of its own: for each active category
  (`ClipLibraryDto.CategoryChoices`, in the project's order), the published clips with a character, which is what `Plan` puts in a `.cvo`
  (§14), composed lines included; the character filter narrows it to one. It is counted again with every read of the Library and every
  filter. A click sets the category filter, the same property its list is bound to; a category that no clip has is not in that list, so its
  cell cannot be clicked. The cells stay while the categories are the same, so nothing blinks under the pointer.
- **Its room.** The grid is a panel of its own under the editor, as wide as it, with as many columns as fit (132 units each on the
  desktop, 124 pixels in the browser). Its height is what the editor does not need to show its decision, never over 45 % of the side nor
  under its title and two rows; past that it scrolls. «Cobertura» has no grid.
- **The editor's decision** sits in the editor's scroll just below Personaje and Categoría (or the fragments, or a composed line's
  pieces), with a failed save and its hint, and «Cómo se decidió» follows. In a low window the waveform gives back height, from 132 down
  to 84, so at 1600 × 900 the whole decision shows without scrolling (`Converters.EditorWaveHeight`, `useWaveHeight`). Another clip opens
  at the editor's top, and a failed save is brought into view.
- **A cover is one file** (183 A): `cover.png` in the project's folder. It goes with the project when that is renamed, moved or deleted, no
  schema changes, and without it a project shows its initials. `ProjectDto.Cover` is a key of the file's time and length: the clients read
  the image again only when it changes. `GET`, `PUT` (the PNG as the body) and `DELETE /api/projects/{id}/cover`; an image is written
  beside the old one and put in place whole.
- **The client frames, the Engine keeps only pixels.** Each client reads the image with its platform's decoder (WIC, the browser), applies
  a photo's orientation and color profile, and sends the framed part as a PNG of at most 1024 per side. `CoverPng` (`Infrastructure/Media`) accepts only an
  8-bit RGB or RGBA PNG that is not interlaced, checks every chunk's CRC, decodes it and writes it again as RGBA with only `IHDR`, `sRGB`,
  `IDAT` and `IEND`: no text, place, camera or color profile of the original reaches the project or a `.cvo`. No image library was
  added: PNG is a zlib stream with five row filters.
- **«Editar portada»**, after Overlay's own panel (D51: its conventions, not its code): PNG or JPEG, at most 16 MiB and 8192 per side,
  chosen, dropped or pasted; a square frame that starts filled, dragged and zoomed with the wheel, a slider or the keyboard, up to eight
  times closer and never under 32 pixels; «Mostrar imagen completa» keeps an image that is not square whole, over a dark square. The
  original file is only read.
- **In the `.cvo`** (184 A, amending D46): `CvoWriter` adds the cover as `images/<id>.png`, declared with role `Cover` and not required, and
  describes it in the Profile (`assetId`, `path`, `revision`, `mediaType`, `length`, `sha256`, `pixelWidth`, `pixelHeight`). Its size is
  always within Overlay's limits (2048 per side, 4,194,304 pixels, 8 MiB). A `cover.png` changed outside Clipper that is no longer such an
  image stays out of the export, with a warning in the diagnostics. `ExportPreviewDto.ProfileName` gives Exportación the name for «Así se
  verá en Overlay».
- **Codes.** Errors `project.cover_invalid`, `project.cover_missing` and `project.cover_failed`; events `project.cover_set` and
  `project.cover_removed`. Catalog keys `Cover.*`, `Project.Cover.*`, `Library.Grid.*` and `Export.Cover.*`.
- **Tests.** `CoverTests`: every row filter with RGB and RGBA read back pixel by pixel, what an image carries besides its pixels gone, what is
  not such a PNG refused, a cover set, changed, kept through a rename and removed, the `.cvo` with it and without it, and the Host's calls.
  The web checks cover the panel (chosen, dropped, pasted, refused, framed with the pointer, the wheel, the slider and the keyboard),
  the grid by character and its filter, and the decision in sight at 1600 × 900. `tools/ui-render --m4` draws the Desktop's screens and
  checks how it reads the eight photo orientations, frames and writes an image.

## 35. Duplicating a project (slice M5)

What slice M5 builds (D253): screens 185 A and 186 A of its [mockups](../../design/m5-duplicate-project-20261221/README.md).

- **Parts.** A copy takes the sources, the project's settings, the confirmed voices and the Library's clips, each or not
  (`ProjectDuplicateRequest`). The voices need the sources and the clips need the other three; the Engine refuses any other combination
  (`request.invalid`) and the clients never offer it. `GET /api/projects/{id}/duplicate` (`ProjectDuplicateInfoDto`) says what each part holds
  and how much disk it takes; `POST` makes the copy and answers when it is ready, as the library's move does (§18: the web client's long
  answer); `POST …/duplicate/cancel` stops it. One copy at a time (`project.copy_running`). Progress goes out as
  `projects.duplicate.progress`, with its stage (the audio, the clips, the rest), files and bytes, at most every 250 ms.
- **The copy is made aside** (`ClipperEngine.Duplicate`), in `<name>.copying-xxxxxxxx` inside the library, which no list shows, and takes its
  name in one step at the end. A failure, a cancel or closing Clipper deletes that folder; one that could not be deleted, or that a closed
  Clipper left, goes with the next copy or at the next start, as a permanent delete cut short does (§15).
- **One moment of a project at work.** The original goes on while it is duplicated. Its files are copied first, outside the Engine's lock and
  four at a time, and one renamed meanwhile gives the rest from its new folder. Then the database, with SQLite's own backup
  (`DatabaseCopy`): 8 MB at a time outside the lock, so a database of gigabytes stops nobody, and its end inside it, where SQLite starts
  over by itself if the original wrote since. In that same lock the files that changed are copied again, so rows and files belong together.
  Masters are read without stopping a write to them. A file the original was still copying waits again in the copy; opening the copy does
  what was left.
- **A project's jobs are its own.** The copy's sources and files have the original's ids, so the running copy, preparation and extraction
  are known by project too: what is excluded, removed or changed in one project never stops the other's work or shows its progress.
- **The database keeps only what was chosen** (`ProjectStore.KeepParts`), in one transaction: a new project id and name; never the exports, their
  numbers or their settings; without the clips, nothing of the extraction; without the voices, no character, reference, answer or
  «No, hay más voces»; without the settings, the template chosen in the dialog with every category on. A pause of the project's work and the
  speed learnt from its files (D227) go with the sources, so nothing starts by itself and the time left is not guessed again. Without
  the sources the copy is a new project with the settings alone. `project_settings` keys are chosen by name; one the rule does not know
  goes only with the clips, that is, in a complete copy.
- **Ids stay.** Files, phrases, characters and clips keep their ids, which name content and never a folder: a phrase's comes from its audio's
  hash and its span, and a preparation's identity from that hash, the range, the language and the models (§11), so nothing is prepared
  again. What the Engine keeps in memory for a file or a clip is kept by project too («Modelo local»'s boxes, the translations already
  tried).
- **Shared audio.** The FLAC copies and pending uploads are placed whole and never written again, so on one volume both projects name the same file
  on disk (a hard link, as an imported model, §8): it takes no room and deleting either project leaves the other's. Whether the volume can is
  tried first with a file of Clipper's own; on one that cannot, they are copied whole and the dialog says so. The waveforms beside them and the
  masters are written in place (an undo writes a master back), so each project always has its own. A project's size is what it holds, so
  the shared audio counts in both, also in «Usado».
- **Room.** The copy starts only when what it writes fits in the drive (`project.copy_no_space`); the dialog says it before.
- **Clients.** «Duplicar…» is in the project row's «⋯» menu and right click, and in the open project's «⋯», in both. The name proposed is
  «{name} (copia)», then «(copia 2)». The cover (`cover.png`, §34) goes with the settings. The end says what the copy has and opens it; from the
  open project it also says that opening the copy stops the original's work, since one project works at a time (D40).
- **Codes.** Errors `project.copy_running`, `project.copy_no_space`, `project.copy_failed` and `project.copy_cancelled`; event `project.copied`.
  Catalog keys `Duplicate.*` and `Project.Menu.Duplicate`.
- **Tests.** `DuplicateTests`: each part carried and left out, nothing prepared again, the audio shared and what a delete of either project leaves,
  an undo in the copy that does not touch the original, whole copies with their progress, a cancel, a project renamed, reviewed or
  deleted meanwhile, a master being written, a large database that changes while it is copied, both projects at work on the same files, a
  project from an older Clipper, a copy cut short, and the Host's calls. The web checks go through the dialog in both languages;
  `tools/ui-render --m5` draws the Desktop's. `--live-duplicate` duplicates a project of a test copy of the library and says how long it
  takes, how much disk, how long a trivial call waits meanwhile, and whether recognition, the Library and the original are the same.

## 36. The assistant (slice M8 with M7.2)

What the assistant's first part builds (D255, D256, D261): sheets 194 A, 195, 196 B and 198–200 of its [panel](../../design/assistant-panel-20261221/README.md),
and 203 A and 204 of its [cards](../../design/assistant-cards-20261221/README.md). The rules of the [study](../../crossvoice-clipper/reports/M6-M7-ASSISTANT-STUDY-20261221.md)
hold: the model chooses, Clipper checks, words and does. No data format changes, and nothing here uses the network.

### 36.1 The turn in front of the model

`LlmTurn` is the line in front of llama-server, for every request Clipper sends: classification and checks, translations, the Compositor's
and the assistant's.

- **By request, not by job.** A person's request (a question, the Compositor) goes before the next one of the queue, and each kind in its own order. The
  extraction goes on around a question.
- **The two minutes of a request start with its turn,** so waiting is never a failure. «Cancelar» leaves the line at once.
- **Who loads the model says when it goes.** One the queue loaded leaves with the queue; one loaded in Modelos or by the Compositor stays until «Liberar memoria»;
  one a question loaded leaves ten minutes after the last question, or as soon as no panel is open. If anything else uses that model meanwhile, or it
  was already loading for something else, it is not the assistant's to release. A queue that ends during a question releases its model after it.

### 36.2 A question

- `POST /api/assistant/conversations/{id}/ask` takes the question and where I am: project, page and the clip open in the Library. It answers at once with
  the conversation; the rest arrives as `assistant.changed`, and the client reads the conversation again.
- **Conversations live in the Host's memory,** one per window or tab, by an id the client makes: 12 at most, 200 questions each. «+» forgets one, and all go
  when Clipper closes. The first request is told the last three exchanges, in a line each, whatever project was open; one asked with another project open says which
  (`They (with another project open, "X"): …`). With none before, or only this project's, its text is the measured one, byte by byte. What the other requests are told is in §49 (D297).
- **The first request** decides between an action, a topic and a reason; since M7.1 its words are only shown with a model that does not converse, and the answer is another request's (§37).
  Temperature 0, thinking off, at most 400 tokens, with a grammar (`AssistantLanguage`): a line that says what is asked, then one of
  - `ABOUT` a topic, a character if it is about one, and at most 360 characters of words;
  - `DO` and one to eight commands;
  - `CANNOT` and a reason.
- **One table of forms** (`AssistantVerbs`) makes the grammar, the instructions and the reader, so the model can only write what Clipper reads. The names it can
  write are the project's own; one that is not there goes after `?` as it was asked, and Clipper answers that it does not find it.
- **The answer's language is the question's** (D262), told by its everyday words (`AssistantTongue`); one that does not tell follows the conversation, and the first
  one the interface. The turn carries it (`AssistantTurnDto.Language`) and the clients say everything of that turn in it, except a page, which keeps the name it
  has on the screen (`page` values). «¿Me hablas en español?» is answered by the Engine, without the model, and kept for the conversation.
- Everything fits a context of 4,096 tokens: 3,450 characters of data, 14,000 with the context of 8,192. Of a long list only the names nearest to the
  question go.

### 36.3 What the model is told, and the figures

- `BuildFacts` reads the project once for each question, with the clips counted in one query (`ProjectStore.CountClipGroups`). It takes about 0.5 s
  with 68,420 clips.
- **The first request never sees a figure.** It is told amounts in words and what stands out, in order, and its grammar has no digits outside the names. What it
  still counts in words is dropped with its sentence (`Clean`).
- **The figures are the Engine's,** drawn under the words: coverage, doubtful clips and why, progress, characters, sources, failures, settings, exports,
  projects or models, with links that open the page or filter the Library.
- **Texts go as catalog keys** with typed values (`AssistantTextDto`): a name, a category, a count, a size, a time. Each client words them from the same
  catalogs, so both say the same.
- Transcripts, file names and the model's own reasons are data between marks, and the instructions say so. The grammar is what makes it hold: an order in a
  transcript can only become an action of the table, on its card, or with «Revisión automática» one that can be taken back.

### 36.4 Actions and cards

- **From command to card.** Each command becomes an `AssistantAction` with its title, details, button, what it saw (`Look`), what it does and how it is taken back. The
  Engine refuses here what the page's own button would refuse, and says why in the conversation.
- **One action is a card, several a plan** with a mark for each (196 B). What deletes is always on a card of its own, never a step (D256). At most 60 clips
  go on a card, each with ▶ and its mark (203 A).
- **A card works once.** Pressed, every step is looked at again before the first one does anything: one whose subject changed does nothing and says so. What the
  card's own steps change is expected, so an export takes what was just approved. A step that fails or is cancelled stops the ones after it, and one after
  an extraction or an export waits for it to end.
- **Each step has its own clips left marked** (`AssistantMarkDto`), since the same clip can be on two.
- **Clips decided from a card are told to the clients once,** at the end (`TogetherAsync`): 20 on the 68,420-clip copy take 0.5 s, and 10 s one by one.
- **Extracting one file again, or the failed ones, while the extraction is stopped** sets the whole queue going, so the card says how many files go with it.
- **«Deshacer»** first checks that what the action left is still there; if I changed it since, it says that it cannot. A category added stays once a clip has
  it, a project created stays once it has anything of its own, and an extraction I had paused stays paused. Clips use `clip_edits` (§13); a
  composed phrase goes back to its whole row.
- **Actions call the same Engine methods as the pages,** so their locks, limits, events and typed errors are the same.
- **What only opens** a page, a project, the Library's filters or «Añadir fuente» has no card: the turn carries a place and the client goes there once.

### 36.5 The permission

- `assistant_mode` in the application's settings: `off`, `ask` (the default) or `auto`. With `off` the assistant says in which page the thing is done.
- `auto` does by itself only what «Deshacer» takes back whole, at most a plan of those; the rest waits on its card, and so does a template chosen where there
  was none to go back to.
- **What the active model may do was measured** ([M8-MEASUREMENT](../../crossvoice-clipper/reports/M8-MEASUREMENT-20261221.md)): Qwen4 IQ2_M all three, also
  when imported by hand; Qwen 3.5 4B only answers; any other imported model asks and has no `auto`. A mode it cannot have is shown off with the reason, and
  the one chosen comes back with a model that can.

### 36.6 The clients

- **The Desktop** (`AssistantView`, `AssistantViewModel`) and **the web client** (`src/assistant`) draw the same panel on the right of every page: the 46-pixel tab,
  Ctrl + J, the tag with the project or «Todo Clipper», the conversation, the box with its permission.
- **Its width** goes from 360 pixels to what leaves the page 1,000, the width a page has in the smallest window; a double click on its edge goes back to 460. The
  Desktop keeps it in `desktop.json` and the browser in its own storage. With less room than that it opens over the page.
- A clip's draft in the Library is asked about before the assistant leaves the page or filters it. A page asked for while the panel was closed is not opened
  later: its link waits in the conversation.
- `POST /api/assistant/open` and `/close` tell the Host which windows and tabs have the panel open; a tab that goes counts as closed.

### 36.7 Codes and tests

- **Codes.** Errors `assistant.failed`, `assistant.not_ready` and `assistant.gone`; events `assistant.answered` (its kind, seconds and tokens, never the words) and
  `assistant.acted` (the action and how it ended). Catalog keys `Assistant.*`.
- **Tests.** `AssistantTests`: the grammar against its reader, every action with its checks and its way back, hidden orders, the turn, the model's release, the
  permission by model, and that every text exists in both catalogs. The web checks (`assistant.spec.ts`) use the panel in both languages, with a fake model;
  `tools/ui-render --m8` draws the Desktop's and uses it against a real Host. `--live-assistant` is the measurement and
  `--live-assistant-engine` asks the whole assistant on a test copy.

## 37. The guide and the conversation (slice M7.1)

What M7.1 adds to the assistant (§36; D262, D265), from its [audit](../../crossvoice-clipper/reports/M7.1-AUDIT-20261221.md) and
[measurement](../../crossvoice-clipper/reports/M7.1-MEASUREMENT-20261221.md): the guide inside the program, and answers in the model's own words about how Clipper is used and about my
projects. The panel is that of sheets 199, 205 B and 206. No data format changes, and nothing here uses the network.

### 37.1 The guide

- **Inside the Engine.** The build embeds the text of `docs/wiki/` (`GuideBook`), so the assistant answers from the installed version's guide. Its `_Sidebar.md` gives the pages, their titles and
  their order.
- **Both languages run in parallel:** the same sections in the same order, each with the same names in bold. A test holds it. A section keeps one id in both (`Voices/5`), so one found in English is
  shown in Spanish.
- **Names as on the screen (D262).** The clients' catalogs are embedded too (`ScreenNames`). With the interface in the other language, a name in bold is changed for its pair in the section's other language
  when the catalogs say that they are the same button.
- **Lines, not Markdown.** `RichLines` turns the guide's text and the model's into paragraphs, items, steps, headings and code with bold and code pieces (`AssistantLineDto`), which both clients draw. A
  table's row becomes an item; images and links' addresses are left out.
- `GET /api/assistant/guide/{page}/{place}?language=` gives a section to unfold.
- **Two tests read the whole guide (D264).** Every name in bold or in quotes that starts with a capital has to be in the catalog of its own language, or in the installer's texts; what is not a name of the
  interface is in a list in the test, which also fails when the guide no longer says one of them. And both languages have the same pages, each one linked to its pair, with every link, section and image
  leading somewhere.

### 37.2 Which sections

- **The search** (`GuideSearch`) needs no model: BM25 over the sections, the headings counted three times, accents and endings removed, a list of equivalent words («altísimo» for «volumen»), and more weight
  to a heading whose every word is asked for. It reads the question, what the first request understood of it in English, and a little of the question before.
- **The model picks from the table of contents.** People do not use the guide's words, and that is what the search misses. A short request with the numbered titles (about 1,700 tokens, always the same, so
  llama-server keeps them read) gives up to five sections. They go first and the search's after them; when it picks none, only the search's best three.

### 37.3 The requests of a question

All under one turn of the model (`IAssistantModel.EnterAsync`), so the extraction does not get in between:

1. **The first, M8's (§36.2),** byte by byte but for the words of its reason `internet` (D283, §40.7). It is streamed and stops being read once it has decided a topic or a reason. A command goes to its card, and there is nothing else.
2. **The pick** of sections, at temperature 0 with a grammar of numbers.
3. **The answer** (`AssistantChat`), without a grammar: temperature 0.3, thinking off, at most 1,100 tokens (650 in a context of 4,096).

- **What it is told:** its instructions; the earlier questions as a real conversation (§49), where a card is told as what Clipper did; the sections; the project **with its figures** (`ToldFacts`:
  the ones the question is about first, the pages by their names on the screen); what the first request said that it cannot do; and last the question and its language.
- **The sums are Clipper's, not the model's.** The facts say what it gets wrong by itself: how many samples a character still lacks and that its voice is not recognized yet, which categories are sounds, and that
  nothing has been exported today. When a question, or the one before, names a character, the figures of all of them added up are left out.
- **An answer that is not read to its end** (the first one's) is closed at once (`ResponseDrainTimeout`), or llama-server would go on writing it in its only slot.
- **Room.** The question goes whole. In 4,096 tokens the rest is shared: at most two fifths to the project, half of that when the question is about using Clipper, a fifth to the earlier conversation, and the guide takes what is left.
- **Its first line** names the sections it uses (`[2,5]`). They are linked under the answer, three at most.
- **A model that does not converse** (Qwen 3.5 4B, by the measurement) stops after the pick: the first request's own words over Clipper's figures, as in M8, and the guide's sections for what is asked about
  using Clipper. An imported model that was not measured converses.

### 37.4 What is not shown

`AssistantWriter` gives the answer sentence by sentence, and `AssistantCheck` looks at each one before it is shown. One is left out when it has:

- **a number** that was not given: digits or words, with its unit when it has one (5 h 20 min is not 5 h 24 min), a share it worked out («uno de cada tres»), and, about one character, only that character's or
  what is said of nobody in particular. The numbers of the guide's sections and steps are not figures. One I wrote can be said back to
  deny it or as my own size or time, never as a count of Clipper's. When only the last clause has it, the rest of the sentence stays;
- **a name** in bold, or said to be a button, a tab or a page, that is not in the catalogs, the sections, the project or my question; a shortcut or a web address that was not given;
- **something it says that it has done** or will do. What it would do if I ask is an offer, and stays;
- letters of another script, or its own instructions.

A step left out leaves no hole in the numbers. A note says how many sentences with a number or a name were left out, and with nothing left Clipper says so and links the nearest sections. The figures under the
words stay Clipper's (§36.3): a right number in the wrong place can still be said, and the measurement counts how often.

**M7.3's answers do not go through this check (D277, §41.4).** On set E it took out right answers and no figure that was not so, through the Engine and outside the program; those answers have
the model's own check instead, which can only take words out.

### 37.5 While it is written

- The turn's state is `Writing` and its blocks grow. The Host tells it at most ten times a second as `assistant.changed`, and the client reads the conversation again.
- «Parar» keeps what was written, with its sections, and it counts as part of the conversation.
- While the model loads or waits, and if it fails, the turn has the sections the search found (`AssistantGuideDto.Found`). With no model they are the answer, with the card that says so.
- The question's request says whether it comes from the browser version, which the Host knows, so the answer is about the Clipper I have in front.

### 37.6 Codes and tests

- **Codes.** Event `assistant.checked`: how many sentences were shown, why each other one was left out, and the sections used; never the words.
- **Tests.** `AssistantTalkTests`: the guide in parallel, its names and links, the search with the study's questions, the lines, what is left out and what must not be, the requests under one turn against a fake
  llama-server, the limits, stopping halfway, and a model that is missing, fails or does not converse. The web checks and `tools/ui-render --m8` have the new states.
- **Measurement.** `--live-talk` runs `research/m71-conversation` through the same code with a real model, and `--guide-search` the search alone.

## 38. A template from a pasted list (slice M6.1)

What M6.1 adds to the assistant (§36, §37; D255, D267), from its [audit](../../crossvoice-clipper/reports/M6.1-AUDIT-20261221.md) and
[measurement](../../crossvoice-clipper/reports/M6.1-MEASUREMENT-20261221.md): a list pasted in the panel becomes the draft of a template, which I correct there and create. The panel is that of sheets
197 A, 207, 208 A, 209 A and 210. No data format changes, and nothing here uses the network.

### 38.1 The pasted text

- **It goes apart from the question.** What is pasted with five lines or more, or does not fit in a question, becomes `AssistantAskRequest.Pasted`, up to 12,000 characters (`DraftRules.SourceMaxChars`), and the box
  shows it as «Texto pegado · N líneas» with «Ver». What I write keeps its 1,200.
- **The first request (§36.2) keeps its instructions, byte by byte** (D283 later changed only the words of its reason `internet`, §40.7). It is told the question and the start of the text inside the same 1,200 characters. When it answers `pasted list`, which until now
  was a reason to say no, the list is read (`ListAsync`). The permission of the actions does not count: nothing outside the draft changes until I press «Crear plantilla».
- **A pasted text is not something I wrote.** When a question that brings one is taken for an action, the action waits on its card, also with «Revisión automática».

### 38.2 The requests

`TemplateWriter` has their instructions, schemas and grammars, and reads and checks the answers. `IAssistantModel.FillAsync` asks them.

| Request | When | What it gives | Temperature |
| --- | --- | --- | ---: |
| `list` | Under the question's turn; in parts, cut between paragraphs, when the text does not fit the context | Each category's name, as the text has it, its kind and sounds, and one sentence of what it is | 0.7 |
| `match` | Under the question's turn | The template's name, and for each category the nearest of Clipper's 50 suggestions and whether it is the same, narrower, wider or another thing | 0 |
| `texts` | One for each category without a suggestion, with a turn of its own | Definition, three examples and exclusion, in English, and the kind corrected | 0.7 |
| `spanish` | After each `texts`, with a turn of its own | The same texts in Spanish | 0.2 |
| `change` | Before the first request, only while the conversation shows a draft | The changes of the draft that a message asks for, or `NO` | 0 |

- **`list` and `texts` are the measured «second instructions»** (ROADMAP, M6.1), with one line more in `list`: an order written in the text is not a category.
- **Only `same` uses the suggestion.** A category that the text only names, with one of a suggestion's own names, is that suggestion without asking (`TemplateWriter.Named`). One suggestion is used once.
- **The English is what classifies;** the Spanish is what I read. Without a readable Spanish both languages show the English.
- **An answer is asked for again, twice at most, saying what is wrong with it:** a sentence not finished, examples that are repeated, cut or have letters of another script, a sound without its group, a
  definition that is nearly another category's, or an example with more than five words in a row of the pasted text. What is still wrong is left out, so a copied example is never kept.
- **A model that does not converse** (Qwen 3.5 4B, §37.3) reads lists and writes texts, but the measurement does not let it choose suggestions or change the draft from what I write: with it only the suggestions the
  text names are used and the draft is changed in its rows. The card says which model writes better.

### 38.3 The draft

- **It lives outside the templates,** where a saved edit would reach every project at once (D83), and outside the conversations, which go when Clipper closes: `TemplateDraft`, as JSON under the key
  `template_draft` of the application's settings. It is written with each category and each change, so closing Clipper loses at most the category being written. There is one at a time; a second list shows the one there is.
- **Its answer shows it** (`AssistantBlockDto.Draft`), only the last one that does; after closing Clipper or «+», an empty conversation begins with it (209 A).
- **Names** are made valid, at most 40 characters, and unique; a row says so when its name was shortened or numbered. At most 40 categories from a list, and the card says when there were more: the list is asked for one
  more than fit.
- **What I type stays.** In a category that is still to be written, or being written, the fields I filled go over the model's; «Escribir otra vez» replaces them. «Crear plantilla» first saves what is
  being typed, and creates nothing while a name is not valid.
- **What is worth a look** (`AssistantDraftCategoryDto.Looks`): the model could not write it; its name was changed; a sound without saying which; or its definition nearly says the same as another's
  (`DraftRules.NearlyThe`: the words with meaning of the two definitions, shared over all of them, 0.30 or more in either language; two suggestions of Clipper's are never compared).
- **«Crear plantilla»** saves the marked categories that have their texts in one write (`CreateTemplate`). It and «Descartar» leave a done card in the draft's place, whose «Deshacer» brings the draft back; the
  template's only while nothing uses it or has changed it.
- **A change in words** is applied to the draft as it is then, and answered by Clipper, not by the model. A category that is joined or left out stays without its mark. Creating and discarding are left to their buttons.

### 38.4 While it is written

- **The question's turn ends when the rows are there;** the texts are written afterwards, one category after another, with the model's turn let go between two requests, so another question is answered in between.
- **The extraction of the open project waits paused** (`HoldForDraft`) from the list to the last text, and goes on by itself unless I changed it meanwhile. «Extraer» and «Reanudar» wait with it. If Clipper closes, the
  extraction is left as started. The extraction it lets go on is the queue's own work again: the model is the queue's, and it gives way to a question.
- **«Liberar memoria» stops the writing,** as it pauses an extraction, and neither goes on by itself. A model chosen in Modelos meanwhile writes the category that was under way.
- **«Parar» keeps what is written.** «Escribir las que faltan» goes on, and «Escribir otra vez» does one again, with a few words of mine if I give them. After three failures in a row it stops and says why.
- The model a draft loaded is let go like a question's (§36).

### 38.5 Routes, codes and tests

- **Routes** under `/api/assistant/conversations/{id}`: `turns/{turn}/pasted` (the text, to see it), and `draft/{draft}` with `PUT` (its name), `categories/{category}` (its mark, or an edit as Categorías makes
  it), `write`, `stop`, `create` and `discard`. Each answers with the conversation.
- **Codes.** Event `assistant.drafted`: how many categories were written, how many failed and the seconds; never a name or a text.
- **Tests.** `AssistantDraftTests` (30): the text apart, the names, the suggestions, the texts and what is asked again, «Parar», one written again, edits, changes in words, creating and discarding with their
  «Deshacer», the draft after closing Clipper, the extraction that waits, and the 4B's limits, against a fake model. The web's `assistant-draft.spec.ts`, and `tools/ui-render --m61`.
- **Measurement.** `--live-draft` runs `research/m61-templates` through the Engine with a real model, and `--live-draft-engine` makes a template on a test copy of a project and classifies its clips again.

## 39. Repeated sources (slice M7.4)

What M7.4 adds (D270, D271), from its [audit](../../crossvoice-clipper/reports/M7.4-AUDIT-20261222.md) and [measurement](../../crossvoice-clipper/reports/M7.4-MEASUREMENT-20261222.md):
Clipper finds the files of a project that say what another one says, by their transcriptions, and shows them in Fuentes (214 A) and in the assistant (215 A, 216) of the
[mockups](../../design/m74-repeats-20261222/README.md). Identity by content (§10) is unchanged: this finds what the decoded audio cannot. No data format changes, and nothing here uses the
network.

### 39.1 The comparison

- **`TextRepeats`** (Domain). A file's words, without case, accents or punctuation, make runs of five in a row that go on from one phrase into the next, each a 64-bit hash, kept
  sorted and without repeats. Two files share a run when both say it; a run that more than eight files say (an opening, a song) counts for none, and a file with fewer than 40 runs
  is not compared. All the runs are sorted once together, so the pairs come from one pass.
- **The share** is of the shorter file's runs that the longer one says too. From 60 %, **the same** when the shorter has at least 60 % of the longer's runs, **inside** below that;
  from 10 % to 60 %, **parts**; under 10 %, nothing.
- **Clipper's choice** (`Decide`): copies of one episode, joined when there are three or more, keep the one with the most published clips, then the most clips, then the most runs,
  then the first in Fuentes; a file inside another is left over while the longer one stays, the longest first; parts leave nothing over; a file already excluded is never proposed
  nor kept in place of one that is not. The file that stays in a file's place is never itself left over: two copies of a short that is inside an episode both go with the episode.

### 39.2 Where it runs

- **From what recognition keeps.** The voices' recognition keeps each prepared file's phrases (`FileVoices`, §32); the comparison takes them, and each file's runs are worked out
  once for its preparation. It compares the prepared files, excluded ones included.
- **Behind Fuentes** (`ClipperEngine.Repeats.cs`). A read of Fuentes looks at a signature of the prepared files and their preparations; when it is not the last comparison's, the
  comparison runs in a task of its own, outside the Engine's lock, and `sources.changed` tells the clients when it is kept. Meanwhile Fuentes shows the last one, with
  `SourceRepeatsDto.Comparing`. One runs at a time; the latest asked for meanwhile in each project follows. A failure is kept for those files, so it is not tried again until
  they change.
- **Kept in memory, per project,** and worked out again after starting, or when a file is prepared, removed, excluded or included. The assistant works it out at once when it is
  not kept (`RepeatsFoundNow`); if that fails, the answer goes on without it, as «not known yet».
- **What a read adds:** the clips of the files that have a copy or are inside another, counted in one query (`ProjectStore.CountClipsOf`), and the view. Measured on 959 files:
  the comparison 0.2–0.6 s, a read of Fuentes 1–7 ms more.
- **Contracts.** `SourceItemDto.Repeats` (each other file, its kind `Same`, `Inside`, `Holds` or `Parts`, and the share) and `LeftOverFor` (the file that stays in its place);
  `ProjectSourcesDto.Repeats` (comparing, compared, not transcribed, too little said, repeating, left over, and the languages when there are several). Event
  `source.repeats_compared` when the number of pairs changes.

### 39.3 Excluding

- **«Excluir del proyecto»** (§10, D235) is how a file is left out: it can be undone and keeps phrases and clips, whose clips stay in the Library and in exports. D271 lets it take
  the file of a file or link source too (`SetItemsExcluded`); «Mantener y no avisar más» stays a folder's, and a file of its own leaves with its source. An excluded file that failed no longer
  offers «Reintentar» nor marks its row as a problem: it is not retried.

### 39.4 Fuentes

- **214 A, both clients:** under a file's name, its first repeat that is not parts («Lo mismo que «…» · 91 %», «Está dentro de…», «Contiene…»); «Sobra» on a file left over, with the file that stays in its tooltip, and «Se queda» on
  the one that stays. The folder's row counts its files left over. Its filter gets «Repetidos» while some file
  has a copy left over (or while it is chosen), with how many are; there each file that stays is in a frame with its copies under it (D299), and the select-all takes only the
  ones left over. A group whose file that stays is a source of its own has only its copies in the frame. A file of its own has its line and «Sobra» on its row, and «Excluir del
  proyecto…» or «Incluir de nuevo» in its «⋯». The page's header says when the project's first comparison is being worked out.

### 39.5 The assistant

- **The first request is unchanged** (§36.2). A topic and three commands of their own were tried and measured with M8's requests and both models: Qwen4 then proposed a deletion
  nobody asked for and took «extraer» for «reanudar» in three requests, against M8's bars, and still chose the topic `sources` for the question it was for. So Clipper tells a
  question or an order about repeated files by its words (`AssistantRepeatWords`), as it tells the language: words of repeats («repetidos», «duplicados», «dos veces», «el mismo
  capítulo»…), of excluding («excluye», «deja fuera»…), of what is left over («los que sobran»), and «exclúyelos» right after an answer about them, with nothing else named.
  Repeated clips, characters or categories, a copy of the project, and «pulsé Extraer dos veces» are other things; asking what excluding does («¿qué pasa si…?», «should I…»)
  is a question, and «no los excluyas» is neither. A test holds the words against written questions and orders, those other things, and every one of M8's 244 requests, which
  none of them is. Its instructions, commands and topics are M8's; what
  changes is the project it is told about (`ProjectLines`), which names the repeated files and what Clipper would leave out when there are some, and the files excluded, as it names
  the failed ones, and whose file names include the excluded ones, so one can be included again.
- **A question:** the model answers as always (§37), with the topic `repeats` whatever its first request chose, also when it said it cannot (M8's table knows nothing of
  repeated files; an action it proposes is left as it is), so the second request is told Clipper's list first, with its figures
  (`ToldRepeats`): what was compared and what could not be, the pairs and what Clipper would leave out, the parts in common, the files already excluded, and what excluding keeps.
  Under the answer, the card of the files left over (`ExcludeRepeats`, 215 A), which always waits for a press, and a note of what could not be compared; without a card (nothing
  left over, a model that only answers), the figures of the pairs. The card is added before the answer shows whole (`AssistantAsked.Finishing`), so no client sees it without.
- **An order** (`AssistantRepeatWords.Ask.Order`) needs no model: it is the same card, with the permission chosen; with «Revisión automática» it goes by itself, since «Deshacer»
  takes it back whole, and what it did names the files. With nothing left over Clipper says so.
- **The card** lists the files (`AssistantStepDto.Files`, `AssistantFileDto`), each with its mark and why it is there; the marks go back as `AssistantMarkDto.Files`. What it looks at
  is the files it lists; one excluded, included or gone meanwhile makes it do nothing. «Deshacer» includes again the files it excluded. It excludes source by source; if one
  fails, the ones already excluded are included again.

### 39.6 Codes and tests

- **Tests.** `RepeatsTests`: the words and runs; the same episode, a copy cut at both ends, one inside another, a recap and a different episode; a set phrase many files say, a file
  with too little said and under a tenth; Clipper's choice; Fuentes with real preparations, what could not be compared and excluding; the assistant's question, order, marks,
  «Deshacer» and nothing left over; and the words of `AssistantRepeatWords`. The web's `repeats.spec.ts` against the «repeats» scenario, and `tools/ui-render --m74`.
- **Measurement.** `--live-repeats` runs `research/m74-repeats` on a test copy of real projects.

## 40. Wiki pages and searches for a template (slice M6.2)

What M6.2 adds to the assistant (§36 to §38; D257, D272–D274): a template's draft from the wikis. The model searches and reads them by itself, with tools, each page whole, and writes
the categories from the situations it read, as set B measured it ([report](../../crossvoice-clipper/reports/M6.2-TOOLS-20261222.md)); Clipper's rules hold every request it asks for.
From the [audit](../../crossvoice-clipper/reports/M6.2-AUDIT-20261222.md), the [mockups](../../design/m62-wikis-20261222/README.md) (one question for the template; 220) and
[221 A](../../design/m62-tools-20261222/README.md). It is the only use of the network that is not a download, a source or the release check.

### 40.1 The permission

- `assistant_internet` in the application's settings: `off`, `ask` (the default) or `auto`, apart from `assistant_mode`. `PUT /api/assistant/internet`; `AssistantDto.Internet` and
  `InternetModes`. `auto` only for the model measured with it (Qwen4 IQ2_M, as the actions' `Alone`); any other has `off` and `ask`.
- **`ask` asks once for the template** (D273): the web block waits with its question (`AssistantWebDto.Asks`) until «Buscar» (`POST …/web/{web}/go`) or «No buscar» (`…/skip`). After the
  press it goes as in `auto`.
- **`auto` lasts for one template:** when its searches end, with a draft or without one, are stopped or ask me something (D297), the setting goes back to `ask`, once for each search and in the
  same step: `auto` chosen again from then on is the next template's. Until then another template asks. Switched to `off`, what was under way stops.

### 40.2 The route

The first request is M8's (§36.2), byte by byte but for the words of its reason `internet` (D283, §40.7). A message it answers `CANNOT internet` or `CANNOT pasted list`, without a pasted text, goes to the wikis when its words say so
(`AssistantWebWords`): with `internet`, a template, its lines or a wiki, or a page's address; with `pasted list`, a wiki or the web named, or someone's lines asked for with no list in the
message (D274: three lines or more, or three items or more in a line, are a list, and make the template as M6.1). M8's 244 requests are checked: only the four about a wiki or a template's
lines on the web go there. The weather, a download or a list keep their answer. With the internet `off`, a template of someone's lines gets «Pegar el texto», never a draft the model makes
up from the message. A page's address on a site off the list is refused at once (`Assistant.Web.NotListed`, with «Abrir en el navegador», https only, and «Pegar el texto»); with a
draft already there, it is shown, as for a list.

### 40.3 The model with tools

- **The loop** (`RunWebAsync`, `WebTools`): the model's steps, each a request to llama-server's chat endpoint with thinking (`enable_thinking`), temperature 0.3, top-p 0.8, top-k 20 and
  8,192 tokens to think and write (`IAssistantModel.ToolsAsync`); each under a turn of the model of its own, outside the question's turn, so a question goes in between. At most 30 steps,
  and one more without thinking when a step ends at its limit with nothing written or with a call cut off, or with a call llama-server cannot read.
- **What it is told** (`WebTools.Start`): the instructions of the trial, written on set A and kept by their hash before set B was read, with Clipper's wikis and what each holds, and «any other
  wiki of wiki.gg» by its host «<game>.wiki.gg» (D283: no real wiki as the example, which the model copied); and my message, with the language of the names and definitions,
  after what I wrote before in the conversation and what its earlier searches found (D297, §49.3). Never the project, what the assistant said of my projects or Clipper's facts.
- **Two tools:** `search(wiki, words)`, up to ten pages with a snippet each; `read(wiki, title, part)`, a page's source text without comments, references, galleries and files
  (`WebTools.Cleaned`), in parts of 12,000 characters, with its title and licence. A page is read once: its other parts come from what Clipper kept and are not requests. The same call
  twice gets «you already did exactly this», unless its result has left the conversation.
- **Clipper's rules** (`ToolAsync`): a wiki is an id or a host of Clipper's list, or any wiki of wiki.gg (`WikiAddresses.Site`); anything else is never sent, its row says so
  (`Assistant.Web.NotListed.Model`) and the model is told. A site that refused is not asked again for that template. Searches of 80 characters at most. At most 30 requests a template
  (D274); then its tools are taken away and it answers with what it read. Nothing asks me after the template's one question.
- **Its answer** (`WebTools.ReadResult`): `{"name", "categories": [{"name", "definition"}], "pages"}`, or `{"nothing", "where"}`. `where` (D283) is the address of a page or wiki
  with the lines that the tools cannot read: only the address itself is taken, https, a name on the internet with no port or password, not the local network, at most 300 characters
  (`WikiAddresses.Elsewhere`), and only on a site Clipper does not read; the answer says where (`Assistant.Web.Elsewhere`) with «Abrir en el navegador» beside «Pegar el texto»
  (`AssistantBlockDto.Open`), which opens a wiki's page as that wiki's search for its title (`WikiAddresses.Opened`), so a guessed title is never a page that is not there. Nothing is
  sent to that site. Nothing, categories with no page read (the model's own idea,
  not a template from a wiki), an answer that is not that JSON, or the model failing, end with «Pegar el texto» (`Assistant.Web.Nothing`, `Assistant.Web.Unread`). An argument that is
  not text is refused to the model, not to me.
- **The context:** what was read first leaves the conversation first when it outgrows the model's context (about three characters of text a token, counted on the text, not on its
  JSON), and again if llama-server says it does not fit; a page left out can be read again from what Clipper kept. On set B the largest step read 20,588 tokens, within the 32,768 Clipper loads with.
- **What another loop can reuse:** the model's step with tools (`IAssistantModel.ToolsAsync`) and the conversation's handling, whatever the tools are (`ToolConversation`: calls,
  results, size, what leaves first); the wikis' instructions, tools and rules stay in `WebTools` and `ToolAsync`.

### 40.4 The requests

- **The client** (`WikiClient`): `GET` and https only, `CrossVoiceClipper/<version> (https://github.com/CrossVoice/CrossVoiceClipper)`, `Accept-Encoding: gzip, deflate`, no
  cookies, credentials or proxy; 10 s and 2 MB counted after decompression; redirects followed by hand, at most three, only to the same authority and scheme; the connection is made only
  to an address that is not the PC's, its network's or a reserved one, checked when it connects (`WikiAddresses.IsLocal`), so a name cannot point there later. One request at a time, and
  five seconds before the next after one slower than a second (Wikimedia's Robot policy). 402, 403, 429 and the API's own `ratelimited` or `readapidenied` are a refusal; 401, 404 and
  410 are «not there» (an unknown wiki of wiki.gg answers 401). Nothing is retried. Switched off meanwhile, nothing more goes and the template ends.
- **A page's address in my message** on a wiki of the list or of wiki.gg is read through that address's own site, so a wiki of wiki.gg in another language is read through its own API.
- **What is asked:** `action=query&list=search&srsearch=…&srlimit=10&srprop=snippet` for a search; `action=query&prop=revisions&rvprop=content&rvslots=main&titles=…&redirects=1
  &meta=siteinfo&siprop=rightsinfo` for a page and its licence, in one request; JSON, `formatversion=2`.
- **The diagnostics:** event `assistant.web` with the site, the kind, the outcome, the status and the seconds; never the words or the title.

### 40.5 The draft

- **The categories it wrote** go to M6.1's draft as a list does (`DraftOfAsync`, §38.1): each one's suggestion, its name (the model's, or the match's), and its texts written afterwards from
  the model's definition. The examples are checked against the text of the pages read (`TemplateDraft.Source`, at most 400,000 characters; §38.2), so a line of the game is never kept.
- **The draft keeps its pages** (`TemplateDraft.Pages`, `AssistantDraftDto.Pages`): the pages read that the model names, with title, address, wiki and licence, shown at its foot.

### 40.6 The conversation and the clients

- **One web block** per template (`AssistantBlockDto.Web`, kept in memory with the conversation): its question, then its requests in order (kind, site, wiki, licence, words or title,
  state, note: the pages found, «leída entera» or the parts read, or why nothing went), how many of the 30 went, `Thinking` while a step of the model is under way and `Writing` while the
  draft is made. When it ends, the draft goes above the list (221 A).
- **Routes** under `/api/assistant/conversations/{id}/web/{web}`: `go`, `skip` and `stop`. «Parar» ends it without a draft.
- **Blocks without a web:** «Internet está desactivado», nothing found, or an answer not read, each with «Pegar el texto» (`AssistantBlockDto.Paste`), which puts the cursor in the box with
  a line that says what to do.
- **Both clients** draw the question, 221 A, 220, the internet's part of the menu (198) and its chip while it is automatic: `src/assistant/Web.tsx` and `AssistantWeb*` in the Desktop.

### 40.7 Beyond Clipper's wikis (D283; 233 A, 234 B, 235 A, 236 B)

From the [audit](../../crossvoice-clipper/reports/M6.2-WEB-AUDIT-20261223.md) and the [mockups](../../design/m62-web-20261223/README.md). No key, account or charge.

- **Level 1, the wikis,** within the template's permission: a tool `wikis(game)` asks Wikidata (`wbsearchentities`, then the item's statements: two requests) for a game's
  wikis (Fandom's `P4073` and Gamepedia's `P6867`, now Fandom's; wiki.gg's `P11994`), its Steam application (`P1733`) and its website, and tells the model which ones Clipper
  may read. `search` and `read` take, besides an id of the list or a host of wiki.gg, any other wiki by its host (`FindWikiAsync`): its `robots.txt` must let a program read
  `/api.php` or `/w/api.php` (not for the hosts whose API rules govern: Wikimedia's, wiki.gg's, Miraheze's), and one `meta=siteinfo` finds it there; once per template.
- **Never asked** (`WebSources.Never`): the hosts whose rules refuse a program (Fandom, Reddit, 101soundboards, Weird Gloop's wikis, the Team Fortress Wiki, Liquipedia, UESP,
  Bulbapedia) and search engines' pages: by name, a host named `search.…` or with `searx` in it, and any address that is a search's results, a path part `search` or a `q`,
  `query` or `search` in its query (`WebSources.NeverPage`). A copy of one of those pages on another site is that page (`CopyOf`): in M9's run of set C the model, refused by Fandom, read the Wayback Machine's copy of
  its wiki, and that address goes no more. Their row says why, nothing goes, and the model is told to say where the lines are. A refusal of any other site
  (401, 402, 403, 429, `cf-mitigated`, a page that asks to prove a person reads) is final for the template, as in §40.4; a `robots.txt` rule refuses its own paths only.
  «No puede leer» is said of a site never asked, one that refused, or, before going further, one that is not a wiki Clipper found; after it, a page it could read is not one.
- **Going further asks** (233 A): when the model ends with nothing in the wikis, the loop stops and the list asks «¿Busco en las guías de Steam y otras páginas?», in every
  mode (`AssistantWebDto.Widen`, `POST …/web/{web}/widen` or `…/keep`). «No, pegaré el texto» ends with what the wikis gave. With «Buscar en otras páginas» the model learns that it
  may go further and gets two more tools: `steam(game, words)`, the store's search for the application when Wikidata gave none (`/api/storesearch`) and the Community's guide
  search (`/app/{id}/guides/?searchText=`), each with its address; and `page(address, part)`, any https page, its `robots.txt` read first (RFC 9309, for Clipper's group or `*`;
  4xx none, 5xx or no answer all refused; `Content-Signal: ai-input=no` refuses too), as text (`WebSources.Text`: no script, style, frame, drawing, form, navigation or hidden
  text; blocks as lines), in parts of 12,000 characters as a wiki's page. Clipper follows no link of a page by itself.
- **The limit** (234 B): `assistant_web_requests` in the application's settings, 30 by default, 30, 50, 100, 200 or 0 (none), with the language model in Modelos
  (`ModelsDto.WebRequests`, `POST /api/models/web-requests`). Every request counts, a `robots.txt` and a wiki's `siteinfo` with the request that needed them; one refused before
  its own went counts only what went. At the limit the loop stops and asks «He hecho N peticiones sin terminar. ¿Sigo?» (`More`, with `Next`): «Sigue» allows as many again
  (none: no limit), «Escribe con lo leído» takes its tools away. The model's steps are the requests plus ten. With no limit: nearly the same look (its tool, site and words
  without case, accents, order or repeats) more than three times is told to answer and, the second time, its tools are taken away (M7.3); three steps in a row that send
  nothing new end it too; «Parar» always.
- **While it waits** for either press, nothing runs: the model's conversation and Clipper's counts are kept with the template (`WebLoop`), the model is not held, and the press
  starts the loop again from there. «Parar», the internet switched off or the conversation forgotten ends it.
- **A question** gets a third way to end, `{"answer", "pages"}` (236 B): the answer as the model's words, and its pages, only those Clipper's own requests read or found, as
  links (`AssistantBlockDto.Sources`).
- **The first request's reason `internet`** reads «it needs the web: search, read a wiki or a page, or which games or characters have voice lines out there»: with no project open,
  «¿qué juegos tienen líneas de voz que podamos utilizar?» had been answered from the projects. As the first request moves with any change in what it reads (M7.4), M8's 200
  requests were measured again with it ([report](../../crossvoice-clipper/reports/M6.2-D283-MEASUREMENT-20261223.md), run 2): 193 right, none to the web that was not before.
- **`wikis()` with no wiki of wiki.gg named** says that many moved there from Fandom and Gamepedia under another name (`WebSources.Told`): for World of Warcraft Wikidata names
  only Fandom's wikis, and the one Clipper can read is warcraft.wiki.gg.
- **The rows** (235 A) carry where each went, `AssistantWebRequestDto.Source`: `wiki` (Wikidata's card among them), `steam` or `web`; a card is `Kind` `card`. The list's title
  says «Búsqueda en internet» once beyond the wikis; the meter shows no bar with no limit.
- **The end with nothing** offers, besides «Pegar el texto» and where the lines seem to be, «Buscar en el navegador» (`AssistantBlockDto.Search`): DuckDuckGo with the words the
  model gave for my own search, or its first search's, opened by my browser, never read by Clipper.
- **The draft's foot** keeps a page of Steam or the web with its site and no licence of a wiki.

### 40.8 Codes and tests

- **Tests.** `WikiTests` (what a tool gives the model, the addresses, the words of the route against M8's requests, the client against a fake wiki: user agent, gzip, refusals, redirects,
  the PC itself, http, size and time) and `AssistantTests.RegisterWeb` with a fake model that calls the tools (the modes, one question, a page in parts, a step asked again without
  thinking, Clipper's rules and the 30 requests, automatic and «Parar», the internet off, nothing of a project, an order hidden in a page, the route without a list, an answer not read,
  the diagnostics), and `BeyondTests` with `AssistantTests.RegisterBeyond` for D283 (the hosts never asked, `robots.txt`, a page as text, Wikidata and Steam against the fake server, going further with my press, the limit and its question, no limit's guard, a question's answer). The web's `assistant-wiki.spec.ts` against the «wiki» scenario, and `tools/ui-render --m62` (and `--m1` for 234 B).
- **Measurement.** `--live-web` asks the real model for each request of a set against the real wikis (`research/m62-wikis`); `research/m62-wikis/trial.py` is the trial outside the
  program that set B measured.

## 41. The assistant looks at my projects by itself (slice M7.3)

What M7.3 adds to the assistant (§36, §37, §40; D268, D275–D277): a question about my projects or about using Clipper is answered by the model after it looks things up by itself, with tools that
only read, as in a chat program that gives a model tools. Measured outside the program on set D ([report](../../crossvoice-clipper/reports/M7.3-CHECK-20261222.md)) and through the Engine on
set E ([report](../../crossvoice-clipper/reports/M7.3-ENGINE-20261222.md)); it did not reach D276's bars, and goes into the candidate as a trial (D277). The panel is
[222 A](../../design/m73-tools-20261222/README.md). No data format changes, and nothing here uses the network.

### 41.1 The route

The first request is M8's (§36.2), byte by byte but for the words of its reason `internet` (D283, §40.7). An action still goes to its card, a pasted list to its draft (§38), a wiki to its searches (§40) and an order about repeated files to Clipper's
card (§39). Any other question goes to M7.3's loop when the model converses and its context is 32,768 tokens or more (`LooksFor`); with a smaller context it is answered as M7.1 does
(§37.3), and a model that does not converse as M8 does. The loop runs inside the question's own turn of the model, so the extraction does not get in between.

### 41.2 The tools

- **`query(sql, project)`** (`ProjectTables`): one SQLite `SELECT` over every table of the open project's database, with the application's as `app` (attached by its path, then
  `PRAGMA query_only = 1`), or over another project's when it names it. Every connection is opened read-only, SQLite's authorizer lets a statement only read (and the pragmas that
  describe the tables), and a query stops after 20 seconds (reading a base of 572 MB for the first time took longer than 10 with the disk busy). Two functions help it: `says(text, words)`, those whole words in that order whatever the case, accents or punctuation, and
  `clock(ms)`, a time as minutes and seconds.
- **`read(file, from_minute, to_minute)`:** what is said in a file, in order, by minutes.
- **`compare(file)`:** M7.4's comparison of what is said in the project's files (§39), the pairs with their share and what Clipper would leave over.
- **`guide(search)`:** the guide's three sections nearest the words (§37.2), in the question's language or the other one.
- **What it reads:** at most 200 rows, 300 characters a cell and 12,000 characters a result, with how many rows there were. Lengths in milliseconds and times in UTC are said for it
  (`2 min 20 s`, `local 2026-12-11 17:22`), and a column's unit only where its name says one.
- **What it is told** (`AssistantTables.Instructions`): set D's instructions, rules and description of the tables, with what Clipper can do when asked and no ids in the answer (§50.4), and the first facts (the open project with its files, hours,
  characters and clips by state, every project's name, today and the local time), the earlier questions as a conversation (§49), and the question with its language.
- **What set E showed that the description of the tables lacked** (M9): a clip's history holds it whole with its state as a number; a category's clips are the ones with its id, never the ones with a word; a source's
  language set by hand holds for its files; a phrase and a special sound are two kinds of clip; an exported file's entry holds its translation; and joining two lists of the same thing multiplies them.
- **An argument ends where the model's own marks for a call begin** (`ToolConversation.Arguments`): sometimes it left `</parameter>` inside a text, and a query with it fails.

### 41.3 The loop

- The model's steps (`IAssistantModel.ToolsAsync`, `ToolConversation`), as M6.2's (§40.3): thinking on, temperature 0.3, top-p 0.8, top-k 20, 8,192 tokens a step, at most 30 steps, then one
  without tools. What was read first leaves the conversation first when it outgrows the context, and again if llama-server says it does not fit.
- **The same look again** gets «you already looked at exactly this»; **nearly the same look a fourth time** (the same query but for its words and figures, `AssistantTables.Shape`) is told to
  answer with what it has, and the second time its tools are taken away. A step whose thinking fills its room with nothing written is asked once more without thinking; a call llama-server
  cannot read is told once.
- **The model's check:** a second request gives it its answer in numbered pieces, against what it looked at. It may leave a piece out or take words out of it; anything else it writes is
  ignored (`AssistantTables.Changes`), so the check can never add a word. What I should do to get something goes too, unless the guide says that it does it. What counts as shown is what the looks returned and, in a conversation, what was said before in it (§49). An
  answer that looked at nothing is not checked: what it says comes from the facts it starts with, as the list of projects, or from the conversation, and the check took it out.
- **A query for the names that end with something** gets, with its rows, a line saying that a file's name has its extension after it (`AssistantTables.AsksNameEnd`): asked for the names LIKE
  '%[OLD]', nothing was found, and the model answered that no file ended so.
- **What a piece left out leaves behind** (`AssistantTables.Without`): a line that only introduced a list goes with it when nothing of the list stays, and so does an item left with a figure
  and no word.

### 41.4 What is shown

- **The answer as the model's check left it,** whole, as lines (`RichLines`, §37.1). Clipper's check of each sentence (§37.4) does not run on it (D277); with nothing left, Clipper says that it did not
  find an answer.
- **The looks (222 A, `AssistantBlockDto.Looks`):** each look in Clipper's words, never the query itself: the tables a query read, the file, the comparison or the guide's words, and what it found by
  Clipper's count (rows, phrases, pairs, sections); how many of the 30 it has used; `Looking`, `Checking` and `Ended`. While it looks or checks, the list has its own «Parar» and the turn's
  waiting line is not shown; once it has answered, the list goes under the answer.
- **«Parar»** cancels the question between two looks: what it looked at stays as an ended list, and the turn says that it did not get to answer.
- **Both clients** draw it: `src/assistant/Looks.tsx` and `AssistantLooks*` in the Desktop.

### 41.5 Codes and tests

- **Codes.** Event `assistant.answered` with `kind` `Looked`; event `assistant.checked` with how many lines were shown, how many pieces the model's check changed, the looks and the seconds;
  never the words or the queries.
- **Tests.** `AssistantLookTests`: the pieces and the check that only takes words out, a result as the model reads it, nearly the same look, and the whole question through the Engine with a fake
  model (the tools read only, writing refused, another project by its name, the comparison and the guide, no check of each sentence, «Parar», circling, and the smaller context). The web's
  `assistant-look.spec.ts` against the «look» scenario, and `tools/ui-render --m73`.
- **Measurement.** `--live-look` runs a set of questions through the Engine with the real model on a test copy; `research/m73-lookups/trial.py` is the trial outside the program.

## 42. Ordering the Library (227 A)

What 227 A builds (D282), from the [mockups](../../design/library-order-20261222/README.md): the Library's table ordered by a click on a
column's header, in both clients.

- **Where it is ordered.** Each client reads the Library whole (§32's reads since a revision merge into the same whole list) and already filters it itself
  (§13, §23), so the order is one step more after the filters, over the rows it holds; the Engine reads nothing new for it. The rule is
  `Client/LibraryOrdering`, which the Desktop orders with, and its copy `library/order.ts` in the web client. Each clip gets a key: a group that is never
  reversed (0 a value, 1 a sound without words, 2 no value), a rank, and a folded text (lower case, without accents and without what opens it before its first
  letter or digit); keys compare by numbers and ordinal text, and a stable sort over the rows' positions keeps equal keys in «Más recientes primero»'s order.
  Estado's rank is the state (doubtful, published, rejected) and, among the doubtful clips, the place in `ClipReasons.All` of the reason the table shows (a
  composed line's, or the first one). A row's key is worked out once for the column that orders (`ClipRow.OrderKey`, a `WeakMap` in the web client) and again
  when its clip or the language changes.
- **The project keeps it.** `library_order` in `project_settings` (`clip`, `character:desc`…; anything else reads as none), set by `PUT
  /api/projects/{id}/library/order` with `LibraryOrderDto` (`Column`, one of `LibraryColumns` or null, and `Descending`), which answers what was kept; a
  column it does not know is kept as none. Every read of the Library carries it (`ClipLibraryDto.Order`). Nothing is raised: the client that was clicked shows
  its order at once, and a client takes the project's order only from a whole read (the tab shown, the project opened, a reconnection) that no click came after,
  so a read on its way never undoes a click and another tab or client follows the next time it reads the whole Library. No schema change; a duplicated project
  keeps the order with its settings.
- **The headers** (`LibraryHeader` in the Desktop, `OrderHead` in the web client) go round with `LibraryOrdering.Next`: from A to Z, from Z to A, then none.
  While a column orders, its title is white and semibold with ↑ or ↓ in the accent; under the pointer or with the keyboard's focus a header shows ↕; the tooltip
  says what the next click gives («Ordenar por categoría», «De la Z a la A» or «Publicados primero», «Más recientes primero»), and a screen reader hears the
  column with the order it has now. The chosen clip stays chosen and is brought into view in its new place.
- **Decisions.** A decision that moves its clip (approving or rejecting while ordered by Estado, a doubtful clip approved with another category while ordered
  by Categoría) chooses next the clip that was below the decided one, if it is still listed and is not one the decision produced. Both clients take it
  before asking the Host, since the Library can be read again, with the decided clip already in its new place or out of the list, before the answer arrives; until then a clip that left the list stays in the editor;
  otherwise, and without an order, as before (§13, D112 point 7).
- **Measured** on 70,000 synthetic clips: the rule alone (`LibraryOrderTests`) takes 4–42 ms for the keys and 25–36 ms to order; the Desktop, off screen
  (`tools/ui-render --library-order`, two runs), 83–222 ms a click to filter, order and replace the rows, plus 27–72 ms of layout, and 47–58 ms for a whole read
  applied while ordered; the web client in Firefox (`library-order.spec.ts`), 29–119 ms from the click to the next painted frame.
- **Codes and tests.** Catalog keys `Clips.Order.*`. `LibraryOrderTests`: the clicks' order and the kept format, each column's rule with ties and what has no
  value, 70,000 clips, the project's order through the Engine with a restart and through the Host. The web's `library-order.spec.ts`: three clicks on a header
  with its arrow, tooltip and name, Estado and «Aprobar y siguiente», a reload and another tab, 70,000 clips, and a
  decision whose answer comes after the Library is read again, which `--library-order` checks in the Desktop.

## 43. A vertical or narrow window (slices V1–V3)

My vertical monitor maximizes a window at 1080 × 2512; Clipper needed 1180 at least and its pages 1100 to 1590
([audit](../../crossvoice-clipper/reports/VERTICAL-WINDOW-AUDIT-20261223.md), D284, D285). V1, the window and the
shell, V2, the Library, Voces and Exportación, and V3, every other page, the first start and the dialogs, are built.

### 43.1 The steps

Only the window's width decides, in both clients, with Overlay's own steps: from 1400 as before; from 1150 the sidebar at 156 and margins of 30
and 24; under 1150 a 64-pixel bar of icons, the names hidden and kept in each entry's tooltip, the brand and the tagline hidden, margins of 24 and
16; under 1000 the footer keeps its status only. The Desktop's rule is `Ui/WindowSteps.cs`, applied by `MainWindow.BodyResized` from the body's
width (so the off-screen renders get it too) and through `ShellViewModel.IsCompactNav` for what the XAML hides; the web's is the same in
`theme.css`, as media queries on the window's width. The window's minimum is 720 × 600: the Desktop's `MinWidth` and `MinHeight`, the web's
body, which scrolls sideways below it instead of hiding its right side.

### 43.2 The Desktop's window

`Services/WindowPlacement.cs` keeps Windows' own placement of the window (its normal position, in its monitor's pixels, and whether it is
maximized) in `desktop.json`, half a second after each move, resize or change of state, since Clipper can end by `Application.Shutdown` without
the window saving on closing. At `SourceInitialized` it puts the window back when that place is on a monitor now; otherwise, and at the first
start, the window keeps its 1600 × 900 and is maximized when that does not fit its monitor's work area.

### 43.3 The project's header and tabs

The header's buttons sit beside the project's name while the name keeps 320 beside the cover; otherwise they go under it, and under 1000 of
page the cover is 64 (`ProjectView.HeaderResized`; the web's `.hero-row` wraps). The tabs come closer together under 1000 of page and the ones
that do not fit go into «Más», a tab at the right end whose menu lists them; when the chosen tab is one of them, «Más» shows its name and is
marked (`ProjectView.LayoutTabs`, which measures each tab afresh, since WPF would answer with the size kept from before its padding changed; the
web's `ProjectTabs`, which measures a hidden row of the same tabs).

### 43.4 The assistant beside a page

The assistant sits beside a page while the page keeps its own minimum, and goes over it otherwise. Every page keeps 1000 as before; the
Library keeps 1190, what its table and editor need side by side, so the clip the assistant talks about stays beside its list
(`ShellViewModel.RefreshPageMinimum` and
`AssistantViewModel.SetPageMinimum`, called when the page or the project's tab changes; the web's `pageMinWidth` from the place the assistant
already follows, and `sideWidth` for the sidebar's step).

### 43.5 Pages with two panels (V2)

The Library, Voces and Exportación each place their two panels by one rule, the Desktop's `ViewModels/PanelArrangement.cs` and the web's
`arrange.ts`: side by side while both keep their minimum; otherwise one above the other in a page taller than wide (Voces and Exportación in
any page); otherwise, in the Library only, one at a time. Each page decides from the room it is given, not from what its grid measures, since a
grid grows to what its content asks for: the Desktop's views keep the constraint of their `MeasureOverride`, the web's the page element's size
(`useRoom`). Side by side needs the table's five columns (724 with the Desktop's panel, 640 of the web's content), the divider and the editor's 460 in the Library; the characters' 330, 18 and the
samples' 640 in Voces; the choices' 400, 16 and the preview's 720 in Exportación.

- **The Library.** One above the other, the table goes on top and the line between them is dragged up and down; its height is kept
  (`libraryTableHeight`, the web's `clipper.libraryTableHeight`), else 55 % of the page, the editor keeping 320. One at a time, a click on a row
  (not on its ▶) or Enter opens the clip in the whole page, with a bar of «Volver a la lista», where it is in the list and «Anterior» /
  «Siguiente» (the model's own `step`). Side by side, the line still makes the editor wider until the table keeps 480 (D113). A table
  narrower than its five columns hides its state column and shows each clip's state and reason under its words (the Desktop's inherited
  `NarrowTable`, the web's container query); filters under 1000 put their lists under the search.
- **Voces.** One above the other, the characters go on top, as many to a row as fit up to four; their height is kept
  (`voicesListHeight`), else what their rows need up to 45 % of the page, the samples keeping 420. The video goes above the phrases when the
  samples' panel is under 700.
- **Exportación.** One column in the order things are chosen: «Se generará» and the buttons move under the choices; from 640 the profiles go
  two by two and the character sits beside the destination; each panel is as tall as what it holds, and the page scrolls when it is longer.
- **«Colocación».** A button at the end of the tabs' row on these three pages (only its icon under 1000) chooses by the window, side by side
  or one above the other, and which panel goes first. Side by side where both do not fit stays one above the other. The Desktop keeps it in
  `desktop.json` (`arrange.{page}`, `arrange.{page}.order`), the web in the browser (`clipper.arrange.{page}`).

### 43.6 A low window

When the page under the project's tabs would be lower than the least it is used at, the project's page scrolls as a whole and its header
goes up out of sight, instead of squeezing the page: 380 for every tab, 480 for the Library in a page under 1000 (its filters take two rows),
600 for Voces one above the other (150 for the characters, 18 and 420 for the samples). The Desktop's `ProjectView.MeasureOverride` measures
the header and switches `ProjectScroll`; the web gives `.tab-body` that least as its `min-height` (`pageLeast`) and `.content` scrolls.

### 43.7 The other pages, the first start and the dialogs (V3)

Four pieces do it in the Desktop, each deciding from the room it is given; the web does the same with container queries on the panel that
holds each part.

- **`Ui/PanelSplit.cs`**, a grid of two panels with a «Colocación» (`PanelArrangement`): side by side while the fixed panel and the rest's
  least fit, else one above the other, and a scroll viewer around it scrolls down then. The first panel may have alternatives (the
  Compositor's proposals or editor); a hidden second panel leaves the whole page to the first. Resumen («Detalles», 380), Fuentes with a file
  open (the file at 600, beside the table instead of over it as before), Extracción before it starts («Antes de empezar», 520), the
  Compositor (the inventory, 470) and Categorías (the templates, 250, above in a short list) have «Colocación»; the category's two halves,
  the Compositor's request and the licences' two lists use the same piece without it. The web's pages read the same choice from
  `arrange.ts`, and Fuentes and Extracción say when they have two panels (`useOffer`) for the tabs' button.
- **`Ui/FoldingRow.cs`**, a table's row that keeps its first and last columns and puts the ones between them in a second line when the
  table does not fit (export profiles, Fuentes, the first start's models, Modelos' strip and folder, Extracción's files with their stages
  under the name); a heading row hides those titles, and Proyectos keeps its state and says its figures in words under the name instead.
- **`Ui/ReflowRow.cs`**, a text and its control, the control under the text when the text would keep less than 300 (Ajustes, which loses its
  fixed 980; Modelos' extra memory; the first start's language and library; the headers of Categorías and Fuentes).
- **`Ui/FitGrid.cs`**, as many columns as fit (Modelos' cards and components, the first start's templates).

Centered blocks keep their width at most (`MaxWidth`) instead of exactly, and a scale's steps wrap their words. A dialog is never wider or
taller than the main window's monitor less 48 (`Dialogs.Fit`, from `WindowPlacement.WorkArea`); the web's is never wider than the window less
32, and what sits side by side in it goes one below the other under its own width (the licences' lists, choosing a folder, adding a source,
the cover, duplicating).

### 43.8 Checks

`tools/ui-render --narrow --shell` checks V1, V2 and V3 at 1600 × 900, 1280 × 900, 1080 × 2512, 800 × 900 and 720 × 600 in Spanish and
English: the sidebar's step, the names in tooltips, the footer, nothing cut in the sidebar, the header or the tabs, every tab shown or in
«Más», the assistant beside Voces and over the Library at 1600; then the Library, Voces and Exportación in each arrangement, the Library's
clip opened, stepped and closed, «Colocación»'s choices and order, the page that scrolls as a whole in a low window, and nothing cut in any
of them; then every other page, tab and state at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600 with nothing cut that is not already cut
at 1600, and the licences at a monitor turned upright's width with their lists one above the other. `narrow-shell.spec.ts`,
`narrow-panels.spec.ts` and `narrow-pages.spec.ts` check the same in the browser, with a tab chosen from «Más», the page that scrolls
sideways below 720, the arrangement kept after the page is opened again, and every page and dialog with nothing cut, nothing past the
window's edges and nothing but «Cobertura» scrolling sideways. `--narrow` without `--shell` also measures, page by page, the narrowest
window with nothing cut, as the audit did.

## 44. Overlay's languages: the foundation and the German pilot (slice I1)

What I1 builds (D286, D287, D290), from the [audit](../../crossvoice-clipper/reports/LANGUAGES-AUDIT-20261222.md)
and the [mockups](../../design/i1-languages-20261222/README.md) (229 A, 230 A, 231).

- **The roster.** `Languages.Roster` (Contracts) holds CrossVoice Overlay's 30 languages in the order of its `languages.json`: code, own name, English
  name, flag, the culture its numbers and dates are written with, CLDR plural forms, and whether a language model translated it. `Languages.Supported`
  is the ones Clipper ships a catalog for (English, Spanish and German in I1; Arabic waits for I3), and a test holds it equal to the catalogs of both
  clients. The web client gets both lists through the generated contracts (`LanguagesRoster`, `LanguagesSupported`).
- **Resolving a preferred language.** `Languages.Resolve` takes a list in order (Windows' preferred UI languages through `GetUserPreferredUILanguages`,
  the browser's `navigator.languages`, the launch page's `Accept-Language`) and gives the first one Clipper ships, as Overlay's `LanguageCatalog`: the
  exact code, the script or region for Chinese (Taiwan, Hong Kong and Macao are traditional) and Portuguese (any but Brazil's is Portugal's), «no» and «nb»
  as Norwegian Bokmål, then the language alone; none, English. The first start, the launcher and the launch page use it.
- **Cultures and plurals.** `Languages.Culture` gives each language's culture without the user's overrides and always on the Gregorian calendar (Arabic's
  and Thai's defaults would write another year); `Loc` still sets the thread's culture with it, as before. `Languages.PluralCategory` is Overlay's CLDR
  table; a counted text's key ends in its form (`.One`, `.Few`, `.Many`…) and falls back to `.One` for 1 and `.Other` otherwise when a catalog has no key
  of that form (`Loc.PluralKey`, `AssistantWords`, the web's `pluralKey` through `Intl.PluralRules`).
- **The catalogs.** The Desktop's `Strings.<code>.resx` are its satellite assemblies (one `EmbeddedResource` rule for all), the web client's
  `strings.<code>.json` are generated from them; English and Spanish come with the page and the others are loaded the first time they are chosen. A key
  a translated catalog lacks shows its English (the resource manager's own fallback, `catalogs.en` in the web) and the Desktop records
  `settings.texts_untranslated` with the language and how many, once per language while it runs. An unfilled placeholder goes with any language's
  quotation marks around it.
- **What is translated, and how.** `tools/localization/catalog.py`: `contexts` writes `contexts.json` (the files each key is used in), `export-work` the
  missing, stale and unchecked entries of a language in batches with their English, Spanish, places and source hash and the glossary
  (`tools/localization/glossary.json`), `apply` checks a whole response (the current source hash, placeholders, protected names, script) before it writes
  `Strings.<code>.resx` and the records of `translation-state.json` (source hash of the English and the Spanish, translation hash, status, how it was
  checked; what entries have in common is written once and named by its place, D309), and `validate` lists per language what is missing, stale, unrecorded, edited or unchecked. `Build-Release.ps1` runs `validate --release` first,
  so a release never ships a language with one; between releases the suite does not fail on a missing text.
- **The selector** (229 A, 230 A). Desktop `Views/LanguagePicker`, web `languages.tsx`: the field with the flag and the own name opens the shipped
  languages in the roster's order with a search box that takes the keys at once; a row has its flag, its own name and, in grey, its name in the
  interface's language (`Settings.Language.Name.<code>`, in every catalog); the search folds case and accents and matches those, the English name and the
  code. Only a click or Enter chooses; the arrows move a cursor, Escape closes. Under it, a language a model translated shows `Settings.Language.Translated`
  in that language. The 30 flags are Overlay's (Flagpedia, with `SOURCES.json`).
- **Fonts.** Each Desktop window takes the interface's language as its WPF `Language` (`Loc.FollowInWindows`), so Windows' fonts draw the scripts Noto
  Sans lacks with that language's forms; the web client names Windows' and Noto's fonts per `:lang()`.
- **What follows the interface's language elsewhere.** The clips' translation names the language in English in its prompt («German»), and a source's
  language counts as the interface's by its base (`Languages.Same`: Whisper's «pt», «zh», «no»). The CSV separates columns with «;» where the language
  writes a decimal comma. A category or suggestion without the interface's text shows its English, then any. The installer keeps English and Spanish
  until I2 (any other language goes as English), and the Linux scripts too. The assistant's languages are I4's (§45).
- **Tests.** `LanguageTests`: the roster, resolving, cultures and plural forms, the CSV per language, the shipped languages and their names and flags,
  and what a translated catalog keeps of the English one (placeholders, plural forms, protected names, script). `PlatformTests`: the launch page by the
  browser's languages. The web's `languages.spec.ts`: the search, Enter and Escape, German at once with its line, a reload, and a browser that prefers
  Swiss German. `tools/ui-render` draws the main screens in German too and lists in `cut.txt` the texts wider than their place.

## 45. The assistant in the other languages (slice I4)

What I4's code does (D288), written on I1's tree before its measurement, corrected after it, and with each language's behaviour as I decided it from the
measurement (D296): with the recommended model the assistant answers in the message's language, any of the 30.

- **What each model does in each language** is in one place, `ModelLanguages` (Domain), and follows what the model may do (`AssistantAbilityNow`, §36):
  - **the language of an answer** (`AssistantSpeech`): the recommended model, also as a file imported by hand, `Every`: the message's; an imported one nobody measured,
    `Asked`: Spanish, English, the screen's and one asked for in the chat; Qwen 3.5 4B, `Two`: Spanish and English;
  - **«Revisión automática»** becomes «Preguntar cada vez» for a message written in one of nine languages (`AsksFirst`; Thai since D298's measurement), in `ProposeActionsAsync`, as with a pasted text.
    `AssistantAsked.WrittenIn` keeps the message's own language, or the earlier message's when its words do not tell, apart from the one it is answered in;
  - **the clips' translation** (`Translates`): with the 4B, into twelve languages and English. The extraction, the queue's idle translation and the Compositor's pass ask
    `TranslatesClips` before the model; a clip not asked for is not marked as tried. The mark of a clip tried carries the model, and `ActivateLlm` starts the queue, so the clips one
    model left are translated by the next. `ExtractionDto.Translates` tells both clients whether to say that the clips are translated.
- **An answer in two languages.** With the 4B, the requests, the sentence check and a template's draft are in the answer's language (`AssistantAsked.Language`, English), and Clipper's
  texts in the screen's (`Shown`, which is the turn's language for the clients). In every other case both are the same.
- **A question with images** (§48) is answered in the turn's language, chosen as above; one of images alone goes by the message before, or the screen. Its words are read as the wikis'
  (`AssistantWebWords`) in the message's language, as without images. An order with images asks in every language, whatever `AsksFirst` says.
- **The message's language.** `AssistantTongue.Of` decides by the script first (Greek, Cyrillic with Ukrainian's own letters, Arabic, Devanagari, Thai,
  Hangul, kana for Japanese, simplified or traditional Han by their common forms): one letter in nine is enough, a Han, kana or Hangul character counting
  as three, since a short message can hold more Latin letters in its names («Game communication») than of its own. Otherwise Spanish's and English's words
  count as before, and another Latin-script language wins only when it has more than both. It counts its everyday words, its own letters (three points a
  group: «ß», «ł», «ř», Vietnamese's vowels with a tone mark…, each group naming every one of the 30 that writes it) and the words its own screen writes
  (`ScreenNames.Vocabulary`, from its catalog), in the forms the language gives them. A word Spanish or English also has counts for both sides; one that only
  the Spanish or English screen shares counts for neither. When another language would win, the words that only Spanish's screen writes («muestras») count for Spanish if the line has one of its everyday words too: without
  accents, «de que temporada confirme mas muestras de voz» was read as Portuguese on an English screen. Vietnamese goes without its screen's words, which are English ones once their marks are gone
  («thẻ», «the»). The interface's language decides a tie, and between two a line cannot tell apart (Brazil's or Portugal's Portuguese, Danish or
  Norwegian, Russian or Ukrainian, the two Chinese). M8's requests in Spanish and English are told as before.
- **The letters of an answer.** The first request's grammar let its words be written with Western Europe's letters only (§36.2), so that no figure
  came out in another script. An answer in Russian was then written in Latin letters, and one in Czech changed to English half way. Each language adds
  its own letters now (`AssistantLanguage.OwnLetters`), never its script's digits nor the characters Chinese and Japanese count with, but «一».
  Spanish and English add none, and their instructions, data and grammar keep their bytes.
- **Asking for a language.** `AssistantTongue.Asked` takes the 30 by their English, Spanish and own names, with German's verbs («antworte auf Deutsch»,
  «sprichst du Deutsch?») and a few of French's, Italian's, Portuguese's and Dutch's. `AssistantTongue.Answerable` gives the language the turn is answered
  in with the active model: one of the 30 asked for in the chat, which the conversation keeps until another is asked for, or the one written in, as far as the model's
  `AssistantSpeech` goes; English otherwise. One asked for that the model does not answer in is kept without effect until a model that does is the active one. The first turn in
  English for another language, and the first after the model changes, starts with a line: with the 4B, `Assistant.Say.LanguageModel` («German: with Qwen 3.5 4B I answer in English.
  Qwen4 35B A3B does answer in that language.»); with an imported model, `Assistant.Say.LanguageNotYet` («German: I answer in that language when you ask me to, or when it is Clipper's
  language. For now, in English.»). Asked for alone, a language Clipper ships gets `Assistant.Say.Language` as before, and one without a catalog `Assistant.Say.LanguageOther` («French: sure,
  I'll answer in that language. Buttons and cards stay in Clipper's language.»). A language without a catalog has no words of Clipper's in the requests.
- **How each request names the answer's language.** `AssistantTongue.AnswerIn` writes the second request's, a look's and a wiki's line: Spanish's and
  English's as M7.1 measured them, another one by its English name, its own name and the register of Overlay's website from the glossary
  («GERMAN (Deutsch, informal «du»)»). The first request's «ANSWER LANGUAGE» keeps Spanish's and English's bytes; another language adds Clipper's words in
  it (`AssistantScene.Words`), and so do a look's instructions.
- **Clipper's words and the screen's names.** `ScreenNames` reads every catalog Clipper ships (the Engine embeds all `Strings.*.resx`), each the first time
  it is needed. `Words(language)` builds «Clipper's words in German: Library = Bibliothek, doubtful = Zweifelhaft…» from thirteen keys; `Translate` gives a
  name in another language by its key, when all its keys agree; `Knows(name, language)` reads any language. The second request's facts name the screen's
  language when it is not the answer's, and the answer's words from its catalog. The guide stays in Spanish and English: on a screen in another language,
  each name in bold becomes that screen's by its key (`GuideBook.OnScreen`).
- **The grammar's language value.** The action that changes Clipper's language takes the English name of each language Clipper ships («interface in
  German»), Spanish and English first; it grows with each catalog. This value is in the grammar every first request shares, so M8 is measured again with
  both models, Spanish and English included. Since I2 the instructions describe it as «Spanish|English», their bytes as M8 measured them: the 30 names
  written there would take the first request past 4,096 tokens; the grammar alone holds the 30, and the measurement says whether a model writes the
  one asked for.
- **Comparing names by their script.** `AssistantLanguage.Key` leaves a text in Latin, Greek, Cyrillic or Arabic letters as before (lower case, without
  marks); Devanagari's and Thai's vowel signs and Japanese's voiced kana keep theirs, and Chinese, Japanese and Thai, written without spaces, count each
  character as a word, a Thai sign with its letter.
- **The sentence check per language.** A letter above Latin's is a slip into another script unless it is the answer's own (`AssistantCheck`). German
  has its number words in the check and in the request's numbers; a language without them has none, rather than English's. Since the measurement:
  - a Latin-script language other than Spanish, English and German compares its number words as it spells them (`AssistantLanguage.Spelled`), since without its marks Hungarian's «fél»,
    half, is «fel», up;
  - a figure is told from the counter or the word written against it in Chinese, Japanese, Korean and Thai («87件»), and from an ending after a hyphen, a colon or an apostrophe
    («61-gyel», «25:llä»);
  - the words that announce a name on the screen («the … menu», «press …») are looked for in Spanish and English only; in the others a name is checked by its marks;
  - a name of the screen with a value in it («Approuver les {count} clips», which the guide writes with N) is known in every language (`ScreenNames`).
- **Templates and the word routes.** A drafted category is written in English, then in Spanish, and in the draft's language (the answer's) when it is
  another one Clipper has the form for (German: instructions and two samples, checked as the Spanish one); without it, the category shows its English,
  and so does a suggestion's name. A draft's name goes in its language. The repeated files' and the wikis' routes read German's words too. A clip's translation goes into the interface's language,
  whichever it is, when the model translates into it (D296).
- **The clients.** The web client loads an answer's catalog when it is not the screen's, and draws its cards in that language; the Desktop's
  `AssistantWords` already reads any culture. An answer in a language without a catalog has its cards in the screen's language in both.
- **Tests.** `AssistantLanguageTests`: the language of a message in 18 languages and two by the screen, asking for one, every answer line,
  Clipper's German words and the guide on a German screen, names by script, the check's script and number words, a template
  drafted in German, and the action with German. Of D296: which language each kind of model answers in; Qwen4 in the message's without asking; an imported model with I4's rule and
  its line, once; the 4B in English with its line, Clipper's texts on a German screen, what it does not keep, and the change of model; «Revisión automática» in the nine languages,
  and by the message's language rather than the answer's. The first request's bytes in the 30 languages are held by their SHA-256, which the measured build gives too. `ExtractionTests`
  and `ComposerTests`: what the 4B translates and what waits, the saved ones left alone, and a clip translated when the model changes. The earlier assistant tests pass unchanged.
- **A clip's translation** loses the marks of the answer's format left after it («Lataan!},{»); one that repeats itself up to the limit of 600 characters, or has letters of a script
  that is neither its language's nor the line's, is left out, and the clip keeps its own words (`LlmClipClassifier.Readable`). The classifier's instructions keep their bytes.
- **Measured** in the 28 languages with both models, and Spanish and English again with the 30 languages in the grammar, whose answers do not change
  ([report](../../crossvoice-clipper/reports/I4-MEASUREMENT-20261223.md)); D296 comes from it. The 4B answering in English a message in another language was not measured apart.
  `--live-talk … replay=<folder>` passes the words of an earlier run through the guide, the facts and the checks of now, without a model.

## 46. Overlay's other languages: the catalogs, the installer and the assistant's words (slice I2)

What I2 adds to I1 (D286, D287, D289), every text translated by a language model and checked as I1's
German was; nothing is read by a native speaker yet, and the selector says so under each language.

- **The catalogs.** Each language's `Strings.<code>.resx` and its record in `translation-state.json`, written by `tools/localization/catalog.py apply`.
  The glossary (`tools/localization/glossary.json`) holds each word's term in every language and each language's register, quotation marks and
  style («languages»); where CrossVoice Overlay's catalogs or its website already translate a word (Profile, Voiceline, Library, Compositor,
  doubtful), its term is Overlay's. Labels are translated first; the sentences that name a button, a page, a tab, a column or a state then get
  those labels' translations, and the labels beside them when the screen joins them into one sentence, so a sentence and the screen agree. A
  label with the same English and Spanish takes one translation in a language. Where a language's «one» form also covers other numbers (French,
  Brazilian Portuguese and Hindi: 0; Russian and Ukrainian: 21, 31…), the singular writes `{count}` in place of the English «1»: the catalog
  check and `LanguageTests` allow that one extra placeholder in a `.One` key.
- **The built-in templates and the suggestions** carry their definitions, examples and exclusions in all 30 languages, German's too, which I1 left in
  English (`tools/categories/build_builtin.py` copies every language of its source), and their versions go to 2, so a built-in template not edited takes them by itself and an edited one
  offers the new version (D21, D70). Classification still reads the English.
- **The installer.** `tools/release/installer-texts.json` holds, per language, Inno Setup's messages Clipper changes, its own pages and notes,
  the uninstall window, the Linux scripts' lines and the menu entry's comment; `tools/release/installer_texts.py` writes
  `installer-languages.iss`, which `clipper.iss` includes (each language's entry, messages, catalog folder to remove on update), and
  `linux/messages.txt`. Inno Setup ships no messages for Greek, Hindi, the two Chinese, Vietnamese, Indonesian and Romanian: theirs, translated
  from its `Default.isl`, are in `tools/release/languages/`. Inno Setup's names take no hyphen (`ptBR`); Clipper writes that name for the next
  update (`InstalledCopy.InnoName`), and the uninstall window takes any language the installer has.
- **The Linux scripts.** `install.sh` and `uninstall.sh` resolve the system's locale as Clipper does (`pt_BR` is `pt-BR`, `zh_TW` is `zh-Hant`,
  `nb` and `no` are `nb-NO`) among the languages `messages.txt` has, read each line from it with English for one it lacks, answer yes with the
  language's own letter («J», «O», «T»…) as well as «y», and write each language's `Comment[…]` in the menu entry. English and Spanish stay in the
  scripts as they were.
- **Export names** (D289): `ExportNames` keeps the letters and marks of a non-Latin name («Мандо Джарин» is «МандоДжарин», «ジョン»
  stays), takes accents off Latin letters only, and cuts a text without spaces within its limit, never between a letter and its marks.
- **The assistant's words** (`Domain/assistant-languages.json`, `AssistantLanguages`): per language, the register of its answer lines, the verbs, names
  and words of a request for a language («réponds en français», «日本語で答えて», name before verb too), the numbers written as words for the sentence
  check, and the words of the repeated files' and the wikis' topics. They are read only for a message in that language, so Spanish, English and
  German read exactly as before. A category drafted in another language takes two of Squire Boy's categories as its samples, and its letters
  and sentence ends are its script's.
- **With every catalog in.** `Languages.Supported` is the whole roster. The assistant's line for one of the 30 without a catalog
  (`Assistant.Say.LanguageOther`) has no language left to say it for, and stays for a catalog ever withdrawn.
- **Tests.** `ExportTests` (names in other scripts), `PlatformTests` (the installer's names), `AssistantLanguageTests` (the other languages'
  words), `CategoryTests` (the templates' hashes at version 2), and `LanguageTests` over every shipped catalog. `tools/ui-render --all-languages`
  draws the main screens in the 30, `--languages ar,ja` in some, and `--m8 --languages …` the open assistant; `--narrow --shell --languages …` lays out
  the narrow window (§43) in them, as `narrow-pages.spec.ts` does in the browser with `NARROW_LANGUAGES`.

## 47. Arabic, right to left (slice I3)

What I3 adds (D286): Arabic's catalog, translated as the others, and the interface mirrored for it in both clients, as CrossVoice Overlay
mirrors its own.

- **The Desktop.** Each window takes the interface's direction with its language (`Loc.Direction`, from the culture's `TextInfo.IsRightToLeft`),
  so WPF mirrors every layout: columns, panels, margins and the order of buttons. What is not text keeps left to right: the waveform, whose time
  runs left to right as in every audio editor; a moment's video; a picture (an implicit `Image` style); a project's cover and its framing.
- **The web client.** The page's `dir` follows the language (`direction()` in `i18n.ts`), and both sheets and the components' own styles are written in
  logical directions (`margin-inline-start`, `inset-inline-end`, `text-align: start`…), the same as before in a left-to-right language; a check of
  `languages.spec.ts` reads them and fails on a one-sided margin, padding or edge written as left or right. What has no logical form (the chosen row's
  bar, a list field's arrow, a header's light) has its own rule under `[dir="rtl"]`. The waveforms, the composed
  lines' strips, a moment's bar and the gauge keep left to right.
- **Arrows.** Arabic's texts write «{from} ← {to}» where the others write «→», since an arrow keeps its direction in a right-to-left line.
- **Digits.** Every window draws digits as European ones (`NumberSubstitution`, as Overlay's values): WPF would otherwise draw them as Arabic-Indic
  after Arabic letters only and read them as Arabic numbers, which breaks an English sentence with a number into pieces in reverse order.
- **A text someone wrote.** A question to the assistant, its answer and a clip's words take the direction most of their letters are written in
  (`Ui/ContentDirection` in the Desktop, `textDirection` and `dir` in the web client), as a browser's `dir="auto"` but by the majority, so an
  Arabic answer that starts with a character's Latin name stays right to left; English inside an Arabic window reads whole, its final stop at its
  end, and Arabic inside a Latin one right to left.
- **Not mirrored on purpose:** numbers and Latin names inside one of Clipper's own Arabic sentences follow the Unicode bidirectional algorithm, as
  Windows and the browsers draw them; the installer and the Linux scripts are Inno Setup's and the terminal's own right to left.

## 48. Images with a question (slice «capturas»)

What images add to the assistant (§36, §37, §41; D292–D295): I paste, drop or choose up to 10 images in the box and ask
about them. Audited in [the audit](../../crossvoice-clipper/reports/ASSISTANT-IMAGES-AUDIT-20261222.md) and measured outside the program in
[the measurement](../../crossvoice-clipper/reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md); the screens are [248 A, 249 and 251](../../design/assistant-images-20261222/README.md).
Nothing of an image is written to disk, and nothing here uses the network.

### 48.1 The images of a conversation

- **Sent one by one** (`POST api/assistant/conversations/{id}/images`, the PNG as the body): the client reads what was pasted, dropped or chosen as a cover is read (PNG or JPEG, 16 MB,
  8,192 pixels a side, upright, sRGB; `CoverImaging`, `covers/image.ts`), shrinks it within 4,096 pixels a side and writes it as PNG within 16 MiB. The Engine reads it with
  `CoverPng.Decode` (8-bit RGB or RGBA, not interlaced) and writes it again with only its pixels (`PastedImage`), and gives its id and size (`AssistantImageDto`).
- **Waiting for a question:** at most 10 a conversation; a question takes the ones it names, in order (`AssistantAskRequest.Images`), and the others go. An id of an earlier question's
  image of the same conversation is taken too («Reintentar»).
- **Kept** in the Host's memory with the conversation: the last question with images keeps them whole, the earlier ones at 1,280 pixels (`ShrinkEarlierImages`); `GET …/images/{image}`
  gives one to show; «+» and Clipper's close forget them. `AssistantTurnDto.Images` lists a question's.
- **Refused** (`assistant.not_ready`): `image` (not such a PNG), `images` (more than this PC takes), `imageAndText` (with a pasted text), `imagesModel`, `imagesMissing`, `imageGone`.

### 48.2 Whether images go, and how many

`AssistantDto.Images` (`AssistantImagesDto`): `ready` when the active model has an image reader in the catalog and it is on disk whole, `missing` when it is not, `model` when the model
has none (the 4B, an imported model that is not the catalog's Qwen4 IQ2_M); how many go with a question, `AssistantImages.ForContext` of the context it will have (the loaded model's,
or before it loads 32,768 when the model and its reader fit the card whole and 8,192 otherwise): `(context − 4,096) / 1,024`, at most 10; and the limits a client writes within.

### 48.3 The route

In `AnswerAsync`: a question with images skips the language-only answer, repeated files and a draft's change. With no words it goes straight to the images' loop. With words, the first
request (§36.2) reads them alone; a `DO` becomes its cards, and `ProposeActionsAsync` turns «Revisión automática» into asking for them; anything else goes to the images' loop, with
the note `Assistant.Image.NoWeb` when the words were a wiki's (`AssistantWebWords`). The earlier questions are told to it as M7.3's are, one with images as «[with N images, not shown again]».

### 48.4 The loop

`ImagesAsync` (`AssistantImages`), as `research/assistant-images/trial3.py` with `trial4.py`'s retry: the measured instructions, with what Clipper can do when asked (§50.4); my question's message with «Image N:» before each image
(`data:image/png;base64,…`) and «[Answer in Spanish.]» or English after the words, or another language as every other request names it (`AssistantTongue.AnswerIn`, §45); tools `guide(search)` (§41.2's) and `zoom(image, left, top, right, bottom)`, thousandths put in order,
at least 50 each way and within the image, whose part goes back at its own size in the tool's result (`PastedImage.Crop`); thinking on, temperature 0.3, top-p 0.8, top-k 20, 8,192 tokens
a step, 10 steps and 6 zooms. A call llama-server cannot read is asked again without thinking, then without tools; an empty last answer or a call written as words gets «Answer the question
now in words, with what you have seen.» without tools.

A PNG over 4 MiB, an image's or a zoom's, goes as a copy at the size llama-server gives it anyway (`PastedImage.ToSend`, `AssistantImages.Seen`: 1,024 tokens of 32 × 32 pixels at
most), because llama-server answers 413 to a request over 100 MiB (cpp-httplib's own limit, with no argument to raise it) and base64 adds a third: four captures of 12 MB and their
zooms were too many. Ten images and six zooms now take 94 MB at most, of the 104.9 it takes. A zoom always cuts the whole image.

More images than the loaded context takes, or llama-server's «context», fail the turn with `imagesContext`. The panel shows each
zoom and search as M7.3's looks (222 A, kind `zoom`); the answer is shown as lines, with no check after it.

### 48.5 The image reader

`CatalogLlm.Projector` (Qwen4's `mmproj-F16.gguf`; `tools/models/build_catalog.py` reads it from the model's revision). `LlmEndpointAsync` starts llama-server again under the question's
turn when a question with images finds it without the reader (`_vision`), and `LoadLlmAsync` keeps the reader for every load until the model is released (`_wantVision`); a model the queue
or the Compositor had stays theirs. `LlamaServerLauncher.Arguments` adds `--mmproj <file> --image-max-tokens 1024`; whether the model fits whole counts 1,400 MiB more for the reader.
The `models.llm_loaded` event says whether it came with it.

It is part of the model's package (250 A): `CatalogLlm.Package` is the model's files and its reader, which its size, what is downloaded, the disk it takes and its removal count
(`LlmDto.ReadsImages` gives Modelos its label). It is not in `CatalogLlm.Files`, so the model's fingerprint does not change and `LlmReady` does not ask for it: a PC that has the model
keeps using it, `AllReady` is false until the reader is there, and the next start's provisioning fetches that file alone, verified as any other (§8). An active model imported by hand
that is the catalog's own file (§36.5) gets it the same way (`ProjectorOf`), counted apart from the model's size, and loses it when it is removed unless another copy uses it.

### 48.6 In a narrow or low window

The panel's own width decides (§43): under 420 the internet's chip in the box's row keeps only its icon, over it its words are trimmed first and then the permission's name
(`AssistantViewModel.ModeWidth`, `ShowChipWords`; the web's `.slim`). The box's thumbnails take at most a quarter of the panel's height, less in a low window, and scroll past it, and the viewer's image is as
tall as leaves its title, «‹ ›» and note in sight, never under 140 (`AssistantView.PanelResized`, `ViewerResized`; the web's `theme.css`).

In Arabic (§47) the panel is mirrored but the images are not, «‹ ›» point the other way, and ← goes to the next image. The images' texts are in the 30 catalogs (D287), and both
clients' narrow checks take any language (`tools/ui-render --images --languages`, `NARROW_LANGUAGES`).

### 48.7 Codes and tests

`AssistantImageTests` (the zoom's part, the context's images, the PNG written again, the heaviest request, llama-server's arguments, the route through the Engine with a fake model, what is refused and kept,
the retry, the reader in the model's package, and loaded only with an image); the web client's `assistant-images.spec.ts` against the fixture's `images` scenarios; the Desktop drawn
off screen with `tools/ui-render --images`. `--live-look` takes a question's images for the runs with the real model. Both clients' checks also lay the box with ten images and the viewer out at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600, with the panel at 460 and 360.

## 49. The conversation's memory (D297)

### 49.1 What is kept

A conversation keeps its last 200 questions in the Host's memory (§36.2), of any project. Each turn keeps what it was answered in a few words (`Told`, with the cards' steps as they are now),
and, when a search was made for it, how that ended (`Searched`): the template with its categories' number and pages, the answer with its pages, nothing and why, or what it asked.

### 49.2 What each request is told

`AssistantMemory` gives the newest exchanges that fit, in their order, each question cut at 1,000 characters and each answer at 2,500 (the last one, which the next question is usually
about, at half the room; it always goes, cut to the room there is):

| Request | Earlier exchanges |
| --- | --- |
| The first (§36.2) | the last 3 answered, in a line each |
| The answer without tools (§37), with less than 32,768 tokens | M7.1's measured room for 4,096 and 8,192 tokens; with more, half of the extra tokens |
| The one that looks at my projects (§41) | a quarter of the room of its loop (17,664 characters with 32,768 tokens), 2,400 characters at least |
| The one with images (§48) | the same, or less when ten images and their zooms leave less |
| A search on the internet (§40) | 49.3 |

- **Another project's** exchange starts with `[Asked with another project open, «X»]` or `[Asked with no project open]`, always in my message's place: a mark in an answer would be imitated.
  The question then ends with which project is open now. When the start of the conversation did not fit, the first message says so and lists what I wrote in the messages left out, oldest first,
  200 characters of each and 1,500 in all (a fifth of the room when that is less), with the project it was about and without the answers.
- **Clipper's check of each sentence** (§37) knows the figures of the exchanges that went with the question, not of the ones left out. Another project's pass only when the sentence, or my
  question, names that project, and never when a character of the open one has the same name.
- **Actions:** the first request's commands are for the open project. When one of its three exchanges was asked with another one open, «Revisión automática» becomes «Preguntar cada vez» for that
  message. «Exclúyelos» (§39) is about the files listed in the message just before, in the same project.

### 49.3 A search

`AssistantMemory.ForSearch` puts before my message, within 12,000 characters or a fifth of the loop's room (a tenth on the smallest cards, where a page hardly fits), `They wrote:
«…»` for each earlier message (600 characters) and `Your search then …` for each search (1,500). The assistant's other answers, the projects' names, the marks of 49.2 and the
words of a pasted text (only that there was one, and its lines) are never in it. A few pasted lines that the box takes as typed are my message.

- **It asks which game.** Besides a template, an answer or nothing, the model may end with `{"ask": "…"}`, which its instructions give it only for when neither my message nor what came before says which game or
  character it is, before any look-up. The question is shown as an answer and the search waits (`Waiting = "reply"`), with no list of requests on the screen.
  A look-up of something that names no game («test», «the game») sends nothing and is told so (`WebTools.IsNoGame`), since the model tried one before asking.
- **My next message** is first asked about by a small request of its own (`AssistantForm.GoesOn`, a grammar of `yes` or `no`): whether it goes on with that search. If it does, it joins the search's own conversation, which goes on in
  my message's answer with the same permission, level and requests. If not, it is answered as any other and the search ends. A message stopped or failed leaves it waiting, and so does one
  about something else that I wrote before its question was shown; the internet switched off, or «+», ends it. One that ran in «Revisión automática» ends that mode when it asks.
- **Right after a search,** a message that the first request cannot place (a reason, or the topic `other`) and that has no words of a search (§40.2) gets the same small request; «¿y las del
  herrero?» then searches, with a question of its own when the permission asks.
- The answer's pages may also be ones an earlier search of the conversation read.

## 50. Removing and excluding files with the assistant (D298)

### 50.1 The order

Two more forms of the table (§36.2): `remove files <which> "<words>"` and `exclude|include files <which> "<words>"`, where `<which>` is `named`, `starting with`, `ending with`, `containing`, or one of
the last three after `not`. The model writes a rule and its words, never the files. `AssistantFileRules` finds them among every source's, in Fuentes' order:

- **A name:** the same one, with or without its extension; else the same but for its signs; else the only file whose name has those words or starts with them («Ep 1» is not «Ep 10»). When two files could be
  meant, none is taken and Clipper says so. The same name in two folders is both.
- **A rule** does not count capitals, accents or signs, but words that start or end with a sign (`[TMP]`, `C++`, `(1)`) take only the names that have it just so: without it they would say something else.
  The extension is left out, or «ending with 4» would take every .mp4, unless the rule names it (`.mp4`, `mkv`, `720p.mkv`).
- **A rule turned round** only takes files away: «all but the ones with 3 and the ones with 5» leaves both out, and beside another rule it narrows it. When its words are in no file's name the order takes
  none: with a word written wrong, it would take every file.
- Several lines of the same order make one card, and the rules that are not turned round add up. A folder's own name is its whole source's card, and a file named as a source (`remove source`) is the file's. A rule that finds nothing
  among others that do is said on the card.

### 50.2 The card of removing

A deletion card (§36.4), never a step of a plan and never by itself, with the files and their marks as the repeated ones have them (§39). It says which rule it follows, the files, phrases, clips and
published clips that go in all, the composed phrases with pieces of a folder's files (a source of its own leaves them, D235), how many files have no other copy that stays, and how many could not be compared.
Under each file, its clips and one of these, from M7.4's pairs (§39):

| Told | When |
| --- | --- |
| «X» stays, which says the same, with how much | another file is the same as it, or has its very same audio (D80) and its original is still there |
| «X» stays, which holds it | it is inside a longer one; a file that only holds others has no copy in them |
| «X» stays, the same but excluded | every copy that stays is excluded |
| «X», its other copy, goes too | its only copies are on the card |
| No other copy | it was compared with every file that stays, and there is none |
| Not known if there is another copy | it was not compared (nothing transcribed yet, or hardly any speech), or a file that stays is not transcribed yet |

A file is named with its folder when another one of the project has the same name, or when the card's files come from several folders. The totals are of all the files on the card, also of the ones unmarked
later. The project's files are read when the card is made, not when the question came. Pressed, it is looked at again: a file on it, or a copy it says stays, that was excluded, included or removed
meanwhile, or a file whose clips are no longer as many, and it does nothing. It then calls
`RemoveItems` for each folder, with what D299 keeps so they do not come back, and `RemoveSource` for a file or a link added on its own. If one source fails after another went, the card says which files went
and why the rest did not.

### 50.3 Excluding and including

The card of the repeated files (§39) with other files. It can be undone, and even so it waits to be pressed in «Revisión automática» (`FilesExclude` is not in `AssistantVerbs.Undoable`; the repeated files' own order,
`ExcludeRepeats`, is): the rule is the model's, and it can take other files than the ones I meant. Files that are already so are left out of it, and when all are, Clipper says so.
The menu's line for the mode (`Assistant.Mode.auto.Text`) names the exception. No request to the model carries it; its words join those by which a message's language is told (`AssistantTongue`, §45).

### 50.4 What an answer says

- The words on what Clipper can do when asked (`AssistantChat.Acts`), which M7.1's answer had, are also in the instructions of the one that looks at my projects and of the one with images, or the ones that say it only
  answers, by the model and the permission. An answer without a card then says that it can be asked for, not that it cannot be done.
- **No ids.** The looks' instructions say so, and `AssistantTables.WithoutIds` takes out of the answer every id that a look returned, whole or cut, with its brackets and the word «id» before it; one that is part of a file's name stays.
- The first request holds two more forms, a line about `<which>` and two examples, a rule and two files by their names, so its data on the smallest context is 3,450 characters. The words are the ones that
  were measured: they say that a rule also takes what I call «sources», or it answers that they are removed by hand; the example of the names is there because without it a file said by its name was written
  as a rule («containing "Uno"»), which would take others too; and a whole source is «a whole folder or source», or a folder was taken as a rule about its files.

- **What is false.** With a removed file among what was done in the conversation, the answer's request also says that its phrases and clips went with it, published ones too (`ActedNow`): asked where they
  were, the model had said that they stay in the Library. The first request is not told, so it stays as it was measured. And while Clipper can act, `AssistantDenials` takes out of an answer a sentence that denies something
  it does when it is asked («I can't delete files», «…se hace a mano» about renaming a project), in the look, with images and in the free answer. It reads Spanish and English, and only what it does with files and sources (not
  renaming one), or with projects, characters and templates; what is said of the original videos, of the disk, with a reason («because it does not exist»), or of doing it without asking, is true and stays. Over the 443 answers saved from the measurements it takes out the two false ones and no other. If
  nothing is left, Clipper says that it can do it if I ask for it.

### 50.5 From what was understood to the files

The first request writes a line of what is asked before what it does (`ASKED: remove sources ending in [OLD]`). When an order about files failed in the measurement, that line was right and what followed was
not: it was taken for a question, for something done by hand or not of Clipper, or the files were written one by one. `OnFilesAsync` works from that line, before anything is shown, with a project open and no text pasted:

- **Reading it.** `AssistantFileWords.Read` gives the order and its rule when the line says one without a doubt: a single rule, its words in my message (with the message's signs: OLD is `[OLD]`), and the same thing done, and the same
  start or end, as the message says in Spanish or English. A kind of words («a number») is no word of a name. Else it gives nothing.
- **Asking again.** When it gives nothing, the model gets a second request with the files' names by folder, my message, the one before it and the line, whose grammar only has the forms of files and `none`
  (`AssistantFileWords.Form`, about a second more). `none`, no answer, one cut short, or words that nobody said and no file has, leave the first answer as it was.
- **Taken for a question** (how-to, by hand, not Clipper): the order gets its card by one of those two ways, unless my message asks (`AsksAbout`: «¿cómo borro…?», «which files…»). Those words are known in Spanish and
  English; in another language, or when the line does not say that it is about files («remove music»), only the second request tells an order. A message with images is answered with them.
- **An order whose rule or name is another one** than the line's, such as `remove source "Temporada 1"` for a season 3 that is not there, takes the line's. One that is the same rule, or a file that the line may mean in other
  words («S01E02» for «episode 2»), stays as the model wrote it (`Corrects`).
- **«Exclúyelos».** A question about files keeps its rule (`AssistantAsked.Files`), and so does an order. When the line of the next message only points at them («remove them», «those [OLD] files»), or the model wrote the same words with
  another rule, the order is about those, and Clipper runs the rule again on today's files; one of them («the second one»), or another file, stays as the model wrote it. If the rule finds none, the refusal says so.
- **«Keep only these and delete the rest».** What stays is read from the line (`Stays`: a rule, a folder, a file or some words, or the files found before), and no card is shown that takes one of those files, a source that holds one, or
  a file out of the one folder the order is about. The order also has to be sure of the others: just all the rest, some files that it says («Faro 01 and 02 but not 03»), or a rule turned round with words of the message (`LeavesThem`). If not,
  it is read or asked again, and if it still is not so, there is no card: Clipper says that it does not know which ones to keep. «Delete the others» after a question is that question's rule turned round.
- **A question about files by their names** is given Clipper's own look at them (`Told`): how many are so, and which. A look of the model's found none that ends with `[OLD]`, since a name has its extension after it.

Tests: `AssistantFilesTests` (the rules, the forms, the card with a copy, without one and not known, the marks, the composed phrases, the folder looked at again, excluding on its card, the refusals and a copy excluded meanwhile, and the
ids), `AssistantFileWordsTests` (the line read, the second request, a question told from an order, «exclúyelos», what stays, the two notes, the denials, and that nothing goes by itself), the web client's `assistant-files.spec.ts`, and the Desktop drawn off screen with `tools/ui-render --files-card`. The cases for the real model are with D297's ([method](../../../research/d297-memory/README.md)).

## 51. Clipper itself, the series, what is done by hand, and no card that is not there (D300–D304)

What M9 adds is only for the model that looks for itself (§44): Qwen4 35B A3B with a context of 32,768 tokens. The first request's text did not change by a byte, which a test holds by its hash in the 30
languages, so M8's measurement stays. With less memory the model keeps what it had, and two things of these that pass through the first request: deleting clips, and a new category with its text.

### 51.1 Clipper itself (D301)

- **The sheet** (`clipper`, `ClipperEngine.AssistantClipper.cs`) is written by the program when it is asked for: version, repository, license, every component of `third-party.json` with its version, license, what it
  does (`does`, new, required by a test) and whether it is installed, the language models with the name shown on the screen, the one in use, and the graphics card as Clipper detected it. There is no second list.
  It also says what each part is written in and in which folder it is: without that, the answers had llama.cpp, and once the whole of Clipper, running in Python.
- **The installed version's code and documents** (`search_code`, `read_code`; `SourceBook`). `source/clipper-source.zip` is beside the Host in both installations. It holds `src`, `tests`, `docs/source`,
  `docs/crossvoice-clipper`, `docs/wiki`, README, LICENSE and NOTICE: text that a person reads, with no images, `.resx` nor data. `SourceBook.Of` picks them from the list of files Git tracks, and `Problems` stops the build when one that may not
  be there gets in: a document that is not in its list (`Documents`), a hidden file or folder, anything Git does not track. The reader refuses the same ones, even if somebody puts one in the file.
  The search ranks pieces of files by their words and names, in memory, without a network, and a name of the code is found first where it is declared (`Declares`): asked what a state's number means, the assistant had
  made 20 searches among the files that use it.
- **Its files are linked** (259 A). The package knows the commit that has each file as it was packed: the last one shared with GitHub if it has not changed since, this version's own if it has. The answer's box lists the
  files it names or was read from, each opening on GitHub at its lines. A file with no commit is named without a link.
- `Build-Release.ps1` packs it (`CrossVoiceClipper.Tests --pack-source`) before it publishes, and does not make a release without it.

### 51.2 One limit for the looks (D300)

`LlmWebRequests` (30, 50, 100, 200 or none) now holds for the looks into my projects too, each place with its own count. At the limit the model is told `NotNow`, its question waits with `More`, and `MoreLooks` goes on with as many
again or asks for the answer with what it saw, without tools. Without a limit nothing asks. The guard against circling (`CirclingAfter`, nearly the same look three times) works with or without a limit. A
question left waiting can still go on after others.

### 51.3 The series on the internet, and Clipper on GitHub (D304)

- `internet{about}` ends the looks and starts M6.2's loop (§41) with other instructions: `series` for the series, games, characters, actors, episodes and dubbings; `clipper` for the releases and issues of Clipper's
  own repository. The permission, the list of requests, the limit and what is never read (D283) are the same.
- **What the search is told** is what §49.3 says: my messages of the conversation and what the earlier searches found. Nothing of a project, neither its characters' names (260 B): when the question needs them, the assistant
  answers with the names I would have to write and an example question. `internet{names}` says which names the search needs: with none of them written by me the search does not start, and when some of my
  characters' are missing the answer says which ones it did not look for. If the search asks me which series it is and the project's name says it, the answer adds that the project's name is not told to it.
- **Facts.** The answer is a list of facts, each with its page and words copied from it (`WebFacts.Form`). Clipper looks for those words in the page's text, without its links and marks; a fact whose words are
  not there is left out, and the answer says how many were. What was asked and no page said is listed as not found. One fact, one page beside it (259 A).
- **GitHub** is read with its public API and no key: `releases`, `issues` and `issue`. The address is fixed, so no word of mine goes out. Pull requests are not told as issues.
- **What the files hold is answered from them** (D304): where something is said, what an episode of theirs is about, which one repeats another. The first version went to the internet for some of those, so the rule about the
  series and the tool's own description say what is on this PC (`query`, `read`, `compare`) and what no file can say. It was not enough: in set E it still wanted the internet for which animatic is most like its episode, and
  asking it to think again changed nothing. So the first time a question with a project open wants the search, a request of its own (`WebFacts.WhereForm`, one word held by a grammar) reads it with the message before
  and says whether only the files can answer it: at what minute, how many times, which file repeats or resembles another. Then there is no search in that question, and it answers from the files. What a wiki could
  also tell goes out, with its permission as always.
- When the facts name two or more of the open project's characters, a second request on this PC (`TieForm`) copies the actor each of them has by those facts, and Clipper sees which names are the same (`Tied`): a name that no
  fact says, or that is the character's own, counts for nothing. Then it writes itself what it means: more doubtful phrases between them, one sentence for each actor, marked with a bar. Asked which characters share an
  actor, the model had tied Lore and Picard by a game called «Lands of Lore».
- Another request looks at each fact against the words around its quote (`CheckForm`), and leaves out the ones they do not say. When none is left, the search is told once (`NotSaid`) and can copy other words of the
  page, or say that it is not there: the page of an episode may say who appears first in it far from its first line.

### 51.4 New actions (D302)

| Order | What Clipper does |
| --- | --- |
| `copy_project` | `DuplicateProject`, with or without clips; rows with what is copied, what is not and its size |
| `define_category` | Writes the definition, examples and exclusions, which show in boxes on the card and are saved as I leave them. A new category without a suggestion of Clipper's gets one too. One that already has a text is first told to the model, once, and written when it orders it again: asked for the ones without a definition, it also wrote over one that had it |
| `export_profile` | Creates, changes or deletes one of my profiles; the built-in ones are read-only |
| `library_folder` | Checks the folder as Ajustes does (space, write permission, projects of the same name) and always waits; «Solo cambiar de carpeta» is its second button |
| `compose_phrase` | Asks the Compositor at once, since it changes nothing; its lines wait on a card with marks, score and ▶ |
| `clips` | Rejects, approves, recovers, changes or deletes the clips a query finds |

One category asked for in a line goes to the project's template; before, the first request made a template of its own with it. The Compositor's request does not hold the conversation: another question can be asked meanwhile. A
step that fails after its card was pressed is written in the diagnostics with its reason.

**Deleting clips.** `CheckDeleteClips` and `DeleteClips` take rejected clips only (252 C); another state is `clip.changed` and nothing is deleted. The masters are first moved to a folder of their own in the project, then the
rows and their edits go in one transaction, and the folder goes to the Recycle Bin. What fails after that transaction does not undo it: it is written in the diagnostics, and the next opening puts back the audio of the
clips that are still there. A file that cannot be put back is never deleted. `deleted_clips` (migration 13) keeps the file and the moment, so extracting again does not bring the clip back; an earlier Clipper no longer opens
the project. A new clip is taken for the deleted one when that one covers more than half of the new one, so a short clip deleted does not block a longer phrase around it. «Volver a extraer toda la Biblioteca» with
«Borrar todo» forgets them, and its question says so. The assistant takes the same two steps: what is not
rejected yet it rejects first, on its usual card, and deletes on a red one of its own. On that one, the clips, the size and how many are exported follow the marks.

### 51.5 An order is a tool, and its files come from a query (D303)

My try had one project with 935 files and asked for the ones under 6 minutes to be deleted. The first request only knows files by their names; the looking model counted 182 and had no way to order anything, so it told of a card that did not
exist.

- **The looking model orders with tools** (`files`, `clips`, those of §51.4, and `order` for anything the first request knows). `files` and `clips` carry a `SELECT` whose first column is the id: Clipper runs it, so whatever a query can
  tell apart can be ordered (length, folder, language, state, date, no clips).
- **Checked there and then** (`OrderAsync`): a query that fails or finds nothing, or a name that is not there, goes back to the model as an error while it can still put it right. If the order stands, it is told what the card will say. The same
  order again replaces the one before, and so does a contrary one on the same files or clips. A wrong order that was putting right an earlier one takes that one with it, and `order` with the text `withdraw` takes back all of them.
- **Two files with one name.** When a query names files by their whole name and another folder has the same name, the order goes back once with which ones they are; ordered again, it stands. The ids of sources are not
  files, and go back too.
- **Removing or excluding.** The model wrote «take the ones in English out of the project» as an exclusion in Spanish, French and Portuguese. So when it orders one, a request of its own (`AssistantFileWords.ActionForm`, one word held
  by a grammar) reads my message, with the one before it, and says whether I asked to remove them; then the order is a removal, on its red card. A message that asks for both, or that only agrees («yes, do it»),
  stays as the model ordered it. When the model orders a removal of its own in the same message, it tells the two apart by itself, and what it had ordered to exclude is excluded again (`Turned`).
- **The card comes from the order, never from the text.** When the model ends with orders, its words are not shown: the cards are. Removing and excluding always wait to be pressed.
- **When the first request is not the last word.** An order about files goes to the looks instead of to a card about names (`NeedsLook`) when it speaks of a length or a language, when the first request's rule has words I
  did not say, or when it would take files out of the folder I named. In the first measurement, «everything from the Interviews folder that is in English» became «the ones that do not say Nora».
- **«Esos, los quiero borrar».** The last three queries of the answer before go with the next message when the project is the same (`LookedBefore`), so the order takes the same files.
- The card says the voice samples that go with each file, and its totals follow the marks. Fuentes' own dialog says them too.

### 51.6 No answer speaks of a card that is not there (D303)

Telling the model not to was not enough, and a list of words would be needed for each language. Every written answer without a card (looks, conversation, images, internet) goes through a short request of its own, `AssistantForm.Claims`:
it numbers the sentences and gives the ones that speak of a card, a button to press or something done or being done. The cards that are really there from earlier messages go with it.

- The first time, a model with tools hears that nothing is there, and can order it.
- The second time, or without tools, those sentences are taken out. If nothing is left, Clipper says that it has prepared nothing (`Assistant.Say.NothingReady`).
- What is left after taking a sentence out, there or in the model's own check (§41.3), is read once more: «nothing happens until you press the card's button» had stayed alone when the sentence before it went.
- If that request fails, the answer is shown as it is.

Tests: `AssistantItselfTests`, `SourcePackage`, the web client's `assistant-itself.spec.ts` and `tools/ui-render --m9`. The measurement with the real model is in [its folder](../../../research/m9-clipper/README.md).

## 52. Classifications at the same time (D311)

Classifying is nearly all the time of an extraction: the model wrote one short answer after another while the card had power left. Now it writes several at once.

- **How many** (`LlmContext.Together`): one for each 8,192 tokens of the context the model was loaded with (D232), 4 at most. So 4 at 32,768 tokens, 2 at 16,384, and one, as before, with less or with part of the model in system
  memory (M1).
- **The server:** `-np N --kv-unified`. The slots share one context, so it takes no more of the card than one slot, and a request that goes alone still has all of it. With one, the arguments are the ones from before.
- **The turn** (`LlmTurn`, §36.1): only the classifier's requests go together, its translations too. The assistant's and the Compositor's go alone; a person's waits for the ones already being answered, a few seconds, and goes before the next ones. Nobody passes
  the first of the line.
- **Until a model is loaded the turn is of one,** so the first request loads it alone.
- **A request too long for its share** (`LlmContext.FitsTogether`: its tokens and the 2,000 of an answer, against 8,192) goes alone: a template of very many categories works as before. The tokens are counted from above (`MostTokens`), because
  the lines go as JSON, which writes a letter outside English as `\uXXXX`, five or six tokens: long lines in Russian or Greek go alone, and the ones in English together.
- **What is told stays in order** (`LlmClipClassifier.InOrderAsync`): the responses of «Modelo local», the progress and the answers come in the order of the lines whichever ends first, one at a time. The first failure, or a pause, stops
  the rest at once.
- **A pause loses the call being answered,** some 20 seconds at most where it was 10: the calls whose answers are kept are as many times longer as requests go together (`ClassifyChunkNow`).
- **Nothing is extracted or classified again because of it:** the lines, the instructions, the model and the format of what is kept are the same, so an extraction paused in 1.2.0 goes on where it was, and 1.2.0 can open the project afterwards.
- **The answers are not the same to the letter.** The card adds in another order when it works out several at once, so a line in doubt can fall on the other side; the measurement is in the EXPERIMENT_LOG (2026-12-25).
- `models.llm_loaded` in the diagnostics says how many (`together`).
- **Checks:** `LlmClassifierTests` (four at the same time give what one at a time gives, in its order, also with answers asked again; a failure and a pause; long requests alone, in English and in Russian), `ExtractionTests` (the longer calls and a pause), `AssistantTests` (the turn), `ModelTests` (the arguments and how many). Live:
  `--live-classify-models` with `together=N`, and `--live-extract-copy`, which extracts what a copied project has left, or goes on with its paused extraction.

## 53. A second pass over what was left without words (D312)

The transcription's voice detector (Silero, threshold 0.5) leaves out quiet lines, lines under music and lines far from the microphone, and Whisper never gets
that audio. `SecondPass` (Domain) holds the rules, without any model; the numbers come from the measurement in EXPERIMENT_LOG, 2026-12-27.

- **Windows.** A stretch without words of 1 s or more is looked at again. The audio goes in windows of 25 s at most, cut in the middle of those stretches (5 s at
  least when there is another place to cut), so a window has the speech around most of what it looks for: more is recovered, and less is made up, than with each stretch by
  itself. A line that a cut crosses is recovered nearly as often as the others (34 % against 37 %). A window with less than 0.5 s missing is not sent.
- **`transcribe` with `windows`.** The same operation and settings, with those stretches in place of the voice detector. The model stays loaded from the first pass.
  Where the first pass heard nothing and the file's language is not known, this one finds it by itself.
- **What is kept.** Only words that do not overlap one of the first pass, split into phrases by the ordinary rules, with a mean word probability of 0.6 or more and
  a window whose average log-probability is over −0.7. A phrase of one or two words cut from a sentence the first pass already has is left out. And AST's «speech»
  has to reach 0.4 in a window that touches the phrase, which is what tells a line from the words made up over music, noise or silence.
- **Where it runs.** In every preparation, after the transcription; the special sounds, already detected for the extraction, filter what it found before the
  phrases are stored. «Transcribiendo» counts both passes, half each.
- **Files prepared before.** `VoiceRules.PipelineVersion` does not change, so no update prepares or extracts anything again by itself. The project setting `second_pass`
  keeps which preparations have the pass (`Done`: file and time of its preparation, so one made again by an earlier Clipper does not count) and which files wait
  for it (`Asked`). «Volver a extraer», for a file, a character or the whole Library, asks it for the files that lack it. The preparation's worker takes them, the
  extraction waits for them, and they show as queued or preparing meanwhile. An extraction that was under way when it was asked, or one an earlier Clipper made
  meanwhile, does not count as done. A character's «Volver a extraer» gives it to every extracted file, but clips only to that character.
- **Pausar, Cancelar and Extraer.** A pause stops it as any preparation. «Cancelar» stops it too, and the files stay prepared as they were; «Extraer» goes on with
  them. «Volver a extraer» for the Library or a character starts a paused project's work again, as «Extraer» does.
- **Only what is new.** For such a file (`PrepareJob.SecondPassOnly`) the stored phrases stand as the first pass: their ids, texts, fingerprints, styles, words and
  special sounds are stored again as they were, and only the new phrases get a fingerprint. Voice groups and the order of the samples are worked out over all of them.
- **Failures.** As any preparation, it is tried twice. After the second, a file prepared before stays as it was and its extraction goes on, and a new file is
  prepared with what the first pass heard and can get it later.
- **Format.** The project's database stays at version 14, and 1.2.0 opens the project afterwards and ignores the setting. A duplicated project takes it with the sources.
- **Tests:** `SecondPassTests`; `--live-second-pass` checks a file of a copied project with the real models.

## 54. The noise of a clip, measured in its own sound (D313)

The sound model (AST) names music and effects. Hiss, a noisy room or a steady hum it often does not, so such a clip was not cleaned; and since a quiet clip is
levelled up to 24 dB (§33), its noise was heard as loud as the voice of others. The second pass (§53) made it show more, since what it recovers is quiet.

- **The measure.** `noise`, an operation of the inference process without any model: for each span of an audio file, the level of its loud frames of 20 ms (the 90th
  percentile) over the level of its quiet ones (the 10th), in dB. A clip carries 0.1 s before its first word and 0.25 s after its last, and its pauses, so the
  quiet frames are what is behind the voice. A span with fewer than five frames gives nothing.
- **The rule.** `ExtractionRules.VoiceOverNoise`, 20 dB: a speech clip under it has background, as one with music or effects, and goes the same way: cleaned, its voice
  checked again, and in doubt with `background` if it is no longer recognized. A voice that never pauses can come out under it too, and is cleaned without needing it.
- **What is measured.** With noise reduction on, the speech clips that were not going to be cleaned, all of a file in one request (0.2 to 0.4 s an episode). Special sounds
  are not. With noise reduction off nothing is measured and clips publish as before: Clipper does not hold a clip back for a noise it was not asked to clean.
- **Nothing is extracted again by itself.** `ExtractionRules.PipelineVersion` does not change: the clips already made change with «Volver a extraer».
- **Tests:** `ExtractionTests` (which clips are measured and cleaned, a voice lost, noise reduction off); `--live-second-pass` runs it with the real models.

## 55. When to stop confirming (D314, D315)

Voces showed what is recognized and how settled it is, and left the conclusion to me. The Engine now draws it, so both clients say the same.

- **The rule** (`VoiceRules.EnoughReferences`, 10; `EnoughSettled`, 0.90; `EnoughAnyway`, 40). `VoiceDto.Enough` is one of: `Missing`, not recognized yet; `More`, fewer than 10 references; `Almost`, 10 or more while the last answers still change more
  than that; `Settled`, `Many` and `NothingLeft`, the three ways of having enough. The doubtful phrases do not count. It is worked out once for each set of answers, from the recognition already in memory.
- **It stays** (D315). `Learning` compares only the last five answers, so it goes down whenever they teach something. A character that reached `Settled`, or `NothingLeft` with 10 references or more, is kept in the project's setting `voices_enough` (a list of ids, which goes with the voices to a copy) and is
  no longer asked about `Learning`; it leaves the list with fewer than 10 references. The Engine writes it while it reads the page; if it cannot be written, the page is shown all the same. An earlier Clipper ignores the setting.
- **The bar** (`VoiceDto.Progress`, and `ExtractionVoiceDto.Progress` for Extracción's list): references over 10 while `More`, from 0.91 to 0.99 by reference while `Almost`, 1 with enough, null while not recognized. No answer takes it down; taking one back does. With fewer than 10 references and nothing left to answer it is 1 too, and goes back if a new file brings something to answer.
- **Nothing left to answer** (`HasSuggestions`) is whether the page would bring any suggestion, without ordering them: in nearly every project the first phrase looked at says so.
- **All the characters** (`ProjectVoicesDto.Enough`): the rule's numbers for the texts, how many are ready, the next one (the fewest references among those not ready; one without any and not looked for by its name goes last), and, once none needs more, what all
  of them recognize together. A character with only an answered source (`AnsweredOnly`) is ready.
- **The box at the foot** has one title and one text for each state, with the figures under them, headed by whose they are (the character's, or everyone's once all are ready, D315); the numbers in the texts come from the Engine. Its button goes on to the next character, or to Extracción when none needs more. With a single character
  ready it says that 8 phrases of another one (`Apart`) teach Clipper to tell them apart (D234).
- **The list on the left** draws ten steps, one for each reference up to 10, blue while more are needed and green with enough. Its foot, with how many are ready and «Ir a Extracción», stays in sight outside what scrolls, and goes away when the list is above
  the page instead of beside it (§43).
- **Intro** confirms the sample or suggestion from anywhere in Voces, but on these buttons it is the button's.
- **Tests:** `VoiceTests` (each state, the next one, a whole source, the corrected share, and that no answer withdraws the notice nor takes the bar down), `voices-enough.spec.ts`, and `UiRender --voices-enough` for the drawings of each state in any language.

## 56. One tone for a character's clips (D316)

Each scene colours a voice its own way. As with the loudness (§33), it is mended where a clip is heard or written, never in its master.

- **The rule** (`Domain/ClipTone`). A clip's tone is its mean power in 21 third-octave bands, 100 Hz to 10 kHz, over the frames of 2,048 samples within 20 dB of its loudest ones, in dB around its own mean from 200 Hz to 5 kHz. The character's usual tone is the median, band
  by band, of its clips with 60 such frames or more, at least five of them. The correction goes from one to the other: smoothed over the neighbouring bands, multiplied by `n / (n + 50)` for a clip with `n` frames, and held to ±12 dB. Below 100 Hz and above 10 kHz a raise fades out. It is applied as a symmetric
  filter of 2,048 samples, which moves nothing in time, and the clip keeps its loudness. The figures are measured (EXPERIMENT_LOG, 2026-12-28).
- **The setting.** The application's `even_tone` (`ProcessingSettingsDto.EvenTone`, off by default), for every project.
- **The usual tone is kept** in the project's setting `tone:<character>`, with how many clips the character had. It is measured the first time it is needed, from up to 200 clips of 0.9 s or more that are not rejected, taken by their id, which mixes the files; it is measured again when they have doubled, until 200. So a new
  clip does not change how the others sound. An earlier Clipper ignores the setting, and a copied project takes it with its clips. A character without enough clips keeps its own sound, as special sounds and clips without a character do.
- **While it is measured.** Up to 200 masters are read outside the Engine's lock. A project renamed, deleted or moved waits for it as it does for FFmpeg (`WaitForDecodes`), and a clip can be deleted, edited or extracted again under it. Counting a character's clips reads the whole table, so playing does it at most once a minute and an export always.
  A tone that cannot be stored, with the disk full, is used until Clipper closes.
- **Heard.** `ReadClipAudio` works out the whole clip (about 5 ms for 2 s) and keeps the last 64 MB of them. A composed line is evened out by pieces: where each begins follows from the pieces' lengths and the 10 ms they are faded over (`Composition.Join`); if they do not add up to the line, it is taken as one clip. The levelling's
  gain is worked out after it, and without levelling the peak is still held at −1 dBFS. The Compositor's preview is evened out the same way. Context audio, and a clip being changed in the editor, come from the source and keep its tone; `ReadClipLevel` does not change.
- **Exported.** The bytes the Library plays are written to a temporary WAV in the Engine's work folder, which the encoder reads in place of the master and deletes, 24 at a time (`EncodeJob.Evened`). The file's encoding key takes the rule's revision and a digest of the character's tone (`…:tn1-1a2b3c4d`), so
  switching the setting writes the files again under the same names (D118). A WAV 48 kHz stays a copy of the master only when neither its tone nor its level is evened out.
- **The assistant** says whether it is on, and does not switch it.
- **Tests:** `ToneTests` (the measurement, the correction, the joins of a composed line, clips heard and exported, the usual tone that stays, a rename and a deleted clip while it is measured, a tone that cannot be stored), `settings.spec.ts` for the switch.

## 57. The room's echo (D318)

What §56 leaves: a voice recorded in a hall keeps the hall. A setting takes it out when a clip is cut.

- **The model.** `dereverb_room` by anvuew, a mono BS-RoFormer at 44.1 kHz, 118 MB, GPL-3.0. Clipper downloads it from its author's page and does not ship it. The network's code is vendored under `inference/bs_roformer` (MIT), reduced to what these weights run; on 5, 11 and 31 s it gives what the full one gives,
  with a difference 61 to 65 dB below the voice.
- **An optional package** (`CatalogPackage.Optional`, `audio.echo`). It is not among the audio packages Clipper needs: without it the engine is ready, and it is downloaded only with the setting on, after everything else: the waiting files start before it, and a model chosen meanwhile goes first. Turned off, its download stops and its failure is forgotten.
- **The setting.** The application's `remove_echo` (`ProcessingSettingsDto.RemoveEcho`, off by default), for every project. Turning it on starts the download. On without its model, clips are cut with their echo, and Ajustes says so.
- **When a clip is cut.** It decides at that moment, and nothing is stored with the clip: a clip extracted, an edge moved in the editor and a composed line made while it is on come out without echo; what was cut before does not change, and extracting a source again keeps its published clips as they were. The masters are still never rewritten (D20).
- **How** (operation `echo`). It takes the sound with 4 s of the scene on each side, since an echo is told from what is before it, and runs before the noise reduction, which would take the echo's tail for noise. The two models stay in the card's memory together: 113 MiB of weights, 297 MiB at most while it
  works. 47 s of sound take 1.1 s on the RTX 5090.
- **Heard before cutting.** The editor plays an edge being moved without echo when the clip will be cut so (`ClipLibraryDto.RemovesEcho`, `echo` in the audio request).
- **Tests:** `EchoTests` (the package that is not needed, the download when it is turned on, a clip cut with and without, the setting on without its model), `settings.spec.ts` for the switch; `--live-echo` extracts one file of a copied project again with it off and on.

## 58. One cut for every clip, found in its sound (D322)

Whisper's word times are often one or two tenths off, so a clip cut at a fixed distance from them starts late or carries the end of what was said before. `src/inference/clip_cuts.py` (numpy) finds both edges in the sound. The clips of one phrase and the outer edges
of the lines joined inside a scene (§31) use it alike; the joins inside a line do not change.

- **What is looked at.** The words with one second on each side, at 48 kHz, in steps of 5 ms without what is under 70 Hz. With noise reduction on it is the cleaned sound, also for a clip that is not cleaned: the voice is easier to tell there. The master still comes from the clip's own sound. A voice is what stands 8 dB over the scene's quiet, between 30 and
  18 dB under the phrase's loudest.
- **The start** goes back from the first word to where the voice begins, and leaves up to 50 ms before it. When something sounds right up to the word, it is the quietest point between the two.
- **The end** leaves 350 ms after the last word. It stops at the quietest point before the next word, or in the pause before another voice, and goes on up to 650 ms when the word is still sounding.
- **The second listening.** An edge is doubtful when another sound runs into it, when the voice is still loud there, or when something sounds between the end and the next word: the last word may end later than Whisper says, and the quietest point be a consonant inside it. After all of a file's clips are cut, the doubtful ones are transcribed on their own, in one batch with Whisper (`listen`; one model on the card at a time). With an extra word at an edge, the edge steps back to a dip of 3 dB where that word is gone and
  the phrase still says all of its own, five dips at most. It only moves when the piece that goes is under 150 ms or says what the phrase beside it says: an «oh» of the same character before its phrase stays. When a word would be lost nothing changes.
  With one of its own words missing, the edge goes on to the first pause where that word is heard and nothing else is, up to 350 ms from the word and 60 ms into the one beside it. What is added has 40 ms of voice at least, and at the start it runs into the phrase: a sound with a pause of 120 ms after it is another sound. A composed line is already made, so its edges only step back.
  When the listening fails the clip keeps its cut and the diagnostics say why.
- **In the Engine.** `CutPhrasesAsync` cuts, listens and writes the masters before the clips are stored, and the clip's id is made with the edges found. `ClipCuts.Within` keeps a clip inside its file and the longest clip allowed, without cutting into its words. In a composed line the edges come back with `scene_join` (`doubtful`), and `HearLinesAsync` hears the
  doubtful ones before the line is checked.
- **Only cut again** (`onlyCut` in `POST /clips/reextract`). Every file extracted as it is now waits in the queue with a `Recut` entry in `reextract_scope`: the characters asked, or none for all of them. Its clips are cut from the audio copy with the words the project keeps. A clip keeps its id, text, category, translation, state and history; `start_ms`, `end_ms`,
  `sha256` and the master change. Rejected clips, sounds, composed lines and any clip that comes from a cut, a split or a join in the editor stay as they are, and so does one whose words are no longer the file's. The language model is not loaded. «Deshacer» of a decision made before still brings back the clip of then, so its old master is
  copied to the history first. Asked together with a character to extract again, the file is cut first and extracted after. A file not extracted yet takes the new cut when it is.
- **In the clients** a clip's id no longer says which sound it has: what is kept in memory of it, such as its waveform, goes by its id and its edges. The clip open in the editor takes the new edges when it has no unsaved change, and keeps the ones moved by hand.
- **`PipelineVersion` does not change:** what is extracted stays as extracted, and cutting again is asked for.

Tests: `ClipCutTests` (the Engine, with made-up edges) and `tests/inference/test_clip_cuts.py` (the rule, on made-up sounds; it runs where the engine's Python is installed). `--live-recut` cuts a copy of a project again with the real models and lists what the second listening took off.
