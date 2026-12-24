# First-version roadmap

Settled on 2026-11-18 (D54). The Linux and web milestone (L0–L3) was added before S11 on 2026-12-08 (D140).

End-to-end plan from an empty repository to the finished first version. Every slice:

- leaves a cumulative, runnable local candidate (D7);
- preserves everything finished before it;
- is tried by hand and closed before the next slice starts.

Decisions are cited as D1, D2, ... (see [DECISIONS](DECISIONS.md)). Slices run in the
order below.

**Visual design gate (D52, D53):** every slice with interface work first draws PNG
mockups of its screens, keeps one per screen, then implements them.

- Mockups are HTML rendered to PNG, with two or three alternatives per screen.
- They live under `docs/design/<topic>-<date>/` with their HTML sources and a README.
- The README records the alternatives and the one kept.

## Order

| Slice | Name | Depends on |
| --- | --- | --- |
| SD | Visual direction | — |
| S0 | Foundation | SD |
| S1 | Model hosting and provisioning | S0 |
| S2 | Categories, templates and settings | S0 |
| S3 | Sources and acquisition | S2 |
| S4 | Preparation and voices | S1, S3 |
| S5 | Speech and special-sound extraction | S4 |
| S6 | Special sounds — joined to S5 (D96) | — |
| S7 | Editing in the Library (D106) | S5 |
| S8 | Exports | S7 |
| S9 | Robustness, retention and performance | S8 |
| S10 | Error reports and version notice | S0 |
| L0 | Linux bench (D140, D142) | S10 |
| L1 | Portable Engine and Host | S10; its Linux checks need L0 |
| L2 | Web client foundation (D141) | L1 |
| L3 | Web parity (L3.1–L3.7) | L2 |
| S11 | Installer and first-version acceptance, on Windows and Linux (S11.1–S11.6, D172) | S5, S9, S10, L3 |

## SD · Visual direction

Fixes the visual direction before any interface is built (D52, D53).

- Take CrossVoice Overlay's visual language from its **latest published version**:
  installer 0.15.01, CrossVoice commit `f1c07205`, at the time of D53. Use the source
  at that commit and the installed application, not Overlay's older mockups.
- Derive Clipper's visual system: colors with the blue accent (D39), typography,
  components and states.
- Draw PNG mockups of the main screens, with two or three alternatives each:
  - the project overview;
  - sources;
  - voices;
  - extraction;
  - review;
  - library and export;
  - global management (models, categories and templates, export profiles).

**Deliverable:** the visual system and the mockups under `docs/design/`.

**Acceptance:** I choose an alternative per screen.

**Progress (2026-11-18):** done (D55, D56). See the
[visual system](../design/visual-system/VISUAL-SYSTEM.md) and the
[mockups](../design/sd-visual-direction-20261118/README.md).

## S0 · Foundation

Builds the skeleton that every later slice extends.

- .NET 10 solution with three main projects (D50), plus tests:
  - `CrossVoiceClipper.Engine`: GUI-independent, with domain, use cases, pipeline and
    infrastructure as internal layers;
  - `CrossVoiceClipper.Host`: the long-lived Engine process with the local API and
    progress events;
  - `CrossVoiceClipper.Desktop`: the WPF client of the Host's API.
- Application storage and per-project storage with versioned migrations; library root
  with one subfolder per project (D16).
- Spanish and English resource catalogs with stable keys (D10).
- The visual system chosen in SD, implemented as Clipper's own styles, without code
  dependencies on Overlay (D39, D51).
- Typed errors and a local diagnostics panel.

**Candidate:** the application starts, lets the user choose the library root and the
language, and creates, opens, renames and deletes empty projects.

**Acceptance:** build and tests pass; I check the look and the project basics.

**Progress (2026-11-18):** screens and behavior chosen (D58,
[mockups](../design/s0-foundation-20261118/README.md)); corrections and the loading screen
after my check (D59); done (D60). See [PROJECT_STATE](PROJECT_STATE.md).

## S1 · Model hosting and provisioning

- Measure both model-hosting options on the same fixtures and criteria, and record the
  result as a decision (D42). The fixtures are a small audio set from real projects
  that I provide, never committed.
- Guided first-start download that shows size and GPU memory and verifies each file
  (D38).
- Global model library and active model (D11), with the recommended LLM list starting
  with Qwen 3.5 (D44).

**Candidate:** the needed models are installed and verified, and the active LLM loads.

**Acceptance:** the measurement report settles the hosting choice, and I also
check the download assistant.

**Progress (2026-11-18):**
- measurement done; I chose option B (D63) from the
  [report](reports/S1-MODEL-HOSTING-20261118.md);
- screens chosen and redrawn (D65–D67) from the
  [mockups](../design/s1-models-20261118/README.md);
- **done (D68)** with the candidate `artifacts/candidates/s1`; two display defects found
  in my check are corrected in `artifacts/candidates/s1-fix`.

See [PROJECT_STATE](PROJECT_STATE.md).

## S2 · Categories, templates and settings

- Global category catalog and versioned templates (D12, D21).
- Built-in templates «Game communication» and «Squire Boy» (D28), with definitions
  drafted from the prototype's suggestions and then reviewed (D43).
- Project creation from a template, per-project category switches (D36), and the
  template update flow with an impact preview (D21).
- Global settings (D70):
  - audio settings, with a per-project override (D14);
  - the voice threshold default (D15), tuned per voice in S4;
  - the duration limit (D19), global only.

**Candidate:** projects are created from either template, and categories are managed
globally.

**Acceptance:** I settle the category definitions and try the management flow.

**Progress (2026-11-18):** screens chosen (D69) from the
[mockups](../design/s2-categories-20261118/README.md); behavior and the
[definitions](reports/s2-category-definitions/REVIEW.md) settled (D70); sound categories added
to the built-in templates (D71). After the first check: editable built-in templates (D72), the
prototype's arrangement with its suggestions (D73) and no groups (D74). Done (D75).

## S3 · Sources and acquisition

- Local video or audio files, folders, and individual YouTube or Twitch links
  downloaded locally (D25).
- Content-based identities (no absolute paths in identities).
- Preview and an optional range for a single file.
- Automatic language detection per source with manual correction (D18).

**Candidate:** sources of each type are added to a project and are ready for preparation.

**Acceptance:** I add a file, a folder and a link.

**Progress (2026-11-18):** started. Audio copy in the project (D76), a yt-dlp that updates itself
(D77) and watched folders (D78); screens 41 B, 42 A with C and 43 A chosen from the
[mockups](../design/s3-sources-20261118/README.md), with their behavior settled (D80). Candidate
`artifacts/candidates/s3` (0.4.0) built and reviewed. In my check: the doubtful-language
rule (D81), a project that changes template (D82) and templates without versions (D83), in
`artifacts/candidates/s3-fix`. Done (D84).

## S4 · Preparation and voices

- Transcription, speaker embeddings and sample selection, using the hosting chosen in S1.
- Voices per project (D13), each with its own threshold (D15).
- Confirmation flow: a single question for a single-voice source, or sample
  confirmation per character for multi-voice sources. Only human-confirmed samples
  become references.

**Candidate:** voices are confirmed on a single-voice source and on a multi-voice source.

**Progress (2026-11-19):** started from the finished S3 (D84, `9bbc12e`). A single-voice source is
answered with one question inside the Voices tab (D85), and confirmed voices serve the whole project
(D86). From the [S4 mockups](../design/s4-voices-20261119/README.md) I chose 51 A, 52 A, 53 A and
54 B and settled the twelve points of behavior (D87); the fixture measurement in `research/s4-voices/`
led to a new strictness scale (D88). Candidate `artifacts/candidates/s4` (0.5.0) built, tested, run live
and reviewed. My checks led to exact listening (D89), a character checked in its own page
(D90), the automatic strictness (D91), «Es X, con ruido» and the answers next to the phrase (D92), the
learning meter (D93), the suggestions first and samples that end whole (D94), through candidates s4.1
to s4.6. Done with `artifacts/candidates/s4.6` (0.5.6) (D95).

**Acceptance:** I confirm voices on real sources.

## S5 · Speech and special-sound extraction

- One queue per project, with pause, resume and cancel; only the open project is
  processed (D40). The user starts it with «Extraer»; sources prepared later join it by
  themselves (D98).
- Detection of laughter, screams, crying and whimpering, and sighs and effort sounds (D35) as a
  preparation step, attributed to voices and mapped to the active template's categories such as Laugh,
  Battlecry or Whinging (D96); the model is chosen by a fixture measurement first, on public data
  and a short check of my own on real detections (D100).
- Classification with the local LLM against the project's active categories.
- Controls (voice, category, boundaries, background) and automatic publication of safe
  clips only (D24).
- Noise reduction (D14) on the GPU for clips with background noise and phrases marked «con
  ruido» (D92); a cleaned clip publishes when its voice is still recognized (D99).
- 48 kHz mono WAV masters within the duration limit (D19, D20).
- Catalog data including the classifying model (D22).
- Non-blocking translation into the interface language (D32).
- The «Biblioteca» tab, read-only: the project's published and pending clips, to listen to (D97).

**Candidate:** a real source produces published and pending clips, speech and special sounds.

**Progress (2026-11-19):** started from the finished S4 (D95, `6543b2a`) with D97–D100; the fixture
measurement in `research/s5-extraction/` led to D101–D104, and I chose 61 A and 62 A (D105) and
editing in the Library in S7 (D106). Candidate `artifacts/candidates/s5` (0.6.0) built, tested, run live
on my Tarkov videos and reviewed; my first notes made `s5.1` (0.6.1), with
the prototype's model console inside the active file's row. Done with `artifacts/candidates/s5.1` (0.6.1)
(D107).

