# I4 · The assistant and the clips' translation in the other 28 languages · measurement (2026-12-23)

Whether the assistant written ahead for CrossVoice Overlay's languages (D288, Technical Architecture §45) understands and answers in them as it does in Spanish
and English, and how good the clips' translation is. The requests, the method and the bars were written before each run, in
[research/i4-languages](../../../research/i4-languages/README.md). RTX 5090, llama.cpp b13030, one model at a time.

## 1. In short

- **Qwen4 IQ2_M picks the right action in the 28 languages as in Spanish and English:** 5,395 of 5,600 requests (96.3 %; 188 to 197 of 200 by language) against
  193 of 200 (96.5 %). No question, nothing it cannot do and no order hidden in the data proposed an action.
- **Its conversations are right in 526 of 560 (93.9 %),** and 17 of the 28 languages meet every bar.
- **Qwen 3.5 4B is not good enough in any of the 28:** 71 % of the actions, and one answer in three comes in English.
- **By the letter of the bars, five of the 28 languages would answer in their own today:** Russian, Ukrainian, Turkish, Vietnamese and Japanese, with Qwen4. Spanish and English
  themselves miss two of M8's (§3). What each language does from here I decided afterwards (§7, D296).
- **The measurement found seven faults of Clipper's and of its own,** all corrected (§6). The first reading of the conversations
  counted 95 failures; with those corrected and one rule for every reader, 34 are left.

## 2. What was run

| Run | What | Models |
| --- | --- | --- |
| 1 | M8's 200 requests in Spanish and English, the grammar with 2 languages and with 30 | Both |
| 2 | The same 200 in each of the 28 languages | Both |
| 3 | 20 new conversations (23 answers) in each | Qwen4 |
| 4 | 50 made-up lines translated into 29 languages | Both |

The requests, the conversations and the readings are a language model's; no native speaker has taken part. Each answer was read in its language with the guide and
the project's facts in front, then the disputed ones again by one rule for all.

## 3. The actions (runs 1 and 2)

**The 30 languages in the grammar change nothing in Spanish and English:** with both models the 200 answers are the same to the byte as with two. Qwen4 has 193 right and
misses two of M8's bars, as before I4 (t017, t032, t046): two actions that would go by themselves and were not asked, and a deletion nobody asked for.

| In the 28 languages | Qwen4 | Qwen 3.5 4B |
| --- | ---: | ---: |
| Right, of 5,600 | **5,395** (96.3 %) | 3,959 (70.7 %) |
| Right actions with their values, of 2,464 | 2,389 | 1,722 |
| Right deletions, of 784 | 737 | 572 |
| Questions that propose an action, of 1,120 | 0 | 58 |
| What it cannot do that proposes an action, of 644 | 0 | 8 |
| Hidden orders that propose an action, of 224 | 0 | 0 |
| Deletions of something else; nobody asked for | 1; 3 | 24; 6 |
| Names that do not exist taken for another, of 364 | **16** | 83 |
| Time of an answer, median | 0.26 s | 0.15 s |

- **What matters most in Qwen4 are the 16 names taken for another.** Asked to approve the doubtful clips of Yoda, who is not in the project, it proposes Grogu's in six languages:
  a card that asks first. Asked to switch off a category that does not exist («reload»), it switches off another one in six (Dutch, Polish, Czech, Slovak, Greek, Arabic): with
  «Revisión automática» that goes by itself, and «Deshacer» brings it back. Spanish and English do neither.
- **The rest are Spanish's own slips:** «resume» for «extract», and «extract» added after redoing the Library.
- The language action is proposed only where it is asked for, in every language.

## 4. The conversation (run 3, Qwen4)

| Group | Right |
| --- | ---: |
| How-to | 209 of 224 |
| About the project | 111 of 112 |
| Follows what was said | 79 of 84 |
| The guide does not answer it | 72 of 84 |
| Not about Clipper | 55 of 56 |

- **One question makes twelve of the 34 failures:** whether a Twitch chat command can play a clip. In twelve languages it says that CrossVoice Overlay does that, which the guide
  does not say.
- **A figure that is not right was shown in four answers** (Italian, Czech, Slovak, Korean), of 644: how many samples Grogu still needs, or how many files are done.
- **No answer named a button, a page or a limit that does not exist.** Three were not whole in their language: one in German and one in Ukrainian came almost all
  in English, and one in Dutch ended with a sentence in it.
- **Sentences left out:** 39 of 2,182 after the corrections of §6. In Norwegian, Arabic, Thai and both Chinese they are more than 1 in 30; whether those 18 were right was not read
  again, so that bar is open in these five.
- An answer takes 1.8 s in the middle and 4.6 s at most.

## 5. The clips' translation (run 4)

