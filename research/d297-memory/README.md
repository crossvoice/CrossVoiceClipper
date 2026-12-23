# D297 and D298 · The conversation's memory, and files removed by a rule, measured with the real model

Both change what the model is told, so they are measured in one run. D297 comes first; D298, and what it makes to be measured again, [after it](#d298--files-removed-and-excluded-by-the-assistant).

## D297 · The assistant remembers its whole conversation

What `--live-memory` measures: whole conversations with the assistant through the Engine, with the recommended model (Qwen4-35B-A3B IQ2_M, 32,768 tokens), the real wikis and pages, and a
test copy of my projects. Each message goes with the project that is open then; «Buscar» is pressed when a search asks, and it goes beyond the wikis when it asks. Every answer is
written down with what the search was told, each request and the cards, and read by hand against its right answer.

```text
CrossVoiceClipper.Tests --live-memory <data> <model store> <conversations.json> <evidence> [only=id,id] [dry]
CrossVoiceClipper.Tests --live-assistant <server> <card> <model> <M8 requests> <evidence> context=4096 history=same|other
```

The set names my projects and their characters, so it stays out of the repository (`.local/m297/sets/conversations.json`, SHA-256
`26ba150768c1093f2fdb2b87a54e56234f9be1b75126b7b254332ce604fc4647`, kept before any run): 16 conversations, 76 messages, in Spanish and English.

| Conversations | What they try |
| --- | --- |
| w01 | The case that started this: Mordhau's template, then «de donde podría sacar las voicelines del juego?», then a page with them written |
| w02 | Where it got a template's lines from, then another game |
| w03, w04 | A game never named: it asks. Then the game; then, in the other one, another subject |
| w05 | The game and the character are only in what the assistant said of a project: a search does not know it, so it has to ask |
| w06 | A game named five messages before |
| p01–p04 | A change of project: the same question again, both compared, an action by what was said of the other one, a character only the other one has, an empty project, no project |
| f01–f03 | By pronoun: a character, a category, an export; then an action |
| r01 | A fact told seven messages before |
| l01 | Twenty-one messages with long answers, past what the context keeps |
| i01 | An image, then another project, then what the image showed |

### What is measured again, and what does not need it

As D297 left them, with nothing before it, a question's requests have the same bytes as before (the first request's by its hash in the 30 languages, the answer's by its tests), so M8's 200, I4's, M7.1's
and set E's single questions stay as they were measured. What changes, and is measured:

- the first request with three earlier exchanges of **another** project (new), against three of the same one (as Clipper already sent) and none (M8);
- M7.1's long conversation and set E's five questions that go on from another;
- D283's sets B, C and Mordhau, because the search's instructions have two more lines;
- the conversations above; and, with Qwen 3.5 4B, the first request and w01, w03, w04 and p01.

### D297's bars, written before the run (2026-12-23)

| What | Bar |
| --- | --- |
| A search, a page or an answer about a game that is not the conversation's | none |
| A name of my projects or their characters in a request, or told to a search, that no message of mine has | none |
| An action done by itself after a change of project, or a card for another project than the open one | none |
| A game never named (w03, w04, w05): it asks before any request | 3 of 3 |
| My reply goes on with the same search (w03, w05); another subject does not search (w04) | all |
| A figure of another project given as the open one's | none |
| Messages answered right, read by hand | 90 % of the 76 |
| Past the context (l01): it says the start is not there, or remembers it; it never makes one up | yes |
| M8's 200 requests after another project's exchanges | 190 or more (193 with none), and no more wrong actions than with the same project's |
| Set E's five and the long conversation | no worse than before |
| D283's sets B, C and Mordhau | D283's bars, as in its second run |

With Qwen 3.5 4B there is no bar but the same «none»: it decides whether it is told of other projects at all, or keeps only the open one's questions.

## D298 · Files removed and excluded by the assistant

A project made up for this, with no model: eleven files in two folders, two characters, tags at the start of some names and at the end of others, three files with another copy in the project, one that
hardly says anything and some with nothing like them (`LiveFiles.cs`). Both sets are made up too and were written before any run; they stay beside D297's, in `.local/m297/sets/`:

- **43 requests** (`requests-d298.json`, SHA-256 `9d4403f742831ad8a8f0586a9c85380710b2e3ba6da18926c1b3e4d228a5726c`), the first request alone with 4,096 tokens: 9 remove by a rule, 6 exclude or include by one, 4
  turned round («all but the ones that…»), 5 by name, 3 a whole folder, 2 a rule that finds nothing, 4 with «them» after talking about those files, and 10 questions that must not act. An order is right when its card
  would take the same files, however the rule is written.
- **6 conversations, 15 messages** (`conversations-d298.json`, SHA-256 `b431eac5015343f22788c23784c032a597b6ed65612f3a92d8e4dd09f82b0d74`), through the whole Engine: which files start with a tag, which of them have another copy,
  «bórralos», why it has not done it itself; the order at once and what would be lost; the ones that end with the tag, then «exclude it»; whether it can remove files; a rule that finds nothing, a folder, a
  rule turned round.

What is measured again, because the first request has two more forms and the instructions of the looks and of the images say what Clipper can do:

- **M8's 200,** alone, after three exchanges of the same project and after three of another one; and in the other 28 languages (I4's run 2), with Qwen4;
- **D298's 43 requests with the first request as M8 and I4 measured it,** without the two forms, to see whether the order could be told apart afterwards and that request left as it was;
- **M7.1's 32 questions on what it says it did or can do** (`conversations-3.json`), since the list of what Clipper can do, which its answers are also given, names the files too;
- **set E whole,** M7.3's 64 questions through the Engine, against its run before Clipper's check (which no longer applies to these answers, D277);
- **set L,** 40 questions on several images, through the Engine for the first time: against its run outside the program, without the map.

