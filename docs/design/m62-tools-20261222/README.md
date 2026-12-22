# A template from the wikis, the model with tools · mockups (2026-12-22)

M6.2 rebuilt the way set B measured it ([report](../../crossvoice-clipper/reports/M6.2-TOOLS-20261222.md)): the model searches and reads the wikis by itself,
each page whole, and writes the draft from the situations it read. There are no sections to mark and no «Leer» any more. These sheets draw what the assistant
shows while it searches and when it has finished; the question for the template (D273), «Pegar el texto», the internet's menu and the rest of
[220](../m62-wikis-20261222/png/220-comun.png) do not change.

**State:** drawn on 2026-12-22; I went with 221 A, 30 requests, Clipper's list and any wiki of wiki.gg (D274).

## How to read the mockups

- Static PNGs of 2400 × 1350, at 2048 × 1152 logical pixels, close to a maximized window on my monitor; each shows two moments side by side.
- The copy is Spanish, my language; the English catalog gets the same texts. The web client does the same as the Desktop.
- **The wiki is real:** Apex Legends Wiki on wiki.gg and its «Octane/Voice lines» page; the counts, categories and times are made up.
- `build.py` takes the panel and its pieces from M6.2's build.py (and so from the 194–210 sheets); `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | Choice |
| --- | --- | --- | --- | --- |
| 221 | The template from the wikis, while it searches and when it has finished | [The list of requests](png/221-herramientas-A-la-lista-de-peticiones.png) | [One line of what it does](png/221-herramientas-B-una-linea-de-estado.png) | **A** |

## Alternatives

- **221 A · The list of requests.** 219 A without what the model now does itself: each request a row as it goes (a search with its words, a page read whole),
  how many of the template's requests are used, «Parar», and a last row while it writes. When it ends, the draft with its pages and licence, and the list
  of requests under it.
- **221 B · One line of what it does.** Only what it is doing now («Leyendo «Octane/Voice lines»», with its wiki and how many requests), «Parar», and the
  requests folded under «Ver las N peticiones». When it ends, the draft with its pages, and the requests folded in its foot.
