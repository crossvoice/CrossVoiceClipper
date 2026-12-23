# Clipper in a vertical or narrow window · audit (2026-12-23)

On my vertical monitor Clipper is cut everywhere: the sidebar runs off the left edge, the project's tabs end in «Project setting», the
Library's filters shrink to «A.» and «P.», and the editor, its «Volume evened…» chip, its Category field, «How it was decided» and the
«Published by category» grid are cut on the right. In Voces the characters' column sits beside the samples, so both are narrow and the
answer buttons are cut, while most of the height goes unused; in Exportación the Overlay page's preview is squeezed into a column about
100 wide and stretched down the whole page, with the character and the destination pushed to its bottom. CrossVoice Overlay fits the same
monitor well. On a tall window I want panels that sit side by side today to go one above the other, and the freedom to arrange them: in
Voces, the voices on top and the samples below. And it is not only those pages: nearly every screen needs looking at.

This audit measures what each page of both clients needs, lists every screen, panel and dialog with what it does in a tall, narrow window
today and what it would do under the proposed rules, reads how Overlay does it, and proposes rules, slices and
[mockups](../../design/vertical-window-20261223/README.md) (240–247). Nothing is built.

Baseline: `ad0c41d` (227 A, D282). The measurements run on fixtures only, off screen: `tools/ui-render --narrow` for the Desktop and a
Playwright pass over the web fixture's «assistant» scenario. Their results and screenshots are in `.local/evidence/vertical-20261222/`,
with my screenshots, which show my projects and stay out of the repository.

## 1. My monitor and what happens today

- **The monitor.** A 2560 × 1080 monitor turned upright, at 100 %. Maximized, a window gets **1080 × 2512** logical pixels: Overlay's
  C6-PERF02 measured the same work area for its portrait check.
- **The Desktop.** `MainWindow` has `MinWidth="1180" MinHeight="720"` and opens at 1600 × 900, centred on the primary monitor, with no
  memory of its size, position or monitor. On a monitor 1080 wide the window cannot shrink to fit, so it hangs about 100 pixels off the
  screen: the sidebar's «CrossVoice» and «Categories» lose their first letters. And even at 1180 the pages do not fit inside it: the
  off-screen render at 1180 × 1900 reproduces my screenshot exactly (the filters at «A.», the editor and the grid cut on the right).
- **The web client.** `body { min-width: 1180px; overflow: hidden; }`: below 1180 the right side of every page is hidden and cannot be
  reached, the assistant's tab included. Inside it, `.content` scrolls sideways when a page is wider than its room.
- **The assistant.** Both clients share one rule (`AssistantViewModel`, `assistant/model.ts`): beside the page while the page keeps 1000
  (`PageMinWidth`), over it otherwise, never narrower than 360; closed, a 46-pixel tab. At 1080 it already opens over the page, so this
  part works; the page under it does not. And beside the Library at 1600 the Library is already cut, since it needs more than 1000.
- **The footer.** The tip is centred and the status sits on the right; at 870 they run into each other.
- **My three screenshots**, all of the Desktop at 1080 wide: the Library (above); Voces, where «Este momento · 14:00–14:10» runs into
  «frases, en orden» and each sample's buttons end in «+ Otro person…», «No está en la lis…»; Exportación, where the preview's counts wrap
  one digit per line and «Exportar» and «Abrir la carpeta» sit at the very bottom, far from the choices they act on.

## 2. What each page needs

**How it is measured.** The window goes from 1600 down in steps of 10 (Desktop) or 20 (web), tall enough that height cuts nothing. On the
Desktop a page is *cut* when WPF lays an element out narrower than it needs and clips it; what is already cut at 1600 is listed apart. On
the web it is cut when a box that hides its overflow is too narrow, or when a box has to scroll sideways, with the body's minimum taken
off. The sidebar (180), the margins and the assistant's closed tab (46) are counted: the figures are **window** widths.

**Desktop**, the narrowest window with nothing cut that is not already cut at 1600:

