# The assistant knows Clipper and does what is done by hand · mockups (2026-12-24)

M9 lets the assistant answer about Clipper itself and about the series of my projects, look as many times as I allow, and do what until now I only did by hand (ROADMAP,
M9). These sheets draw what changes on screen: deleting clips in the Library and its question, the limit of looks and its count in the panel, a category's definition,
phrases from the Compositor, where each answer comes from, and the names that only a project holds. Cutting and joining clips stays by hand and is not drawn.

**State:** drawn and chosen on 2026-12-24.

## How to read the mockups

- Static PNGs of 2400 × 1350: the Library and the assistant's sheets at 2048 × 1152 logical pixels, as 227 and 233; the setting (254) at 1600 × 900, as 234.
- The copy is Spanish, my language; the other 29 languages get the same texts. The web client does the same as the Desktop.
- The project «Patrulla Galáctica», its characters, clips, counts and sizes are made up. The files of Clipper named in 259 are real and say what the answer says; so are the
  series of 255 B, 259 and 260, its characters, its actor and its pages.
- `build.py` takes the Library from the «Ordering the Library» build.py, the panel from M6.2's (and so from the 194–210 sheets) and Modelos from M1's; `render.ps1` makes the
  PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Recommended | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 252 | Library: deleting clips | [In the open clip](png/252-borrar-A-en-el-clip.png) | [Marking several](png/252-borrar-B-marcar-varios.png) | [Only the rejected ones](png/252-borrar-C-solo-los-rechazados.png) | B | **C** |
| 253 | The question before deleting | [Short](png/253-confirmar-A-corta.png) | [With the list](png/253-confirmar-B-con-la-lista.png) | | B | **A** |
| 254 | «Consultas del asistente» | [In Modelos](png/254-ajuste-A-en-modelos.png) | [In Ajustes](png/254-ajuste-B-en-ajustes.png) | | A | **A** |
| 255 | The count in the panel | [Each place, its list](png/255-cuenta-A-cada-sitio-su-lista.png) | [One list, two counts](png/255-cuenta-B-una-lista-con-dos-cuentas.png) | | A | **A** |
| 256 | A category's definition | [The new text](png/256-definicion-A-el-texto-nuevo.png) | [Before and after](png/256-definicion-B-antes-y-despues.png) | [Corrected in the card](png/256-definicion-C-se-corrige-en-la-tarjeta.png) | A | **C** |
| 257 | Phrases from the Compositor | [In the conversation](png/257-componer-A-en-la-conversacion.png) | [In the Compositor](png/257-componer-B-en-el-compositor.png) | | A | **A** |
| 258 | The other cards | [One sheet](png/258-otras-tarjetas.png) | | | | **Yes** |
| 259 | Where an answer comes from | [Next to each fact](png/259-de-donde-sale-A-junto-a-cada-dato.png) | [With numbers](png/259-de-donde-sale-B-con-numeros.png) | | A | **A**, with links |
| 260 | Names only a project holds | [It asks and shows them](png/260-nombres-A-pregunta-y-los-ensena.png) | [Only what I write](png/260-nombres-B-solo-lo-que-escribo.png) | | A | **B** |

**Common to every alternative of 252 and 253:** a deleted clip's audio goes to the Recycle Bin; extraction does not bring it back, not even when its file is extracted again;
composed phrases do not change, since each keeps its own audio; a file already exported stays in its folder until the next export there, which takes away what is no longer
published. Clipper cannot undo it; rejecting is what can be undone, so the question offers it.

## What I chose changes

- **252 C with 253 A.** The question is the short one, without «Rechazar en su lugar»: what it asks about is already rejected, so it says that in «Rechazados» it can still be
  recovered. The assistant follows the same two steps: asked to delete clips that are not rejected, it offers to reject them.
- **256 C.** The boxes are also in the card that adds a category with its own text.
- **259 A.** Each file of Clipper under an answer opens that same file, at the lines it used, in the GitHub repository.
- **260 B.** No name goes out that I have not written. The answer says which ones I would have to write.

## Alternatives

- **252 A · In the open clip.** «Borrar» at the end of the clip's own row of buttons, away from «Rechazar». One clip at a time; nothing changes in the list.
- **252 B · Marking several.** A box on each row, and one in the header for every clip the filters show. A bar at the foot of the list says how many are marked, with «Rechazar»
  and «Borrar»; the open clip has «Borrar» too. Rejecting several at once comes with it.
- **252 C · Only the rejected ones.** Only what is already rejected can be deleted, one by one or all together from the «Rechazados» filter. Two steps, so nothing published goes
  by mistake.
- **253 A · Short.** One paragraph, and a line when a clip is already exported.
- **253 B · With the list.** Which clips they are, with ▶ to hear them, and a line for each thing that happens. Long lists scroll inside the question.
- **254 A · In Modelos.** Where «Peticiones a internet» is today, with another name and for both things, next to the model's memory.
- **254 B · In Ajustes.** A new group «Asistente». Modelos keeps only the memory.
- **255 A · Each place, its list.** My projects and the internet keep a card each, as today, with its own count. Without a limit there is no bar and no «de 30».
- **255 B · One list, two counts.** Everything it looks at in one card, with both counts on top.
- **256 A · The new text.** The card shows how it would be; what it says now unfolds. It is corrected by talking.
- **256 B · Before and after.** Both versions side by side, one under the other in a narrow panel.
- **256 C · Corrected in the card.** The texts come in their boxes, to touch them up by hand before saving.
- **257 A · In the conversation.** The phrases come in a card with ▶; the marked ones go to the Library.
- **257 B · In the Compositor.** The card only writes the request there; they are heard and sent from its page.
- **259 A · Next to each fact.** Each fact from the internet has its page beside it; an answer from Clipper's own code lists its files under it.
- **259 B · With numbers.** A number beside each fact and the list underneath, the same for the code and the internet.
- **260 A · It asks and shows them.** When a search needs names that are only in the project, it always asks, with the exact names, also in «Internet: automática».
- **260 B · Only what I write.** As today: a name I have not written never goes out; the answer says what I would have to write.
