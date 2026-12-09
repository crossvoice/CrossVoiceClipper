# S11.1 · Release readiness mockups (2026-12-09)

Slice S11.1 of the [roadmap](../../crossvoice-clipper/ROADMAP.md) (D172), after the
[S11 audit](../../crossvoice-clipper/reports/S11-AUDIT-20261209.md) and my opening choices D172–D175: the application
icon that the installers, the menus and the browser need (the repository has none), the licenses in the browser (D151, D170 left them
for S11; Apache-2.0 with a NOTICE, D175), the page for a used launch address (NEXT_STEPS), and a graphics card below the floor, which
now warns instead of refusing (D174). They start from the finished L3.7 candidate (D171), in the settled
[visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-12-09; I went with 111 A, 112 A, 113 B and 114 A (D176).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; every new text goes to both catalogs (D10).
- **The data is illustrative:** the graphics card, the versions and the paths are invented or approximate; the licenses are those of
  the audit §4, to be checked against each pinned version while building.
- Numbering starts a new hundred for S11. New components are in [s11.css](s11.css); `build.py` writes the HTML and `render.ps1` the
  PNGs. Pages other than 111 draw icon B where an icon shows; the chosen icon replaces it.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 111 | The application icon | [The brand mark](png/111-icono-A-la-marca.png) | [The blue wave](png/111-icono-B-la-onda-azul.png) | [The clip](png/111-icono-C-el-clip.png) | **A** |
| 112 | The licenses in the browser | [A dialog with the list](png/112-licencias-A-dialogo.png) | [The text in a new tab](png/112-licencias-B-pestana.png) | — | **A** |
| 113 | A used launch address | [Plain text](png/113-direccion-A-texto.png) | [A card with the steps](png/113-direccion-B-tarjeta.png) | — | **B** |
| 114 | A graphics card below the floor | [An amber warning](png/114-gpu-A-aviso.png) | [Blocked until «Probar de todos modos»](png/114-gpu-B-probar.png) | — | **A** |

## Alternatives

### 111 The application icon

One icon for the WPF app's exe and windows, the Start menu and the optional shortcuts (both point at the same exe), the installer, the
Linux menu entry and the browser tab (the web client's `favicon.svg` today shows the brand mark). The sidebar's brand mark stays (or,
with C, gets the same clip shape).

- **A · The brand mark** on a dark tile: what Clipper already shows inside; at 16 px the two squares merge.
- **B · The blue wave:** the blue square of the mark alone, with a thicker wave. The most legible at 16–24 px.
- **C · The clip:** a wave with one piece marked by brackets, in blue: what Clipper does. New next to the current mark.

### 112 The licenses in the browser

The Desktop already has Ajustes' «Licencias de terceros» row (S0/S2), which opens `THIRD-PARTY-NOTICES.txt` in the system's text
editor. In both alternatives the row becomes «Licencias», with a text that names Clipper's own license, and the file gains, at its top,
Clipper's Apache-2.0 line and the NOTICE (D175), and the components the first start downloads (audit §4).

- **A · A dialog with the list:** «Ver licencias» opens a dialog with Clipper's license, «Incluido en Clipper» and «Se descarga al
  primer inicio», each with its version, license and «Ver texto»; «Copiar todo». The Desktop gets the same list in a window. More
  work (a structured list kept beside the text file).
- **B · The text in a new tab:** «Ver licencias» opens a new browser tab where the Host serves the same `THIRD-PARTY-NOTICES.txt` the
  Desktop opens, as text. The Desktop does not change. One file, one source of truth.

### 113 A used launch address

Today a launch address that was already used, or older than 60 s, or opened in another browser, gets a bare 403 from the Host (the
browser shows its own error page). The page can only show while that Clipper is running; a closed Clipper leaves the browser's own
«cannot connect» page, which no page of Clipper's can replace. It never gives access: the address stays refused (L1's loopback rules).
Its language follows the browser's.

- **A · Plain text:** two sentences without styling, the smallest change to the Host's refusal.
- **B · A card with the steps:** Clipper's look, the icon, why the address no longer works and how to open a new tab on Windows and on
  Linux.

### 114 A graphics card below the floor (D174)

Below the floor means an NVIDIA card with a compute capability under 8.6 or under 8 GB (`GpuRequirement`), for example an RTX 2070.
Today such a card gets the same red «Clipper necesita una tarjeta gráfica compatible» as a PC without one, and downloading, loading the
model and extracting are blocked. With D174 they are allowed after a warning:

- **A · An amber warning:** the banner and the card's state turn amber («por debajo del mínimo»); download, «Cargar ahora» and
  extraction work as with a compatible card. The banner stays while the card is below the floor. The first start shows the same
  warning and the download starts as usual.
- **B · Blocked until «Probar de todos modos»:** as today, red and blocked, with a button that unblocks it; afterwards the warning turns
  amber as in A and Clipper remembers the choice.

In both: a PC with no NVIDIA card, or a driver too old, keeps today's red message (nothing can run there); the engine's own check after
the download stays the real test, and its failure shows as today. A card that the CUDA 12.8 build cannot run at all (an architecture
older than the PyTorch and CTranslate2 builds support) is checked while building and, if such cards exist among the «below the
floor» ones, stays red too.