**Acceptance:** I listen to the results of a real extraction, special-sound clips included.

## S6 · Special sounds

Joined to S5 (D96): detection, attribution to voices and mapping to the template's categories are built
with the speech extraction, so clips, review and publication serve both.

## S7 · Editing in the Library

- The prototype's clip-by-clip editor inside the Library, screen 62 A (D37, D106); pending clips are a
  filter, with no separate «Revisión» tab:
  - listening with context;
  - approve and reject;
  - trim, split and join;
  - re-categorize;
  - undo with backups.
- Library search, on top of S5's read-only list (D97).
- Clips marked with their model after a model change, and explicit per-project
  reclassification (D22).
- Opened on 2026-11-19 with D108–D113: rejected clips in a «Rechazados» filter (D108), extracting a whole
  Library again with the choice to keep what was reviewed (D109), corrections that do not teach the Clipper
  yet (D110), screen 71 A (D111), the sixteen behavior points with the prototype's context (D112) and a
  draggable divider between the table and the editor (D113).

**Progress (2026-11-20):** started from the finished S5 (D107, `6fd0b20`) with D108–D113. Candidate
`artifacts/candidates/s7` (0.7.0) built, tested, measured on a copy of my project and reviewed;
my first notes made `s7.1` (0.7.1), with whole sentences and categories that span
sentences (D114). Done with `artifacts/candidates/s7.1` (0.7.1) (D115).

**Candidate:** the full review loop works on real clips.

**Acceptance:** I review a real project's pending clips.

## S8 · Exports

- Export profiles (D17) and the four built-in ones (D29), with the encoding of D45.
- Fixed file naming (D26).
- JSON and CSV catalog with the fields of D48 (D30).
- Minimal `.cvo` (D23, D27, D46):
  - one character, on one page;
  - slots with variants;
  - Opus audio.

  Confirm against CrossVoice Overlay's import rules which fields are required. If
  Overlay needs a change to accept it, that change is a separate task in
  the CrossVoice repository (D51).
- Opened on 2026-11-20 after the [contract check](reports/S8-CVO-CONTRACT-20261120.md) of Overlay's import, with
  D116–D119: one page in the Classic style (D116), one global export folder (D117), exporting again synchronizes
  the folder (D118) and names with their words joined (D119).
- From the [S8 mockups](../design/s8-exports-20261120/README.md): 81 B and 82 B (D120), and the sixteen behavior points
  with every active category as a Voiceline, empty ones too, and long clips in the `.cvo` (D121).

**Progress (2026-11-20):** built from the finished S7 (D115, `e2f3fa7`) with D116–D121. Candidate
`artifacts/candidates/s8` (0.8.0), tested, exported live on a copy of my project with every profile, its `.cvo`
accepted by the installed Overlay's own import code, and reviewed (13 findings fixed). I exported
my «Thomas Sowell» project to Overlay (held for review there for 12 clips over 10 s) and closed S8 (D122).

**Candidate:** a project exports to every profile.

**Acceptance:** I import a generated `.cvo` into Overlay and completes it there.

## S9 · Robustness, retention and performance

- Retention and cleanup of caches, tasks and temporary files.
- Recovery paths for the failures found in the prototype audit:
  - a persistent save failure;
  - disconnected sources;
  - resuming with a resident model.
- No repeated full hashing of large files.
- Diagnostics without technical text in the main interface.

**Progress (2026-12-07):** built from the finished `s8.3` (D126, `524e84d`) with D127–D131. Candidate
`artifacts/candidates/s9` (0.9.0): retention sweeps, the library move journal, no full hashing again, the classifier's sentence
format, audio tracks chosen when adding and «Ver diagnóstico» in error messages; 250 tests and a review of the changes (14 findings
fixed). I checked the track step with generated test videos and the error messages sheet, and
closed S9 (D132).

**Candidate:** failure drills pass and disk use stays bounded.

**Acceptance:** automated drills plus my check of the error messages.

## S10 · Error reports and version notice

- Consented error reports without audio, transcripts or voice profiles (D33); since S11.4b the user posts them on GitHub (D197).
- The new-version notice that reads the published version file (D41).

**Progress (2026-12-07):** opened from the finished S9 (D132, `11806cf`) with the [audit](reports/S10-AUDIT-20261207.md) and
D133–D138: Clipper on GitHub and the website, not Steam; reports without an account, started as in Overlay, with Clipper's areas
and the last 7 days; the version from the latest GitHub release; one real test report; screens 101 A, 102 B and 103 A.
Candidate `artifacts/candidates/s10` (0.10.0). My test report from `s10` arrived on 2026-12-08 (D137). **Done on 2026-12-08 (D139).**
S11.4b replaced the sending with «Informar en GitHub» (D197).

**Candidate:** a consented test report arrives marked as Clipper, and the notice
appears for a test version.

**Acceptance:** I see the test report arrive and the notice in the app.

## L0 · Linux bench

The Linux and web milestone (D140) starts here, before S11. Linux is tested on my second PC, with an RTX 3080 and
Kubuntu (D142); everything that can be tested on Windows is tested on the RTX 5090 PC.

- I install Kubuntu (Ubuntu LTS, D143) with the NVIDIA driver; I prepare the steps and how builds and
  evidence move between the two PCs.
- The engine's parts measured on Linux outside the .NET Host:
  - the Python inference process with a Linux wheel lock and its CUDA libraries;
  - llama-server's Linux Vulkan build;
  - FFmpeg, Deno and yt-dlp for Linux.
- The RTX 3080 against the GPU floor (D62).

**Candidate:** a measurement report.

**Acceptance:** the report, and the bench ready for L1.

**Progress (2026-12-08):** the [setup steps](reports/L0-KUBUNTU-SETUP-20261208.md): Kubuntu 26.04.1 LTS, Ubuntu's NVIDIA driver with
Secure Boot on, Vulkan, and SSH with a key from the Windows PC (or a USB stick) to move builds and evidence. I installed
Kubuntu 26.04.1 on the PC, which has an RTX 3080 Ti, and ran L1's Linux evidence there over SSH; the
[bench report](reports/L0-LINUX-BENCH-20261208.md). **Done on 2026-12-08 (D146).**

## L1 · Portable Engine and Host

- The Engine and the Host target `net10.0`; the Desktop keeps `net10.0-windows` (D140).
- Platform adapters for the twelve Windows ties of the [audit](reports/LINUX-WEB-GUI-AUDIT-20261207.md) §3:
  - the two latent Linux bugs fixed;
  - the report redactor and the OS version for Linux.
- The model catalog per OS: the Linux wheel lock and tools.
- The loopback HTTP transport with its protections, beside the named pipe.
- The test suite on Windows and Linux.

The parts that need no Linux PC do not wait for L0.

