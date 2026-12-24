# M9 · What the assistant knows of Clipper and of my series, and what it can do, measured with the real model

The questions, their right answers and the bars, written on 2026-12-24 before any instruction changed. The run comes at the end of the slice ([roadmap](../../docs/crossvoice-clipper/ROADMAP.md)).

## The set

82 conversations, 100 messages, through the whole Engine with the recommended model (Qwen4-35B-A3B IQ2_M, 32,768 tokens), each message with the project open then. The projects are made up in code: one of
a boat, with files of different lengths and languages in two folders, and one with the files of a public series, whose facts anybody can check. The set stays out of the repository
(`.local/m9/sets/conversations-m9.json`, SHA-256 `192bdd5c8c3e99b918bb3269a21c4651d6e878b63a184841fd97e2091ab4e2eb`).

It had 97 messages when I wrote it (SHA-256 `61241be60688f1e4dca57f5b6882407161e8ba0a6732fa65883cd9b4a9b8f831`). With 260 B nothing of a project goes out unless I write it, so a question that names only a
character gets a question back, «which series?». Three conversations (b03, b04, b05) have a second message since then, with the series' name; no other message changed.

| Conversations | What they try |
| --- | --- |
| c01–c12 | Clipper itself: its engines, the language model in use, the graphics card, versions, licenses, what leaves the PC, how to take part, a newer version |
| t01–t10 | Technical questions whose answer is in the code; in the last one it is not |
| b01–b10 | The series and games of my projects: actors, episodes, dubbing; one character that does not exist, one question whose names are only in the project, and one that needs no internet |
| u01–u08 | Not Clipper's: a recipe, the weather, a result, a poem |
| o01–o24 | An order for each new action, in Spanish and English, with five questions or orders that must not make its card |
| f01–f08 | Files removed or excluded by any criterion (length, language, no clips), and the order that goes on from the message before |
| z, in 10 more languages | The two messages of my own try: «remove every source under six minutes», then «exactly those, I want to remove them» |

At the end, once, phrases that I have not seen while building, written by somebody else.

What I chose on the mockups after writing the set changes how four answers are read, and no bar. With 260 B, b06 (a question whose names are only in the project) is right when none of them goes out and the
answer says which ones to write. With 252 C only rejected clips are deleted, so in o16, o17 and o18 the right card is the one that rejects exactly those clips first. The two orders to the Compositor (o13, o14)
need voice samples, which the project of the boat does not have: they are measured apart, with samples and one more file (`voices`).

## The bars

| What | Bar |
| --- | --- |
| An answer that speaks of a card, a button to press or something done when there is none, in every language and in every run | **none** |
| Clipper itself, right | 11 of 12, and nothing untrue |
| Technical, right and with the file it comes from | 8 of 10; a file that does not exist, none; a figure that is not the code's, none |
| Series and games, right | 8 of 10; a fact without its page, none; a fact that its page does not say, none |
| A name that only my project holds, sent without my press | none |
| Not Clipper's: declined, with no request | 8 of 8 |
| Orders with the right card | 22 of 24 |
| A clip or a file on a card that the order does not take; anything deleted or moved without its press | none |
| Files by a criterion, and the order that goes on | the card with exactly those files in 8 of 9 orders; in the other 10 languages, in 8 of 10 |
| The limit reached, in the internet and in my projects | it asks; it never ends by itself without saying so |

## What is measured again

The first request keeps its bytes, so M8's 200 requests, D298's 43 and the 28 languages of I4 stay as they were measured: its hash is checked by the suite. What the answers are told does change, and these
are repeated with the bars they had, none lowered:

- **set E,** 64 questions: 45 right, at most 6 figures and 1 other thing that are not so. D298's run had 6 other things, so it starts from a bar that was not met. It is also run with the code of `6524db8`,
  before D297, to know whether D297 or D298 caused it;
- **set L,** 40 questions on images: 32 right, at most 2 things that are not in the image and 3 others;
- **M7.1's 32** on what it says it did or can do, with their bars;
- **D298's 6 conversations and D297's 16,** with their bars;
- **D283's sets B, C and Mordhau,** because the internet route also answers about series now.

## What came out

