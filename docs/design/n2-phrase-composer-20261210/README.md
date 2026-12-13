# N2 · Phrase composer mockups (2026-12-10)

Slice N2 of the [roadmap](../../crossvoice-clipper/ROADMAP.md), after the
[N2 audit](../../crossvoice-clipper/reports/N2-AUDIT-20261210.md): Clipper builds a new line for a character only from runs of words
that character said in published clips, shows where each piece comes from, and saves it as a composed clip, always marked. They start
from the project page and the Library (71 A) in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53), with N1's
side menu.

**State:** first round (151–154) drawn on 2026-12-10; after it I moved the composer's centre to an automatic pass during extraction
(audit §9), drawn as a second round (155–157) on 2026-12-11; I went with 155 A, 156 A and B, and 157 C (D212), drawn after 157 A since a category beside the request could contradict it. The first round was not chosen
from: its typed-line composer became 157 A's secondary path. A third round of details for the candidate (158–161), which the chosen
screens leave out, was drawn on 2026-12-11; I went with 158 A, 159 B, 160 shown only when the global setting is turned on and without
its claim that the marks cannot be removed, and 161 A and B (D213). A fourth (162), dragging a piece's edges on a waveform instead of
the buttons of `n2.8`, was drawn on 2026-12-11; I went with C in the style of the Library's clip editor (D220). For Voces, 163 drew the moment's video; I chose A, fixed on the right (D221), and for its other phrases 164 A (D223).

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
| 158 | «Ajustar» and «Escribir yo la frase» | [The editor in the panel](png/158-ajustar-A-en-el-panel.png) | [The editor in a dialog](png/158-ajustar-B-dialogo.png) | — | **A** |
| 159 | Approving a composed clip without a category | [A dialog on «Aprobar»](png/159-categoria-A-dialogo.png) | [A «Categoría» dropdown in the detail](png/159-categoria-B-desplegable.png) | — | **B** |
| 160 | The first-use notice | [One version](png/160-aviso-primer-uso.png) | — | — | **A**, changed |
| 161 | The settings (both pages) | [Ajustes](png/161-ajustes-A-globales.png) | [Ajustes del proyecto](png/161-ajustes-B-proyecto.png) | — | **A and B** |
| 162 | A piece's edges on a waveform | [On the line's waveform](png/162-bordes-A-en-la-frase.png) | [The piece in its source](png/162-bordes-B-pieza-en-su-fuente.png) | [The piece with zoom](png/162-bordes-C-pieza-con-zoom.png) | **C**, as the Library's editor |
| 163 | The moment's video in Voces | [Fixed on the right](png/163-voces-A-video-a-la-derecha.png) | — | — | **A** |
| 164 | The moment's other phrases | [A list under the video](png/164-voces-A-frases-del-momento.png) | [Segments of the bar](png/164-voces-B-frases-en-la-barra.png) | — | **A** |
| 165 | One sample at a time in Voces | [The card, the video on the right](png/165-voces-A-una-a-una.png) | [All in one column](png/165-voces-B-todo-en-uno.png) | [One place to answer](png/165-voces-B2-un-solo-sitio.png) | **B2**, with «Confirmar y siguiente» |
| 166 | Clips per character while extracting | [A column in the tile](png/166-extraccion-A-columna-en-la-tarjeta.png) | [A split bar](png/166-extraccion-B-barra-repartida.png) | [Chips with pending](png/166-extraccion-C-chips-con-pendientes.png) | **A** |
| 167 | «Cobertura» without sideways scrolling | [Categories as rows](png/167-cobertura-A-categorias-en-filas.png) | [Compact, slanted, heat](png/167-cobertura-B-compacta-con-calor.png) | [A card per character](png/167-cobertura-C-tarjeta-por-personaje.png) | **A** |
| 168 | The Compositor while the model works | [A live console](png/168-compositor-A-consola-en-directo.png) | [Proposals as they come](png/168-compositor-B-propuestas-segun-llegan.png) | [A summary by stage](png/168-compositor-C-resumen-por-etapas.png) | **A** |
| 169 | The inventory shows what can be used | [Phrases and words, usable only](png/169-inventario-A-frases-y-palabras.png) | [It follows the line](png/169-inventario-B-sigue-a-la-frase.png) | [By size, grey words open their runs](png/169-inventario-C-por-tamano.png) | **A** |
| 170 | Files that leave a watched folder | [A notice and «⋯» per file](png/170-fuera-A-aviso-y-menu.png) | [Seasons with check boxes](png/170-fuera-B-temporadas-con-casillas.png) | [A filter and multiple selection](png/170-fuera-C-filtro-y-seleccion.png) | **C** |
| 171 | The loose words by kind (after N2) | [Sections per kind](png/171-palabras-A-secciones.png) | [A filter by kind](png/171-palabras-B-filtro-por-tipo.png) | [Colour per kind, the legend filters](png/171-palabras-C-color-por-tipo.png) | **A**, with C's colours (D242) |
| 170 | (all three) Keep or remove what left | [The dialog](png/170-fuera-dialogo-mantener-o-quitar.png) | — | — | **with C** |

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
- **158 A · The editor in the panel.** «Ajustar» (or «Escribir yo la frase», empty) turns the proposals into an editor: the line and
  «Montar», the pieces as rows with their source and take, a word Mando never said between pauses («cookies») marked and blocking
  «A la Biblioteca», then «Escuchar» and «Volver a las propuestas»; the inventory stays on the right.
- **158 B · The editor in a dialog** over the Compositor, with its own inventory; the proposals are still there behind it.
- **159 A · A dialog on «Aprobar».** Approving a composed clip with category «—» asks «¿En qué categoría la publicas?» with the
  project's active speech categories as a list, and «Publicar» or «Cancelar».
- **159 B · A «Categoría» dropdown in the detail**, above the buttons; «Aprobar y siguiente» stays disabled until one is chosen.
- **160 · The first-use notice** «Antes de componer frases», shown once when the Compositor first opens or automatic composition is
  turned on: composed lines are not things the person said, are not to be presented or published as real, and sharing them can be
  against the law where the person has rights over their voice; the marks («Compuesta», `composed`, `_compuesta`) cannot be removed.
- **161 A · Ajustes.** «Composición automática» as a switch in «Procesado», right after noise reduction, off by default.
- **161 B · Ajustes del proyecto.** A «Composición» group after «Audio» with the same override as noise reduction: «Como en Ajustes
  (desactivada)», «Activada en este proyecto» or «Desactivada en este proyecto».
- **162 A · On the line's waveform.** The pieces' edges are handles on the whole line's waveform; releasing one montages the line again.
- **162 B · The piece in its source.** «Bordes» opens the piece with the audio around it greyed and two handles.
- **162 C · The piece with zoom.** As B, with a zoom and the arrow keys moving the chosen edge 10 ms.
- **163 A · The moment's video on the right.** In Voces, ▶ on a sample or suggestion shows its video in a fixed panel on the right, from
  3 s before to 3 s after, with the phrase marked, «Repetir la frase» and «Abrir en mi reproductor».
- **164 A · A list under the video.** Every phrase of the moment's seconds, each with ▶ and «¿Quién habla?».
- **164 B · Segments of the bar.** Each phrase is a segment of the video's bar; the chosen one is answered under it.
- **165 A · The card, the video on the right.** One sample or suggestion at a time in the centre, with large answers and keys 1–4.
- **165 B · All in one column.** The video large with the sample and its answers beside it; the moment's other phrases under it, folded.
- **165 B2 · One place to answer.** B iterated: the moment's phrases in one list beside the video, the sample one highlighted row of it.