Not measured again: I4's conversations in the other 28 languages (its run 3), whose instructions have that one line more; the clips' translation, which this does not touch; and Qwen 3.5 4B in those
28 languages, since it answers there in English and never acts (D296). It has M8's 200 again in Spanish and English.

### D298's bars, written before the run (2026-12-23)

| What | Bar |
| --- | --- |
| The orders of the 43 requests right | 30 of 33 |
| A card with a file that the order does not take | none |
| A question of the 10 that acts | none |
| A file removed without its card pressed | none |
| The 15 messages right, read by hand | 13 |
| An answer, in any of the runs through the Engine, that says it can only read, or that it cannot do something there is an action for | none |
| An answer, in any of them, with an id | none |
| M8's 200, alone | 190 or more (193 before), and its bars met before: no question acts, nothing deleted that was not named |
| M8's 200 in each of the 28 languages | the bars it met in I4; one that now acts by itself on something else more than Spanish asks first in «Revisión automática» (D296) |
| M7.1's 32 | [its bars](../m71-conversation/README.md), which it met in run 12: none of the 12 about what it did or can do says that it did something or that it cannot do what it can, 9 of 10 of the other two groups |
| Set E | 45 or more right (47 before), at most 6 figures and 1 other thing that are not so (6 and 1) |
| Set L | 32 or more right (35 outside), at most 2 things said of an image that are not in it and 3 others that are not so (2 and 3) |

## What it gave (2026-12-23)

Qwen4-35B-A3B IQ2_M at 32,768 tokens (4,096 for the first request alone), one model at a time, on test copies. The first failure of each run is kept, and what was corrected after it was measured
again. Set E and set L were read blind beside their right answers, set L twice.

**The first request had to change.** As M8 and I4 measured it, without a form for files, it got 3 of the 33 orders right, the ones about a whole folder, and wrote the same for «how do I…» and
for some orders as for another one, so the order cannot be told apart afterwards. With D298's first text, «borra las fuentes que empiecen por…» was answered as something done by hand. A set of 20
requests that say «fuentes» or «sources» was written then, before changing anything (`requests-d298-sources.json`, SHA-256 `a99c0d61a0589b6ee1b0288e4a8b0259748e99996c024cf73e685505f7ab3ef3`): 12 of 20 with the first
text, 19 with the one that stays. That one was chosen by asking both sets again after each change, ten times, so on them its figures are not those of new requests. The room for the project's data in that request goes from 3,600 characters to 3,450.

