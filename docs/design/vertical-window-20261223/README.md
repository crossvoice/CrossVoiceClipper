# Clipper in a vertical or narrow window · mockups (2026-12-23)

On my vertical monitor Clipper does not fit: the window cannot be narrower than 1180, so it hangs off the screen, and even at
1180 the Library's editor, its filters and the project's tabs are cut; Voces and Exportación squeeze their panels side by side and leave
the height empty. CrossVoice Overlay fits the same monitor well. These screens are how Clipper could fit it (D52), on every screen, in the
settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53), from the [audit](../../crossvoice-clipper/reports/VERTICAL-WINDOW-AUDIT-20261223.md),
whose section 3 lists every screen, panel and dialog with the mockup that covers it.

**State:** drawn on 2026-12-23; I went with 240 A (with 240 B in a narrow window wider than tall), 241 A, 244 B and 245 B, and 242, 243, 246
and 247 as drawn (D284, D285). Nothing is built yet.

## How to read the mockups

- 240, 241, 244 and 245 are my vertical monitor maximized: **1080 × 2512** logical pixels (a 2560 × 1080 monitor turned, at 100 %, less the
  taskbar), rendered at 1350 × 3140. 242, 243, 246 and 247 are sheets of 2048 logical pixels, rendered at 2400.
