# S8 · Exports mockups (2026-11-20)

Slice S8 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). These are the screens S8 needs: exporting a
project with an export profile (D17, D29), the global export profiles page, what can happen while exporting,
and what an export writes (file names, catalog and the Overlay page). They start from the chosen SD screens
07 A (an export panel beside the Library) and 10 (export profiles) (D55, D56), on the finished S7 candidate
(D115), in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-11-20; I went with 81 B and 82 B (D120) and settled the sixteen behavior
points with points 3 and 4 changed (D121).

## What S8 has to show

- The four built-in export profiles (D29) and profiles of the user's own, with the encoding of D45: Opus with
  Overlay's parameters, WAV and FLAC lossless at 48 kHz mono.
- The fixed file names `Character_categoryN_text.ext` (D26), with the words of a name joined (D119).
- The catalog in JSON and CSV with the fields of D48 (D30).
- The minimal `.cvo` (D23, D27, D46): one character on one page, its categories as Voicelines with their
  clips as variants, Opus audio, the Classic style only (D116), checked against Overlay's import in the
  [contract check](../../crossvoice-clipper/reports/S8-CVO-CONTRACT-20261120.md).
- One global export folder with a subfolder per project and profile (D117), and exporting again
  synchronizing the folder (D118).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language. S8 adds its keys to both catalogs (D10).
- **The data is illustrative.** Mandalorian (Game communication, 18 categories) has 174 clips: 128
  published, 43 pending and 3 rejected. Mando has 71 published clips in 14 categories, 2 of them longer than
  10 s, so his `.cvo` has 14 Voicelines and 69 variants. Lines, translations, dates and paths are invented;
  «MP3 para Discord» is an example of a profile of the user's own.
- The shell is the S7 candidate as S8 would leave it (version 0.8.0 here): «Exportación» in the side
  navigation opens the export profiles.
- Numbering continues S7's 71–74. New components are in [s8.css](s8.css); the chosen ones move into
  `clipper.css` and `VISUAL-SYSTEM.md` after the choice. `build.py` writes the HTML and `render.ps1` the
  PNGs.
- Shared PNGs apply to every alternative and are drawn in the style of 81 A.

## Screens

| # | Screen | A | B | C | Shared | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 81 | Exporting a project | [Export tab in the Library's panel](png/81-exportar-A-panel-biblioteca.png) | [A project tab «Exportación»](png/81-exportar-B-pestana.png) | [A dialog from the Library](png/81-exportar-C-dialogo.png) | — | **B** |
| 82 | Export profiles (global) | [List and detail](png/82-perfiles-A-lista-detalle.png) | [Table and dialog](png/82-perfiles-B-tabla-dialogo.png) | — | — | **B** |
| 83 | What can happen while exporting | — | — | — | [Shared](png/83-exportar-hoja-estados.png) | — |
| 84 | Names, catalog and the Overlay page | — | — | — | [Shared](png/84-nombres-catalogo-cvo.png) | — |

## Alternatives

### 81 Exporting a project

- **A · An Export tab in the Library's panel.** SD 07 A on S7's Library: the right panel, which holds the clip
  editor (71 A), gets two tabs, «Clip» and «Exportar». «Exportar» shows the profile, the character, what will be
  generated, what stays out and the destination, with the table still on the left. Closest to the chosen
  SD screen; the editor and the export share the panel.
- **B · A project tab «Exportación».** A tab of its own after «Biblioteca»: the profiles as cards on the left
  with the character and destination, and on the right a preview of the Overlay page the `.cvo` will create
  (each Voiceline with its number of variants), what stays out and the previous exports. The most to see
  before exporting; one more tab.
- **C · A dialog from the Library.** «Exportar…» beside the project's name opens a dialog with the profiles as
  cards, the character, the summary and the destination; the Library and its editor do not change. Fewest
  changes to S7's screen; nothing of the export stays visible after closing it.

### 82 Export profiles (global)

- **A · List and detail.** SD 10 as chosen: the profiles on the left, the selected one on the right. A
  built-in profile is read-only with «Duplicar para personalizar»; a profile of the user's own is edited in
  place (name, target, format, quality, sample rate), saved at once, with «Duplicar» and «Eliminar».
- **B · Table and dialog.** One table of every profile with its target, format and last use; «Editar» opens
  the same fields in a dialog with «Guardar». Built-in profiles only offer «Duplicar».

### Shared

- **83 · What can happen while exporting.** Progress with «Cancelar», a finished `.cvo` and how it is imported
  into Overlay, exporting a folder again (D118), what stays out of a `.cvo`, a character with nothing to
  export, a failed export, the export folder in Ajustes (D117), exporting while extraction runs, and exporting
  a `.cvo` again.
- **84 · Names, catalog and the Overlay page.** File names with joined words (D119), the catalog in JSON and
  CSV (D30, D48), the folders (D117), and what the `.cvo` holds (D23, D46, D116).

