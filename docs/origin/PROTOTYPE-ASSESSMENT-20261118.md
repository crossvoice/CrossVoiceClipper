# Source prototype assessment · 2026-11-18

Foundation document of the new CrossVoice Clipper project. It assesses the prototype the
project starts from: functional design, technical structure and visual design. It also
records what to keep and what to change. It is neither a specification nor an
implementation request. Interface text from the prototype is quoted in Spanish, as it
appears in the application.

The original was written in Spanish and is preserved in the initial commit
(`docs/origen/VALORACION-20261118.md`). This English version follows decision D9.

## Origin and evidence

- **Prototype:** `%USERPROFILE%\CVSoundboard`, its own Git repository with private
  remote `a private repository`. It was named CVSoundboard until 2026-11-18
  and was then renamed to CrossVoice Clipper in code and documentation. HEAD is `d5f59d6`;
  the 1–7 November work and the rename are not committed yet.
- **Process audit:** `docs/crossvoice-clipper/desktop/records/AUDIT-20261118.md` in the
  prototype (read-only, one review per step of the journey, in Spanish).
- **Rename record:** `docs/crossvoice-clipper/desktop/records/RENAME-CROSSVOICE-CLIPPER-20261118.md`.
- **Screenshots:** the real application with the renamed executable, on the
  Collinfurze and Mandalorian projects, in [screenshots](screenshots/). Mandalorian's
  sources no longer exist, so its preparation and extraction steps show as blocked.
- **Prototype validation:** 1422 Python tests pass and the builds have no warnings.

## Summary

The engine is solid and very careful with data, but the product exposes too many
internal concepts. The interface is consistent but dense, and review, where the real
work happens, is poorly optimized. The new project should keep the core of human
decisions and data safety, simplify the functional model, and redo process execution
and storage.

## 1. Functional design

**What it is.** A local Windows application that turns audio or video (folder, file or
link) into a library of short phrases: WAV files shorter than 10 s, attributed to a
character and classified by category. Everything runs on the PC: Whisper, SpeechBrain,
AST, a local LLM and optional noise reduction.

Current journey: Project → Prepare audio → Confirm voices → Extract clips → Library.

### What works

- The value proposition is clear and fits CrossVoice Overlay: Clipper produces the
  clips that Overlay plays.
- Human control is well designed:
  - no automatic assignment ever becomes a reference;
  - valid edits save automatically, with «Reintentar» (Retry) on failure;
  - there are backups and Undo.
- The journey is guided, and each step shows its status.

### What weighs it down

- **The journey follows pipeline stages, not user goals.** «Preparar audio» and
  «Confirmar voces» are technical steps. For a single-voice source, answering «todo el
  audio es de Collin» was enough ([screenshot](screenshots/05-confirm-voices.png)).
- **There are too many concepts to learn:**
  - project, source, range, preparation, session and job;
  - season and episode, inherited from a pilot with a TV series, while real projects
    are mostly videos and single-character voice packs;
  - candidate, pending, discarded and filtered;
  - reference and provisional profile.
- **Review is the bottleneck.** Collinfurze has 1 generated clip and 183 pending
  ([screenshot](screenshots/01-project-summary.png)). Review is a full clip-by-clip
  editor, with no fast keyboard flow and no batch actions
  ([screenshot](screenshots/08-library-discarded.png)).
- **The natural last step is missing:** exporting the clips to a CrossVoice Overlay Profile.
- **Autosave also applies to category names.** In Mandalorian the «yes» category shows
  as «tyes», probably a typo that was saved immediately
  ([screenshot](screenshots/02-project-categories.png)).
- **Counts change from screen to screen.** Step 5 reads «183 pendientes» from Project
  and «19 pendientes de esta extracción» from Extract clips. It also reads «1 generados».

## 2. Technical structure

**How it is built.** A Python engine (about 23,900 lines) and a WPF .NET 10 application
(about 15,400 lines). The WPF app launches Python scripts for each action and talks to
them over JSON. Each job has its own SQLite database, the catalog is JSON per output,
and a separate runtime keeps the model loaded.

### What works

- Data discipline is exceptional for a prototype:
  - atomic writes;
  - revision checks on every change;
  - backups verified by SHA-256;
  - exclusive file-name reservation;
  - processes contained in Job Objects.
- Per-stage signatures avoid recomputation, and test coverage is broad.
- The boundary between WPF and Python is clear.

### What weighs it down

- **A Python process is spawned for each action, sometimes plus PowerShell.** Full
  hashes of large files are repeated under 30 to 120 s limits, which adds latency and
  generic errors.
