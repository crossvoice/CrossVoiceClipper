# L3.1 · Categories, templates and settings in the web client · mockups (2026-12-08)

Slice L3.1 of the [roadmap](../../crossvoice-clipper/ROADMAP.md), the first of L3 «Web parity»: what S2 gave the desktop app, in the
browser. After the [L3.1 audit](../../crossvoice-clipper/reports/L3.1-AUDIT-20261208.md). The web client copies the settled screens
(Categories 31 A as D73, D74 and D83 left it, «Ajustes del proyecto» 33 B with D82's «Cambiar plantilla», Settings 15 B with 35 B), so
only what the desktop does not settle is drawn here (D52, D53), in the settled [visual system](../visual-system/VISUAL-SYSTEM.md).

**State:** drawn on 2026-12-08; I went with 131 A, Ajustes with General, Procesado and Biblioteca only, and settled the eight behavior points as written (D150–D152).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350), in L2's neutral browser frame.
- The copy is Spanish, my language. New keys go to both catalogs (D10).
- **The data is illustrative:** projects, folders and sizes are invented.
- Numbering follows L2's 121–125. New styles are in [l31.css](l31.css); `build.py` writes the HTML and `render.ps1` the PNGs.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 131 | Opening a project in the browser | [The tabs it has](png/131-proyecto-A-pestanas-que-hay.png) | [Every tab, the later ones disabled](png/131-proyecto-B-todas-las-pestanas.png) | [A dialog from Projects](png/131-proyecto-C-dialogo-en-proyectos.png) | **A** |

### 131 Opening a project in the browser

In L3.1 the only project tab the browser can show is S2's «Ajustes del proyecto»; Fuentes (L3.2), Voces (L3.3), Extracción (L3.4),
Biblioteca (L3.5) and Exportación (L3.6) come later.

- **A · The tabs it has.** «Abrir proyecto» (or a double click, or Enter) opens the project page with the desktop's hero, and the tab
  bar shows only what exists: Resumen (folder, dates, space, without the buttons of steps that are not there yet) and Ajustes del
  proyecto. Each later slice adds its tab in its place. As D148 point 9: what is not there is not shown.
- **B · Every tab, the later ones disabled.** The same page with the desktop's seven tabs; the ones that are not in the browser yet are
  grey with a lock, and their tooltip says they come in a later version of the browser one and that the desktop app has them meanwhile.
  The whole shape of a project is visible from the start.
- **C · A dialog from Projects.** No project page yet: the project's detail panel in Projects gets «Ajustes del proyecto», which opens
  33 B in a dialog. The project page arrives with L3.2, when there is a second tab.

## Proposed behavior (applies to the chosen alternative)

1. **The sidebar** gains Categorías and Ajustes; Exportación (L3.6) and Incidencias (L3.7) still are not shown.
2. **Categorías** works as the desktop's 31 A: every edit saves itself after a short pause and reaches the projects that use the template
   at once; a pending edit is also saved when the tab is closed or reloaded.
3. **Several tabs:** an edit in one tab shows in the others at once. If two tabs edit the same category, the last saved text stays.
4. **Opening a project** from Projects: «Abrir proyecto» in the detail panel, a double click or Enter, as in the desktop (A and B).
5. **Opening a project in the browser does not start its work in L3.1:** its sources are not acquired, its extraction does not go on,
   and it never stops another project's work. It changes only with L3.2 and L3.4, where the browser shows that work and «open» is
   decided for several tabs. In the desktop app nothing changes.
6. **«Ajustes del proyecto»** as the desktop's 33 B, «Cambiar plantilla» included (D82), and the banner of a project without a template.
7. **Ajustes** as the desktop's 15 B with 35 B: language (it changes every open tab), Procesado and Biblioteca with «Cambiar carpeta».
   The rows of later slices follow the decision (the export folder, the licenses; Incidencias comes with L3.7).
8. **The library** changes from Ajustes, as in the desktop; Projects' library panel keeps «Abrir en el Explorador» only (and the
   unavailable library's banner keeps «Elegir otra carpeta»).
