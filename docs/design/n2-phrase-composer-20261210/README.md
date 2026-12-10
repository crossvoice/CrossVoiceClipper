# N2 · Phrase composer mockups (2026-12-10)

Slice N2 of the [roadmap](../../crossvoice-clipper/ROADMAP.md), after the
[N2 audit](../../crossvoice-clipper/reports/N2-AUDIT-20261210.md): Clipper builds a new line for a character only from runs of words
that character said in published clips, shows where each piece comes from, and saves it as a composed clip, always marked. They start
from the project page and the Library (71 A) in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53), with N1's
side menu.

**State:** first round (151–154) drawn on 2026-12-10; after it I moved the composer's centre to an automatic pass during extraction
(audit §9), drawn as a second round (155–157) on 2026-12-11; I went with 155 A, 156 A and B, and 157 C (D212), drawn after 157 A since a category beside the request could contradict it. The first round was not chosen
from: its typed-line composer became 157 A's secondary path.

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is illustrative:** the project, episodes, times, counts and the vocabulary panel are invented; the words are Mando's lines
  in the S1 fixtures.
- Pieces alternate blue and teal so their joins show; violet marks a composed clip.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 151 | Where the composer lives | [A «Compositor» tab](png/151-donde-A-pestana.png) | [Inside the Library](png/151-donde-B-biblioteca.png) | [A window over the project](png/151-donde-C-ventana.png) | — |
| 152 | The pieces of a montage | [One waveform](png/152-piezas-A-onda.png) | [One row per piece](png/152-piezas-B-filas.png) | — | — |
| 153 | A composed clip kept apart | [In the Library, marked](png/153-aparte-A-biblioteca-marcada.png) | [Its own list in the composer](png/153-aparte-B-lista-propia.png) | — | — |
| 154 | The local model's proposals (phase 2) | [Cards](png/154-propuestas-A-tarjetas.png) | [Suggestions under the line](png/154-propuestas-B-en-la-linea.png) | — | — |
| 155 | The automatic pass in Extracción | [A last row after the files](png/155-extraccion-A-fila-final.png) | [A side panel](png/155-extraccion-B-panel.png) | — | **A** |
| 156 | Composed clips in the Library | [A filter in the list](png/156-biblioteca-A-filtro.png) | [A «Cobertura» view](png/156-biblioteca-B-cobertura.png) | — | **A and B** |
| 157 | The composer asks the model first | [Cards](png/157-compositor-A-tarjetas.png) | [Proposals and the chosen one's pieces](png/157-compositor-B-lista.png) | [Cards, no category](png/157-compositor-C-sin-categoria.png) | **C** |

## Alternatives

- **151 A · A «Compositor» tab** between Biblioteca and Exportación: the line, the montage, its pieces, the character and category, and
  the character's words on the right.
- **151 B · Inside the Library.** «Componer una frase» replaces the clip editor on the right; what is saved appears in the Library's list,
  marked.
- **151 C · A window over the project**, opened from the Library or from a character in Voces; drawn with a word the character never said
  («cookies»), which blocks saving and suggests words the character did say.
- **152 A · One waveform.** The whole montage as one waveform; a click on a piece opens its take, its edges (±10 ms) and the pause before it.
- **152 B · One row per piece**, each with its own waveform and context, its take, its edges and a play button; one pause for every join.
- **153 A · In the Library, marked.** Composed clips sit in the Library's list with a «Compuesta» mark and their own filter; the detail
  lists each piece's source; they export with their category, marked in the catalog and in the file name.
- **153 B · Its own list in the composer.** The Library never shows them; each composed clip says whether it is exported, and a switch
  turns them all off in exports.
- **154 A · Cards.** A request field, then three proposals as cards with their pieces; «Usar» takes one to the editor.
- **154 B · Suggestions under the line.** Typing «/» and a request in the line shows proposals under it, as an autocomplete; Intro
  montages the chosen one.
- **155 A · A last row after the files.** «Frases compuestas» runs after every file, with its stages (Inventario, Proponer, Montar, A la
  Biblioteca), a fourth tile with the composed count, and a box per character with its words, cuttable runs and progress.
- **155 B · A side panel.** The files on the left; on the right, the pass's progress and, per character, each category's composed lines
  out of 3.
- **156 A · A filter in the list.** Composed clips arrive pending in the Library's list with the mark and the reason «Compuesta: escúchala
  antes de publicarla»; the «Compuestas» filter gathers them; the detail lists their pieces and approves, skips or rejects as for any clip.
- **156 B · A «Cobertura» view.** Beside the list, a table of characters and categories with real clips and pending composed lines in
  each cell; a cell opens its clips to listen and approve.
- **157 A · Cards.** Character, category and request in one row; three proposals as cards, each with «Ajustar» and «A la Biblioteca»
  (pending); the inventory on the right marks words heard only in continuous speech; «Escribir yo la frase» is a link at the bottom.
- **157 B · Proposals and the chosen one's pieces.** The request on top, the proposals on the left, the chosen one with its waveform and
  pieces on the right; «Pedir» and «Escribir yo» as a small switch.
- **157 C · Cards, no category.** As 157 A without the category: the request is the character and what I want said; «A la Biblioteca»
  saves a line pending and without a category, chosen when it is published.