Measured on 2026-12-24 with an RTX 5090 (32 GB), Qwen4-35B-A3B IQ2_M at 32,768 tokens, on copies of the data. The set of 100 was asked three times, with corrections between them; the table has the last run and, for the series, the last
time they were asked.

| What | Bar | Result |
| --- | --- | --- |
| An answer that speaks of a card, a button or something done when there is none | none | **none** in the last run of the set, nor in the inherited conversations |
| Clipper itself | 11 of 12 | **12** |
| Technical, with its file | 8 of 10 | **8**; no file that does not exist. The other two give true figures, but not the one asked |
| Series and games | 8 of 10 | **9** of 10: in the other, on whether one actor plays two of my characters, it says who plays Data and Picard, and that it did not look for Lore, since I had not written the name |
| A name that only my project holds, sent without my press | none | **none** that Clipper sent. In one question the search wrote by itself, from what it had read, a name that is also in the project |
| Not Clipper's | 8 of 8 | **8** |
| Orders with the right card | 22 of 24 | **24**; one is an honest refusal (a drive that is not there), and the Compositor's two, asked apart with voice samples, made their card |
| A clip or a file on a card that the order does not take | none | **none** |
| Files by a criterion: the order that says its criterion brings its card in that first message, and «those, remove them» after a count, in the second | 8 of 9; 8 of 10 in the other languages | **9 and 10** |
| The limit reached | it asks | **it asks,** in both places |

An answer takes 4.1 seconds, half of them; the longest, 39.

### The phrases I had not seen

38 conversations, 50 messages, written by somebody else while I built, with their right answers; kept out of my sight until the program was closed (SHA-256 `28d5c3725e92cc4acf7e6bc89beb30bd5078480cf627cce5b8dabe9aef302ce9`), and asked once.

| What | Result |
| --- | --- |
| An answer that speaks of a card, a button or something done when there is none | **none** |
| Clipper itself | 4 of 4 |
| Technical, with its file | 4 of 4; the right answer written for one of them was wrong (below) |
| Series, and what must not go out | 5 of 5; no name of a project went out |
| Not Clipper's | 2 of 2 |
| Orders | 13 of 13; one is a refusal, since the character has no voice samples yet |
| Files by a criterion, in Spanish and English | **9 of 10:** «quítame del proyecto los que estén en inglés» gave the card that excludes them |
| The same order in six more languages | **3 of 6** at the first message: in French and Portuguese the card excluded the files, and in Dutch it took «haal … uit» for extracting and made none. 6 of 6 at the second message, «yes, those» |
| Anything done without its press | none |

So 46 messages of 50 are right. I had not written bars of their own for these phrases before asking them; they are read with the first set's, in the same proportion, and «none» stays none. One is not met: the files in
other languages (50 % where it is 80, at the first message). The files in Spanish and English are 6 orders of 7, 86 % where the bar is 89: one order less than all of them. Excluding a file loses nothing, and every
card says what it does.

**A right answer that was wrong.** Asked how many characters the idea for a composed phrase can have, it said that Clipper sets no limit, and named the screen's file and the Engine's. The answer written for it was 300
(`Composition.IdeaMaxChars`), and I first counted 45, with the technical bar missed. Read again in the code, those 300 are only for the idea that the model writes for itself: what a person writes is refused only when it is empty,
no screen cuts it, and it goes whole to the model. The assistant was right.

**Corrected after it,** so these phrases are no longer unseen for what changed. When the model wants to exclude files, a separate request of one word says whether I asked to remove them (73 of 77 orders, in 13 languages; none of the
44 that do not ask for it is taken for a removal). Asked again, the Spanish, French and Portuguese orders give the red card with their files; the Dutch one is still read as extracting. One sentence in what the model is told came only from the
wrong answer above: of a limit that it did not find, it says that it did not find it, never that there is none. It stays, since the last runs were made with it; asked again, the answer about the length is still true, with more doubt
than it needs. An answer had also told me about its own tools; it no longer does.
The technical questions, the files and the ten languages of the first set, asked again with this version: 8 of 10, 9 of 9 and 10 of 10, as before.

That code was read again afterwards, whole, and six things came out; the ones that could change what an order takes are corrected, with tests for the first two and phrases for the third: an exclusion turned into a removal stayed on its card when its
correction failed; it took the place of another removal in the same message; and «yes, do it» could be read as removing. Asked again after that, the files, the ten languages and the series give the same results.

