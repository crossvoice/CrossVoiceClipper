# S0 · Foundation mockups (2026-11-18)

Slice S0 of the [roadmap](../../crossvoice-clipper/ROADMAP.md). These are the screens that S0
needs and that the [SD mockups](../sd-visual-direction-20261118/README.md) did not cover. They
use the settled [visual system](../visual-system/VISUAL-SYSTEM.md) and the screens chosen in
D55 and D56 (D52, D53).

**State:** drawn and chosen on 2026-11-18 (D58). The «Choice» column records the
choices, and the open points below were all settled as drafted.

## What S0 has to show

The S0 candidate starts, lets the user choose the library root and the language, and
creates, opens, renames and deletes empty projects. It also has typed errors and a local
diagnostics panel. The chosen SD screens already cover the projects list (01 B) and the
project banner and tabs (02 A). These mockups add:

- the first start, step 1 (language and library);
- the projects page with no projects;
- creating and renaming;
- deleting;
- the settings page and the library folder change;
- errors and diagnostics;
- an empty project, opened.

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is in Spanish, my language. English comes from the catalogs (D10).
- Names, sizes, paths, times and error codes are **illustrative**. The projects echo
  the acceptance projects (D49). In S0 every project is empty, so lists show zeros and the
  «Vacío» state.
- Numbering continues SD's 01–10.
- Components the SD screens did not need are in [s0.css](s0.css): banners, menus,
  focused and invalid fields, radio options, secondary windows, toasts and technical text.
  After the choice, the chosen ones move into `clipper.css` and `VISUAL-SYSTEM.md`.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 11 | First start: language and library | [One step](png/11-primer-inicio-A-un-paso.png) | [Language first](png/11-primer-inicio-B-idioma-primero.png) | — | **A** |
