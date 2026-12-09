# S11.2 · Windows installer mockups (2026-12-09)

Slice S11.2 of the [roadmap](../../crossvoice-clipper/ROADMAP.md) (D172), after the
[S11.2 audit](../../crossvoice-clipper/reports/S11.2-AUDIT-20261209.md): the pages of the Inno Setup 6.7 wizard (D174) and the
uninstaller's question about the data folder (D52, D53).

**State:** drawn on 2026-12-09; I went with 115 B, 116 A, 117 A, 118 B, 119 A and 120 B (D178), then 117 B instead of 117 A (D181).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350). The wizard is drawn at 1.25× for legibility.
- **Only some elements are Clipper's.** Inno draws its own buttons, checkboxes and radio buttons in each style (6.6 added dark mode and
  styles; 6.7 added `WizardBackColor`). Clipper sets these elements:
  - the side image of the welcome and finish pages: the brand mark, 111 A;
  - the small corner image;
  - the window icon;
  - the background color.

  The blue accent reaches only those, except the dark style's default-button border.
- Inno's own Spanish texts are rewritten in «tú», as Clipper speaks. Every text goes to Spanish and English.
- Pages after 115 are drawn in the dark look (115 B). They follow whichever look is chosen.
- The sizes (the program's 90 MB, the data's 13 GB) are approximate.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 115 | Welcome (the look) | [Light](png/115-bienvenida-A-claro.png) | [Dark](png/115-bienvenida-B-oscuro.png) | [Follows Windows](png/115-bienvenida-C-segun-windows.png) | **B** |
| 116 | License | [Informational](png/116-licencia-A-informativa.png) | [With «Acepto»](png/116-licencia-B-acepto.png) | — | **A** |
| 117 | Options | [Two checkboxes](png/117-opciones-A-casillas.png) | [¿Cómo quieres usar Clipper?](png/117-opciones-B-como-usar.png) | — | **B** (D181, first A in D178) |
| 118 | Progress | [Inno's bar](png/118-progreso-A-barra.png) | [Says it closed Clipper](png/118-progreso-B-cerrando.png) | — | **B** |
| 119 | Finish | [«Abrir CrossVoice Clipper»](png/119-final-A-abrir.png) | [Also «Abrir en el navegador»](png/119-final-B-dos.png) | — | **A** |
| 120 | Uninstall: the data folder | [A question, «No» by default](png/120-desinstalar-A-pregunta.png) | [A checkbox in the confirmation](png/120-desinstalar-B-casilla.png) | — | **B** |
