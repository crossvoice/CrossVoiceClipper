# S11.4b · Report on GitHub mockups (2026-12-09)

Slice S11.4b of the [roadmap](../../crossvoice-clipper/ROADMAP.md), after the
[S11.4b audit](../../crossvoice-clipper/reports/S11.4b-AUDIT-20261209.md) and D197: «Enviar informe» becomes «Informar en GitHub», which
copies the diagnostics with names and paths replaced and opens a new GitHub issue. Clipper sends nothing. They start from the settled
diagnostics window 16 A, «Incidencias» (101 A) and the preview of 102 B, in the settled [visual system](../visual-system/VISUAL-SYSTEM.md)
(D52, D53).

**State:** drawn on 2026-12-09; I went with 121 B and sheet 122 as drawn (D199).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the copied text is English, for whoever reads the issue (D138 point 3).
- **The data is illustrative:** the Mandalorian project with a failed episode; events, versions and the graphics card are invented.
- The web client does the same as the Desktop: the window is a dialog over «Incidencias» (sheet 122 case 1).
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Shared | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 121 | «Informar en GitHub» | [The preview](png/121-github-A-vista-previa.png) | [The text as copied](png/121-github-B-texto.png) | [No window](png/121-github-C-sin-ventana.png) | — | **B** |
| 122 | What can happen | — | — | — | [Shared](png/122-github-hoja-estados.png) | — |

## Alternatives

- **A · The preview.** A window with the right column of the former form: the PC facts and the events with the replaced words marked,
  the selected one open; «Copiar» and «Copiar y abrir GitHub». The most familiar.
- **B · The text as copied.** The same window showing the exact text that goes to the clipboard, in English. What you see is what you
  paste.
- **C · No window.** «Informar en GitHub» in the diagnostics footer copies and opens GitHub at once; a banner in the diagnostics says
  what was copied, with «Ver lo copiado». The fewest clicks; the text is seen after copying.

## As built

The copied text sits in a fenced code block, so GitHub shows it as written and nothing in it can mention a user or render as Markdown;
the replaced words are English («‹file 3›»), like the rest of the text.