- **State is scattered and never cleaned:** JSON, one SQLite database per job, catalogs,
  copies and 28,295 lock files. The registry stores a copy of the project for each event.
- **Absolute paths reach the identities.** The preparation fingerprint includes the
  path of each model file and is part of the job ID, so moving the folder forces
  everything to be prepared again. This is why the prototype folder could not be renamed.
- **The size is disproportionate:** about 40,000 lines of production code and 15,000
  lines of documentation written as a diary. Legacy code is still compiled, and much
  logic sits in code-behind.
- **It depends on this PC:** CUDA 12.8, the LM Studio runtime, and data and models
  inside the code folder.

### Serious findings from the audit

- A persistent save failure in the Library traps the user: it is impossible to leave
  the editor or close the application.
- «Retomar extracción anterior» (resume a previous extraction) always fails with the
  resident model.
- A disconnected local source blocks every other source.
- A week of work had not been committed.
- The path dependency described above.

## 3. Visual design

### What works

- A consistent dark theme with a single pink accent and a good heading hierarchy.
- The Summary cards are clean and the waveform editor is understood at first sight
  ([screenshot](screenshots/07-library-generated.png)).
- The layout adapts to narrow windows ([screenshot](screenshots/09-narrow-window.png)).

### What weighs it down

- **Three navigation levels in Project:** steps, project list and tabs. The list repeats
  «Original» under every project.
- **The sidebar needs a legend to be understood**, and the status of step 5 is cut off.
- **Technical text is visible:**
  - «audio.flac» as the title in Confirm voices;
  - «Audio: und» in Extract clips;
  - «Trabajo 0457b…: FileNotFoundError» in the Library;
  - the model console, in English and in a monospaced font ([screenshot](screenshots/06-extract-clips.png)).
- **There is a lot of small text (10 to 12 px) in faint grey**, with low contrast.
- **Space is poorly distributed:**
  - in Prepare audio the video takes half the screen and the main action falls out of
    view ([screenshot](screenshots/04-prepare-audio.png));
  - Confirm voices repeats the same message in two cards;
  - in review, «Guardar y siguiente» (save and next) is cut off.
- **The Library piles up 17 category buttons** next to TODOS and NINGUNO (all and none),
  and it is hard to tell which are active.
- **The Windows title bar is light** over a dark application.
- **Some labels are calques of English word order:** «Datos Biblioteca», «Monitor Modelo
  Local» and «Clasificación Modelo».
- **The model catalog is complete but very dense** for a decision taken rarely
  ([screenshot](screenshots/03-project-local-model.png)).

## What to keep in the new project

- 100 % local processing, without sending audio, transcripts or profiles off the PC.
- Explicit human confirmation: nothing automatic becomes a reference or a truth.
- Non-destructive edits with backup, Undo, autosave and Retry.
- Output format: PCM16 mono 48 kHz WAV, shorter than 10 s, with a catalog and provenance.
- Per-stage signatures, so nothing unchanged is recomputed.
- Proportionate automated tests and real validation before anything is called done.

## What to change

- **Functional model:** sources and voices as the main entities, with no seasons by
  default. Preparation and voice confirmation fold into adding a source.
- **Review as the main screen,** driven from the keyboard (listen, approve, reject,
  next) and with batch actions.
- **Export to a CrossVoice Overlay Profile** to close the journey.
- **Separate code, data and models.** Paths relative to the library folder and
  identities by content (audio fingerprint, model revision), never by path.
- **A long-lived engine** with a local API and progress events. The desktop app is a client.
- **One database per project** with versioned migrations, plus retention and cleanup
  from day one.
- **Typed errors from the engine,** which the interface turns into clear messages,
  without discarding diagnostics.
- **Visual:**
  - a project selector in the header;
  - states shown with an icon and text, with no legend;
  - 12 px minimum text with good contrast;
  - a dark title bar;
  - a collapsible diagnostics panel;
  - reviewed Spanish copy.
- **Documentation:** a short living specification, brief decisions and a separate changelog.

## Decisions taken afterwards

The open questions of this assessment were settled the same day in decisions D3–D10
(see [DECISIONS](../crossvoice-clipper/DECISIONS.md)):

- multi-voice scope with special categories;
- a stack close to CrossVoice Overlay;
- start from scratch;
- incremental candidates;
- both export paths;
- English documentation;
- a Spanish and English interface.

Later decisions changed some of this assessment's proposals. For example, D37 keeps the
prototype's clip-by-clip review screen instead of the keyboard-first, batch review
proposed here. The current intent is in the Product Design.
