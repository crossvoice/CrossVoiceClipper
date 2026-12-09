# S2 · Categories, templates and settings mockups (2026-11-18)

Slice S2 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). These are the screens S2 needs:
the global Categories and templates page, project creation with a template, the project's
category switches and audio override, the template update with its impact preview, and the
new global settings. They evolve the chosen SD screen 08 A (D55) and S0's screens 13 A,
15 B and 17 B (D58), on the built S1 candidate (D68), in the settled
[visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-11-18; I went with 31 A, 32 B (with C), 33 B, 34 B and 35 B (D69).
In the S3 check, templates lost their versions (D83): screen 34 B, the draft marks and the
publish bar of 31 A are gone, and 33 B gained «Cambiar plantilla» (D82).

The built-in category definitions drawn here are illustrative. Their draft for my
review (D43) is in
[reports/s2-category-definitions](../../crossvoice-clipper/reports/s2-category-definitions/REVIEW.md).

## What S2 has to show

- One global category catalog organized in versioned templates (D12, D21), with the built-in
  «Game communication» and «Squire Boy» (D28).
- Project creation from a template, per-project category switches (D36), and the template
  update with an impact preview (D21).
- Global defaults: audio settings with a per-project override (D14), the voice threshold
  default (D15) and the clip duration limit (D19).
- Typed errors in the S0 pattern: a banner for a page condition, the error at the action (D58).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language. S2 adds its keys to both catalogs (D10).
- **The data is illustrative.** Mandalorian and Collinfurze use Game communication version 1.
  Escape from Tarkov uses «Tarkov PMC» version 1, a template I duplicated from Squire
  Boy. Its version 2 adds Grenade and Extract, removes Sit, renames Reviving to Healing and
  redefines Enemy (28 categories). A draft of version 3 adds Scav, edits Enemy again and
  removes Bye. In Escape from Tarkov, Sit, Whinging and Bye are switched off (24 of 27 on).
- Screen 34 draws Escape from Tarkov at a later moment, with 120 clips, to show how the
  preview reads once projects have extractions (S5). In the S2 candidate there are no clips,
  so the preview lists only the category changes.
- The Squire Boy texts in the mockups come from the definitions draft, since Tarkov PMC is a
  copy of it; Scav, Grenade, Extract and Enemy's later versions are my own text.
- The shell is the S1 candidate (version 0.3.0 here). S2 enables «Categorías»; «Exportación»
  and «Informes» stay grey until S8 and S10.
- Numbering continues S1's 21–23. New components are in [s2.css](s2.css); the chosen ones
  move into `clipper.css` and `VISUAL-SYSTEM.md` after the choice.
- Two PNGs are sheets of states shared by every alternative of their screen (31, 33).

## Screens

| # | Screen | A | B | C | Sheet | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 31 | Categories and templates | [Three columns](png/31-categorias-A-tres-columnas.png) | [Table with inline editor](png/31-categorias-B-tabla-y-editor.png) | — | [States](png/31-categorias-hoja-estados.png) | **A** |
| 32 | Create a project | [Drop-down list](png/32-crear-A-lista-desplegable.png) | [Template cards](png/32-crear-B-tarjetas.png) | [No projects yet](png/32-crear-C-sin-proyectos.png) (complements A or B) | — | **B** with C |
| 33 | Project categories and audio | [«Categorías» tab](png/33-proyecto-A-pestana-categorias.png) | [«Ajustes» tab](png/33-proyecto-B-pestana-ajustes.png) | [Summary and dialog](png/33-proyecto-C-resumen-y-dialogo.png) | [States](png/33-proyecto-hoja-estados.png) | **B** |
| 34 | Template update | [Dialog with the changes](png/34-actualizar-A-dialogo.png) | [Version comparison](png/34-actualizar-B-comparacion.png) | — | — | **B** |
| 35 | Global settings | [Values](png/35-ajustes-A-valores.png) | [Scales](png/35-ajustes-B-escalas.png) | — | — | **B** |

## Alternatives

### 31 Categories and templates (global)

- **A · Three columns.** 08 A refined: templates, the selected template's categories as chips
  grouped as in the Overlay Profile, and the selected category's editor. Draft changes are
  marked on the chips (new, changed, removed) and published from the bar under the template.
  Quick to scan and edit one category; definitions are read one at a time.
- **B · Table with an inline editor.** The template as a table: name, type, what it looks for,
  number of examples. Clicking a row opens its editor right under it. Every definition can be
  read at once, which suits reviewing a template; more scrolling.
- **Sheet (both):** a built-in template is read-only with «Duplicar para editar»; a new
  template starts empty or as a copy; a repeated name is refused at the field; publishing
  says which projects keep their version; deleting a template in use and discarding a draft
  ask first, with «Cancelar» as the default.

### 32 Create a project

- **A · Drop-down list.** S0's dialog (13 A) gains a «Plantilla de categorías» list with the
  chosen template's categories shown under it. Compact.
- **B · Template cards.** The same dialog with one card per template, showing its version,
  count and first categories. Clearer with few templates; grows with many.
- **C · No projects yet.** Complements A or B: the empty state keeps one way to create the
  first project (D59), now with a template list next to the name.

### 33 Project categories and audio

- **A · «Categorías» tab.** A tab between «Voces» and «Extracción», in work order: switches
  grouped as in the template, and the selected category's definition, read-only. The audio
  override lives in «Resumen», in Detalles.
- **B · «Ajustes del proyecto» tab.** One last tab with everything the project changes from the
  general settings: its template and version, the category switches and the audio override.
- **C · Summary and dialog.** No new tab: «Resumen» summarizes template, switches and audio in
  Detalles, and «Elegir categorías…» opens a dialog with the switches.
- **Sheet (all):** a project from an earlier Clipper chooses its template once; the last active
  category cannot be switched off; a deleted template leaves the project its copy; a new
  version of a built-in template arrives with Clipper; the audio override list; up to date.

### 34 Template update with impact preview

- **A · Dialog.** One row per change, with what it does to this project: new categories come
  in switched on, a removed one keeps its clips marked as retired, a renamed one exports
  under its new name, a redefined one marks its pending clips for explicit reclassification
  (D22). Switches carry over.
- **B · Comparison page.** Version 1 and version 2 side by side, with the effect on this
  project per row; the user ticks which new categories to switch on.

### 35 Global settings

Both add a «Procesado» group to S0's settings (15 B): noise reduction, the voice strictness
default and the clip duration limit.

- **A · Values.** Steppers with the real values: minimum similarity 65 %, margin over other
  voices 10 %, and 10 s.
- **B · Scales.** A five-step strictness scale («Normal» is 65 % and 10 %; «Personalizar»
  shows the two values) and a 2–30 s slider.

## Proposed behavior

These answers are drawn in every alternative. Each one can be changed independently of the
screen choice.

1. **Built-in templates are read-only** and are updated by Clipper versions; to change one,
   the user duplicates it. This matches the built-in export profiles (screen 10, D56) and lets
   a Clipper update improve their definitions without overwriting the user's edits.
2. **A category belongs to one template.** Duplicating a template or copying a category makes
   an independent copy. Sharing a category between templates would make one edit change
   several templates' versions at once; 08 B, the catalog-first layout, was dropped.
3. **Draft and publish.** Edits to a template go to a draft that saves itself; «Publicar
   versión N» creates the next version. No project changes until the user updates it (D21).
4. **Each project keeps its own copy** of the template version it uses, with its switches. A
   project therefore survives a template being edited or deleted, and a deleted template
   leaves its projects without further versions.
5. **Projects from earlier candidates** have no template and choose one once (33, case 1).
6. **At least one category stays on** in a project.
7. **Category names are not translated:** they become export names and `.cvo` commands
   (D26, D28). Built-in definitions, examples and exclusions exist in Spanish and English and
   show in the interface language. A user's own text shows as written in both languages.
8. **Which text classifies** (Spanish, English or the user's own text) does not change S2's
   screens; it is measured and decided in S5, so S2 stores both languages.
9. **What an update does to clips** (shown in 34, effective once there are clips):
   - a removed category's clips stay in the library, marked as from a retired category, and
     can be re-categorized in review (S7);
   - a renamed category exports under its new name: new file names and, on the next `.cvo`
     export, a new Overlay command (D23, D26);
   - a redefined category's pending clips are marked for explicit reclassification. This
     extends D22, which covers model changes, to definition changes.
10. **Settings and their defaults come from the prototype:** noise reduction on (the
    prototype's «balanced» cleanup, its only audio setting), minimum similarity 0.65 and
    margin 0.10 (D15), 10 s (D19, range proposed 2–30 s). The duration limit stays global
    (D19); per-voice thresholds come with voices in S4. The roadmap's S2 list puts the
    duration limit under «project overrides»; that wording is corrected once confirmed.
11. **Exclusions describe, they do not name other categories.** A project can switch
    categories off and a copy can rename or remove them, so «No incluye» says what does not
    belong in plain words. Category names in it would go stale.
12. **Sounds with no built-in category.** No built-in category takes sighs and effort sounds;
    Game communication has none for crying; and battle and Battlecry leave out screams of pain
    or fear. In S6 those detections have no category unless the user adds one in a copy. The
    alternative is adding categories to the built-in templates, which changes D28.

## Changes after trying the candidate

I tried the first candidate and changed three things. The proposals above stay as they
were confirmed; these decisions replace parts of them:

- **D72 · Built-in templates are editable** (replaces point 1). They are not renamed or
  deleted. A later Clipper's version applies on its own unless the user edited the template;
  then the user chooses «Usar la de Clipper» or «Mantener la mía».
- **D73 · The prototype's arrangement and suggestions** (refines 31 A). The chips sit across the
  whole width with a search and an «x» on each; the editor sits below them, its fields on the
  left and the examples, or the prototype's 50 suggestions for a new category, on the right.
- **D74 · No groups.** A template's categories form one list; the editor, «Añadir categoría»,
  the project's switches (33 B) and the comparison (34 B) show no groups.

## The built candidate

Screens of the S2 candidate (version 0.3.0, after D72–D74), rendered off screen by
[tools/ui-render](../../../tools/ui-render/README.md) with isolated data in the mockups'
situation. The counts follow D71 (Game communication 18, Squire Boy 29), so the user template
copied from Squire Boy has 29 categories at version 1 and 30 at version 2.

| Screen | Spanish | English |
| --- | --- | --- |
| 31 A · user template with a draft | [31A-categorias-es](candidate/31A-categorias-es.png) | [31A-categorias-en](candidate/31A-categorias-en.png) |
| 31 A · new category with the suggestions (D73) | [31A-nueva-categoria-sugerencias-es](candidate/31A-nueva-categoria-sugerencias-es.png) | [31A-nueva-categoria-sugerencias-en](candidate/31A-nueva-categoria-sugerencias-en.png) |
| 31 A · built-in template, editable (D72) | [31A-plantilla-de-serie-es](candidate/31A-plantilla-de-serie-es.png) | — |
| 31 A · category search | [31A-buscar-categoria-es](candidate/31A-buscar-categoria-es.png) | — |
| 31 A · a later Clipper's version waiting for the user (D72) | [31A-aviso-de-clipper-es](candidate/31A-aviso-de-clipper-es.png) | [31A-aviso-de-clipper-en](candidate/31A-aviso-de-clipper-en.png) |
| 32 B · create with a template | [32B-crear-proyecto-es](candidate/32B-crear-proyecto-es.png) | — |
| 32 C · no projects yet | [32C-sin-proyectos](candidate/32C-sin-proyectos.png) | — |
| 33 B · project settings, version 2 available | [33B-ajustes-del-proyecto-es](candidate/33B-ajustes-del-proyecto-es.png) | — |
| 33 · project from an earlier candidate | [33-sin-plantilla-es](candidate/33-sin-plantilla-es.png) | — |
| 34 B · version comparison | [34B-actualizar-es](candidate/34B-actualizar-es.png) | — |
| 35 B · settings with custom values open | [35B-ajustes-es](candidate/35B-ajustes-es.png) | [35B-ajustes-en](candidate/35B-ajustes-en.png) |

The full set, in both languages and with the dialogs, is in `.local/evidence/s2-20261118/screens`.

## Rebuilding

From this folder, on Windows with Python 3 and Microsoft Edge:

```powershell
python -I build.py
```

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\render.ps1
```

`build.py` writes `html/`, and `render.ps1` renders each page to `png/` with headless Edge.
`render.ps1 -Only '31-*'` renders a subset.