- The copy is Spanish, my language; the English catalog gets the same texts. Both clients do the same.
- **The data is made up:** «Patrulla Galáctica», its characters and its clips are not from a project of mine.
- `build.py` takes the shell, the Library and its editor from the 227 generator and the assistant's panel from the 194–200 generator;
  `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 240 | The Library with its editor in a vertical window | [Stacked: the list above, the editor below](png/240-biblioteca-A-apilada.png) | List or clip, one at a time: [the list](png/240-biblioteca-B1-lista-entera.png), [the clip](png/240-biblioteca-B2-el-clip-entero.png) | [Side by side, the list in two lines](png/240-biblioteca-C-al-lado-en-dos-lineas.png) | **A**, with B in a narrow window wider than tall |
| 241 | The navigation and the assistant in a vertical window | [Overlay's icon bar; the assistant over the page](png/241-navegacion-A-barra-de-iconos-asistente-encima.png) | [The icon bar; the assistant below the page](png/241-navegacion-B-barra-de-iconos-asistente-abajo.png) | [A bar on top with a menu](png/241-navegacion-C-barra-arriba.png) | **A** |
| 242 | [Common: the window's steps by its width](png/242-comun-pasos-por-ancho.png) | | | |as drawn |
| 243 | [Common: the global pages and the first start](png/243-comun-paginas-globales-y-primer-arranque.png) | | | |as drawn |
| 244 | Voces in a vertical window, and the freedom to arrange panels | [By themselves, by the window](png/244-voces-A-sola-segun-la-ventana.png) | [A choice on each page](png/244-voces-B-la-eliges-tu.png) | [Dragging a panel](png/244-voces-C-arrastrando-el-panel.png) | **B** |
| 245 | Exportación in a vertical window | [One column, the buttons at the end](png/245-exportacion-A-en-orden-el-boton-al-final.png) | [One column, the buttons after the summary](png/245-exportacion-B-el-boton-tras-el-resumen.png) | [Two columns, nothing stretched](png/245-exportacion-C-al-lado-sin-estirar.png) | **B** |
| 246 | [Common: the other project tabs](png/246-comun-las-demas-pestanas.png) | | | |as drawn |
| 247 | [Common: dialogs and the assistant's parts](png/247-comun-dialogos-y-asistente.png) | | | |as drawn |

## Alternatives

### 240 · The Library in a vertical window

- **240 A · Stacked.** The table takes the top of the page at its whole width, with its four columns (Clip, Personaje, Categoría, Estado)
  and the filters in two rows; the editor goes below it, with a waveform as wide as the page; «Publicados por categoría» below the editor,
  in six columns. The line between the list and the editor is dragged up and down, as the one between them is dragged sideways today
  (D113), and Clipper keeps where I leave it. As Overlay's Variants and their editor in a narrow Workspace: one above the other.
- **240 B · List or clip, one at a time.** The table takes the whole page (B1). A click opens the clip in the whole page (B2), with
  «Volver a la lista», where it is («Clip 5 de 40») and «Anterior» / «Siguiente»; «Aprobar y siguiente» opens the next clip without going
  back. Under the clip, the grid and the next clips in the list. As Overlay's compact deck, where Collections, Slots and the Variant are
  shown one at a time.
- **240 C · Side by side, the list in two lines.** As today, the editor on the right at its smallest (460), and the table as 71 C's list:
  the words in one line, who says them, the category and the state in another. Least change; on a tall monitor the editor leaves the
  lower half of its column empty.

### 241 · The navigation and the assistant

- **241 A · Overlay's icon bar; the assistant over the page.** Below 1150 the sidebar becomes a 64-pixel bar of icons, each name in its
  tooltip, as Overlay's. The assistant's tab stays on the right; open, it goes over the page from the right, at its whole height, as it
  already does today when the page would keep less than its minimum.
- **241 B · The icon bar; the assistant below the page.** The same bar. In a window taller than wide, the open assistant takes the lower
  part of the page at its whole width, its top edge dragged up and down, so the Library and the conversation are seen together.
- **241 C · A bar on top.** No sidebar: a bar under the caption with the sections in a menu («Proyectos ▾»), Incidencias and
  «Asistente» on the right. The page gets the sidebar's width too. The assistant opens over the page as in A.

### 244 · Voces, and the freedom to arrange panels

- **244 A · By themselves.** In a window taller than wide, «Voces» goes on top, its characters four to a row, and «Muestras por asignar»
  below it at the whole width: the moment's video beside its phrases, each phrase's answers in a row that wraps instead of being cut. The
  line between them is dragged up and down. Only the window's shape decides, as in Overlay.
- **244 B · A choice on each page.** As A, plus «Colocación» on every page with two panels: by the window, side by side, one above the
  other, and which goes first. Clipper keeps the choice for that page.
- **244 C · Dragging a panel.** As B, and each panel has a handle in its title: dragging it shows a blue line where it will land, above,
  below or beside the other.

### 245 · Exportación

- **245 A · One column, the buttons at the end.** From top to bottom in the order things are chosen: the profile (four cards, two to a
  row), the character and the destination, what will be generated with what stays out, the Overlay page's preview with cells at their own
  height, and «Exportar» with «Abrir la carpeta».
- **245 B · One column, the buttons after the summary.** The same, with the buttons right after what will be generated, next to the
  choices, and the preview below them to look at.
- **245 C · Two columns, nothing stretched.** As today, the choices on the left and the preview on the right, each as tall as its content
  and aligned at the top, the preview's cells at their own height.

## Common (242, 243, 246, 247)

- **The steps (242).** 1400 or more: as today. 1150 to 1400: the sidebar at 156 and smaller margins, Overlay's middle step. Under 1150: the
  icon bar, margins of 24, the project's tabs closer together and the ones that do not fit in «Más», the project's buttons under its name
  when they do not fit beside it, a 64-pixel cover, and the footer with its status only. The Library: the editor beside it while 480 + 460
  fit; below that, stacked in a window taller than wide, list or clip in a wider one. The window's minimum becomes 720 × 600 (Overlay's is
  725 × 640), and the Desktop keeps its size, position and monitor, opening maximized when 1600 × 900 does not fit.
- **The global pages and the first start (243)** and **the other project tabs (246).** What sits beside today (a file's detail in Fuentes,
  the controls in Ajustes, the editor in Categorías, the inventory in the Compositor, «Detalles» in Resumen, «Antes de empezar» in
  Extracción) goes below it when it does not fit, or where 244 lets me put it; tables keep their first column and put the rest in a
  second line; Ajustes loses its fixed 980; the Library's «Cobertura» table is the one thing that scrolls sideways, inside its panel;
  nothing is cut, and the page scrolls down.
- **Dialogs and the assistant's parts (247).** A dialog is never wider than its window (web) or its monitor (Desktop) less a margin, and
  its body scrolls; what sits side by side inside it goes one below the other. The licences (1100 on the Desktop, 1180 on the web) are
  the one that does not fit 1080 today. The assistant's draft already changes below 520 (560 on the web); its cards and lists fit.