**Progress (2026-12-08):** opened from the finished S10 (D139, `caf9272`) with the [audit](reports/L1-AUDIT-20261208.md), with no
open questions. Built: the Engine, the Host and the tests on `net10.0`, the adapters with the two latent bugs fixed, the redactor's
Linux paths and the OS in reports, the catalog per OS (Windows' fingerprints unchanged), the loopback transport, the suite on both
OSes (Technical Architecture §17). Candidates `artifacts/candidates/l1` (0.11.0, Windows) and `l1-linux.tar.gz`. I checked
`l1` on Windows with my data (2026-12-08). On the Kubuntu PC, candidate `l1.1` (two test fixes) passed the suite (269
passed, 16 skipped for Windows), the engine's download and check, and S5's live chain. **Done with `l1.1` on 2026-12-08
(D146).**

**Candidate:** the Windows desktop candidate, with its behavior unchanged, and the Linux Host running the test suite and
S5's live chain on the Kubuntu PC.

**Acceptance:** my regression check on Windows, and the Linux evidence.

## L2 · Web client foundation

- `src/CrossVoiceClipper.Web` in React and TypeScript (D141), served by the Host from the same origin.
- The launcher, and the Host stopping only when its work is done and no tab has been open for a while (D144).
- Types generated from the Host's contracts, and catalogs generated from the `.resx` catalogs.
- First start, Models and Projects.
- Playwright renders on Windows and Linux.
- Mockups (D52, D53) only for what the web client adds:
  - the folder browser served by the Host;
  - «already open in the other client»;
  - reconnecting.
- The web client opens only on the same PC (D145).

**Candidate:** Clipper's first screens in a browser, on Windows and Linux.

**Acceptance:** I open it in a browser on Windows and on the Kubuntu PC.

**Progress (2026-12-08):** opened from the finished L1 (D146, `a110a2a`) with the [audit](reports/L2-AUDIT-20261208.md) and the
[mockups](../design/l2-web-20261208/README.md): 121 A, 122 A and 123 A (D147), the eleven behavior points (D148). Built (Technical
Architecture §18): the web client with first start, Models and Projects, the Host serving it with the one-time launch address, one
Clipper per data folder, its own stop and the folder browser, the Windows shortcut and the Linux launcher, generated types and catalogs,
the Playwright checks on both OSes, a review of the changes with its findings fixed. Candidate `artifacts/candidates/l2` (0.12.0) and
`l2-linux.tar.gz`. I opened it in Firefox on the Kubuntu PC (the first start and the model download) and on Windows with my
data (the launcher, Projects, Models and both 122 A notices). **Done on 2026-12-08 (D149).**

## L3 · Web parity

The web client reaches every finished screen, in the original order. Each slice is closed separately:

| Slice | Content | From |
| --- | --- | --- |
| L3.1 | Categories, templates and settings | S2 |
| L3.2 | Sources: the folder browser, upload for files, links, audio tracks | S3, S9 |
| L3.3 | Preparation and voices, with Web Audio playing the Host's PCM | S4 |
| L3.4 | Extraction | S5 |
| L3.5 | The Library and its editing, with the waveform | S7 |
| L3.6 | Exports | S8 |
| L3.7 | Incidencias, reports and the version notice | S9, S10 |

**Candidate:** the web client covers every finished screen.

**Progress (2026-12-08):** L3.1 opened from the finished L2 (D149, `730539c`) with the [audit](reports/L3.1-AUDIT-20261208.md) and the
[mockups](../design/l3.1-web-20261208/README.md): 131 A (D150), Ajustes with General, Procesado and Biblioteca (D151), the eight behavior
points (D152). Built (Technical Architecture §19): Categorías, a project's page with «Resumen» and «Ajustes del proyecto», Ajustes;
candidate `artifacts/candidates/l3.1` (0.13.0) and `l3.1-linux.tar.gz`. In my check: one click opens a project, without Projects' side
panel, in both clients (D153), and the browser version closes 30 s after its last tab (D154); **Done on 2026-12-08 (D155).**

**Progress (2026-12-08):** L3.2 opened from the finished L3.1 (D155, `e4902ee`) with the [audit](reports/L3.2-AUDIT-20261208.md) and the
[mockups](../design/l3.2-web-20261208/README.md): 141 A, the tab that opens a project takes the work (D156); 142 A, Clipper's folder window and
an upload for dropped files (D157); the eight behavior points (D158). Built (Technical Architecture §20): Fuentes, «Añadir fuente» with the
track step, the preview with the audio played in the browser; candidate `artifacts/candidates/l3.2` (0.14.0) and `l3.2-linux.tar.gz`, checked
on Windows and on the Kubuntu PC. **Done on 2026-12-08 (D159).**

**Progress (2026-12-08):** L3.3 opened from the finished L3.2 (D159, `9b4db21`) with the [audit](reports/L3.3-AUDIT-20261208.md); no mockups,
since the desktop settles every screen, and I settled the behavior points (D160). Built (Technical Architecture §21): Voces (51 A
with 52 A and 56 A) with the samples played in the browser; candidate `artifacts/candidates/l3.3` (0.15.0) and `l3.3-linux.tar.gz`, checked
on Windows and on the Kubuntu PC. **Done on 2026-12-08 (D161).**

**Progress (2026-12-09):** L3.4 opened from the finished L3.3 (D161, `0a4ef83`) with the [audit](reports/L3.4-AUDIT-20261209.md); no mockups,
since the desktop settles the screen, and I settled the behavior points (D162). Built (Technical Architecture §22): Extracción (61 A
with the 61 sheet), the hero's pill and buttons, «En espera» in a tab whose project waits, and an Engine fix; candidate
`artifacts/candidates/l3.4` (0.16.0) and `l3.4-linux.tar.gz`, checked on Windows and on the Kubuntu PC. **Done on
2026-12-09 (D163).**

**Progress (2026-12-09):** L3.5 opened from the finished L3.4 (D163, `0cd308f`) with the [audit](reports/L3.5-AUDIT-20261209.md); no mockups,
since the desktop settles the screen, and I settled the behavior points (D164). Built (Technical Architecture §23): Biblioteca (71 A
with the sheets 72–74) with its editor and waveform, the hero's «Ver en la Biblioteca» and the Library's «⋯» actions; candidate
`artifacts/candidates/l3.5` (0.17.0) and `l3.5-linux.tar.gz`, checked on Windows and on the Kubuntu PC. **Done on 2026-12-09
(D165).**

**Progress (2026-12-09):** L3.6 opened from the finished L3.5 (D165, `fee6e38`) with the [audit](reports/L3.6-AUDIT-20261209.md); no mockups,
since the desktop settles the screens, and I settled the behavior points (D166); Overlay's limit is now 10 minutes (D167). Built
(Technical Architecture §24): Exportación (81 B with sheet 83), the profiles page (82 B) and the export folder in Ajustes; candidate
`artifacts/candidates/l3.6.2` (0.18.2, after my first check, with the 10 s close of D168) and `l3.6.2-linux.tar.gz`, checked on Windows and on the Kubuntu PC. **Done on 2026-12-09 (D169).**

**Progress (2026-12-09):** L3.7 opened from the finished L3.6 (D169, `4ee3ade`) with the [audit](reports/L3.7-AUDIT-20261209.md); no mockups:
I chose «Incidencias» as a page with the report form as a dialog and settled the behavior points (D170). Built (Technical
Architecture §25): «Incidencias» with its count, the diagnostics page, the report form, Ajustes' «Ayuda» and the version notice read by the
Host; candidate `artifacts/candidates/l3.7` (0.19.0) and `l3.7-linux.tar.gz`, checked on Windows and on the Kubuntu PC. **Done
on 2026-12-09 (D171)**; L3 ends, and both clients are kept (D171).

**Acceptance:**

- each slice is tried in a browser on Windows and checked on the Kubuntu PC;
- at the end, I decide whether both clients are kept, or the web client also replaces WPF on Windows inside a
  native window (D140).

## S11 · Installer and first-version acceptance

- Installer build, with clean install and update that preserve the library (D7, D34):
  - on Windows, the desktop app with an optional shortcut to the web client;
  - on Linux, a tar.gz with a script that adds the launcher to the menu (D143).
- Clipper's section on the CrossVoice website, the public GitHub repository with its code and
  releases, whose latest release the version notice reads, and a link from Overlay (D34, D133, D136). The releases carry
  the Windows installer and the Linux tar.gz, and its GitHub Actions run the test suite on Windows and Linux.
- AMD and Intel are documented as untested unless such hardware is available (D31).
- First-version acceptance (D49), with two real projects from source to a `.cvo`
  imported into Overlay and listened to by me, without blockers:
  - one with a local audio or video source, such as Mandalorian, whose sources need to
    be provided again;
  - one with a link source, such as Escape from Tarkov;
  - on the Kubuntu PC, one project from source to a `.cvo` imported into Overlay on Windows (D140).

**Candidate:** the installed first version, on Windows and Linux.

**Acceptance:** the projects above, tried by hand.

**Split (D172),** from the [S11 audit](reports/S11-AUDIT-20261209.md) §8. Each slice is closed separately; the steps marked ⚠ are
external, and each is taken as a step of its own:

| Slice | Content |
| --- | --- |
| S11.1 | Release readiness: the application icon, the third-party notices and Clipper's Apache-2.0 license with its NOTICE (D175), the licenses in both clients, removing the unused laughter ResNet, a page for a used launch address, the Windows launcher's language, the Desktop's export loop on a removed character, a card below the GPU floor warned (D174) |
| S11.2 | Windows installer: Inno Setup, per user, self-contained (D174), with its screens' mockups first |
| S11.3 | Linux package: the release tar.gz with `install.sh`, `uninstall.sh` and the menu entry (D143) |
| S11.4 | ⚠ Public repository and CI: the history rewritten (D173), GitHub Actions on Windows and Linux, `RepositoryLatest` |
| S11.4b | ⚠ Report on GitHub: Clipper sends no report; «Informar en GitHub» copies the diagnostics and opens a new issue (D197–D199); the public repository published again with its history rewritten (D198, D201) |
| S11.5 | ⚠ Website section and Overlay's link: a separate task in the CrossVoice repository (D51) |
| S11.5b | ⚠ Overlay stops taking reports marked as Clipper, since Clipper sends none (D197): a separate task in the CrossVoice repository (D51) |
| S11.6 | ⚠ First-version acceptance from the installed release (D49, D140), then 1.0.0 |

**Progress (2026-12-09):** S11 opened from the finished L3.7 (D171, `79f0126`) with the [audit](reports/S11-AUDIT-20261209.md); I
settled the split (D172), the history rewritten (D173), Inno Setup per user and self-contained with a warning below the GPU floor (D174)
and Apache-2.0 with a NOTICE (D175). S11.1 opened with its [mockups](../design/s11.1-release-20261209/README.md): 111 A, 112 A, 113 B, 114 A
(D176). Built (Technical Architecture §26): the icon, the licenses in both clients, a card below the floor warned, the laughter ResNet
removed, the launch page, the launchers' language, the Desktop's export loop; candidate `artifacts/candidates/s11.1` (0.20.0) and
`s11.1-linux.tar.gz`, checked on the Kubuntu PC . **Done on 2026-12-09 (D177).** S11.2 opened with its [audit](reports/S11.2-AUDIT-20261209.md) and [mockups](../design/s11.2-installer-20261209/README.md): 115 B, 116 A, 117 B, 118 B, 119 A, 120 B (D178, D181), the installer in Clipper's saved language (D179). Built (Technical Architecture §27): the self-contained setup `CrossVoiceClipper-0.21.0-windows-x64-setup.exe` by `tools/release/Build-Release.ps1`, checked by `Test-Installer.ps1`. After my first install the desktop app takes over from a browser version without tabs (D182), then a single launch address, setup 0.21.2. **Done on 2026-12-09 (D183).** S11.3 opened with its [audit](reports/S11.3-AUDIT-20261209.md) and text samples instead of mockups: the program in `~/.local/opt/crossvoice-clipper` (D184), the scripts in Clipper's saved language (D185), a desktop shortcut asked (D186), the Ubuntu 24.04 check in `bwrap` (D187). Built (Technical Architecture §28): `crossvoice-clipper-0.22.0-linux-x64.tar.gz` with `install.sh`, `uninstall.sh` and the menu entry, by `Build-Release.ps1`, checked on the Kubuntu PC by `Test-LinuxPackage.sh`, `Test-Ubuntu2404.sh` and `check_link_trash.py`. **Done on 2026-12-09 (D188).** S11.4 opened with its [audit](reports/S11.4-AUDIT-20261209.md): releases signed locally with my Certum certificate (D189), the repository `CrossVoice/CrossVoiceClipper` (D190), release drafts by Actions with the Linux package and the signed Windows setup added from this PC (D191), `1.0.0-rc.N` then 1.0.0 (D192), the public repository authored as Mateo with `docs/` and `research/` added in their current form in one commit and local scripts never published (D193), the working folder adopting the public history at the push (D194), for every later push too (D195). Built (Technical Architecture §29): `RepositoryLatest`, `Sign-Files.ps1` and `Build-Release.ps1 -Sign`, `.github/workflows` (CI and release drafts), `tools/publish/scan_history.py` and `check_workflows.py`, and the rewritten copy in `%USERPROFILE%\CrossVoiceClipper-public` with its scan. Published on 2026-12-09 as `crossvoice/CrossVoiceClipper`, with CI on Windows and Linux on every push. **Done on 2026-12-09 (D196).** S11.4b opened with its [audit](reports/S11.4b-AUDIT-20261209.md) (D197, D198) and [mockups](../design/s11.4b-github-20261209/README.md):
121 B (D199). Built (Technical Architecture §30): the sending and every trace of the report server removed, «Informar en GitHub» in
both clients, the issue form; version 0.24.0. **Done on 2026-12-10 (D200).** S11.6 opened with its [audit](reports/S11.6-AUDIT-20261210.md): the GPU measurements and the tools' hosting after the first version, no clean-PC or 24.04-desktop check (D202); the setup compiles with a pre-release version and `Directory.Build.props` carries 1.0.0. I published `1.0.0-rc.1` as a pre-release (the Linux package from Actions, the Windows setup signed here), installed it from the release page on Windows and on the Kubuntu PC, and took three new projects (a local source, a YouTube link, and a link on the Kubuntu PC) to a `.cvo` I imported and listened to in Overlay. **Done on 2026-12-10 (D203)**; 1.0.0 is released from the same code. S11.5 opened with its [audit](reports/S11.5-AUDIT-20261210.md) and [mockups](../design/s11.5-website-20261210/README.md): a page of its own with a Home strip, direct downloads from `clipper.json`, 30 languages, 125 B and 126 A, the link inside Overlay later (D204); built in the CrossVoice repository as C6-CLIPPERWEB01 and published by its website release website23. **Done on 2026-12-10 (D205).**

## After the first version

Slices planned after 1.0.0, each opened with its own audit.

### W1 · GitHub wiki

`crossvoice/CrossVoiceClipper`'s wiki is turned on but empty (2026-12-10). W1 writes it as the user's guide, in English, from the
current Product Design and the settled screens: installing on Windows and Linux, the first start and the model download, a first
project from a file and from a link, voices, review in the Library, exports to Overlay and to audio files, settings, and
«Informar en GitHub». The audit settles the pages, whether there is a Spanish version, and how the wiki's own Git repository is kept in
step with each release; publishing the wiki is a step of its own, like a push.

**Candidate:** the wiki pages, written and checked locally.

**Acceptance:** I read the published wiki.

**Progress (2026-12-10):** opened with its [audit](reports/W1-AUDIT-20261210.md): English and Spanish, real screens, the source in
`docs/wiki/`, the 13 pages (D206). The 26 pages are published with their screenshots and a short animation per section, the guide's order puts categories
before the first project, and the README links to it. **Done on 2026-12-10 (D207).**

### N1 · Categories before Projects

A project starts from a category template, so the categories come first: the side menu (Desktop and web client) puts
«Categorías» before «Proyectos», and the first start leads to the categories before the first project. The guide's order already
does (W1). The audit settles where the app opens after the first start, the first-start steps and the empty Projects page's hint,
with mockups of the changed screens (D52) and both catalogs updated.

**Candidate:** a release candidate with the new order on Windows and Linux.

**Acceptance:** I follow the new order from a first start.

**Progress (2026-12-10):** opened with its [audit](reports/N1-AUDIT-20261210.md) and [mockups](../design/n1-categories-first-20261210/README.md);
I chose a third first-start step, «Qué buscar», ending on Categories, Categories' welcome strip while there is no project, the empty
Projects page's link, and Projects at every later start (D208). Built in both clients with both catalogs. **Done on 2026-12-10 (D209).**


### N2 · Phrase composer

A new section where Clipper builds new lines for a character only from words and runs of words that character really said, and
splices those pieces into a composed clip (my idea of 2026-12-08, in NEXT_STEPS). It goes beyond trimming, splitting and joining
(Product Design §7), so the slice starts with an audit that settles its scope and phases: the audio montage of a typed line first,
proposals from the local model limited to the character's words next, video only with a change of D76. The audit also measures
whether the word times are precise enough to cut single words, and decides how composed clips are marked, kept apart from real lines
and exported. Mockups of its screens follow (D52), with both catalogs.

The audit's choices (D212): the main function is an automatic pass after extraction, off by default (global with a per-project
override), that composes up to 3 lines for every character and active category from runs of words cut between pauses, and writes them
into the Library as pending composed clips; the composer tab asks the local model with only the character and a request, and its lines reach the Library pending without a category, chosen when I publish them (157 C); screens 155 A and 156 A with B.

