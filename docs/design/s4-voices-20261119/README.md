# S4 · Preparation and voices mockups (2026-11-19)

Slice S4 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). These are the screens S4 needs:
the project's Voices tab, the single-voice question, preparation in the Sources tab and the choice
of graphics card. They evolve the chosen SD screen 04 A (D55) on the built S3 candidate (D84), in
the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-11-19; I went with 51 A, 52 A, 53 A and 54 B, and settled the
proposed behavior (D87).

## What S4 has to show

- Preparation of every ready source in the background: transcription, a voice fingerprint per
  phrase and sample selection, with the hosting chosen in S1 (D63).
- Voices per project (D13), each with its own recognition threshold (D15), confirmed from samples.
  Only human-confirmed samples become references.
- The single-voice question inside the Voices tab (D85).
- Confirmed voices that serve every source of the project, with a source asking only when much of
  its speech is not recognized (D86).
- The roadmap's S4 technical items: the inference process's supervision and restart, and an explicit
  graphics-card choice on PCs with more than one compatible card.
- Typed errors in the S0 pattern: a banner for a page condition, the error at the action (D58).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language. S4 adds its keys to both catalogs (D10).
- **The data is illustrative.** Mandalorian has the watched folder «Temporada 1» with nine
  episodes; Mando and Greef Karga are confirmed, Cara Dune is being confirmed and Kuiil was just
  added. Squire Boy has one YouTube link where a single voice speaks. Lines, times and counts are
  invented.
- The shell is the S3 candidate as S4 would leave it (version 0.5.0 here): the «Voces» tab is
  enabled; «Extracción» to «Biblioteca» stay grey until S5–S7.
- Numbering continues S3's 41–43. New components are in [s4.css](s4.css); the chosen ones move
  into `clipper.css` and `VISUAL-SYSTEM.md` after the choice.
- Two PNGs are shared by both alternatives of screen 51: a character's detail with its threshold,
  and a sheet of states.

## Screens

| # | Screen | A | B | Shared | Choice |
| --- | --- | --- | --- | --- | --- |
| 51 | Voices tab | [Characters and samples to assign](png/51-voces-A-personajes-muestras.png) | [Voices Clipper hears, to name](png/51-voces-B-voces-que-oye.png) | [A character and its threshold](png/51-voces-personaje-comun.png) · [States](png/51-voces-hoja-estados.png) | **A** |
| 52 | Single-voice question (D85) | [Card in Voces](png/52-una-voz-A-en-voces.png) | [Panel next to the source in Fuentes](png/52-una-voz-B-en-fuentes.png) | — | **A** |
| 53 | Preparation in Fuentes | [Stage per row, with the voices heard](png/53-preparacion-A-por-fila.png) | [Progress strip above the table](png/53-preparacion-B-franja.png) | — | **A** |
| 54 | Graphics card (more than one compatible) | [In Ajustes, Procesado](png/54-tarjeta-A-ajustes.png) | [On the Models page](png/54-tarjeta-B-modelos.png) | — | **B** |

## Alternatives

### 51 Voices tab

- **A · Characters and samples.** SD's 04 A refined. The characters on the left, each with its
  references, strictness and state; below them, «Muestras por asignar» and any source with speech
  nobody recognizes. The pool shows varied phrases from the prepared sources, each with «¿Quién
  habla?» and one chip per character, «+ Otro personaje», «No es de la lista» and «Varias voces o no
  se entiende». It is the prototype's flow with its 24 varied samples, one phrase at a time.
- **B · Voices Clipper hears.** Clipper groups the phrases whose voices are alike and lists the
  groups as «Voz 1», «Voz 2»… with how long they are heard. A group shows six samples; the user says
  who it is (an existing character or a new one), marks which samples really are that voice, and
  confirms them. «No me interesa esta voz» leaves a group out; «Son varias voces» splits it. Faster
  with many characters; the groups are only a starting point, since each sample is still confirmed.
- **Shared · a character.** Its references (confirmed by the user, with «Quitar»), suggestions
  that look like it («Muy parecida»), which count only once confirmed, «Buscar más muestras», and the
  strictness on the five-step scale of Settings with «Personalizar». A live count says how many
  phrases of the whole project that strictness recognizes and how many would go to review.
- **Sheet (both):** preparing; audio models missing; the audio engine closing and reopened; a new
  source with speech nobody recognizes (D86; removed by D90); a character with too few references; a single-voice
  source already answered (D85); removing a character; a repeated name; several voices together.

### 52 Single-voice question (D85)

- **A · Card in Voces.** The source appears under «Por confirmar» and the card asks, after three
  samples, «¿Todo el audio de esta fuente es de…?», with the character's name (a new one, or a list
  when the project has characters), «Sí, todo es de X» and «No, hay más voces».
- **B · Panel in Fuentes.** The same card opens next to the source in the Sources table, whose
  state says «Una sola voz · ¿de quién?».

### 53 Preparation in Fuentes

- **A · Per row.** The state column becomes «Preparación»: queued, transcribing with its
  percentage, prepared. A new column says which characters are heard in each file and how much
  speech nobody recognizes.
- **B · Strip.** A strip above the table counts the files being prepared, with the current file,
  its stage and the time left; the rows keep the S3 columns with a shorter state, including «Voz
  sin reconocer».

### 54 Graphics card

