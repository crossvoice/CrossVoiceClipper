# S5 · Speech and special-sound extraction mockups (2026-11-19)

Slice S5 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). These are the screens S5 needs: the
project's Extraction tab and the read-only Library where its clips are heard. They evolve the approved SD
screens 05 B (extraction stages) and 07 A (library table) (D55) on the built S4 candidate (D95), in the
settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-11-19; I went with 61 A and 62 A and settled the twelve points of
proposed behavior (D105). Choosing 62 A, I also wanted the prototype's direct editing in the Library: it
comes in S7 inside 62 A, and the separate «Revisión» tab goes (D106), so the built shell drops the grey
«Revisión» tab these mockups still show.

## What S5 has to show

- One extraction queue per project, started by the user with «Extraer» and then taking later prepared
  sources by itself (D40, D98), with pause, resume and cancel.
- Speech clips classified by the local LLM (D101, D104) and special-sound clips from the sound detection
  (D96, D102), published by themselves only when safe; doubtful ones pending, with their reason (D24).
- Noise reduction of noisy clips and «con ruido» phrases (D99, D103), translation into the interface
  language afterwards (D32).
- The read-only Library with published and pending clips, to listen to them (D97).
- Typed errors in the S0 pattern: a banner for a page condition, the error at the action (D58).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language. S5 adds its keys to both catalogs (D10).
- **The data is illustrative.** Mandalorian (Game communication, 18 categories) has the watched folder
  «Temporada 1»: eight episodes prepared and S01E09 just added. Mando, Greef Karga and Cara Dune are
  recognized; Kuiil has no references. Lines, translations, times and counts are invented.
- The shell is the S4 candidate as S5 would leave it (version 0.6.0 here): «Extracción» and «Biblioteca»
  are enabled; «Revisión» stays grey until S7 and «Exportación» until S8.
- Numbering continues S4's 51–54. New components are in [s5.css](s5.css); the chosen ones move into
  `clipper.css` and `VISUAL-SYSTEM.md` after the choice. `build.py` writes the HTML and `render.ps1`
  the PNGs.
- Shared PNGs apply to both alternatives of their screen: the Extraction tab before the first «Extraer»,
  its sheet of states, and a clip's detail in the Library.

## Screens

| # | Screen | A | B | Shared | Choice |
| --- | --- | --- | --- | --- | --- |
| 61 | Extraction tab | [Stages per source](png/61-extraccion-A-etapas.png) | [Queue and the latest clips](png/61-extraccion-B-cola-clips.png) | [Before «Extraer»](png/61-extraccion-antes-comun.png) · [States](png/61-extraccion-hoja-estados.png) | **A** |
| 62 | Library, read-only (D97) | [Table with the clip's detail](png/62-biblioteca-A-tabla.png) | [By character and category](png/62-biblioteca-B-personaje-categoria.png) | [A clip's detail](png/62-biblioteca-detalle-comun.png) | **A** |

## Alternatives

### 61 Extraction tab

- **Shared · before «Extraer».** What will be extracted: the prepared sources (and those still
  preparing, which will join), the recognized characters (a character without references gives no clips),
  the active categories and whether noise reduction is on, an estimate of the time, and «Extraer». On the
  right, each character's learning meter from Voces (D93), since a well-learned voice publishes more
  clips by itself.
- **A · Stages per source.** SD 05 B refined: four totals (sources extracted, published by themselves,
  pending, time left) and one row per source with its stages Preparar, Clasificar, Limpiar ruido and
  Publicar, each a line that fills; the right of the row says what came out. Translation happens after,
  without a stage of its own.
- **B · Queue and the latest clips.** The same totals; a compact queue on the left (each source with its
  published and pending counts, the current one with its progress and which voices it is classifying)
  and, on the right, the latest clips as they come out, each playable with its character, category,
  translation and state, and the reason when pending. «Ver todos en la Biblioteca» opens the Library.
