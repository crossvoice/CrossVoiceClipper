# M5 · Duplicate a project mockups (2026-12-21)

Trying another template on the same episodes, or the same characters on new episodes, means starting a project again: adding the
sources, waiting for their audio copies and their transcription, and confirming every voice. These screens duplicate a project with
the parts chosen: its sources, its settings and its confirmed voices (D52). They start from the current Desktop: Proyectos is 01 B
without its side detail and with 179 A with B's «⋯» menu, the dialogs follow 32 B's «Crear proyecto», and Voces is 51 A with D250's
order, in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53), with N1's side menu.

**State:** drawn on 2026-12-21; I went with 185 A, the Library's clips as a fourth part that starts unmarked, 186 A, and voices only with
their sources, so neither 187 (D253). The 185 A screens and the sheet show it as chosen.

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is illustrative**, with the sizes of a test copy of my Futurama project: 158 episodes in a watched folder, 64 h, 8,5 GB
  of audio copies, a database of about 120 MB, 6.842 clips (1,6 GB). The characters and their lines are made up.
- The caption shows 1.1.0, the baseline; the release that brings M5 carries its own number.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 185 | Duplicating a project | By parts: [the menu](png/185-duplicar-A1-menu.png), [the dialog](png/185-duplicar-A2-por-partes.png), [without the settings](png/185-duplicar-A3-sin-los-ajustes.png), [with the clips](png/185-duplicar-A4-con-la-biblioteca.png), [without the sources](png/185-duplicar-A5-sin-las-fuentes.png) | [By purpose](png/185-duplicar-B-para-que.png) | [Inside «Crear proyecto»](png/185-duplicar-C-en-crear-proyecto.png) | **A** |
| 185 | [What each part carries](png/185-que-lleva-cada-parte.png) (common) | | | | as drawn |
| 186 | While it copies, and when it ends | In the dialog: [copying](png/186-copiando-A1-en-el-dialogo.png) and [ready](png/186-copiando-A2-lista.png) | [In the projects list](png/186-copiando-B-en-la-lista.png) | — | **A** |
| 187 | Confirmed voices without their sources | [Without their audio](png/187-voces-sin-fuentes-A-sin-audio.png) | [With a piece of audio each](png/187-voces-sin-fuentes-B-con-su-audio.png) | — | neither: no voices without sources |

## Alternatives

- **185 A · By parts.** «Duplicar…» in the row's «⋯» menu, its right click and the open project's «⋯» opens a dialog with the copy's
  name and one mark per part, each saying what it brings and how much there is: «Fuentes», «Ajustes del proyecto» and «Voces
  confirmadas», marked, and «Clips de la Biblioteca», unmarked. Without the settings, the copy's template is chosen in the same row;
  the voices need the sources, and the clips need the other three. The dialog says where the copy goes and how much disk it takes.
- **185 B · By purpose.** The dialog asks what the copy is for: another path with everything, the same episodes with another template,
  the same characters on other episodes, or choosing the parts.
- **185 C · Inside «Crear proyecto».** The dialog that creates a project offers «Con una plantilla» or «A partir de otro proyecto», with
  the project to start from and a switch per part. «Duplicar…» in the menu opens it filled in.
- **186 A · In the dialog.** It shows the progress with «Cancelar» and ends with what the copy has, «Cerrar» and «Abrir la copia».
- **186 B · In the projects list.** The dialog closes and the copy is a row with its bar and «Cancelar»; Clipper goes on being used.
- **187 A · Without their audio.** The references recognize the characters in new sources and show their text and episode; they are
  listened to in the original.
- **187 B · With a piece of audio each.** The copy also keeps a piece of audio for each reference, about 20 MB here, so they are
  listened to in it.

## What each part means (sheet 185)

- **Fuentes:** files, folders and links with their name and order; each file's audio copy, range and track; its language, detected or
  chosen; its transcription, voice fingerprints and sounds; the files left out. A watched folder is watched in both projects.
- **Ajustes del proyecto:** the template and its switches, noise reduction, «Igualar el volumen de los clips» and composition.
- **Voces confirmadas:** the characters with their strictness, the references (also «con ruido»), «No es de la lista» and the other
  answers, «Todo el audio es de X» included. Only with the sources.
- **Clips de la Biblioteca:** the published, doubtful and rejected clips with their review, the Compositor's lines and which files are
  extracted. Only with the other three; without them the copy waits for its own «Extraer».
- **Never:** the exports and their numbering.
- **Disk.** On one drive both projects share the audio copies' files on disk (hard links), so the copy takes about the size of its
  database; deleting one project leaves the other's audio in place. A drive that cannot share them gets a whole copy, and the dialog
  says how much. Tried on the Futurama test copy: 3,4 s and 138 MB more, or 11,6 s and 1,9 GB with the clips, whose files are always
  copied since an undo writes over them.
- **The original at work.** It goes on; the copy takes what is done at that moment and does the rest itself once it is opened.
- **Name.** «Futurama (copia)», then «Futurama (copia 2)»; it can be changed before.