- **A · Ajustes.** A «Tarjeta gráfica» row first in «Procesado».
- **B · Modelos.** The card's name in the Models page's active strip becomes a list.
- Both appear only with more than one compatible card; with one, nothing changes. An incompatible
  card (the integrated AMD Radeon) is not offered, and the list says why.

## Proposed behavior

1. **Preparation on its own.** A file starts preparing as soon as it is ready (S3), for the open
   project only (D40), one file at a time, after its copy. Preparing is transcribing with word times
   (large-v3-turbo with its VAD, in the source's language), splitting into phrases of 0.12–10 s, and
   taking one voice fingerprint (ECAPA) per phrase. It is done once per file: its identity is the
   audio, the model revision and the settings that change the result, so moving the library or
   renaming a file never prepares it again.
2. **Range.** A file with a range (S3) prepares only its range. Changing the range prepares that
   file again; references inside the old range stay.
3. **Samples.** Up to 24 varied samples per source, 0.6–7 s, taken from every voice group and spread
   over the file, without mixed voices; «Otras 10» brings more. The measurement on fixtures, running
   now, checks that every voice of a mixed source shows up among them.
4. **Confirming.** Only samples the user confirms become references. «No es de la lista» and
   «Varias voces» are kept too: the first teaches what not to confuse, the second counts for nobody.
   A reference can be removed.
5. **Enough references.** A character is recognized from 3 references (the prototype asked 2); 8 to
   12 varied ones work better. «Buscar más muestras» proposes phrases from every source that look
   like the character, as suggestions only. The measurement may change the number 3.
6. **One voice (D85).** A source asks the question when one voice group holds nearly all its speech
   (the share is set by the measurement). «Sí» attributes the whole source by human confirmation,
   without references; «Cambiar la respuesta» undoes it. Another single-voice source asks again.
7. **Recognition across the project (D86).** Every phrase of every source is compared with the
   project's references: it is a character's when it resembles that character's references at
   least as much as the strictness asks and stands out from the next character by the margin;
   otherwise it is unrecognized. A source asks only when a large part of its speech (proposed: more
   than a quarter) matches no character. Confirming or removing a reference recomputes this from the
   stored fingerprints, without running a model. *Later: [D90](../../crossvoice-clipper/DECISIONS.md)
   removed the source that asks; the check happens in the character's page.*
8. **Strictness per voice (D15).** It starts at Settings' value and is changed on the character, on
   the five-step scale or with «Personalizar». The live count is computed from the stored
   fingerprints.
9. **Characters.** Names are unique in the project, since they name the exported files. Removing a
   character asks first; its references go back to «Muestras por asignar» and its «todo es de X»
   answers are undone. Removing a source removes the references taken from it.
10. **Graphics card.** With more than one compatible NVIDIA card, the user chooses which one Clipper
    uses; the choice applies to the audio engine and the language model. With one, nothing is shown.
11. **The audio engine.** If the inference process dies, Clipper starts it again and prepares that
    file once more; a second failure on the same file leaves it «No se pudo preparar» with
    «Reintentar», and the other files go on. Models load one stage at a time and are released when
    preparation pauses, so they never wait in GPU memory.
12. **Retention.** Transcripts, phrases and fingerprints live in the project's database and go with
    their source. Samples are cut from the project's audio copy when they are played; no audio files
    are added.

## The built candidate

Rendered off screen by `tools/ui-render --s4` from the S4 candidate's real views and a real Host in
the same process, with fake media, language detection, preparation and graphics cards: no model was
run, so the lines, voices and numbers are invented, like the mockups'. The states were reached by the
real Engine from those fakes: S01E03 fails twice, S01E05 holds at 38 % of its transcription, the
characters' samples were confirmed through the API, and the run then drives the view models through a
chip, a taken name at «+ Otro personaje» (it means that character), a strictness step, «Sí, todo es de…» and a graphics card choice (2026-11-19).

| Screen | Spanish | English |
| --- | --- | --- |
| 51 A Samples to assign | [51A-muestras-es](candidate/51A-muestras-es.png) | [51A-muestras-en](candidate/51A-muestras-en.png) |
| 51 A character, strictness and count | [51-personaje-alta-es](candidate/51-personaje-alta-es.png) | [51-personaje-alta-en](candidate/51-personaje-alta-en.png) |
| 52 A single-voice question | [52A-una-voz-es](candidate/52A-una-voz-es.png) | [52A-una-voz-en](candidate/52A-una-voz-en.png) |
| 53 A preparation in Fuentes | [53A-preparacion-es](candidate/53A-preparacion-es.png) | [53A-preparacion-en](candidate/53A-preparacion-en.png) |
| 54 B graphics card list | [54B-tarjeta-es](candidate/54B-tarjeta-es.png) | [54B-tarjeta-en](candidate/54B-tarjeta-en.png) |

The full set, with the 51 sheet's states (preparing, no audio models, the audio engine reopened, a
file nobody recognizes, a source already answered) and the Settings strictness, is in
`.local/evidence/s4-20261119/screens`. Tooltips, menus and the dialogs' darkened window are not drawn
off screen, playback was not heard, and the Models page shows its download waiting because the renders
never reach the network.

Differences from the mockups, by decision or by the data:

- The character's text says 5 or more references work better (D88's measurement), not «8 a 12».
- The samples have no small waveform: the copy's peaks come at most 4000 per file, too coarse for a
  phrase of 1–7 s in an episode.
- The Sources table drops its «Tipo» column for «Voces que se oyen», as 53 A does; the kind of
  source moved to the name's tooltip.
