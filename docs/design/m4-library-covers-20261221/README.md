# M4 · The Library's grid and project covers mockups (2026-12-21)

Two small changes on top of M3's tree. In the Library I keep going to «Exportación» only to look at its grid, since it shows at a
glance how many variants each category has: a compact one goes in the empty space under the clip editor, and the editor's actions move
up beside the controls I use before them. And Overlay lets a Profile have an image as its cover, while Clipper's projects only show
their initials on a gradient. These screens are where both would live (D52). They start from the Desktop as it is now: the Library is
71 A with D241's reasons and D251's chip, the grid is 81 B's, Proyectos is 179 A, and «Editar portada» follows Overlay's own panel, in
the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53).

**State:** drawn on 2026-12-21; I went with 182 B, 183 A and 184 A (D254).

## How to read the mockups

- Static PNGs of 2400 × 1350: 182 at 2048 × 1152 logical pixels, close to a maximized window on my monitor, and 183 and 184 at
  1600 × 900.
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is illustrative**, and so are the covers: the desert, the vortex and the forest are drawn by `build.py`.
- The caption shows 1.1.0, the baseline; the release that brings M4 carries its own number.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 182 | The Library's grid of published clips | Exportación's grid under the editor: [every character](png/182-cuadricula-A1-como-en-exportacion.png), [one character and one category](png/182-cuadricula-A2-un-personaje-y-una-categoria.png) | [In Clipper's look, a panel of its own](png/182-cuadricula-B-compacta-aparte.png) | [As category chips](png/182-cuadricula-C-etiquetas.png) | **B** |
| 183 | A project's cover | As Overlay: [where it is changed](png/183-portada-A1-donde-se-cambia.png), [«Editar portada»](png/183-portada-A2-editar-portada.png), [in Proyectos](png/183-portada-A3-en-proyectos.png), [in the project](png/183-portada-A4-en-el-proyecto.png) | [Without a panel](png/183-portada-B-directa.png) | [In «Ajustes del proyecto»](png/183-portada-C-en-ajustes-del-proyecto.png) | **A** |
| 184 | The cover in the `.cvo` | [It always goes](png/184-cvo-A-con-la-portada.png) | [With a switch](png/184-cvo-B-con-interruptor.png) | It never goes, as now (not drawn) | **A** |

## The same in every 182

- «Guardar cambios» and «Rechazar», or «Aprobar y siguiente», «Saltar» and «Rechazar» on a doubtful clip, sit just below Personaje and
  Categoría, under «Escuchar», «Dividir aquí» and «Unir con el siguiente».
- The grid counts only published clips with a character and a category switched on in the project, what a `.cvo` would hold. It follows
  the character list of the filters: one character's counts, or everyone's together.
- A click on a category filters the Library by it, exactly as choosing it in the category list, which then shows it and clears it.
- A category without published clips shows «—»; one without any clip cannot be clicked.

## Alternatives

- **182 A · Exportación's grid.** The same cells and colors as 81 B, tighter, with as many columns as the panel's width allows, at the
  bottom of the editor's panel. In a small window the panel scrolls down to it.
- **182 B · A panel of its own.** Clipper's look, with the counts in white. It never leaves the screen: in a small window the editor
  above it is what scrolls. As built, the waveform and the grid give up height first, so the decision stays in sight at 1600 × 900.
- **182 C · Chips.** The table's category chips with their counts. The least height, and the hardest to scan, since nothing lines up.
- **183 A · As Overlay.** Hovering the cover in the project's banner shows a pencil; «Editar portada…» is also in the project's «⋯» and in
  Proyectos' row menu. The panel takes an image chosen, dropped or pasted, and frames it by dragging and zooming, with how it will look
  beside it. «Quitar portada» goes back to the initials.
- **183 B · Without a panel.** The pencil opens the file dialog and the image is cut square by its center.
- **183 C · In «Ajustes del proyecto».** A «PORTADA» group with the image and its buttons, also cut by its center.
- **184 A · It always goes.** A project with a cover puts it in each `.cvo` it exports, as the Profile's cover, and Exportación shows how it
  will look in Overlay. Without a cover, the `.cvo` stays as it is now.
- **184 B · With a switch.** The same, with «Incluir la portada» in Exportación, on by default.

## Overlay's import contract for a cover

Read in Overlay's code on 2026-12-21, in place ([S8 contract check](../../crossvoice-clipper/reports/S8-CVO-CONTRACT-20261120.md) §2, §3):
the manifest declares it with role `Cover`, not required, as `images/<id>.png`, and the Profile describes it with the same length and
SHA-256. It is an 8-bit RGBA PNG without interlacing or metadata, at most 2048 pixels per side, 4,194,304 pixels and 8 MiB. A cover that
does not pass is left out with a notice, and the Profile still imports.