## Proposed behavior to confirm

1. **Only published clips.** An export takes the published clips only: pending clips wait for review (D24)
   and a rejected clip is never exported (D108). The export says how many pending clips stay out.
2. **One page, Classic, nothing else (D27, D46, D116).** A `.cvo` holds one character: a Profile named
   «Character · Project» with one page named after the character, its categories as Voicelines in the
   template's order and their clips as variants. Appearance in the Classic style, with Overlay's default
   values for the rest; no shortcuts, cover, description or tactical keys. Voicelines play their variants at
   random, Overlay's default for a new Voiceline.
3. **Every active category becomes a Voiceline (decided 2026-11-20).** A category with no published
   clip of that character still becomes a Voiceline, empty, so it can be filled in Overlay; the export
   says which ones are empty. Proposed first: leaving them out.
4. **Clips longer than 10 s go into the `.cvo` too (decided 2026-11-20).** Overlay flags
   them where needed: its import shows them for trimming. Proposed first:
   leaving them out and listing them.
5. **Overlay's Opus (D45).** Opus is encoded from the 48 kHz mono masters with Overlay's parameters: 96 kbps,
   VBR, complexity 10, 20 ms frames, the `audio` application, written as `.opus`. WAV is the master itself;
   FLAC is lossless at 48 kHz mono.
6. **Variant names.** Each variant is named after its file without the extension, as in my Squire Boy Profile (`SquireBoy_Yes_01`), for example `Mando_follow3_stay_close_and_keep_your_head_down`.
7. **Audio folders.** An audio-folder export takes every character by default, or the one chosen, into one
   folder: `<export folder>\<Project>\<Profile>` (D117). The names carry the character. The catalog is
   `catalog.json` and `catalog.csv` in the same folder.
8. **File names (D26, D119).** The character's and category's words are joined, each word after the first
   starting with a capital letter, without accents (`No ammo` → `NoAmmo`, `Señor Ñu` → `SenorNu`); letters with
   no Latin form are dropped, and a name left empty uses its position (`Character2`, `Category5`). The text is
   the clip's original text, lowercase, without punctuation, up to 80 characters; a special sound has no text
   (`Mando_laugh2.wav`).
9. **Stable numbers (D118).** A clip's number is fixed the first time it is exported to a folder and never
   changes there; a new clip takes the next number after the highest ever used in that folder, so a number
   is never reused for another clip. A clip edited in the Library keeps its number; if its text changed, the
   end of its name changes.
10. **Synchronizing (D118).** Exporting again to the same folder adds the new clips, rewrites the edited ones
    and moves to the Recycle Bin the files of clips that are no longer published. Only files listed in
    Clipper's catalog are touched; anything else in the folder stays. The summary counts each group.
11. **Exporting a `.cvo` again** replaces the previous file without asking (the old one goes to the Recycle
    Bin), since the folder follows the Library. Importing it again into Overlay creates another Profile;
    Overlay does not update the previous one.
12. **Cancel and failures leave things as they were.** New files are written under temporary names and put
    in place at the end, with the catalog last; a cancel, a full disk or a missing folder leave the folder as
    before, with the reason at the action and «Reintentar».
13. **The catalog (D30, D48).** Per clip: file, character, category, text, translation in the interface
    language, source (file name, or the link for a link source), start and end in the source in seconds,
    duration, approval (person or system), classifying model, date and the SHA-256 of the exported file. The
    JSON is versioned (`"format": "crossvoice-clipper-catalog", "version": 1`). The CSV is UTF-8 with a BOM;
    with the interface in Spanish it uses «;» and a decimal comma, so Excel opens it in columns, and in
    English «,» and a decimal point.
14. **The export folder (D117).** Set in Ajustes, next to the library folder, by default
    `Documentos\CrossVoice Clipper\Exportaciones`; the Export panel shows it and «Cambiar» changes the same
    setting. Changing it does not move what was exported.
15. **Profiles of your own (D17).** «Nuevo perfil» or «Duplicar» on any profile: a name, the target (audio
    folder or `.cvo`), a format among WAV, FLAC, Opus, MP3, OGG Vorbis and AAC (`.m4a`), the quality (bitrate
    for the lossy formats) and the sample rate (48 or 44.1 kHz); always mono, like the clips. A `.cvo` profile
    always uses Overlay's Opus. Built-in profiles cannot be edited or deleted; deleting a profile of your own
    leaves its exported folders.
16. **In the background.** An export runs in the Host and does not stop the extraction queue; what is
    published later goes into the next export. The panel remembers the last profile and character of each
    project, and «Abrir la carpeta» opens the destination.

## Rebuilding

From this folder, on Windows with Python 3 and Microsoft Edge:

```powershell
python -I build.py
```

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\render.ps1
```