| Page | Spanish | English | What is cut first |
| --- | --- | --- | --- |
| Categorías | 1260 | 1290 | the category editor's columns |
| Proyectos | 1330 | 1330 | the projects table's rows |
| Modelos | 1460 | 1270 | the included models' cards, then the active model's strip |
| Exportación (profiles) | 1160 | 1160 | the profiles table's «Formato y calidad» column |
| Ajustes | 1300 | 1300 | each setting's row, with its 540-pixel control column |
| Resumen | 1360 | 1360 | the 620-pixel block in the middle of the page |
| Fuentes | 1380 | 1380 | the sources table's columns |
| Voces | 1350 | 1180 | the answer buttons of a sample's card |
| Extracción | 1250 | 1170 | the project's tabs: 945 wide in Spanish, 863 in English |
| Biblioteca | 1590 | 1590 | the table's rows (606) in a column of 480; with the editor the page needs 1096 |
| Compositor | 1310 | 1310 | the request box |
| Exportación (project) | 1280 | 1250 | the project's tabs, then the Overlay page's preview |
| Ajustes del proyecto | 1280 | 1200 | the project's tabs, 980 wide with the Library's count |
| Assistant open beside the Library | 1550 | 1550 | the Library is already cut at 1600: its 1096 beside a 460 panel |

What is cut, in short:

- **At 1180, today's minimum,** every page but the export profiles loses something: the project's tabs on every project page, the
  Library's editor and its four filters down to one letter, Proyectos' row texts, the Modelos cards, Resumen's middle block.
- **At 870,** the Library and the Compositor lose their right panel; Proyectos and the export profiles keep only their first columns
  (their rows are 800 wide); a sample's card in Voces shrinks to one word per line; Extracción's stages end in «…» (36 of them); the
  Modelos strip and «Memoria extra» disappear.
- **Already cut at 1600:** the Library's and the Compositor's hints in their text boxes, and a 14-pixel icon in Fuentes. With the assistant
  open beside it, the Library is cut even at 1600: the assistant keeps the page at 1000 (`PageMinWidth`), and the Library needs 1096 and more.
- **Spanish costs more** than English on most pages: Modelos 190 more, Voces 170, Extracción 80 (Categorías is the exception, 30 less);
  the languages to come will cost more still.

**Web client**, the narrowest window with nothing cut and no sideways scroll, without the body's minimum:

| Page | Spanish | English | What needs it |
| --- | --- | --- | --- |
| Categorías | 1180 | 1160 | the category editor's fields; below it, the template list scrolls sideways |
| Proyectos | 1020 | 1000 | the projects table (its columns are fixed) |
| Modelos | 840 | 820 | the page; the model names end in «…» at 870 |
| Exportación (profiles) | 1240 | 1240 | the profiles table: 300 + 190 + … + 170 + 220 |
| Ajustes | 1000 | 1000 | each setting's 540-pixel control column |
| Incidencias | 860 | 740 | the page |
| Resumen, Voces, Compositor, Ajustes del proyecto | 1160 | 1100 | the project's tabs (926 in Spanish, 870 in English) |
| Fuentes | 1160 | 1120 | the tabs; the sources table (808) after them |
| Extracción | 1360 | 1140 | the four figures and each file's row with its stages |
| Biblioteca | 1560 | 1560 | the table and the editor: 480 + 16 + 600, as on the Desktop |
| Exportación (project) | 1160 | 1160 | the tabs; the Overlay page's preview |
| Assistant open beside the Library | over 1600 | over 1600 | the Library, beside a 460-pixel panel |

At 1080 and at 870, as it is, every page loses its right side to the body's minimum (the assistant's tab with it).

## 3. Every screen, panel by panel

Each row: what sits side by side today and the widths that stop it narrowing (Desktop and web, which mostly share them), what happens in a
window 1080 wide, what it would do under the rules of section 5, and the mockup that shows it. «Measured» figures are from section 2;
the rest are read from the views.

### The shell

