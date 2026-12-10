# N1 · Categories before Projects mockups (2026-12-10)

Slice N1 of the [roadmap](../../crossvoice-clipper/ROADMAP.md), after the
[N1 audit](../../crossvoice-clipper/reports/N1-AUDIT-20261210.md): a project starts from a category template, so the side menu puts
«Categorías» before «Proyectos» and the first start leads to the categories first. They start from the settled Categories page (31 A),
the first start's step 2 (22 B) and the empty Projects page (12 B with 32 C), in the settled
[visual system](../visual-system/VISUAL-SYSTEM.md) (D52, D53).

**State:** drawn on 2026-12-10; I went with 131 A, 132 B and 133 A (D208).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the English catalog gets the same texts.
- Every screen has the new side menu: Categorías, Proyectos, Modelos, Exportación, Ajustes.
- **The data is illustrative:** a fresh install with the two built-in templates and their real categories; the download sizes, the
  graphics card and the library folder are invented.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 131 | Categories after the first start | [A welcome strip](png/131-categorias-A-franja.png) | [«Crear proyecto con esta plantilla»](png/131-categorias-B-boton.png) | [Nothing new](png/131-categorias-C-sin-cambios.png) | **A** |
| 132 | The end of the first start | [Two steps, ending on Categories](png/132-primer-inicio-A-dos-pasos.png) | [A third step, «Qué buscar»](png/132-primer-inicio-B-tercer-paso.png) | — | **B** |
| 133 | The empty Projects page | [One line and a link](png/133-sin-proyectos-A-linea.png) | [The template beside its link](png/133-sin-proyectos-B-junto-a-la-plantilla.png) | [As now](png/133-sin-proyectos-C-como-ahora.png) | **A** |

## Alternatives

- **131 A · A welcome strip.** While there is no project, Categories opens with «Empieza por aquí…» and «Crear el primer proyecto»,
  which opens Projects with the selected template chosen. It goes away with the first project.
- **131 B · «Crear proyecto con esta plantilla».** A button in the selected template's header, always there; it opens Projects with
  that template chosen. Nothing temporary.
- **131 C · Nothing new.** The menu order alone says where to go next.
- **132 A · Two steps.** Step 2 stays as it is, except its note («Ahora empieza por las categorías…») and its next-step line
  («Siguiente: las categorías y sus plantillas»); «Continuar» opens Categories.
- **132 B · A third step.** «Qué buscar» shows the two built-in templates as cards; «Continuar» opens Categories with the chosen one
  selected. Steps 1 and 2 become «paso N de 3».
- **133 A · One line and a link.** The text says a project starts from a template of Categorías, with «Ver las plantillas en
  Categorías» under the form; the library panel's closing line goes.
- **133 B · The template beside its link.** «Ver en Categorías» at the right of the «Plantilla» label, and each template shows its
  category count in the list.
- **133 C · As now.**

## As built

- The step 3 cards are the create dialog's cards (32 B), with a short line on what each built-in template is for; that line also
  shows in the create dialog and in «Cambiar plantilla».
- The empty Projects page keeps its library panel as it was: its closing line is «La carpeta se cambia en Ajustes.», not about
  templates, so 133 A changes only the text and adds the link.
- The tip in the mockups' footer is illustrative; the footer keeps its rotating tips.
