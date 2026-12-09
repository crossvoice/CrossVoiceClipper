# S9 · Robustness mockups (2026-12-07)

Slice S9 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). S9 is mostly invisible work (retention, recovery and
hashing, see the [S9 audit](../../crossvoice-clipper/reports/S9-AUDIT-20261207.md)); these are the screens it changes:
choosing the audio track of a file that brings several (D129), what can happen with tracks, and the notices and messages
S9 adds or corrects. They start from the settled S3 dialog 42 A and the S8 candidate (D122, D126), in the settled
[visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-12-07; I went with 91 A and settled the eleven behavior points and the nine notices as written (D131).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language. S9 adds its keys to both catalogs (D10).
- **The data is illustrative:** a «Temporada 2» folder of Mandalorian with 8 episodes, each with three tracks (English 5.1,
  Spanish 5.1 and the director's commentary); files, durations, paths and model sizes are invented or rounded.
- Numbering continues S8's 81–84. New components are in [s9.css](s9.css); `build.py` writes the HTML and `render.ps1` the
  PNGs. Shared PNGs apply to every alternative.

## Screens

| # | Screen | A | B | C | Shared | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 91 | Choosing the audio track | [A step inside «Añadir fuente»](png/91-pista-A-paso-anadir.png) | [A dialog of its own](png/91-pista-B-dialogo-propio.png) | [One row per file](png/91-pista-C-tabla.png) | — | **A** |
| 92 | What can happen with tracks | — | — | — | [Shared](png/92-pistas-hoja-estados.png) | — |
| 93 | Notices and corrected messages | — | — | — | [Shared](png/93-avisos-hoja.png) | — |

## Alternatives

### 91 Choosing the audio track (D129)

- **A · A step inside «Añadir fuente».** After choosing files or a folder, the dialog stays open with «Pista de audio»: one
  row per track with its language, channels and title, «pista principal», and «Escuchar». Dropping or pasting files that
  bring several tracks opens this same dialog at this step. The least new: the dialog the user already knows grows a step.
- **B · A dialog of its own, only when needed.** «¿Qué pista de audio usamos?» appears after «Añadir fuente», a drop or a
  paste, with each track as a card: its language large, its details, a strip of its sound and «Escuchar 10 s». The most
  visual, and the easiest when the file names no languages.
- **C · One row per file.** «Pistas de audio» lists every added file that brings several tracks, each with its own choice,
  plus «Para todos: la pista en <idioma>» and «Aplicar». The best for loose files of different origins; heavier for the
  usual case of one series.

## Proposed behavior (applies to the chosen alternative)

1. Clipper reads the tracks of every file it is given (language, title, channels and which is the main one). A file with
   one track is added at once, as now (92 case 1).
2. The question appears whether the files come from «Añadir fuente», a drop or Ctrl+V.
3. A track is named by its language in the interface language, its channels (mono, estéreo, 5.1) and its title when it has
   one; the main track is the one the file marks as default, or the first. A track with no language is «Pista n» with
   «idioma sin indicar» (92 case 2).
4. «Escuchar» plays 10 s from the middle of that track, decoded by the Host as S4's listening.
5. The main track is chosen to start with.
6. A folder is chosen by language for all its files, and the files that appear later follow it. A file without that
   language uses its main track and its row says so (92 cases 3 and 4). In a folder whose files name no languages, the
   track is chosen by its number.
7. The source keeps the choice; the file's preview says which track it uses (92 case 5).
8. The same file with another track is another source, because its audio differs; adding it again with the same track is a
   duplicate, as now.
9. To use another track later, the source is removed and added again: another copy, prepared and extracted again (D129,
   92 case 6).
10. YouTube and Twitch links keep the video's main audio.
11. «Cancelar» adds nothing.

## Notices and messages (93)

No alternatives: each follows a settled component (S0's banner, S7's error at the action).

1. **A library move interrupted** before the switch: at the next start everything already moved goes back and the Projects
   page says so once.
2. **A library move interrupted after the switch:** the old copy is finished being removed, and the page says so once.
3. **«Ver diagnóstico»** next to an error at the action whose help points to the diagnostics, in every tab and dialog.
4. **«Reintentar» repeats what failed:** after a failed rejection it rejects again (before, it saved the clip, which approved
   a pending one).
5. **A failure outside any action** shows the general banner with «Ver diagnóstico» instead of nothing.
6. **The measured GPU memory** of a model is kept after its first load and shown instead of the estimate from its files.
7. **The «Modelo local» box of a paused file** keeps its answers across a restart, and the file goes on from where it was.
8. **The first start** shows «Ver diagnóstico» next to a failed download, since Settings cannot be reached then.
9. **A start failure before the window** shows a plain localized message with the diagnostics folder, not the technical
   text.

Not drawn because nothing visible changes: a Recycle Bin delete that Windows would make permanent is refused instead of
showing Windows' own prompt, and follows the existing paths (the project's «Eliminar para siempre» of D58; source copies and
earlier export files are deleted, as now). The titles that showed «{name}» show the project's name.