| Screen | Side by side today | In a window 1080 wide | Under the rules | Mockup |
| --- | --- | --- | --- | --- |
| The window | Desktop minimum 1180 × 720, opens at 1600 × 900 with no memory; web body minimum 1180 that hides the rest | hangs off the screen (Desktop); right side unreachable (web) | minimum 720 × 600; the Desktop remembers its window and opens maximized when 1600 × 900 does not fit; the web page scrolls sideways below its minimum | 242 |
| Sidebar | 180 | its 180 leave 900 for the page | 180, 156, or the 64-pixel icon bar | 241, 242 |
| Footer | tip centred, status on the right | they meet at 870 | only the status under 1000 | 242 |
| Assistant, closed and open | tab 46; panel 360 and wider, beside while the page keeps 1000, over it otherwise | over the page (works); beside the Library at 1600 it cuts the Library | each page's own minimum decides; over the page or below it | 241 |

### Global pages and the first start

| Screen | Side by side today | In a window 1080 wide | Under the rules | Mockup |
| --- | --- | --- | --- | --- |
| Categorías | templates 250 · editor in two halves | cut (measured 1260–1290; web 1160–1180) | templates above, a short list; the editor in one column | 243 |
| Proyectos | a table of eight columns, 802 fixed; empty: a 640 block beside a 360 column | cut (1330; web 1000–1020) | one row per project: the name, its figures below; empty: the block, then the column | 243 |
| Modelos | strip with a 250 part, the graphics card's list 330, the memory row 446; 3 model cards; 4 components | cut (1270–1460; web 820–840) | the strip in lines; as many cards as fit; components two by two | 243 |
| Perfiles de exportación | a table 300 · 190 · rest · 170 · 140 (web 220) | cut (1160; web 1240) | one row per profile: its name, the format and destination below | 243 |
| Ajustes | a block of exactly 980 on the Desktop (100 % at most on the web); each control in a 540 column | cut (1300; web 1000) | no fixed width; each control under its text | 243 |
| Incidencias | Desktop: its own window, 720 × 600, 560 at least; web: a page of rows | fits (web 740–860) | as it is | 243 |
| First start: language and library | a 1000 block; 300 · rest | cut: the block, the sidebar and the margins need about 1250 (read) | the block takes the width; its two columns one above the other | 243 |
| First start: models | the 1000 block; a table · 72 · 250 · 200 | cut (read) | one row per model: name and size, its state on the right | 243 |
| First start: templates | the 1000 block; two template cards | cut (read) | two cards while each keeps 320, then one | 243 |

### The project

| Screen | Side by side today | In a window 1080 wide | Under the rules | Mockup |
| --- | --- | --- | --- | --- |
| Header | cover 96 · name · buttons | fits | the buttons under the name when they do not fit beside it; cover 64 | 242 |
| Tabs | eight tabs in one row: 945–980 in Spanish, 863–898 in English | cut: «Ajustes del proye…» | closer together; the ones that do not fit in «Más» | 242 |
| Resumen | a 620 block · «Detalles» 380 | cut (1360; web 1100–1160) | the block, then «Detalles» below | 246 |
| Fuentes | a table with 590 of fixed columns; a file's detail 780 wide over the table (web: a 600 column) | cut (1380; web 1120–1160) | the table's secondary columns in a second line; the detail below the table | 246 |
| Voces | the list 330 · the samples, whose moment is the video (600 at most) beside its phrases (300 at least) | cut (1180–1350): the buttons, the moment's header | the list on top, the samples below, or as I arrange them | 244 |
| Voces: the new voice's panel | as the samples | as the samples | as the samples | 244 |
| Voces: a character's page | its meter · a 300 column with the strictness | cut (read) | the 300 column below | 246 |
| Extracción, before starting | the sources · «Antes de empezar» 520 | cut (read) | «Antes de empezar» below the sources | 246 |
| Extracción, running | the figures; each file's row 220 and more · its stages · 230; the model's console | cut (1170–1250; web 1140–1360); at 870 the stages end in «…» | each file in two lines, the stages below its name; the console at the whole width | 246 |
| Biblioteca, «Clips» | the table 480 and more · 16 · the editor 600 (460 at least); the table's rows 606 | cut (1590; web 1560) | the list above, the editor below (tall window), or list or clip | 240 |
| Biblioteca, «Cobertura» | characters × categories; a cell's clips on the right | cut (read) | the table scrolls sideways inside its panel, the characters' column fixed; the cell's clips below | 246 |
| Compositor | the proposals and the editor · the inventory 470; the request 300 · text · button | cut (1310; web 1100–1160) | the request in one column; the proposals, then the inventory | 246 |
| Exportación | profile, character and destination 400 · the preview, itself the page and a 300 column | cut (1250–1280; web 1160): the preview 100 wide and stretched | one column in the order things are chosen, the preview's cells at their own height | 245 |
| Ajustes del proyecto | one column, 1180 at most | only the tabs are cut | as it is | 246 |

