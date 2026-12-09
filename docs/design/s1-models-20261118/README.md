# S1 · Model hosting and provisioning mockups (2026-11-18)

Slice S1 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). These are the screens that S1
needs: the global Models page, the first-start model step and the typed problems of this
slice. They evolve the chosen SD screens 09 A (Models page) and 09 B (first-start
download), which coexist (D56), and they use the settled
[visual system](../visual-system/VISUAL-SYSTEM.md), the components chosen in S0
([s0.css](../s0-foundation-20261118/s0.css), D58) and the built S0 candidate as the baseline
(D59, D60) (D52, D53).

**State:** drawn on 2026-11-18; I went with 21 A, 22 B and 23 A (D65).

**After D63 and D64:** the first-start download also has to provision option B's Python
inference environment (about 3.5 GB to download, up to 8 GB on disk) besides the models, and
the «no compatible GPU» message names NVIDIA only. The chosen screens are redrawn with
that line, the final sizes and that message before they are built.

**Redrawn on 2026-11-18 (D63–D66):** 21 A, 22 B with B2, 23 A1 and A2, and the active model
states sheet that goes with 21 A. They now show:

- the «Motor de los modelos» (option B's engine, D63);
- the sizes from the model catalog;
- Qwen 3.5 4B's measured GPU memory;
- the behavior confirmed in D66.

The screens I did not keep (21 B, 21 C, 22 A, 22 C, 23 B1, 23 B2) keep the data they
were proposed with.

## What S1 has to show

- A guided first-start download that shows each model's size and GPU memory and verifies
  every file (D38).
- One global model library with one active LLM for every project (D11), chosen from the
  recommended list that starts with Qwen 3.5 (D44). Changing it keeps pending clips and
  marks them with their model (D22).
- The audio models (transcription, voice recognition, special sounds) are fixed by the
  Clipper version; the user does not pick them (D44).
- Typed errors in the S0 pattern: a banner for a condition that blocks the page, the
  error at the action, and the details in the diagnostics window (D58).
- GPU language for the supported cards: NVIDIA GeForce RTX 3070 or newer (D62, D64). AMD
  comes in a later version, and Intel is out of scope.

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is in Spanish, my language. S1 adds the new keys to the Spanish and
  English catalogs (D10).
- **The data is illustrative.** Sizes, GPU memory, times, paths, the version and the error
  codes are examples. Final sizes and GPU memory depend on the hosting decision S1 is still
  measuring (D42) and on the files that decision picks; the recommended list is maintained
  data (D38) whose content comes from that measurement. 09 A showed 2,4 GB for Qwen; these
  mockups use 2,6 GB. GPU memory is shown for the LLM only, since the audio models' figure
  is not known before the measurement.
- Numbers agree across screens: the first start downloads 1,6 + 0,1 + 0,4 + 2,6 = 4,7 GB;
  disk C: has 812 GB free; the moments drawn are 42 % (2,0 GB), 57 % (2,7 GB) and, in
  the problems, 60 % (2,8 GB). The GPU is «NVIDIA GeForce RTX 5090 · 32 GB».
- **Sizes in the redrawn screens.** These come from the model catalog (download sizes):
  - engine 3,7 GB;
  - transcription 1,6 GB;
  - voice recognition 0,1 GB;
  - special sounds 0,4 GB;
  - Qwen 3.5 4B 2,6 GB.

  That is 8,4 GB to download and about 13 GB on disk once installed. Qwen 3.5 4B uses
  ≈ 3,3 GB of GPU memory, as measured in S1. The moments drawn are 49 % (4,1 GB, 22 B),
  57 % (4,8 GB, 22 B2) and 77 % (6,5 GB kept, 23 A1).

  The figures above (4,7 GB, ≈ 4,8 GB) belong to the screens I did not keep. Paths,
  times, the version and the error codes stay illustrative.
- The shell is the built S0 candidate with the D59 corrections: the version next to the
  name in the caption (0.2.0 here), and grey navigation entries for what is not built yet.
  S1 enables «Modelos»; «Categorías», «Exportación» and «Informes» stay grey until S2, S8
  and S10.
- Numbering continues S0's 11–18. Components the earlier mockups did not need are in
  [s1.css](s1.css): the caption version, a navigation entry with download progress, the
  import tile, grouped table rows, inline messages and the sheet pages. After the choice,
  the chosen ones move into `clipper.css` and `VISUAL-SYSTEM.md`.
- Three PNGs are sheets, like S0's screen 18: the active model's states (21) and the five
  problems of each alternative (23).

**First-start step count.** S0's first start is one panel (11 A) that says «PASO 1 DE 3»
with three segments, inherited from 09 B. No decision or roadmap item defines a third
step, so S1 makes the first start two steps: the model step is «PASO 2 DE 2». S1 then
changes S0's step 1 to «PASO 1 DE 2» with two segments, and its note «La descarga de
modelos llegará en una próxima versión» to «Después: descarga de modelos», as in mockup
11 A.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 21 | Models page (global) | [Cards](png/21-modelos-A-tarjetas.png) | [List and detail](png/21-modelos-B-lista-y-detalle.png) | [Grouped rows](png/21-modelos-C-filas.png) | **A** (D65), redrawn |
| 21 | Active model states, for any alternative | [Four states](png/21-modelos-estados-del-modelo-activo.png) | — | — | Reference, redrawn with 21 A |
| 22 | First-start model step | [Continue waits](png/22-descarga-A-espera.png) | [Continue at once](png/22-descarga-B-segundo-plano.png), then [projects while it downloads](png/22-descarga-B2-proyectos-mientras-descarga.png) | [One total progress card](png/22-descarga-C-progreso-total.png) | **B** (D65), redrawn |
| 23 | Problems | [Page banner and row state](png/23-problemas-A1-aviso-y-estado.png), with [the five cases](png/23-problemas-A2-los-cinco-casos.png) | [In place, no banners](png/23-problemas-B1-en-la-fila.png), with [the five cases](png/23-problemas-B2-los-cinco-casos.png) | — | **A** (D65), redrawn |

The links point at the current PNGs. The redrawn screens replace their earlier versions
in place. The versions I chose from are in commit `c55ed40`.

## Alternatives

### 21 Models page (global)

Common to the three: the active LLM and its memory state with «Liberar memoria»; Qwen 3.5
4B recommended and Gemma 4 12B QAT marked heavier, each with file size and approximate GPU
memory; the three audio models as one group with their verified state; and the model
folder (`%LOCALAPPDATA%\CrossVoiceClipper\Modelos`, under S0's application storage) with
«Abrir en el Explorador». An LLM's action goes Descargar → Descargando n % (Pausar,
Cancelar) → Usar → Activo.

- **A · Cards.** 09 A evolved: the active model strip on top, the LLMs as cards with
  the download progress inside the card, a dashed «Importar modelo…» tile, the audio
  models as three verified tiles, and a storage strip at the bottom. Drawn loaded, with
  Gemma downloading. It is the only alternative with import.
- **B · List and detail.** The projects page pattern (01 B): one table with every model,
  grouped into the LLM and the audio models, and a side panel with the selected model's
  detail, its memory state and the storage. Drawn while the active model loads. Every
  model, audio included, can be inspected in the same way.
- **C · Grouped rows.** The Settings pattern (15 B). The LLM choice is a radio group:
  choosing a model that is not downloaded offers «Descargar y usar», and it becomes the
  active model when its download is verified. The audio models are one row with
  «Comprobar de nuevo», which verifies the files again. Drawn not loaded. The plainest
  page, with the least detail.

**21 A as redrawn (D63, D66):**

- the active strip shows «3,3 GB de 32 GB»;
- the recommended list holds only Qwen 3.5 4B, with ≈ 3,3 GB of GPU memory;
- Gemma 4 12B QAT appears as an example of an imported model: «No probado por CrossVoice»,
  its folder on the PC, 6,5 GB, ≈ 9,5 GB of GPU memory, and «Usar» and «Quitar»;
- the «Importar modelo…» tile stays;
- the audio group is now «Incluido con esta versión de Clipper», with the engine (3,7 GB)
  as a fourth verified tile. The tiles show download sizes, and the group says so;
- the storage strip reads «Ocupan ≈ 13 GB».

That figure leaves out the imported file, which assumes import uses the file where it is.
If the implementation copies it into the model folder, the figure grows by 6,5 GB and
«Quitar» also frees that space (D66).

**Active model states** (sheet). The four states of the active LLM, drawn with A's strip;
B shows them in its side panel and C in its «En la tarjeta gráfica» row:

- not loaded, with «Cargar ahora»;
- loading, with progress and «Cancelar»;
- loaded, with the GPU memory used and «Liberar memoria»;
- failed, which is the error at the action: why it failed, «Usar Qwen 3.5 4B» and
  «Reintentar».

As redrawn: loading reads «2,1 de 3,3 GB» and loaded «3,3 GB de 32 GB». The failed model is
«Gemma 4 12B QAT · importado». The sheet's lead cites D66 for when the model loads.

### 22 First-start model step

Common to the three: the GPU line («NVIDIA GeForce RTX 5090 · 32 GB · compatible»), the
total size and the free space; each file is verified after download (for example by
SHA-256, architecture §2.9); a download resumes where it stopped after a lost connection
or a restart of Clipper. The LLM is the recommended one, with no choice at first start, as
in 09 B; it can be changed later in Models.

- **A · Continue waits.** Every model with size, progress and verification. «Continuar»
  activates when the four models are verified. After the first start Clipper is
  complete, at the cost of waiting for 4,7 GB.
- **B · Continue at once.** The same list, with «Continuar» available from the start and
  a note that the download continues. Afterwards (B2) the download shows in the «Modelos»
  navigation entry (percentage and a thin bar, with a tooltip) and in the footer status.
  The projects page explains that projects can be created now and that extraction needs
  the models. Implications: the Host keeps downloading while the user works; closing
  Clipper pauses the download and the next start resumes it; a later slice (S4/S5) must
  explain or block extraction while a model is missing.
- **C · One total progress card.** One bar for the whole download, a one-line summary per
  model and «Ver detalle» to expand A's table. The lightest look. Drawn with A's rule; it
  can take B's.

**22 B as redrawn (D63):**

- the first row is «Motor de los modelos» (3,7 GB), «Ejecuta los modelos en tu tarjeta
  gráfica · se instala una vez»;
- the first column is headed «Descarga», since the engine is not a model;
- the subtitle names the engine and the models;
- the totals read «Descarga 8,4 GB · ocupa ≈ 13 GB · Disco C: · 812 GB libres»;
- the moment drawn has the engine verified and transcription at 25 %: 4,1 of 8,4 GB, 49 %;
- Qwen's row says it uses ≈ 3,3 GB of GPU memory.

B2 is a later moment: transcription at 1,1 of 1,6 GB. The «Modelos» entry shows 57 %, and
its tooltip reads «4,8 de 8,4 GB».

### 23 Problems

The five typed errors of this slice, each also written to diagnostics with its code and
technical details (D58). The codes are illustrative.

| Problem | Meaning and recovery |
| --- | --- |
| Not enough disk space | Checked before downloading: how much is needed and how much is free; «Reintentar» after freeing space. Nothing is downloaded. |
| Connection lost | The download pauses and retries by itself (every 20 s, a proposal); it resumes where it stopped, never from zero. «Reintentar ahora» skips the wait. |
| Verification failed | The file does not match the published one; it is deleted, and «Reintentar» downloads it again. |
| No compatible GPU | Clipper processes on the GPU only (D61), so this blocks extraction: «Clipper necesita una tarjeta gráfica compatible», naming the floor (an NVIDIA GeForce RTX 3070 or newer, D62, D64) and advising a driver update for a card that qualifies. The example uses Windows' basic display adapter. This case was redrawn on 2026-11-18: before D61 it said Clipper would work on the processor, and before D64 it also named AMD and Intel. |
| The LLM cannot load | Not enough free GPU memory (for example while a game runs). It suggests the lighter recommended model and offers «Reintentar». Pending clips are untouched. |

The in-context pages (A1, B1) show the same moment of the first start: special sounds
failed its check and the connection dropped while Qwen downloaded. The sheets (A2, B2)
show the five cases; their Models page fragments use 21 A, and their diagnostics excerpt
gathers the five cases for illustration (4 and 5 would not happen together on one PC).
Screen 23 applies to whichever 21 and 22 I choose.

- **A · Page banner and row state.** S0's 16 A rule. What affects the whole download or
  Clipper (space, connection, acceleration) is a banner at the top of the page: red if it
  blocks, yellow if Clipper keeps working. What affects one model (verification, loading)
  changes that row's or strip's state, with a one-line reason and its action.
- **B · In place, no banners.** Each problem is explained right under what it affects: the
  free-space figure, the GPU line, the downloading row or the model's card, with its
  actions. Nothing to look for and more text on the page. For conditions that affect the
  whole page, it departs from 16 A's banner rule.

**23 A as redrawn (D63–D66):**

- **A1** is drawn on 22 B's step, with the engine row and the catalog sizes. The engine,
  transcription and voices are verified, special sounds failed, and Qwen stopped at 1,1 of
  2,6 GB, which keeps 6,5 of 8,4 GB (77 %).
- **«Continuar» in A1** is now available, following 22 B's rule: the download resumes in the
  background when the connection returns.
- **Case 1 in A2** reads «Clipper necesita ≈ 13 GB una vez instalado y quedan 3,1 GB
  libres. Libera al menos 10 GB y pulsa Reintentar.» Its sample row is the engine.
- **Case 5 in A2** names the failing model «Gemma 4 12B QAT · importado» and gives the
  recommended model's ≈ 3,3 GB.
- **The diagnostics excerpt** words the disk-space event as «No hay espacio en C: para el
  motor y los modelos».
- **Case 4** keeps the NVIDIA-only message (D64).

## Open questions

All closed: question 2 by D65 (22 B), question 7 because 21 C was dropped, and questions
1 and 3 to 6 by D66 (import in S1; the LLM loads on demand and stays loaded until released or
Clipper closes; a fixed model folder; an inactive LLM can be removed; the recommended list
starts with Qwen 3.5 4B only).

1. **Import.** Is «Importar modelo…» (use an LLM file already on the PC, 09 A) in S1? Only
   21 A draws it; B and C can take it as one more row. An imported model would be marked
   untested and could not be verified against a published file.
2. **Continue and the download.** Does «Continuar» wait for the four models (22 A, C) or
   is it available at once with the download in the background (22 B)?
3. **When the LLM loads.** The mockups assume it loads when an extraction starts (or with
   «Cargar ahora») and stays loaded until «Liberar memoria» or until Clipper closes. Other
   options: load when Clipper starts, or release it after each extraction.
4. **Model folder.** Fixed under the application data (drawn), or changeable like the
   library folder, which helps with a small C: drive? Changing it would need a move dialog
   like 15 C.
5. **Removing an LLM.** Should a downloaded LLM that is not active be removable to recover
   space (6,5 GB for Gemma)? Not drawn.
6. **The alternative LLM.** The mockups list Gemma 4 12B QAT as the heavier alternative
   (09 A also had GLM 4.7 Flash, 22,9 GB). The actual list comes from S1's measurement.
7. **«Comprobar de nuevo».** Keep the action that verifies the audio models again (21 C
   only)?

## Rebuilding

From this folder, on Windows with Python 3 and Microsoft Edge:

```powershell
python -I build.py
```

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\render.ps1
```

`build.py` writes `html/`, and `render.ps1` renders each page to `png/` with headless
Edge. `render.ps1 -Only '23-*'` renders a subset.
