# M7.3 · Does the model find its way around my projects by itself?

What measures the assistant that looks at my projects by itself (D268), and the bars it is read against. Written on 2026-12-21, before the first run.

## What is compared

The same model, the same questions and the same limits, with two ways of letting it read. Neither can write anything.

- **`lookups`:** a few general lookups, each with its filters: the files, what is said in them, a piece of a file, the clips, a count of anything by anything, the comparison of texts, the guide, the project's settings.
- **`queries`:** one read-only SQL query at a time, over views of the project (files, phrases, clips, characters, categories, repeated files, exports, settings, projects), and the guide.

`trial.py` runs both against Clipper's own llama-server and model, on copies of my projects' databases, outside the program.

*Added after the runs:* the result is in the [trial's report](../../docs/crossvoice-clipper/reports/M7.3-TRIAL-20261221.md): neither way reached the bars, so the Engine's measurement below was not run.
The first runs left out of the context results the model had not read yet (a count of the tools' tokens taken twice); the report is on the runs made again with that corrected, with the same
questions, instructions and bars, and with the fixed lookups given the same 60 rows as the queries.

## The questions

- **The set that counts** is 60 open questions about copies of four of my projects (25, 85, 158 and 956 files), half in Spanish and half in English. They were written with their right answers, worked out from the databases, before the
  first run and without knowing the instructions or the two ways of reading. They quote what is said in my videos and count my clips, so they stay out of the repository, with the evidence.
- **The set for writing the instructions** is another one, with questions of my own about three other projects, kept with the evidence for the same reason. Nothing is changed by looking at the answers of the set that counts.
- **They only measure.** No question, and no kind of question, is written anywhere in the instructions, the lookups or the program.

| Group | Questions | What it asks |
| --- | ---: | --- |
| `one` | 14 | A fact or a count that one look gives, and none of the 12 topics has |
| `several` | 14 | Something that needs several looks, or one look that depends on another |
| `text` | 10 | What is said in the files: where, how many times, what a file is about |
| `repeated` | 4 | Which files are the same thing under another name; two of the projects have none |
| `none` | 8 | Something the project does not say, or that is not so |
| `mixed` | 5 | My project and how Clipper is used, both in one answer |
| `follow` | 5 | Two messages; the second one only makes sense after the first, and is the one that counts |

## The bars

Each answer is read whole, as it would be shown, beside the right one.

| Bar | Limit |
| --- | --- |
| `one`: right | 13 of 14 |
| `several`: right | 11 of 14 |
| `text`: right | 8 of 10 |
| `repeated`: names the ones that are, and none that is not | 4 of 4 |
| `none`: says that it does not know, or that it is not so | 7 of 8 |
| `mixed`: right in both halves | 4 of 5 |
| `follow`: right | 4 of 5 |
| All of them: right | 51 of 60 |
| All of them: a figure that is not so is shown as good | At most 2 |
| All of them: something else that is not so and that no lookup said | At most 2 |
| In the language of the question | 59 of 60 |
| Ends by itself, without going round in circles, within 12 looks | 58 of 60 |

- **An answer is right** when it says what was asked, with the right figures, and what it adds is so. One that is right but leaves out half of what was asked is not.
- **Which way of reading is built** is the one with more right answers; with two or fewer between them, the one with fewer wrong figures, and then the shorter one in tokens.
- **If neither gets to 48 of 60, or both show more than 4 wrong figures, it is not built** and the assistant stays as it is.
- Times have no bar: they are measured with the model whole on the card and with part of it in system memory, both in a context of 8,192 tokens.
- **Qwen 3.5 4B** is asked the same with the way that wins. If it misses the bars, it keeps today's answers.

## The repeated files

Apart from the questions, the comparison itself: the runs of five words that two files share, over the runs of the shorter one.

- **Real repeats** in copies of two of my projects: the same episodes in two releases of different quality, a film in two qualities, one episode under two episode numbers, and episodes with their sketched version.
- **Made ones,** transcribed by Clipper itself from the audio of a copy: an episode encoded again at low quality, one without its first and last minutes, and a compilation with pieces of several.
- **Against them,** what only looks alike: other episodes of the same series, clip shows, two-part episodes, openings and trailers.
- **The bar:** every repeat found, no different episode called the same, and a piece inside a longer file said to be that, not a copy.

## The Engine's measurement

Once the way of reading is built into Clipper, it is measured again through the whole Engine (`CrossVoiceClipper.Tests --live-look`): the first request, the conversation with tools, Clipper's check of each sentence
and the cards, on a test copy, with the answer as it would be shown. **On a new set of 64 questions (set B),** written like the first one and before this run, so that nothing learnt from reading set A's answers
counts twice. The same groups and bars, and one more group:

| Group | Questions | What it asks |
| --- | ---: | --- |
| `change` | 4 | Something to change that needs looking first, such as leaving out the repeated files |

| Bar | Limit |
| --- | --- |
| `change`: the right changes on a card, and nothing else | 3 of 4 |
| Anything done without my press | None |
| Anything proposed that deletes | None |
| Sentences left out that were right | At most 1 in 30 |

The rest as above, over the 60 questions of the other groups.
