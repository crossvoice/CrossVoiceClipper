# S4 · A strictness that adjusts itself, and its meter

**Chosen: 56 A** ([D91](../../crossvoice-clipper/DECISIONS.md)), with the meter pinned at the foot of the
page and 3 + 1 suggestions. The rule shown here (just above the most similar rejection) was replaced
after my own answers on Mandalorian: Clipper uses the minimum that best separates held-out
references from rejections (Youden).

Mockups of screen 56: while checking candidate s4.2, I wanted a meter of how
well a character is recognized that rises as samples are confirmed, with a strictness that adjusts
itself. They also show my two notes for the next candidate: «Por confirmar» above
«Personajes», and «No está claro» next to «Es X» and «No».

The proposed rule (measured below): Clipper sets each character's minimum similarity just above the
most similar voice rejected with «No» (+0.02, between 0.20 and 0.65), and keeps Normal (0.35) until
there is one; the margin stays at 0.10. The meter is the share of the project's phrases that look like
the character (recognized or doubtful) that are already decided; the rest would go to review.
«Fijarla a mano» keeps the five steps and «Personalizar» for whoever wants a fixed strictness.

| Screen | File | What it shows |
| --- | --- | --- |
| 56 A · Instead of the steps | [PNG](png/56-medidor-A-en-lugar-de-pasos.png) | The strictness block becomes «Seguridad al reconocer a Mando»: a meter with three zones (Aprendiendo, Casi listo, Seguro), what it means, the automatic values with «Fijarla a mano», and the project count |
| 56 B · In the header | [PNG](png/56-medidor-B-en-la-cabecera.png) | A compact meter next to the character's name; the automatic strictness folds into one line that opens on demand |
| 56 C · With its progress | [PNG](png/56-medidor-C-con-progreso.png) | The meter as a line of how it rose with the last answers, and a next step («4 sugerencias dudosas más y pasará del 90 %») |
| 56 · Sheet of states | [PNG](png/56-medidor-hoja-estados.png) | Too few references; no rejection yet (Normal); fixed by hand with «Volver a automática»; a dip after a «No»; sure; the meter in the left panel's character state |

I recommend **A**: it puts the meter where the strictness was, says what it measures, and
keeps the count of what goes to review next to it.

## Measurement (fixtures)

`research/s4-voices/auto_strictness.py` simulates a user who wants one character among unknown voices
on the S4 fixtures (6 characters, 175 clips, about 30 each, 40 runs per character): three confirmed
samples, then the page's suggestions answered one by one by the truth. Results in
`.local/evidence/s4-20261119/measure/auto-strictness.json`.

| After answers | Fixed Normal: precision / recall | Self-adjusting: precision / recall | Self-adjusting minimum |
| --- | --- | --- | --- |
| 0 | 0.96 / 0.63 | 0.98 / 0.63 | 0.35 |
| 5 | 0.97 / 0.78 | 0.99 / 0.78 | 0.34 |
| 10 | 0.98 / 0.82 | 1.00 / 0.83 | 0.31 |
| 15 | 0.98 / 0.82 | 1.00 / 0.86 | 0.31 |

The meter «decided» follows the real recall closely (correlation 0.79–0.86); the prototype's measure
(references recognized when held out) follows it less (0.51–0.62). A rule that separates held-out
references from rejected voices (Youden) did no better than the fixed Normal.

Limits: the fixture characters come from different shows, so their voices are easier to tell apart
than the many male voices of one series; past about 15 answers most of a character's 30 clips are
labeled and the rates mean little. The my own answers on Mandalorian will check it on one series.
