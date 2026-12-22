# Repeated sources · mockups (2026-12-22)

What no earlier sheet draws, for M7.4 (D270): how Fuentes marks a file that says what another one says (the same episode, or inside another), and the assistant's
answer about them with its card. Fuentes is the 41 B table with 170 C's filter as the M2 sheets draw it; the panel is the one of the 194–210 sheets (D52, D53).

**State:** drawn on 2026-12-22; I went with 214 A and 215 A, 216 is as drawn, and the four points below stand as written (D271).

## How to read the mockups

- Static PNGs of 2400 × 1350, at 2048 × 1152 logical pixels, close to a maximized window on my monitor.
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is made up:** «Patrulla Galáctica», its files and shares are not from a project of mine. The web client does the same as the Desktop.
- `build.py` takes Fuentes from the M2 sheets' build.py and the panel from the 194–200 sheets'; `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 214 | How Fuentes marks a file that repeats another | [In its row](png/214-fuentes-A-en-su-fila.png), with [its filter](png/214-fuentes-A2-filtro-repetidos.png) | [A strip above the table](png/214-fuentes-B-franja-arriba.png) | [By pairs, in a panel](png/214-fuentes-C-por-parejas.png) | **A** |
| 215 | The assistant's answer, with its card | [A card with its list](png/215-respuesta-A-tarjeta-con-su-lista.png) | [Clipper's figures and a card](png/215-respuesta-B-cifras-y-tarjeta.png) | [A step for each file](png/215-respuesta-C-un-paso-por-archivo.png) | **A** |
| 216 | [Common: done, an order, nothing repeated, not transcribed](png/216-comun.png) | | | | as drawn |

## Alternatives

- **214 A · In its row.** Under each file's name, what it repeats and how much («Lo mismo que «…» · 91 %», «Está dentro de «…» · 96 %», «Contiene «…»»); the copy that
  Clipper would leave out has «Sobra», and the one that stays says so. The folder's row says how many are left over, and its filter gets «Repetidos», where the select-all
  and the existing «Excluir del proyecto…» do the rest (A2). Parts in common are not marked here; the assistant tells them.
- **214 B · A strip above the table.** One line for the whole page: how many are left over, how many files could not be compared, «Ver los repetidos» and «Excluir los N que
  sobran…». The rows only get a small mark with the share.
- **214 C · By pairs, in a panel.** «N repetidos» in the header opens a panel beside the table, with each pair: the copy that is left over, marked, and the one that stays;
  files inside another; and, apart, the files that only share parts. «Excluir los N marcados…» at its foot.
- **215 A · A card with its list.** The words tell what was found; the card lists each file to leave out with its mark, what it repeats and how much, as the clips of 203 A.
  Under it, what could not be compared.
- **215 B · Clipper's figures and a card.** The pairs go in a block of figures, as other answers' figures, with «Ver los repetidos en Fuentes»; the card only names the files
  and has no marks.
- **215 C · A step for each file.** The plan of 196 B: a step for each file, each with its mark and its reason, and «Hacer los N».

## Common (216)

- **Done:** «N archivos excluidos del proyecto» with «Deshacer». The card says that their clips stay in the Library and are exported as until now, and that «Quitar del
  proyecto…» is what removes them.
- **In Fuentes after:** an excluded file still says what it repeats, and is no longer left over. «Incluir de nuevo» brings it back.
- **An order** («excluye los repetidos») with «Revisión automática» goes by itself, since it can be undone; with «Preguntar cada vez» it waits on the same card. A question
  («¿cuáles están repetidas?») always waits for my press.
- **Nothing repeated**, and **files not transcribed yet:** it says how many it compared and how many it could not.
- **While it compares:** Fuentes shows the last comparison it has, and the new one as soon as it ends; nothing stops for it.

## Behaviour, confirmed with the screens

1. **Which copy stays:** the one with the most published clips, then the most clips, then the one that says the most (the whole one, the one heard best), then the first in
   Fuentes. A file inside another is left over while the longer one stays.
2. **A file of its own** («Especial de Navidad.mkv», a file or a link added by itself) can be excluded too, from its «⋯», so Clipper's choice can always be carried out. Today
   only a folder's files can.
3. **Parts in common** (recaps, clip shows, trailers) are never left over; the assistant tells them, and 214 C lists them apart.
4. **Excluding keeps the clips** already made of that file in the Library and in exports, as D235 does; «Quitar del proyecto…» is still what removes them.