- **Sheet (both):** no character recognized yet; paused; cancelling; loading the language model; a
  source that fails, with «Reintentar»; a new source that joins by itself; finished; another project open
  (D40); no compatible graphics card (D61).

### 62 Library (read-only, D97)

- **A · Table with the detail.** SD 07 A without its export panel (S8): a filter by state (all,
  published, pending, with counts), character, category and kind (phrases, special sounds), and a table
  of clips with their text and translation, character, category, source and time, duration and state
  with its reason. The selected clip's detail sits on the right.
- **B · By character and category.** Characters on the left with their counts; on the right, the chosen
  character's categories, each with its clips as cards. It is the shape of a `.cvo` export: each category
  a command, its clips the variants (D23).
- **Shared · a clip's detail.** Its audio, text and translation, character, category, source and times,
  duration, and who classified it (the LLM) or detected it (the sound model); its state, and «Cómo se
  decidió»: voice, category, edges and noise, each passed or doubtful. «Aprobar, corregir o recortar
  llegará con Revisión» (S7).

## Proposed behavior

1. **«Extraer» (D98).** Enabled when at least one source is prepared and one character is recognized.
   It queues every prepared source of the project in the Sources order; a source that finishes preparing
   later joins by itself. Only the open project is processed (D40): opening another project pauses it,
   and it goes on by itself when the project is opened again.
2. **Pause, resume, cancel.** Pausing finishes the current step's batch and keeps everything done;
   resuming goes on where it stopped. Cancelling keeps the finished sources' clips, leaves the running
   source unextracted, and stops new sources from joining until «Extraer» is pressed again.
3. **Each source, once.** A source is extracted once. Later changes in Voces do not redo its clips by
   themselves; «Volver a extraer» in its menu replaces its pending clips and keeps the published ones.
   Changing a source's range or language, or preparing it again, extracts it again the same way.
4. **What becomes a clip.** Phrases of recognized characters (or of a source answered as one voice, D85),
   classified by the LLM against the project's active categories with English texts (D101, D104), an
   explicit «none» and a verification pass; the LLM may take a span inside a phrase or join a phrase
   with the next one when it is cut (the prototype's contract). Special sounds come from preparation's
   detection where no words were heard, mapped to the categories of their group (D96, D102). A phrase
   nobody holds gives no clip.
5. **Published or pending (D24, D102).** A clip publishes by itself when its character is recognized (or
   answered), its category passed the verification, its edges are clean, the transcription is confident,
   it is within the duration limit (D19), and any noise was cleaned with its voice still recognized
   (D99). Otherwise it is pending with its reason. A special sound publishes by itself only from a source
   answered as one voice and for laughter or screams.
6. **Noise (D99, D103).** With noise reduction on for the project, MossFormer2 cleans the clips with
   music or noise behind and those of phrases marked «con ruido»; the clean master replaces the noisy cut,
   and the detail says «Ruido de fondo limpiado».
7. **Masters (D20).** Each clip is a 48 kHz mono WAV in the project's folder in the library, with an
   internal name; the export name of D26 is given in S8. Masters never change after extraction in S5.
8. **Translation (D32).** After a clip is published or left pending, its text is translated into the
   interface language in the background; a failed translation leaves the original text and never stops
   the queue.
9. **Catalog data (D22, D48).** Each clip keeps its source, start and end, duration, text and
   translation, character, category, state and reason, the model that classified or detected it, whether
   it was cleaned, its date and its master's SHA-256.
10. **Categories.** A category switched off in the project is not used from then on; its existing clips
    stay. Retiring a removed category's clips and reclassifying a redefined one's pending clips come with
    S7 (D70, D83).
11. **The Library.** Read-only: it plays each master and filters by state, character, category and kind;
    it updates while the queue runs. Approving, rejecting and editing come with Revisión (S7).
12. **GPU memory.** The language model loads when the queue reaches classification and is released when
    it pauses or ends; the audio models run one at a time, as in S4.