**Candidate:** both clients (Desktop and web) with both catalogs: the setting and its project override; the inventory per character
(every word of every phrase recognized as the character with a sure voice, in a category or not; cuttable runs marked); the pass in Extracción (155 A) with the GBNF-limited proposals, the montage and composed clips stored
apart from `clips` (project schema 10); the Library's «Compuestas» filter, «Cobertura» view and composed detail with its pieces (156 A,
B); the Compositor tab (157 C) with «Escribir yo la frase» as a secondary path, and publishing a composed clip without a category asking for one; exports marked (`composed` and its pieces in the catalog,
`_compuesta` in the name, the `.cvo` variant named after the file); the first-use notice; maintained tests for the inventory, the cut rule,
the grammar, the montage and the export marks, inherited tests replayed.

**Acceptance:** on a copy of one of my projects, extraction with the pass on writes pending composed lines for its characters and
categories; they sound acceptable to me when I listen to them; I approve some in the Library and they go into an audio folder and a
`.cvo` marked as composed, and the `.cvo` imports in Overlay; a request in the Compositor gives proposals I can send to the Library.
**Progress (2026-12-11):** the details the chosen screens left out are 158 A, 159 B, 160 (shown when the setting is turned on) and 161
A with B (D213); takes go cleanest first and the editor swaps them («Recambios», D214); a composed line lasts up to Overlay's 10 minutes and
a request's lines can be long (D215); the first candidates' wrong pieces brought the forced aligner into N2, measured first (D216).
**Within N2 since D216:** a forced aligner was measured (MMS_FA and wav2vec2 English): it starts words after a pause 200–350 ms late,
so it does not hold and the cut stays on the audio's pauses; another aligner or a hybrid with the audio's onsets would be its own step.
**Progress (2026-12-12):** from my use of the candidates on my real projects, N2 grew past the composer: the Compositor's proposals with
their review and live console, the grounded request (D220–D222, D229, D232), Voces one sample at a time with the moment's video (D221,
D223, D224), per-character recompose and re-extraction (D225, D226), the time left from this PC's pace (D227), the published clips per
character and «Cobertura» (D228), one sure voice (D230), the Library at Futurama's scale (D231), the inventory of what can be montaged
(D233), two characters of one actor told apart (D234), and files that leave a watched folder (D235). **Done on 2026-12-12 with
`n2.24` (D236).**

### N3 · Video from a composition

Reels from a composed line, made of the real pieces of the original video (D212): each piece read on demand from its source's original
file or, for a link, only the needed sections downloaded, without a video copy (D76 unchanged); the source's format and Instagram's 9:16
(1080 × 1920); optional burned-in subtitles and CrossVoice Clipper logo; a visible «compuesta» mark on by default that can be turned off,
always in the file's metadata. Mockups of its screens first (D52). Candidate and acceptance set when it opens.

### M1 · Qwen4 as the recommended model

Baseline: 1.1.0 at `e9ab959`. Qwen4-35B-A3B-UD-IQ2_M becomes the recommended model on every card, with its experts in system memory
where it does not fit whole on the card, and Qwen 3.5 4B stays as an optional model (D244); a notice after an update with the 4B active
offers the change (D245); under 32 GB of system memory Clipper warns and suggests the 4B (D246). The audit settles the catalog entry,
how a load chooses between the card and system memory and remembers it per card, how system memory is read on Windows and Linux, and
the changed screens, with mockups first (D52) and both catalogs updated.

**Candidate:** a release candidate on Windows and Linux with the new recommended model.

**Acceptance:** the inherited suite and web checks pass; on this PC the recommended model downloads, loads whole on the card and, with
the card's room limited, with its experts in system memory, and extracts a copied project; the notices show in both clients; a PC at
the floor (RTX 3070, 32 GB) loads it and extracts with it, checked by its owner.

**Progress (2026-12-17):** opened with its [audit](reports/M1-AUDIT-20261217.md) and [mockups](../design/m1-recommended-model-20261217/README.md);
I chose 172 A, 173 A, 174 B and 175 A (D247). The Engine loads a model that does not fit whole with llama.cpp's fit (D244).

