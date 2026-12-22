# The assistant looks for itself, with tools · mockups (2026-12-22)

M7.3 built (D276): the model looks things up in my project by itself with M6.2's tools, then checks its answer against what it looked at before showing it. An
answer takes a few seconds, sometimes half a minute or more. These sheets draw what the panel shows meanwhile and what stays once it has answered. Sheets
[211–213](../assistant-looks-20261221/README.md) drew this before M6.2; 222 draws it on M6.2's panel, beside [221 A](../m62-tools-20261222/README.md), the list of
requests I chose for the wikis. Cards, the guide's sections and everything else in the panel do not change.

**State:** drawn on 2026-12-22; I went with 222 A, the list of looks (D276).

## How to read the mockups

- Static PNGs of 2400 × 1350, at 2048 × 1152 logical pixels, close to a maximized window on my monitor; each shows two moments side by side.
- The copy is Spanish, my language; the English catalog gets the same texts. The web client does the same as the Desktop.
- **The project is made up:** «Mi serie», its characters and its counts.
- `build.py` takes the panel and its pieces from M6.2's build.py (and so from the 194–210 sheets); `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 222 | While it looks at my project, and once it has answered | [The list of looks](png/222-mirando-A-la-lista-de-consultas.png) | [One line of what it does](png/222-mirando-B-una-linea.png) | [As today](png/222-mirando-C-como-hoy.png) | **A** |

## Alternatives

- **222 A · The list of looks.** As 221 A: each look a row as it goes, with what it found and «Parar», how many of the 30 looks are used, and a last row while
  it checks its answer. When it ends, the answer and the list under it.
- **222 B · One line of what it does.** As 221 B: only what it is doing now («Comprobando la respuesta» at the end), «Parar», and the looks folded under «Ver
  las N consultas». When it ends, the answer with the looks folded at its foot.
- **222 C · As today.** Nothing new: «Pensando…» with «Parar» until the answer is checked, then the answer alone, without what it looked at.

## Common

- **Each look is said in Clipper's words,** from what it read: the tables of a query («Clips, personajes y archivos»), a file and its minutes, the comparison of
  what is said, a search of the guide. Never the query itself. What it found («14 filas», «212 frases») is Clipper's count.
- **The answer is shown once it is checked,** whole, not word by word: the check can only take words out of it.
- **«Parar» works between two looks:** what was looked at stays, and it says that it did not get to answer.
- It only reads: anything to change still goes on its card, as until now.