### The assistant's parts

| Part | Today | In a window 1080 wide | Under the rules | Mockup |
| --- | --- | --- | --- | --- |
| Conversation, cards, figures | the bubble 86 % of the panel; figures in three cells; lists 340 high at most | fit at 360 and more | as they are | 241, 247 |
| A template's draft | already switches below 520 (web 560): the definition under the name | fits | as it is; wider when the assistant is below the page | 247 |
| Looks and web searches | rows 16 · 80–90 · text · status | fit | as they are | 247 |
| Its menus and pasted text | 390 wide at most; 220 high | fit | as they are | — |

### Dialogs and windows

The Desktop's dialogs have a fixed width, grow with their content and never scroll; the web's take a width in pixels, with no maximum,
and their body scrolls down.

| Dialogs | Width (Desktop · web) | In a window 1080 wide | Under the rules | Mockup |
| --- | --- | --- | --- | --- |
| New category, template or voice name; confirm; delete a project; remove a model; extract again; remove sources; change template; project name | 560–680 · 560–760 | fit | never wider than the window (web) or the monitor (Desktop) less a margin; the body scrolls | 247 |
| Recommended model, Compositor notice, duplicate a project, add a source, change the library, an export profile, the project's cover | 720–840 · 600–820 | fit; on the web, cut below about 870 | the same; what sits side by side inside (add a source's three choices, the cover's 250 · image, the duplicate's halves) goes one below the other | 247 |
| Choose a folder (web only) | — · 1000 | just fits; cut below 1040 | the same; its places (210 beside) go above, in a row that wraps | 247 |
| Report on GitHub | 960 window, 720 at least · 960 | fits | the same | 247 |
| Licences | 1100, not resizable · 1180 | **does not fit** | the same; its two lists one above the other | 247 |
| Incidencias (Desktop window) | 720, 560 at least | fits | as it is | 243 |

## 4. How Overlay does it (0.32.02)

Read in Overlay's repository, at its head `722071309` (the release of 0.32.02), without changing anything:

- **The window** (`StudioWindow.xaml`): minimum **725 × 640**. `StudioWindowPlacement.cs` (C6-PERF05): the first start opens at its
  preferred size centred on the primary monitor, **maximized when that size does not fit**; every later start restores the size,
  position, monitor and maximized state it had, adapted to the monitors present. The preferred size is an initial size, not a minimum.
- **The sidebar** (`StudioWindow.xaml.cs`, `SetPresentationScale`): 180 from 1400; **156** with less padding between 1150 and 1400;
  under **1150** (or with the text at 150 %) a **64-pixel bar of icons**, the labels and the logo hidden, each name in its button's tooltip.
  The page's margins follow: 40, 30, then 24 and 16 on top.
- **Only the size decides** (`ProfileWorkspaceView.SideLayouts.cs`, C6-PERF06): the Workspace has four arrangements chosen by the view's
  width and height, never by what the user is doing: wide (1800 × 960 and more), ultra-wide, tabbed (landscape below wide: the side panels
  become two tabs) and ordinary, the one a view taller than wide keeps.
- **One at a time when there is no room** (`ProfileWorkspaceView.xaml.cs`, `ApplyLayout`): under 720 of content, Collections, Slots and
  the Variant are a deck, shown one at a time with three buttons.
- **Beside, or one above the other**: the Variant list and its editor sit side by side from 536 of room and are stacked (2 : 3) below it.
  The profile's buttons sit beside its name only when the measured room allows, and go under it otherwise.