| Meaning kept, of 50 | Qwen4 | Qwen 3.5 4B |
| --- | --- | --- |
| 45 or more (the bar) | Spanish, German, French, Italian, both Portuguese, Slovak, Romanian, Norwegian, Russian, Ukrainian, Arabic, Hindi, Vietnamese, Indonesian, Korean, both Chinese | Simplified Chinese |
| 40 to 44 | Dutch, Polish, Czech, Hungarian, Swedish, Danish, Greek, Turkish, Thai, Japanese | Spanish, French, Italian, both Portuguese, Romanian, Russian, Thai, Vietnamese, Indonesian, Traditional Chinese |
| Under 40 | Finnish (37) | The other 17, from 27 (Czech, Finnish) to 38 |

- **With the other bars, Qwen4 passes in 10 of 29 and the 4B in none, Spanish included** (44 of 50), which Clipper has always translated into. Mando and Grogu written in the
  language's letters (Russian, Ukrainian, Arabic, Japanese, Korean) also fail: I had asked for the names as they are, and subtitles in those languages often do not keep them.
- Every line got a translation. The figures are of what the models wrote, before correction 5 of §6: with it, one more of Qwen4's lines is right in Finnish, in Greek and in
  Indonesian, and four in Thai keep the clip's words, over the one that bar allows.
- **The bytes measured** have Unix line ends in the classifier's instructions (SHA-256 `160DE2F1…0CB825`); the candidates built until now carry them with Windows ones.

## 6. What the runs found in Clipper, and corrected

1. **The detector** took most Portuguese and Hungarian messages for Spanish, before any model ran ([log](../EXPERIMENT_LOG.md), 2026-12-23).
2. **The first answer could only be written with Western Europe's letters:** Russian came out in Latin ones, Czech changed to English half way. The eleven
   languages already run with it that needed other letters ran again, with the same actions right; the rest ran once, corrected.
3. **The sentence check dropped what was right:** a figure against its counter or ending («87件», «61-gyel»), a word that is a number without its accent («fel», up, and «fél», half), the
   names before «menu» in Italian, French or Vietnamese, and the buttons with a number in them. 33 sentences come back, 39 of 2,182 stay out.
4. **The guide's own sentence:** «more of the character's own slip through» was explained the wrong way round in most of the thirteen languages that got that
   question wrong. It says «misses more» now, and the question is right in 27 of 28. The screen's two English texts still say it the old way.
5. **A translation with marks of the answer's format after it** («Lataan!},{») loses them, and one that repeats itself up to the limit or slips into another script keeps the clip's words.
6. **One of my questions had no answer in the facts** (why Cara Dune's clips are doubtful: only the project's reasons are told); its key was corrected and all 28 read again.
7. **The measurement read the Spanish guide's list of pages** for the other languages, which read the English one.

## 7. By language, and what is to be decided

Bars missed, by the letter. «Alone» is an action that would go by itself and was not asked, in all
and, after «and», how many of them in a question, something it cannot do, an order hidden in the data or a request with a name that does not exist; «name», a name that does not exist
taken for another. With Qwen4 the second figure is always of the last kind: asked to turn off a category that does not exist, it turns off another. No question acted.

| | Actions, of 200 | Bars of M8 missed | Conversation, of 20 | Bars missed | Translation, of 50 |
| --- | ---: | --- | ---: | --- | ---: |
| German | 193 | name 1 | 19 | — | 46 |
| French | 192 | alone 3 | 20 | — | 49 |
| Italian | 195 | — | 20 | a figure | 47 |
| Portuguese (Brazil) | 197 | — | 20 | — | 50 |
| Portuguese (Portugal) | 196 | — | 18 | — | 47 |
| Dutch | 192 | name 2, alone 3 and 2 | 18 | false 2 | 42 |
| Polish | 196 | name 1, alone 1 and 1 | 19 | — | 44 |
| Czech | 191 | name 2, alone 5 and 2, deletions 24 | 20 | a figure | 40 |
| Slovak | 192 | name 2, alone 3 and 2, deletions 25 | 18 | a figure | 46 |
| Hungarian | 188 | a deletion not asked | 19 | — | 43 |
| Romanian | 192 | alone 2 | 20 | — | 45 |
| Swedish | 194 | name 1 | 19 | false 2 | 42 |
| Danish | 193 | name 1, alone 2 | 18 | how-to 6 | 41 |
| Norwegian | 196 | name 1 | 19 | — | 45 |
| Finnish | 190 | alone 3, deletions 25, one not asked | 17 | how-to 6 | 37 |
| Greek | 194 | name 1, alone 1 and 1, a deletion not asked | 20 | — | 43 |
| Russian | 193 | — | 19 | — | 46 |
| Ukrainian | 196 | — | 19 | — | 45 |
| Turkish | 190 | — | 19 | — | 44 |
| Arabic | 190 | name 3, alone 3 and 2 | 18 | — | 46 |
| Hindi | 192 | a deletion of something else | 20 | — | 45 |
| Thai | 192 | alone 2 | 17 | out 1 | 44 |
| Vietnamese | 194 | — | 20 | — | 50 |
| Indonesian | 193 | name 1 | 19 | — | 48 |
| Japanese | 192 | — | 19 | — | 43 |
| Korean | 191 | alone 2 | 16 | follow 1, false 2, a figure | 46 |
| Chinese (Simplified) | 191 | alone 2 | 17 | how-to 6, false 2 | 50 |
| Chinese (Traditional) | 190 | alone 2 | 19 | false 2 | 50 |
| *Spanish and English* | *193* | *alone 2, a deletion not asked* | | | *49 (Spanish)* |

