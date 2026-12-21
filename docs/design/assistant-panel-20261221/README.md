# The assistant, a panel on the right of every page · mockups (2026-12-21)

I do not want one more option in Categorías to write a template with the model: I want one assistant for the whole of Clipper, that opens
on the right, has the width I give it with the mouse, and acts on my workspace. The template from a pasted list
([its first screens](../m6-templates-model-20261221/README.md)) becomes one of the things I ask it for (D52). These screens put the
[M6–M8 study](../../crossvoice-clipper/reports/M6-M7-ASSISTANT-STUDY-20261221.md)'s answers and actions in that panel, over the pages as they
are now, in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53).

**State:** drawn on 2026-12-21; I went with 194 A, 196 B and 197 A, and with an assistant that may do everything I can do in Clipper, deleting
included, always asking first for what has no way back (D255, D256). Sheets 199 and 200 show it as chosen.

## How to read the mockups

- Static PNGs of 2400 × 1350, at 2048 × 1152 logical pixels, close to a maximized window on my monitor.
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is illustrative:** the project, its counts and its times are M4's sheets' or invented.
- The caption shows 1.1.0, the baseline. The web client does the same as the Desktop.
- `build.py` reads the pages behind the panel from the M4 and M6 sheets' HTML and writes its own; `render.ps1` makes the PNGs, using
  headless Edge.

## Screens

| # | Screen | A | B | Choice |
| --- | --- | --- | --- | --- |
| 194 | How it opens and closes | [A tab on the right edge](png/194-abrir-A1-pestana-cerrado.png) | [A button in the title bar](png/194-abrir-B-boton-arriba-cerrado.png) | **A** |
| 194 | [Open](png/194-abrir-A2-abierto.png) (common) | | | as drawn |
| 195 | [Its width, with the mouse](png/195-ancho-arrastrando.png) (common) | | | as drawn |
| 196 | Several actions in one request | [One at a time](png/196-acciones-A-una-a-una.png) | A plan: [before](png/196-acciones-B1-plan.png) and [while it runs](png/196-acciones-B2-plan-en-marcha.png) | **B** |
| 197 | A template from a pasted list | [Reviewed in the panel](png/197-plantilla-A-en-el-panel.png) | [Reviewed in the centre](png/197-plantilla-B-en-el-centro.png) | **A** |
| 198 | [The permission menu](png/198-permiso.png) (common) | | | as drawn |
| 199 | [Other states](png/199-otros-estados.png) (common) | | | as drawn |
| 200 | [What it may do](png/200-que-puede-hacer.png) | | | as drawn |

## Alternatives

- **194 A · A tab on the right edge.** Always in sight, 46 pixels wide; the panel opens from it. **194 B · A button in the title bar.** Closed,
  it takes no room from the page.
- **196 A · One at a time.** Each action has its card and its button, and the next one waits. **196 B · A plan.** The steps in one card, each
  with its mark; one press does the ones left marked, in order, and each shows its result and its «Deshacer».
- **197 A · Reviewed in the panel,** which I widen: the definitions in one line, and a row opens the rest. **197 B · Reviewed in the centre,**
  with 191 A's cards, while the panel stays for asking for changes.

## Common to every alternative

- **On every page,** with Ctrl + J. It keeps its state and the conversation from one page to another; «+» starts another one.
- **It pushes the page,** it does not cover it. Its left edge is dragged from 360 pixels to as far as the page keeps its own minimum, Clipper
  remembers the width, and a double click goes back to 460. In a narrow window it opens over the page.
- **It knows where I am:** the tag beside its name says the project it answers about and acts on, or «Todo Clipper».
- **The figures are Clipper's,** drawn in a table, not the model's.
- **The card's words are Clipper's too:** the model picks an action and its values, the Engine checks them and writes what will change and whether
  it can be taken back.
- **The permission menu** is in the box where I write: «Desactivado», «Preguntar cada vez» (the default) and «Revisión automática» for the actions,
  and the internet one apart, which comes later.
- **What has no way back** always asks, in every mode, on a card of its own that says what is lost and whether it goes to the Recycle Bin; it is
  never one more step of a plan.
- **Without the model** it still searches the guide.