- **The portrait monitor** (`ProfileWorkspaceView.UnifiedLayout.cs`, C6-PERF02): on a tall window the configuration panels take their
  whole natural height from the area above, which keeps its own minimum; checked on a maximized 1080 × 2512 work area.
- **Short windows** (under 650 tall): a smaller title, no cover, lower buttons. **The catalog**: as many card columns as fit (470 each),
  the title at 30 instead of 40 under 950.

What I take: the window's minimum and its placement; the three sidebar steps with their margins; the size as the only rule; what sits
beside going below in a tall window and one at a time in a narrow, short one; the header's buttons under the name by measurement.
Overlay's text size preference has no counterpart in Clipper, so its 150 % rule is left out.

## 5. Proposed rules

The same in both clients, by the window's width W and its shape:

| W | Sidebar | Margins | Project's tabs and header | Pages with a side panel | Library |
| --- | --- | --- | --- | --- | --- |
| 1400 and more | 180 | 38 · 32 | as now | as now | editor beside |
| 1150–1400 | 156 | 30 · 24 | as now | beside while both keep their minimum | editor beside while 480 + 460 fit |
| under 1150 | icons, 64, names in tooltips | 24 · 16 | tabs closer; the ones that do not fit in «Más»; the buttons under the name when they do not fit; cover at 64 | the panel goes **below** | taller than wide: **stacked** (240 A); otherwise list or clip (240 B) |

- **Minimum 720 × 600** for the window (Desktop `MinWidth`/`MinHeight`, web body). Below it the web page scrolls sideways instead of
  hiding its right side.
- **The Desktop remembers its window**: size, position, monitor, maximized; it opens maximized when 1600 × 900 does not fit.
- **Tables** keep their first column and put the others in a second line (Proyectos, the export profiles, Fuentes); the Library keeps its
  four columns until the stacked list is narrower than about 700, then drops Estado into the clip's line.
- **Settings rows** put their control under their text. **Filters** wrap into rows instead of shrinking to one letter.
- **The footer** shows only its status under 1000.
- **The assistant**: its rule stays (beside while the page keeps its minimum, over it otherwise), with the page's minimum now each page's
  own, and either over the page or below it in a tall window (241).
- **Freedom to arrange the panels (244):** on a tall window the panels that sit side by side go one above the other by themselves, in a
  set order; whether I can also choose that per page, or drag a panel by its handle, is choice 3 below. Whatever I choose holds on every
  page with two panels: the Library, Voces, Fuentes with a file open, Extracción before starting, the Compositor, Exportación, Resumen,
  Categorías.
- **Nothing stretched:** a panel is as tall as its content; what draws a fixed shape (the Overlay page's preview, the moment's video) keeps
  it, and the page scrolls down instead of stretching it.
- **Dialogs** are never wider than their window (web) or their monitor (Desktop) less a margin, and their body scrolls; what sits side by
  side inside them goes one below the other.
- **One exception scrolls sideways:** the Library's «Cobertura» table, inside its own panel, with the characters' column fixed.
- **Nothing is cut**: every page scrolls down instead. A check renders every page at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600 in
  Spanish and English, and fails on any cut (the Desktop's `--narrow` mode written for this audit; a Playwright pass for the web).

## 6. Which mockup covers what

| Mockup | Screens |
| --- | --- |
| 240 | Biblioteca, «Clips»: the table, its filters, the editor and «Publicados por categoría» |
| 241 | The sidebar and the assistant (closed, open over or below the page), on the Library |
| 242 | The window's minimum and placement, the sidebar's steps, the margins, the project's header and tabs, the footer, the Library at four widths |
| 243 | Categorías, Proyectos, Modelos, Perfiles de exportación, Ajustes, Incidencias, the first start (language and library; models; templates by the same rule) |
| 244 | Voces: the characters and «Muestras por asignar», the moment with its video, the new voice's panel by the same rule; the freedom to arrange the panels, for every page |
| 245 | Exportación: profile, character, destination, what will be generated, the Overlay page's preview, the buttons |
| 246 | Resumen, Fuentes with a file open, Extracción before starting and running with its console, Biblioteca «Cobertura», the Compositor, a character's page in Voces, Ajustes del proyecto |
| 247 | Every dialog by one rule (drawn: the licences, choosing a folder, adding a source) and the assistant's parts (drawn: a template's draft) |