**Progress (2026-12-21):** llama-server's prompt cache measured and set to 1 GB (2 GB since M7.1, D266), with «Memoria extra» in Modelos to change it (D259, 202 A,
[mockups](../design/m1-prompt-cache-20261221/README.md)). Built after candidate `m4`; candidate `m5` carries it.

### M2 · Large projects

Baseline: M1's candidate at `a07c40a`, before M1's acceptance (D248). A tester's project with about 70,000 clips loads its Library very
slowly, and a folder of tens of thousands of audio files added as a source, another project's clips folder, kept a project busy with no
way to pause it; that project could only be deleted from outside Clipper. On a synthetic copy ten times my Futurama copy, opening the
project held the Engine 42.6 s to recognize the voices, again after some decisions, and the Library's answer is 49.5 MB
([EXPERIMENT_LOG](EXPERIMENT_LOG.md), 2026-12-17). The audit settles where the time goes, how recognition, the Library and the
Desktop's table keep up with a project ten times larger, how a very large folder or a folder of Clipper's own library is added, a
pause for the work on the sources, and deleting a project from Proyectos and from inside it, with mockups first (D52) and both
catalogs updated.

**Candidate:** a release candidate on Windows and Linux.

**Acceptance:** the inherited suite and web checks pass; on the 70,000-clip copy, opening the project, the Library and a decision
answer within the times the audit sets, measured before and after with D231's run; the new screens in both clients; the tester's
project opens and its Library loads in reasonable time on the tester's PC, checked there.

**Progress (2026-12-17):** opened with its [audit](reports/M2-AUDIT-20261217.md) and [mockups](../design/m2-large-projects-20261217/README.md)
(176–179);
I chose 176 D (a folder of more than 1,000 files is refused), 177 A, 178 B, 179 A with B, and the audit's targets (D249).
**Progress (2026-12-18):** built in candidate `m2`, both clients, as Technical Architecture §32 describes: recognition with the same answers
to the last digit, each file read and matched once, the Library read since a revision, the inventories by part, the folder checks, one
pause and the delete that closes the project first. On the copy, made right first (its 1,422 repeated files had never counted as
prepared), the first read went from 332 s to about 5 s, a decision to under 0.6 s and the Desktop's reads after it to about 1 s
([EXPERIMENT_LOG](EXPERIMENT_LOG.md), 2026-12-18). After a first look at `m2`, candidate `m2.1` puts the characters before «Por
confirmar» in Voces (D250). Next: my check of the candidate, then the tester's project on the tester's PC.

### M3 · One loudness for the clips

Baseline: M2's candidate `m2.1`, before M2's acceptance, nothing committed. Going through a Library's published clips, some samples
sound much louder than others: each master keeps the level of its source, and only composed lines even out their own pieces (D222).
The [measurement](reports/M3-LOUDNESS-20261221.md) puts 25 dB between the quietest and the loudest tenth of the fixture clips.

**Candidate:** a local candidate with both clients.

**Acceptance:** the inherited suite and web checks pass with the new ones; I listen to a levelled Library in both clients and to a
levelled export in Overlay.

**Progress (2026-12-21):** [mockups](../design/m3-clip-loudness-20261221/README.md) 180 A, B and C with sheet 181; I chose 180 A, heard
and exported, every clip, on by default (D251). Built in the Engine and both clients as Technical Architecture §33 describes; candidate
`vol1` (Windows and Linux) built. I listened to it and it sounds right: M3 is done (D252).

### M4 · The Library's grid and project covers

Baseline: M3's candidate `vol1`, nothing committed. Two small changes to the interface: the grid of Exportación, which shows at a glance how
many variants each category has, also in the Library, with the editor's actions nearer the controls used before them; and an image as a
project's cover, as Overlay's Profiles have.

**Candidate:** a local candidate with both clients.

**Acceptance:** the inherited suite and web checks pass with the new ones; I use the grid and the actions on a real Library, and see a
project's cover in both clients and in Overlay after importing its `.cvo`.

**Progress (2026-12-21):** [mockups](../design/m4-library-covers-20261221/README.md) 182–184; I chose 182 B, 183 A and 184 A (D254). Built in the
Engine and both clients as Technical Architecture §34 describes; candidate `m4` (Windows and Linux) built. I tried it and it is right as it is:
M4 is done (D258).

### M5 · Duplicating a project

Baseline: M4 as done (D258), nothing committed. Trying another template on the same episodes, or keeping a project as it is
before a large change, means adding the sources again, waiting for their transcription and confirming every voice.

**Candidate:** a local candidate with both clients.

**Acceptance:** the inherited suite and web checks pass with the new ones; I duplicate one of my projects in both clients, with and without
its clips, and extract with the copy.

**Progress (2026-12-21):** [mockups](../design/m5-duplicate-project-20261221/README.md) 185–187; I chose 185 A with the clips as a fourth part,
186 A, and voices only with their sources (D253). Built in the Engine and both clients as Technical Architecture §35 describes, with the
suite, the web checks and the Desktop's renders passing, and tried on test copies of my projects
([PROJECT_STATE](PROJECT_STATE.md)); candidate `m5` (Windows and Linux) built. It is right as it is: M5 is done
(D260).

### M6, M7 and M8 · The assistant

Opened on 2026-12-21 from the [study](reports/M6-M7-ASSISTANT-STUDY-20261221.md) of three uses of the local model, now one assistant in a panel on the
right of every page (D255), that may do everything I can do in Clipper with my permission (D256). The parts keep the study's names, in this order:

| Order | Part | What it gives |
| --- | --- | --- |
| 1 | M8 with M7.2 | The panel (194 A, 195), a turn in front of the model, the questions about the project with Clipper's own figures, the actions with their plan (196 B), their permission and «Deshacer» |
| 2 | M7.1 | The guide inside the program, its search, answers with their source, and the assistant's free conversation about Clipper (D262) |
| 3 | M6.1 | A template from a pasted list, asked for and reviewed in the panel (197 A) |
| 4 | M7.3 | The assistant looks at my projects by itself to answer whatever I ask, repeated sources included (D268). Tried and not built: its trials did not reach the bars, the last one on 2026-12-22 with a check of each answer. It starts again from every table after M6.2, without holding up the candidate (D275). Built through the Engine (D276), below its bars; it goes into the whole assistant's candidate as a trial, without Clipper's check of each sentence, which I judge by hand, and comes out before any public release if it does not convince me (D277) |
| 5 | M7.4 | Clipper finds the sources that repeat another by what is said in them, shows them in Fuentes, and the assistant answers about them with a card to exclude what is left over (D270) |
| 6 | M6.2 | Wiki pages and searches for a template, with their own permission (D257) |

Each part opens with its own audit. M1 to M5 come first.

**One candidate, at the end (D263).** After `m8`, M7.1, M6.1, M7.4 and M6.2 are built one after another with no candidate of their own, and M7.3 after them as a trial (D277); each one ends with its
checks, its measurement and its pages of the guide in both languages (D264), and what only I can judge waits for «The whole assistant», below.

