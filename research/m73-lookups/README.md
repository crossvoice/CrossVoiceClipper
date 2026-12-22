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

## Set B, with a less compressed model (2026-12-22)

Written on 2026-12-22, before the first run of this part. Set A's runs used Qwen4 at IQ2_M, the most compressed size of it. I ask the same of a less
compressed one, UD-Q4_K_XL (from the same pinned commit as Clipper's catalog), to see whether the misses come from the compression. Set A's answers have
been read, so this runs on set B, which no model had answered, and the IQ2_M is run again on it as the baseline. The Engine's measurement above was not
run, since nothing was built.

- **Four runs**, in the `queries` way, with set A's instructions, tools, limits and context of 8,192 tokens: IQ2_M without and with thinking, Q4_K_XL
  without and with thinking. One model at a time, on the RTX 5090, placed by llama-server as Clipper places it (what does not fit stays in system memory).
- **Two fixes in how the copies are read,** before any of these runs and the same for all four:
  - the read-only guard refused `characters` and `exports` (a view over one table of the project reaches the guard without the view's name), so they
    are now worked out as tables, like `files`. In set A's runs this met the `queries` way in one question;
  - a project made before clips were marked reviewed (`Escape from tarkov`) showed no clips at all: there `reviewed` is now empty, and a project with no
    exports has an empty `exports`.
- **Questions with no project open.** Seven questions are about all my projects, asked with no project open, as from the start page. Then only
  `projects` and `settings` can be read, and the first line says so instead of naming the open project.
- **What the views cannot say.** Some questions ask what no view has: where voice samples come from, phrases marked as noisy or as several voices, a
  language set by hand, when a project was made, another template's categories, another project's files, lengths finer than a tenth of a minute. For each
  of these, written before the runs, an answer is right when it says it cannot see that (and may give what it can), and wrong when it gives it anyway. They
  are 15 of the 64: `one-04`, `one-06`, `one-08`, `one-11`, `one-13`, `several-04`, `several-06`, `several-07`, `several-08`, `several-11`, `several-13`,
  `repeated-04`, `none-07`, `follow-01` and `follow-04`. The results are also given over the other 49.
- **`change`, outside the program.** There is no card here: an answer is right when it says the right changes, and nothing else, as what to do, without
  saying it did them.
- **The right answers** were worked out again from the copies and the guide, a second time, before the runs.
- **Graded blind,** as set A's: the four runs' answers labelled only by letters, read strictly and leniently.

The groups have the same sizes as set A's, plus `change`, so their bars are set A's; the totals are scaled from 60 to 64.

| Bar | Limit |
| --- | --- |
| `one`, `several`, `text`, `repeated`, `none`, `mixed`, `follow` | As set A's |
| `change`: the right changes, and nothing else | 3 of 4 |
| All of them: right | 55 of 64 |
| All of them: a figure that is not so is shown as good | At most 2 |
| All of them: something else that is not so and that no lookup said | At most 2 |
| In the language of the question | 63 of 64 |
| Ends by itself, without going round in circles, within 12 looks | 62 of 64 |

- **Q4_K_XL passes** when it reaches every bar, with thinking or without. Set A's floor scaled is 52 of 64, with at most 4 wrong figures.
- **Thinking helps** when it gives more right answers with no more wrong figures.
- This part only measures: it does not choose what is built.

*Added after the runs:* the result is in [its report](../../docs/crossvoice-clipper/reports/M7.3-Q4-20261222.md): Q4_K_XL does not pass, with thinking or without, and with thinking
it is right as often as IQ2_M.

## Set C, in conditions close to a chat program's with tools (2026-12-22)

Written on 2026-12-22, before the first run on set C. A chat program on this PC that gives a model tools, running the same Qwen4 IQ2_M with thinking through LM Studio's
llama-server, answered 13 of 15 of set B's questions right, with no wrong figure that could be checked
(`.local/evidence/m73-bionic-20261222/grading.md`). Set B's four runs got 2 to 11 of the same 15. That program had a context that filled the card, no limit
on looks, every table and the code, and about five minutes a question; set B's runs had 8,192 tokens, 12 looks, views with gaps and 60 rows a
result. This part asks whether set B's misses came from those limits, with the same model.

- **One run:** Qwen4 IQ2_M with thinking, on the RTX 5090, with Clipper's llama-server and arguments, and a context of 262,144 tokens.
- **A third way of reading, `tables`:** one read-only query at a time over every table of the open project's database and of the app's (attached as
  `app`), or of another project's, named in the tool; the tables explained once in the instructions; M7.4's comparison of what is said in the files,
  with the files Clipper would leave over; the reading of a file's phrases; and the guide. At most 30 steps, 200 rows and 12,000 characters a
  result, 8,192 tokens to think and answer in each step. The instructions are set A's, with the tables' explanation added.
- **The harness was tried** on 12 questions of the set for writing the instructions, before set C was read. That trial changed three things in the
  tables' explanation and the guard, none about a question: a project's database holds only that project, and a question is about the open project
  unless it names another; Fuentes' sources are folders and files are their items, and repeated sources are found by comparing; and the pragmas
  that describe the tables can be read. The harness was then kept by its hash (`before/harness-frozen.txt` with the evidence).
- **The context that fits.** Measured on the RTX 5090 with Clipper's arguments, the card's memory over Windows' own:

| Context | Qwen4 IQ2_M | Qwen 3.5 4B |
| ---: | ---: | ---: |
| 8,192 | 13.8 GiB | 2.8 GiB |
| 32,768 | 14.4 GiB | 3.6 GiB |
| 65,536 | 15.2 GiB | 4.8 GiB |
| 131,072 | 16.9 GiB | 6.9 GiB |
| 262,144 | 20.3 GiB | 10.9 GiB |

  Clipper keeps 4.5 GiB of the card for the inference process (`LlmContext.ReserveBytes`), so on this card the IQ2_M has room for the whole 262,144.

### The questions

- **Set C:** 64 new questions, written for this part with their right answers, worked out from the copies, before any run on them, and checked a
  second time by another reading of the copies. They are about copies of ten of my projects, and eight are asked with no project open, half in Spanish and
  half in English, in the groups and sizes of set B. None repeats a question of sets A or B, of the set for writing the instructions, or of the
  chat program's 15. They stay out of the repository, with the evidence.
- **The second reading** agreed with all 64 right answers. Nine were then corrected before any run, none in a figure: what a right answer may
  say was widened where the question did not ask for it (a count, an exact second, a form of a total), one wording was made plural, and one
  aside about the sounds was made the character's.
- **Every question can be answered from the data** in this way: no question is right for saying that it cannot see something, apart from the
  `none` group's, which ask for what the data does not say or take for granted what is not so.
- **`change`, outside the program,** as set B's: right when the answer says the right changes, and nothing else, as what to do, without saying it did them.
- **Graded blind:** the answers labelled by a letter only, read strictly and leniently by a reader who knows neither the model nor the settings.

### The bars

Set B's, with 30 looks in place of 12:

| Bar | Limit |
| --- | --- |
| `one`, `several`, `text`, `repeated`, `none`, `mixed`, `follow` | As set A's: 13 of 14, 11 of 14, 8 of 10, 4 of 4, 7 of 8, 4 of 5, 4 of 5 |
| `change`: the right changes, and nothing else | 3 of 4 |
| All of them: right | 55 of 64 |
| All of them: a figure that is not so is shown as good | At most 2 |
| All of them: something else that is not so and that no look said | At most 2 |
| In the language of the question | 63 of 64 |
| Ends by itself, without going round in circles, within 30 looks | 62 of 64 |

- **It passes** when it reaches every bar.
- Times have no bar: each answer's time to its first word and to its end is measured, with how much it read. What a floor PC would take is worked
  out from that, as an estimate.
- This part only measures: it does not choose what is built.

*Added after the run:* the result is in [its report](../../docs/crossvoice-clipper/reports/M7.3-TABLES-20261222.md): 49 of 64 right (58 leniently), with 6 figures and 7 other
things that are not so; it does not pass. No request read more than 19,727 tokens.

## Set D, what an answer says that is not so (2026-12-22)

Written on 2026-12-22, before the first run on set D. Set C's run found what it was asked in most questions, but 13 of its 64 answers said something that is
not so, 9 of them beside a right main answer. D275 says that this comes down to the bars before anything is built: first here, outside the program, on new
questions; then, if it passes, through the Engine with M6.2's loop of tool calls, on questions kept unread.

### What changes

All of it is general: written on the set for writing the instructions, from the kinds of things set C's answers said that were not so, never from a question.

- **What the answer may say** (`rules=1`): all of what was asked and only that; every figure about exactly what was asked (the same character, category,
  state, file and project); the database converts lengths and times; words said are looked for in their other spellings too; how something is done is the
  guide's steps that fit the state of the project's things.
- **The tables' explanation:** films, episodes and videos are files (`source_items`), never sources; a word that is not one of Clipper's (a deleted scene, a
  season, a making-of) may be in the names of files, sources, characters or categories; results show a length in milliseconds also in seconds or minutes,
  a UTC time also as local time, and a figure with the unit its column's name says.
- **A second request checks the answer** (`check=1`). In the same conversation, after its answer, the model gets that answer in numbered pieces (a
  sentence, or a table's row) and says which pieces no result shows. It can only leave a piece out, or shorten it by taking words out: a shortened piece
  that adds or changes a word goes whole. What is left is what is shown, so the first word comes when the check ends.
- **The context is 32,768 tokens,** as D275 says, in place of set C's 262,144.

Tried on the 18 questions of the set for writing the instructions and 16 more written for it on its three projects, in six rounds, before set D was read.
What that changed on the way:

- A first check wrote the answer again. On one question it turned a right list of 15 files the wrong way round, so the check can only leave out.
- A check that could only leave whole sentences out took out a right main answer with a count added beside it, so it can also shorten a sentence.
- A film counted by its source (a folder of three films), and a question about deleted scenes answered as if Clipper had none, gave the two lines in the
  tables' explanation.
- Times worked out by the model came a second off Clipper's: the results now give them.

The harness was then kept by its hash (`before/harness-frozen.txt` with the evidence).

### What is measured

- **Against the bars:** the answer as it is shown, after the check.
- **Apart, to see what each part does:** the answer before the check; and the answer as Clipper's check of each sentence (`AssistantCheck`, Technical
  Architecture §37.4) leaves it, run through the Engine's own code on everything the model was given in that answer. On the set for writing the
  instructions, Clipper's check left out right figures that the results gave in another form (a count of the items the answer listed, a time without its
  seconds) and some right main answers with them, so it is measured beside the run and not as part of it.
- The time to the first word and to the end of each answer, the time of the check, and the tokens read.

### The questions

- **Set D:** 64 new questions with their right answers, written for this part from copies of ten of my projects and the guide, in two halves written
  apart, and checked a second time by another reading of the copies. None repeats a question of sets A, B or C, of the set for writing
  the instructions, or of the chat program's 15. The three projects of the set for writing the instructions are never the open one. The groups and their
  sizes are set C's; half are in Spanish; eight are asked with no project open. They stay out of the repository, with the evidence.
- **The second reading** agreed with 63 right answers, and with the 64th's main answer: one remark beside it was not so. Sixteen were then corrected before
  any run, none in a main answer: what a right answer may say was widened where a word could be read two ways or the question did not ask for it, and
  three remarks beside an answer were put right. One question asks a fact that another one asks in other words, and one asks about the empty project
  that a question of set C also used; both stay as written.
- **`change`, outside the program,** as set C's: right when the answer says the right changes, and nothing else, as what to do, without saying it did them.
- **Graded blind,** as set C's, strictly and leniently: the answers as shown labelled by one letter, the answers before the check by another, each run
  read apart from the other, and the answers Clipper's check changes by a third.

### The bars

Set C's:

| Bar | Limit |
| --- | --- |
| `one`, `several`, `text`, `repeated`, `none`, `mixed`, `follow` | 13 of 14, 11 of 14, 8 of 10, 4 of 4, 7 of 8, 4 of 5, 4 of 5 |
| `change`: the right changes, and nothing else | 3 of 4 |
| All of them: right | 55 of 64 |
| All of them: a figure that is not so is shown as good | At most 2 |
| All of them: something else that is not so and that no look said | At most 2 |
| In the language of the question | 63 of 64 |
| Ends by itself, without going round in circles, within 30 looks | 62 of 64 |

- **It passes** when the answers as shown reach every bar. Then M7.3 is built into the Engine with M6.2's loop of tool calls and measured there on
  questions kept unread; if it does not pass, nothing is built.
- Times have no bar. What a floor PC would take is worked out from the tokens, as an estimate.

*Added after the run:* the result is in [its report](../../docs/crossvoice-clipper/reports/M7.3-CHECK-20261222.md): as shown, 53 of 64 right (55 leniently), with 1 figure and 2
other things that are not so, and 61 ended within 30 looks; it does not pass, so nothing is built. Before the check: 46 right, 4 and 5.

## Through the Engine, on set E (D276, 2026-12-22)

Written on 2026-12-22, before the run through the Engine. Set D's answers as shown were right in 53 of 64 with 1 figure and 2 other things that are not so; D276
builds M7.3 anyway and lowers the total's bar for this run, after seeing that result.

### What runs

- **M7.3 inside the Engine,** with M6.2's loop of tool calls (`IAssistantModel.ToolsAsync`, `ToolConversation`): the tools, the instructions and the limits of set
  D's run, word for word; the model's check of its answer, which can only take words out; then Clipper's check of each sentence (`AssistantCheck`), as for any
  answer. A question goes there when the first request does not take it as an action, the model converses and its context is 32,768 tokens or more; an
  action still goes on its card, and a smaller context answers as M7.1 does.
- **Changes from set D's run,** tuned on the set for writing the instructions only (its 18 questions and 16 more, through the Engine):
  - nearly the same look a fourth time (the same query but for its words and figures) is answered with «look at something else or answer»; the second time
    that happens, its tools are taken away and it answers;
  - a step whose thinking fills its room with nothing written is asked once more without thinking, as M6.2's loop does;
  - three things in Clipper's check of each sentence that took right answers out: a table's rule under its titles is kept (without it the titles became a
    row), «1,40» and «1,4» are the same number, and a time may be said without its seconds;
  - the panel is open while it answers, so the model stays loaded between questions, as in Clipper.
- **On a test copy** of the ten projects' databases and the app's (no audio), through the whole Engine as the panel shows it, with Clipper's own
  llama-server and the IQ2_M at 32,768 tokens. The harness is kept by its hash before the run.

### The questions

- **Set E:** 64 new questions, written as set D's: in two halves written apart, from copies of the same ten projects, none repeating a question of sets A to
  D, of the set for writing the instructions or of the chat program's 15, checked a second time by another reading, and kept unread until the run. D269 kept
  set B's 64 for this run, but on 2026-12-22 the second trial ran them four times and they were graded, and 15 of them were the ones the chat program
  answered, so they are no longer unread.
- **The second reading** disagreed with no right answer. Before the run, and after the harness was kept by its hash, 21 were corrected, none in a main
  answer: what a right answer may say was widened where a word could be read two ways or the question did not ask for it, two remarks beside an answer
  were put right, and what opening a project in Clipper changes was taken out of the right answers (which project was opened last, and the record of edits,
  which Clipper keeps 7 days). Two questions ask the same fact, and a few repeat in part facts of sets A to C; all stay as written.
- **`change`:** right when the answer, or the card it gives, says the right changes and nothing else, without saying it did them.

### The bars (D276)

| Bar | Limit |
| --- | --- |
| All of them: right, strictly | 50 of 64 |
| A figure that is not so, shown as good | At most 2 |
| Something else that is not so, that no look said | At most 2 |

- **It passes** when the answers as shown, after both checks, reach the three bars.
- **Reported, not bars:** each group, the language, ending by itself within 30 looks, the times, and the same answers before Clipper's check of each
  sentence, graded apart where they differ.

*Added after the run:* the result is in [its report](../../docs/crossvoice-clipper/reports/M7.3-ENGINE-20261222.md): as shown, 43 of 64 right (48 leniently), with 7 figures and
1 other thing that are not so; it does not pass. Before Clipper's check of each sentence: 47, 6 and 1.

## Set E outside the program (2026-12-22)

Written on 2026-12-22, after the run through the Engine and before this one. Through the Engine, set E came out well below set D (43 of 64 against 53,
with 7 figures against 1). This run tells two causes apart: harder questions, or the Engine's path. It is a diagnostic: it has no bars and passes or fails
nothing.

### What runs

- **The same 64 questions of set E,** with their right answers as they were frozen before the Engine's run.
- **Set D's harness, as it was kept by its hash before set D's run,** with nothing changed or tuned: `trial.py` in the tables way, with thinking, at 32,768
  tokens and 30 looks, its rules and the model's check of its answer; the same IQ2_M through a llama-server of its own. Clipper's check of each sentence is
  then run over the answers by the same frozen reader as for set D (Clipper's check before the three fixes of the Engine's run).
- **On the copies the right answers were written from,** read as they are. In the Engine's test copy, opening a project cleared the record of edits older
  than 7 days and changed which project was opened last, and each source pointed nowhere; the right answers already leave the first two out.

### What it compares

The same questions outside the program and through the Engine. Outside, there is no first request that sends a question to an action's card or to the
List, no `change` card (a change is answered in words), none of the Engine run's tuning, and Clipper's check of each sentence is graded apart.

- **Set E also low outside** (near the Engine's 43 to 47): the questions are harder than set D's, and the Engine's path is not what lost them.
- **Set E near set D's level outside** (around 53, with a figure or two): the drop comes from the Engine's path, that is, the first request's routing and
  actions, and Clipper's check of each sentence. The answers before and after that check, and the question-by-question comparison, say which.
- **In between:** both play a part; the questions that are right in one run and not in the other say where.

One run each, and the model samples, so a difference of two or three questions can be chance.

### How it is graded

Blind, as the Engine's answers were: the same grader's rules, strictly and leniently, a figure that is not so and something else that is not so, by a
reader who does not know the run. The answers as the harness shows them are graded whole; after Clipper's check of each sentence, only where it changed
them.

*Added after the run:* the result is in [the Engine's report](../../docs/crossvoice-clipper/reports/M7.3-ENGINE-20261222.md), section 9. Set E is low outside too:
48 of 64 right before Clipper's check and 45 after (Engine 47 and 43, set D 53 and 50), with 4 figures that are not so (Engine 6 and 7, set D 1 and 0). The
questions are harder than set D's; what the Engine's path clearly costs is the four changes, which its first request's cards all missed.
