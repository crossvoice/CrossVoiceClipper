# Templates and questions beyond Clipper's wikis · mockups (2026-12-23)

A template's search may now go further than Clipper's list of wikis, in an order of preference, and only with my permission (D283): first any wiki whose own rules
let a program read it, with Wikidata saying which are a game's wikis; then Steam's guides for the game and other pages, as text. No key, account or charge: when nothing
has the lines, «Buscar en el navegador» opens my own browser with the search written, where I pick a page and paste its text. These sheets draw what changes on screen:
the question to go further, the one when a search runs out of requests, Modelos with the request limit beside the language model's extra memory, how each level's requests show in the list, and an answer to a
question about what the wikis have, which is not a template. The rest of 220 and 221 A does not change.

**State:** drawn on 2026-12-23 and redrawn the same day with no search engine or key, and the limit moved to Modelos; I went with 233 A, 234 B, 235 A and 236 B (D283).

## How to read the mockups

- Static PNGs of 2400 × 1350: the assistant's sheets at 2048 × 1152 logical pixels, as 221; Modelos at 1600 × 900, as M1's 172 A and 202 A.
- The copy is Spanish, my language; the English catalog gets the same texts. The web client does the same as the Desktop.
- **The sites are real:** Mordhau's wiki is on Fandom, whose terms do not let a program read it; Wikidata names it; Steam's guide «Mordhau - All Voice Lines Transcription»
  has its lines; Reddit's terms refuse a program. Counts, titles of the other pages and times are made up.
- `build.py` takes the panel and its pieces from M6.2's build.py (and so from the 194–210 sheets), and Modelos from M1's build.py; `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 233 | Going further, and when the requests run out | [The question in the list](png/233-ampliar-A-pregunta-en-la-lista.png) | [An answer with its buttons](png/233-ampliar-B-respuesta-con-botones.png) | [How far, at the start](png/233-ampliar-C-hasta-donde-al-empezar.png) | **A** |
| 234 | Modelos: the request limit, with the language model | [A number](png/234-modelos-A-numero.png) | [A scale](png/234-modelos-B-escala.png) | | **B** |
| 235 | Each level's requests in the list | [A mark for each level](png/235-lista-A-una-marca-por-nivel.png) | [By levels](png/235-lista-B-por-niveles.png) | [By site](png/235-lista-C-por-sitio.png) | **A** |
| 236 | An answer to a question, not a template | [A list, with its templates](png/236-pregunta-A-lista-con-plantillas.png) | [A short answer](png/236-pregunta-B-respuesta-corta.png) | | **B** |

**Common to every alternative:** when neither the wikis nor the pages have the lines, the answer offers «Buscar en el navegador», which opens my default browser with the
search written («Mordhau voice lines»), beside «Pegar el texto» (drawn in 235 B); Clipper never reads a search engine's page itself.

## Alternatives

- **233 A · The question in the list.** When the wikis have nothing, 221 A's list stops on the question to go to Steam's guides and other pages, with what would go out; nothing
  goes until I answer. When the requests run out, the same place asks whether to go on («Sigue, 30 más») or write the draft with what was read. «Revisión automática» asks too
  before going further.
- **233 B · An answer with its buttons.** The list ends; under it, one sentence says what happened, with «Abrir en el navegador» (the wiki that does not let a program read it),
  «Buscar en el navegador» and «Buscar en Steam» together. The requests running out is said the same way.
- **233 C · How far, at the start.** «Preguntar cada vez»'s question for a template also says how far it may go: only wikis, or wikis and then other pages. It does not ask
  again half-way, only when the requests run out; «Revisión automática» stays in the wikis and asks before going further.
- **234 A · A number.** In the active language model's strip, under its extra memory (202 A), as the model's own option: the limit as a number, 30 or more, with «Sin límite»
  beside it.
- **234 B · A scale.** In the same place, with the extra memory's steps: 30, 50, 100, 200 or «Sin límite».
- **235 A · A mark for each level.** 221 A's list with a small mark on each row: Wiki (Wikidata's card of the game among them), Steam or Web. What was not sent is in yellow with
  its reason.
- **235 B · By levels.** The list is cut into stretches: when I let it go further, a new stretch starts with its title, which says it went with my permission.
- **235 C · By site.** The requests under the site they went to, with what that site is; what a site does not allow is said once, in its heading.
- **236 A · A list, with its templates.** A question («¿qué juegos tienen líneas de voz?») is answered with what was found: each game with its wiki and a link, and a button to make
  the template of each. The question before searching no longer says «para esta plantilla».
- **236 B · A short answer.** The same in one paragraph: each game linked to its page, the ones on wikis that do not let a program read them named apart, and the template offered at
  the end, asked for in words.