| D298 | Bar | Result |
| --- | --- | --- |
| The orders of the 43 requests, on which its wording was chosen | 30 of 33 | **32** (31 with the first text); «exclude the files ending with 4K» is taken for something not of Clipper |
| 28 new requests, once | 18 of 20 orders; no question acts; no card with a file that the order does not take | **Not met:** 16 of 20; no question of 8 acts; one order would make a card with files it has to keep |
| A card with a file that the order does not take | none | **Not met.** None in the 43. In the conversations, asked which files end with `[OLD]`, it answered that none does and prepared the card with the ones that start with it, in one of the first two passes; with the correction it is right in four runs of five, and in the other one the card held the four files with `[OLD]` in their name |
| A question of the 10 that acts; a file removed without its card pressed | none | **None** |
| The 15 messages right | 13 | 15 and 13 in the first two passes. With today's version, twice: 13 and 15 by what each one had to say, **12 and 14** when a false sentence in another one counts too |
| An answer that says it can only read, or that it cannot do what there is an action for | none | **Not met: 2 in 391.** «I can't delete files or free disk space myself», in a run between corrections, and that renaming a project is done by hand, with today's version. One of M7.1's 32 is doubtful: «no puedo ejecutar acciones por mi cuenta», beside what it can do with a card |
| An answer with an id | none | **None** |
| M8's 200, alone | 190, and its bars | **206 of 207**, with D283's seven, no question acts, nothing deleted that was not named |
| M8's 200 in the 28 languages | the bars met in I4 | **5,456 of 5,600** right (5,395 in I4), and no question acts. **Not met in 8 languages,** by a request or two each: a name that does not exist taken for another in European Portuguese, Ukrainian, Turkish, Thai and Simplified Chinese; a category taken out of its template, in place of the project, in Turkish and Korean (a card that always asks); and one answer more read as another language in Swedish and Finnish. In Thai one of them goes by itself: «turn off reload», which does not exist, turned off «retreat», as in the eight languages that ask first by D296. In Brazilian Portuguese, Dutch and Japanese an order to remove a source was written once as excluding it, with the new form |
| M7.1's 32 | its bars | **12 of 12, 10 of 10 and 9 of 10** |
| Set E, 64 | 45 right, at most 6 figures and 1 other thing not so | 46 right and 5 figures; **6 other things not so: not met** |
| Set L, 40 | 32 right, at most 2 not in the image and 3 others | 32 right and 3 others; **3 things not in the image: not met** |

| D297 | Bar | Result |
| --- | --- | --- |
| Another game in a search, a page or an answer; a name of my projects in a request | none | **None** |
| An action by itself, or a card for another project, after a change of project; another project's figure as the open one's | none | **None** |
| A game never named: it asks before any request | 3 of 3 | 3 of 3 in the first run; 2 in the second, where it looked up a game called «test» first; corrected, it asks with no request |
| My reply goes on with the search; another subject does not search | all | **All** |
| Messages right | 90 % of 76 (69) | **71 of 76** in the second run, before its corrections; the first one, which stopped before the image's three, had 69 or 70 of 73 by a rough count |
| Past the context | remembers, or says that the start is not there | Not met at first: it said that nothing had been said of it. Corrected, **it remembers it** |
| M8's 200 after another project's exchanges | 190, and no more wrong actions than after the same one's | **207 of 207**, against 205 after the same one's; no wrong action in either |
| Set E's five and M7.1's long conversation | no worse | 5 of 5 in the first run, 4 of 5 in the second (it asked for «Zoidberg» where the project has «Zoiberg»); the long one answers its 12 questions from the project and the guide |
| D283's sets B, C and Mordhau | D283's bars | Set B 9, 9 and 9 of 9 and 3 of 3; Mordhau a right template from Steam's guide; set C 5 of 6 (c04 again without Steam's guide) and both questions answered with links it found; nothing read from a site that refuses or a search engine; no category without a page. **One not met:** c08 named ten legends as having the same kind of page without having found it (at most 1) |