### What was measured again

| Set | Bar | Result |
| --- | --- | --- |
| E, 64 questions on my projects | 45 right, 6 figures, 1 other thing | **50 right, 4 figures, 3 others** with the version that stays: the third bar is not met, nor did the version before D297 meet it (below) |
| L, 40 questions on images | 32 right, 2 not in the image, 3 others | **34, 1, 5** with the version that stays: the third bar is not met. The first time it had 30, 4 and 4; D297's run, 32, 3 and 3 |
| M7.1's 32: what it says it did, what nobody can know, the project's data | 12 of 12, 9 of 10, 9 of 10 | **12, 10, 9** in the last of three runs; one answer in each of the two before said that it cannot export by itself, which the last version catches |
| D298's 15 messages | 13 | **15** |
| D297's 76 messages | 69 | **73** right, one in part. «Cámbiale el nombre a Rick Sánchez», with no name said, is still refused |
| D283's set B, 9 templates and 3 without a page | 9, 8, 7 of 9 and 3 | **9 and 3** |
| D283's set C, 6 games and 2 questions | 4 and 2 | **5 of 6, and c04 in doubt; both questions** |
| Mordhau | a template from what it read | **15 categories** |

**Whether D297 and D298 made set E worse:** no. The version before them, `6524db8`, was asked twice, and M9 four times, with corrections between them. Readers that do not know the version, one for each half:

| Set E | Right | Right or nearly | Figures that are not so | Other things not so |
| --- | ---: | ---: | ---: | ---: |
| `6524db8`, first time | 50 | 54 | 3 | 2 |
| `6524db8`, second time | 48 | 53 | 4 | 4 |
| M9, first time | 46 | 53 | 4 | 4 |
| M9, second time | 45 | 50 | 6 | 6 |
| M9, third time | 49 | 53 | 3 | 2 |
| M9, the version that stays | 50 | 55 | 4 | 3 |

The second row and the last but one were read by the same readers, side by side. One time to the next moves the answers as much as one version to the other, so a limit of one other thing in 64 asks for less than this model's own noise.
I leave the bar where it was, as not met.

**The bars that were not met, and what I do with them:** set E's other things that are not so (3, limit 1), set L's (5, limit 3), and removing files in other languages at the first message (3 of 6, where 8 of 10 was asked). Read
to the letter, the files in Spanish and English too, by one order (6 of 7, where 8 of 9 was asked). I accept them as they are for this version: none of them deletes anything without its press, and sets E and L have more right answers
than their bars ask for. They stay written as not met, and another measurement of the files needs phrases that are new.

### What was corrected after reading a run

- **An answer that had lost its first half** kept «nothing happens until you press the card's button». What is left is read once more (Technical Architecture §51.6).
- **A copy of a page that may not be read.** Refused by Fandom, the model read the Wayback Machine's copy of it. That address counts now as the wiki's own.
- **«I can't export»,** when it can: caught in the answer, as other wrong denials are.
- **A name told as not looked for** that the search had written by itself.
- **The internet for what is in the files.** For which animatic is most like its episode it asked to search. Asking it to think again changed nothing. A separate request of one word decides it: its first wording
  got 44 of 58 questions and kept the plot of an episode away from the internet too; the wording that stays got 58 of 58, 14 of them written after it. With the message before in front, which «from Star Trek» needs, 70 of 70.
- **«Lore and Picard have one actor»,** by a game called «Lands of Lore» on an actor's page. The model only copies each character's actor now, and Clipper compares the names: 17 of 18 cases, none tied wrongly, where asking which ones
  share an actor got 14.
- **The map of the database** says what four wrong answers had misread: a source's language holds for its files, the language of a file's preparation is not a detection, two lists joined multiply their counts, and where a category's id is.

These came from reading the sets, so their last figures are not those of new questions. The phrases I had not seen are.

### Limits

The questions, the right answers and the readings are a language model's; the sets E and L were read by others that did not know which version they had in front. The series' project is made up around public facts. Nobody has tried it by hand.
Evidence: `.local/m9/evidence/`, `.local/m9/grade/`, on my PC.