## 7. Cost and slices

| Slice | What | Both clients | Size |
| --- | --- | --- | --- |
| **V1 · The window and the shell** | minimum, the Desktop's placement, the three sidebar steps, margins, footer, the project's header and tabs with «Más», the web body; the assistant's rule with each page's minimum; the `--narrow` checks | `MainWindow`, `ShellViewModel`, `ProjectView`, `DesktopPreferences`; `theme.css`, the shell and `Project.tsx` | medium |
| **V2 · The three screens I showed** | 240, 244 and 245 as chosen: the Library (its divider kept per shape, or the list and the clip one at a time; the filters in rows; the keyboard and «Aprobar y siguiente» in that order), Voces and Exportación; the way panels are arranged (244), which the other pages then reuse | `LibraryView`, `VoicesView`, `ExportView` and their view models; `Library.tsx`, `Voices.tsx`, `Export.tsx` | large |
| **V3 · Everything else** | 243, 246 and 247: the global pages, the first start, the other project tabs and their states, every dialog | about twenty views, pages and dialogs in each client | large, but repetitive |

- **The guide** (D264): the pages that say where something is («the editor on the right») change in both languages with V2 and V3; the
  screenshots wait for the release (D207).
- **The languages slices (I1–I5)** bring longer texts and a right-to-left language. The checks have to run with every catalog, and in
  right to left the icon bar and the panels change sides.
- **Not touched:** the Engine, the Host and every data format; this is layout only.

## 8. Choices

I took the preferred option of each on 2026-12-23 (D284, D285).

1. **The Library in a vertical window (240).** A, stacked; B, list or clip one at a time; C, side by side with the list in two lines.
   *Preferred: A, with B in a window that is narrow but wider than tall*, as Overlay keeps its portrait arrangement and its compact deck
   apart.
2. **The navigation and the assistant (241).** A, Overlay's icon bar with the assistant over the page; B, the icon bar with the assistant
   below the page in a tall window; C, a bar on top with a menu. *Preferred: A*, Overlay's own and the least change to the assistant.
3. **The freedom to arrange the panels (244).** A, by themselves, by the window's shape; B, A plus a choice on each page («Colocación»:
   by the window, side by side, one above the other, and which goes first), which Clipper keeps; C, B plus dragging a panel by its handle.
   *Preferred: B*: the automatic arrangement Overlay has, and the order I want in Voces in one click; dragging costs much more in two
   clients for little more.
4. **Exportación (245).** A, one column with the buttons at its end; B, one column with the buttons right after the summary, the preview
   below; C, two columns as now, top-aligned, nothing stretched. *Preferred: B*: the buttons stay next to the choices however long the
   page grows.
5. **The window's minimum.** 720 × 600; 900 × 640; or 1180 × 720 kept, fixing only what is cut at 1180. *Preferred: 720 × 600*, as
   Overlay's 725 × 640.
6. **The steps.** Overlay's 1150 and 1400, or Clipper's own. *Preferred: Overlay's*, so both apps change at the same widths.
7. **The Desktop's window placement.** Remember the size, position, monitor and maximized state, and open maximized when 1600 × 900 does
   not fit; or keep opening at 1600 × 900. *Preferred: remember it*, as Overlay does.
8. **The tabs that do not fit.** «Más ▾» with the rest; the row scrolling sideways with arrows; two rows. *Preferred: «Más»*.
9. **The order.** V1 and V2 first (the window and the three screens I showed), then V3; or all three at once.
   *Preferred: V1 with V2, then V3*. Like 227 A, they would go into the whole assistant's candidate (D263) rather than one of their own.

## 9. Limits

- The measures run on fixtures off screen, in a window drawn at the sizes above, not on my monitor; a real window on it is for the
  candidate.
- The first start, the sub-states (a file's detail, «Cobertura», the new voice's panel, a character's page, Extracción before starting) and
  the dialogs were read from the views, not measured.
- The fixture's Library holds a few clips; long texts and many characters were not tried.
