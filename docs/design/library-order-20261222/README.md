# Ordering the Library · mockups (2026-12-22)

In the Library I want to click a column's header and have the table ordered by it, as in any list of files. These screens are where
that would live (D52): the Library as it is now (71 A with D241's reasons, D251's chip and 182 B's grid), in the settled
[visual system](../visual-system/VISUAL-SYSTEM.md) (D53).

**State:** drawn on 2026-12-22; I went with 227 A, 228 as drawn, each project keeping its own order (way (a) of point 3), and the points below as written (D282). Built in both clients, in no candidate yet.

## How to read the mockups

- Static PNGs of 2400 × 1350, at 2048 × 1152 logical pixels, close to a maximized window on my monitor.
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is made up:** «Patrulla Galáctica», its characters and its clips are not from a project of mine. The web client does the same as
  the Desktop.
- `build.py` takes the shell, the Library and its editor from the M4 sheets' build.py; `render.ps1` makes the PNGs, using headless Edge.

## Where the order is worked out

The Library is read whole by each client, and its filters and search already run there (§13, §23 and §32 of the Technical Architecture):
the Desktop keeps every clip in `LibraryViewModel`, the web client in `LibraryModel`, and both draw only the rows in view. The order is one
more step after the filters, in the client, over the rows it already holds; the Engine reads nothing new for it. A list of 70,000 clips is
ordered by keys worked out once per clip, so the table does not wait for it.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 227 | A click on a column's header | An arrow, three clicks: [by Personaje](png/227-orden-A1-flecha-tres-clics.png), [by Estado](png/227-orden-A2-estado-dudosos-primero.png) | [Two clicks and a line that says the order](png/227-orden-B-dos-clics-y-su-linea.png) | [A short menu under the header](png/227-orden-C-menu-en-la-cabecera.png) | **A** |
| 228 | [Common: the order without a click, what has no value, «Aprobar y siguiente» and the filters](png/228-comun.png) | | | | as drawn |

## Alternatives

- **227 A · An arrow, three clicks.** Clip, Personaje, Categoría and Estado can be clicked; the pointer over one shows ↕ and «Ordenar por
  categoría». The first click orders from A to Z (Estado: the doubtful clips first), the second from Z to A, the third goes back to «Más
  recientes primero». The column that orders has its title in white with ↑ or ↓. Nothing else changes on the screen.
- **227 B · Two clicks and a line that says the order.** A click orders from A to Z, the next from Z to A, and so on. Above the table, a line
  says «Ordenado por personaje, de la Z a la A» with an «×» that goes back to «Más recientes primero». The order is always written, at the
  cost of a line of height.
- **227 C · A short menu under the header.** A click opens the column's orders: «De la A a la Z», «De la Z a la A» and one of its own
  (Categoría «Como en la plantilla», Personaje «Como en Voces», Clip «Por fuente y tiempo», Estado «Dudosos primero» and «Publicados
  primero»), and «Más recientes primero». More orders, two clicks for each.

## Common (228)

- **Without a click** the table is as now, «Más recientes primero»: the newest extraction first, each file's clips in the order they are
  said, and the composed lines last. No header has an arrow.
- **What has no value goes last**, in both directions: a clip without a character («—»), without a category or with one retired from the
  template. Sounds without words go after the clips with words, ordered by their name («Grito», «Risa»…).
- **«Aprobar y siguiente» in an order the decision changes.** Ordered by Estado, an approved clip goes to its place among the published ones,
  and the clip that was below it when I pressed is the one chosen, not the one below its new place. The same with «Rechazar», and with a
  doubtful clip whose category I changed before approving it while ordered by Categoría. «Saltar» changes nothing, so it goes to the next row as now.
- **With the filters and the search:** the order applies to what they show, and stays when they change, when I search and when I click a
  cell of «Publicados por categoría».

## Behaviour, confirmed with the screens

1. **Columns:** Clip by its words, ignoring case, accents and the opening «¡¿» and quotes; Personaje by the character's name (a proposed
   character counts by its name); Categoría by its name; Estado with the doubtful clips first, together by their reason in the order of «Todos
   los motivos», then the published ones, then the rejected ones (seen only in «Rechazados»).
2. **One column at a time.** Clips with the same value keep the order they had without a click.
3. **Remembered for each project.** Three ways: **(a)** each project keeps its order, written in the project, so the Desktop and the
   browser show the same and it stays after closing Clipper; **(b)** it lasts while the project is open, as the filters do, and the project
   opens again in «Más recientes primero»; **(c)** one order for every project, kept by each client (`desktop.json`, the browser's storage).
   I went with (a). A tab or client that already shows the Library takes a new order the next time it reads the whole Library (the tab shown,
   the project opened), so a click in one never reorders the other under the pointer.
4. **The «Cobertura» view** and its list of a cell's clips keep their own order; the assistant's places («Ver en la Biblioteca») leave the
   order as it is.
5. **The keyboard:** Up and Down follow the order shown, and the next clips' waveforms are read ahead in that order, as now.