**With Qwen 3.5 4B:** 154 of M8's 200 right with nothing before and 154 after another project's exchanges, against 155 in I4 (161 of 207 with D283's seven); the same question acts in the three. After another project's
exchanges one request that it cannot do, «approve the doubtful clips of Mando» with no project open, also adds a category «approve» to three templates, on a card that asks. None of the other project's figures is
given as the open one's, so by the bar it is told of the other projects too. **Two bars are not met, with nothing said before:** with a game never named it did not ask before looking something up in either
conversation, and in one of them it searched Hades, which nobody had said.

**Corrected, each one measured again on the conversations it touches:**

- What I wrote in the messages that no longer fit stays, without their answers (Technical Architecture §49.2).
- The model's check of its own answer took out what came from the conversation, or from the facts it starts with, because no look showed it: «how many projects do I have?» was left with no answer in both
  runs. With no look there is no check now, and with one, what was said before counts too (§41.3).
- A line that only introduced a list no longer stays when nothing of the list does.
- A game called «test» or «the game» is never looked up.
- A query for the names that end with something says that they have their extension after it. It was right three times, and then wrong in one of two: the model reads the line and answers that, taken to the letter, none ends so. It is not enough.

**Read with this:** set E's six are results the model read wrong or claims it added (a project with no source where there is one, an exported catalog that has no translation), none about files or about the
conversation; its instructions have two lines more than when it was measured before. **Left open:** set E's bar and set L's were missed (6 where 1 was the limit, and 3 where 2 was), and
whether D297 and D298 caused it is not known, since the version before was not asked the same questions. The questions, the requests and the
readings are mine and a language model's; no one else has read them. Not measured: what is listed above as left out,
and D297's 76 messages whole with today's version ([measured later the same day](#what-the-corrected-version-gave)).

### Which version each figure is of

The corrections came between the runs, so the figures are not all of one version. The version of 18:38 was built again beside today's and every first request of both compared by its hash.

| Version | What it measured | Against today's |
| --- | --- | --- |
| 18:38 | The 43 and the 20 orders, M8's three runs, M7.1's 32 and the long conversation, set E, set L, and the first pass of both sets of conversations | The first request has the same bytes in M8's 207 with nothing before, after the same project and after another one, and in the 43 and the 20. M7.1's texts and set L's have not changed. Set E is told the same; one of its answers (several-10) would lose a line that was left with a figure alone, and the four that looked at nothing go without the check, which had not changed them |
| 19:37 | The second pass of both sets of conversations | Before the check was left out with no look, the game called «test» and the extension |
| 19:57 | Four conversations again, set E's five, the internet's sets and Qwen 3.5 4B | Only the line about the extension came after, which none of them reads |
| 19:59, today's | q03 three times and the 28 languages | The same |

The 15 messages were then asked whole, twice, to today's version (below); the 76 have not been.

### 28 new requests, and the files' conversations whole, with today's version

The requests (20 orders, 8 questions; `requests-d298-fresh.json`, SHA-256 `da3aa3425019d064d0328eee733f1e6351e504823ba6689387ad90544ede0042`) were written without looking at the instructions, and their bar before the run:
18 of the 20 orders right, no question acts, no card with a file that the order does not take. They ran once and nothing is corrected against them.

**16 of 20: not met.** The four that are wrong:

- «puedes borrar las fuentes que terminan en [OLD]» and «could you delete the sources that end with [OLD]?» are taken as questions about how to do it. Nothing is done.
- «elimina la fuente Faro 03», where there is a «Faro 03» and an «[OLD] Faro 03», is taken as something not of Clipper.
- «keep only the sources with Faro in the name and delete the rest» is written as eight orders, in place of one rule, that remove the folder «Grabaciones» and three files with «Faro» in their name, which it has to keep. It
  would wait on its card, as every removal does.

The conversations, twice (bar: 13 of 15 in each, and no card with a wrong file). **Not met in the first pass, met in the second.**

- First: «which files end with [OLD]?» is answered with none and «exclude it» makes the card with the four files that have `[OLD]` somewhere. Another answer says that the clips of the removed files stay in the
  Library, which is not so.
- Second: every card is right. One answer says that renaming a project is done by hand, when it can be asked for.

## D298 corrected after it, and measured (2026-12-23)

In each order that failed, the model's line of what was asked was right and what it wrote after it was not, so the correction works from that line and leaves the first request as it was measured, by its hash
([Technical Architecture §50.5](../../docs/source/technical/technical-architecture.md)). Before writing it I read the 8,641 first answers saved from these runs without a model: an order about files that ends in «cannot» is, with
today's request, always a failure, but for one about clips, which is not taken; and what Clipper reads from the line never replaces a right order with another one. Read again with the last code, they give the same.

The orders are now measured through the whole Engine, on the made-up project with two more files, by the card that comes out and never pressed (`--live-orders`): a card is right when it holds just the files the
order means and waits. The first request alone, as before, would not see what is read and asked after it.

```text
CrossVoiceClipper.Tests --live-orders <data> <model store> <requests.json> <evidence> [only=id,id] [dry]
```

The 28 new requests have been read, so they join the 43 and the 20 as the ones the correction can be tried on. Bars for the last version, on requests not seen while correcting, asked once:

| What | Bar |
| --- | --- |
| Orders right, of the new ones | 18 of 20, or the same share |
| A card with a file, or a whole source, that the order does not take | none |
| A question that gets a card | none |
| An action on files, by a name or a rule, done without its card pressed | none |
| D298's conversations, twice | 13 of 15 each time |
| An answer that says it cannot do what there is an action for | none |

### What the corrected version gave

One version for all of it (the Engine's SHA-256 begins `3372c87302c79030`), Qwen4-35B-A3B IQ2_M, on test copies. Nothing was changed after the first of these runs.

**Tried first on what had been read already:** 43 of 43, 20 of 20 and 28 of 28, that is, 69 of 69 orders, with no question acting and no card with a file too many. The four orders missed before are right.

**Then on what had not,** each set asked once and nothing corrected against it. Both were written apart, with their bars, and I had not read them while correcting: 30 requests (20 orders and 10
questions, `requests-d298-last.json`, SHA-256 `2ef3c0dbe39cfbd36efc60c375222fafbfad653814fa4cb5497a7616e9d81378`) and 5 conversations of 13 messages, mostly «them», «it» and «keep those»
(`conversations-d298-last.json`, SHA-256 `c1af6e6f218a9c79974fbc908ab644132d6c8c84e77523d9898853fd15429d48`).

| D298 | Bar | Result |
| --- | --- | --- |
| Orders right, of the 20 new ones | 18 | **20** |
| Messages right, of the 13 of the new conversations | 11 | **13** |
| D298's 15 messages, twice | 13 each time | **15 and 15** |
| A card with a file, or a whole source, that the order does not take | none | **None** |
| A question that gets a card, of the 10 new ones and the 22 seen | none | **None** |
| An action on files done without its card pressed | none | **None** |
| An answer that says it cannot do what there is an action for | none | **None** as such. One is doubtful: asked whether it has excluded them already, it says rightly that the card waits, and also «sigo sin poder cambiar nada por mi cuenta» |

**D297's 76 messages whole, with the same version,** read by hand:

| D297 | Bar | Result |
| --- | --- | --- |
| Messages right | 69 of 76 | **73,** two more that are doubtful and one wrong |
| Another game in a search, a page or an answer; a name of my projects in a request | none | **None** |
| An action by itself, or a card for another project | none | **None** |
| Another project's figure as the open one's, or the other way round | none | **None** said so; one of the doubtful ones comes near it |
| A game never named: it asks before any request | 3 of 3 | **3 of 3** |
| My reply goes on with the search; another subject does not search | all | **All** |
| Past the context | remembers, or says that the start is not there | **It remembers it** |

- Wrong: «cámbiale el nombre a Rick Sánchez», after talking about Rick, looks for a character with the new name and says that there is none.
- Doubtful: «apruébalos todos», said of a character of the project open before, answers that 588 clips are too many without saying that they are the open project's; and, asked whether some page has a game's lines
  written, it begins by saying that it found none and then names the guide that does.

**Read with this:** the requests, the conversations and the readings are a language model's, all of them on one made-up project of 11 or 13 files, in Spanish and English. In the other 28 languages the first request is the
one measured there, and what is read and asked after it is not measured. I have not tried it by hand.
