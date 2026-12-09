# S10 · Error reports and version notice mockups (2026-12-07)

Slice S10 of the [roadmap](../../crossvoice-clipper/ROADMAP.md): consented error reports and the new-version notice, after the
[S10 audit](../../crossvoice-clipper/reports/S10-AUDIT-20261207.md) and the opening decisions D133–D137: reports started as in Overlay,
with the errors and warnings of the last 7 days; the version read from the latest GitHub release. Since S11.4b Clipper sends no
report: «Informar en GitHub» copies the diagnostics ([S11.4b mockups](../s11.4b-github-20261209/README.md), D197), and the report
form (102) and its sheet (104) were removed from this folder. They start from the settled diagnostics window 16 A and the
S9 candidate (D132), in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-12-07; I went with 101 A, 102 B and 103 A and settled the behavior points as written (D138). 102 and 104 were removed in S11.4b (D197).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language. S10 adds its keys to both catalogs (D10).
- **The data is illustrative:** the Mandalorian project with a failed episode; events, versions, the graphics card and the paths are
  invented.
- Numbering continues S9's 91–93. New components are in [s10.css](s10.css); `build.py` writes the HTML and `render.ps1` the PNGs.
  The shared sheet applies to every alternative.

## Screens

| # | Screen | A | B | C | Shared | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 101 | Where a report starts | [«Incidencias» and the diagnostics](png/101-inicio-A-incidencias.png) | [«Informes» with the button on top](png/101-inicio-B-informes.png) | — | — | **A** |
| 103 | The new-version notice | [In the caption](png/103-version-A-titulo.png) | [A banner](png/103-version-B-aviso.png) | [In the footer](png/103-version-C-pie.png) | — | **A** |

## Alternatives

### 101 Where a report starts (D135: as in Overlay)

- **A · «Incidencias» and the diagnostics.** The disabled «Informes» at the bottom of the sidebar becomes «Incidencias», with the
  number of new errors, as Overlay's «Incidencias». It opens the diagnostics window (16 A), whose footer gains «Enviar informe».
  The closest to Overlay.
- **B · «Informes» with the button on top.** The item keeps its name «Informes», without a count. The same window, titled
  «Informes», opens with «¿Algo no funciona o tienes una idea?», «Enviar informe» and «Informes enviados» above the events.

### 103 The new-version notice (D41, D136)

- **A · In the caption.** «Hay una nueva versión disponible: 0.11.0» and «Descargar» next to the version, as Overlay's header. Quiet
  and always visible while Clipper is open.
- **B · A banner.** An information banner at the top of the page, with «Descargar» and «Ahora no» (hidden until the next start). The
  most visible.
- **C · In the footer.** «Nueva versión 0.11.0 · Descargar» in place of the status at the right of the footer.

## Proposed behavior (applies to the chosen alternatives)

1. The sidebar item opens the diagnostics window from any page. In 101 A the count is the errors recorded since the diagnostics
   window was last opened, hidden at zero.
2. What leaves the diagnostics carries Clipper's version and interface language, the Windows version, the graphics card with its
   memory and driver, and the errors and warnings (not the information events) of the last 7 days, the newest 300 at most. The tool
   logs (`diagnostics\models`) never go.
3. Names and paths are replaced: the user's folder and Windows' data folders by `%USERPROFILE%`, `%LOCALAPPDATA%`…; the library and
   export folders by «biblioteca» and «exportación»; the name of each project, file, folder, link, character, template, category and
   export profile by «proyecto 1», «archivo 3»… numbered the same way throughout. The error texts the tools write (the local model, the
   inference engine, FFmpeg, yt-dlp) are removed and say so; Clipper's own text and the kind of failure stay.
4. Once per start, a few seconds after the window opens, Clipper reads the latest release of its GitHub repository, anonymously
   (no data of the PC or the user), with a 10-second limit. A newer version shows the notice; «Descargar» opens that release's page
   in the browser. Without a connection, without a newer version or with an unreadable answer nothing shows and the diagnostics
   record it as information. A draft or pre-release is never offered.
5. The repository's address is set when the repository is created (S11, D133).
