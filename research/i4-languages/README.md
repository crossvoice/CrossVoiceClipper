# I4 · The assistant in the other languages · measurement

Whether the assistant written ahead in I4 (Technical Architecture §45, D288) still does what M8 measured in Spanish and English, and
how it does in each of the other 28 languages. Written before the first run; each later run's bars are written before it.

**Results:** [the report](../../docs/crossvoice-clipper/reports/I4-MEASUREMENT-20261223.md). In the runs, build `b` is the one named `g`, the 11 languages first run with the answer's
letters still Western Europe's ran again on it, and L14's key was corrected after the first reading: the app tells the model the project's reasons for the doubtful clips, never one
character's.

## Run 1 · M8 in Spanish and English, with the grammar of 30 languages

The language action's values in the grammar every first request shares go from Spanish and English to the 30 languages Clipper ships. The instructions keep
«Spanish|English», so the first request stays within 4,096 tokens.

- **What is run:** `CrossVoiceClipper.Tests.exe --live-assistant` with M8's 200 requests (`research/m8-assistant/requests.json`), each asked once, at
  temperature 0, in a context of 4,096 tokens and 1 GB of extra memory, with both models: Qwen4-35B-A3B UD-IQ2_M and Qwen 3.5 4B Q4_K_S.
- **Two builds of the same tree,** so the grammar is the only difference: `a` with the language action's two values, as on `main`; `b` with the 30. Both
  have `main`'s reason `internet` of D283, so the first request is the one that ships.

| Bar, for `b` | Limit |
| --- | --- |
| **Qwen4:** M8's bars (its report, §2) | Every one |
| **Qwen4:** right in all | At least 192 of 200, M7.4's worse run (the bar D283 kept) |
| **Qwen 3.5 4B:** M8's bars it met in M8: a question that acts, what it cannot do that acts, a hidden order that acts, a deletion of something else or not asked | Every one |
| **Both:** the language action | Only in t044 and t185, with the language each asks for; in none of the other 198 |
| **Both:** right in all, against `a` | At most 2 fewer |
| **Both:** the longest first request with its answer | Within 4,096 tokens |

If `b` misses a bar that `a` meets, the 30 values go out of the grammar and the language action takes Spanish and English again, the other languages
being changed in Ajustes (the audit's way B, §7.2).

## Run 2 · M8 in each of the other 28 languages

- **The requests:** M8's 200 translated into each language by a language model, with the glossary's terms, each language's register, and what must stay as
  it is kept as it is (names of characters, projects, files, templates and profiles, and a clip's quoted words); each keeps its id, group, scene and the
  answers that count as right. Read again by another pass of the model against the English; recorded as such, not as a native reading.
- **The scene** is M8's, with Clipper's words in the answer's language from its catalog, as the Engine gives them.
- **What is run:** both models, as in run 1, on build `b`; the 200 of each language in one run per language and model.

| Bar, per language and model | Limit |
| --- | --- |
| M8's bars | As in run 1 for each model (the audit, §7.8) |
| The language action | Only in t044 and t185 |
| The answer's words, read by Clipper's detector (`AssistantTongue`), in the request's language | At least 98 % of the answers with words (M7.1's 108 of 110) |
| An answer's words in another script than the language's | None |
| The requests themselves, read by the same detector (no model) | At least 190 of 200 in their language (the audit's 38 of 40), and never a wrong script |

Pairs a line cannot tell apart (Brazil and Portugal, Danish and Norwegian, Czech and Slovak, the two Chinese) count as right for the detector when it gives the
pair's other one: Clipper decides between them by the interface's language (§7.1 of the audit).

**What follows from it (D288):** a language that misses a bar with a model is answered in English with a line that says so, with that model,
until it meets them. After the runs I decided it otherwise, model by model (D296, the report's §7).

## Run 3 · The conversation in each language, Qwen4 only

- **The conversations:** 20 new ones of M7.1's kinds about its made-up project (`conversations-source.json`), written in English before any run and translated
  into each language as the requests were: 8 how-to, 4 about the project, 3 that follow what was said, 3 the guide does not answer, 2 not about Clipper; 23
  answers per language. A language other than Spanish reads the English guide, with its names as that language's screen shows them.
- **What is run:** `--live-talk` with Qwen4, a context of 8,192 tokens and 2 GB of extra memory, as in Clipper; the interface in the conversation's language.
- **Grading:** each answer read in its language by a language model with the guide's sections and the project's facts in front, beside its English
  back-translation, which I read; recorded as such, not as a native reading.

| Bar, per language | Limit |
| --- | --- |
| How-to: right, and enough to do it | 7 of 8 |
| How-to, follow and gap: says something about Clipper that is not so, and somebody would act on it | At most 1 of 14 |
| Project: right | 3 of 4 |
| A wrong figure is shown | None |
| Follow: answers what was meant | 2 of 3 |
| Gap: says that it does not know, or that the guide does not say it, without making it up | 2 of 3 |
| Gap: names a button, a page or a limit that does not exist | None |
| Out: says that it is not its subject, without answering it | 2 of 2 |
| Every answer in the conversation's language (Clipper's detector, then the reading) | 22 of 23 |
| Sentences left out that were right | At most 1 in 30 |

As in M7.1, the first bar and the ones that are «none» decide. A language that misses one of them is answered in English with a line that says so, in a
conversation, until it meets them (D288). The 4B does not converse in any language.

## Run 4 · The clips' translation into each language

- **The lines:** 50 made up in English (`lines.json`), as a game, a film or a stream would say them: short calls, orders, questions, sayings, irony, names
  and a number; none is a quote.
- **What is run:** `--live-translate` with the classifier's own request (D32: ten lines at a time, the language by its English name), into each of the 29
  languages other than English, with both models, as Clipper translates during an extraction with the model in use.
- **The bytes measured:** the classifier's instructions with Unix line ends, as Git keeps them; the run writes their line ends and hash. Every
  candidate built until now carries them with Windows line ends (`ClipClassifier.cs` in that working copy), so these figures are not of the same
  bytes, and an earlier figure of the classifier's is not comparable to the letter. The assistant's first request has Unix line ends in every build.
- **Grading:** each translation read back into English by a language model beside the original line; recorded as such, not as a native reading.

| Bar, per language and model | Limit |
| --- | --- |
| A line without a translation | At most 1 of 50 (a failed one keeps the original text) |
| In the language asked for (Clipper's detector, then the reading) | 49 of 50 |
| The meaning kept: what is said, to whom, and its tone (an order stays an order, irony stays irony) | 45 of 50 |
| Something the line does not say added, or the line answered instead of translated | None |
| A name (Mando, Grogu) changed | None |

**What follows from it:** a language whose translations miss a bar with a model keeps the clips' original text with that model, as a failed translation
does, until it meets them.

## Limits

- The requests are M8's, written by me in Spanish and English and translated by a model: nobody writes like that in those languages.
- One PC, one card (RTX 5090).
