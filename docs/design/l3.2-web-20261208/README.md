# L3.2 · Sources in the web client · mockups (2026-12-08)

Slice L3.2 of the [roadmap](../../crossvoice-clipper/ROADMAP.md), the second of L3 «Web parity»: what S3 and S9 gave the desktop app for
sources, in the browser. After the [L3.2 audit](../../crossvoice-clipper/reports/L3.2-AUDIT-20261208.md). The web client copies the settled
screens (Fuentes 41 B with S4's 53 A columns, «Añadir fuente» 42 A and 42 C with S9's 91 A track step, the preview, range and language
panel 43 A), so only what the desktop does not settle is drawn here (D52, D53), in the settled [visual system](../visual-system/VISUAL-SYSTEM.md).

**State:** drawn on 2026-12-08; I went with 141 A and 142 A, and settled the eight behavior points as written (D156–D158).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350), in L2's neutral browser frame.
- The copy is Spanish, my language. New keys go to both catalogs (D10).
- **The data is illustrative:** projects, folders and sizes are invented.
- Numbering follows L3.1's 131. New styles are in [l32.css](l32.css); `build.py` writes the HTML and `render.ps1` the PNGs.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 141 | «Abrir» a project with several tabs | [The tab that opens takes the work](png/141-abrir-A-la-ultima-manda.png) | [It asks first](png/141-abrir-B-pregunta.png) | [The working project keeps it](png/141-abrir-C-el-primero-sigue.png) | **A** |
| 142 | Adding files from the browser | [Clipper's window, and a drop uploads](png/142-anadir-A-explorador-y-subir.png) | [Clipper's window only](png/142-anadir-B-solo-explorador.png) | [The browser's window uploads](png/142-anadir-C-subir-con-el-navegador.png) | **A** |

### 141 «Abrir» a project with several tabs

Clipper copies, detects, watches, prepares and extracts only the project it has open (D40, D128); opening another one pauses the first
one's work. The desktop app shows one project at a time, so it never meets the question. In the browser, two tabs can show two projects.
In every alternative, closing a tab stops nothing (D144), and the desktop app does not change.

- **A · The tab that opens a project takes the work.** As in the desktop: opening a project works on it. If another tab showed another
  project, that tab's project waits, and that tab says so with «Trabajar aquí» (drawn: the Escape from Tarkov tab after Mandalorian was
  opened in another tab).
- **B · It asks first.** Opening a project while another tab's project has work running (copying, preparing or extracting) asks
  «Trabajar en Mandalorian» or «Solo mirar». With nothing running in the other one, it opens and works without asking.
- **C · The working project keeps it.** A project opened while another tab's project has work running opens only to look: its tab says
  so with «Trabajar aquí», and it starts working by itself when the other one's work ends or its tab closes. With nothing running, it
  works at once.

### 142 Adding files from the browser

A browser never gives Clipper the path of a file: its own file window and a drop from the file manager give only the contents. Clipper's
folder window (121 A, L2) does give paths, because the Host reads the PC's folders. With a path, Clipper works as in the desktop: it does
not read again a file it already has, the row opens the original's folder, a folder is watched, and the audio tracks are asked before adding.
A file without a path has to be **uploaded**: Clipper keeps it until its audio copy is made (D76) and then deletes it; its row cannot open the
original's folder, and a copy deleted outside Clipper cannot be made again from it.

- **A · Clipper's window, and a drop uploads.** «Archivos» and «Carpeta» open Clipper's window (files can be chosen several at a time with
  Ctrl or Shift, only video and audio are listed). Dropping files from the file manager onto the page uploads them, with their bar in the
  row. A dropped folder shows how to add it with «Carpeta».
- **B · Clipper's window only.** As A, but nothing is uploaded: a drop shows how to add the files from «Añadir fuente».
- **C · The browser's window uploads.** «Archivos» opens the browser's own file window and uploads what is chosen, with a bar per file;
  «Carpeta» keeps Clipper's window, so a folder is still watched. A drop uploads too.

## Proposed behavior (applies to the chosen alternatives)

1. **Fuentes** joins the project's tabs between Resumen and Ajustes del proyecto (D150), as the desktop's 41 B with S4's columns (the
   state shows the preparation once a file is copied, and «Voces que se oyen»), and a project with a template opens on it, as in the
   desktop. Resumen gains the «Añadir fuentes» step of the desktop's summary.
2. **«Añadir fuente»** as the desktop's 42 A, with 42 C for a project without sources: the link checked as it is typed and refused with
   its reason, and the «Pista de audio» step of 91 A with «Escuchar» when files bring several tracks.
3. **The preview** of a single file or link as 43 A: the waveform with blue range edges to drag, «Archivo entero» or «Solo un tramo»,
   the two time fields, the range saved by itself, the language with ✓ for a doubtful one; the audio plays in the browser.
4. **Opening a project** follows 141. In every alternative: a tab that goes back to Projects lets its project stop working only when no
   other tab shows it, as the desktop does when it goes back to Projects; closing a tab or the browser stops nothing (D144), and the
   browser version closes 30 s after its last tab only once that work is done (D154).
5. **Pasting a link** with Ctrl+V on the tab opens «Añadir fuente» on it, as in the desktop.
6. **The row's menu:** «Reintentar» for failed files, «Abrir carpeta» (the original's folder in the system's file manager, for sources
   with a path) and «Quitar» with its confirmation; the copy goes to the Recycle Bin or the Trash, as in the desktop.
7. **Several tabs on the same project** show the same table, moving at once; a language or a range changed in one shows in the others.
8. **The page conditions** as the 41 sheet: the tools still downloading, the language models missing, a full disk, and «ya está en el
   proyecto» for a repeated file.
