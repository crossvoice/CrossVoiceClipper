# M2 · Large projects mockups (2026-12-17)

Slice M2 of the [roadmap](../../crossvoice-clipper/ROADMAP.md), after the [M2 audit](../../crossvoice-clipper/reports/M2-AUDIT-20261217.md)
A tester added as a source a folder holding about 70.000 audio files,
another project's clips folder, and Clipper kept that project busy copying, detecting the language, transcribing and preparing them,
with no way to pause; I did the same with 5.387 files. Deleting such a project from inside it fails while it works, and Proyectos has
no visible delete, only the Supr key. These screens are the visible part of the slice (D52): a very big folder when it is added, a
folder from Clipper's own library, a pause for the work on the sources, and delete in Proyectos. They start from the 1.1.0 Desktop:
Fuentes is 41 B's table with 170 C's filter and selection (D80, D235), «Añadir fuente» is 42 A with 91 A's chosen folder (D131), the
project banner carries the extraction's pill and buttons as 61 A does, and Proyectos is 01 B without its side detail (D153), in the
settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53), with N1's side menu.

**State:** drawn on 2026-12-17; I went with 176 D, 177 A, 178 B and 179 A with B (D249). Built in both clients in candidate `m2`
(2026-12-18).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the English catalog gets the same texts. Numbers are written as the Spanish interface writes
  them (70.412 files, 12,4 GB).
- **The data is illustrative.** «Rick and Mory 3» is a new project. 176 and 178 add `D:\Series\Archivo de audio`: 70.412 audio
  files, 12,4 GB. 177 picks `Documentos\CrossVoice Clipper\Library\Rick and Mory\clips`, the clips folder of the project «Rick and
  Mory».
- **The time.** Preparing the 70.412 files would take more than a day on this PC. The screens say «más de un día» and give no
  closer figure. The limit is 1.000 files per folder (D249).
- **178 is the same folder a while later:** about 6.250 files copied (1,1 GB of audio, 15 h 37 min at some 9 s each) and 1.234
  prepared. The rows under the folder are a sample of its states at that moment (prepared, analyzing the voices, transcribing, queued,
  detecting the language, copying); the list scrolls on through the rest. The project has no voices yet, so the prepared speech counts
  as «sin reconocer», and each short file shows «1 min», as the Desktop rounds today.
- In 178's paused screens a file stopped half-way shows «En pausa»; prepared and queued files keep their state.
- «Cancelar» with a focus ring is the default button, as in Clipper's other confirmations.
- The caption shows 1.1.0. M2 starts from M1's candidate, whose Fuentes and Proyectos are 1.1.0's; the release that brings M2
  carries its own number.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | D | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 176 | Adding a folder with very many files (Fuentes → «Añadir fuente» → Carpeta) | [Confirm in the dialog](png/176-carpeta-A-confirmar.png) | [Added paused](png/176-carpeta-B-anadida-en-pausa.png) | [Choose how much](png/176-carpeta-C-elegir-cuantos.png) | [Refused](png/176-carpeta-D-rechazada.png) | **D** |
| 177 | A folder inside Clipper's library | [Refused](png/177-biblioteca-A-rechazada.png) | [Warned, then allowed](png/177-biblioteca-B-aviso.png) | — | — | **A** |
| 178 | Pausing the work on the sources | In Fuentes, [working](png/178-pausa-A1-en-fuentes.png) and [paused](png/178-pausa-A2-en-pausa.png) | In the project banner, [working](png/178-pausa-B1-en-el-proyecto.png) and [paused](png/178-pausa-B2-en-pausa.png) | Per folder, [working with its menu](png/178-pausa-C1-por-carpeta.png) and [paused](png/178-pausa-C2-en-pausa.png) | — | **B** |
| 179 | Deleting a project from Proyectos | [«⋯» at the end of each row](png/179-eliminar-A-menu-en-la-fila.png) | [Right click, and a bin on the row](png/179-eliminar-B-clic-derecho.png) | — | — | **A + B** |

## Alternatives

- **176 A · Confirm in the dialog.** Once the folder is picked, «Añadir fuente» counts it: «70.412 archivos de audio y vídeo ·
  12,4 GB» under the chosen folder, then an amber «Esta carpeta es muy grande»: copying, transcribing and preparing them takes more than
  a day on this PC and about 12,4 GB more on disk. The drive's free space sits at the bottom. «Cancelar» is the default; «Añadir
  igualmente» adds the folder as today.
- **176 B · Added paused.** No question: a very big folder enters Fuentes as a source whose files have not started, «● En pausa ·
  70.412 archivos sin empezar», with «Empezar» in its row. A blue strip above the table says that big folders start paused, and why.
  Nothing is copied until «Empezar».
- **176 C · Choose how much.** A's dialog offers «Añadir solo los primeros 500» (the default), «Añadir los 70.412» and «Cancelar».
  The first 500 go by name, about 90 MB; the rest enter as «Excluidos» (D235's filter), to include later.
- **176 D · Refused.** The dialog counts the folder as in A and refuses it in red, in 177 A's style: «Esta carpeta tiene demasiados
  archivos», Clipper adds folders of up to 1.000 files; it suggests a subfolder, or adding the files in parts with «Archivos». Only
  «Elegir otra carpeta…» and «Cancelar».
- **177 A · Refused.** The dialog explains in red: «Esta carpeta es de la biblioteca de Clipper», it keeps the clips of the project
  «Rick and Mory», and adding it would make every clip a new episode; it asks for the folder with the original videos or audio. Only
  «Elegir otra carpeta…» and «Cancelar».
- **177 B · Warned, then allowed.** The same explanation in amber, with «Cancelar» as the default and «Añadir igualmente».
- **178 A · In Fuentes.** A strip between the page's header and the table: «Preparando 1.234 de 70.412», its bar and «Pausar».
  Paused, it turns amber, «En pausa · 1.234 de 70.412 preparados», with «Reanudar». It pauses every source of the project; the
  extraction keeps its own buttons in the banner.
- **178 B · In the project banner.** Where the extraction's pill and buttons sit, in place of «Renombrar» as they are:
  «● Preparando 1.234 de 70.412» and one «Pausar», whose tooltip says it pauses the sources' preparation and the extraction together.
  It shows on every tab of the project. Paused: «● En pausa · 1.234 de 70.412» and «Reanudar».
- **178 C · Per folder.** «Pausar» in the folder's row, and first in its «⋯» menu. Paused, the row's pill reads «● En pausa · 1.234
  de 70.412», with «Reanudar» in the row; the project's other sources keep going.
- **179 A · «⋯» at the end of each row.** Beside «Actividad», every row gets «⋯»: «Abrir» (Intro), «Renombrar» (F2), «Abrir carpeta
  en el Explorador» and, after a separator, «Eliminar proyecto…» (Supr) in red, which opens the existing delete confirmation. A click
  on «⋯» does not open the project. Drawn open on «Rick and Mory 3».
- **179 B · Right click, and a bin on the row.** A right click on a row shows the same menu where the pointer is; the hovered row, or
  the one selected with the keyboard, shows a red bin at its end.