**Before the first part:** a measured `--cache-ram` (study §1.6, in M1's scope; done, D259: 1 GB, to measure again with a chat), and the study's 60 requests (§4.4), widened to the actions D256 adds.

#### M8 with M7.2 · The panel, the questions and the actions

Baseline: M5 as done (D260), with M1's «Memoria extra» (D259).

**Candidate:** `m8`, with this part alone; the next one is the whole assistant's (D263).

**Acceptance:** the inherited suite and web checks pass with the new ones; I ask about one of my projects and have something done in it, in both
clients, also while it extracts, with the whole assistant.

**Progress (2026-12-21):** [audit](reports/M8-AUDIT-20261221.md); sheets 203 and 204 on top of 194–200, with 203 A (D261); the
[measurement](reports/M8-MEASUREMENT-20261221.md) with 200 requests, which Qwen4 IQ2_M passes and Qwen 3.5 4B does not. Built in the Engine and both
clients as Technical Architecture §36 describes; candidate `m8` (Windows and Linux) built ([PROJECT_STATE](PROJECT_STATE.md)). Trying it, the
conversation is too stiff and it does not know how Clipper works, which M7.1 brings (D262), so M8 stays open until the whole assistant is tried (D263); the language of the answers and the «×» are
already corrected in the code.

#### M7.1 · The guide and the conversation

Baseline: M8's code with D262's corrections. Opens with its own audit.

**What it gives:** the guide inside the program with its search, and an assistant that talks about Clipper as the same model does in a chat program (D262).

**Points to start from:**

- **Two requests for each question.** The first is today's, with its grammar: whether it is an action, and which figures go with the answer. It keeps its
  measurement as long as its instructions do not change. The second writes the answer freely: no grammar, a chat's temperature, the earlier questions as a
  real conversation, and the text shown as it comes. Both under one turn of the model, so the extraction does not get in between.
- **What it knows:** the guide's pages that fit the question, with the names of the pages in the interface's language, and the project's facts, now with
  their figures.
- **Figures:** a sentence with a number that is not in what Clipper gave is not shown.
- **It never says it has done something:** what I ask for is still a card.
- **Context:** the smallest is 4,096 tokens, so the guide goes in parts chosen for each question, not whole.

**Candidate:** none of its own (D263).

**It ends with** the inherited suite and web checks passing with the new ones, and a measurement of its answers about how Clipper is used, about a project and out
of its subject, in both languages, read against the guide. For the whole assistant: I talk with it in both clients about one of my projects.

**Progress (2026-12-21): built,** as Technical Architecture §37 describes, from its [audit](reports/M7.1-AUDIT-20261221.md) and sheets 205 B and 206 (D265). What changed from the points above, by the
[measurement](reports/M7.1-MEASUREMENT-20261221.md):

- **A short request between the two,** in which the model picks the sections from the guide's table of contents. The word search alone missed one question in five.
- **Temperature 0.3,** which talks as naturally as 0.7 and slips less.
- **Qwen 3.5 4B does not converse:** it makes up steps. With it, the panel shows the guide's sections and Clipper's figures.
- **More is checked than numbers:** names of buttons and pages, what it says that it has done, and a figure's unit and character.

#### M6.1 · A template from a pasted list

Baseline: M7.1's code. One request turns the pasted text into a list of categories, each matched with one of Clipper's 50
suggestions or none; one request more for each new one writes its texts in English and Spanish. The draft lives outside the templates until
«Crear plantilla».

**Candidate:** none of its own (D263).

**It ends with** the inherited suite and web checks passing with the new ones, and a template made from a real game's list on a copy of one of my projects. For
the whole assistant: I make one myself, and read 100 published and doubtful lines that it gives.

**Progress (2026-12-21):** [first screens](../design/m6-templates-model-20261221/README.md) 188–193, none kept, and the
[assistant's](../design/assistant-panel-20261221/README.md) 194–200 (D255, D256). `--live-classify-models` reads another template
(`template=file.json`), to measure whether the model's definitions classify as well as the hand-written ones (study §2.9).

**The measurement (2026-12-21): yes, with the second instructions.** The 14 speech categories of «Game communication», written without Clipper's
suggestions, three seeds each, on S5's data. The hand-written template was measured again in the same bench, and the bars are distances from it: a
tenth fewer right, 5 more wrong, 10 more excerpt lines. With Qwen4 IQ2_M classifying:

| Template | Right, of 166 (60.3 or more) | Wrong (19 or fewer) | Excerpt lines, of 280 (47 or fewer) |
| --- | ---: | ---: | ---: |
| Hand-written | 67 | 14 | 37 |
| Clipper's suggestions for the same 14 | 64 | 16 | 39 |
| First instructions, by Qwen4, names alone | 48, 56, 50 | 11, 11, 12 | 26, 22, 27 |
| First instructions, by Qwen4, a few words each | 58, 56, 53 | 14, 13, 13 | 26, 17, 19 |
| First instructions, by Qwen 3.5 4B, names alone | 41, 50, 47 | 10, 11, 11 | 30, 26, 21 |
| First instructions, by Qwen 3.5 4B, a few words each | 54, 52, 53 | 14, 13, 14 | 20, 25, 19 |
| **Second instructions, by Qwen4, a few words each** | **74, 79, 69** | **15, 17, 16** | **37, 33, 32** |
| Second instructions, by Qwen4, names alone | 75, 79, 81 | 19, 21, 20 | 39, 39, 40 |
| Second instructions, by Qwen 3.5 4B, a few words each | 73, 73, 76 | 21, 16, 15 | 30, 31, 28 |

- The first instructions gave definitions that repeated the list's words, and exclusions that cut the category itself. The second ask for three to five
  ways of doing it, for no limits on who it is said to or why, and for exclusions that only name what other categories do.
- In the second list `friendl` says what I mean by it (friendship, affection or support); in the first it said something else. Without that category the
  second instructions still give 71, 74 and 64 against 62 for the hand-written template and 58, 55 and 53 for the first ones.
- The names alone are enough for the clips published right, but two of the three templates pass the bar of wrong clips by 1 and 2: the model guesses the
  meaning, and guesses it wide («help» also offers help, `friendl` is greeting someone warmly). A few words for each name take 3 or 4 wrong clips
  away, so the panel should invite me to add them without requiring them, and show each definition so I can correct it.
- The Spanish is asked for apart, from the English and at a low temperature. Qwen4's no longer has English words in it, but each template still has about
  three wrong forms or examples that say something else; the 4B's is poor.
- With the 4B classifying, its own three templates give 77, 73 and 69 against 68, and one of them publishes 82 excerpt lines where the bar is 79.

**What it does not show:** the second instructions were written after seeing the first figures, category by category, on these same clips, though without
reading any clip.

**Before building it:** the second instructions on lines of other characters. The 100 lines I read at the end can be those (D263), so the instructions may
still change after them.

**Progress (2026-12-21): built,** as Technical Architecture §38 describes, from its [audit](reports/M6.1-AUDIT-20261221.md) and sheets 207, 208 A, 209 A and 210 (D267). What changed from the points above, by the
[measurement](reports/M6.1-MEASUREMENT-20261221.md):

- **Which suggestion covers each category is a request of its own,** where the model compares them (the same, narrower, wider or another thing) and only the same is used. Told only to pick one, it took too many.
- **An order written in the text is not a category:** one line more in the list's instructions.
- **The draft can be changed in words** («junta las dos de la definitiva en una»), by a short request before the first one that is only made while there is a draft.
- **Qwen 3.5 4B** writes drafts, with only the suggestions that the text names, and does not change them in words.
- **The definitions hold on lines of other characters:** 400 lines of two series, 48 to 63 published against 55 for the hand-written template, the same category in 148 of the 152 that both publish.
- **On a copy of one of my projects,** a list of its game became a template of 23 categories, and the clips published went from 33 to 59.

#### M7.3 · The assistant looks for itself

Baseline: M6.1's code. Opens with its own audit.

**Result (2026-12-21): not built.** Its [trial](../crossvoice-clipper/reports/M7.3-TRIAL-20261221.md) did not reach the bars written before it: with read-only queries Qwen4 IQ2_M answered 35 of 60 open
questions right, where 51 were asked, and showed 14 figures that are not so. Thinking, Qwen 3.5 4B and a 27B model did not get there either. It waits, and M6.2 goes next (D269); the plan below stays for a later attempt.

**Tried again (2026-12-22): not built.** A less compressed Qwen4 did no better ([report](../crossvoice-clipper/reports/M7.3-Q4-20261222.md)). With every table, M7.4's comparison, a file by parts
and 30 looks ([report](../crossvoice-clipper/reports/M7.3-TABLES-20261222.md)), the same IQ2_M with thinking answered 49 of 64 new questions right and said 6 figures and 7 other things that are not so,
where 55 and 2 were asked; no request read more than 19,727 tokens.

**Next (D275):** after M6.2, from every table, with M6.2's loop of tool calls (D274). What it says that is not so comes down to the bars first, measured outside the program on new
questions and then through the Engine. It does not hold up the whole assistant's candidate (D263), which follows M6.2.

**D275's first part (2026-12-22): not passed, not built.** With rules for what an answer says and a second request that checks each answer against what was looked at
([report](../crossvoice-clipper/reports/M7.3-CHECK-20261222.md)), what it says that is not so came down to the bars (1 figure and 2 other things in 64 answers), but it answered 53 right
where 55 were asked and 3 questions went round in circles until the 30 looks ran out. The Engine part was not started.

**Through the Engine (2026-12-22, D276): not passed, not committed.** Built inside the Engine with M6.2's loop and both checks, and the total's bar lowered to 50,
it answered 43 of 64 new questions right, with 7 figures and 1 other thing that are not so ([report](../crossvoice-clipper/reports/M7.3-ENGINE-20261222.md)).

**Set E outside the program (2026-12-22):** with set D's harness, 48 right before Clipper's check of each sentence and 45 after it, with 4 figures that are not so: set E is
harder than set D, and what the Engine's path clearly costs is the four changes, which the first request's cards missed (the report's section 9).

**Into the candidate as a trial (D277):** below its bars, without Clipper's check of each sentence, which in both runs took out right answers and no figure that is not so;
the model's own check stays, changes still go to the first request's cards, and the panel is 222 A. I judge it by hand in the whole assistant's candidate, and it comes out
before any public release if it does not convince me.

**What it gives (D268):** I ask anything about my projects and the model works out what to look at, as it does in a chat program with tools: it reads, searches, counts and compares through Clipper, as many times as it needs, and
answers in its own words, with a card when something has to change.

**Points to start from:**

- **Today** the first request picks one of 12 topics and Clipper writes a summary for it; the second answers from that and the guide. The model cannot ask for anything else.
- **The pinned llama.cpp takes tool calls** with Qwen4's own template and no new argument (study §4.3). It refuses tools together with a grammar, so the measured choice of actions has to be measured again if it becomes a tool.
- **Two ways to let it read, to compare first:** a few general lookups (files, text said, clips by any filter, sums by any field, comparing texts, the guide), or read-only queries on views of the project's database, which
  leave out nothing that I may ask. Either way with a limit of rows and time, and nothing that can write.
- **Room:** an episode is about 3,000 tokens (estimated) and a project does not fit, so results are short, and what was read and used is left out of the next step. The least context is 4,096 tokens.
- **Time:** each step is one more request. The panel shows what it is looking at, and «Parar» keeps what there is.
- **What stays:** the panel, the cards and their permission, the check of figures, now against what it looked up, the guide and M6.1's draft. The 12 topics stay for a model that cannot do this, such as Qwen 3.5 4B if the
  measurement says so.
- **Repeated sources, the first test:** comparing the runs of five words that two files share. In a copy of my Futurama project, with 158 different episodes and films, no pair shares more than 1.0 % of the shorter one, and
  comparing them all takes 0.3 s (EXPERIMENT_LOG). What two copies of one episode share is not measured yet (since measured in the trial: 85 to 100 %).

**Before building it:** the real model with both ways of reading, outside the program, on copies of my projects: open questions that nobody wrote a topic for, of one step and of several, with their right answers worked out from
the database; how many it gets right, how long it takes and what it does when there is no answer. For the repeats, a copy of the project where I have found them, and episodes that only look alike.

**Candidate:** none of its own (D263).

**It ends with** the inherited suite and web checks passing with the new ones, the measurement inside the bars written before it, and the guide's pages in both languages (D264). For the whole assistant: I ask it whatever
comes to mind about my projects.

#### M7.4 · Repeated sources

Baseline: M6.1's code with M7.3's documents (`fa2620a`). Opens with its own audit. Comes before M6.2 (D270, which replaces D269's last point).

**What it gives:** Clipper finds the files of a project that are the same episode under another name, or hold part of another, by what is said in them, and says how much. Fuentes marks
them; the assistant answers «which sources are repeated» with Clipper's own list, and proposes on a card excluding the ones left over, with «Deshacer».

**Points to start from:**

- **The comparison of the trial** (`research/m73-lookups`, `compare`; the set-aside `TextRepeats`): runs of five words two files share, over the shorter one's runs; a run more than eight files
  share counts for none; a file with fewer than 40 runs is not compared. On copies of my projects, copies of one episode share 85–100 %, a short inside an episode 67–99 %, recaps, clip shows
  and trailers 10–53 %, other episodes 7 % at most.
- **The rule is Clipper's (D270):** fixed thresholds say «the same» or «inside», set from those figures and checked again on copies, and a fixed rule says which copy is proposed to keep. The
  model never decides it.
- **Excluding** is «Excluir del proyecto» (D235), which can be undone and keeps phrases and clips. Never removing a source.
- **What it cannot compare** is said: files not transcribed yet, and another dubbing.
- **The assistant** says Clipper's list. If its first request changes (a topic, a verb), M8's 200 requests are run again with both models.
- **Mockups** only for what no sheet shows: how Fuentes marks a repeat, and the assistant's answer with its card.

**Candidate:** none of its own (D263).

**It ends with** the inherited suite and web checks passing with the new ones, a measurement on copies of The simpsons and Rick and Mory with bars written before it (every real pair found,
none that is not, and the time), and the guide's pages in both languages (D264). For the whole assistant: I look at my repeated sources in Fuentes and ask the assistant about them.

**Progress (2026-12-22): built,** as Technical Architecture §39 describes, from its [audit](reports/M7.4-AUDIT-20261222.md) and sheets 214 A, 215 A and 216 (D271). What changed from the points above, by the
[measurement](reports/M7.4-MEASUREMENT-20261222.md):

- **The first request stays as M8 measured it.** A topic and three commands of their own moved its other answers against M8's bars with Qwen4 (a deletion nobody asked for, «resume» for «extract»),
  and the question they were for still went to «sources». Clipper tells a question or an order about repeated files by its words instead, as it tells the language.
- **An order to exclude them needs no model:** it is Clipper's card at once.
- **«Excluir del proyecto» takes a file of its own too** (D271).

#### M6.2 · Wiki pages and searches for a template

Baseline: M7.4's code (M7.3 was not built). The draft of M6.1 takes its text from one wiki page or from a search, with the internet's own permission (D257) and the rules of the
[study](reports/M6-M7-ASSISTANT-STUDY-20261221.md) (§2.4 to §2.8).

**What it gives:** the permission's three modes, apart from the actions' one; a card for each request with its site and its exact words; the sections of a page
to choose from; the list of requests with «Parar» in automatic; and «Pegar el texto» wherever a wiki does not let a program read it.

**Before building it:** each wiki's own rules read, for the list of allowed ones that comes with Clipper; one page and one search in each. Fandom refused
every read by a program, so it stays paste only unless its terms, read in a browser, say otherwise.

**Candidate:** none of its own (D263).

**It ends with** the inherited suite and web checks passing with the new ones; ten real lists tried in automatic, to see whether the words and the pages it
chooses are useful; and the documents that list Clipper's network contacts changed with it (study §2.8). For the whole assistant: I make a template from a
search, with «Preguntar cada vez» and with «Revisión automática».

**Progress (2026-12-22): built,** as Technical Architecture §40 describes, from its [audit](reports/M6.2-AUDIT-20261222.md) and the [mockups](../design/m62-wikis-20261222/README.md): the
network decision (D272) and my choices (D273). What changed from the points above:

- **«Preguntar cada vez» asks once for the template,** not for each request; then its requests go as in «Revisión automática», with the same rules, and what falls outside them asks.
- **The list of wikis** is Wikipedia in English and Spanish, seven wikis of wiki.gg checked one by one, and any other wiki of wiki.gg by its address. Their rules for programs let Clipper read
  them; Fandom's and the others' read do not.
- **The first request did not change:** a message goes to the wikis by the reason M8 already had (`internet`, `pasted list`) and its own words; of M8's 244 requests only four go there.
- **The ten real games** are written with their bars in `research/m62-wikis`. Their first run did not pass ([measurement](reports/M6.2-MEASUREMENT-20261222.md)): three of them
  never reached the wikis, and the reading missed lines written as `{{Quote|…}}`. On set B ([report](reports/M6.2-TOOLS-20261222.md)) the same model free to search and read made
  8 of 9 templates right, and Clipper's way none.
- **Rebuilt with the model's tools (D274):** it searches and reads by itself, each page whole, with Clipper's rules on every request (its list and wiki.gg, 30 requests); the
  [221 A](../design/m62-tools-20261222/README.md) card lists them. On set B it passes every bar ([measurement](reports/M6.2-REBUILT-20261222.md)).
- **Beyond the wikis (D283), 2026-12-23: built, not committed, passed on its second run.** First the wikis through their API and Wikidata, then, each time I let it, Steam's guides and other
  pages, with no key or account ([audit](reports/M6.2-WEB-AUDIT-20261223.md), [mockups](../design/m62-web-20261223/README.md): 233 A, 234 B, 235 A, 236 B). Its run
  ([measurement](reports/M6.2-D283-MEASUREMENT-20261223.md)) missed three bars: a search engine's front page read, b03's moved wiki and c07's question. After changes to
  Clipper's rules and to what the model reads, M8's first request among them, its second run passes every bar, and M8's 200 requests stay as M7.4 measured them.

#### Images with a question (D292–D295)

Opened on 2026-12-22: paste screenshots in the assistant and ask about them ([audit](reports/ASSISTANT-IMAGES-AUDIT-20261222.md),
[mockups](../design/assistant-images-20261222/README.md), 248 A). Measured outside the program ([measurement](reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md)): one image a
question passes with the model's own `zoom` (set J); several do not quite (sets K and L), and I build up to 10 as a trial. 2026-12-23: built in the Engine and both clients, not
committed. The image reader
comes with the model (250 A) and several images show as numbered thumbnails (251 A). Left: the run through the Engine on 40 new questions; my check by hand in the candidate.

#### The conversation's memory (D297)

From trying `asistente.2`. **What it gives:** the assistant remembers the whole conversation until «+» or until Clipper closes, also when the project changes and when it searches the internet, where it
is told what I wrote and what its earlier searches found, never what it said about my projects; when it does not know the game, it asks me. Technical Architecture §49.

**Acceptance:** the inherited suite and web checks; the first request's measured text unchanged with nothing before it; the [bars](../../research/d297-memory/README.md) on whole conversations,
D283's sets and M8's requests after another project's questions; and I try the Mordhau case in the candidate.

#### Files removed and excluded by the assistant (D298)

From trying `asistente.2`. **What it gives:** the assistant removes from the project, or excludes, the files I name or the ones that fit a rule about their names. Removing always asks, on a deletion
card with each file's clips and whether another copy of it stays. Excluding them asks too. An answer no longer says that it cannot do what it can, nor shows an internal id. Technical Architecture §50.

**Acceptance:** the inherited suite and web checks; the [bars](../../research/d297-memory/README.md) on its requests and conversations, measured in the same run as D297, with M8's 200 requests, set D and
the images' questions again, since what the model is told changes; and I try it in the candidate, on a copy.

#### M9 · Clipper itself, the series of my projects, and what is done by hand (D300 on)

From trying `asistente.3`. **What it gives:** the assistant knows the program it is in, answers about the series and games my projects come from with the page each fact is on, and can do whatever
I do by hand, unless there is a reason against it. What it does is protected by its card and by where each fact comes from, not by a refusal. Baseline: D299's code (`558543e`).

| Part | What is built |
| --- | --- |
| **M9.1** · Clipper itself | A sheet the program writes from what it already holds (Licencias' `third-party.json`, `model-catalog.json`, the installed state): version, each component with its version, license, what it does and whether it is ready, the graphics card, and the language model in use by the name on the screen. The code and documents of the installed version inside each installation, searched without internet, each technical answer with its files. GitHub's releases and issues, with the internet's permission. A page of the guide on how Clipper works inside and how to take part |
| **M9.2** · The series and games of my projects | Questions about their characters, actors, episodes and dubbings go to the internet route of D283, with each fact's page; what is not found is said, not filled in from memory. The answer is tied to the project when it helps (one actor with two of its characters leaves more doubtful phrases) |
| **M9.3** · The limit of looks | One setting for the internet and for my projects, each with its own count: 30, 50, 100, 200 or no limit. At the limit it asks, in both, whether to go on or answer with what it has. The guard against going round in circles stays |
| **M9.4** · New actions | Duplicating a project; writing a category's definition, seen before it is saved; my own export profiles; the Library's folder, checked before it asks; phrases from the Compositor |
| **M9.5** · Deleting clips | By hand in the Library, in both clients, and from the assistant on a red card of its own: the audio to the Recycle Bin, and extraction does not bring the clip back |
| **M9.6** · What it says of itself | In my try it said that it had prepared a red card with 182 files, and there was none. The card is made first and the text goes with it: an answer without a card cannot speak of one, in any language. Files are removed or excluded by any criterion that a query of the project can hold (length, language, state, date, no clips), not only by their names, and «esos, los quiero borrar» takes the files counted in the message before. The card, and Fuentes' own dialog, say which voice samples are lost |

**Order:** the questions, their answers and the bars first ([research](../../research/m9-clipper/README.md)); the mockups, from sheet 252; M9.1 to M9.3 and M9.6; M9.4 and M9.5; the guide, the 30 catalogs and the
architecture; a second review; and one run with the model.

**What does not change:** the first request's text, held by its hash, so M8's 200 requests and the 28 languages keep their measurement. The new orders are told apart by a short request of their own, as
D298's files are. Cutting and joining clips stays by hand: it needs the ear.

**State (2026-12-24):** every part is built in both clients, with tests, the guide and the 30 catalogs, and [measured](../../research/m9-clipper/README.md) with the real model: no answer in any run of the last version speaks of a card
that is not there. Of 50 messages nobody had seen, 46 right: removing files in other languages (3 of 6 at the first message) was below its bar, corrected in part after it. Sets E
and L miss one bar each: other things that are not so (3 and 5, where 1 and 3 were the limit). Files in Spanish and English were 6 orders of 7, just under their bar too. I accept these misses for this
version; they stay as not met. In candidate `asistente.4`, not tried by hand.

**The bar above the others:** no answer that speaks of a card, a button to press or something done when there is none. Zero, in every language measured.

**Out:** anything that is not Clipper, my projects or what they come from (recipes, the weather), and search in GitHub's code, which needs an account.

**Acceptance:** the inherited suite and web checks; both clients; a build that fails when a file that is not published gets into the package; the bars of the research folder and the inherited sets the
change touches, none of them lowered; and I try it in the candidate, the deletions on a copy.

#### The whole assistant · its candidate (D263)

Baseline: M6.2's code.

**Candidate:** one local candidate with both clients, for Windows and Linux, once the parts are built.

**Acceptance:** the inherited suite and web checks pass on its build, and I try, in both clients:

- the conversation, about how Clipper is used and about one of my projects, in Spanish with the interface in English too: whether it talks as I expect of a chat, whether an answer is too long, and
  whether what it says is so (M7.1);
- a section of the guide unfolded, «Parar» halfway, and the note when a sentence was left out (M7.1);
- a plan with «Deshacer», clips approved from a card, a deletion on a copy, and a question while it extracts (M8);
- on a copy, the files that start with a tag removed by asking for it: whether the card names the right ones, and whether what it says of their other copies is so (D298);
- a template from a list of one of my games, corrected in its rows and in words, created, and used in a project: whether the draft saves me work, and whether its Spanish reads well (M6.1);
- 100 lines with the category that the hand-written template or one written by the model gives them, mixed: whether each category is right (M6.1; the sheet is ready, apart from the repository);
- a template from a wiki, with «Preguntar cada vez» (one question) and with «Revisión automática»: whether the pages it reads are the right ones, and whether the draft saves me work (M6.2);
- my repeated sources, as Fuentes marks them and as the assistant tells them, excluding the ones left over from its card and taking one back with «Deshacer»: whether it finds what I know
  is repeated, and whether the copy it proposes to keep is the one I would keep (M7.4);
- whatever comes to mind about my projects, with no list of questions, and whether its answers can be trusted without Clipper's check of each sentence (M7.3, a trial, D277);
- asking it to duplicate a project, such as «duplícame el proyecto más antiguo»: today it is not one of its actions, so it explains the steps and opens Proyectos, and it is not told when each
  project was made, so «the oldest» may be a guess. Whether duplicating becomes an action, with each project's date among Clipper's figures, is decided then (M8, M5);
- the playhead that goes with a trimmed edge, in the Library;
- in the Library too, a click on the waveform and «Escuchar», the next «Escuchar» from the trim's start, and a click on the start edge that puts the playhead
  there without trimming (D280); a cleaned clip heard with its context and after a trim, and saved: whether it sounds as the saved clip and whether the
  save still makes me wait (D281);
- Voces in my «The simpsons» project (D278, D279): whether «Muestras por asignar» now brings the characters I am missing instead of the ones I
  have, whether a voice I said «No» to still comes back, a voice I keep turning down named from «Por confirmar» and taken back with «Deshacer»,
  and whether its phrases are one voice when I hear them;
- the Library ordered by a click on a header, on one of my large projects, in both clients: whether each column orders as I expect, whether «Aprobar y siguiente» goes
  where I expect while it is ordered, and whether the order is still there when I open the project again (227 A).

### The Library ordered by a header (227 A)

Baseline: M6.2's code, carried onto the Library's player (`a431f6d`). Not a part of the assistant, but in its candidate (D263).

**Scope:** a click on the header of Clip, Personaje, Categoría or Estado orders the Library's table by it, from A to Z, then from Z to A, then back to «Más recientes
primero», in both clients, from the [mockups](../design/library-order-20261222/README.md) (D282). Each project keeps its order. The clients order the
clips they already hold; the Engine only keeps the column and its direction.

**Acceptance:** the inherited suite and web checks pass; a Library of 70,000 clips is ordered by each column without the table waiting, in both clients; I try it in the
candidate.

### V1–V3 · Clipper in a vertical or narrow window

Baseline: `ad0c41d` (227 A, D282), with the [audit](reports/VERTICAL-WINDOW-AUDIT-20261223.md) and the
[mockups](../design/vertical-window-20261223/README.md) (D284, D285). Not a part of the assistant, but in its
candidate (D263). Each slice in both clients.

**V1 · The window and the shell.** The window's minimum of 720 × 600; the Desktop's window remembered and maximized when 1600 × 900 does not
fit; the sidebar at 180, 156 or a bar of icons; the margins; the footer; the project's header and its tabs with «Más»; the web page that
scrolls sideways below its minimum; the assistant beside a page only while the page keeps its own minimum; the `--narrow` checks. Built.

**V2 · The three screens I showed.** The Library (240 A with B), Voces and Exportación (244 B, 245 B), and «Colocación» for the pages with
two panels; in a window too low for a page, the project's page scrolls as a whole. Built.

**V3 · Everything else.** The global pages, the first start, the other project tabs and their states (243, 246), every dialog and the
assistant's parts (247). Built.

**Acceptance:** the inherited suite and web checks pass; at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600, in Spanish and English, the
slice's screens have nothing cut in either client (V1: the shell; V2: also the Library, Voces and Exportación; V3: every screen and
dialog); I try it on my vertical monitor in the candidate.

### I1–I5 · Overlay's languages

Clipper in the 30 languages CrossVoice Overlay ships, the assistant's answers included (D286), from the
[audit](reports/LANGUAGES-AUDIT-20261222.md). Translations are made and disclosed as D287 says; the guide and the assistant follow
D288, the exports D289. Each slice has its candidate and is closed before the next.

| Slice | Content | Depends on |
| --- | --- | --- |
| **I1 · The foundation and one pilot language** | The 30-language roster with its flags; the setting, the first start's choice from Windows' and the browser's preferred languages, and a searchable selector in both clients (mockups first); plural forms per language, the presentation culture without changing the thread's, the Gregorian calendar, collation and folding by script, the CSV's separator per culture; each window's language and the fonts per script, checked on the Kubuntu PC; the catalog tooling (a context per key, the record per entry, export, apply and the catalog check, web catalogs loaded per language); one Latin-script language whole as the pilot | The current tree; not the assistant's files |
| **I2 · The other left-to-right languages** | The other 26 (all but Arabic), the installer's and the Linux scripts' texts, the built-in templates and suggestions shown in them, export names in their own scripts, layout checked per language | I1 |
| **I3 · Right to left** | Arabic in both clients, with its mockups | I2 |
| **I4 · The assistant and the clips** | Language detection among 30, the answer lines, Clipper's words from the catalogs, the sentence check per script, the guide answered from Spanish and English, the language action with 30 values, the clips' translation into any language; M8, the answer's language, a conversation set and the clips' translation measured per language and per model | I2; the whole assistant's candidate right to me (D263) |
| **I5 · The guide in a first group** | Only if I choose it later | I4 |

**Acceptance of each:** the inherited suite and web checks pass with the new ones; every screen drawn off screen in every language the slice adds,
with no text cut; I try the candidate in a language I read and look at one I do not (Japanese, and a long-word language); for I4, each language's
bars, written before its run.

**Progress (2026-12-22):** the [audit](reports/LANGUAGES-AUDIT-20261222.md); I chose its preferred options (D286, D287,
D288, D289). From I1's [mockups](../design/i1-languages-20261222/README.md) I chose 229 A and
230 A, with German as the pilot (D290); I1 is built and German translated, in candidate `i1`, to try. I4's code is written ahead
on the same tree (Technical Architecture §45), then with nothing measured: the assistant answers in the language chosen for Clipper and in any one asked
for in the chat. **2026-12-23:** I2 and I3 are written on the same tree (§46, §47): the other 27 catalogs, Arabic's included, the built-in templates and
suggestions, the installer and the Linux scripts in every language, and Arabic drawn right to left in both clients, without mockups of its own,
mirrored as Overlay mirrors itself (D291). The candidate is built once, with every pending slice (I1 to I4). I4 is measured in the 28 languages with both
models ([report](reports/I4-MEASUREMENT-20261223.md)): Qwen4 acts in them as in Spanish and English, the 4B does not. What each model does in each
language is decided and built (D296): Qwen4 answers in the message's language, the 4B in Spanish and English only.