| 12 | Projects with no projects | [Guide](png/12-sin-proyectos-A-guia.png) | [Minimal, with the library panel](png/12-sin-proyectos-B-minimo.png) | — | **B** |
| 13 | Create and rename | [Dialog](png/13-crear-A-dialogo.png) | [In the list](png/13-crear-B-en-la-lista.png) | — | **A** |
| 14 | Delete | [Confirmation](png/14-eliminar-A-confirmacion.png) | [No question, with Undo](png/14-eliminar-B-deshacer.png) | — | **A** |
| 15 | Settings | [Cards](png/15-ajustes-A-tarjetas.png) | [Rows](png/15-ajustes-B-lista.png) | [Library folder change](png/15-ajustes-C-cambiar-carpeta.png) | **B**, with **C** for the folder change |
| 16 | Errors and diagnostics | [Banner and diagnostics window](png/16-errores-A-aviso-y-ventana.png) | [Reports page](png/16-errores-B-pagina-informes.png) | — | **A** |
| 17 | Empty project, opened | [Only the tabs that work](png/17-proyecto-vacio-A-solo-lo-disponible.png) | [Every tab, later ones disabled](png/17-proyecto-vacio-B-todo-visible.png) | — | **B** |
| 18 | Loading screen | [As Overlay, in blue](png/18-carga-A-igual-que-overlay.png) | [With Clipper's mark](png/18-carga-B-marca-clipper.png) | [Deep blue](png/18-carga-C-azul-profundo.png) | **B**, in Clipper's blue (D59) |

## Alternatives

### 11 First start: language and library

Both keep the chosen first-start frame of 09 B, which is step 2 of 3. The side
navigation is dimmed until the first start ends.

- **A · One step.** Language and library folder on one panel, with the free space, a
  write check and a note on how much a project can take. Fast; both choices are visible
  together.
- **B · Language first.** Two large bilingual tiles («Español», «English»). The library
  folder follows on a second screen, laid out like A's library section. The language
  choice changes the screen at once and is hard to miss. It costs one more screen, but
  keeps the numbering: both screens are step 1.

### 12 Projects with no projects

- **A · Guide.** A centered invitation that explains what a project is and shows the
  four steps of the work (sources, voices, review, export), with «Crear proyecto».
- **B · Minimal.** The 01 B layout stays: an empty table with a name field to create the
  first project inline, and a side panel with the library folder, the space used and the
  free space.

### 13 Create and rename

- **A · Dialog.** «Crear proyecto» opens a dialog with the name, the cover generated from
  the initials, and the folder it will create. The same dialog renames (F2). In S2 this
  dialog gains the template choice (D12).
- **B · In the list.** «Crear proyecto» adds a row in edit mode. The pencil or F2 renames
  in place. The mockup shows the typed error for a repeated name; hovering a row shows
  Rename and Delete.

### 14 Delete

Both move the project folder to the Windows Recycle Bin, not a permanent delete. The entry points are the row actions, the side panel and the project menu (17 A).

- **A · Confirmation.** A small window as in Overlay: question, consequence, folder size
  and contents. «Cancelar» is the default button.
- **B · No question, with Undo.** The project disappears at once and a toast offers
  «Deshacer» for 10 seconds. Less friction; it relies on Undo and on the Recycle Bin.

### 15 Settings

S0 only has language, library and diagnostics. Later slices add audio defaults, the
voice threshold default and the duration limit (S2), and error reports and the version
notice (S10).

- **A · Cards.** Section cards in two columns, as Overlay's Settings: Language, Library,
  Diagnostics and About.
- **B · Rows.** One column with grouped rows (General, Library, Help): label and
  description on the left, the control on the right.
- **C · Library folder change.** The dialog behind «Cambiar carpeta…», for either A or B.
  It offers to move the projects (copy, verify, then remove) or to use the new folder
  as it is, leaving the current projects where they are.

### 16 Errors and diagnostics

The rule the mockups apply: a condition that blocks the page shows a banner (16 A); an
error in an action shows at the action itself (the field in 13 B); every event goes to
diagnostics with its code and technical details. Technical text never appears in the
main interface.

- **A · Banner and diagnostics window.** The banner for an unavailable library, with
  «Reintentar» and «Elegir otra carpeta…». Diagnostics opens as a separate window, as in
  Overlay: events, filters and the selected event's technical details.
- **B · Reports page.** Diagnostics lives under «Informes» in the sidebar: event list on
  the left, and the selected event on the right with what happened, what to do and its
  technical details. In S10, error reports join this page.

### 17 Empty project, opened

The banner and tabs of 02 A, with an empty Summary and the project's details. The «⋯»
menu holds Rename, Open folder and Delete.

- **A · Only the tabs that work.** Each candidate shows only its finished tabs: S0 shows
  only «Resumen», and later slices add their own.
- **B · Every tab, later ones disabled.** The six tabs in work order, with the ones not
  built yet greyed out and a tooltip.

### 18 Loading screen

Added during my check of the S0 candidate: Overlay's cold-start splash
(C6-LOGO02, «shuffling layers»), brought to Clipper with its animation, its funny phrases
and a blue colour scheme of its own. Generated by [build_18.py](build_18.py); each page shows
three moments of the animation at real size (300 × 340).

The behavior is Overlay's in every option:
- it appears when Clipper opens and fades out once the main window has drawn;
- the three layers shuffle every 1.2 s, and the new front layer draws its mark;
- a new phrase every second, in random order;
- with Windows animations off, the logo stays still;
- it never delays or blocks the start.

- **A · As Overlay, in blue.** Overlay's art and background as they are; only the live layer
  changes from pink to Clipper's blue, and it keeps Overlay's voice wave.
- **B · With Clipper's mark.** The live layer draws the bars of Clipper's sidebar logo
  instead of Overlay's wave, over a background with a faint blue glow.
- **C · Deep blue.** The whole window in blue: navy background, bluish glass layers and a
  cyan-to-blue live layer, with Clipper's bars as in B.

Proposed phrases: Overlay's that are not about Overlay itself, plus Clipper's own. The
Spanish column is the copy; English comes from the catalog.

| # | Spanish | English | Source |
| --- | --- | --- | --- |
| 1 | Afilando las tijeras… | Sharpening the scissors… | Clipper |
| 2 | Recortando los silencios… | Trimming the silences… | Clipper |
| 3 | Cargando frases ingeniosas… | Loading witty one-liners… | Overlay |
| 4 | Carraspeando… | Clearing our throat… | Overlay |
| 5 | Haciendo calentamiento vocal… | Doing vocal warm-ups… | Overlay |
| 6 | Quitando el eco… eco… eco… | Removing the echo… echo… echo… | Overlay |
| 7 | Practicando pausas dramáticas… | Practicing dramatic pauses… | Overlay |
| 8 | Haciendo gárgaras… | Gargling… | Overlay |
| 9 | Estirando las ondas de sonido… | Stretching the sound waves… | Overlay |
| 10 | Sobornando a los altavoces… | Bribing the speakers… | Overlay |
| 11 | Contando decibelios uno a uno… | Counting decibels one by one… | Overlay |
| 12 | Subiéndolo al once… | Turning it up to eleven… | Overlay |
| 13 | Tirando por iniciativa… | Rolling for initiative… | Overlay |
| 14 | Calibrando el efecto dramático… | Calibrating the dramatic effect… | Overlay |
| 15 | Ensayando la réplica perfecta… | Rehearsing the perfect comeback… | Overlay |
| 16 | Poniéndole el Clip a Clipper… | Putting the Clip in Clipper… | Overlay, adapted |
| 17 | Despertando a los modelos con cariño… | Waking the models up gently… | Overlay, adapted |
| 18 | Rebobinando la cinta… | Rewinding the tape… | Clipper |
| 19 | Buscando la mejor toma… | Looking for the best take… | Clipper |
| 20 | Enseñando a reír a los modelos… | Teaching the models to laugh… | Clipper |
| 21 | Contando los gritos… | Counting the screams… | Clipper |
| 22 | Etiquetando cada risita… | Labelling every giggle… | Clipper |
| 23 | Pidiendo a los personajes que hablen más alto… | Asking the characters to speak up… | Clipper |
| 24 | Separando las voces del ruido… | Separating the voices from the noise… | Clipper |
| 25 | Saltándonos las partes aburridas… | Skipping the boring parts… | Clipper |
| 26 | Puliendo los clips… | Polishing the clips… | Clipper |
| 27 | Ordenando las categorías… | Tidying up the categories… | Clipper |
| 28 | Escuchando los diálogos a escondidas… | Eavesdropping on the dialogue… | Clipper |
| 29 | Buscando el suspiro perfecto… | Finding the perfect sigh… | Clipper |
| 30 | Cortando por lo sano… | Cutting to the chase… | Clipper |

## Open points

The mockups also raised questions that change behavior, not only the look. I
kept every proposal below, and offered both options of 15 C (D58):

1. **Rename and its folder.** The mockups assume the project subfolder takes the new
   name. If Windows blocks it (an open file), nothing changes and a typed error says why
   (16 B). The other option keeps the folder name from creation.
2. **Unique names.** Each project owns a folder named after it, so two projects cannot
   share a name (13 B). Characters Windows does not allow in folder names would be
   replaced in the folder name only.
3. **Library folder change.** Offer both options of 15 C, or only one. «Importar
   biblioteca» in the chosen 01 B is not in S0; it overlaps with the second option.
4. **Delete.** If a folder is bigger than the Recycle Bin allows, Windows deletes it
   permanently. Clipper would detect that and warn before acting.
5. **Diagnostics retention.** Seven days is a proposal.

## The built candidate

Screenshots of the S0 candidate itself (`artifacts/candidates/s0`), taken on 2026-11-18
with isolated data, in Spanish, after the review's fixes. They are evidence of
how the chosen screens were built, not new proposals:

| Screen | Candidate |
| --- | --- |
| 11 A First start | [01-primer-inicio](candidate/01-primer-inicio.png) |
| 13 A Create | [02-crear-proyecto](candidate/02-crear-proyecto.png) |
| 01 B Projects | [03-proyectos](candidate/03-proyectos.png) |
| 17 B Project and its menu | [04-proyecto-y-menu](candidate/04-proyecto-y-menu.png) |
| 14 A Delete | [05-eliminar](candidate/05-eliminar.png) |
| 15 B Settings | [06-ajustes](candidate/06-ajustes.png) |
| 15 C Library folder change | [07-cambiar-carpeta](candidate/07-cambiar-carpeta.png) |
| 16 A Library unavailable | [08-biblioteca-no-disponible](candidate/08-biblioteca-no-disponible.png) |
| 16 A Diagnostics | [09-diagnostico](candidate/09-diagnostico.png) |

12 B (no projects yet) was checked in the same way but is not kept: the first project
replaces it within seconds.

Corrections from my first check of the candidate (2026-11-18). The screenshots
above predate them:
- the version is in the window caption next to the name, as in Overlay. Settings no longer
  has a Version row; its Help group keeps a «Licencias de terceros» row;
- with no projects, the page has one way to create the first one: the empty state's name
  field. The header's «Crear proyecto» button returns with the first project;
- the language selectors in the first start and in Settings show each language's flag
  next to its native name, with the same flag images as Overlay.

## Rebuilding

From this folder, on Windows with Python 3 and Microsoft Edge:

```powershell
python -I build.py
```

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\render.ps1
```

`build.py` writes `html/`, and `render.ps1` renders each page to `png/` with headless
Edge. `render.ps1 -Only '16-*'` renders a subset. Screen 18 has its own generator:

```powershell
python -I build_18.py
```
