# The assistant looks for itself · mockups (2026-12-21)

What no earlier sheet of the assistant draws, for M7.3 (D268): the panel while the model looks things up in my project by itself, an answer that says what it looked at, and what
is common to both. Same visual system and same panel as sheets 194–210 (D52, D53).

**State:** drawn on 2026-12-21; none was picked, because the [trial](../../crossvoice-clipper/reports/M7.3-TRIAL-20261221.md) said that the model is not ready to look by itself, so M7.3 was not built. They stay for a later attempt.

## How to read the mockups

- Static PNGs of 2400 × 1350, at 2048 × 1152 logical pixels, close to a maximized window on my monitor; each column is the panel at 440 pixels.
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is made up:** no file name, line count or plot is from a project of mine. The web client does the same as the Desktop.
- `build.py` takes the panel from the 194–200 sheets; `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 211 | While it looks | [One line that changes](png/211-mirando-A-una-linea.png) | [A list that grows](png/211-mirando-B-una-lista.png) | [A folded strip](png/211-mirando-C-una-franja.png) | |
| 212 | What it looked at, under the answer | [Folded under the answer](png/212-mirado-A-plegado.png) | [Its rows as Clipper's figures](png/212-mirado-B-sus-cifras.png) | [Marks in the text](png/212-mirado-C-marcas.png) | |
| 213 | [Common: repeated sources, stopped halfway, what is not there](png/213-comun.png) | | | | |

## Alternatives

- **211 A · One line that changes:** what it is looking at now, in one line under my question, with «Parar». It takes no room, but the earlier looks are gone.
- **211 B · A list that grows:** each look stays as a line with what it found («22 frases»), the one under way with its spinner. Once answered, the list folds into «3 consultas».
- **211 C · A folded strip:** «Mirando tu proyecto · 2 consultas», which unfolds to show each look and the rows it found while it goes on.
- **212 A · Folded under the answer:** «Lo que he mirado», like «En la guía»: each look by its words and what it found, unfolding to its rows.
- **212 B · Its rows as Clipper's figures:** the rows that answer go under the words as a card of figures, with a link to the Library; an answer without figures says what it read.
- **212 C · Marks in the text:** small numbers after each sentence, which lead to the look it comes from, listed under the answer.

## Common (213)

- **Each look is said in a few words of my language,** never as a query. The words are the model's and pass Clipper's check; what it found («22 frases», «5 archivos») is Clipper's.
- **Repeated sources:** it says how it compared them and what it could not compare, and the files left over go on a card «Excluir N archivos del proyecto» with a mark for each, waiting for my press
  whatever the permission. An excluded file keeps its clips and can be included again.
- **«Parar» works between two looks:** what was looked at stays, and it says that it did not get to answer.
- **What is not in my project** it says so, without answering about something else in its place.
- It never deletes from what it finds: deleting is only for what I ask in words, as until now.
