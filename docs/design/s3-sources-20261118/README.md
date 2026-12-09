# S3 · Sources and acquisition mockups (2026-11-18)

Slice S3 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). These are the screens S3 needs:
the project's Sources tab, adding a source, and a single file's preview, range and language.
They evolve the chosen SD screen 03 A (D55) on the built S2 candidate (D75), in the settled
[visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-11-18; I went with 41 B, 42 A (with C) and 43 A, and settled
the proposed behavior (D80).

## What S3 has to show

- Local video or audio files, folders, and individual YouTube or Twitch links downloaded
  locally (D25). Playlists, live streams and DRM content are refused.
- A lossless audio copy of every source in the project (D76), identified by its content, never
  by a path.
- Watched folders (D78).
- A preview and an optional range for a single file.
- Automatic language detection per source, with manual correction (D18), weighing several
  pieces of the audio (S1 report, finding 7).
- The tools that acquisition needs: FFmpeg and Deno pinned, and a yt-dlp that updates itself,
  verified (D77).
- Typed errors in the S0 pattern: a banner for a page condition, the error at the action (D58).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language. S3 adds its keys to both catalogs (D10).
- **The data is illustrative.** Mandalorian has a watched folder «Temporada 1» where a ninth
  episode has just appeared, a video file and a YouTube trailer still downloading. Escape from
  Tarkov has the acceptance project's kind of link (D49): a Russian YouTube video whose detected
  language is doubtful, and a recording of my own raid. Titles, channel, paths and sizes
  are invented; sizes follow D76 (about 3 MB per minute of FLAC).
- The shell is the S2 candidate as S3 would leave it (version 0.4.0 here): the «Fuentes» tab is
  enabled; «Voces» to «Biblioteca» stay grey until S4–S7.
- Numbering continues S2's 31–35. New components are in [s3.css](s3.css); the chosen ones move
  into `clipper.css` and `VISUAL-SYSTEM.md` after the choice.
- One PNG is a sheet of states shared by every alternative of screen 41.

## Screens

| # | Screen | A | B | C | Sheet | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 41 | Sources tab | [List and detail](png/41-fuentes-A-lista-detalle.png) | [One table](png/41-fuentes-B-tabla.png) | — | [States](png/41-fuentes-hoja-estados.png) | **B** |
| 42 | Add a source | [Dialog with three choices](png/42-anadir-A-dialogo.png) | [Add band on the page](png/42-anadir-B-barra.png) | [No sources yet](png/42-anadir-C-sin-fuentes.png) (complements A or B) | — | **A** with C |
| 43 | Preview, range and language | [Waveform with a range](png/43-tramo-A-onda.png) | [Player with marks](png/43-tramo-B-reproductor.png) | — | — | **A** |

## Alternatives

### 41 Sources tab

- **A · List and detail.** SD's 03 A refined: the sources on the left, each with its state; the
  selected source on the right. A folder shows its watch mark, its language and one row per
  episode with its own state. Quick to follow one source; one source at a time.
- **B · One table.** Every source as a row, with folders unfolding into their episodes, and the
  language changed in the row. Everything is seen at once; a file's preview and range open in a
  side panel.
- **Sheet (both):** a link downloading; a refused link with its reason; the same audio added
  twice; language waiting for the models; a watched folder that is not available; a file with no
  audio; no space to copy; removing a source; the tools on the Models page.

### 42 Add a source

- **A · Dialog with three choices.** «Añadir» opens a dialog: Archivos, Carpeta or Enlace. A link
  is checked as soon as it is pasted and shows its title, length and the size of its audio
  before it is added.
- **B · Add band on the page.** A drop zone with «Elegir archivos…» and «Elegir carpeta…», and a
  link field always visible above the sources. Fewer clicks; takes some height.
- **C · No sources yet.** Complements A or B: an empty project shows the three ways in the middle
  of the tab, with the drop zone.
- In every alternative, files and folders can be dragged onto the tab, and Ctrl+V pastes a link.

### 43 Preview, range and language of one file

Both show the language check of a doubtful detection and a range on a link source.

- **A · Waveform with a range.** The whole audio as a waveform, with blue edges to drag and the
  range's times in two fields. The intro and the credits are easy to see and leave out.
- **B · Player with marks.** A compact player: listen, stop where the wanted part starts and
  press «Marcar el inicio aquí», then the same for the end. Lighter, with no waveform to compute.

## Proposed behavior, settled (D80)

These answers are drawn in every alternative. Each one can be changed independently of the
screen choice.

1. **Adding.**
   - Each file picked is its own source; picking several files adds several sources.
   - A folder is one source with one row per file, and includes its subfolders.
   - A link is one video. It is checked before it is added: playlists, live streams, protected
     or private videos and other sites are refused with their reason, and no browser cookies or
     sign-in are used.
   - Accepted files: any video or audio FFmpeg can read that has an audio track.
2. **The audio copy (D76).** Every file is copied as 48 kHz mono FLAC into the project's folder.
   Links download only their audio, not the video. The original is never modified, and once the
   copy exists the original can be moved, deleted or disconnected.
3. **Identity by content.** A source and each of its files are identified by their audio
   content. The same audio added twice is refused and the screen says where it already is;
   renaming or moving a file does not duplicate it.
4. **Stages and states.** «Descargando» (links only), «Copiando audio», «Detectando idioma» and
   «Lista para preparar». Preparation of the voices starts in S4; until then a ready source
   waits there. A problem stays in its source or file and never stops the others (the prototype
   let one disconnected source block every source).
5. **Language (D18).**
   - It is detected per file from five pieces spread over the audio, not from the beginning.
   - When the pieces disagree, it shows «poco seguro» with a check to confirm or change it.
     A doubtful language does not block anything.
   - A folder shows the language its files share, or «Varios»; changing it changes all its
     files, and a single file can be changed in its row.
   - A language chosen by hand is never replaced by detection.
   - Detection needs the audio models (S1); until they are installed the source waits for them.
6. **Range.** Only for a single file or a link; «Todo el contenido» by default. The preview
   plays the project's audio copy, audio only.
7. **Watched folders (D78).**
   - The open project's folders are watched; when a project opens, Clipper first adds what
     appeared while it was closed.
   - A new file is added once it has stopped growing, so a file still being copied is not taken
     half-written.
   - A file removed or renamed in the folder keeps its copy and its row in the project: nothing
     is deleted on its own. A file renamed or moved inside the folder is recognized by content.
   - A folder that is not available shows a warning on the source; what is copied stays ready,
     and watching resumes when the folder comes back.
8. **Removing a source.** After a confirmation with «Cancelar» as the default, its audio copy
   goes to the Windows Recycle Bin, as deleting a project does (D58). Originals are never touched.
9. **Tools (D77).**
   - FFmpeg and Deno are pinned and verified in the model catalog and download with the engine
     at first start: about 150 MB more on screen 22 B.
   - yt-dlp downloads the same way and then updates itself from its official releases with
     their signed checksums, at most once a day or when a link fails.
   - The Models page shows them as one row, «Herramientas de audio y enlaces».
10. **Disk.** The project banner's size includes the audio copies. Missing space is a banner on
    the page, and the copy resumes on its own once there is room.

## Open technical points, measured during S3

- FFmpeg's Windows build and license (an LGPL build is preferred), and the exact sizes.
- How yt-dlp's own update checks the signed checksums, and where its updated copy lives.
- The detection of five pieces: piece length, positions and the threshold for «poco seguro»,
  measured on the S1 fixtures, including the Tarkov excerpt that the first piece got wrong.
- The audio fingerprint used for identity: a hash of the decoded audio, so the same audio in
  two containers is recognized, at an acceptable cost for long files.

## The built candidate

Rendered off screen by `tools/ui-render --s3` from the S3 candidate's real views, with a real
Host, the real tools and models and the S1 excerpts as sources (2026-11-19). Every state shown
was reached by the real chain: copies, language detection, the link check and the stored range.

| Screen | Spanish | English |
| --- | --- | --- |
| 41 B while copying | [41B-copiando-es](candidate/41B-copiando-es.png) | — |
| 41 B ready | [41B-fuentes-es](candidate/41B-fuentes-es.png) | [41B-fuentes-en](candidate/41B-fuentes-en.png) |
| 42 C no sources | [42C-sin-fuentes-es](candidate/42C-sin-fuentes-es.png) | — |
| 42 A checked link | [42A-anadir-enlace-es](candidate/42A-anadir-enlace-es.png) | — |
| 42 A refused playlist | [42A-enlace-rechazado-es](candidate/42A-enlace-rechazado-es.png) | — |
| 43 A range | [43A-tramo-es](candidate/43A-tramo-es.png) | [43A-tramo-en](candidate/43A-tramo-en.png) |
| Tools on the Models page | [21A-herramientas-es](candidate/21A-herramientas-es.png) | — |

The full set is in `.local/evidence/s3-20261118/screens`. Tooltips, menus, drag and drop and the
dialogs' darkened window are not drawn off screen.

The renders were made after the review's corrections. Its ✓ to confirm a doubtful
language in its row does not show, since no rendered file was doubtful.

## The open technical points, resolved during the build

- **FFmpeg:** no LGPL Windows build has permanent versioned links, so the catalog pins gyan's
  GPLv3 essentials build 9.0.2, which Clipper runs as a separate program (Technical Architecture
  §10). The 150 MB estimate became 172 MB to download.
- **yt-dlp's update:** its own `-U` does not check the signature, so Clipper checks the OpenPGP
  signature of the release checksums with yt-dlp's pinned key before it replaces yt-dlp.exe.
- **Five pieces:** 30 s each, centered on evenly spread points; a piece counts at 0.7 or more;
  doubtful under three agreeing or 75 %. Measured on the S1 excerpts. After my check,
  doubtful only when no piece counts or the clear pieces disagree (D81).
- **Identity:** the SHA-256 of the decoded 48 kHz mono samples, computed in the same FFmpeg pass
  that writes the FLAC, plus the hash of the original's bytes as a quick check.