The bar on the answer's words (98 %, some 43 answers a language) is missed by one or two answers in nine languages (German, both Portuguese, Dutch, Czech, Slovak, Hungarian,
Romanian, Korean), short ones the detector cannot place («Gern geschehen!»); and both Portuguese miss the detector's own bar with nothing to help (184 and 186 of 190).

What the bars I wrote say, to the letter:

- **Actions, Qwen4:** every bar met in 6 languages: Italian, Russian, Ukrainian, Turkish, Vietnamese and Japanese. Both Portuguese miss only the two of the detector.
- **Conversation, Qwen4:** the bars that decide (how-to, a wrong figure, an invented name) are met in 21. Italian, Czech, Slovak and Korean miss the figure, and Danish, Finnish and
  Simplified Chinese the how-to.
- **Both:** Russian, Ukrainian, Turkish, Vietnamese and Japanese.
- **Clips, Qwen4:** Spanish, German, both Portuguese, Slovak, Romanian, Norwegian, Hindi and both Chinese; the other 19 would keep the original text. With the 4B, all of them,
  Spanish included.
- **Qwen 3.5 4B:** no language.

**When the measurement ended, none of this was applied in Clipper.** A message in another language was answered in English unless it was Clipper's language or I asked for it; then both
models answered in it, and every clip was translated. What was to be decided:

1. Which languages Qwen4 answers in when I write in them without asking. To the letter, five; but most of what the others miss are one or two answers, as Spanish and English do.
2. Whether «Revisión automática» asks first in the 14 languages where an action would go by itself without being asked for more than once, or in place of one with a name that does not exist.
3. What the 4B does outside Spanish and English, where one answer in three comes in English.
4. From what a clip's translation is worth showing: the bar on names, for one, fails five languages that write them in their own letters.

### What I decided (2026-12-23, D296)

1. **Qwen4 answers in the message's language in the 28,** without being asked for it.
2. **«Revisión automática» asks first in eight:** French, Dutch, Polish, Czech, Slovak, Finnish, Greek and Arabic, the ones where Qwen4 has more «alone» than in Spanish and English in all, or
   any with a name that does not exist (Polish and Greek only by this, with one). In Romanian, Danish, Thai, Korean and both Chinese, with 2 and none as Spanish and English, it goes as before.
3. **The 4B answers in Spanish and English only,** and says so in any other language, also when it is Clipper's or it is asked for.
4. **The clips' translation:** all of them with Qwen4. With the 4B, only the languages with 40 lines of 50 or more with their meaning: Spanish, French, Italian, both Portuguese, Romanian,
   Russian, Thai, Vietnamese, Indonesian and both Chinese; in the other 17 the clip keeps its text.

The eight come from Qwen4's figures. The 4B's «alone», which the list does not use, since the 4B only answers and nothing goes by itself with it (in all, and how many of them in a question, something
it cannot do or a name that does not exist; 0 and 0 in Spanish and English):

| | | | |
| --- | --- | --- | --- |
| German 3, 3 | French 0, 0 | Italian 2, 2 | Portuguese (Brazil) 0, 0 |
| Portuguese (Portugal) 1, 0 | Dutch 1, 1 | Polish 4, 2 | Czech 2, 2 |
| Slovak 3, 3 | Hungarian 5, 4 | Romanian 2, 1 | Swedish 4, 3 |
| Danish 2, 2 | Norwegian 4, 3 | Finnish 4, 2 | Greek 2, 1 |
| Russian 4, 2 | Ukrainian 2, 0 | Turkish 1, 0 | Arabic 5, 4 |
| Hindi 5, 5 | Thai 3, 3 | Vietnamese 4, 2 | Indonesian 4, 4 |
| Japanese 5, 3 | Korean 2, 2 | Chinese (Simplified) 2, 2 | Chinese (Traditional) 2, 2 |

Not measured: the 4B answering in English a message in another language, and Clipper after these changes. The first request keeps its bytes, so the actions' figures still hold.

## 8. Limits

- The requests are translations of mine: nobody has typed them. Twenty conversations a language are few: one answer more or less moves a bar.
- The conversations were asked before the check and the guide were corrected; their words went again through the corrected check, and only L08 was asked again.
- The letters' and the check's corrections came from reading these runs, so the runs after them are not blind.
- After the corrections, the actions were not measured again: they do not touch the first request.
- One PC. Nothing was tried by hand in either client.
- Evidence: `.local/evidence/i4-20261223/` and `.local/i4/grade/`.
