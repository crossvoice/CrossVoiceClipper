# S7 · Editing in the Library mockups (2026-11-19)

Slice S7 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). These are the screens S7 needs: the
prototype's clip-by-clip editor inside the Library (D37, D106), splitting, joining and trimming with
context, the editor's states, and extracting a whole Library again or reclassifying its pending clips. They
evolve the chosen S5 Library, 62 A (D105), on the finished S5 candidate (D107), in the settled
[visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-11-19; I went with 71 A (D111) and settled the sixteen points of proposed
behavior, with point 2 aligned to the prototype's context (D112). Afterwards I added a draggable divider
between the table and the editor (D113).

## What S7 has to show

- Every clip opens in one editor inside the Library, with no «Revisión» tab; pending clips are a filter
  (D106).
- Listening with context, approve and reject, trim, split and join, re-categorize and change the character,
  undo (roadmap S7).
- A rejected clip moves to a «Rechazados» filter and can be recovered (D108).
- Library search over the text and the translation, on top of S5's filters (D97).
- Pending clips classified with an earlier model are marked, and reclassifying them is explicit, per
  project (D22); a redefined category's pending clips are marked too (D70, D83).
- Extracting a whole Library again, with the choice between keeping what was reviewed and deleting
  everything (D109).
- The prototype's lessons (D106): a save failure never traps the user in the editor, and categories are a
  drop-down, never a row of buttons.
- Two notes of mine assigned to S7: a voice count on the Projects page and an Extraction list that follows
  the active row.

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language. S7 adds its keys to both catalogs (D10).
- **The data is illustrative.** Mandalorian (Game communication) has finished its extraction: 174 clips,
  128 published, 43 pending and 3 rejected; 30 published clips were approved or edited by me. Lines,
  translations, times and counts are invented.
- The shell is the S5 candidate as S7 would leave it (version 0.7.0 here), with no «Revisión» tab;
  «Exportación» stays grey until S8.
- Numbering continues S5's 61–62. New components are in [s7.css](s7.css); the chosen ones move into
  `clipper.css` and `VISUAL-SYSTEM.md` after the choice. `build.py` writes the HTML and `render.ps1` the
  PNGs.
- Shared PNGs apply to the three alternatives of screen 71 and are drawn in the style of A.

## Screens

| # | Screen | A | B | C | Shared | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 71 | Library with the editor | [The detail becomes the editor](png/71-biblioteca-editor-A-panel.png) | [Editor below, full width](png/71-biblioteca-editor-B-abajo.png) | [List and large editor](png/71-biblioteca-editor-C-lista.png) | — | **A** |
| 72 | Trim, split and join | — | — | — | [Shared](png/72-recortar-dividir-unir-comun.png) | — |
| 73 | The editor's states | — | — | — | [Shared](png/73-editor-hoja-estados.png) | — |
| 74 | Extract again, reclassify and other changes | — | — | — | [Shared](png/74-volver-a-extraer-comun.png) | — |

## Alternatives

### 71 Library with the editor

- **A · The detail becomes the editor.** 62 A as chosen: the table on the left, the right panel widened to
  hold the editor (waveform with its edges, «Clip / Con contexto», listening and editing buttons,
  character and category, «Cómo se decidió» in one line, and the actions). The table keeps fewer columns
  (no source or duration) so the editor has room. Closest to what S5 built.
- **B · Editor below, full width.** The table on top, three rows tall, and the editor across the whole
  width below it: the longest waveform, best for trimming and splitting by ear, at the cost of seeing
  fewer clips at once.
- **C · List and large editor, like the prototype.** The filters on one row; a compact list of clip cards
  on the left (text, translation, character, category and reason) and a large editor on the right with the
  prototype's «Fragmentos de este clip». Closest to the prototype's «Biblioteca» screenshots, but it
  replaces 62 A's table with cards.

### Shared

- **72 · Trim, split and join.** Trimming by dragging the edges, into the context too; splitting with cut
  marks into fragments, each with its own character and category; joining with the next clip of the same
  source; and the disabled join with its reason.
- **73 · The editor's states.** Approving a special sound with no character, the «Rechazados» filter,
  undo, a failed save, clips classified with another model, a changed category, editing a published clip,
  search, and a clip cleaned of noise.
- **74 · Extract again, reclassify and other changes.** Where the actions live (the project's «⋯» menu in
  the Library), the confirmation of D109 with both choices, the reclassification of D22, the voice count on
  the project card, and the Extraction list following the active row.

## Proposed behavior to confirm

1. **One editor for every clip.** Choosing a clip in the Library opens it in the editor, whatever its state
   (published, pending or rejected). «Todos» shows published and pending clips; rejected ones only appear in
   «Rechazados» (D108).
2. **Listening with context, as in the prototype.** «Con contexto» shows and plays 5 s before and after the
   clip, read from the project's audio copy (D76); «‹» and «›» beside the waveform add 5 s more on their side,
   up to 30 s per side or the start or end of the source, without changing the clip. The edges can be dragged
   anywhere in that context, so seconds outside the clip are recovered, as long as the clip fits the duration
   limit (D19, 10 s by default).
3. **Saving cuts again from the audio copy.** A trimmed, split or joined clip is cut again from the
   project's audio copy, never from the old master, with the same 10 ms fades (S5). A clip that was cleaned
   of noise is cleaned again on the graphics card; «Escuchar sin limpiar» plays the uncleaned audio.
4. **Splitting.** «Dividir aquí» puts a cut mark at the playhead; marks can be moved or removed. Each
   fragment starts with the clip's character and category, can change both, and keeps the words that fall
   inside it (S5 stores each word's times); its translation is made again.
5. **Joining.** «Unir con el siguiente» joins the next clip of the same source when it starts at most
   1.5 s later, belongs to the same character and the result fits the limit; otherwise the button is
   disabled and says which of the three fails. The joined clip keeps the first clip's category and both
   texts.
6. **Character and category.** Drop-downs: the project's characters, and the project's active categories
   that fit the clip's kind (phrases or special sounds). A special sound without a certain character
   (D102) cannot be approved until a character is chosen.
7. **Approve.** On a pending clip, «Aprobar y siguiente» publishes it with what the editor shows (edges,
   fragments, character, category) and opens the next clip of the current filter; «Saltar» moves on without
   changes. On a published clip the main action is «Guardar cambios», and the clip stays published.
8. **Reject and recover (D108).** «Rechazar» moves the clip to «Rechazados» with its master; «Recuperar»
   returns it to «Pendientes». A rejected clip is never exported, and extracting its file again does not
   create a clip over the same words again.
9. **Reviewed by the user.** A clip the user approved, edited or rejected is marked «revisado» and no
   extraction or reclassification changes it. «Volver a extraer» of one file in Extraction keeps them too
   (S5 kept only published clips).
10. **Undo.** Every saved change keeps the clip's previous version (master and data) in the project, so
    «Deshacer» goes back step by step, also after closing the Clipper; a toast offers it right after each
    save. How long those copies are kept is S9's retention work.
11. **A failed save never traps.** The error appears at the action, the changes stay in the editor with
    «Reintentar» and «Descartar los cambios», and choosing another clip, another tab or closing the Clipper
    asks whether to discard them (D106's lesson).
12. **Another model (D22).** A pending clip classified with a model that is not the active one says so in
    its detail, and the Library shows a notice with «Reclasificar». Reclassifying keeps each clip's edges and
    character, asks the active model again, publishes the ones that now pass every control and leaves the
    rest pending with their new reason; reviewed clips are not touched.
13. **A changed category (D70, D83).** When a category's text changes in Categorías, its pending clips
    classified with the old text are marked and the same notice offers «Reclasificar».
14. **Extracting the whole Library again (D109).** «Volver a extraer toda la Biblioteca…» in the project's
    «⋯» menu (on the Library tab) asks, with counts, whether to keep what the user reviewed or delete
    everything, and then extracts every file again with the active model through the normal queue.
15. **Search.** One field searches the text and the translation, combined with the state, character,
    category and kind filters; with no results in the current state it offers «Buscar en todos».
16. **Other S7 changes.** The project card on the Projects page counts voices. In Extraction, the list
    scrolls by itself to keep the running file and its «Modelo local» box in view, and stops following when
    the user scrolls, until the running file is back in view.
