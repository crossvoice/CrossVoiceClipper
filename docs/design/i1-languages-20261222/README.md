# I1 · Choosing among Overlay's languages · mockups (2026-12-22)

Clipper is going to speak the 30 languages CrossVoice Overlay ships (D2xx-languages), from the
[audit](../../crossvoice-clipper/reports/LANGUAGES-AUDIT-20261222.md). Today the language is a list of two in Ajustes and in the first
start's step 1. With 30 it needs a search, and the 28 that a language model translates need a line that says so
(D2xx-translations). These are the screens where that lives (D52): Ajustes as 1.1.0 draws it (161 A, with M3's row) and the first start's
step 1 (11 A), in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53).

**State:** drawn on 2026-12-22; I went with 229 A, 230 A and 231 as drawn, with German as I1's pilot language (D2xx-languages-screens).

## How to read the mockups

- Static PNGs of 2400 × 1350, at 1600 × 900 logical pixels.
- The copy is Spanish, my language; the English catalog gets the same texts. The German and Japanese pages of 231 are illustrative, not the
  translation that will ship.
- The list holds all 30, Arabic included, as it will after I3; each slice adds its languages to it (I1 Spanish, English and the pilot).
- The flags are the ones Overlay bundles, in [`flags/`](flags/) with their `SOURCES.json` and notice; Clipper's two flags are already two
  of them, byte for byte.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 229 | Choosing the language in Ajustes | Overlay's list with a search: [open](png/229-idioma-A1-lista-con-busqueda.png), [searching «chino»](png/229-idioma-A2-buscando.png) | A window with every language: [the row](png/229-idioma-B0-la-fila.png), [the window](png/229-idioma-B-ventana-con-todos.png) | [The list in two groups](png/229-idioma-C-dos-grupos.png) | **A** |
| 230 | Choosing it at the first start | [The same list in step 1](png/230-primer-inicio-A-la-lista-en-el-paso-1.png) | [A page of its own before step 1](png/230-primer-inicio-B-una-pagina-antes.png) | | **A** |
| 231 | Common: [Ajustes in German](png/231-comun-1-ajustes-en-aleman.png), [Ajustes in Japanese](png/231-comun-2-ajustes-en-japones.png), [where the language comes from, the search, the line and what is missing](png/231-comun-3-reglas.png) | | | | as drawn |

## Alternatives

- **229 A · Overlay's list with a search.** The field shows the flag and the language's own name. It opens a list of all 30 in Overlay's
  order, with a search box on top that takes the keyboard at once: each row has its flag, its own name and, in grey, its name in the
  interface's language; the chosen one has its frame and ✓. Typing filters by the name in its language, in the interface's, in English
  and by its code («chino» finds both Chinese). The same control Overlay has, so both products choose alike.
- **229 B · A window with every language.** The row shows the language and «Cambiar idioma», which opens a window with the 30 at once in
  three columns, each with its flag, its own name and its name in the interface's language, a search on top, and a line at the bottom:
  Spanish and English are written by hand, the others translated by a language model. A click changes it at once. Everything is seen without
  scrolling, at the cost of a window for a setting I change once.
- **229 C · The list in two groups.** As A, with «Escritos a mano» (Spanish and English) first and «Traducidos por un modelo de lenguaje»
  after. How each language was made is in the list itself, not only in the line under it.
- **230 A · The same list in step 1.** The first start's step 1 stays as it is, with 229's control, already set to Windows' language.
- **230 B · A page of its own before step 1.** A first page with the 30 as 229 B draws them, Windows' language marked, and «Continuar»;
  then step 1 with the library folder. The first thing seen is in my language, or a list to find it in, before any other text.

## Common (231)

- **A language translated by a model** says so in one line under the selector, in that language, with a small mark; Spanish and English do
  not. The line goes away for a language once a native speaker has read its translation (`native-reviewed`).
- **German and Japanese** show what other languages bring: the longest German words in the same rows, and Japanese drawn with Windows' own
  font (Yu Gothic UI) for what Noto Sans lacks.
- **Where the first start's language comes from:** Windows' preferred languages in order (the browser's, in the web client), the first one
  Clipper has; a region counts as its language (Swiss German is German, Portuguese that is not Brazil's is Portugal's, Chinese of Taiwan,
  Hong Kong or Macao is traditional); none, English.
- **A text not translated yet** shows in English in the other 28 until the release's batch, and Diagnostics counts them; a release does not
  ship a language with anything missing.

## Behaviour, confirmed with the screens

1. **A change applies at once,** as today, in the whole interface; it does not touch projects or clips, and the clips' translations are
   made again in the new language (D2xx-languages-exports).
2. **The list's order is Overlay's** (`languages.json`), not alphabetical, so the two products list the languages alike.
3. **The search ignores case and accents,** and an empty result says «Ningún idioma con ese nombre».
4. **Keyboard:** the search takes the keys as soon as the list opens; the arrows move through what is shown and Enter chooses.
5. **No «Automático» choice:** as today, the first start takes Windows' or the browser's language and from then on the saved one.
