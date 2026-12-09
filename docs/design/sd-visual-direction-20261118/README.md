# SD · Visual direction mockups (2026-11-18)

Slice SD of the [roadmap](../../crossvoice-clipper/ROADMAP.md). It draws the main
screens of the first version, with alternatives, in the [visual system](../visual-system/VISUAL-SYSTEM.md)
derived from CrossVoice Overlay 0.15.01 with a blue accent (D39, D52, D53).

**State:** settled on 2026-11-18. I chose screens 01–08 (D55) and kept
screens 09 and 10 (D56). The «Choice» column records the choices.

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The interface copy is in Spanish, my language. English comes from the
  catalogs in S0 (D10).
- Projects, voices, texts, counts and model sizes are **illustrative**. The projects
  echo the two acceptance projects (D49): «Mandalorian» (local source) and «Escape from
  Tarkov» (link). The model names and sizes come from the prototype's model library.
- Which «Squire Boy» commands count as special sounds (Laugh, Whinging, Battlecry) is
  illustrative. Slices S2 and S6 decide it.
- Screens 03–07 are drawn with the tabbed project navigation of 02 A, which is the
  chosen navigation.
- Each screen shows the project at a plausible moment: preparing, extracting,
  reviewing or ready to export.

## Screens

| # | Screen | A | B | Choice |
| --- | --- | --- | --- | --- |
| 01 | Projects | [Cover cards](png/01-proyectos-A-tarjetas.png) | [List with side detail](png/01-proyectos-B-lista.png) | **B** |
| 02 | Project overview and navigation | [Tabs under the project banner](png/02-proyecto-A-pestanas.png) | [Project sidebar with step states](png/02-proyecto-B-barra-lateral.png) | **A** |
| 03 | Sources | [Source list with detail](png/03-fuentes-A-lista-detalle.png) | [Add tiles and one table](png/03-fuentes-B-tabla.png) | **A** |
| 04 | Voices | [Characters and sample confirmation](png/04-voces-A-personajes.png) | [One question for a single-voice source](png/04-voces-B-una-pregunta.png) | **A** |
| 05 | Extraction | [Queue with current step](png/05-extraccion-A-cola.png) | [Stages per episode](png/05-extraccion-B-etapas.png) | **B** |
| 06 | Review | [List and editor](png/06-revision-A-lista-editor.png) | [Wide editor](png/06-revision-B-editor-amplio.png) | **A** |
| 07 | Library and export | [Side export panel](png/07-biblioteca-A-panel-exportar.png) | [Export wizard](png/07-biblioteca-B-asistente.png) | **A** |
| 08 | Categories and templates | [Templates first](png/08-categorias-A-plantillas.png) | [Catalog first](png/08-categorias-B-catalogo.png) | **A** |
| 09 | Models | [Models page](png/09-modelos-A-recomendados.png) | [First-start download](png/09-modelos-B-asistente.png) | **Both** (kept) |
| 10 | Export profiles | [Profile list and detail](png/10-perfiles-exportacion-A.png) | — | **Kept** |

## Alternatives

### 01 Projects

- **A · Cover cards.** Projects look like Overlay's Profiles, with a cover, counts,
  template and state. Easy to scan with a handful of projects; it shows less per
  project and grows long beyond about twelve.
- **B · List with side detail.** A table with sources, voices, clips, pending review,
  state and activity, plus a panel with the selected project's next step. Denser, and it
  answers «what do I do next?» without opening the project; less visual.

### 02 Project overview and navigation

- **A · Tabs.** A project banner with cover, template and state, then tabs in work
  order: Resumen, Fuentes, Voces, Extracción, Revisión, Biblioteca. It matches Overlay
  Studio's tabs and keeps the global navigation visible. Step states appear only as
  counts.
- **B · Project sidebar.** Inside a project, the sidebar lists each step with its state
  («3 de 4 confirmadas», «59 pendientes»), and the global sections move below. Progress
  is always visible; the sidebar changes meaning when a project opens.

### 03 Sources

- **A · List and detail.** Sources on the left; the selected source shows its episodes,
  detected language and range. Good for seasons with many files.
- **B · Add tiles and table.** Three large «add» choices (file, folder, link) and all
  sources in one table with preparation progress. Adding is clearest, especially links;
  per-episode detail needs another view.

### 04 Voices

- **A · Characters and samples.** For multi-voice sources: a character list and, for
  the selected character, samples to confirm one by one, plus the threshold (D15).
- **B · One question.** For a single-voice source such as a link: «¿Todo el audio de
  esta fuente es de SCAV?», answered after listening to three samples.
- They are not exclusive: B can be the shortcut that A offers when a source has one
  voice. Choosing «A with B as a shortcut» is a valid answer.

### 05 Extraction

- **A · Queue.** One queue per project (D40) with each episode's state and progress,
  plus panels for the current step and the GPU. Familiar and compact.
- **B · Stages.** Totals on top (episodes, published automatically, sent to review, time
  left) and each episode's six stages. It shows where work stops, but takes more room
  per episode.

### 06 Review

- **A · List and editor.** Pending clips on the left with their reason; the editor on
  the right, as in the prototype (D37).
- **B · Wide editor.** The editor takes the full width, so trimming is more precise; the
  next pending clips show in a strip below.

### 07 Library and export

- **A · Side panel.** The library table with filters, and an export panel always
  visible: profile, character, what will be generated and destination.
- **B · Wizard.** «Exportar» opens a three-step dialog: profile, character, destination.
  The library keeps the full width; exporting takes more clicks.

### 08 Categories and templates (global)

- **A · Templates first.** Templates, then the selected template's categories grouped as
  in Overlay's Squire Boy Profile, then the selected category's definition. It shows the
  template's version draft and publication (D21).
- **B · Catalog first.** One table of every category, with type and which templates use
  it; the selected category shows the templates that include it. Better for sharing
  categories between templates; versions are less visible.

### 09 Models (global)

These are two moments that likely both exist, rather than rival alternatives:

- **A · Models page.** The active model and GPU, the recommended list (D38, D44) with
  sizes, and the bundled audio models.
- **B · First-start download.** Step 2 of the first start: each model with size,
  progress and verification.

Both can stay, or either can change.

### 10 Export profiles (global)

A single proposal: the four built-in profiles (D29) and the selected profile's
destination, format, quality, file naming (D26) and catalog (D30). Built-in profiles are
read-only and can be duplicated.

## Rebuilding

From this folder, on Windows with Python 3 and Microsoft Edge:

```powershell
python -I build.py
```

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\render.ps1
```

`build.py` writes `html/`, and `render.ps1` renders each page to `png/` with headless
Edge. `render.ps1 -Only '06-*'` renders a subset. All pages share
[clipper.css](../visual-system/clipper.css).
