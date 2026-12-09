# S4 · A character's «Por confirmar» (D90)

**Dropped.** Looking at the character's own page in candidate s4.1, I preferred to check
there, among its suggestions, and dropped the left-panel entry (D90). These mockups stay as the record
of that proposal.

Mockups of screen 55, drawn after my check of candidate s4.1 (D90): once a character is
recognized, the Voices tab's left panel shows «Revisar a <personaje>» under «Por confirmar», with its
doubtful phrases first and then a few phrases already attributed to it from different files, answered
with the chips of «Muestras por asignar». «Está bien así» closes it; it comes back only with new phrases.
The per-file entries «voz que no reconoce nadie» go away.

`build.py` writes the HTML (it reuses the helpers and `s4.css` of [the S4 mockups](../s4-voices-20261119/README.md)
and adds `s4check.css`); `render.ps1` renders the PNGs with headless Edge at 2400 × 1350.

| Screen | File | What it shows |
| --- | --- | --- |
| 55 A · Its own panel | [PNG](png/55-revisar-A-panel-propio.png) | «Revisar a Mando» opens a panel like «Muestras por asignar»: two groups, «Dudosas · irían a revisión» and «Ya son suyas · de episodios distintos», each row with the usual chips and what happens now («Ahora: a revisión · 31 % parecida»); «Otras 10» and «Está bien así» at the top |
| 55 B · Inside the character | [PNG](png/55-revisar-B-en-el-personaje.png) | The entry opens the character itself, on a «Por confirmar» part next to «Referencias» and «Exigencia y recuento»; the live count stays in sight, so each answer shows what Mando and the review gain or lose |
| 55 C · One at a time | [PNG](png/55-revisar-C-una-a-una.png) | One phrase at a time, large, with a progress bar and keys (1–4 a character, O not on the list, V several voices, Space to listen); it moves on after each answer |
| 55 · Sheet of states | [PNG](png/55-revisar-hoja-estados.png) | Common to A, B and C: the entry appears at the minimum; an answer that names someone else teaches; «Está bien así»; new sources bring it back; a character with no doubtful phrases; no per-file notice |

I recommend **A**: it is the same kind of panel as «Muestras por asignar», so nothing new to
learn, and it shows both groups at once. B suits someone who adjusts the strictness while checking; C is
the fastest for long lists but is a new way of working.

Illustrative data: Mando and Greef Karga recognized, Cara Dune one reference short, Kuiil without
references; the lines are invented.
