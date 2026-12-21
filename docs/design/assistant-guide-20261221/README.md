# The guide in the assistant · mockups (2026-12-21)

What the [panel's sheets](../assistant-panel-20261221/README.md) (194–200) did not draw: where a section of the guide is read, and an answer that says where it comes
from, while it is written and after. Same visual system, same panel (D52, D53).

**State:** drawn on 2026-12-21; I went with 205 B, and 206 is as drawn (D265).

## How to read the mockups

- Static PNGs of 2400 × 1350, at 2048 × 1152 logical pixels, close to a maximized window on my monitor.
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is illustrative.** The web client does the same as the Desktop.
- `build.py` takes the panel and the pages behind it from the 194–200 sheets; `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 205 | A section of the guide | [In the panel](png/205-guia-A-en-el-panel.png) | [In the conversation](png/205-guia-B-en-la-conversacion.png) | [In the centre](png/205-guia-C-en-el-centro.png) | **B** |
| 206 | [An answer and its source](png/206-una-respuesta.png) (common) | | | | as drawn |

## Alternatives

- **205 A · In the panel,** in the conversation's place, with a way back and the page's other sections. It does not cover the page I work on.
- **205 B · In the conversation.** The link unfolds the section right there, and folds it again. I do not leave the conversation; a long section makes it longer.
- **205 C · In the centre.** A window with the whole guide and its index. It reads more comfortably, but covers the page where I would follow the steps.

## Common

- An answer appears while it is written, with «Parar»; stopped, what was written stays.
- Under it, the sections it used, up to three. The model writes the answer, so the guide is always one press away.
- A sentence that Clipper cannot check against the guide or my projects is left out, and it says so.
- What is not its subject, or what the guide does not explain, it says in its own words.
