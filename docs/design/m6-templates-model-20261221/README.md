# M6.1 · Templates with the model mockups (2026-12-21)

A template for a new game means writing its categories one by one. These screens start from a pasted list: the local model writes a
draft, with no internet, and I review it before it becomes a template (D52), after the
[M6 study](../../crossvoice-clipper/reports/M6-M7-ASSISTANT-STUDY-20261221.md). They start from the current Desktop's Categorías page
(31 A), in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53), with N1's side menu.

**State:** drawn on 2026-12-21; I went with none of 188 to 193: Categorías gets no option of its own for this. The template from a list is asked
of [the assistant](../assistant-panel-20261221/README.md), and reviewed there (197 A, D255).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is illustrative:** a list of 18 lines from a team shooter, 10 of them covered by one of Clipper's 50 suggestions and 8
  written by the model. The definitions are mine, written for the drawing; the times come from the study's estimate.
- The caption shows 1.1.0, the baseline; the release that brings M6 carries its own number.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C |
| --- | --- | --- | --- | --- |
| 188 | Where it starts | [A button of its own](png/188-empezar-A-boton-aparte.png) | [«Nueva plantilla» as a menu](png/188-empezar-B-menu-de-nueva-plantilla.png) | [In the empty template](png/188-empezar-C-en-la-plantilla-vacia.png) |
| 189 | The pasted text and its counter | [A page](png/189-texto-A-pagina.png) | [A dialog](png/189-texto-B-dialogo.png) | [Inside Categorías](png/189-texto-C-en-la-lista-de-plantillas.png) |
| 189 | [Its other states](png/189-texto-otros-estados.png) (common) | | | |
| 190 | The draft while it is written | [Cards that fill in](png/190-escribiendo-A-tarjetas.png) | [Categorías' chips and editor](png/190-escribiendo-B-como-categorias.png) | — |
| 191 | The draft ready to review | [Cards](png/191-borrador-A-tarjetas.png) | [Categorías' chips and editor](png/191-borrador-B-como-categorias.png) | [Rows that open](png/191-borrador-C-filas.png) |
| 192 | «Crear plantilla» | [The name in the bar](png/192-crear-A-en-la-barra.png) | [A dialog](png/192-crear-B-dialogo.png) | — |
| 192 | [Created](png/192-creada.png) (common) | | | |
| 193 | [The place of M6.2's permission](png/193-sitio-del-permiso.png) (common) | | | |

## Alternatives

- **188 A · A button of its own.** «Crear desde una lista» beside «Nueva plantilla», always in sight.
- **188 B · «Nueva plantilla» as a menu.** «Vacía», «Desde una lista, con el modelo» and a copy of the selected template. One button, one
  more click for an empty template.
- **188 C · In the empty template.** «Nueva plantilla» asks for the name as now, and the empty template offers «Una a una» or «Desde una
  lista». Nothing new on the page, but the list is found only after creating a template.
- **189 A · A page** with what can be pasted and what happens next. **189 B · A dialog** over Categorías. **189 C · Inside Categorías,** as a
  draft in the list of templates.
- **190 A and 191 A · Cards.** Everything about each category at once, six or nine to a screen; the review is reading down the page.
- **190 B and 191 B · As in Categorías.** The draft is one more template in the list, with the same chips and editor; one category is read
  at a time.
- **191 C · Rows.** Every definition in one line, and a row opens to show and change the rest.
- **192 A · The name in the bar.** One step. **192 B · A dialog** with the name, the categories that go in and the ones still to look at.

## Common to every alternative

- **The counter** has a limit of 12,000 characters. A longer text is not cut in silence: I shorten it or go on with what fits.
- **The extraction pauses** while the draft is written and resumes afterwards, as with the Compositor (D238).
- **The draft is kept** until I create the template or discard it, also when Clipper closes, and shows in the list of templates with the
  tag «Borrador».
- **The category's name** is the one in the list, also when a suggestion gives the texts, since it becomes the export name and the `.cvo`
  command (D26). The model proposes the template's name.
- **What to look at:** two definitions that nearly overlap, a name shortened to 40 characters, a sound without its group.
- **M6.2's permission menu** takes the place of «Solo el texto pegado, sin internet». M6.1 draws the place and does not build the menu.
