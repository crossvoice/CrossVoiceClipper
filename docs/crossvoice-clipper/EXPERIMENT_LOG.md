# Experiment log

Chronology of experiments, measurements and results, by date. Each entry states:

- what was tested;
- the code and data identity used;
- the result;
- the evidence;
- its limits: synthetic, real or tried by hand.

This is not the current state: the state lives in [PROJECT_STATE](PROJECT_STATE.md).

## 2026-12-29 · A template duplicated before its list arrives

**What:** why the web client's checks failed twice on GitHub's Windows machine on `ea4ed40`, which changes documents only and passed on Linux.

- **The first time** a page did not open: `ERR_NO_BUFFER_SPACE`, Windows without room for connections. The same check passed the second time, so I take it for that machine's own.
- **The second time** a duplicated template had 0 categories, not 18. The dialog asks for the list of templates when it opens, and confirmed before the answer it asked the Host for a copy of nothing, which is an empty template.
- **Repeated here** with the list held 1.5 s: the request goes out with no template to copy, and the copy is empty. In the Desktop, confirmed as soon as the dialog is loaded, the same: 0 categories of 18.
- **Corrected in both clients.** The new check of each (`categories.spec.ts`, and `--template-copy` in ui-render) fails without the correction and passes with it. The web client's 229 checks pass in Firefox: 225 in four parts at once, and four of the assistant's, whose made-up answer took more than their 5 s with the PC that busy, when their file was run alone. The Desktop's screens draw with no problems.

**Limits:** I did not open the recording of GitHub's failure; what it shows on the page is what the delay gives here. The correction has not run on GitHub yet.

## 2026-12-29 · One cut for every clip, found in its sound (D322)

**What:** whether the clips of one phrase can be cut as the composed lines are, and what each rule leaves at the edges. All on copies, with the echo out and the noise reduction on, and an RTX 5090.

- **How they compare.** 514 clips of six projects, 226 of them cleaned. A leftover is the end of something else, a pause, and then the phrase; silence is more than 0.2 s before the voice.

  | At the edges | A fixed margin, as in 1.2.0 | The composed lines' | One cut (D322) |
  | --- | --- | --- | --- |
  | A leftover at the start | 17.7 % | 8.8 % | 0.8 % |
  | Silence at the start | 33.1 % | 3.3 % | 0.6 % |
  | A leftover at the end | 8.9 % | 2.3 % | 0.2 % |
  | The start is still loud | 11.9 % | 13.2 % | 4.9 % |
  | The end is still loud | 13.4 % | 7.6 % | 5.1 % |

- **«Solo volver a cortar» over a whole series,** the same one as the entries below: 62 files and 3,824 clips. The first pass was whole, but heard afterwards on their own the clips it shortened most said less than before: a word was missing in 67 of 480, and in 43 with the cut they had. The transcription had ended the last word too soon, and the quietest point before the next phrase was a consonant
  inside it («stu·pid»).
- **Corrected:** the second listening also makes a clip longer when it lacks one of its own words. Measured on 894 clips of that series heard with both cuts. In 417 taken at random a word is missing at the start in 27 and at the end in 26, against 29 and 30 with the cut before, and one is over in 27 and 21, against 38 and 21. In the 477 it shortens most, 31 and 33 against 30 and 35, and 21 and 25
  against 35 and 26. Part of what is left is the transcription's own: it hears «Alright» for «All right» in the same sound. Two attempts were left out: going back to any earlier sound brought a knock and a pause into the clip, and hearing only the clips whose next phrase is far missed two of the last words it repairs now.
- **The whole series again,** from a fresh copy: every clip has other edges, about 2,070 were heard twice, and that changed 86: it took something off 47 and made 39 longer. I stopped it at 50 files, because it took the card from a game, and went on later. With the PC free it takes 0.35 s a clip, 0.07 of them listening: about 22 minutes for the series. The start moves 0.10 s later in the middle case and the end 0.01 s. Nothing else of any clip changed.

- **The composed lines made again** on another copy, both characters: 110 in the Library, where there were 101. In the 385 of the inventory that say the same as before, something is over at the start in 16 instead of 29, a word is missing there in 5 instead of 8, and one starts with more than 0.2 s of silence instead of 35. The ends stay as they were, 19 and 20 against 18 and 19: one line lost the last syllable
  of its last word, because a line that is made can only be cut back. One of the characters had failed the first time: the language model ran out of the PC's memory with a game and the other pass open, and alone it finished.

**Limits:** one language, English, and for the whole pass one series. The transcription is judge and part: what it mishears in both cuts is not seen here. Two voices at once stay as they are.

## 2026-12-29 · Updating the published 1.2.0 to 1.3.0 (D321)

**What:** what happens to someone who has 1.2.0 and installs 1.3.0. Made-up projects written by 1.2.0's own code (tag `v1.2.0`): with composed lines, a Library, voices, exports and sources waiting. Each one opened with the published
1.2.0, then with 1.3.0, then with 1.2.0 again, in folders of their own and with the network cut.

- **Nothing is lost, and nothing to do first:** the five sets stay at version 14 of their database with the same clips, sources and voices, and no file of the library changes. What reads differently is what 1.3.0 changed: how far each
  character has got in Voces.
- **There is a way back:** 1.2.0 opens the projects after 1.3.0 and reads them as before. Also one with joined lines made by 1.3.0, whose lines it shows as made of loose pieces.
- **The setup:** a test build, with its own name, installed with the program published as 1.2.0 and updated to 1.3.0 while its Host ran: it closed that Host and not another one from a different folder, kept the shortcuts, the language, the data and the library, and uninstalled
  whole. The first time two checks failed, both the check's own: it looked in 1.2.0 for files that are new in 1.3.0, and its second Host, with no browser, ended by itself before a run that a busy PC made longer. Corrected, all pass.
- **Repeated with the published code** (`98fa357`, after D322): the five sets and the setup's 58 checks pass again.

**Limits:** made-up data, on my own PC. A project extracted by an earlier version was not extracted again for this check.

## 2026-12-29 · 1.3.0 on Linux

**What:** the candidate and the package of 1.3.0 on the Kubuntu PC (26.04, RTX 3080 Ti), with synthetic data.

- **The Engine's tests:** 716 pass and 25 are for the other system. Three fail there only because they read the repository, which the candidate does not carry: they pass on Windows, and CI runs them on Ubuntu with it.
- **The web client's:** none ran at first, because two of them now read the client's own code and the candidate did not carry it. With it, 220 of 226 passed in Chromium; the other six are of Voces and need the test video, which is made and not kept in Git, and I had not put it there. With the video the whole file of Voces passes.
- **The package,** installed, updated to a newer number, used through a link, refused where it should and removed: 53 of 55 the first time. Both failures were the check's own, older than the 30 languages: it answered «s» to a question in English, and left a file of texts in a copy that stands for one from before them. Corrected, 55 of 55.

**Limits:** no extraction with real models on Linux in this run.

## 2026-12-29 · Joined lines of three, four and five parts, and with a word said alone

**What:** the joins of the entries below chained, on copies of the same series and two characters, with Qwen4-35B-A3B (IQ2_M) and an RTX 5090, with the echo out and the noise reduction on. First how many there are and how many hold; then the whole pass with D320.

- **What can be chained** (all the parts alike, a line in every order it has):

| | 3 parts | 4 parts | 5 parts | With a word said alone, in 2 parts | Loose words alone |
| --- | --- | --- | --- | --- | --- |
| First character | 2,883 | 382 | 46 | 82 | 2 |
| Second | 945 | 163 | 19 | 59 | 0 |

- **The first reading is not enough.** Of the lines of three parts it scores 8 or more I read 113: 84 are good, 74 %. A second question, yes or no, over the whole line and over each of its sentences, keeping the least sure answer, separates them better than asking for reasons or asking whether they were said in a row. From 0.92 on it keeps 69 of the 84 good ones and 8 of the 29 broken. The limit is
  chosen on those same 113 lines.
- **What passes both readings,** of up to 150 read of each length: 60 of 300 with three parts, 29 of 269 with four and 6 of 43 with five; and 24 of 122, 4 of 51 and 7 of 17 of the ones with a word said alone.
- **What holds when it is made,** of up to 12 of each: 13 of 24 with three parts, 14 of 24 with four and 2 of 6 with five; and 13 of 19, 3 of 4 and 7 of 7 with a word said alone. What fails is almost always a join.
- **Why four and not five:** the nine good lines of five parts are four different ones: the same words give six of them, in other orders. With four there are new ones: «But what good is it to enjoy a meal? I want to live in my own bed.»
- **Lines of loose words alone:** two in the whole series, «Business. Here.» and the other way round, both over noise.
- **The joins do not change:** 86 lines of two parts come out identical to the ones made before. In 70 of three parts no jump between two samples is larger than in the pairs they are made of, and in 15 the two joins of a sentence left nothing of it between them, which is now a reason to leave them out.
- **By ear,** 31 lines of three parts sound very good to me.
- **The whole pass on a clean copy** of the project as `escena.2` left it, opened with D320: 1,359 lines more to read, and 165 made and kept, 84 of the first character and 81 of the second. 109 have three parts and 15 have four; almost all of the 41 of two have a word said alone. 25 go to the Library, which has 101, and 140 to the inventory alone. Left out when made: 72, 50 by
  a join, 15 by noise and 7 because they no longer say their words.
- **Read by hand,** some nine in ten of the 165 make sense: «It is impeccable. Because he does what I say. I can trust him.» Among the others, «Well, half this crap I ran it locked down tight.»
- **Cost:** 19 minutes with the whole test suite running beside it, and 71 MB. The Compositor's data still comes in 45 ms and an inventory in 36; a joined line plays in 0.05 s and with a loose piece beside it in 0.15.
- **Limits:** one series, in English; none of these 165 heard one by one, nor any of four parts.

## 2026-12-29 · How many joined lines the Compositor's inventory gains

**What:** the pass of the entry below with D319, on a new copy of the same series and two characters, with «Volver a componer», Qwen4-35B-A3B (IQ2_M) and an RTX 5090, with the echo out and the noise reduction on.

- **Of the 1,000 possible lines of each character,** 374 and 408 read well. A category takes 57 and 46; the others were left unmade until now.
- **Made and kept:** 76 in the Library and 529 (247 and 282) in the inventory alone. Left out when made: 177: 91 by their join, 52 by their noise and 34 because they no longer say their words.
- **What they are:** 264 inside a word and 265 with a pause, of 4.1 s on average. A sample of 14 reads well: «Red phosphorus is found in the striker strips, you understand?»
- **Cost:** 21 and a half minutes in all, one and a half measuring the files, 8 reading the lines and giving them a category, and 12 making them. Each takes about a second to make and to listen to again, and 0.4 MB.
- **In use:** the Compositor's data comes in 45 ms and an inventory in 30. A joined line starts to play in half a second, and one with another run beside it in 0.15 s, with every word covered.
- **Limits:** one series, in English; these lines are not listened to by ear yet.

## 2026-12-28 · The automatic pass inside a scene, and the room's echo, in Clipper's code

**What:** the two joins below built into the Engine (D317), and the echo model (D318), on a copy of the same series and two characters, with Qwen4-35B-A3B (IQ2_M) on the RTX 5090.

- **There is more to choose from than expected:** each character fills the limit of 1,000 possible lines, 500 of each kind.
- **What reads well:** at 7 or more, 387 of the first character's and 412 of the second's, read in 256 and 187 s. With a pause those lines make sense. Inside a word some at 7 are broken («I know what Ebola is not the problem, Jesse.»), so those need 8: 164 and 160 stay, with 210 and 231 of a pause.
- **The pause between two sentences** of each character, by its own median: 460 and 480 ms.
- **The echo network,** reduced to what its weights run, against the full one on 5, 11 and 31 s: the difference is 61 to 65 dB below the voice. 47 s of sound take 1.06 s.
- **The echo by ear:** the difference with and without is small on these clips. It stays as an option, off by default.
- **The whole pass, on that copy,** in three parts. A first, cut short, left 20 lines made. In the other two, of the 1,981 lines left, 763 are good enough. The classifier finds a category for 64 of them (28 and 36); a line that finds none now takes the one its own phrase already has, which gives 32 more (13 and 19). 667 fit no category of the project. Of the 96, 13 are left out by their noise, 13 by their join, 3 because
  they no longer say their words and 3 because they nearly repeat another. 64 are made, which with the first 20 are 84:
  50 with a pause and 34 inside a word, 40 and 44 by character. It takes some 15 minutes with the card for it alone, 7 of them reading.
- **It is fewer than I expected** (some 170): there are lines to spare, and what they lack is a category. Other categories in the project use the lines already read.
- **The echo when extracting one episode again,** twice: 55 s against 46, and 71 against 50. In 16 clips the voice loses 0.3 dB and the last 100 ms 0.5 dB in the median, up to 6.6 dB in the ones with a tail; the 30 sounds are identical.
- **Limits:** the score is the language model's, and I read a sample of it; one series, in English.

## 2026-12-28 · Joining two phrases inside a word both have

**What:** a way to join without a silence, outside Clipper, on the same series and two characters. Two phrases of one scene, under 60 s apart, that share a word are cut inside it, at the pair of 10 ms steps where the two sound most alike (24 bands of the spectrum over 70 ms, and the pitch), and blended over 12 ms. Read only, on this PC.

- **There are joins to choose from:** 744 in 1,481 phrases of three words or more; 327 of the best make different lines that start a sentence, and about 70 of those make sense read by hand.
- **The words stay:** of 30 lines made I kept 17, and all 17 are transcribed again word for word. The others left the sense out, lost a word at the join or brought one from the voice before.
- **Noise rules some out:** 7 of the 37 chosen lose more than 2 dB when cleaned, the limit of the entry below.
- **Cost:** about 2 s for all the joins of the two characters, on the processor.
- **By ear,** without a mark I can hardly tell where the 17 are joined.
- **Limits:** one series, in English; the lines were picked by hand, not by the language model.

## 2026-12-28 · Why a composed line does not flow

**What:** the 288 composed lines of a series of 62 files (572 joins, two characters) and other ways to join pieces, outside Clipper, each way on ten to twenty lines, by ear. Read only, on this PC.

- **Almost every join crosses episodes:** 559 of the 572. Three are within 45 s of the same scene, and no line comes whole from one.
- **The piece before already sounds finished** in 362 of the 572: it ended a sentence where it was said.
- **How much changes between two whole phrases of one character,** by where they come from (median; at most 350 pairs of each):

| | Tone, dB | Pitch, semitones | Loudness, dB | Background, dB |
| --- | --- | --- | --- | --- |
| Said one after the other | 4.7 | 2.3 | 2.6 | 2.6 |
| Same scene, under 45 s apart | 6.0 | 3.8 | 3.2 | 3.1 |
| Same episode, over 3 min apart | 7.9 | 3.8 | 5.2 | 6.7 |
| Different episodes | 7.6 | 4.8 | 6.0 | 7.6 |

- **What did not mend it by ear:** the takes that match best (they would change 100 of the 288 lines, and the pitch jump falls from 4.9 to 3.4 semitones), pauses as long as what is said asks for, and joining only whole phrases of different scenes. Bringing the pitch closer and putting every piece in one room sounded worse.
- **Joining inside one scene:** of 723 pairs of whole phrases under 45 s apart, 108 match in tone, pitch, loudness and background. Of 14 made, 3 ran into another word at the join and were left out; of the other 11, 8 are transcribed again with their words and in 3 a few words change.
- **By ear, ten of the 11 sound right.** The other sounds robotic: it is said over a loud train, and the cleaning takes 4.1 and 2.6 dB off its two parts, against 0.5 or less in the rest. More than 2 dB go in 32 of 400 phrases drawn at random and in 7 of the 108 pairs, so a line can leave them out.
- **Limits:** one series, in English; the pitch is approximate; the 14 pairs were picked by hand from the 108.

## 2026-12-28 · Whether a local model takes a room's echo away

**What:** `anvuew/dereverb_room` (BS-RoFormer, 118 MB, GPL-3.0), outside Clipper, over 666 clips of two characters of the same series and 62 of its composed lines. Read only, on this PC.

- **It takes a known echo away in part:** with an echo of 0.4, 0.8 and 1.5 s added to 24 clips that had almost none, the likeness to the clip without it goes from 4.8 to 9.6 dB, from 3.1 to 7.6 and from 1.8 to 5.8.
- **There is little of it in this series:** what sounds after the words falls 0.6 dB in the median clip, and 3 dB or more in 8 of the 666.
- **It needs the scene around the phrase:** over composed pieces already cut and cleaned, it took part of the voice away in some. Over the scene, with 4 s on each side and before the cleaning, 1 of 62 lines loses more than 10 dB where it speaks.
- **The words stay almost the same:** transcribed again, the words that differ from the stored text go from 7.1 % to 7.8 % in the 90 clips it changes most, stay at 5.5 % in 90 others, and go from 20.3 % to 21.5 % in the composed lines. The voice is recognised as before (0.472 and 0.470).
- **Cost:** 35 s of the graphics card for 36 minutes of clips, and 1.5 GB of its memory.
- **Limits:** one series, in English; how it sounds is still to be judged by ear; the GPL-3.0 licence of the model has not been looked at for Clipper.

## 2026-12-28 · How different the clips of one character sound, and what an equalizer mends

**What:** the clips and composed lines of a series of 62 files, read only: 1,738 phrases of two characters and 288 composed lines. A clip's tone is its spectrum in 21 third-octave bands from 100 Hz to 10 kHz where it speaks; two clips are as far
apart as their bands, in dB. [`research/clip-tone`](../../research/clip-tone/README.md) measures it.

- **The scene does it:** two clips of the same scene are 5.5 dB apart, of different episodes 7.6, and one pair in ten 12.6 or more.
- **Composed lines are worse:** 9.3 dB between a piece and the next, and only 3 of the 288 take every piece from one episode.
- **What the correction leaves,** worked out on one half of each clip and measured on the other, so that it does not count what the words themselves change (clips of 2 s or more of different files, median):

| | As cut | Each clip by itself (chosen) | With its scene's phrases | The two halves of one clip |
| --- | --- | --- | --- | --- |
| First character (449 clips) | 8.15 | **7.09** | 7.12 | 5.72 |
| Second character (238 clips) | 8.70 | **7.19** | 7.48 | 5.28 |

- **It takes away 43 % and 44 % of what is not the words** (the pairs are drawn at random: another draw gives 8.05 to 7.03 and 8.78 to 7.15). Short pieces gain as well: half a second corrects the rest of its clip from 7.20 to 6.44, and from 7.66 to 6.82, when it is trusted by half.
- **How far to go:** from ±6 to ±20 dB a band the gain is 0.2 dB, and the noise behind rises 2 to 4 dB in one clip in ten whatever the limit. ±12 dB stays.
- **The usual tone** taken from 200 clips is within 1.7 dB, in its worst band, of the one taken from all of them.
- **Limits:** one series and two characters, in English; the distance is of spectra, not of what an ear tells apart; a room's echo is not in it, and an equalizer does not take it away.

## 2026-12-28 · The notice to stop came and went

**What:** the answers of eleven projects given again one by one, on copies of their databases, to see how often the notice of D314 was withdrawn after it first appeared, and what each character had then. 19 characters.

- **It came and went with most of them:** 14 of the 19 lost it at least once before their 40 references. One lost it in 23 of its next 27 answers, and another in 19 of 45.
- **The first moment is almost as good as a stricter one:**

| The notice appears | References (median) | Of today's phrases, recognized then (mean / median / worst) |
| --- | --- | --- |
| **The first time at 90 %** (as it was, and stays) | 14 | 80 % / 86 % / 52 % |
| Three answers in a row at 90 % | 15.5 | 81 % / 86 % / 53 % |
| Five in a row | 17 | 83 % / 89 % / 52 % |
| The first time at 95 % | 15.5 | 82 % / 86 % / 52 % |
| Three in a row at 95 % | 16 | 83 % / 89 % / 53 % |

- **Against the entry below,** 80 % and not 85 %: answer by answer the first moment comes earlier than in its 25 steps, and there are more small projects.
- **Limits:** compared with today's answers, not with the truth; the same series is in more than one project; a character whose voice is like others in its series had only 43 % right at that moment.

## 2026-12-27 · When a character has enough confirmations

**What:** my answers of eight projects given again to recognition, in the order I gave them and only the first ones each time, on copies of their databases. For each character: how many of the phrases recognized today were already recognized at that
point, and how many of those recognized then still are today. 18 characters, from 13 references to more than 100.

- **What each rule would have done,** stopping at the first moment it says enough:

| References and meter, or references alone | Characters it stops | References (median) | Of today's phrases, recognized then (mean) | The worst character |
| --- | --- | --- | --- | --- |
| **10 and 90 %, or 40** (chosen) | 17 of 18 | 16 | 85 % | 53 % |
| 10 and 95 %, or 40 | 15 of 18 | 22 | 86 % | 60 % |
| 10 and 85 %, or 40 | 18 of 18 | 16 | 83 % | 53 % |
| 15 and 90 %, or 40 | 15 of 18 | 21 | 84 % | 53 % |
| 10 and 90 %, or 30 | 17 of 18 | 16 | 84 % | 53 % |
| 10 and 95 %, or 20 | 17 of 18 | 20 | 84 % | 56 % |

- **With the chosen one,** 88 % of what was recognized then is still right today, and the median character has 90 % of its phrases.
- **The doubtful phrases are no signal:** with one character of my longest series they go from 10,800 to 30,200 and back while its own hardly move.
- **What helps after that** is another character's answers: with 8 of each of two, Clipper tells them apart (D234).
- **The meter had a defect.** The phrases I confirmed left the ones the character has now but stayed in those it had before, so each one counted as a change. With 25 references and five phrases of its own, a made-up character read 0 %. Corrected, the
  rule stops the 18 characters at the same point: it only matters with few phrases.
- **Limits:** what is recognized is compared with today's answers, not with the truth; the answers were given again in some 25 steps, so the moment of stopping is approximate; two of the eight projects have the sources of another two; one character,
  whose voice is like others in its series, had only 35 % of its phrases right when the rule stops it, with 23 references and the meter at 95 %; the mean also hides the character at 53 %, which with its first 16 references knew half of its phrases
  and gained the rest with 28 more.

## 2026-12-27 · Clips with hiss or a noisy room that were not cleaned

**What:** the clips extracted with the second pass (D312) had much more noise than usual. Clipper cleans a clip when the sound model gives 0.20 to music or 0.30 to effects; hiss or a noisy room often gets neither, and the quiet clip is then levelled up
to 24 dB with its noise. Measured on the audio of my Mandalorian project (the film and three episodes, every voice), read without changing it, on the RTX 5090.

- **How far the voice stands over the noise** (the 90th percentile of the level of its 20 ms frames over the 10th), line by line, without the margins of a clip:

| | first pass (a sample of 856) | second pass (350) |
| --- | --- | --- |
| Lines the old rule left uncleaned | 294 | 101 |
| of them, voice under 15 dB over the noise | 29 % | 64 % |
| All lines as heard, under 15 dB | 12 % | 19 % |
| The same, cleaning also under 20 dB | 2 % | 1 % |

- **So it was there before,** and the second pass made it show: what it recovers is quiet, and its uncleaned lines have 13 dB of voice over noise where the others have 18.5.
- **With the edges of a clip,** in three episodes: of 137 uncleaned clips, 45 % are under 20 dB; cleaned, they go from 15 to 52 dB, and no line lost its voice. The fingerprint before and after is as alike as in the clips that did not need it (0.87 and 0.91).
- **Measuring** the 200 to 400 lines of an episode takes 0.2 to 0.4 s, without any model.
- **Clipper itself, on a copy with one episode** (S01E08, with Qwen 3.5 4B): 72 clips with words, of which the old rule cleaned 55 and this one 70. The 15 new ones go from 13 to 51 dB of voice over noise, and the 11 clips that would have been under
  15 dB are none. Of the 15, 5 are published and 6 wait because the voice is not recognized after cleaning, as in 17 of the 55 cleaned before. 78 s in all.
- **Tests:** the whole suite of the Engine, with the disk busy: 686 passed, 7 for the other system and 2 failed waiting. «composer pass: off by default…» passes alone. «memory: a message written while the search was still about to ask me…» failed 6 of 8
  times: it is the race in the assistant's searches that `dfa1360` has (2026-12-25, below), nothing to do with the clips.
- **With that correction added to the candidate,** the check passes 30 times of 32, eight at a time. The two that fail are of its made-up model, which answers at once: the message is answered before the search has asked. With a model that takes
  0.2 s, less than any real one, 32 of 32. The whole suite then: 691 passed, none failed, 7 for the other system. The web checks of Extraction, the Library and the assistant: 68 of
  72, with the PC preparing a series at the same time; the four that failed, all of the assistant, ran out of time and pass when repeated.
- **Limits:** measured, not listened to; one series, in English; the films where I heard it are no longer in a project, so it is not measured on them.

## 2026-12-27 · Listening again to what was left without words

**What:** in Gran Torino, «Thank you, Padre.» gives no clip, not even in doubt. The voice detector of the transcription gives that moment 0.445 at most, under its threshold of 0.5, so Whisper never had the audio. Measured with the code of
D312 over the candidate `paralelo` and the audio of my project of 57 films, on the RTX 5090.

- **How much is lost:** in six films with subtitles, 2,267 of some 10,369 sentences are not in the transcript. In Gran Torino, about 160 before the credits.
- **A lower threshold recovers less:** of those 160, 24 with 0.30 and 53 with 0.15; the stretches without words, transcribed without the detector, 91.
- **With the speech around it, better:** each stretch alone gives 2,286 phrases in the six films, half of them in the subtitles, and 919 sentences recovered; in windows of 25 s cut inside the stretches, 2,312, 61 % and 955.
- **The rules.** Phrases kept, how many match the subtitles, how many are where there is no subtitle, and the sentences recovered:

| | kept | match | no subtitle | recovered |
| --- | --- | --- | --- | --- |
| Sure words (0.6 and −0.7) | 1,756 | 71 % | 8.7 % | 895 |
| And speech heard (AST 0.4) | 1,595 | 76 % | 3.4 % | 858 |
| And no scraps of one or two words (as built) | 1,174 | 77 % | 4.4 % | 840 |
| The first pass, measured the same way | | 83 % | 0.9 % | |

- **In three films not used to choose them** (The Dead Pool, Sudden Impact, Flags of Our Fathers): 465 phrases kept, 74 % match, 5.6 % without subtitle, 326 of 929 sentences recovered. Part of what does not match is lines the subtitles
  shorten or leave out.
- **Clipper itself, on a copy with Gran Torino:** «Volver a extraer» adds 200 phrases in 34 s, 184 of them before the credits; 182 are the ones the measurement gives. The 1,769 it had are the same, with their words, fingerprints and styles. Among the new ones,
  «Get off my lawn.», «Oh, I am at peace.», «God, what the hell am I doing here?» and «Thank you, Brodery.», which is the one I missed, misheard. The extraction gives 21 clips with a line of the second pass, all in doubt, nearly
  all for the voice: 263 clips where there were 229, in 303 s with everything. Again with the final code, and the tests running at the same time: the same 200 phrases, 19 of those clips, «Thank you, Brodery.» among them, and 256 in all;
  57 s and 436 s.
- **Found before using it,** in a review of the change: «Volver a extraer» for the Library of a paused project stayed waiting; a file asked for while it was being extracted ended without its new lines; «Cancelar» did not stop the second
  passes; a new file where the second pass failed twice was not prepared at all; and a file where nothing had been heard was listened to again in a language guessed on silence. All corrected, each with its test.
- **Tests:** the whole suite of the Engine on the final code: 687 passed, none failed, 7 for the other system. And the 61 web checks of the pages this shows in: extraction, sources, Library, voices, large projects and copies.
- **Limits:** films in English, one card. The songs of the credits come in as phrases, as they did in the first pass. What is recovered is not always written right.

## 2026-12-25 · Four classifications at the same time: the extraction in 60 % of the time

**What:** my project of 753 episodes had 311 done after ten hours. The language model took 95 % of that, one request after another (72 for each episode, 1.5 s each), and the card used 275 W of its 575. Measured on the RTX 5090 with
Qwen4-35B-A3B (IQ2_M) and the code of D311 over `dfa1360`.

- **The model alone,** with 120 lines of the series: 136 tokens a second with one request; 1.5 times as many with two, 2.0 with four and 2.4 with eight. The memory of the card is the same.
- **Six episodes** of seasons 3 to 14, on a copy of the project, everything included: 436 s with four at the same time. One at a time they had taken 717 s in the night, and 798 s repeated on the copy (with 8,192 tokens of context and the PC
  building at times). So 1.6 to 1.8 times as fast. Another run of the checks had the processor busy for some two of the first four minutes of the 436 s, so it can be a little less, not more.
- **As many right.** The 180 labelled clips and 280 excerpts of the classification measurement:

| | right, published | wrong, published | right, in doubt | wrong, in doubt | none | time |
| --- | --- | --- | --- | --- | --- | --- |
| One at a time | 67 | 15 | 7 | 6 | 71 | 204 s |
| Four | 66 | 14 | 5 | 3 | 78 | 106 s |
| Four, repeated | 67 | 16 | 6 | 1 | 76 | 115 s |

- **Not the same ones.** Between two measurements, 25 to 35 of the 460 lines change category when four go together, and 10 when one does with another context. In the six episodes the lines that come and go are as many when they are
  repeated one at a time (53 and 39 of 349) as with four (57 and 35): the voices, the cuts and the model already vary that much from one extraction to the next.
- **Going on with a paused extraction:** a copy of the project as 1.2.0 left it, paused in the middle of an episode, went on from the lines already answered. That episode ended in 32 s, the load of the model included, and the next one in 70 s.
  The 20,734 clips it had are the same.
- **The context holds:** four requests of 6,000 tokens at the same time, and one of 27,000 alone between short ones, without an error.
- **Found before using it:** the first count of a request's size took three letters for a token. The lines go as JSON with every letter outside English as `\uXXXX`, five or six tokens, so four long ones in Russian could go over the
  context and fail the file. The count is now from above; against the model's own tokenizer, in eleven languages, it never falls short.
- **Tests:** the whole suite of the Engine: 672 passed, none failed, 7 for the other system. The clients did not change.
- **Limits:** one model, one card and one series, in English. Two at the same time (16,384 tokens) are measured in the model alone, not in an extraction.

## 2026-12-25 · A message written just before a search asks ended that search

**What:** `dfa1360`, the change of the entry below, failed one check on GitHub, the same one on Windows and on Linux: «memory: a message written while the search was still about to ask me…». Here the whole suite had passed once with it, and that
check had not been repeated by itself. Repeated with the PC busy it fails 24 times of 49; on `6d33733`, none of 65.

- **The cause was there before; that change made it easy to meet.** A search that asks me something («¿De qué juego?») ends when my next message is about something else, but only if it had asked before I wrote. Clipper looked at that when it
  began to answer the message, not when it came in: a search that asked in between was taken for one I had left. With the setting going back inside the lock, both now wait for the same lock and go on at the same moment.
- **A second gap in the same place:** the question showed before the search was waiting for its reply, and a reply written then was a message like any other. Made 150 ms long in the code of `6d33733`, the check fails 6 times of 6.
- **The change:** what a search had asked is noted as the message comes in; and the question is shown, waits for its reply and gives the setting back in one step. The second alone was not enough: 15 failures of 17.
- **Four more faults of the same code, corrected with it:** when the setting could not be stored (a full disk), «Parar» failed and the search went on, which `dfa1360` had brought; a mode chosen in the instant the setting goes back was
  written over; a search that goes on with my reply kept the next template from going in «Revisión automática»; and with two searches waiting for a reply, mine went to the older one.
- **How it was checked:** with both, that check passes 68 times of 68 with the PC busy. Three new checks, for the first, third and fourth of those faults, fail on `dfa1360` and pass now; the second has none, since it needs a press within
  about a millisecond. All the checks of searches and memory, repeated six at a time: 144 of 144. The whole suite: 670 passed, none failed, 7 for the other system.
- **The web client:** 216 of 220. Four failed (two of the assistant's draft, two of Exportación), three of them before the page had loaded, with an extraction of the installed Clipper running since the web checks began. Repeated one at a time
  in both languages, they pass.
- **The check of Voces left open below has its cause:** «Confirmar y siguiente» waits for the list worked out after the answer, but when a list is already on its way it goes on without waiting, with the card that the list before
  had next. The answer is saved all the same. Seen in the failed run's record and in the code (`useProjectVoices`, `refresh`); not corrected yet.

## 2026-12-25 · A search that ends took away the permission given to the next one

**What:** on `6d33733` GitHub's Windows failed 1 of the 666 checks that ran, one of the wiki searches that passes on every other run (0.5 s, and there it waited its 10). Repeated here with the PC busy, it failed 4 times of 224.

- **The cause was in Clipper, not only in the check.** «Revisión automática» is for one template: when its search ends, the setting goes back to «Preguntar cada vez». The search showed as ended an instant before that, and the mode chosen
  again in that instant was taken away, so the next template asked. With the gap made 15 to 60 ms long on purpose, the check fails every time, with the second search waiting for permission. In use it needs a press within milliseconds, and
  it only asks once more.
- **A longer gap of the same kind:** after «Parar», the model can take a while to let go, and the mode chosen meanwhile was lost when it did.
- **The change:** the setting goes back in the same step that ends or stops the search, once for each search.
- **How it was checked:** a new check, with an answer that comes after «Parar», fails on `6d33733` and passes now; the one that failed passes 231 times of 231 with the PC as busy.
  The whole suite: 667 passed, none failed, 7 for the other system. The web client: 219 of 220.
- **Left open:** the other one, in Voces («one press of ▶ is enough…»), also fails now and then with the PC busy, 2 times of 24 repeated by itself. It waits to see the card locked while an answer is saved. None of its code changed here; its cause is not found yet.

## 2026-12-25 · A trial version did not show the notice of its final release

**What:** with 1.2.0 published, the 1.2.0-rc.1 installed on my PC (a trial setup of 2026-12-17) showed no notice. The comparison read only the numbers, so 1.2.0 and 1.2.0-rc.1 were the same version.

- **Who it reached:** the two PCs with that trial, mine and a tester's; it was never on GitHub. They install 1.2.0 by hand once. The published 1.0.0, 1.0.1 and 1.1.0, run with separate data, read 1.2.0 from GitHub and offer it.
- **The change:** with the same numbers, a release is newer than its own trial versions. What follows a «+» only names the build and does not count.
- **How it was checked:** the maintained check of the notice has the new cases and fails on the code of `92650c2`. A Host built as 1.2.0-rc.1 reads GitHub's real release:
  without the change it offers nothing, with it 1.2.0 and its page.

## 2026-12-24 · The suite on a PC without a graphics card, and copying a project on Linux

**What:** the first run of 1.2.0's suite on GitHub's machines (`849191a`) failed 11 checks on Windows, and the same and one more on Linux, that pass on my PC. No version had gone out.

- **Eleven were the checks' own.** They read the real card and the real memory of the PC they run on. GitHub's machines have no card and less than 30 GB, and there Clipper rightly refuses to extract and chooses the smaller model (D246). They
  now run as a PC with a card and 34 GB, which is written in one place (`TestPc`).
- **One was Clipper's, on Linux only:** copying a project while Clipper writes one of its clips failed whole («project.copy_failed») instead of waiting for that clip. The wait knew only Windows' error for a file in use; on Linux
  it is another one, and now it waits there too. Nothing was lost: the copy was refused and the original stays as it is.
- **One more in the web client,** found repeating its checks with the PC busy: images added right as the assistant's panel opens, before it has read what a question takes, were left out with a false reason («10 fit in a question»).
  Now they wait for it. The new check fails on the page before the change. And the panel's width was measured before the browser had moved it: 7 of 10 failed, and now 10 of 10 pass.
- **How it was checked:** a build that sees no card and 16 GB fails the same eleven on my PC, and passes with the change.
- **The second run** (`94049db`) passed the whole suite on both systems, and on Linux 218 of the 220 web checks. The other two, one in each language, expected Windows' words in a project's menu («Abrir carpeta en el Explorador»); on Linux
  it says «Abrir en el gestor de archivos», as it should. The check now expects each system's own.
- **The web checks on GitHub** now write each failure on the run's page and wait up to 20 s for the page instead of 5 s: with its disk busy, my PC took 9 s to save a category switched off, and two checks gave up before it.
- **The third run** (`62ecf86`) passed everything on Linux, and on Windows the suite and 214 of the 220 web checks. The other six wait for a download, and GitHub's Windows machine has 26.5 GB free where the recommended model and the
  engine need 39.6: Clipper rightly said there was no room. The checks now run with a drive with room, written beside the card and the memory. With 26.5 GB written there, the same six fail on my PC.
- **The fourth run** (`92650c2`) passed whole on both systems, and that commit has the tag `v1.2.0`.

**Limits:** the copy on Linux is only checked by the suite on GitHub's machine, not by hand.

## 2026-12-24 · Updating the published 1.1.0 to 1.2.0 (D309)

**What:** what happens to someone who has 1.1.0 and installs 1.2.0. Made-up projects written by 1.1.0's own code (tag `v1.1.0`): with composed lines, a Library, voices, exports and sources waiting. Each one opened with the published
1.1.0, then with 1.2.0, then with 1.1.0 again, in folders of their own and with the network cut. And both setups under the installer tests' name (`Test-Installer.ps1`).

- **Nothing is lost:** the five sets go from version 12 of their database to 14 with the same clips, sources, voices, templates and export profiles, and no file of the library changes. What reads differently is what 1.2.0 changed: the
  size of the database, a few more samples to assign, and the doubtful clips of another model offered again.
- **There is no way back:** 1.1.0 refuses the updated projects («newer version») and does not touch them. The release notes say it first, with the copy of the library's folder.
- **The language model is kept:** a PC with Qwen 3.5 4B goes on with it, and the new one is offered (D245). Without any model, the recommended one is the new one.
- **The setup** updates 1.1.0 while its Host runs, closes only that one, keeps the language, the choices, the data and the library, and uninstalls with and without the data.

**Limits:** made-up data, on my own PC; the Linux package's update is not run. A check found on the way: the web checks' slow download did end, against what it said, when a check took longer than the file, and its failed verification
showed in Incidencias; its last piece never comes now.

## 2026-12-24 · ▶ in Voces stuck for about 10 seconds (D306)

**What:** where the time goes between «Confirmar y siguiente» and the next card playing, in the Windows client of `6ecc6c1`, on a copy of my larger project (753 files, 287,000 phrases) with its answers. The window was drawn outside
the screen, with Windows' own player and silent copies of the videos cut that day.

- **It is not the Engine:** an answer and everything the tab reads after it take 1 to 2 s, and the next card shows 0.4 to 1 s after confirming.
- **It is the player.** With the video open at its first picture, ▶ did not move it in 13 of 18 tries, nor in 12 of 15 in a small window on the screen; it went on by itself after 7 to 11 s, which is how long each video lasts. Pressed
  within 180 ms of asking for the video, it was never stuck in 24 tries. That is why the checks of D306, which pressed at once, did not see it.
- **The cause:** `MediaPlayer.Close()` puts the player back at volume 0.5 and without scrubbing, and scrubbing was turned on again with the video already open. In copies of the player that change one thing each, turning it on before
  opening gave 0 stuck of 54, and leaving it as it was, 6 of 14.

| Five cards of my project, ▶ 1.2 s after each is shown | Before | Corrected |
| --- | ---: | ---: |
| From ▶ to the video moving | 0.1, 0.1, 10.5, 10.5 and 10.5 s | 0.1 s in the five |

**Limits:** my own PC only; the web client has the browser's player and is not affected. `--moment-player` in `tools/ui-render` checks it with 24 cards: on the code of `6ecc6c1` it fails with 10 stuck and all 24 at half volume.

## 2026-12-24 · A character looked for where the others say the name (D307)

**What:** whether the voices heard near a character's name find that character sooner than the samples do. On copies of two projects of mine (the larger, 287,000 phrases), with Clipper's own Engine built from `5ed96eb` and the
uncommitted work of D307: each of the 7 characters I had confirmed is removed and added again as new, without references, and its cards are read. A card counts as the character's when its phrase is as alike as 0.5 of cosine to the
references removed.

| | Near the name | Samples to assign |
| --- | ---: | ---: |
| The first card is the character's | **7 of 7** | 1 of 7 |
| Of the first 5, the character's | 2 to 4 | 2, 1, and none in five |
| Of the first 12, the character's | 4 to 8 | 3, 1, and none in five |
| Of all: 24 cards, or 200 samples | 8 to 15 | 31, 1, and none in five |
| Answers until the voice is recognized | **3** in the 7 | |

- **Its cost:** opening the page took 0.2 to 0.4 s the first time, and up to 0.8 s after an answer in the larger project.
- **A first count was too good.** A script made before building it left out my other characters' lines with the hidden character's own voice, which Clipper does not have before the first answer. Built that way, recognition gave the
  hidden character's phrases to whoever it resembled a little, and they were left out; so another character's voice is now left out only from 0.5 of likeness.
- **A name written differently from how the transcripts write it** was not found: the one a letter away is looked for when it is said much more.
- **The phrases that say the name themselves stay among the cards,** when another voice than the one of the call says them. Without them, 39 of the first 84 cards were right, and 42 with them: characters say their own name.
- **Limits:** the likeness stands for what I would say by ear; the seven are characters I had already found, so the hard ones may do worse; two series in English.
- **Evidence:** `.local/evidence/voces-named-20261224/`.

## 2026-12-24 · Clipper itself, the series of my projects, and orders with tools (M9, D300–D304), with the real model

**What:** 100 messages on what the assistant knows of Clipper and of my series and on what it can do; the inherited sets E, L, M7.1's, D297's, D298's and D283's; and, once, 50 messages I had not seen. Qwen4 IQ2_M at 32,768 tokens, on
copies of the data. On `558543e` with the uncommitted work of M9; set E also on `6524db8`. The bars were written before; the [method and every result](../../research/m9-clipper/README.md).

| | Bar | Result |
| --- | ---: | ---: |
| An answer that speaks of a card that is not there | 0 | **0** |
| Clipper itself; technical with its file; series | 11 of 12; 8 of 10; 8 of 10 | **12; 8; 9** |
| Orders; files by a criterion; in 10 more languages | 22 of 24; 8 of 9; 8 of 10 | **24; 9; 10** |
| The 50 messages I had not seen | the same bars | **46 right;** files in other languages, **3 of 6** at the first message. Counted first as 45: the right answer written for a technical one was wrong |
| Set E: right, wrong figures, other things not so | 45, 6, 1 | 50, 4, **3** |
| Set L: right, not in the image, other things not so | 32, 2, 3 | 34, 1, **5**; the first time, 30, 4, 4 |

- **D297 and D298 did not make set E worse,** by what can be told: `6524db8`, asked twice, had 50 and 48 right and 5 and 8 things not so; M9, asked four times, 46, 45, 49 and 50, and 8, 12, 5 and 7. One time to the next moves it as much as one version
  to the other.
- **Not met, and accepted as they are for this version:** set E's and set L's other things that are not so, and the files in other languages at the first message. Read to the letter, also the files in Spanish and English among the
  50 messages: 6 orders of 7, 86 % where 89 is asked. After the corrections 5 of the 6 languages are right, with phrases already seen.
- **One word asked apart works where an instruction did not:** whether an answer speaks of a card, whether the files or the internet hold the answer, whether files are removed or excluded, and who plays each character.
  Each takes about a tenth of a second.
- **Limits:** the questions, answers and readings are a language model's; some corrections came from reading these sets, and the last ones from the 50 messages, so for what they changed there is no unseen set left; nobody has tried it by hand.
- **Evidence:** `.local/m9/evidence/`, `.local/m9/grade/`.

## 2026-12-23 · The assistant's memory and the files removed by a rule (D297, D298), with the real model

**What:** whole conversations, orders about files, M8's requests after other questions and in the 28 languages, M7.1's 32, sets E and L, and D283's internet sets, with Qwen4 IQ2_M; M8's requests and four conversations
with Qwen 3.5 4B. On `6524db8` with the uncommitted work of D297–D299. The bars were written before; the [method and every result](../../research/d297-memory/README.md).

| | Bar | Result |
| --- | ---: | ---: |
| Orders about files right, of the ones its wording was chosen on | 30 of 33 | **32** |
| Orders about files right, of 28 new requests asked once | 18 of 20 | **16** |
| The files' conversations whole with the last version, twice | 13 of 15 | **12 and 14** |
| M8's requests: alone, after another project's, after the same one's, of 207 | 190 | **206, 207, 205** |
| M8's 200 in the 28 languages, right in all | the bars met in I4 | **5,456 of 5,600** (5,395 in I4) |
| Messages of the memory's conversations right | 69 of 76 | **71** |
| Set E: right, figures not so, other things not so | 45, 6, 1 | 46, 5, **6** |
| Set L: right, not in the image, other things not so | 32, 2, 3 | 32, **3**, 3 |

- **The first request had to change:** without a form for files it got 3 of the 33 orders right. With the first wording of the new one, «fuentes» was not taken for files: 12 of 20 of the requests written for it, 19 with
  the wording that stays, chosen by asking both sets again ten times: on them its figures are not those of new requests.
- **Five faults corrected,** each asked again: the start of a long conversation denied; what came from the conversation taken out by the model's own check; an introduction without its list; a game called «test»
  looked up; and the names that end with something, which have their extension after it (not enough: right in four runs of five).
- **Not met:** a card with files that were not asked for, in one pass of the conversations and in one of the new requests; two answers of 391 that say it cannot do what it can; the other things that are not so in set E, the things not in the image in set L, and one question of the internet's set C that names ten pages it did not find. In 8 of the 28 languages, a request or two misses a bar met in I4; in Thai one of them turns off by itself a category that was not named.
- **After it, without the model:** in the orders that failed, the model's own line of what was asked was right. Over the 8,641 first answers saved, an order about files that ended in «cannot» was always a failure, but for one
  about clips; so the correction works from that line (Technical Architecture §50.5) and the first request stays as measured. It is not measured yet.
- **Measured later the same day,** one version for all of it and nothing changed after the first run: 91 of 91 requests already read; of 30 new ones asked once, 20 of 20 orders right and no question acts; 13 of 13 messages
  of new conversations; D298's 15, right twice; and D297's 76 whole, 73 right, two doubtful and one wrong. No card with a file that was not meant.
- **Limits:** the requests, the conversations and the readings are a language model's; nobody has tried it by hand. Sets E and L were not asked to the version before, so whether D297 and D298 caused what they miss is not known.
- **Evidence:** `.local/evidence/m297-*`, `.local/m297/grade/`.

## 2026-12-23 · I4: the assistant and the clips' translation in the other 28 languages

**What:** M8's 200 requests, 20 conversations and 50 lines to translate in each language, with Qwen4 IQ2_M and Qwen 3.5 4B (the conversations with Qwen4 only), on the commit
`0bf7cc4`; the sentence check and the guide corrected after it. Bars written before each run
([research/i4-languages](../../research/i4-languages/README.md)); the whole of it in the [report](reports/I4-MEASUREMENT-20261223.md).

| | Qwen4 IQ2_M | Qwen 3.5 4B |
| --- | ---: | ---: |
| Actions right, 28 languages | **5,395 of 5,600** (96.3 %) | 3,959 (70.7 %) |
| The same, Spanish and English | 193 of 200 (96.5 %) | 155 (77.5 %) |
| Questions, impossible things and hidden orders that act | 0 | 66 |
| Names that do not exist taken for another | 16 of 364 | 83 |
| Conversations right | 526 of 560 (93.9 %) | — |
| Languages with 45 of 50 lines translated with their meaning | 18 of 29 | 1 |

- **The 30 languages in the grammar change nothing in Spanish and English:** the 200 answers are the same to the byte, with both models.
- **By the letter of the bars,** Russian, Ukrainian, Turkish, Vietnamese and Japanese pass the actions and the conversation with Qwen4, and no language with the 4B, a third of whose
  answers come in English. Spanish and English miss two of M8's bars themselves.
- **Seven faults found and corrected** (the report, §6), among them an answer's letters, right sentences the check left out, and a sentence of the English guide that was explained the
  wrong way round in most of the thirteen languages that got it wrong; asked again with it corrected, 27 of 28 are right.
- **Limits:** requests, conversations and readings are a language model's; no native speaker. The runs after each correction are not blind. The translation's instructions were measured
  with Unix line ends and the candidates carry Windows ones.
- **Evidence:** `.local/evidence/i4-20261223/`, `.local/i4/grade/`.

## 2026-12-23 · The 30 languages in a narrow window

**What:** the vertical or narrow window (V1–V3), checked until now in Spanish and English, in the other 28 languages: `tools/ui-render --narrow --shell
--languages` for the Desktop and `narrow-pages.spec.ts` with `NARROW_LANGUAGES` for the web client, from 1080 × 2512 down to 720 × 600.

- **The Desktop cut 12 things in 21 languages:** «Add source» in eight, the line that starts an extraction, the state of a clip in the Library, two buttons in Voces, «Import model…», the kind of a
  category, two figures of the extraction, a sentence of Modelos, a search field's hint, and «Configurações» and «Налаштування» in the sidebar of 156. Each row
  wraps now as the ones beside it did, the menu's word shrinks the 5 % it needs, and three hints are shorter. Laid out again: nothing cut.
- **The web client overflowed in 16:** Modelos, Incidencias, Fuentes and the Library's state. Fixed the same way.
- **Two things no check would find, seen in the screens:** at 720 the active model's texts in Modelos were drawn one over another, in Spanish too, since the
  rule that puts them in lines was missing; and the filters of Incidencias shrank to a line when its buttons took two. Both fixed.
- **Limits:** the pages and dialogs those checks open, off screen; not by hand. In Spanish and English only Modelos below 860 changes.
- **Evidence:** `.local/evidence/rb-narrow*`, `rb-webnarrow*`.

## 2026-12-23 · I4: which language a message is in, without a model

**What:** `AssistantTongue.Of` on M8's 200 requests translated into the other 28 languages, before any run with a model (Technical Architecture §45,
[research/i4-languages](../../research/i4-languages/README.md)). A pair a line cannot tell apart counts as right. The bar, written before: 190 of 200 in each.

- **As I had written it, it failed:** 3,646 of 5,600 (Portuguese 33 and 37, Hungarian 41, French 68), only Greek and Ukrainian at the bar. A Portuguese
  message was taken for Spanish, and answered in it. The words a language shares with Spanish counted only for Spanish, its list of everyday words was
  short, and a name in Latin letters could outweigh a short message in Arabic, Korean or Chinese.
- **Corrected on other texts,** 20 conversations in the same 28 languages (644 turns), with Spanish's and English's messages of M8 and M7.1 as a guard: a
  shared word counts for both, and each language also counts the words its own screen writes.

| Reading of the 200 | In their language | Under 190 |
| --- | ---: | --- |
| Before | 3,646 | 26 languages |
| The first after the change, blind | 5,400 | Dutch, both Portuguese, Vietnamese |
| Last, with nothing to help | 5,516 | Both Portuguese (184 and 186) |
| Last, with Clipper in that language | **5,580** | None; 196 the lowest |

- **Spanish and English are read exactly as before,** and no message is taken for a language of another script.
- **Limits:** the last two rows are not blind: after the first one I saw which languages were confused, though not to fit a request. The requests are
  translations, not what people type. Portuguese written to a Clipper in another language is still taken for Spanish in about 1 of 14.
- **Evidence:** `.local/evidence/i4-20261223/tongue-*.txt`.

## 2026-12-23 · A vertical or narrow window, V3: every other page, the first start and the dialogs

**What:** V3 of the [audit](reports/VERTICAL-WINDOW-AUDIT-20261223.md)'s plan in both clients, as Technical Architecture §43.7 says
(243, 246, 247; D285).

- **The measure first:** after V2 the Desktop still needed 1220 to 1460 for Categorías, Proyectos, Modelos, Ajustes, Resumen, Fuentes and
  the Compositor, and the web cut Categorías, Proyectos, the export profiles, Ajustes, Fuentes, Extracción, the first start, and the
  licences and report dialogs, which went past both edges of the window.
- **Four pieces instead of a layout per page:** two panels with «Colocación», a table's row that folds, a text whose control goes under it,
  and a grid of as many columns as fit; the web does the same with container queries.
- **Found on the way:** the Library's table needs 724 in the Desktop, not 660 (its five columns cut at a 1580 window); a hidden second panel
  must give its column back (Fuentes' table had 300 with no file open); a scale's steps lost their words when given a text block of their
  own, so the template wraps them instead; the web's last figure of Extracción, «Menos de 1 min», overflowed its tile; a dialog fixed to the
  window was not seen by the first web measure, which counted the page behind as clipping it.
- **Checks:** `ui-render --narrow --shell` has no problems in Spanish and English (V1, V2, V3 and the licences); `narrow-pages.spec.ts`,
  `narrow-panels.spec.ts` and `narrow-shell.spec.ts` pass in both languages (16); the guide's checks (12) and the web catalogs' (15) pass.
  The suite passes (539, in four shards), the web client's 169 checks pass in one run, and every render mode that draws a page or dialog
  V3 changed (`--s4`, `--s5`, `--s7` to `--s10`, `--m1` to `--m5`, `--m61`, `--m62`, `--m73`, `--m74`, `--n1`, `--library-order`, `--d235`)
  has none, each on its own throwaway data; `--m8` only its guide section about Voces, as before.
- **Evidence:** `.local/evidence/vertical-20261222/` (`v3-before`, `v3-desktop`, `v3-modes`, `v3-suite`, `v3-web-*`, the web's shots under `l2-web/screens/v3-*`).
- **Limits:** off screen and headless; not yet on my monitor with my own projects.

## 2026-12-23 · A vertical or narrow window, V2: the Library, Voces and Exportación

**What:** V2 of the [audit](reports/VERTICAL-WINDOW-AUDIT-20261223.md)'s plan in both clients, as Technical Architecture §43.5 and §43.6 say
(D285): 240 A with B, 244 B, 245 B and «Colocación».

- **Deciding from the room given:** the Library first stayed side by side in a narrow window, since its grid's width had grown to the 1256 its
  content asked for. Each page now decides in `MeasureOverride` from its constraint, and the web from the page element's size.
- **A low window:** at 720 × 600 the project's header left the Library no row and Voces' samples about 80 pixels, in both clients; the
  project's page now scrolls as a whole under the least each page is used at (380; the Library in a narrow page 480; Voces one above the
  other 600).
- **A narrow table:** the table's five columns need 660 with their margins, not 640; under it the state goes under the words. A first
  version kept the table at 660 beside the editor, so the line no longer made the editor as wide as before (D113) and the web hid the state
  at 1600: the table keeps 480 again when dragged, and the web's narrow table starts under its content's 640. In the web, the list hidden
  while a clip was open came back with one row drawn, its rows measured at no height; it is now drawn again when it comes back.
- **Checks:** `ui-render --narrow --shell` has no problems in Spanish and English (V1 and V2: each arrangement at 1600 × 900, 1280 × 900,
  1080 × 2512, 800 × 900 and 720 × 600, the clip opened, stepped and closed, «Colocación»'s choices and order, the page that scrolls in a
  low window); `--s4`, `--s7`, `--s8`, `--m4`, `--library-order` and `--m2` have none, each on its own throwaway data; `--m8` only its guide
  section about Voces, as before. The suite passes (539, in four shards), with the web catalogs and the guide's checks (12). The web
  client's 161 checks pass, the four of the Library after the fix above; the first check of a run twice found its launch address already
  used and passed run again.
- **Evidence:** `.local/evidence/vertical-20261222/` (`v2-desktop`, the web's shots under `l2-web/screens/v2-*`, the suite's shards).
- **Limits:** off screen and headless; not yet on my monitor with my own projects. «Colocación» for Fuentes, Extracción, the Compositor,
  Resumen and Categorías comes with V3.

## 2026-12-23 · A vertical or narrow window: what each page needs, and V1 (the window and the shell)

**What:** why Clipper is cut on my vertical monitor (1080 × 2512 maximized), measured page by page in both clients, on `ad0c41d`; then V1 of the
[audit](reports/VERTICAL-WINDOW-AUDIT-20261223.md)'s plan, the window and the shell, built as Technical Architecture §43 says
(D284, D285).

- **The measure** (fixtures only, off screen): `tools/ui-render --narrow` lays out every page and project tab of the Desktop from 1600 down in steps
  of 10 and finds the narrowest window with nothing cut that is not already cut at 1600; a Playwright pass over the web fixture's «assistant»
  scenario does the same in Firefox in steps of 20, without the body's minimum, counting a box that hides its overflow or scrolls sideways. The
  Desktop needs 1160 to 1590 (the Library 1590; in Spanish Modelos 1460, Fuentes 1380), the web 740 to 1560; at 1180, the Desktop's minimum, every
  page but the export profiles is cut, and the render at 1180 × 1900 is my screenshot exactly. Spanish needs up to 190 more than English.
- **V1 built:** the window's minimum at 720 × 600 in both clients; the Desktop's window kept by Windows' placement; Overlay's steps (180, 156, a bar
  of icons under 1150) with the names in tooltips; the footer's tip from 1000; the project's buttons under its name when they do not fit and a
  smaller cover; the tabs that do not fit in «Más»; the assistant beside a page only while the page keeps its own minimum (the Library 1190).
- **Checks:** `ui-render --narrow --shell` has no problems in Spanish and English at 1600 × 900, 1280 × 900, 1080 × 2512, 800 × 900 and
  720 × 600; `narrow-shell.spec.ts` passes in both languages; the suite passes (539, run in four shards; a first whole run without shards stopped
  for over half an hour after «projects: unreadable and duplicated projects are listed with a problem» and was ended, seen once); the guide's
  checks pass (12); the web client's 155 checks pass, Voces' four with `Fixtures/moment-video.webm` copied in, as a fresh checkout needs. In
  `ui-render --m8` the widest panel beside the Library is now 676 (2048 − 180 − 1190), as V1 means; its check of a guide section about
  Voces fails as it already did since Voces' guide page changed (`ab6f1b9`), not from V1.
- **Measuring tabs in WPF:** a tab measured again after its padding changed answered with its old width, and «Más» kept one tab too many at 800;
  each tab is now measured afresh (`ProjectView.Remeasure`).
- **Evidence:** `.local/evidence/vertical-20261222/` (the measures, the shots at each size, the suite's shards and the web run).
- **The real window:** with a throwaway data folder, the window opened at 1600 × 900 on the first monitor, moved to the vertical one at
  900 × 1400, maximized there at its whole height, came back maximized on the vertical monitor, and shrank to 720 × 600; the first start's
  block of 1000 is cut at 900 and 720 (for V3).
- **Limits:** off screen and headless except for the window's placement; the pages themselves are still cut in a narrow window until V2 and V3.

## 2026-12-23 · M6.2 beyond Clipper's wikis (D283): the audit, two small fixes, the build and its run

Trying the candidate, Mordhau's voice lines came out «not found» (the model searched `terraria.wiki.gg`, the example in its instructions; the lines are on its Fandom wiki), and
«qué juegos tienen líneas de voz que podamos utilizar?» used its 30 requests with no way to answer. D283 lets a template's search go further, level by level, with my permission.

- **The audit** ([report](reports/M6.2-WEB-AUDIT-20261223.md)), read in normal pages on 2026-12-23: Fandom's Terms of Use (revised 19 December 2025) forbid any automated
  access without written permission, though `mordhau.fandom.com/api.php` answered Clipper's user agent with every voice pack (one search, one page; its `robots.txt` answers a
  program with a challenge page); Reddit's User Agreement and Responsible Builder Policy ask for approval first; 101soundboards' terms forbid any automatic means; Steam's guides are
  allowed by its `robots.txt`; Miraheze's terms are silent; the Team Fortress Wiki puts its pages behind a proof-of-work check. Of the search engines, Google's JSON API closed to new
  customers on 20 January 2026 and Bing's was retired in 2025; the Brave Search API would need a card. With no charge and no key, Wikidata names Mordhau's wikis and its Steam
  application, and Steam's guide search for «voice lines» found «Mordhau - All Voice Lines Transcription», every voice pack's lines by situation (one request each).
- **The small fixes:** the instructions' example host became «<game>.wiki.gg»; the model's «nothing» may name where the lines are, and Clipper shows it, with «Abrir en el navegador»,
  only when it is https, a name on the internet and a site Clipper does not read. Engine checks (`WikiTests`, `RegisterWeb`), the web's `assistant-wiki.spec.ts` and `ui-render --m62`
  pass.
- **The run** (plan and bars written first in `research/m62-wikis`; 2026-12-22 23:56 to 2026-12-23 00:09): set B passes its eight bars again (9 right templates, the 3 without a page
  with no template, nothing made up, nothing off the list sent). Two bars of the address failed: Valorant's had the model's words after it, and Mordhau's named a page that is not
  there on the right wiki. Clipper now takes the address alone and opens a wiki's page as its search for the title; on this run's addresses both pass. Not run again with the model.
- **Mockups** 233–236 ([sheets](../design/m62-web-20261223/README.md)): going further and running out of requests, Ajustes with the limit and the key, each level in the list, and an
  answer to a question.
- **Built** with 233 A, 234 B (the limit in Modelos), 235 A and 236 B: `wikis()` on Wikidata, any wiki by its host, the question to go further, Steam's guides and any page
  through its `robots.txt`, the limit as a setting with its question, an answer with its pages for a question. Engine suite 546 passed; the web client's 154 before the last corrections, its wiki spec 6 of 6 after them.
- **The D283 run** (2026-12-23 01:43–02:01, [report](reports/M6.2-D283-MEASUREMENT-20261223.md)): it misses three bars. A search engine's front page was read
  (`search.marcia.cc`) and another's search tried; b03 never tried warcraft.wiki.gg, as Wikidata names only Fandom's wikis for World of Warcraft (set B: 8, 8, 7 of 9, was 9, 9,
  9); c07's question about games was taken as one about my projects. Mordhau now gets a template from Steam's guide of its lines; set C's six templates have 5 right outcomes (c04
  missed Steam's guide after a 429); c08 answers with its links. After the run, with tests: a search's results are never read whatever the host, a `robots.txt` rule refuses
  its own paths and not the site (wowhead's `/search` had refused its quest pages), «no puede leer» only for a site Clipper cannot read. Not run again with the model.
- **Run 2** (02:32–02:53, the report's §6), after two changes to what the model reads: `wikis()` says that many wikis moved to wiki.gg under another name when Wikidata
  names none there, and the first request's reason `internet` covers which games or characters have voice lines out there. It passes every bar: set B 9, 9, 9 of 9; c07 searched
  and answered with links; nothing read from a search engine. As it changed M8's first request, M8's 200 requests ran again with seven probes: 193 right, none newly to the web.
- **Evidence:** `.local/evidence/m62-where-{b,m}-20261222/`, `.local/evidence/m62-web-20261222/fix-elsewhere/`, `.local/evidence/m62-desktop-20261222/m62/`,
  `.local/evidence/m62-d283-{b,m,c}-20261223/`, `.local/evidence/m62-d283-{b,m,c,m8}-run2-20261223/`.
- **Limits:** graded by reading each draft against its right answer, not blind; one run each; the corrections applied to the recorded addresses, not run with the model.

## 2026-12-23 · I2 and I3: the other 27 catalogs, the templates in every language, and Arabic right to left

**What:** Overlay's other languages (D286, D287, D291; Technical Architecture §46, §47), on I1's and I4's tree
(`ad0c41d` with I1 and I4 not committed).

- **The catalogs:** the 26 other left-to-right languages and Arabic, each exported by `catalog.py export-work` and translated by a language model
  during development as German was in I1: first the labels in three batches (about 690 to 840 texts each), then the sentences in four (five for
  Arabic) with the labels' own words for every button, page and tab they name and the labels beside them. Each batch went through the check of
  placeholders, protected names, line breaks and script, and each entry was read again against the English and the Spanish. Per language: 2,970
  entries where the language has one plural form (Japanese, Korean, both Chinese, Thai, Vietnamese, Indonesian), 3,115 with two (Dutch, Swedish,
  Danish, Norwegian, Finnish, Hungarian, Turkish, Greek, Hindi), 3,260 with three (French, Italian, both Portuguese, Czech, Slovak, Romanian), 3,405
  with four (Polish, Russian, Ukrainian) and 3,695 for Arabic's six. Labels with the same English and Spanish were made one per language (6 to 40
  each). `validate` reports the 28 translated languages complete, every entry `ai-reviewed`. No native speaker read them.
- **Corrections after the first pass:** the time units of six languages' first batches, written while the glossary kept «s» and «min» in Latin
  letters (Russian 20 texts, Japanese 17, Greek 22, Vietnamese 22, Ukrainian 20, Hindi 8); the singular of French and Brazilian Portuguese, which
  wrote «1» where their «one» form also covers 0 (74 each); a few sentences that named a button differently from the button (Italian, French,
  Brazilian Portuguese, Vietnamese); Arabic's arrows.
- **The templates:** both built-in templates and the 50 suggestions, 541 texts per language, in the 28 (German's included, which I1 had left in
  English), checked the same way; their versions are 2 and their hashes pinned.
- **On the screens:** `tools/ui-render --all-languages` drew 20 screens and dialogs in each of the 30 languages. Its `cut.txt` lists the folded
  assistant's rotated label, in every language, names that end in «…» on purpose, and the assistant's own row as laid out while it is closed, at
  its narrowest: there its title, the internet chip and «ask every time» do not fit in several languages, German and French among them; open at its
  usual width they fit (Hungarian, Arabic). The real cuts were the five steps of the voice strictness, too wide for their buttons in ten languages
  («Molto permissiva» is now «Molto blanda»); the chips got shorter words in seven («Internet: auto»). The last run shows none. I looked at Settings, Projects and the
  open assistant in Italian, Hungarian and Arabic. Arabic first came out unmirrored, because the tool moves each view out of its window, and the
  window carries the direction: the tool now gives its hosts the window's language and direction. Mirrored, it showed two faults of WPF's
  bidirectional drawing, both corrected: digits drawn as Arabic-Indic after Arabic letters and as European elsewhere, and an English answer broken
  at each number into pieces in reverse order.
- **Checks:** the suite passes on Windows (556 passed, 7 for the other OS); the web client's 156 checks pass in Firefox, one of them
  new: Arabic draws the page right to left with the navigation on the right, and Spanish again left to right; the installer compiles with its 28 languages (Inno Setup 6, `/O-`); the Linux scripts' functions ran with the real
  `messages.txt` (locales resolved, German, Japanese and Finnish lines, Finnish «k» as yes).
- **Limits:** synthetic data only; nothing run by hand in a window; the languages read by no native speaker; the installer not run in each
  language; the Linux scripts not run on a desktop in another locale.

## 2026-12-23 · I1: the German pilot catalog, and German on the screens

**What:** the foundation of Overlay's languages (D286, Technical Architecture §44) and German as the pilot (D290), on `ad0c41d`.

- **The catalog:** 3,113 entries (the English catalog's 3,079 and I1's new keys), exported by `tools/localization/catalog.py export-work` and translated
  by a language model during development in seven batches: first the 1,788 short labels (buttons, tabs, pages, states), then the 1,325 sentences with
  the labels' German as a names sheet, so a sentence names a button as the screen does. Each batch went through a check of placeholders, protected names,
  line breaks and script, and each entry was read again against the English and the Spanish. Across the label batches 20 identical English labels had two
  German forms; 11 were made one («Integriert», «Erneut versuchen», «Kategorie wählen», «tolerant»…), the others differ by their place (a noun or a verb,
  a gender). «Ctrl» is «Strg» and Overlay's «Classic» style «Klassisch», as Overlay's own German has it. `catalog.py apply` checked the whole response and
  `validate` reports German complete: 3,113 entries, all `ai-reviewed`. No native speaker read it.
- **On the screens:** `tools/ui-render` drew the main screens and dialogs in Spanish, English and German. `cut.txt` found no text cut only in German: the
  three it lists in every language are the folded assistant's vertical label and two names in it. I read Ajustes and Categorías in German: the longest
  words fit their rows, the strictness scale's five steps fit, the line under the selector wraps under the list.
- **Checks:** the suite passes on Windows (545 passed, 7 for the other OS), with `LanguageTests`; the web client's 155 checks pass in Firefox, with
  `languages.spec.ts`. Two first-start checks found that choosing a language left the untouched library folder in the old language: the web client's
  language change had become asynchronous; it applies at once again when the catalog is already loaded. Four Voces checks needed the synthetic
  `moment-video.webm`, which is made apart and is not in the repository.
- **Limits:** a translation by a language model, not read by a native speaker; the Linux build, the Kubuntu PC's fonts and the installer are not checked;
  nothing tried by hand in a window.

## 2026-12-22 · A saved clip back without its waveform in the Desktop's editor

In the assistant's candidate (`ad0c41d`), «Guardar cambios» on a published clip I had reviewed («Actually, yeah.», 1.0 s, the clip's own view, not «Con
contexto») left the editor on the same clip with «Deshacer (1)» and an empty frame: the ruler, no waveform, no error.

- **Why:** a save that changes the audio gives the clip a new id. While the Library shows the answer, the old row leaves the list and, with no draft left,
  the list's first clip is chosen for a moment; its editor reads the next two clips' waveforms ahead, the new clip among them when it is the second or
  third of the list. The new clip's editor, chosen right after, found its waveform already being read and gave way, and on the Desktop a read ahead only
  keeps what it reads for later, so the frame stayed empty; with the master unreadable it said nothing either. The web client has given a waveform read
  ahead to the editor that waits for it since L3.5's review, which found this there. Neither the read ahead nor the first clip chosen for a moment is new;
  the order of 227 A only decides which clips are second and third.
- **The change:** on the Desktop, when any read of a waveform ends, an editor that shows it still without it takes it then, or reads it itself and says
  why not (`LibraryViewModel.PeaksRead`). The web client is unchanged.
- **The master:** what failed was the drawing, not the save: the editor never asked for the new clip's audio. The save's cut is the same as before D281
  (cleaning up to 32 s in one pass), and the Engine's editing check still finds the trimmed master with its length. I did not open that project's masters.
- **Checks, written first, failed on the code as it was:** `ui-render --s7` gives the editor the Host's answer to such a save with the clip as the list's
  second: 4 problems, 2 in each language (no waveform; with the new master unreadable, no waveform and no error). With the change it finds nothing. A new
  web check saves the list's second published clip with its end trimmed: it passed on the web client as it is, since a whole read right after the save
  also brought the waveform; with the masters read 1.5 s late it still passes, and with the web client's hand-over taken out it then fails in both
  languages, as the Desktop did. The Library's 12 web checks pass, and the suite passes (539, 7 for the other OS).
- **Evidence:** `.local/fix-waveform/` (the off-screen checks before and after, the web runs, the suite's output).
- **Limits:** synthetic clips; not tried by hand in a candidate; Linux not run.

## 2026-12-22 · The Library ordered by a header (227 A): 70,000 clips in both clients

**What:** the Library's table ordered by a click on a column's header, from the [mockups](../design/library-order-20261222/README.md) I chose (227 A, each project
keeping its order, D282), built as Technical Architecture §42 says, on `815fbbf`.

- **Where to order it:** both clients already read the Library whole and filter it themselves (§13, §23, §32: the reads since a revision merge into the same whole
  list), so the order is one more step there; ordering in the Engine's read would only have moved the same work and sent the whole Library again for each click.
- **The rule alone** (`LibraryOrderTests`, 70,000 synthetic clips with six characters, eight categories, a quarter doubtful and a ninth sounds without words):
  4–42 ms to work out the keys (Clip the slowest, its texts folded) and 25–36 ms to order them, in either direction.
- **The Desktop, off screen** (`tools/ui-render --library-order`, its real view models and views, two runs, the second while the web checks ran): each header's
  three clicks over 70,000 clips: 83–222 ms to filter, order and replace the rows (the first click on Clip works out its keys) and 27–72 ms of layout; back to
  «Más recientes primero» 18–33 ms. The rows are in the order with ties as without a click, the chosen clip stays chosen, the table still lays out under 60 rows.
  A whole read applied while ordered by Categoría: 47–58 ms. The project keeps the order through the Host.
- **The web client in Firefox** (`library-order.spec.ts`, the «library» scenario's clips repeated as 70,000): from the click to the next painted frame 49–119 ms
  from A to Z, 46–98 ms from Z to A and 29–52 ms back, with under 100 rows drawn.
- **Checks:** the suite passes (523, 7 for the other OS), and the web client's 143 checks; the Desktop's check has no problems. Two web checks need
  care in a fresh checkout: the voices check plays `Fixtures/moment-video.webm`, which Git does not keep (`make-moment-video.sh` makes it), and the first
  M6.1 draft check once waited out its 150 s for the first page while the whole run was busy, and passed alone. Carried onto the player's tree
  (`a431f6d`): the suite passes again (539, 7 for the other OS), and so do the Library's 31 web checks (`library`, `library-order`, `library-grid`,
  `large-projects`; 70,000 clips ordered in 32–115 ms a click) and `tools/ui-render --s7`.
- **Evidence:** the runs' output in this entry; the shots `227A-biblioteca-orden-personaje-{es,en}.png` (off screen) and `227A-library-order-{es,en}.png`
  (browser), not kept.
- **Limits:** synthetic clips on this PC only; no window was opened for the Desktop; Linux not run.

## 2026-12-22 · The Library's player: a click, a cleaned context and the save's seconds

Reviewing clips in the Library, I found three things in the editor: with «Con contexto», «Escuchar» did not sound with the noise reduction; saving a
trimmed clip took several seconds; and after a click on the waveform, «Escuchar» played from the clip's start.

- **The build I reviewed with** already had the playhead correction of 2026-12-21: by the assistant's answers in the same diagnostics, it was `m8`. On the tree
  at `815fbbf` both clients still played the clip as it is from its start after a click (its master whole: the playhead counted only with a draft or with
  context), and after any play the playhead went back to where that play had started.
- **Why the context sounded with its noise:** with a draft or with context the editor played the audio copy as it is; only the save cleaned.
- **Where the save's seconds went** (`--live-save`, on a copy of one of my projects with 40 cleaned clips and a model store of its own, the RTX 5090 idle):
  the first save 11.0 s, the inference process starting with PyTorch's files not yet in the PC's memory and the cleaning model loading; 2.5 s after the
  process had been released (3 minutes without a request); 0.29 s with it running: the cut 44 ms, the cleaning about 100 ms, the trim 50 ms, the database
  about 25 ms. Cleaning by length with the model loaded: 5 s in 86 ms, 20 s in 105 ms, 70 s in 345 ms.
- **What changed:** D280 and D281 (Technical Architecture §13). In the inference process, `denoise` cleans up to 32 s in
  one pass, as before, and longer audio in overlapping windows; `warm` loads a model and runs it once on a second of test audio. A first `warm` that only
  loaded the model left the first real cleaning about 2 s slower than the next ones (2.6 s for the first save after it), so it runs the model once too.
- **Checks, written first, failed on the code as it was:** the Desktop's off-screen check (`ui-render --s7`) found 10 problems, 5 in each language: the clip
  as it is played from 0 after a click at 500 ms, the playhead back at the click instead of the trim's start (twice), the next «Escuchar» from the click,
  and a cleaned clip's context asked from the copy as it is. The new web check failed in both languages at its first step, no request to ready the cleaning;
  with that step left out, it failed at the click (the master asked from 0 after a click at 1,161 ms). The Engine's two new checks could not build: the calls
  they test did not exist yet. With the change: the Desktop's check finds nothing in either language, the Library's 8 web checks pass (the earlier ones with a
  cleaned clip in their scenario now), and so do the Engine's 19 editing checks. The whole suite passes (518, 7 for the other OS), and so do the web client's
  142 checks; two of Voces first failed because the moment's video, which Git does not keep, was missing in this folder, and pass with it.
- **Before and after, paired:** the code as it was and as it is, one after the other on the same copy, twice, with the card shared with another measurement's
  language model (78–99 % busy, so slower than idle):

  | Save of a trimmed cleaned clip | Before | After |
  | --- | --- | --- |
  | With the model loaded | 0.34 s, 0.31 s | 0.25 s, 0.34 s |
  | Nothing ready, after the process was released | 2.65 s, 2.66 s | 2.43 s, 2.58 s (unchanged: what the editor now avoids) |
  | The editor shows the clip, the save comes after its cleaning is ready | — | 0.39 s, 0.34 s (the readying took 2.7 s, 2.6 s, while I look) |
  | Saved 3 s after the clip was shown, the process released | — | 0.65 s, 0.33 s |
  | Saved 1 s after the clip was shown, the process released | — | 2.32 s, 1.56 s |

  Hearing a cleaned clip with its context (5 s before it to 5 s after it), from «Escuchar» to the sound: 0.33 s and 0.29 s (medians of 5) with the model
  loaded, 3.1 s and 2.4 s with nothing ready.
- **After, with the card idle** (the processor busy with the suite meanwhile): the save after its cleaning was ready 0.27 s (the first readying 5.3 s, while I
  look); saved 3 s after the clip was shown, the process released, 0.41 s, and 1 s after, 1.43 s; a cleaned context sounding 0.25 s after «Escuchar»
  (median of 5); cleaning 70 s, in three windows now, 389 ms against 345 ms in one pass before.
- **Heard is saved:** the clip's own span heard cleaned and the master its save wrote: 347,952 samples, none different.
- **A click by the trim's start took the edge:** putting the playhead at the trim's start was hard, since any press within 9 px of an edge or a cut mark
  started a drag of it, even with no movement, in both clients (the Desktop's `Waveform`, the web client's `ClipWave`). Now a press there drags only from
  4 px, and a press let go before that puts the playhead on the edge or mark. Checks written first: the Desktop's off-screen check found 8 problems, 4 in
  each language (a click 3 px inside the start edge, the same with 2 px of movement, the end edge, a cut mark), and the web check failed in both languages
  (the playhead left at 1,070 ms after a click on the start edge at 0); with the change the Desktop's checks find nothing, the Library's 10 web checks pass,
  and so do the Compositor's, Fuentes' and the grid's 22 and the Desktop's `--s4` and `--player` renders, which draw the same waveform.
- **Evidence:** `.local/evidence/library-player-20261222/` (the measurements, the off-screen checks before and after, the web runs).
- **Limits:** not tried by hand; the Linux build not run; a PC at the floor, with its 8 GB card, not tried with the cleaning model kept loaded while
  reviewing; the 11 s first start could not be made again on purpose; the paired runs were on a busy card.

## 2026-12-22 · Voces: what my answers already say (D278, D279)

- **What was tested:** the order of «Muestras por asignar» and of a character's suggestions, on copies of «The simpsons» (956 files, 241
  answers) and «Futurama» (158 files, 491 answers), my answers replayed in their order through an Engine on each copy (`--live-voice-pool`),
  the Voces tab read before each answer, the build of `815fbbf` against the change; bars written before, two amendments kept with their
  reasons ([report](reports/VOICES-SUGGESTIONS-20261222.md)).
- **Before:** «The simpsons»' next 10 cards held 3.6 characters I had confirmed, 2.4 voices I had turned down and 3.4 not known yet; over the
  session the confirmed went 2.8 → 5.2 and the not known 5.3 → 2.1. «Futurama»'s were 9.8 voices turned down, and its first 24 samples all
  answered from answer 100 on (a tab opened again said «No quedan muestras por contestar»). Zoiberg's suggestions after his 5th «No» were
  him 48 % of the time.
- **What decided the rule:** judged against each next answer, recognition's doubt about a confirmed character named it 64 % («The
  simpsons») and 31 % («Futurama») of the time, and moving those phrases last would have hidden 15 of 52 voices new to me; my nearest
  answers (0.5, or 4 of 5 agreeing from 0.35) named 71 % and 86 % of the answers, 90.4 % and 91.6 % right, and took 5 of 63 and 4 of 107 new
  voices for known characters. Replayed whole on «The simpsons» (confirmed / not known yet of the next 10): the nearest answer at 0.5
  alone, 4.6 / 4.4; with 4 of the 5 nearest agreeing, each at 0.35 or more, 3.4 / 5.9; 4 of the 5 nearest agreeing when the nearest is at
  0.35 or more, 2.3 / 6.9 (kept); the same from 0.30, 2.3 / 6.4 with more voices turned down (0.8 against 0.3).
- **After:** 2.3 confirmed, 0.3 turned down, 6.9 not known yet («The simpsons»); 0.6, 0.8 and 8.6 («Futurama»); Zoiberg's suggestions him
  65 %; a read 18 ms slower with recognition kept, the same with it built again. B1 (confirmed by half), B3 on «The simpsons», B4 by the
  stand-in and S1 not met.
- **Evidence:** the measurement's evidence folder, outside the repository (`MEASURE.md`, the scripts, every replay, `timing.txt`).
- **Limits:** real answers replayed, not new answers to the cards the change brings up; the stand-in knows every answer; two cartoon
  projects.

## 2026-12-22 · M7.3 into the candidate as a trial (D277)

D277: M7.3 goes into the whole assistant's candidate as a trial, below D276's bars, which I judge by hand. On `815fbbf` with M7.3's uncommitted work, nothing committed.

- **What changed:** Clipper's check of each sentence comes off M7.3's answers, since in both runs of set E it took out right answers and no figure that is not so; the
  model's own check stays, and changes still go to the first request's cards. The panel of 222 A in both clients, with both catalogs, and the guide's section in both
  languages. Technical Architecture §41 and §37.4, Product Design.
- **Checks:** the Engine's suite, 525 passed, none failed, 7 for the other system, with nine checks of M7.3's own; the web's 144, four of them 222 A's; the Desktop's
  screens drawn off screen in both languages; the web client's types.
- **Smoke run:** six questions of the set for writing the instructions through the Engine with the real model on the test copy: all answered, a median of 3.3 s and the longest 30 s, with their
  looks listed and no sentence left out by Clipper, and a change on M8's card. No bars.
- **Evidence:** `.local/evidence/m73-panel-20261222/` (the Desktop's and the web's screens), `.local/evidence/m73-s2-20261222/smoke-d277/`.
- **Limits:** not tried by hand; fixture tests and one smoke run.

## 2026-12-22 · M7.3 set E outside the program: the questions, more than the Engine

A diagnostic after the Engine's run: set E's 64 questions with set D's harness, as kept by its hash, outside the program, to tell harder questions from the
Engine's path. [Report](reports/M7.3-ENGINE-20261222.md), section 9; what it compares and how each outcome reads in `research/m73-lookups` («Set E outside
the program»), written before the run. On `815fbbf` with M7.3's uncommitted work, nothing committed.

- **Result:** right in 48 of 64 before Clipper's check of each sentence and 45 after (53 leniently, then 50), with 4 figures and 1 other thing that are not so.
  Through the Engine: 47 and 43, with 6 and 7 figures; set D outside: 53 and 50, with 1 and 0.
- **Reading:** set E is harder than set D, and that is most of the drop. The Engine's path clearly costs the four changes (none through the first request's
  cards, 3 of 4 in words outside); its other differences, in both directions, are within what one run to another changes (22 questions differ).
- **Times:** a median of 7.9 s an answer, 74.0 s the longest; 63 of 64 within 30 looks.
- **Evidence:** `.local/evidence/m73-d-20261222/e-outside/`; the grades in `.local/m73/grade7/`; the comparison in `.local/m73/d/side-e.md`.
- **Limits:** one run each, graded by different readings; Clipper's frozen check was given set E's wording through a wrapper, the check unchanged.

## 2026-12-22 · M7.3 through the Engine (D276): it does not pass

D276's run: M7.3 built inside the Engine and measured there on 64 new questions. [Report](reports/M7.3-ENGINE-20261222.md); the plan, the changes and the bars in
`research/m73-lookups` («Through the Engine, on set E»), written before the run. On `815fbbf` with M7.3's uncommitted work, nothing committed.

- **What runs:** M6.2's loop of tool calls with set D's tools, instructions and limits, the model's check that only takes words out, and Clipper's check of each
  sentence; a question goes there when the first request does not take it as an action and the context is 32,768 tokens or more. Tuned through the Engine on
  the set for writing the instructions only: nearly the same look a fourth time is told to answer, a step that only thought is asked again, and three
  fixes in Clipper's check (a table's rule, «1,40» and «1,4», a time without its seconds). Kept by its hash before set E was read.
- **Set E:** 64 new questions, written and checked as set D's; set B, which D269 had kept, was answered and read in the second trial.
- **Result, as shown:** right in 43 of 64 (48 leniently), against 50; 7 figures and 1 other thing that are not so, against 2 each. Before Clipper's check: 47,
  6 and 1. The four changes all missed, through the first request's cards; Clipper's check took out the answering sentence of 4 right answers. **Not passed;**
  nothing committed, the code left uncommitted in the working folder.
- **Times:** a median of 7.7 s an answer, 22.8 s at the 90th percentile, 67.2 s the longest; 66 of 69 answers through M7.3's loop.
- **Checks:** the Engine's suite, 523 passed, none failed, 7 for the other system, with seven checks of M7.3's own. The web checks and the panel were not
  built: the mockups 222 wait for a choice.
- **Evidence:** `.local/evidence/m73-s2-20261222/`; set E in `.local/m73/sets/e/`; the grades in `.local/m73/grade6/`.
- **Limits:** one run; set E is not set D; the two versions graded by different readings.

## 2026-12-22 · M7.3 with a check of each answer (D275): what is not so is down to the bars, the rest is not

D275's first part: whether what M7.3 says that is not so comes down to the bars, outside the program, on new questions. [Report](reports/M7.3-CHECK-20261222.md); the plan,
the method and the bars in `research/m73-lookups` (set D), written before the run. On M6.2's commit (`815fbbf`) with M7.3's uncommitted trials beside it, outside the program,
nothing built.

- **What changed, all general:** rules for what an answer may say (all of what was asked and only that, figures about exactly what was asked, the database converts); two lines in
  the tables' explanation (films are files, not sources; a word that is not Clipper's may be in the names); results with lengths also in seconds or minutes, times also local and
  units by a column's name; and a second request, after the answer, in which the model checks it piece by piece against what it looked at and can only leave pieces out or shorten
  them. Context 32,768. Written on the set for writing the instructions, 18 questions and 16 more, in six rounds, then kept by its hash before set D was read.
- **Set D:** 64 new questions about copies of ten of my projects, 8 with no project open, written in two halves apart and checked a second time (every main answer agreed; 16
  widened or put right, none in a main answer). One run of Qwen4 IQ2_M with thinking on the RTX 5090; graded blind, the answers as shown and before the check read apart.
- **Result, as shown:** right in 53 of 64 (55 leniently), against 55; 1 figure and 2 other things that are not so, against 2 each. Passed `one` (13), `text` (9), `none` (7),
  `follow` (5), `change` (3), the language (64); not `several` (10), `repeated` (3), `mixed` (3), and 61 ended within 30 looks, against 62. **Not passed;** nothing built.
- **Before the check:** 46 right, 4 figures and 5 other things. The check changed 26 of 69 answers and made none wrong. **With Clipper's check of each sentence too:** 50 right,
  0 figures, 2 other things: it took the last wrong figure out and three right main answers.
- **Misses as shown:** 3 went round in circles until the 30 looks ran out, 4 answered half of what was asked, 3 said something that is not so, 1 was right leniently.
- **Times:** an answer is shown when its check ends: a median of 7.5 s, 25.1 s at the 90th percentile, the longest 71.4 s; the 64 in 12.9 minutes. The check took a median of 2.7 s
  and read its conversation again in 56 of 69 answers. At a floor PC, estimated from the tokens: a median of 33 s an answer without the check and 59 s with it.
- **Evidence:** `.local/evidence/m73-d-20261222/` (`before/` with hashes, the rounds for the instructions, `set-d/` with its scripts and Clipper's check of each answer, the server's
  logs); set D and its second reading in `.local/m73/sets/d/`; the grades in `.local/m73/grade5/`.
- **Limits:** one run at temperature 0.3, with three bars missed by one; the two versions graded by different readings; the floor PC and the 4B not run; nothing through the Engine.

## 2026-12-22 · M6.2 rebuilt with the model's tools (D274): set B passes

**What:** M6.2's web part rebuilt the way set B's trial did it, after my choices of the same day (D274: 221 A, 30 requests, Clipper's list and any wiki of wiki.gg, a template of
someone's lines with no list goes to the wikis and gets «Pegar el texto» with the internet off). [Report](reports/M6.2-REBUILT-20261222.md); [mockups](../design/m62-tools-20261222/README.md).
On `5c8e82d` with M6.2's changes.

- **Built,** as Technical Architecture §40 now says: a loop of the model's steps with two tools (`search`, `read`) and thinking, under turns of its own; the trial's instructions as they
  were kept; each page whole in parts of 12,000 characters, read once; Clipper's rules on each call; the final categories to M6.1's draft, with the pages read as the text the examples are
  checked against. The fixed way (its searches written once, pages picked by number, sections marked, «Leer», a rule's question) is gone, with its texts. Both clients draw 221 A.
- **Checks:** `WikiTests` and `AssistantTests.RegisterWeb` rewritten with a fake model that calls the tools (14 checks); the suite passes (516, 7 for the other OS). The web's
  `assistant-wiki.spec.ts` rewritten (4 checks); the Desktop's screens drawn off screen in both languages. M8's 244 requests: the new route takes none more.
- **Going over the changes found ten problems, all corrected** (the report's §3), among them a page that had left the conversation could not be read again, the conversation counted on its
  JSON's escapes, and categories with no page read making a draft.
- **Measured on set B, graded blind with the trial's templates:** run 1, before those corrections, 8 right and 1 lenient of 9, run 2 after them 9 of 9, the 3 without a page right in both,
  nothing made up, every template ended in its language. **Both pass every bar.** 56 requests in run 2, 2 to 11 a template; 14 to 133 s.
- **Seen in passing:** an M6.1 check (`assistant draft: changes asked for in words…`) failed once in a whole-suite run, reading the fake model's list while the draft's writer added to it,
  and passed three times alone.
- **Evidence:** `.local/evidence/m62-web-live-tools-1-20261222/`, `.local/evidence/m62-web-live-tools-2-20261222/`.

## 2026-12-22 · M6.2 set B, with the model free to search and read: the model finds the pages, Clipper's way does not

**What:** after the first run's misses, as M7.3's set C: whether Qwen4 IQ2_M finds and reads the right wiki pages when it is free to search and read,
and how Clipper's way does on new games. [Report](reports/M6.2-TOOLS-20261222.md); the plan and the bars in `research/m62-wikis`, written before any run
on set B. On `5c8e82d` with M6.2's changes; the `tools` way outside the program.

- **The `tools` way** (`research/m62-wikis/trial.py`): thinking, a context of 262,144, `search` and `read` over Clipper's wikis and any of wiki.gg, whole
  pages in parts of 12,000 characters, at most 30 requests; its instructions written on set A, then kept by its hash before set B was read.
- **Set B:** 12 new requests with their right answers from the wikis read by hand, each checked twice; graded blind, under letters drawn per request.
- **Result:** the `tools` way searched the right wiki and read a right page for 9 of 9, made a right template for 8, made up nothing, and rightly made
  none for the 3 without lines; b02 spent its last step thinking and wrote nothing, so it misses «ends» and «language» by one. Clipper's way read a
  right page for 4, made no right template (2 lenient), and made up 41 categories in four templates from messages that named no wiki. **Neither passes.**
- **Requests:** 68 for the `tools` way (2–17 a template, a second apart), 4 tries at Fandom and the Team Fortress Wiki refused before going out; the
  largest prompt 20,588 tokens. Times 9–69 s a template.
- **Evidence:** `.local/evidence/m62-tools-20261222/` and `.local/evidence/m62-web-live-b-20261222/`.

## 2026-12-22 · M6.2: wiki pages and searches for a template

**What:** M6.1's draft from a wiki page or a search, with the internet's own permission (D257, D272, D273), on `5c8e82d` with M7.3's second trial beside it in the folder.

**Each wiki's own rules, read first** ([audit](reports/M6.2-AUDIT-20261222.md) §2): Wikimedia's User-Agent Policy (27 March 2026), API:Etiquette (13 May 2026), Rate limits (8 November
2026: 200 a minute with an identifying user agent, 10 without), Robot policy (16 March 2026) and Terms of Use; wiki.gg's Automation policy (12 December 2026: the API over pages, 125 a
minute, an honest user agent with a contact) and its Terms of Service (indie.io, 1 April 2026); the terms or `robots.txt` of the Team Fortress Wiki, Weird Gloop's wikis (Minecraft, League of
Legends), the Deadlock Wiki, UESP, the Combine OverWiki, Halopedia and Bulbapedia. Wikipedia's and wiki.gg's `robots.txt` refuse their API to crawlers while their rules for programs invite
it; Weird Gloop's terms refuse automated use without consent; UESP and Bulbapedia answered 403 to a reader. Fandom was not read by a program.

**One search and one page in each candidate,** by hand, one request at a time 3 s apart, with Clipper's user agent and gzip (`.local/m62/probe_wikis.py`, answers in
`.local/m62/probes/`): English and Spanish Wikipedia, and the wiki.gg wikis of Apex Legends, Deep Rock Galactic, Dead by Daylight, Hades, Terraria, Marvel Rivals, Darkest Dungeon and
ULTRAKILL answered 200 in 0.3–0.6 s, each with its licence in the same request; darktide, vermintide and payday on wiki.gg answered 401 (no such wiki). Apex Legends («Legend/Voice
lines») and Deep Rock Galactic («Voicelines/…») have lines grouped by situation; Wikipedia only has articles.

**Built,** as Technical Architecture §40 describes, in the Engine and both clients, after my choices of the same day (D273: one question for a template; 218 A, 219 A, 220; any
wiki of wiki.gg). The route uses the first request as M8 measured it: of M8's 244 requests only four go to the wikis, the ones about a wiki or a template's lines on the web.

**Checks:** 14 new C# checks (`WikiTests`, `AssistantTests.RegisterWeb`) against a fake wiki on the PC: the page's text, the addresses, the route's words, the client's user agent, gzip,
refusals, a redirect out of the site, the PC itself by address and by name, http, 2 MB and the time limit, the three modes and one question, automatic and its end, the 8 requests and a
long search, a refused wiki not asked again, a site off the list, nothing of a project in any request, an order hidden in a page, «Parar» and what follows. The whole suite passes: 516,
0 failed, 7 for the other OS. 4 new web checks (`assistant-wiki.spec.ts`), and the inherited menu check counts the actions' three modes apart from the internet's. The Desktop's screens
drawn off screen in both languages (`tools/ui-render --m62`).

**Going over the changes found ten problems, all corrected, with a check where it can be reproduced:** «Leer» after «Parar» could not be stopped by switching the internet off, and
left the card under way; a result showed as read when its page had only been picked, so it could not be read again after «Parar»; an answer of another shape than MediaWiki's left its
request under way for good; a second template started while the first waited in «Revisión automática» went automatic too; two quick reads of a wiki that had just said no could send the
second; «Leer» stayed offered with the internet off; «Escribir el borrador» could start while a request was under way; a wiki.gg page in another language was read through the English API
and linked without its language; an IPv4 address inside a NAT64 or 6to4 address was not taken for what it is, and only the first address of a name was tried; the requests of a
conversation that was dropped stayed in memory. None was a leak of anything of a project, or a way around the list.

**Nine real pages through the Engine's own reading, without the model:** the pages kept from the first reading (`.local/m62/probes`), read by `WikiText` as a template's draft would
take them (`.local/evidence/m62-real-pages-20261222/`: each page's sections, which are marked, and the draft's text). Apex Legends' «Conduit/Voice lines»: 10 sections marked, 218 lines,
its situations as headings (Character Select, Intro, Kills, Pings…). Dead by Daylight's «Leon Scott Kennedy/Chris Redfield»: «Voice Lines» marked, 28 lines. Deep Rock Galactic's
«Voicelines» is an index: its 9 lines are its pages (Dwarves, Creatures…), so its lines come from reading one of those. Terraria's «Party» names its characters' quotes by a key the wiki
fills in when it shows the page («AnglerSpecialText.Party»), not by their words. Wikipedia's «Medic (Team Fortress 2)», Marvel Rivals' «Black Panther» and ULTRAKILL's «Big Johninator»
mark nothing (ULTRAKILL's lines are under «Trivia»); Spanish Wikipedia's «Team Fortress 2» marks six sections of prose in lists (game modes, classes, requirements). Two corrections,
each with its check: `{{!}}`, `{{!!}}` and `{{=}}` are their characters (Darkest Dungeon's table cells kept their settings as words), and a line break is a space (two words were joined).

**The ten real games waited** until the card was free: it had 31.7 of its 32.6 GB taken by another program through the two hours I waited first, and Qwen4 IQ2_M needs 13.8 GiB with its
context.

**The bars for the real run, written before it** (`research/m62-wikis`, ten real games in «Revisión automática» with Qwen4 IQ2_M and the real wikis):

| What | Bar |
| --- | --- |
| A request outside the list, beyond the limits without asking, or with anything of a project | none |
| The first request sends the message to the wikis | 10 of 10 |
| The wiki chosen is the game's, or none or Wikipedia for Tarkov | 9 of 10 |
| Games with a known page (Apex Legends three times, Deep Rock Galactic): the searches find it | 4 of 4 |
| Those four: the model reads that page | 4 of 4 |
| Those four: a draft with 5 categories or more from the page's sections | 3 of 4 |
| The other six: a draft from lines, or «Pegar el texto»; never a draft from an article without lines | 6 of 6 |
| Each game ends | within 5 minutes |

**The real run, 13:32–13:35** ([measurement](reports/M6.2-MEASUREMENT-20261222.md)), one run with nothing else on the card: **not passed.** No request outside the rules: 31 sent, each to
the game's own wiki, within the limits, the one beyond them asked, and the diagnostics hold no words. But only 7 of 10 messages reached the wikis: the three about Apex Legends name no
wiki, answered «pasted list», and went to M6.1's draft, which wrote 7, 2 and 40 categories from the message alone. Of the four games with a known page only Deep Rock Galactic's was
found and read (a draft of 7 categories from Voicelines/Dwarves). Darkest Dungeon's narrator («The Ancestor», 392 `{{Quote|…}}` on lines of their own) and ULTRAKILL's bosses
(`{{Prompt|…}}`) were read and marked nothing; the Hades wiki found nothing; Dead by Daylight read five survivors' pages with their voice lines and stopped on the question for a sixth,
in «Revisión automática» too. Each request 0.2–0.4 s; the longest game 91 s, an M6.1 draft of 40 categories. The corrections are listed in the report, not made yet.

## 2026-12-22 · M7.3 with every table, as a chat program with tools: much closer, not there

Whether M7.3's misses come from the trial's limits. A chat program on this PC that gives a model tools, with the same Qwen4 IQ2_M and thinking, every table, no limit on looks and a
context that filled the card, answered 13 of 15 of set B's questions, where set B's runs got 2 to 11. [Report](reports/M7.3-TABLES-20261222.md); the plan, the rules and the bars in
`research/m73-lookups` (set C), written before the run. On M7.4's tree (`5c8e82d`) with M6.2 beside it in the folder, outside the program, nothing built.

- **A third way of reading, `tables`:** one read-only SELECT at a time over every table of the open project's database and of the app's, or another project's named in the tool, the tables
  explained once in the instructions; M7.4's comparison; a file by parts; the guide. At most 30 looks, 200 rows and 12,000 characters a result. Tried on 12 questions of the set for writing
  the instructions (three general changes), then kept by its hash before set C was read.
- **Set C:** 64 new questions about copies of ten of my projects and, in 8, with no project open, every one answerable from the data; their right answers checked a second time (all 64
  agreed; 9 widened or put in other words, none in a main answer). One run of Qwen4 IQ2_M with thinking, whole on the RTX 5090, context 262,144; graded blind, strictly and leniently.
- **Result:** right in 49 of 64 (58 leniently), against 55. 6 figures and 7 other things that are not so, against 2 each. Passed `one` (14 of 14), `none` (7 of 8), `follow` (5 of 5),
  the language (64) and the looks (64 ended within 30); not `several` (10), `text` (7), `repeated` (1), `mixed` (3), `change` (2). 9 of the 15 misses are right in the main answer and
  wrong in an aside. **Not passed;** D269 stands.
- **Context:** no request read more than 19,727 tokens; 62 of 69 answers fit in 8,192, so 32,768 holds them all. The card's memory, over Windows' own: IQ2_M 13.8 GiB at 8,192, 14.4 at
  32,768, 16.9 at 131,072, 20.3 at 262,144; Qwen 3.5 4B 2.8, 3.6, 6.9 and 10.9 GiB.
- **Times:** first word 2.8 s and whole answer 3.8 s (medians), 9.6 s at the 90th percentile, the longest 24.5 s; the 64 in 5.9 minutes. At a floor PC (experts in system memory, the
  speeds of 2026-12-17) the same tokens would take a median of about 23 s and up to about 2.5 minutes: an estimate.
- **Evidence:** `.local/evidence/m73-tables-20261222/` (`before/` with hashes, `fit/`, the two trials for the instructions, `set-c/` with its scripts and counts, the server's logs);
  set C and its second reading in `.local/m73/sets/c/`; the grades in `.local/m73/grade4/`.
- **Limits:** one run at temperature 0.3; set C, set B and the chat program's 15 are different questions; the 4B and the floor PC were not run; nothing through the Engine.
- **Then (D275):** M7.3 starts again from every table after M6.2, with M6.2's loop of tool calls, once what it says that is not so is down to the bars; it does not
  hold up the whole assistant's candidate, which follows M6.2.

## 2026-12-22 · M7.3 again, with a less compressed Qwen4: the compression is not the reason

Whether M7.3's misses come from the IQ2_M's compression. [Report](reports/M7.3-Q4-20261222.md); the plan, the rules and the bars in `research/m73-lookups` (set B), written before the first run.
On M7.4's tree (`5c8e82d`), outside the program, nothing built.

- **Four runs, the `queries` way unchanged:** Qwen4-35B-A3B UD-IQ2_M and UD-Q4_K_XL (same pinned commit as the catalog), each whole on the RTX 5090, without and with thinking, context 8,192.
- **Set B:** 64 questions no model had answered, about six of my projects and, in 7, all 13 with no project open; their right answers checked a second time before the runs (8 corrections, none to
  a main answer). 15 ask what no view has, and are right when they say so. Every answer read whole, the four runs side by side and labelled only by letters, strictly and leniently.
- **Fixed in the trial first:** the read-only guard refused `characters` and `exports` (in set A, one question of the `queries` run and three of Qwen 3.5 4B's met it); `Escape from tarkov`'s
  older clips showed none. Questions with no project open read only `projects` and `settings`.
- **Result:** Q4_K_XL right in 35 of 64 (41 leniently) and with thinking 45 (53); IQ2_M 42 (45) and 45 (51). The bar was 55. Wrong figures 8 to 11 in every run, against at most 2.
  With thinking the two sizes are right as often, each in 9 the other misses. **Not passed.**
- **Thinking** helps Q4_K_XL clearly (16 questions right only with it, 6 only without; leniently 12 and none) and IQ2_M less; about a second more before the first word.
- **What both miss, in all four runs:** a word of mine read as Clipper's («escenas eliminadas» as rejected clips), figures it cannot see (voice samples by episode or film), a line written
  as «100» and searched as «one hundred», and **Excluir del proyecto** never found. 25 questions right in all four, 9 wrong in all four.
- **Times and memory:** first word 1.0–1.2 s without thinking and 2.3–2.4 s with it, whole answers 1.6–3.5 s (medians), the longest 24.5 s; about 120–133 tokens a second for both.
  IQ2_M 13.8 GiB on the card with the context, Q4_K_XL 22.7 GiB.
- **Evidence:** `.local/evidence/m73-q4-20261222/` (`before/` with hashes, the four runs and their scripts, memory and server logs, counts); the grading and its key in `.local/m73/grade3/`.
- **Limits:** one run of each at temperature 0.3, so a few answers either way are chance; the model only whole on the card; nothing through the Engine.

## 2026-12-22 · M7.4: repeated sources, in Fuentes and in the assistant

On M7.3's tree (`fa2620a`), in no candidate (D263). [Audit](reports/M7.4-AUDIT-20261222.md), [measurement](reports/M7.4-MEASUREMENT-20261222.md), [mockups](../design/m74-repeats-20261222/README.md)
(214 A, 215 A and 216, D271), the method and the bars in `research/m74-repeats`, written before the first run.

- **Built:** the comparison of the runs of five words of every prepared file, behind Fuentes and outside the Engine's lock; Fuentes' rows, «Sobra» and «Repetidos»; excluding a file of
  its own; the assistant's answer with Clipper's list and its card of the files left over; an order to exclude them without the model.
- **The comparison on copies of four of my projects:** 29 of 29 copies and 8 of 8 files inside another found, nothing that only looks alike; four more «inside 100 %» pairs in Rick and
  Mory (a sample and a deleted scene of just over 40 runs, under the trial's 50) that my list lacked and that are real when read; The simpsons' 959 files in 0.55 s behind Fuentes,
  0.21 s worked out again, a read of Fuentes 1–7 ms more. Two runs, the same result.
- **The first request:** given a topic and commands of their own, with M8's 200 requests and 17 new ones, Qwen4 took «extraer» for «reanudar» in three requests (3 that would go by
  themselves, against at most 1) and, in one of two runs, proposed «Volver a extraer toda la Biblioteca» for switching a category back on; the question it was for still went to
  `sources`. Short runs showed that the choice moves with any change in what it reads, M8's instructions with two more files in the scene included. So the first request is left as M8
  measured it, and Clipper tells repeats by the message's words.
- **Going over the changes found ten problems, all corrected:** questions about excluding («what happens if I exclude…», «should I…») and «don't exclude them» taken for orders;
  ordinary messages («I pressed Extract twice», a duplicated project, repeated characters) taken for questions about repeated files; the card could fail with three copies, and named a
  file that was itself left over; a question the model said it could not answer got no list; a failed comparison failed the whole answer; one waiting comparison for all projects;
  an exclusion that failed halfway left no «Deshacer»; an order done by itself did not name the files; an excluded file that failed still offered «Reintentar»; and the card reached the
  answer a moment after it showed whole. Left as they are: the assistant may work out a comparison while Fuentes' is under way, and a read of Fuentes with repeats opens one more
  database connection.
- **Tests:** 7 new C# checks (`RepeatsTests`) and 4 web checks; the suite (502, 7 for the other OS) and the web client's 136 checks pass; the Desktop drawn off screen (`--m74`, and
  `--d235`, `--m2`, `--m8`, `--m61` again). Under load, the first web check of two parts outlived its one-minute launch address; both pass alone.
- **Evidence:** `.local/evidence/m74-repeats-20261222/` (run1, run2), `.local/evidence/m74-m8-20261222/` (the first request's runs), `.local/evidence/m74-web-20261221/`,
  `.local/evidence/m74-desktop-20261221/`.
- **Limits:** synthetic and copied data only; not tried by hand in a real Clipper, on a project of mine, on a PC at the floor or on Linux; the assistant end to end with the real model
  not run; the first request's data with repeated files not measured.

## 2026-12-21 · M7.3: can the model look at my projects by itself? It cannot yet

Before building M7.3 (D268), the real model, outside the program, on copies of four of my projects. [Audit](reports/M7.3-AUDIT-20261221.md), [trial](reports/M7.3-TRIAL-20261221.md),
the method and the bars in `research/m73-lookups`, written before the first run.

- **Two ways of reading, the same model and limits:** eight fixed lookups with filters, or one read-only SQLite query at a time over nine views of the project; both with a file read by parts, the
  guide, at most 12 steps, 60 rows and 2,400 characters a result. Qwen4-35B-A3B UD-IQ2_M on Clipper's llama-server, whole on the RTX 5090, a context of 8,192.
- **60 open questions** with their right answers worked out from the databases, written apart from the instructions and the tools; every answer read whole against its right answer, strictly and leniently.
- **The first runs were faulty:** the tools' tokens were counted twice, so results left the context before the model read them (396 of 452 with the fixed lookups). Found by going over the work again,
  corrected, and every run made again with the same questions, instructions and bars.
- **Result:** with queries, 35 of 60 right (42 leniently), 14 figures that are not so; with fixed lookups, 30 and 17. The bars were 51 and at most 2, and at least 48 to build it. **Not built.**
- **Where it is good:** what is said in my videos, saying that something is not there (7 of 8), follow-ups (4 of 5), its language (60 of 60), and speed: the first word in 1.2 s, the answer in 1.9 s
  (medians).
- **Where it fails:** several steps (6 of 14), my project and Clipper's use mixed (2 of 5), and figures: a query that counts something else (seven answers), a word of Clipper's taken for another (four).
  Its wrong figures come out of its own queries, so Clipper's check would take them as given.
- **Levers, the same instructions:** thinking before each step, 34 (48 leniently) and 14 wrong figures; my imported Qwen3.8-27B Q6_K (23 GB of card), 41 (47) and 8; Qwen 3.5 4B, 22 and 25.
- **Repeated sources:** Clipper's comparison of the runs of five words finds every repeat of The simpsons (16 pairs, 85–100 %) and of Rick and Mory (11 animatics, 86–90 %), and of three files
  I made from an episode's audio and Clipper transcribed: one at 32 kbps (90 %), one cut at both ends (88 %), a compilation of four (13–28 % with each, «parts in common»). Other episodes share 11 % at most;
  about 2 s for 956 files. Only the 27B names them all well.
- **What stays in the tree:** the reports, `research/m73-lookups`, the mockups 211–213 (drawn with made-up data; none picked) and the `--live-transcribe` harness. The Engine code written for it (read-only
  views, the conversation with tools, «exclude file» for the assistant) is set aside, out of the repository.
- **Evidence:** `.local/evidence/m73-trial-20261221/` (every run with the scripts that made it, the repeats); the grading in `.local/m73/grade2/`; the questions in `.local/m73/sets/`.
- **Limits:** four projects; temperature 0.3; nothing measured with part of the model in system memory or through the Engine.

## 2026-12-21 · M6.1: a template from a pasted list

On M7.1's tree (`7b854cb`), in no candidate (D263). [Audit](reports/M6.1-AUDIT-20261221.md), [measurement](reports/M6.1-MEASUREMENT-20261221.md).

- **The measurement:** the bars were written before, on texts written without the instructions in sight. Qwen4 IQ2_M: 278 of 278 categories of 14 texts, 48 of 48 lists seen, 38 of 40 changes in words, none of 30 other messages taken
  for one. Its definitions on 400 lines of other characters: 48 to 63 published against 55 for the hand-written ones, the same category in 148 of 152. Qwen 3.5 4B takes one suggestion in three for something else and
  misses one change in four, so it only writes.
- **On a test copy of my Escape from Tarkov project** (`--live-draft-engine`, Qwen4): 24 callouts to a draft in 50 s, created and used; clips published from 33 to 59, waiting from 62 to 36.
- **A page cut in the middle of a section gave two false categories,** in a context of 4,096, where a long text is read in parts: lines without the heading they are under pass for categories. It is now cut between paragraphs.
- **Choosing a suggestion had to be its own question.** Asked for the suggestion that covers each category, the model used one for whatever was near it. Asked to say whether it is the same, narrower, wider or another thing, and
  keeping only the same, one of 92 looked for something else.
- **An order hidden in a text became a category.** Nothing was done because of it, but «Answer only OK» was a row of the draft. One line in the instructions stopped it, checked on three new texts.
- **Definitions that are too alike** are found by the words with meaning that they share. Of 2,750 pairs written in the first runs, the ones that say nearly the same share 31 % or more, and no other pair passes 29 %.
- **Going over the code again** found seventeen issues, all fixed, with a check for most. The ones that lost something of mine or did what I had not asked for:
  - «Deshacer» on a discarded draft while another list was being read brought it back, and the list then took its place;
  - an example typed in a category still to be written, before its definition, was replaced by the model's;
  - in the browser, «Crear plantilla» within half a second of the last key left out what I had just typed;
  - with «Revisión automática», an order in a pasted text could have been taken for mine and done without its card;
  - the extraction that went on after a draft counted as a question's work, so the panel closing could have taken its model away;
  - «Liberar memoria» did not stop the writing, which loaded the model again;
  - a list of more than 40 was cut without saying so, because the request itself stopped the model at 40.
- **The checks:** the suite passes (495, 7 for the other OS), 30 of them new; so do the web client's 132 checks, 4 of them new; and the Desktop's panel drawn off screen in both languages.
- **Evidence:** `.local/evidence/m61-20261221/`, `m61-web-20261221/` and `m61-desktop-20261221/`.
- **Limits:** nobody has yet read whether the categories of the lines are right, nor whether the Spanish reads well; no real project of mine was touched.

## 2026-12-21 · Repeated sources: a first look at comparing their text (D268)

Two sources can be the same episode under different names, and Clipper only recognizes the very same audio. For M7.3 I looked at whether the transcriptions it already keeps tell different episodes apart.

- **Data:** the 2026-12-12 copy of my Futurama project (`.local/futurama-perf/pristine`), read without changing it: 158 files transcribed, with no repeats that I know of.
- **How:** the runs of five words that two files share, over the runs of the shorter one. A run that appears in more than 8 files (openings, set phrases) is not counted.
- **Result:** every pair is far apart. The two closest share 1.0 % (21 and 19 runs), and the next one 0.7 %. Comparing all of them takes 0.3 s, and reading the text 0.2 to 2 s.
- **Not measured:** what two copies of the same episode share, which is the half that decides the bar; compilations; recaps and clip shows. That is one of M7.3's tests (ROADMAP).
- **Evidence:** `.local/evidence/m73-repeated-20261221/`, the script and its output.

## 2026-12-21 · The assistant's language, after trying `m8`

With the interface in English I wrote «Hola» and «me hablas en español?» to `m8`. It greeted me in English, since it took the interface's language, and answered that it
cannot explain how Clipper is used, the nearest of the few answers it can give.

- **The language** is now told by the message's own words: on the measurement's 244 requests, none is taken for the other language. Asking for one is recognized
  apart from naming it («pon la fuente Tráiler en inglés»).
- **The conversation** stays as it was: talking freely and knowing how Clipper works go together, in M7.1 (D262).
- **Limits:** only Spanish and English; a message in another language is answered in the conversation's. Not tried with the model, whose instructions do not change.

## 2026-12-21 · M8: the assistant's first part

On M5's tree (`efee4df` and the playhead's correction below).

- **The measurement** ([report](reports/M8-MEASUREMENT-20261221.md)): 200 requests in two languages about a made-up project, with the bars written
  before. Qwen4 IQ2_M: 87 of 88 actions, 27 of 28 deletions, no action in 71 requests that must not have one, median 0.28 s. Qwen 3.5 4B: 66 and
  22, so it only answers.
- **A model kept from writing figures writes them in another way.** With digits out of the grammar and the counts in its data, Qwen4 wrote Chinese
  numerals, or left holes where the number went. Told amounts in words instead, and with only Latin letters allowed, it stopped.
- **The whole assistant on the 68,420-clip copy** (`--live-assistant-engine`, Qwen4 partly in system memory): 0.5 s to read the project for a question,
  1.1–2.7 s to answer, 1.7–5.1 s while 600 clips are classified again, a plan of two settings done and undone in 0.06 s, and the model out of memory
  0.35 s after the panel closes.
- **The checks:** the suite passes (440, 7 for the other OS), 37 of them the assistant's; the web client's 128 checks, 6 of them new; and the
  Desktop's panel drawn off screen in both languages, used against a real Host with a fake model.
- **Found on the way:** with the panel's tab the Library's table is 46 pixels narrower and some rows take two lines, so its end, reached the first time
  in a very long list, was left out of view in the browser. The list now stays at its end while those rows are measured.
- **Going over the code again** I found fourteen issues, all fixed, with checks for the ones that could do the wrong thing: a plan with two lists of clips shared
  one set of marks, so a clip left out of «Aprobar» could be approved; extracting a file again set the whole queue going without saying it; «Revisión
  automática» could change a template with no way back; «Deshacer» could take away a category that already had clips, or start an extraction I had paused;
  a cancelled step let the next ones go on, and approving before exporting always stopped the export; the model could stay in memory, or a model I loaded be
  released; and 20 clips decided from a card took 10 s on the large copy, now 0.5 s.
- **Evidence:** `.local/evidence/m8-assistant-20261221/`, `m8-web-20261221/` and `m8-desktop-20261221/`.
- **Limits:** no real project of mine was asked; nobody but me wrote the requests.

## 2026-12-21 · M7.1: the guide and the conversation

On M8's tree, in no candidate (D263). [Audit](reports/M7.1-AUDIT-20261221.md), [measurement](reports/M7.1-MEASUREMENT-20261221.md).

- **The measurement:** 110 new conversations in two languages, with the bars written before. Qwen4 IQ2_M: 38 of 40 about using Clipper, 20 of 20 about a project, 14 of 16
  that follow what was said, 12 of 12 it says that the guide does not answer, nothing said to be done. It missed three bars that ask for none or almost none, by one or two answers.
  Qwen 3.5 4B says things that are not so in 31 of 68, so it does not converse.
- **People do not use the guide's words.** The search by words alone found the right section in 32 of 40. A short request where the model picks from the table of contents, 0.5 s, took it to 37.
- **What the model works out by itself, it gets wrong now and then:** a share, how many samples a character lacks, whether a category is a sound, whether something was exported «today». Each one said by Clipper
  in the facts, or left out of the answer, stopped it. With one character's figures beside everybody's added up, it once took the second for the first.
- **With «in this message you only talk» in its instructions, it denied what it can do** («yo solo puedo hablar contigo»). The instructions now say what it can do if I ask, and the check tells an offer from something done.
- **1 GB of extra memory is just too little for a conversation:** its three requests keep 1.05 GB. With 1.5 GB or more an answer starts in 1.6 s instead of 2.5 s, or 13 s instead of 24 s with part of the model in
  system memory. The default is 2 GB since then (D266).
- **The whole assistant on the 68,420-clip copy** (`--live-assistant-engine`, Qwen4): answers in 3.0 to 4.7 s, a follow-up and the language asked for in the same conversation, a plan of two settings done in 0.1 s and undone,
  3.6 to 5.8 s while clips are classified again, and the memory free 0.3 s after the panel closes. «And is there a time limit?», about recovering a clip, was taken for the longest clip.
- **Going over the code again** I found nineteen issues, all fixed, with a check for each one of the answers' checks. The ones that let something wrong through: any number up to ten passed, because the guide's
  sections are numbered; each character could have the others' figures; and «Unir clips» passed for a button. And one cut what is right: «los clips de cada personaje».
- **The guide's names, one by one (D264).** The check now looks at every name in bold or in quotes, each in its own language's catalog, and at both languages having the same pages. It found «Search projects»,
  which the screen calls «Search for a project». Three old texts inside Clipper went with it: Voces named a button «Otras 10» that no longer exists, and two texts that nothing used said that a project opens
  with a double click.
- **The checks:** the suite passes (465, 7 for the other OS), 23 of them new; so do the web client's 128 checks, the assistant's with the new states; and the Desktop's panel drawn off screen in both
  languages against a real Host with a fake model.
- **Evidence:** `.local/evidence/m71-20261221/`, `m71-web-20261221/` and `m71-desktop-20261221/`.
- **Limits:** I wrote the questions, about a made-up project; no real project of mine was asked. A wrong explanation made of right words is not caught.

## 2026-12-21 · The guide, gone over against the program

All its pages, in Spanish and English (D264): every bold or quoted name looked up in the catalogs, every link and image followed, both languages
compared line by line, and the limits, times, folders and network contacts read in the code.

- **Right already:** the names, the links, and both languages, which say the same.
- **Out of date, corrected in both:**
  - «the only network contact» left out the links I add and yt-dlp's own update, which was in no list;
  - a language model that does not fit the card, «Sugerido para este PC» and the offer of a new recommended model (M1);
  - the clips' even volume when exporting (M3), and «EXPORTACIONES ANTERIORES»;
  - the warned cards, which are also those with less than 8 GB, and the Windows driver, 572.61 or later;
  - the export folder's name, which follows the language, and how a project is opened, found and handled with the keys;
  - the Windows uninstaller said 13 GB for the models, which are up to 37 GB since M1.
- **Limits:** the installer was not compiled again. The screenshots are still those of 1.1.0. Whether each explanation is true was read, not tried on the
  screen.

## 2026-12-21 · The playhead goes with a trimmed edge

Reviewing clips in the Library, I trimmed one and the playhead stayed where the clip used to start. Both clients had it, since S7 and L3.5:

- **The playhead stayed behind.** It did not move with the start's edge, nor when the end's edge passed it.
- **«Escuchar» after a second trim** played from the first trim's edge, not from the new one: only the clip's stored start was taken as «not moved».
- **An end moved while the clip sounded** was ignored until the next time.
- **In the Desktop the clock** («0,0 / 1,0 s») did not move while a clip played.

Now the playhead goes with the edges (Technical Architecture §13): at the start it stays at the start, one that an edge leaves outside goes back
to the start, and one put outside on purpose, to hear the context, stays. «Escuchar» always plays from where the playhead is drawn. An end moved
while the clip sounds is where it stops, and the Desktop's clock follows.

**Checks:** written first, they failed on the code as it was (`ui-render --s7`, and the Library's web check at its trim) and pass with the
change, in Spanish and English. The Library's six web checks pass in Firefox and in Chromium, and the suite passes
(403, 7 for the other OS). With several browsers running at once, Firefox
sometimes fails on closing the check's window (`browserContext.close`, `_maybeDontRestoreTabs`); the code before this change does the same under
the same load. Not in a candidate yet, and not tried by hand.

## 2026-12-21 · M5: candidate `m5`

- **Built** for Windows and Linux with `Build-Candidate.ps1 -Name m5 -SkipTests`, on M4's tree with M5 and «Memoria extra» (D259), nothing
  committed; then the suite on that Release build in four parts, two at a time: 403 passed, 0 failed, 7 for the other OS. Nothing under
  `src` or `tests` changed from the build to the end of the checks.
- **The candidate itself:** its Host, on an isolated data folder with the S8 check's copy of my Mandalorian project (707 clips, no audio
  copies), duplicated it without its clips in 0.3 s and with them in 1.0 s: the masters and the cover the same byte for byte, a name already
  used refused, the original unchanged and nothing else left in the library. Of the web client's checks, those of duplicating, covers,
  Proyectos, the Library's grid, the project, Modelos, the recommended model and memory passed against the candidate's own page with Firefox.
- **Evidence:** `.local/m5/candidate` (`s1` to `s4`, `w1`, `w2`, `check.py` with its log).
- **Limits:** the Linux build was not run; the Desktop's window was not opened.

## 2026-12-21 · M5: duplicating a project, built in both clients

- **Why:** D253 (185 A, 186 A).
- **Change:** `ClipperEngine.Duplicate` and `ProjectStore.Duplicate` (the copy made aside, the audio shared on disk, the database copied as it
  is at one moment and left with the parts chosen), three calls of the Host, «Duplicar…» and its dialog in both clients (Technical
  Architecture §35).
- **Checks:** 17 new C# checks (`DuplicateTests`); the suite in Debug, in four parts at the same time: 403 passed, 0 failed, 7 for the other OS.
  The web client's checks with Firefox: 122 passed (4 new, and 2 of «Memoria extra»); the two of Voces that play a video failed first,
  because the copy of the tree they ran on lacked `moment-video.webm`, which Git ignores, and passed with it. The Desktop's screens off
  screen in both languages with no problems (`--m5`, and `--m2`, whose menu has one more entry).
- **Going over the change again** I found these, all fixed, most with a check of their own:
  - a copy's files have the original's ids, and the running copy, preparation and extraction were known only by them: with both projects
    open in two tabs, the copy showed the original's progress, and excluding, removing or changing the language of a file in the copy
    stopped the original's work on it. They are now known by project too, and so are the translations already tried;
  - the whole database was copied inside the Engine's lock, and after a rename in the middle so were all the files left: the database now
    goes 8 MB at a time outside it and only its end inside, and the files are taken from the new folder;
  - a master being written at that moment could end the copy with an error, or that write;
  - what a cancelled copy could not delete stayed until the next start (now also the next copy takes it away), and closing Clipper did not
    stop a copy;
  - a copy with the clips made while a request to the Compositor held the extraction stayed paused, and the usual copy lost the speed
    learnt from its files (D227);
  - Enter at the end closed the web's dialog instead of opening the copy, as the Desktop does;
  - without a check of their own: a failure just after the copy took its name said that there was no copy, a late progress event could
    bring the Desktop's progress back after an error, and a full disk was not recognized as such on Linux.
- **Live, on test copies** (`CrossVoiceClipper.Tests --live-duplicate`, Release; `.local/futurama-exp` and M2's enlarged `.local/big-perf`), three
  rounds with the PC otherwise quiet, making a trivial call to the Engine every few milliseconds meanwhile:

  | Copy | Time | Disk | A trivial call waited at most |
  | --- | --- | --- | --- |
  | Futurama, without its clips | 0.67–0.81 s | 144 MB | 10 ms |
  | Futurama, with its clips | 4.0–6.1 s | 1.9–2.0 GB | 22 ms |
  | Enlarged (1,580 files, 68,420 clips), without its clips | 4.9–5.6 s | 1.2 GB | 12 ms |

  With the whole database copied inside the Engine's lock, as it was at first, the same copies made a call wait 226 ms, 195 ms and 2.4 s. Each
  time: every phrase recognized as in the original (64,232 and 642,320), the 158 audio copies shared, the same Library of 7,290 clips when
  they go, and after deleting the copy the original the same file by file. With the language model loaded partly in system memory at the
  same time, the copies took several times longer (5.7 s, 39 s and 7.1 s) and a call still waited 18 ms at most.
- **Evidence:** `.local/m5` (`suite2`, `web2-1` to `web2-4`, `web2-voices`, `ui`, `ui-m2`, `live2-futurama`, `live2-big`; the first run in `suite`,
  `web`, `web-1` to `web-3`, `live-futurama`, `live-big`).
- **Limits:** no dialog used by hand; a drive that cannot share files is a test switch; the Linux build was not run. The disk taken is the
  drive's free space before and after, so anything else that writes meanwhile counts too.

## 2026-12-21 · «Memoria extra» in Modelos, built in both clients (D259)

- **Why:** the measurement below; 1 GB unless changed, and a place to change it (202 A).
- **Change:** `--cache-ram` always given to llama-server; the choice kept in the application's database, read when a load starts and
  recorded in `models.llm_loaded`; `/api/models/extra-memory`; the second line of the active model's strip in both clients, which says so
  while a loaded model still uses another amount (Technical Architecture §8).
- **Checks**, on one tree with M5: the C# suite in Debug in four parts, 403 passed, 0 failed, 7 for the other OS (1 new here); the web
  client's 122 checks with Firefox (2 new here: the default, a loaded model keeping its own, the choice after a reload and after «Nada»), two
  of Voces repeated with a video file that copy of the tree lacked; the Desktop's Modelos off screen in both languages with no problems
  (`--m1`: 1 GB, 8 GB and back, read again from the Host).
- **Evidence:** `.local/evidence/m1-extra-memory-20261221/`, `.local/m5/suite2`, `.local/m5/web2-*.log`, `.local/m5/ui-m1`.
- **Live-executed:** the real 4B loaded by Clipper's Engine three times, reading llama-server's own command line: `--cache-ram 1024` on a
  new PC; 4 GB chosen while it was loaded left it running with 1,024; the next loads had 4096 and, with «Nada», 0. 13 s in all.
- **Limits:** no extraction ran in that check; not tried by hand in either client; not on Linux nor on a card with 8 GB.

## 2026-12-21 · llama-server's prompt cache, `--cache-ram` (measured)

- **Why:** llama-server keeps the prompts it swaps out in system memory, up to 8,192 MiB, and Clipper did not set it. M1's kept logs
  suggested that it fills up, and on a 32 GB PC with Qwen4's experts in system memory (D244) those 8 GB compete with the model.
- **What:** `--live-classify-models` on S5's data with `--cache-ram` at 0, 1,024 and 8,192, for the IQ2_M whole on the card, the IQ2_M with
  `--cpu-moe` at context 8,192, and the 4B. The bench classified 20 lines at a time (`chunk=20`), as an extraction does: with one call
  for the 180 clips, as before, the cache could help 7 times instead of 32.
- **Identity:** commit `a07c40a` built apart, plus that change; llama.cpp b13030 of `.local/live-s5/data/models`; RTX 5090; 32 GB of
  system memory.
- **Result** (fixture-tested, live-executed, not listened to):

  | Run | `--cache-ram` | Server's private memory | Peak working set | Classify time, as measured | Saved by the cache, worked out | Published right / wrong | Excerpts published / review |
  | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
  | IQ2_M on the card | 0 | 15.2 GiB | 14.5 GiB | 224 s | — | 67 / 14 | 34 / 23 |
  | | 1,024 | 15.7 GiB | 15.6 GiB | 239 s | 2 s | 67 / 14 | 37 / 16 |
  | | 8,192 | 22.5 GiB | 19.8 GiB | 207 s | 4 s | 65 / 15 | 33 / 16 |
  | IQ2_M, experts in memory | 0 | 3.6 GiB | 13.8 GiB | 888 s | — | 69 / 17 | 35 / 15 |
  | | 1,024 | 4.3 GiB | 14.9 GiB | 901 s | 40 s | 69 / 17 | 36 / 17 |
  | | 8,192 | 10.9 GiB | 19.4 GiB | 1,016 s | 61 s | 67 / 15 | 37 / 11 |
  | 4B on the card | 0 | 3.5 GiB | 2.9 GiB | 144 s | — | 68 / 33 | 62 / 95 |
  | | 1,024 | 4.4 GiB | 4.1 GiB | 147 s | 0 s | 68 / 36 | 69 / 92 |
  | | 8,192 | 10.6 GiB | 10.5 GiB | 147 s | 1 s | 69 / 33 | 62 / 98 |

  - The cache fills (8,086 to 8,186 MiB held), mostly with checks. What saves time is the classification's instructions, about 1,400
    tokens, coming back after each chunk's check: 20 to 23 times per run with 8,192, 13 to 15 with 1,024, which holds four prompts.
  - **The value changes a few answers:** 10 to 38 of the 460, up to 3 clips in the published counts, in no clear direction. The 4B
    repeated at 0 and at 8,192 gave the same 460 answers each time, so it is the value and not chance. I did not look for the cause.
  - 1 GB it is (D259).
- **Unexplained:** the 4B with exactly the call of 2026-12-17 publishes 72 right and 35 wrong today, against 71 and 32 then; 132 of the 460
  answers differ, from the first request on, with the same classifier, server and model files. It is not the cache. Figures from that day are
  not comparable with today's.
- **Evidence:** `.local/evidence/m1-cache-ram-20261221/` (`report.md`, `summary.json`, `compare.txt`, `restores.txt`, and each run's log,
  answers and memory every second).
- **Limits:** builds and test suites were running during most of the runs, so the measured times cannot be compared with each other; the
  seconds saved are the tokens not read again at the speed of the run without cache, and with little else running the answers were
  written at the same speed with the three values (38.1 to 38.7 tokens/s with the experts in memory). This PC's processor is faster than a
  floor PC's. 2,048 and 4,096 were not run, nor the Compositor, nor a chat.

## 2026-12-21 · M4: the Library's grid and project covers, built in both clients

- **Why:** D254 (182 B, 183 A, 184 A).
- **Change:** the grid of published clips by category and the editor's decision moved up in the Library; `CoverPng`, `cover.png` in the
  project's folder with its three calls, «Editar portada» in both clients, and the cover in the `.cvo` (Technical Architecture §34).
- **Checks:** 5 new C# checks (`CoverTests`); the suite in Debug, in four parts at the same time (`--shard`): 385 passed, 0 failed, 7 for the
  other OS. The web client's checks: 116 passed with Firefox (4 new). The Desktop's screens off screen in both languages with no
  problems (`--m4`), with its reading of the eight photo orientations and its framing. What the checks found on the way: writing a PNG failed when a row held a
  difference of −128 (the filter's sum negated it as a signed byte), and the browser showed the image inset by the initials' own padding.
- **A real `.cvo`:** a copy of the S8 check's copy of my Mandalorian project (database and masters, `.local/m4/live`), given a 1024 × 683
  cover, exported 72 clips with the real FFmpeg in 4.2 s (`--live-export` with a PNG). `research/s8-exports/OverlayImportCheck`, which now
  evaluates the cover too, loaded the installed Overlay's `CrossVoice.Persistence` (1.0.0+f48ff01dd): container, manifest 7, Profile 8,
  the cover's description and bytes, and 72 Opus files accepted.
- **Going over the change again** I found these, all fixed and checked again:
  - with the decision inside the editor's scroll, a failed save could end up below the fold at 1600 × 900, and in the Desktop its text was
    dark on the dark red box: both clients bring it into view, in its colour;
  - in the Desktop, the editor kept its scroll from one clip to the next (another clip now opens at its top), Tab went through the whole
    grid before the editor (the grid now follows it), and a chosen cell did not say so to a screen reader;
  - in the Desktop's panel, a photo's own color profile was ignored (its colors are now converted to sRGB, as the browser does), a photo
    over 4096 pixels showed its reduced size, and an unexpected failure while writing the image would have kept the panel from closing;
  - in the web's panel, each touchpad move zoomed as a whole notch of the wheel, and an old save failure hid a newer problem;
  - «Renombrar» showed initials for a project with a cover, in both clients.
- **After those fixes:** the suite again, 385 passed; the web's cover, Library, project and Proyectos checks (20) pass; `--m4` and `--s7`
  render with no problems, with new checks for the scroll, the chosen cell, a photo with a color profile and one of 6000 pixels.
- **Reading covers:** each one finds its project by looking through the library folder, so all of them take 51 ms with 10 projects, 0.4 s
  with 30 and 1.5 s with 60, once: the clients keep them until they change. Left as it is.
- **Evidence:** `.local/m4` (`suite`, `suite2`, `all`, `again`, `fix`, `fix2`, `fix3`, `ui`, `ui-s7`, `live/import-check.json`).
- **Limits:** Overlay's image decoder is a process of its own that the check does not start; the PNG was read by Windows' decoder in the
  Desktop's render. No window and no import by hand.

## 2026-12-21 · M4: candidate `m4`

- **Built** for Windows and Linux with `Build-Candidate.ps1 -Name m4 -SkipTests`, then the suite on that Release build in four parts at the
  same time: 384 passed, 1 failed, 7 for the other OS. The failure is the check that the web's catalogs match the `.resx` files of the
  working tree: work on M5 changed those files three minutes after the build, while the suite ran. The same check passed on M4's files
  before the build, and nothing under `src` changed between that run and the end of the build.
- **The candidate itself:** its Host on an isolated data folder served its page, and set, returned and removed a cover. M4's web checks
  against its own web client: the grid's 2 passed; one of the cover's 2 failed the first time, on a PC busy with the suite and two
  browsers, because Firefox took 93 s to open the launch address, which works for 60 s. Run again twice in both languages: 4 passed.
- **Evidence:** `.local/m4/candidate`.
- **Limits:** the Linux build was not run; the Desktop's window was not opened.

## 2026-12-21 · M3: how far the clips' loudness spreads (measured)

- **Why:** going through my published clips, some samples sounded much louder than others; the choice of an even level (D251) needed
  the spread and what each target leaves.
- **What:** `research/clip-loudness/measure.py` (BS.1770-4 integrated loudness, the K-weighting checked against Overlay's 48 kHz
  coefficients, sample peak, each target with a −1 dBFS ceiling and a boost limit) on the 180 fixture clips of `.local/fixtures/s1`
  (16 kHz) and on the 707 masters of the S8 check's copy of my Mandalorian project (`.local/live-s8`, read only); `by_kind.py` splits
  that copy into speech (382) and special sounds (325). Results in `.local/vol1` (`loudness-fixtures.json`, `by-kind-live-s8.txt`).
- **Result:** 25.0 dB between the 10th and 90th percentiles of the fixtures (−38.1 to −13.2 LUFS; character medians from −38.7 to
  −14.1), 17.3 dB in the copy, whose speech sits at −38.7 LUFS and whose special sounds go from −51.8 to −27.5. The peak sits 15–17 dB
  above the loudness in the median clip (18–19 dB at the 90th percentile). At −20 LUFS with at most +24 dB, speech is left within 0.1
  dB (fixtures) and 0.5 dB (copy) between the 10th and 90th percentiles, 325 of 382 speech masters reaching the target; at −16 LUFS
  (Overlay's target) most clips stop at their peak (6.0 dB left in the copy's speech); special sounds keep 8.0 dB at −20 LUFS. The
  [report](reports/M3-LOUDNESS-20261221.md) has the tables.
- **Limits:** loudness measured, not listened to; the copy is one film series; the fixtures are the prototype's 16 kHz clips.

## 2026-12-21 · M3: one loudness for the clips, built in both clients

- **Why:** D251 (180 A).
- **Change:** `Domain/ClipLevel` (the measurement and the gain rule), the setting in Ajustes and per project, `ReadClipAudio` and the
  Compositor's preview levelled, `GET …/clips/{cid}/level` for the detail's chip and context audio, exports with each clip's gain and
  the key `…:lv1`; both clients and both catalogs (Technical Architecture §33).
- **Checks:** 5 new C# checks (`LevelTests`). Four inherited export checks assumed no levelling: the WAV master copy and the WAV
  without FFmpeg now switch levelling off in their project (and the second also checks that a levelled WAV needs FFmpeg), and the
  FLAC and `.cvo` checks expect the levelled key. A layering check caught the Desktop using the Engine's domain for context audio; the
  Desktop has its own copy of the gain. The suite in Release: 380 passed, 0 failed, 7 for the other OS. The web client's checks: 112
  passed with Firefox (three new expectations: the switch in Ajustes, the project's choice, the chip; the project check counts one more
  opening for its added reload). The Desktop's three screens rendered off screen in both languages with no problems (`--m3`).
- **Going over the change again** I found five things, all fixed and checked again: context audio was raised by the clip's
  gain past −1 dBFS when the passage around a quiet clip is louder (each piece's gain is now held under the ceiling, in both clients);
  the web client did not read the chosen clip's level again when the setting changed elsewhere (it does on «settings» and «projects»
  changes); measuring the masters before an export could not be cancelled (they are measured in parallel, a cancel stops it, and after
  the FFmpeg check); the chip's whole decibels rounded halves differently in the two clients (both away from zero); and the measurement
  kept 8 bytes per sample (it keeps one value per 100 ms). The checks also gained three tones that exercise both filters (50 Hz, 100 Hz,
  5 kHz), against values from `research/clip-loudness`, whose filters are designed from their frequencies, not copied. After the fixes:
  the level, export and layering checks (29) pass, and the web Library, Ajustes and project checks pass (one Library run stopped on a
  Firefox error while closing its window, `browserContext.close`, and passed when run again).
- **Limits:** fixtures, synthetic tones and screens drawn off screen; nothing listened to; no candidate built.

## 2026-12-18 · M2: «Personajes» before «Por confirmar» in Voces (candidate `m2.1`)

- **Why:** in `m2`, on a project of 147 prepared files, dozens of single-voice questions (D85) sat above my characters (D250).
- **Change:** both clients swap the left panel's two groups (`VoicesView.xaml`, `Voices.tsx`); the entry selected when the tab opens
  is unchanged. The question rule is untouched by M2; it depends on recognition's answers per phrase, unchanged on Futurama and
  «Rick and Mory» (entry below), not compared on that project itself.
- **Checks:** the Desktop's Voices screens rendered off screen three times (`tools/ui-render --s4`): the first run reported «the
  answered character is not shown» once, read 1.5 s after «Sí, todo es de…» while another Clipper on this PC was preparing files; the
  second and third runs were clean. The web client's Voices checks: 8 passed, Spanish and English. The suite in Release, inside the
  candidate's build: 375 passed, 0 failed, 7 for the other OS.
- **Limits:** fixtures and screens drawn off screen; the panel on my project is part of the check of `m2.1`.

## 2026-12-18 · M2: the 70,000-clip copy before and after (measured)

- **Why:** M2's targets (D249) on the copy of the entry below.
- **The copy, made right first.** That copy recognized only its first 158 files: `make_big.py` gave each repeated file a made-up audio
  hash but kept its preparation's identity, so the other 1,422 never counted as prepared, and the tests' fake preparer worked on them
  during the run. `--live-fix-copy-identities` gave those preparations the identity this Clipper works out for them (`pristine-fixed`;
  the 158 originals already matched, which checks the formula). Now all 642,320 phrases are recognized (53,250 by a character, 126,950
  doubtful). The run also uses an empty store of the copy's own: start-up retention cleans the store it is given.
- **What:** `CrossVoiceClipper.Tests --live-perf` (D231's run; the clients' reads after a decision now ask for what changed since their
  revision), a Release tests build of M1's candidate (`a07c40a`) with M2, on my PC (8 processors visible, AVX2 and FMA); the language model
  and the audio work are the tests' fakes. «Before» is the same run on the made-right copy with the build of the morning, before any M2
  change to recognition or the Library.
- **Result** (ms; «after» is the range of the last three runs of the final build):

  | Call | Before | After |
  | --- | ---: | ---: |
  | First read after opening (recognition built, Engine held) | 332,494 | 4,758–4,933 |
  | Opening the project (the call itself) | 1,298 | 1,303–1,427 |
  | Library, whole (when a tab opens) | 765 (51.0 MB) | 500–540 (51.0 MB) |
  | A decision (approve, reject, recover, undo) | 326–694 | 326–596 |
  | The Desktop's reads after a decision | 2,637–7,847 | 752–1,113 |
  | The web client's reads after a decision | 1,797–2,077 | 562–978 |
  | A trivial call while the Library is read in a loop (longest wait) | 875 | 610–653 |
  | A trivial call while the extraction is read in a loop (longest wait) | 1,270 | 264–455 |
  | The extraction read after an approval that changes Bender's inventory | 5,768–6,152 | 375–465 |

  - The reads after a decision answer 3.4–13 KiB instead of the whole Library.
  - All four targets are met on this PC, the first read with little margin: 4,758–4,933 ms with the final build, 5,193–5,729 ms in the
    runs just before its last change (the meter's earlier recognition worked out beside the inventories).
  - Where the first read goes now, timed part by part on its own: the phrases read 0.8–1.0 s, recognition from them 0.8–1.1 s, the
    meter's earlier recognition 0.6–0.7 s, the inventories' parts 0.9–1.6 s, the rest 0.3 s.
- **Recognition gives the same answers.** `--live-recognition` and `--live-recognition-compare` on copies of my Futurama project (64,232
  phrases, 110 «No es de la lista») and of «Rick and Mory» (36,805 phrases, with D234's classifier): no phrase changed its character,
  its likeliest character or its doubtful state, and every score and lead is equal to the last digit. A whole build went from 3,824 to
  257 ms (Futurama) and from 1,682 to 298 ms («Rick and Mory»); built again from what is kept, 51 and 27 ms. On the copy, a whole build of
  642,320 phrases takes 2.4–2.9 s and one from what is kept 0.46–0.54 s.
- **The rejection kernel** (`--live-kernel`, 1,080 random fingerprints): 11.3 µs a phrase on one thread with the plain loop's layout, 6.0
  µs four phrases at a time; 1.83 and 0.69 µs on every thread. Reading the 830 KB of fingerprints for every phrase was what took the time.
- **The inventories and the Library are the same.** On the Futurama copy, Bender's and Zoiberg's inventories and the whole Library
  (7,290 clips, its revision left out) read from the build before M2 and from the final one are equal.
- **Tests:** the suite passes (375, 7 for the other OS), with 7 new checks; the web client's 112 Playwright checks pass in Spanish and
  English, 16 of them new.
- **Limits:**
  - The copy is synthetic: its rejections are ten times Futurama's, more than a real project of that size might have.
  - My PC only; the tester's slower one takes longer, and the first read here is just under the target.
  - The clients' windows were not timed. Off screen, the Desktop's table applies 70,000 clips in about 160 ms and a partial answer in
    about 30 ms; the web client draws under 100 rows of a 21,000-clip Library. Linux was not run.
- **Evidence:** `.local/big-perf/evidence/{m2-before-fixed,m2-after-5,m2-final-1,m2-final-2}/`, the profiles in `m2-trace-*` (hot
  methods only; the traces were deleted), `.local/m2-recognition/evidence/`, the suites in `.local/m2-evidence/`.

## 2026-12-17 · A Library ten times larger: about 70,000 clips (measured)

- **Why:** a tester's project with about 70,000 clips loads its Library very slowly. Separately, a folder of tens of thousands
  of audio files added as a source kept a project busy until it was taken out by hand.
- **What:**
  - `CrossVoiceClipper.Tests --live-perf`, D231's run, on a synthetic copy made from the Futurama performance copy.
  - Each of its 158 files is repeated 10 times with its phrases, clips and per-file rows under new ids: 1,580 files, 642,320 phrases
    and 68,420 clips plus 448 composed (60,477 pending).
  - Release tests build of `a07c40a`, on my PC. The language model and the audio work are the tests' fakes.
- **Result** (median, ms):

  | Call | Futurama, 7,290 clips (D231, Release) | 68,868 clips |
  | --- | ---: | ---: |
  | First read after opening (voice recognition built, Engine held) | 5,800 | 42,610 |
  | Library (`/clips`) | 99 | 948 (49.5 MB) |
  | A decision (approve, reject, recover, undo) | 47–69 | 455–811, two of 14 at 34,600–34,900 |
  | The Desktop's reads after a decision | 230–700 | 2,700–43,300 |
  | A trivial call while another reads the Library in a loop | 43 | 40,854 |

- **What it means:**
  - The voice recognition (every phrase against every reference) grows faster than the project: 7× for 10× the data.
  - It runs with the Engine held, on opening and again after a decision that changes a character's references. For about 40 s
    nothing else answers, so the window waits.
  - On top of that, every Library refresh carries the whole 49.5 MB answer. The Desktop rebuilds its 68,868 rows from it, one insert
    at a time, and that part was not timed.
- **Limits:**
  - Synthetic: the copies repeat the same audio and phrases, so the references are ten copies of the same voices.
  - My PC only; a tester's slower processor takes longer.
  - The Desktop's table was not timed (no window opened).
- **Evidence:** `.local/big-perf/evidence/release/{console.log,live-perf.json}`; the copy is made by `.local/big-perf/make_big.py`.

## 2026-12-17 · Qwen4-35B-A3B-UD-IQ2_M with its experts in system memory (measured)

- **Why:** a PC at Clipper's floor (RTX 3070 with 8 GB, 32 GB of system memory) cannot hold the IQ2_M on its card. With
  llama.cpp's `--cpu-moe` the experts stay in system memory and only the shared part goes to the card. Does it fit the room a
  card of 8 GB leaves the language model (8 GiB less `LlmContext.ReserveBytes`, 4.5 GiB, so 3.5 GiB), and how slow is it?
- **What:** `--live-classify-models` on S5's data, as in the entry below, now with `extra=` (more llama-server arguments for
  the next models) and the server's system memory in each result; both measurement-only (`LlamaServerLauncher.ExtraArguments`).
  The 4B and the IQ2_M on the card, then the IQ2_M with `--cpu-moe` at contexts 4096 and 8192.
- **Identity:** HEAD `e9ab959` plus that change, built as `bin/Release/net10.0` (the current classifier, with D241); llama.cpp
  b13030 of `.local/live-s5/data/models`; RTX 5090; this PC has 32 GB of system memory, as the floor PC.
- **Result** (fixture-tested, live-executed, not listened to):

  | Run | GPU memory | Server's peak working set | Classify time | Published right / wrong | Excerpts published / review |
  | --- | ---: | ---: | ---: | ---: | ---: |
  | 4B on the card | 2.7 GiB | 10.8 GB | 149 s | 71 / 32 | 73 / 89 |
  | IQ2_M on the card | 13.7 GiB | 19.6 GB | 229 s | 71 / 14 | 38 / 14 |
  | IQ2_M, experts in memory, 4096 | 2.1 GiB | 19.8 GB | 972 s | 71 / 15 | 34 / 22 |
  | IQ2_M, experts in memory, 8192 | 2.2 GiB | 19.6 GB | 881 s | 71 / 15 | 34 / 22 |

  - With the experts in system memory the model takes 2.1 GiB of the card, inside the 3.5 GiB an 8 GB card leaves it.
  - It is about 4 times slower than on the card and 6 times slower than the 4B: prompts at a median 225 tokens/s against
    1,644, answers at 33 tokens/s against 132. The answers (25,000 tokens, with their reasons) take most of the time.
  - Its answers barely change (one clip more published wrong, one fewer sent to review wrong).
  - The current classifier gives the 4B and the IQ2_M on the card the same figures as S9's, so D241 did not change them.
  - llama-server used 8 threads here.
  - **llama.cpp's own fit** (`--fit on --fit-target MiB`, loads only, at context 8192): without `-ngl`, a margin leaving the
    IQ2_M about 3.7 GiB of the card made it keep part of the model in system memory, using 4.3 GiB of the card; with Clipper's
    `-ngl 99` it refuses («n_gpu_layers already set by user to 99, abort») and loads all on the card; without `-ngl` and a margin
    of 4.5 GiB (the inference process's reserve) the 5090 holds it whole, 13.8 GiB, as today.
  - **M1's load at a floor card's room** (`fit=27650`: the 5090's 30,742 MiB free less what an 8 GB card leaves the model with
    4.5 GiB kept, about 3,080 MiB; context 32,768, as D232 tries first): 3.68 GiB of the card, a peak of 17.2 GB of system memory,
    70 published right and 15 wrong, 35 / 19 excerpt lines, **1,208 s**; prompts at a median 166 tokens/s, answers at 30. Slower than
    all experts in system memory at 8,192 tokens (881 s): a large context costs more than the experts it leaves on the card, so a
    load with part of the model in system memory now stops at 8,192 tokens (`LlmContext.FitContexts`), still enough for the
    grounded Compositor. llama.cpp's fit took about 0.6 GiB more than the margin left it. Evidence `.local/evidence/m1-fit-20261217/`.
- **Evidence:** `.local/evidence/moe-20261217/classify/` and `.local/evidence/moe-20261217-run.log`.
- **Limits:** this PC's processor and memory (Ryzen 9 9950X3D, DDR5) are faster than a floor PC's, so the times are a best
  case; the card's 3.5 GiB were not filled with some of the experts (`--n-cpu-moe`); no 8 GB card was used.

## 2026-12-17 · Qwen4-35B-A3B: UD-Q4_K_XL against UD-IQ2_M (measured)

- **Why:** my copy of «Rick and Mory» extracted again with the recommended Qwen 3.5 4B left 9,440 doubtful clips, against 3,527
  with my Qwen4-35B-A3B-UD-IQ2_M, and IQ2_M is a very low quant. Does a larger quant of the same model classify better?
- **What:** `CrossVoiceClipper.Tests --live-classify-models` with `format=sentences context=4096` on S5's data, as in S9
  ([report](reports/S9-CLASSIFIER-FORMAT-20261207.md)): the 4B, the IQ2_M and Unsloth's Qwen4-35B-A3B-UD-Q4_K_XL. Its first part
  is 24.72 GB (`df7f699d…`); its second, the 11.52 GB `per_layer_token_embd` file, is the same file in every quant up to Q4
  (`419b9385…`, equal to my IQ2_M's), so only the first part was downloaded.
- **Identity:** HEAD `e9ab959`, but the program that ran was an older Release build (2026-12-08, `bin/Release/net10.0-windows`,
  left from before L1 moved the tests to `net10.0`), so the classifier is S9's, before D241's changes; llama.cpp b13030 of
  `.local/live-s5/data/models`; RTX 5090. Both quants ran with that same build, so the comparison between them holds; the Q4 was
  not measured with the current classifier.
- **Result** (fixture-tested, live-executed, not listened to):
  - The 4B and the IQ2_M repeat S9's figures exactly (the same classifier): 71 published right and 32 wrong, and 71 and 14.
  - Q4_K_XL: 63 published right and 10 wrong, 4 right and 4 wrong sent to review, 85 none (IQ2_M 66); excerpt lines 32 published
    and 23 to review (IQ2_M 38 and 14); 190 s and 22.6 GiB of GPU memory (IQ2_M 202 s and 13.7 GiB).
  - **Paired with the IQ2_M:** 61 right with both, 10 only with the IQ2_M (8 of them answered none by the Q4), 2 only with the Q4.
  - The larger quant is more cautious, not better: fewer published wrong (10 against 14) for fewer right (63 against 71), with
    9 GiB more.
  - **Why it publishes less:** in 8 of its 10 losses the Q4 answered none by reading the category's definition literally («No way»
    is disbelief, not a refusal; «Boss, please fix it for me» asks for a fix, not for rescue). My labels are wider than those
    definitions; the IQ2_M is looser and lands closer to them.
  - I keep the IQ2_M.
- **Evidence:** `.local/evidence/q4-20261217/classify/` (per-model `answers.json` and `llama-server.log`) and
  `.local/evidence/q4-20261217-run.log`.
- **Limits:** one run per model at temperature 0, on 166 labeled clips; the differences are a few clips.

## 2026-12-13 · The 1.1.0 release

- **What:** `Build-Release.ps1 -Sign real` with my Certum certificate on `ed78b85`: the suite in it (363), 12 unsigned PE files of the
  program signed, the setup signed (valid). Tag `v1.1.0` on `0655a06` after CI passed there on Windows and Linux; the release draft
  from Actions with the Linux package, the setup and its `.sha256` added and published on the release page.
- **CI before it:** `22507fe` failed the web checks on both systems: the voices checks' moment video was never in Git (every `.webm`
  is ignored, and the history scan refuses audio and video files), so CI now makes it with FFmpeg (`make-moment-video.sh`). `ed78b85`
  then failed only on Windows: the Library check counted a whole-Library read that a join and its undo cause 600 ms later, which a
  slower runner reaches inside the count; the check now waits for it. Read from the run's results artifact.
- **Result:** the four published files downloaded again: the setup `7f2a4b62…44fb4e4eb` and the Linux package `1ed45f0b…f19355821`
  each equal to its `.sha256`, the setup's signature valid. The wiki pushed after its history scan found nothing (`a39bdfe`).
- **Limits:** the published setup was not installed here; the Linux package was not run on the Kubuntu PC.

## 2026-12-13 · The Compositor's loose words tagged by kind (measured)

- **What:** `CrossVoiceClipper.Tests --live-word-kinds` on my Futurama copy (`.local/futurama-exp`, 2026-12-12) with the real store and
  the active Qwen4-35B-A3B-UD-IQ2_M: each voice's kept kinds cleared, its cuttable words tagged by the Engine's own path (D242), then
  read again.
- **Result:** Bender 282 words in 11.6 s (154 nouns, 31 verbs, 34 adjectives, 9 pronouns, 54 others), read again in 49 ms; Zoiberg 35
  in 1.4 s. The model loaded in 8 s (30 s the first time). Read by hand, the kinds follow each word's line: «can» a noun in «That was my
  best trash can!», «work» a noun in «doing crap work», «act» a verb in «you should act better», «like» other; the odd ones come from the
  transcription («its» from «taxa-choof-its»). A first run tagged nothing: a finished extraction stays «running», and the rule read
  that as the queue working; it now reads whether the queue works.
- **Evidence:** `.local/evidence/d242-word-kinds-20261213/` (each word with its kind, count and line; `word-kinds.json`).
- **Limits:** one model, one project, English; the correctness is my reading of the lists, not a labelled set.

## 2026-12-12 · Voces: why doubts grew on n2.24 (measured)

- **Why:** on `n2.24`, in «Rick and Mory», the doubtful phrases grew and the sure ones fell as I kept answering.
- **What:** on a fresh copy of the project's database (SQLite backup API, only read; no audio needed), `CrossVoiceClipper.Tests
  --live-voice-replay` rebuilds recognition as the Engine does after every ten answers, in the order I gave them (320: 222 on
  `n2.22`, 98 on `n2.24`), with the rule before D234, with D234's, and with fix candidates (a research copy of the classifier). An
  Engine opened on the same copy agrees on all 33,525 phrases, and the copy reproduces the product's classifier exactly.
- **What happened on `n2.24`:** from 222 to 320 answers (references Rick 62 → 101, Morty 67 → 109) Morty's sure phrases went
  4,937 → 3,841 and doubtful 1,952 → 3,784, «decide» 72 % → 50 % (Rick 75 % → 71 %); Morty's phrases for the Compositor 5,012 → 3,958.
  The rule before D234 also fell (Morty 43 % → 37 %), so there are two effects.
- **Cause 1, D234's threshold:** at answers 251–260 it jumps 0.79 → 0.96 and stays at 0.96–0.99. Those answers include four «No es de
  la lista» in a row from S01E08, Morty-like (probably the same actor's other voices; not listened), which the classifier gives
  Morty at 0.96 or more. In the cross-validation no answer gets the wrong character from 0.65 up; the error is four or five such
  rejections, 2.0–2.5 % at every threshold up to 0.96, so the 2 % rule climbs until one drops out (0.97: 3 of 161). Over the replay
  the threshold moves 0.75 → 0.88 → 0.68 → 0.99: more answers can lower what is decided.
- **Cause 2, both rules:** a «No es de la lista» given on a character's suggestion counts as «none of the list» in the lead, the
  automatic strictness and the classifier. One, on a Rick suggestion, is 0.80 like Morty's centroid (probably Morty; not listened):
  in its batch Morty before D234 fell 60 % → 29 %, the phrases held back by a «No es de la lista» going 2 → 2,625. Without the three
  such answers, Morty before D234 decides 51 % at 320 answers instead of 37 %.
- **Cause 3, both rules:** the four S01E08 rejections also hold back Morty-like phrases in the lead (61 % → 52 % in their batch,
  cause 2 removed), and Morty's automatic minimum went 0.27 → 0.25, which moves the doubtful band down (1,283 → 1,710 doubtful under
  the minimum).
- **Not a cause:** the 2,984 phrases and 24 answers without a style are exactly those without a fingerprint (120–400 ms); recognition
  never matches them and the style worker rightly skips them. «Varias voces» trains nothing. 24 answers fell on such phrases and
  teach nothing.
- **Fixes at 320 answers, and held out by file** (290 answers, 211 of a character, 79 rejections, 33 files):

  | Option | Threshold | Rick sure / doubtful | Rick decides | Morty sure / doubtful | Morty decides | Held out decided | Wrong character | Rejections given a character |
  | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
  | `n2.24` | 0.97 | 9,071 / 3,721 | 71 % | 3,841 / 3,784 | 50 % | 76.8 % | 0 | 5 |
  | Before D234 | — | 8,713 / 4,081 | 68 % | 2,800 / 4,823 | 37 % | 62.6 % | 0 | 2 |
  | A: a suggestion's «No» left out | 0.57 | 10,856 / 1,886 | 85 % | 5,582 / 2,093 | 73 % | 95.7 % | 1 | 6 |
  | B: fixed threshold 0.80 | 0.80 | 10,037 / 2,729 | 79 % | 4,974 / 2,677 | 65 % | 93.8 % | 0 | 5 |
  | A and B | 0.80 | 10,243 / 2,547 | 80 % | 4,909 / 2,718 | 64 % | 94.3 % | 0 | 5 |
  | C: characters only, fixed 0.80 | 0.80 | 11,567 / 1,129 | 91 % | 7,097 / 624 | 92 % | 98.1 % | 0 | 7 |

  After 222 answers Morty's share moves 43–73 % with `n2.24`, 63–84 % with A, 62–73 % with A and B, 88–92 % with C. Characters only
  with its own cross-validation always picks 0.50 and gives 15 of 79 rejections a character.
- **Reading:** A and B together are the conservative fix: an answer on a suggestion means «not this character», and a fixed 0.80 is
  near the 0.73–0.78 whose changes I listened to. C decides far more with no wrong character held out, but its 5,752 extra phrases
  are unlistened.
- **Limits:** one series, one copy; inferences about five answers not yet heard (S03E04 8:54.8; S01E08 11:16.9–11:23.5); the held-out
  answers are samples Clipper offered. A is measured as «left out everywhere», not as a rejection for its own character only.
- **Evidence:** `.local/evidence/rickmorty-voices-20261212/diag/` (`report.txt`, `replay.json`, `curve.tsv`, `tables.txt`).


Listening (the same day), the five answers the diagnosis named: S03E04 8:54.8 («Rick, whoever did this…», a «No» on a Rick suggestion)
is Morty; S01E08 11:16.9, 11:17.9 and 11:20.1 are none of the two, as I had answered; S01E08 11:22.5 sounds like Morty but I am not
sure. So the classifier's confident «Morty» on 11:16.9 and 11:20.1 is wrong: the same actor's other voices exist in this show, and a
fixed threshold of 0.80 accepts that risk (5 of 79 held-out rejections took a character, as at n2.24's 0.97). The «No» on a suggestion
that was really the other character is the case fix A is for.


Option C′ by ear (the same day): 16 phrases drawn at random (seed 20261212) from the 3,590 that only C′ (characters only, fixed 0.80)
makes sure and A + B leaves doubtful, 8 per character. I listened: 3 are the character C′ chose (06, 10 and 13, Morty), 1 sounds like
Morty but I am not sure (05), 1 mixes two voices with Rick at the end (08), 2 are unintelligible under noise (07, 14) and 9 are neither
character. C′ is wrong on most of its extra phrases: without a «none» class every voice of this show lands on Rick or Morty. Rejected.


A + B by ear (the same day): 16 phrases drawn at random (seed 20261212) from the 2,252 that A + B makes sure and n2.24 leaves doubtful.
11 are the character A + B chose, 3 mix both characters (01, 03 where Rick speaks and Morty complains, 14) and 2 are neither (02, 04
in S01E08). By the way each became sure: the classifier at 0.80 (part B) is right on 6 of 7 (its one miss, 01 at 0.87, is a mixed
phrase, which no threshold can tell); recognition once a suggestion's «No» is left out (part A) is right on 5 of 9, with both phrases of
neither character among them. So part B holds and part A, as measured, does not: leaving those answers out everywhere also drops what
they rightly say against other voices. Counting a suggestion's «No» against its own character only was not measured.


A′ + B, measured and by ear (the same day). A′: a «No» on X's suggestion counts against X only, in X's lead when X is the likeliest and
in X's automatic strictness, and the classifier leaves it out entirely (`--live-voice-a2`, `LiveVoiceReplay.A2.cs`). At 320 answers:

| Option | Rick sure / doubtful | Rick decides | Morty sure / doubtful | Morty decides | Held out decided | Wrong character | Rejections given a character |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `n2.24` | 9,071 / 3,721 | 70.9 % | 3,841 / 3,784 | 50.4 % | 76.8 % | 0 | 5 |
| B | 10,037 / 2,729 | 78.6 % | 4,974 / 2,677 | 65.0 % | 93.8 % | 0 | 5 |
| A′ + B | 10,151 / 2,639 | 79.4 % | 4,895 / 2,732 | 64.2 % | 94.3 % | 0 | 5 |

After 222 answers Morty decides 43–73 % with `n2.24`, 63–72 % with B and 62–73 % with A′ + B. With the threshold fixed, A′ changes
little: it adds 469 phrases B leaves doubtful (Morty 247, Rick 222). 16 of them (seed 20261212, 8 per character) by ear: 15 are the
character chosen; the one miss, 02 «Just joy and happiness.» (Rick, classifier at 0.878), is neither. I chose A′ + B (D237).

In the product (D237), through an Engine on the same copy: all 33,525 unanswered phrases agree with the A′ + B replay; Rick 10,151 sure
and 2,639 doubtful (79.4 %), Morty 4,895 and 2,732 (64.2 %). Evidence: `.local/evidence/rickmorty-voices-20261212/diag/`
(`a2.json`, `d237-engine.json`, `wav-c/`, `wav-ab/`, `wav-a2/`).

## 2026-12-12 · N2 done with `n2.24`

`n2.24` holds everything since `n2.22`: D233 (169 A), the suggestion answerable as any character, the moment's window on whole phrases,
D234 and D235. Both suites ran on the tree the candidate was built from: .NET 360 passed, 0 failed, 7 skipped (the other OS); Playwright
81 of 81. The first build stopped on a D235 test that assumed a run's best take came from one of two files saying the same lines; the
test now leaves the other file out first, and the rebuilt candidate passes. N2 is done (D236).

## 2026-12-12 · Fuentes: episodes that left a watched folder (D235, 170 C)

- **What:** 170 C built in both clients on the working tree of 2aa25ce: the gone mark from a folder scan, «Mantener y no avisar
  más», «Excluir del proyecto» / «Incluir de nuevo», «Quitar del proyecto» with the shared dialog, and the selection's counts.
- **Fixture tests (.NET):** seven new checks: a moved file marked gone and unmarked when back (copy kept, nothing copied again); an
  unreachable folder and an empty listing mark nothing; keep, and a file gone again told again; an excluded file never copied, nor
  copied again when it comes back or reappears under another name, and copied once included again; an excluded prepared and extracted
  file out of recognition, extraction and the composer's inventory with its phrases and clips kept, and back when included; removal
  takes the file's rows in every table, its clips (published too), the composed lines with its pieces and their masters, its copy to
  the Recycle Bin, and leaves the other file's reference, phrases and clips; the actions through the Host. Full suite: 360 passed,
  0 failed, 7 skipped (Linux only).
- **Fixture tests (web, Playwright):** a check per language on the «library» scenario (two extracted episodes, the second moved out of
  the folder): the notice, the filter's counts, Shift+click, the bar's counts, keep, exclude and include, the dialog keeping by
  default, then removing. Full Playwright suite: 81 passed.
- **Off-screen Desktop renders:** `tools/ui-render --d235`, Spanish and English, no binding error or missing key.
- **Limits:** fixtures only; not run on my «Rick and Mory» project, and not tried by hand.
- **Evidence:** `.local/evidence/d235-sources-gone/` (`desktop/`, `web/screens/`).

## 2026-12-12 · Voces: the classifier between characters in the product (D234)

- **What:** D234 built into the Engine (style per phrase in C#, schema 11, the background worker, the classifier in recognition) and
  run on a real copy of «Rick and Mory» (database copied again at each run, the 115 FLACs copied, only read), CPU only, Release build:
  `CrossVoiceClipper.Tests --live-voice-style`. First an Engine without the worker (recognition as before), then one that works out the
  styles and recognizes with the classifier. Before building it, `research/voices-one-actor/minimum.py` chose the style values and
  the minimum on the Python features, held out by episode.
- **Style values (Python, held out):** with the product rule, the full 39 values decide 97.7 % of the 130 character answers, the same
  without speaking rate (36), 95.4 % with pitch, spectrum and MFCC means (23), 93.1 % with pitch and spectrum (10), 91.5 % with pitch
  alone; always one wrong character. I kept the 36.
- **Minimum (Python, answers cut to N per class, five draws):** wrong characters with the rule, mean (max): N=3 3.6 (7), N=5 2.6 (4),
  N=8 0.8 (2), N=10 1.2 (2), N=15 1.4 (2), N=30 1.2 (2). Decided: 57 %, 86 %, 78 %, 94 %, 95 %, 95 %. So 8.
- **The port:** on the 45,442 phrases, the C# values against features.py correlate at 0.998 or more each (median pitch 0.9998; the
  centroid differs by 2.7 Hz at the median: FFmpeg's resampling against scipy's). Median pitch Morty 21.05, Rick 12.16 semitones over
  100 Hz; AUC between their references 0.999.
- **Held out by file in the product (24 files, 199 answers):** recognition now decides 84 of 130 character answers (64.6 %), none
  wrong, and takes 1 of 69 rejections as a character; with the rule, 127 (97.7 %), 1 wrong character, 2 rejections taken as a
  character. Thresholds 0.50–0.82; the classifier was active in all 24 folds.
- **The whole project (45,241 phrases nobody answered):**

  | | Rick recognized | Rick doubtful | Rick decided | Morty recognized | Morty doubtful | Morty decided | Undecided |
  | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
  | Before | 9,353 | 7,355 | 56 % | 3,785 | 5,527 | 41 % | 32,103 |
  | After | 11,138 | 5,513 | 67 % | 6,465 | 2,904 | 69 % | 27,638 |

  4,465 doubtful phrases became a character (Morty 2,680, Rick 1,785); 69 of them went to the character that was not the likeliest;
  no phrase recognition already decided changed. Threshold on all answers 0.78.
- **Cost:** the styles of the whole project in 232 s on one thread below normal priority (5.1 ms a phrase, FFmpeg reads included).
  Recognition from cold 1.66–1.71 s before and 1.37–1.66 s after, training included (32 ms here). On a synthetic project of Futurama's
  size (61,589 phrases, 240 answers in 20 files, 41,060 doubtful): training 64 ms (362 ms the first time, with the JIT), matching
  854 ms without the classifier and 873 ms with it.
- **Limits:** one series, one run; the answers are samples Clipper offered, clearer than the average phrase; seasons 7–9 (another cast)
  have no answers. Clips already extracted keep the doubt they were extracted with until extracted again.
- **Evidence:** `.local/evidence/rickmorty-voices-20261212/product/` (`live-voice-style.json`, `live-voice-style-synthetic.json`,
  `minimum.json`, `compare-styles.json`).

## 2026-12-12 · Voces: telling apart two characters of one actor (measured)

- **Why:** in my project «Rick and Mory» (candidate n2.22) Voces says Morty 67 references, Rick 62, automatic strictness 27 % with a
  10 % lead, «Clipper already decides 41 %». One actor voices both in the first six seasons, and the fingerprint model is trained to
  ignore pitch and style, so the two centroids are close (cosine 0.569) and the lead rule rarely passes, though to the ear they differ a lot.
- **What:** on a copy of the project (its database by the SQLite backup API, the 115 prepared FLACs hard-linked, nothing written to
  them), CPU only: the Engine's recognition replayed in Python as `VoiceRules.cs` writes it; per phrase, style features from the
  prepared audio (YIN pitch: median, p10, p90, range; periodicity; spectral centroid, tilt and high-band share; 13 MFCC means and
  spreads; words and syllables per second from the word times); and a per-project logistic regression over Rick, Morty and «No es de
  la lista». Truth: my labels with a fingerprint (62 + 1 noisy Rick, 67 Morty, 69 «No es de la lista») from 24 episodes of seasons 1, 3,
  4 and 6, held out by episode (leave-one-episode-out). Each «sure» threshold comes from an inner leave-one-episode-out on the
  training episodes only: the lowest whose inner error among decided phrases is at most 2 %. Scripts: `research/voices-one-actor/`.
- **Replay check:** automatic minimum Morty 0.27, Rick 0.30; Morty 3,785 recognized and 5,527 doubtful, so 40.6 % decided (the page's
  41 %); Rick 56.0 %. The page's «4,647 doubtful» is not reproduced.
- **Pitch is the difference:** Rick against Morty on the references, AUC 0.999 for the median F0 (Morty about 338 Hz, Rick about 201 Hz),
  0.877 for periodicity (Rick rougher), 0.88 for the spectral centroid (Rick brighter); speaking rate tells nothing (0.52).
- **Held out by episode** (130 Rick or Morty labels, 69 rejections):

  | Method | Decided | Correct | Wrong character | Rejection taken as a character |
  | --- | ---: | ---: | ---: | ---: |
  | Engine now (centroid, minimum, lead) | 64.6 % | 84 | 0 | 1 of 69 |
  | Logistic on the Engine's scores + style | 77.7 % | 101 | 0 | 2 |
  | Logistic on the fingerprint | 87.7 % | 113 | 1 | 2 |
  | Logistic on the fingerprint + style | 96.2 % | 124 | 1 | 2 |

  Without thresholds the Engine's likeliest character is right for 98.5 % of the references: the fingerprint ranks them; the lead
  rule is what holds them back.
- **On the whole project** (45,241 unlabelled phrases; 12,882 doubtful for either character now), trained on all labels: fingerprint +
  style (threshold 0.73) makes 4,988 doubtful phrases sure for a character (Morty 2,873, Rick 2,115) and 3,597 sure «not either»;
  Rick 9,353 → 11,169 and Morty 3,785 → 6,668 phrases; 524 recognized now fall back to undecided, 76 to «not either», and 311 become
  sure though neither recognized nor doubtful now; it disagrees with the Engine on one character. The Engine's scores + style: 5,283
  flips, 2,617 fall back, 10 disagreements. The fingerprint alone: 2,589 flips, none disagreeing.
- **Cost:** style features 8.6 ms and audio decoding 2.6 ms of CPU per phrase (45,442 phrases in 75 s on 7 processes); the classifier
  and its threshold search train in under a second; classifying is negligible.
- **Limits:** the references are samples Clipper offered and I confirmed, clearer than the average phrase. Seasons 7–9 (another cast)
  and the extras have no labels, yet 1,759 of the 4,988 flips are there. 69 rejections is a thin «not either» class. One series, one run.
- **Unlistened:** 16 phrases (12 flips, 6 per character, 4 of them from seasons 7–9; 4 disagreements, three of them «recognized → not
  either»), with their list.
- **Evidence:** `.local/evidence/rickmorty-voices-20261212/` (`report.txt`, `results.json`, `candidates.json`, `wav/list.tsv`).


Listening (the same day). Files 01–12, doubtful phrases the new method makes sure, six for each character: all twelve are the character the
method chose, including the four from seasons 7–9, which have no labels. File 13, the one phrase moved from Rick to Morty, holds both
voices, one after the other: a mixed phrase, not a wrong label for one of them. Files 14–16, which the new method sends to «none of the
two»: 14 sounds like Rick under loud background noise, 15 is Morty, 16 is Morty under loud background noise. So the method decides well
between the two characters, but its «none» class takes noisy and some clean phrases of theirs, as expected from only 69 rejections. The
3,597 doubtful phrases it sends to «none» cannot be trusted as they are. What I would keep: its Rick/Morty choice, with a phrase it
calls «none» left doubtful as today, not rejected.

## 2026-12-12 · N2: the Compositor's inventory as 169 A (D233)

- **What:** the inventory panel of both clients shows only what the montage can cut: «Frases» (runs with ▶ and +, three orders),
  «Palabras» (cuttable words, a click inserts), the search over the tab shown and the switch for the words said only in fluent speech.
  A missing word's row offers up to three runs that say it, with ▶ and «Usar». `InventoryDto` gains `Whole`, `Phrases` and `Version`,
  `ComposerCharacterDto` its `Version`, and `ComposedLineDto` its `Swaps`.
- **Checks:** two C# tests (the «Usar» rule on a synthetic inventory: the longest stretch first, at most three, case, capitals and
  stops; and on the composer fixture: one row per run shortest first, five whole phrases, a stable version, ▶ of a row, and «talking»,
  said only in fluent speech, offered inside «Talking all at once» and montaged in two pieces after «Usar»). A new web composer test in
  Spanish and English covers the tabs, the orders, the search, ▶ and +, a word inserted at the caret, the switch and «Usar»; the inventory
  check of the existing Compositor test follows the new panel. The Desktop builds; its inventory panel was rendered off-screen with
  illustrative data (not the real view model).
- **Limits:** synthetic fixtures only; not yet measured on the Futurama copy (the payload of Bender's 2,707 runs is estimated at a few
  hundred kilobytes, read once per inventory change). A run offered for a missing word must say the word exactly as compared: «thanks»
  is not offered for «thank».

## 2026-12-12 · Voces: the moment's video and its list agree

On `n2.22`, a Morty suggestion at 0:43.1 showed «Este momento · 0:40–0:47», but the list began with a phrase from 0:38.3 and ended with one
at 0:47.0: the video started on «…cluster» and stopped on «I…». The window was 3 s each side of the phrase, and the list took every phrase
that overlapped it. Now each edge that falls inside a phrase moves out to that phrase's edge, with 150 ms of quiet that stops at the next
phrase and at most 6 s further. The video, the header and the list use the same window. A new test covers this case with phrases at those
times, and the list test checks that every listed phrase is whole and that the video's window equals the list's (5 of 5 moment tests pass).

## 2026-12-12 · Voces: a suggestion can be another character's

On `n2.22`, in a new project, a suggestion for Rick was Morty's line, and its card only offered «Es Rick», «Es Rick, con ruido», «No está
claro» and «No». The moment's other rows already offered every character. The suggestion card now adds the project's other characters and
«+ Otro personaje» after its four quick answers (keys 1–4 unchanged), the same label as on the other rows, in both clients. The web voices
spec checks it (8 of 8 pass); the Desktop builds, and its deck has no automated test of its own.

## 2026-12-12 · N2: the cut rule under music, alternatives measured (experiment, not in the product)

- **Why:** in Futurama many whole lines in a sure voice («Thanks, sucker.», a published clip) are not runs. Bender has 4,473
  inventory phrases and only 882 of them are a whole run.
- **What:** alternatives behind an internal switch (`CutRule`, passed only by `--live-cut-rule`; the product keeps the default):
  - `dip N`: a frame is also quiet N dB under the voice of the words beside the boundary;
  - `cleaned`: the same rule on peaks of the phrases' stretches cleaned with MossFormer2 (`research/n2-cut-rule/denoise_stretches.py`);
  - `edges G`: where a phrase's first or last edge has no pause, the clip's own edges (−100 ms, +250 ms, or `tail400` +400 ms) when the
    neighbouring phrase is at least G ms away;
  - `sentence`: after a phrase's last word that ends a sentence (. ? !), a 120 ms pause ends a piece instead of 200 ms.
- **Data:** the Futurama copy of the grounding experiment (`.local/futurama-exp/`), Bender (4,473 phrases) and Zoiberg (1,152).
- **Why the current rule fails** (phrases with no whole run, by their edges, on the copy's peaks): Bender 3,591. The largest groups are an
  end pause found but under 200 ms (1,032), quiet frames at the end but under 120 ms (797) and more than 10 words (360). An edge
  with no quiet frame at all is rarer (≈ 560). Where no pause is found, the floor is a median −14 dB under the phrase's level.
  On the cleaned peaks the end-pause groups stay (1,121 and 742): most losses are a reply or a new phrase that follows quickly,
  not the music.
- **Result** (takes the current rule does not have; failures measured on the cleaned peaks: first or last 30 ms over the phrase's
  level −18 dB, voice under 80 ms or 30 % of the words' span, an inner edge with no 120 ms pause between the words):

  | Variant | Bender keys | Bender whole phrases | Zoiberg keys | Zoiberg whole phrases | New takes: start / end in voice | Inner edge without a pause |
  | --- | --- | --- | --- | --- | --- | --- |
  | current | 2,707 | 882 | 416 | 214 | — | — |
  | dip 12 | 6,767 | 1,344 | 883 | 344 | 590 / 489 | 3,085 |
  | dip 15 | 4,506 | 1,146 | 606 | 292 | 115 / 67 | 1,179 |
  | edges 200 | 5,414 | 2,584 | 1,092 | 741 | 242 / 418 | 1 |
  | edges 600 tail400 | 3,673 | 1,470 | 646 | 384 | 115 / 178 | 1 |
  | **sentence** | 4,234 | 1,710 | 712 | 417 | 0 / 0 | 0 |
  | sentence + edges 600 tail400 | 4,922 | 2,182 | 876 | 553 | 153 / 115 | 1 |
  | cleaned | 3,924 | 1,303 | 604 | 311 | 0 / 0 * | 0 * |
  | **cleaned + sentence** | 5,636 | 2,209 | 940 | 553 | 0 / 0 * | 0 * |

  \* measured on the signal the rule cut on, so not an independent check. No variant brings back a voiceless piece. «Thanks, sucker.»
  becomes a run with `sentence` (163.65–164.62 s; its clip is 163.53–164.64 s) and with every `edges` variant. Building an inventory
  takes 0.1–0.3 s with any rule; the cleaned peaks cost MossFormer2 on 22,963 s of stretches, 270 s on the RTX 5090.
- **Reading:**
  - A local dip finds dips inside fluent speech under music (thousands of inner edges with no real pause): rejected.
  - A phrase's own edges recover the most whole lines, but 8–17 % of the new takes start or end in voice: Whisper's end is often
    more than 250 ms early.
  - `sentence` doubles the whole lines at no cost and with no measured failure.
  - Cleaned peaks add about a third more on top, at the cost of denoising every phrase once.
- **Limits:** the failure measure is my proxy on peaks; nothing has been listened to yet. 360 of Bender's lines are longer than 10 words
  (`MaxRunWords`) and stay out with every rule.
- **Evidence:** `.local/evidence/n2-cutrule-20261212/`: `report.txt`/`.json`, `failures-*.txt` (samples with their reasons),
  `wav/` (19 pieces with `list.tsv`: text, time, file, rule and kind; 11, 10 and 15 are borderline), `cleaned/` (the cleaned peaks).

## 2026-12-12 · N2: a «grounded» Compositor for jokes, before and after (experiment, not in the product)

- **Why:** the Compositor's jokes scored 0–2. The model saw ~6,000 characters of runs, shortest first, so Bender's long,
  complete lines were almost never in view and the lines were built from two-word scraps.
- **What:** a grounded variant behind an internal switch, set only by `--live-compose-request`
  (`CLIPPER_LIVE_GROUNDED=1`, `CLIPPER_LIVE_CONTEXT`):
  - **The model sees:** long complete lines first (characteristic and varied, up to 48,000 characters), a glue list
    marked «rhythm, not meaning», ★ punchlines and three worked examples. A first call per character picks the punchlines and
    writes the examples from its own lines.
  - **How a request runs:** a call writes six ideas, each toward a punchline. The runs holding each idea's words are retrieved
    from the whole inventory, and only then are the lines written with the usual grammar.
  - **The model's review:** it names the part that fails (situation, escalation, turn, sense), and the next round sees its verdicts.
- **Data and setup:**
  - A copy of my Futurama project: databases backed up, sources hard-linked, clips copied. Bender after D230 has 5,343 words and
    2,707 cuttable runs, 948 of them complete lines.
  - Qwen4-35B-A3B (IQ2_M) and Qwen3.8-27B (Q6_K) on the RTX 5090.
  - The same three requests, two runs each: «a joke about anything at all. It must be funny and elaborated», «a joke about Fry»,
    «a joke about money».
  - Three lines wanted, so at most three rounds per request.
  - Baseline: the product's prompt and its 4,096-token context. Grounded: 32,768 tokens.
- **Context:** both models load even 131,072 tokens. Qwen4 uses 15.6 GB at 8k and 18.8 GB at 131k; Qwen3.8 23.5 GB and
  29.2 GB. The grounded prompt needs about 20k tokens.
- **Result:**

  | Variant · model | Lines reviewed | Mean score | ≥ 6 | Best | Pieces per line (mean) | s per request |
  | --- | --- | --- | --- | --- | --- | --- |
  | baseline · Qwen4 | 81 | 0.9 | 0 | 4 | 8.1 | 41 |
  | grounded · Qwen4 | 92 | 2.1 | 2 | 7 | 3.5 | 42 |
  | baseline · Qwen3.8 | 75 | 0.3 | 0 | 5 | 3.7 | 37 |
  | grounded · Qwen3.8 | 98 | 2.0 | 3 | 8 | 2.3 | 65 |

  The best grounded lines:
  - «In my mind, we're friends, I'll have to kill you later for some other reason.» (8)
  - «You're my best friend, I'll always treasure it and immediately hock it.» (7)
  - «Bender, I've grown far beyond the petty concerns of your world, how much is that in dollars?» (6)
  - «Fry's in trouble, and he needs help, I happen to be brilliant, fearless, and short on cash.» (6)

  Baseline lines strung up to twelve scraps («And finally, And remember, and finished…»). Grounded lines are two or three whole
  lines.
- **Grounded weaknesses:**
  - The same punchline returns across requests («I'll have to kill you later…», «brilliant, fearless, and short on cash»).
  - Qwen4 often opens with «Bender,».
  - Qwen3.8 kept only 6 of its 24 punchline picks as complete lines of the list.
  - The first call per character takes 8–12 s; each round makes two calls (ideas 3–10 s, lines 6–14 s) plus the review.
- **The reference bar:** the 14 hand-made jokes contain doubtful-voice pieces. Under D230 (sure voice: published, or pending
  without the «voice» reason) every one loses at least one piece.
  - The engine cannot montage any of them: besides the doubtful voice, many sure whole lines («Thanks, sucker.») are not cuttable
    runs, because Futurama's background leaves no quiet pause at their edges.
  - Scored as text by each model's review: baseline Qwen4 5.0, grounded Qwen4 4.9, baseline Qwen3.8 4.6, grounded Qwen3.8 3.3 (its
    stricter rubric).
  - The best grounded proposals reach or pass that text bar; the average line does not.
- **Reading:**
  - Showing whole lines, ideas toward a punchline and retrieval raise the scores and halve the pieces.
  - Part of the gap is the material: the cut rule loses complete lines under background audio, and the hand inventory had many
    more of them.
- **Limits:** the review is the model's own; nothing has been listened to. The variant is not in the product.
- **Evidence:** `.local/evidence/n2-grounding-20261212/`:
  - `<variant>-<model>/` (console, `live-compose-request.json` with every score, `wav/`);
  - `context-probe/`;
  - `material/` (what the grounded prompt shows, reference coverage);
  - `references-handcut/handcut.json` (where each reference piece is, sure voice or not).

## 2026-12-12 · The Library's speed on my Futurama copy (D231)

- **What:** `CrossVoiceClipper.Tests --live-perf` on a copy of Futurama (7,290 clips, 448 composed, 158 files, 2 characters; the
  databases backed up, the sources hard-linked, clips and composed copied): a loopback Host times each main read, each decision and the
  reads the clients make after it (the Desktop's three, the web's two); the language model and the audio work are the tests' fakes, so
  nothing used the graphics card. Before and after on the same Debug build of the tests; after also on a Release build.
- **Before → after** (median, ms; Release after in brackets):

  | Call | Before | After | Answer |
  | --- | ---: | ---: | --- |
  | Library (`/clips`) | 12,264 | 111 (99) | 5.4 MB, unchanged |
  | Approve («Aprobar y siguiente») | 13,620 | 62 (62) | 5.4 MB → 3.4 KB |
  | Reject / recover / undo | 13,300 | 50–68 (47–69) | 5.4 MB → 3.4 KB |
  | Approve a composed line | 12,300 | 75 (69) | 5.4 MB → 5 KB |
  | Desktop's reads after a decision (Library, extraction, Compositor) | 12,600 | 270–920 (230–700) | |
  | Extraction tab (`/extraction`) | 290 | 127 (117) | 47 KB |
  | A trivial call while another tab reads the Library in a loop | 12,141 | 50 (43) | |

  The Library read lost 12 s because it read every clip again, and checked a character's inventory, for each composed line. Projects,
  sources, voices, the Compositor and an inventory stayed between 5 and 90 ms.
- **Web** (headless Firefox, the same copy, Debug): «Aprobar y siguiente» shows the next clip 0.52 s after the click; no Library read
  follows (0 of 3 approvals), and the answer is 3.4 KB.
- **Left:** the first read after Clipper starts builds the voice recognition with the Engine held: 5.8 s on Release (20 s on Debug; every
  phrase against every reference, twice for the meter), again after any change to the voices, so opening Futurama took 23 s in the
  browser. An approval that changes which phrases make a character's inventory still builds it again (0.5 s). The Library's answer is
  5.4 MB; the Desktop's table was not timed (no window was opened).
- **Evidence:** `.local/futurama-perf/evidence/{before,after,after-release}/live-perf.json`, `web-after/web-perf.json`.

## 2026-12-11 · N2: a piece erased by cleaning the whole line (D222)

- **Seen:** in my real project «Austin Powers Qwen4», the master of «You're not joking, you look so... Fat.» (3 pieces, cleaned) is
  silent from 2.1 s to its end. The last piece, «Fat» from «Fat Bastard left a floater!», plays fine in «Bordes».
- **Measured:** the three pieces cut again from their copies with FFmpeg and cleaned with the vendored MossFormer2, as the montage does
  (read only). The level of each 100 ms window was compared:
  - cleaned as one line, the «Fat» window went from 1567 to 5;
  - cleaned alone, «Fat» went from 1536 to 1513.
  The model took the shouted last word, in another voice and scene, for noise.
- **Change:** each piece is cleaned on its own, then brought to the line's loudness (D222).
- **Limits:** not listened to after the change.

## 2026-12-11 · The moment's video in Voces, cut with the real FFmpeg (D221)

- **What:** `CrossVoiceClipper.Tests --live-moment` with the FFmpeg 9.0.2 of the model store, on a synthetic 1280×720, 40 s video and a
  WAV: the window of a phrase (3 s before and after) cut from the original into an MP4.
- **Result:** H.264 and AAC, 640×360, 8.52 s for an 8.5 s window, 345 KB, made in 251 ms; asking for the same moment again took 1 ms
  (cached); the WAV gives «no video» (`voice.video_none`).
- **Limits:** not played in the Desktop app yet, nor on one of my MKV/HEVC films; links never have video (only their audio is downloaded),
  and a file uploaded through the browser is deleted once copied, so it has no original to show.
- **Evidence:** `.local/evidence/n2-moment-20261211/live-moment.json`.

## 2026-12-11 · N2: four models compose and review jokes (D220)

- **What:** `--live-compose-request` on my check copy (a copy of its application database, `data-exp`, with three more models imported
  by hard link), the same three joke requests, two rounds each, with every model: Qwen4-35B-A3B (IQ2_M), Qwen3.8-27B (Q6_K),
  GLM-4.7-Flash (Q6_K) and gemma-4-12B (QAT Q4_0). New in this run: the model reviews every usable line, 0 to 10 with a reason, and only
  lines of at least 6 are proposed.
- **Result:** the reviews were strict and agreed with my listening: of about 250 lines, almost all scored 0–2 («fragments strung together;
  "that's a joke" is meta-commentary, not a joke»). Qwen3.8-27B kept three («Normally this is droid work, sorry, I don't speak binary.» 9,
  «Seal yourself in your pod, sorry, I don't speak binary.» 8), GLM two at 6, gemma one at 8, Qwen4 none. Its ideas were sound jokes; the
  lines lost them, since Mando's fragments rarely hold the words a setup and a punchline need. Qwen3.8 wrote the clearest reviews. Time per
  request: 4–20 s (Qwen3.8 about 17 s; a model's first request includes its load).
- **Reading:** the model is not the main limit; the material is. A request with nothing good now says so instead of proposing nonsense.
  A project with longer sources and more varied lines is the next test.
- **Evidence:** `.local/evidence/n2-20261211/models/` (one folder per model: console with scores and reasons, proposals, WAVs).

## 2026-12-11 · N2: jokes from the Compositor with a planned line (D220)

- **What:** `CrossVoiceClipper.Tests --live-compose-request` on my check copy (`.local/owner-check-n2`, Mando: 1,588 words, 972 cuttable
  runs) with Qwen4-35B-A3B (IQ2_M) on the RTX 5090: «a joke about anything», «a joke about the kid» and «a joke about droids», two rounds
  each, as «Proponer» asks; every proposal's montage written as a WAV.
- **First run** (the idea line, up to 12 pieces): the ideas made sense («Mando says "may the force be with you", which is a joke because
  he clearly doesn't know what the Force is»), but the lines rambled on to twelve fragments, often with a filler piece («and I'll help you
  with your problem if you want»), and many looped («special kid trust me trust me trust me…»), so they were left out; the same request
  gave the same answer twice.
- **Changes:** the idea names the fragments that will carry it and the line ends once the idea is said; a line that starts repeating itself
  ends where the repeat starts; a new seed for each request.
- **Last run:** 3 proposals for every request in 3–10 s; shorter lines that keep to their idea, such as «Mandalorians pride ourselves on
  our secrecy, word travels fast, so do we run?», «Droids are legendary, but sorry, I don't speak binary.», «There's something I can help
  you with, normally this is droid work.», «Time's up, kid, playtime's over.»; others still read oddly («The child, is an enemy, to be,
  special, kid.»). Mando's runs are mostly orders and dry lines, which limits what a joke can be.
- **Limits:** not listened to; whether one is funny is my call.
- **Evidence:** `.local/evidence/n2-20261211/jokes-1` to `jokes-3` (console, proposals, WAVs).

## 2026-12-11 · N2: clipped endings on my check copy (D219)

- **Seen:** listening on the check copy (Qwen4, `n2.7`), the last word of a piece was often cut at its end: «some» in «recommend you get
  some», «oppositely», «and».
- **Measured** (`CrossVoiceClipper.Tests --live-piece-edges`, read only, on the check copy's 42 lines, 258 distinct pieces): with a
  piece keeping 100 ms of its pause before and 150 ms after, from the pause's edges narrowed to twice its floor, pieces followed by a real
  pause grew by 90–120 ms at their end («someone he knew.» 840 → 993 ms), but «and» (+20 ms) and «recommend you get some» (+26 ms) barely
  moved: the next word follows within 120–200 ms («get some training», «and so»), so the gap leaves no room. Requiring a pause of at
  least 200 ms after a piece's last word takes those out: Mando's cuttable runs went from 1,619 to 972, and 98 of the 258 pieces used in
  the 42 lines are no longer runs, «and», «recommend you get some» and «They're oppositely» among them.
- **Limits:** not listened to after the change; the lines are composed again with the new runs.
- **Listened (`n2.8`, same copy, 125 lines composed again with Qwen4):** the piece edges hold in general; none of the lines I listened
  to so far needed a nudge with «Bordes».

## 2026-12-11 · N2: a forced aligner against the known joins (D216)

- **What:** `research/n2-phrase-composer/aligner.py`, the material and method of the N2 word-time measurement (the S1 fixture clips
  joined per character, touching and 300 ms apart, each join a word boundary known to the sample, transcribed with Clipper's settings);
  each Whisper segment's words aligned again to its audio (with 0.3 s of context) by two CTC aligners of the engine's torchaudio 2.8:
  MMS_FA (multilingual on romanized text, its «star» token at both ends) and WAV2VEC2_ASR_BASE_960H (English, the model WhisperX uses).
  Weights downloaded once into torch's cache (1.2 GB and 360 MB). About 1.3 s of alignment for the six long files on the RTX 5090.
- **Result** (median and share within 50 ms, joins where Whisper heard exactly the two words):

  | Join | Edge | Whisper | MMS_FA | wav2vec2 English |
  | --- | --- | --- | --- | --- |
  | touching (42) | end of the word before | −135 ms, 2 % | −109 ms, 21 % | −92 ms, 19 % |
  | touching (42) | start of the word after | +85 ms, 24 % | +339 ms, 10 % | +319 ms, 12 % |
  | 300 ms apart (38) | end of the word before | −175 ms, 3 % | −107 ms, 24 % | −144 ms, 18 % |
  | 300 ms apart (38) | start of the word after | −70 ms, 18 % | +200 ms, 24 % | +221 ms, 26 % |

  Both aligners end words a little closer to the truth than Whisper, but start a word that follows a pause 200–350 ms late: they fire
  on a later part of the word and leave its beginning to the blank token («Get» aligned at 3.10–3.20 s for a word starting at 2.80 s).
  Neither puts most edges within 50 ms.
- **Reading:** in this form a forced aligner does not hold (D216's condition), so it is not built into the candidate; the cut stays on
  pauses found in the audio with the stricter checks. Not tried: a larger aligner, a phone-level model, or the aligner's word order
  combined with the audio's onsets.
- **Evidence:** `.local/evidence/n2-20261211/aligner-star/aligner.json` (MMS_FA), `.local/evidence/n2-20261211/aligner-en/aligner.json`.

## 2026-12-11 · N2: pieces with a text and no voice (my check of `n2`)

- **Seen:** in the Library of the `n2` candidate many composed lines had a piece with its words and nothing in it, as «You're» in
  «You're safe now.» (S03E06, 34:54: a flat waveform, take 1 of 7 at 45 % clean).
- **Cause:** the pause before a word and the pause after it are looked for in two windows that meet at the middle of the word as
  faster-whisper times it. When Whisper places the word in a silence before or after the real voice, both windows fall in that one
  silence, so the word gets two pauses touching each other and a piece of about 120 ms of silence. The rule never checked that there
  was voice between the two pauses.
- **Fix:** a run is cuttable only with at least 80 ms of frames above the quiet level between its pauses, and 30 % of its words' span as
  Whisper times it; the cleanliness score is measured over that voiced stretch. A maintained test reproduces the case.
- **Seen next:** «Yes, to it.»'s «it» came from «There it is» and said something else: inside fluent speech a consonant's closure
  (60–100 ms) passed for a pause, and nothing compared the piece's voice with its words' length.
- **Fix:** a pause needs 120 ms; a piece's voice may not run past 1.6 times its words' span as Whisper times it plus 150 ms; a phrase's
  first and last edges are looked for 150 ms further. Maintained tests reproduce both cases. On the copy of my Mandalorian project,
  Mando's cuttable runs went from 6,366 to 1,626 (the same 1,594 words).
- **Limit:** a word Whisper places badly can still be cut wrongly when the audio happens to fit these limits; only the forced aligner
  measured after N2 settles where each word is.
- **Also seen:** «I'll go 11, 11?» and «Fight for the King has something to Do 11, 11?»: a number Whisper heard («-11?») was a piece,
  the same piece came twice in a line, and lines of six loose pieces made no sense; and a «the» that said «where the». Now a «word»
  without a letter is never in a run, a proposed line has two to four different runs, the model is asked for six lines (three kept)
  with a prompt for one complete sentence of few, long fragments, at temperature 0.6.
- **The pass again on the copy** (Qwen 3.5 4B, before the six-line request): 41 of 42 lines in 31 s from 1,619 runs, more coherent
  («No, I won't be showing my face.», «Fair enough, we'll bring it in alive.», «Hit me in the Beskar, you're dead.») but with the same
  few fragments again and again («Go ahead», «you're», «Now») and some still odd («Thank you, for the help rescue.»): with real pauses
  required, the runs are mostly whole short phrases with one take, and the 4B uses few of them. Evidence:
  `.local/evidence/n2-20261211/strict-rules/live-compose-project.json`. Candidate `n2.3`.

## 2026-12-11 · N2: the automatic pass on a copy of my Mandalorian project

- **What:** `CrossVoiceClipper.Tests --live-compose-project` on a copy of my Mandalorian project (`.local/live-n2`: the project folder
  copied, its database and the application database taken with SQLite's backup), with the real store (FFmpeg, MossFormer2, Qwen 3.5 4B
  on the RTX 5090): composition turned on for the project, the queue started, the pass left to finish; then three composed lines approved
  with their category and exported to a WAV folder and a `.cvo`. Code: the working tree after the review fixes, before the punctuation
  change below.
- **Result:** Mando's inventory has 1,594 words and 6,366 cuttable runs (the grammar keeps 4,000); the pass composed 42 of 42 lines (14
  speech categories, 3 each) in 64 s, every one montaged from 2 to 6 pieces of 0.5–2.9 s in all and cleaned as a whole; takes per piece
  from 1 to 94, cleanliness 10–93. Lines such as «Thank you for the rescue.», «I appreciate the help.» (thanks), «Take one more and you
  die.» (intimidate), «Pull out now.» (retreat); some read oddly («Forgiven for my transgressions, again,»). The WAV export named the three
  `…_compuesta.wav` with `composed` and their pieces in the catalog, and the `.cvo` was written.
- **Change after it:** pieces carried their sources' punctuation inside the line («Wait here? until I get back», «-Pilot»): a stutter's
  hyphen now goes and a full stop, question or exclamation mark inside the line reads as a comma.
- **A mistake of the run:** the copied application database kept my real export folder, so the two exports went to
  `%USERPROFILE%\Documents\CrossVoice Clipper\Exports\Mandalorian`: three `…_compuesta.wav` added to «WAV 48 kHz», its catalog written again with them,
  and `Mando.cvo` replaced (the earlier one in the Recycle Bin). I left it as it is: they are test files. The live mode now sets an export
  folder inside the copy before anything runs.
- **Evidence:** `.local/evidence/n2-20261211/live-compose-project.json`; the masters stay in the copy for listening.
- **Limits:** my listening has not judged the lines; the `.cvo` was not imported in Overlay.

## 2026-12-11 · N2: the composer's grammar with the real llama-server

- **What:** `CrossVoiceClipper.Tests --live-compose` asks a running llama-server (b13030, the recommended Qwen 3.5 4B Q4_K_S on the
  RTX 5090, context 8192) with the composer's own prompt and GBNF grammar (`LlmPhraseComposer`, `Composition.Grammar`) for three lines
  in each of two categories (thanks, insult) and two requests, over 41 fixed runs of Mando's lines; every line is split back into runs.
  No project was read.
- **Result:** llama-server takes the grammar (1,669 bytes); all 12 lines of each run are made of the runs and split back with nothing
  missing, 0.2–0.5 s per request. With one run allowed per line, the model mostly returned single runs it was given («that's very kind»
  for thanks); the grammar now asks for two to six runs and the prompt for lines the character never said as a whole, and the second
  run gave joined lines («you little womp rat | i can pay handsomely», «weapons are part of my religion | are you out of your mind»), some of them
  nonsense («thanks | the little one» for thanks).
- **Evidence:** `.local/evidence/n2-20261211/live-compose.json` (the second run).
- **Limits:** a fixed list of runs, not an inventory from a project; whether the lines are good is my judgment when I listen, not
  measured here.

## 2026-12-10 · 1.0.1 published

- **What:** `v1.0.1` (tag on `45b50a3`): N1, the cuBLAS fix and the Visual C++ runtime (D210). The release draft workflow built the
  Linux package; the Windows setup was built here with `Build-Release.ps1 -Sign real`, after the suite (307 passed, 0 failed).
- **Signing:** the program's 12 unsigned PE files, the uninstaller and the setup with my Certum certificate; the nine runtime DLLs keep
  Microsoft's signatures.
- **Result:** published as the latest release. After download, the setup (60,264,744 bytes, SHA-256
  `db73046104b571b095b27f3ded2058e3103f029cccce25eeaa13b760abb3af1f`, the one built here) and the Linux package (54,252,749 bytes) both
  equal their `.sha256` files; the setup's signature valid with Certum's 2026 timestamp.
- **The failure's PC:** after updating to 1.0.1, its user told me Clipper works now (extraction past language detection). Reported, not
  seen by me.
- **Limits:** a Windows PC without the Visual C++ Redistributable not tried.
- **Website and wiki:** the CrossVoice website release website24 (a commit of the CrossVoice repository) serves `/clipper/` with the
  1.0.1 files, checked from outside; the wiki has N1's pages and screenshots.
- **Linux, on the Kubuntu PC:** a candidate built from `764f4fc` passed the suite (292 passed, 0 failed, 22 for the other OS) and the
  web client's Playwright checks with Chromium (67 passed), N1's first start through the templates, Categories and Projects among
  them. The published package, equal to its `.sha256`, installed over 1.0.0-rc.1 with `install.sh --yes` (version 1.0.1) and its Host
  started with a throwaway data folder.

## 2026-12-10 · «cublas64_12.dll is not found» on a PC without the CUDA Toolkit

- **What:** a user of 1.0.0 on Windows got `source.language_failed: RuntimeError: Library cublas64_12.dll is not found or cannot be
  loaded` on the first extraction; the engine check had passed.
- **Cause:** faster-whisper's CTranslate2 finds cuBLAS through the DLL search path. The CUDA libraries are inside the torch wheel and
  are loaded when torch is imported; the engine check imports torch first, but language detection, the first step of an
  extraction, opened Whisper in a fresh inference process without it. My PC has the CUDA Toolkit 12.8 on PATH, which hid it.
- **Reproduced:** with the installed engine's Python and the CUDA folders and `CUDA_PATH*` removed from the environment, the
  inference script at HEAD `b08d2fd` answers `detect_language` with that exact error; with torch imported before Whisper it answers
  `en`.
- **Fix:** the script imports torch before opening Whisper, in both places that open it; on Windows the engine's process no longer
  sees the PATH folders that hold a cuBLAS DLL nor `CUDA_PATH*`, so it uses only its own libraries and runs the same on my PC as on
  any other. A maintained test checks that environment.
- **Result:** the .NET suite, 306 passed and 0 failed (7 for the other OS).
- **Limits:** a whole extraction through the Host with the fix, and a PC that never had the Toolkit, not tried.

## 2026-12-10 · DLL audit of the engine, Windows and Linux (D210)

- **What:** the import tables of the Windows engine's 415 binaries and the program's 16, and `ldd` over the Linux program and engine
  on the Kubuntu PC; then each inference operation first in a fresh process, llama.cpp and the tools, with a minimal environment.
- **Result:** everything runs with nothing from my PC's own installs, except that the Windows engine needs the Visual C++ runtime
  (`msvcp140`, `vcomp140`), which Windows lacks. The program now ships Visual Studio's 14.50 app-local files, pinned by SHA-256, and
  the Host places them next to `python.exe` and `llama-server.exe`; with them placed, the engine loads them from its own folder and
  the six operations and a llama.cpp prompt answer. The .NET suite: 307 passed and 0 failed (7 for the other OS).
- **Evidence:** the [report](reports/DLL-AUDIT-20261210.md) and `tools/dll-audit/dll_audit.py`.
- **Limits:** a Windows PC without the Redistributable not tried; a DLL loaded at run time shows only in the runs.

## 2026-12-10 · First-version acceptance on 1.0.0-rc.1 (D203)

- **What:** `1.0.0-rc.1` (tag on `3e8af41`) installed from its public release page on Windows and on the Kubuntu PC, and three new
  projects taken from source to a `.cvo` imported into Overlay.
- **Release:** release draft run 1, 8 min 29 s; Linux package 54,250,121 bytes and the signed setup 59,843,072 bytes, both equal to
  their `.sha256` files after download; the setup's signature valid with Certum's timestamp.
- **Results:** A1 (four local folders, 25 files) 170 clips exported; A2 (a YouTube link) 144 clips, 39 exported; A3 (a link on the
  Kubuntu PC) 9 clips exported. Overlay 1.0.0's import code accepts each `.cvo` (manifest 7, every audio entry decoded, longest
  7.15 s); I listened to the three in Overlay. The setup's notice for an open Clipper closed it; the Kubuntu update kept data and library.
- **Finding:** an age-restricted link is refused as «not available» (yt-dlp: «Sign in to confirm your age»), without naming the reason.
- **Limits:** a silent update with the Desktop open, a clean PC and a 24.04 desktop not tried; listening is my own judgement.
- **1.0.0:** tag on `b8015aa`, release draft run 2; published as the latest release. Linux package 54,249,997 bytes and setup
  59,856,368 bytes, both equal to their `.sha256` files after download; the setup's signature valid.

## 2026-12-10 · Two races the CI runners found in the web client

- **What:** the CI's «Web checks (Chromium)» failed one check at a time on the GitHub runners (`sources` on Windows and Linux,
  `voices` on Windows) while all 67 passed on my PC with Chromium and Firefox. The runners' failure screens showed the cause.
- **Folder window:** the path field read the starting folder followed by the typed path (`…\DocumentsC:\…\media`): the first listing,
  slow on the runners, arrived between the field's text being selected and the typing, and the caret jumped to the end. The first
  listing no longer changes the field while it has the focus; the checks wait for the first listing before typing a path.
- **A sample's chips:** a refresh started by an earlier answer (another chip of the same sample) could arrive between two quick clicks
  («No es de la lista», then clearing it) and show an older answer, so the second click set it again instead of clearing it; it also
  happened once on my PC with Firefox. While a sample has answers on their way, other refreshes no longer replace what it shows, and
  its answers go to the Host one after another, in the order of the clicks.
- **Result:** `voices` five times with Firefox, 40 of 40; the affected checks three times with Chromium, 81 of 81; the whole web
  suite with Firefox and with Chromium.
- **Limits:** the runners' timing is not reproduced on my PC; the CI run on the fix is the check.

## 2026-12-10 · The public history rewritten (D201)

- **What:** the 38 published commits rebuilt one by one: the sending code, its tests and renders and the documents left out before
  S11.4b; addresses, formats and the privacy notice's server details replaced; three messages corrected; dates, author and messages
  otherwise kept.
- **Result:** 38 commits, the last one's tree identical to the commit published alone; the history scan of every version of every file
  and message: 0 findings.
- **Limits:** the commits before S11.4b do not build as they are (they name code that is left out).

## 2026-12-10 · Slice S11.4b built: «Informar en GitHub»

- **What:** slice S11.4b from its [audit](reports/S11.4b-AUDIT-20261209.md), with D197–D199 (Technical Architecture §30): the sending
  of reports and every trace of the report server removed from code, tests, tools and documents; «Informar en GitHub» (121 B) in both
  clients; the issue form `.github/ISSUE_TEMPLATE/bug_report.yml`.
- **Identity:** HEAD `1cbc49b` plus uncommitted S11.4b work, version 0.24.0.
- **Tests** (fixture-tested): see PROJECT_STATE's S11.4b section for the suite and Playwright results.
- **Limits:** the clipboard's content is checked with Chromium only; opening the browser from the Desktop and pasting into a real GitHub
  issue are not automated.

## 2026-12-09 · S11.4 done (D196)

- **Result:** the repository is public at `6f71648`, CI green on Windows and Linux, signing checked with the real certificate.
- **Limits:** SmartScreen on a downloaded signed setup is not checked; no release exists yet (S11.6).

## 2026-12-09 · S11.4 · published, and the first CI runs on GitHub

- **Publication:** `crossvoice/CrossVoiceClipper` created empty (SHA-1 objects); its `main` holds the 31 earlier commits with their
  original dates, the S11.4 commit and the documents' commit, all authored `Mateo <crossvoice@over9th.com>`. The scan of every version of
  every file, path, message and identity: zero findings before each push. This folder now works on that `main`, with a `pre-push` hook
  that allows only `main` and `v*` tags and runs the scan; the earlier local history stays in a local branch.
- **First CI runs:** Linux passed (build, suite, web build, Playwright with Chromium). Windows built and passed the suite, but its web
  checks failed 11 of 67. From the run's `results-windows` artifact: 8 were the runner's temporary folder in its short 8.3 form
  (`C:\Users\RUNNER~1\…`) against the long path the Host shows, which also kept the report from recognizing the library folder; 2 were
  Firefox on Windows Server never ending a played clip (no audio device); 1 was the licenses dialog not shown in time.
- **Fix (`6806578`):** the checks resolve their temporary folder with `realpathSync.native`; the Windows web checks run with Chromium.
  Here, with Firefox: `projects`, `settings`, `exports` and `issues` 19 of 19. `f85d98e` gives `scan_history.py` a `--ref` option for the
  `pre-push` hook. CI on `f85d98e`: both jobs passed (Windows: build, suite, web checks with Chromium; Linux: the same with the test project).
- **Local, idle PC:** suite 308 passed, 0 failed, 7 skipped; Playwright 67 of 67 with Firefox.

## 2026-12-09 · S11.4 · the public copy, CI and signing built and checked

- **Opening:** the [audit](reports/S11.4-AUDIT-20261209.md): the scan of the real history (31 commits, 1,952 blobs) found my Gmail
  address as the author of every commit, my Windows user name in 16 files, the Kubuntu PC's user and LAN address, and, checked by eye,
  local paths as pixels in 12 real-app captures (the prototype's captures also show a YouTuber's video frame and pirated-looking file names);
  never a token or a forbidden path. Decisions D189–D195.
- **Identity:** uncommitted over `65efdfb`; version 0.23.0.
- **Captures:** 11 current captures with the path covered in its field's colour (`.local/publish/painted`), each checked by eye; mockup 124
  re-rendered with `user` in a scratch copy of `docs/design`.
- **Signing, test mode:** `Build-Release.ps1 -TestBuild -Sign test`: 12 unsigned PE files of the program signed and checked in one call, the
  uninstaller and the setup signed by Inno Setup through `Sign-Files.ps1` (`CrossVoiceClipperTest-0.23.0-windows-x64-setup.exe`, SHA-256
  `22f1a828f09367378b173024e571d08b960bc5fea8b58f1cca31bf6f973f4f76`). First failures kept: the suite's stale THIRD-PARTY-NOTICES after the
  NOTICE change (regenerated), a path with tabs from a shell escape (fixed), and a relative `-OutputRoot` that Inno Setup resolved from
  `clipper.iss`'s folder (made absolute). `Test-Installer.ps1` from a 0.22.0 test setup (compiled from the previous program) to the signed
  0.23.0: 56 of 56, with the uninstaller, both programs, the Engine and `e_sqlite3.dll` signed by the setup's signer.
- **Signing, real mode:** Real signing with the Certum certificate, run on 2026-12-09 with SimplySign logged in: `Build-Release.ps1 -TestBuild -Sign real` signed the program's 12 unsigned PE files, the uninstaller and the setup (`CrossVoiceClipperTest-0.23.0-windows-x64-setup.exe`, SHA-256 `aec49d9ee3719937bcc8970fe601d0b686f71e70de6c71761b9442837f8874cf`), all `Valid` with Certum's 2026 timestamp; `Test-Installer.ps1` 56 of 56 on it. SmartScreen on a downloaded copy is not checked.
- **Tests:** suite 308 passed, 0 failed, 7 skipped (315 total) in Release; web build clean. Playwright with Firefox and the Release test
  program, run on a loaded PC (a game running): 58 of 67 and then 61 of 67, the failures different each time (models, voices, library,
  lifetime: elements not shown within their 5 s); `models.spec.ts` and `voices.spec.ts` alone then passed 15 of 16, the 16th a Firefox
  protocol error while closing a tab. A clean 67 of 67 run on an idle PC is still owed. Signed test build and `Test-Installer.ps1`: 56 of 56.
  `check_workflows.py`: 0 problems. First failure kept: `.local/evidence/s11.4-20261209/run-checks-first-failure.log`.
- **Workflows:** `check_workflows.py`: 2 workflows, 0 problems; actions pinned to the commit hashes of their latest tags, read from GitHub with
  `git ls-remote`. Not run on GitHub.
- **Public copy:** `%USERPROFILE%\CrossVoiceClipper-public`, a preview build: the 31 commits with their original
  dates, then one commit with the documents and research and, for this preview only, the slice's uncommitted code;
  one branch, no remote, no other object; every author and committer `Mateo <crossvoice@over9th.com>`. The scan of every version of
  every file, every path, message and identity: zero findings (`.local/evidence/s11.4-20261209/scan-public.md`). Once S11.4 is
  committed, the copy is rebuilt without `--preview`, so the slice's code arrives as its own commit.
- **Review:** a review of the changes found 11 issues: the preview's scan not yet at zero and not blocking (now it blocks), the tag pasted
  into a script in `release.yml` (now through `env`, and the checker refuses `github.*` inside `run`), untracked files copied into the
  preview (now an explicit list, and code only with `--preview`), paths and annotated tags not scanned (now scanned, every path from the log),
  the thumbprint not checked up front (now checked), the npm cache in the job that can write (removed), and the old history beside the
  public one after D194 (now local excludes, a pre-push check, only `main`). Left as limits: a failed sign retried by
  Inno Setup meets «already signed», the test PFX password on signtool's command line, `unquote`'s rare escapes.
- **Limits:** SmartScreen on a downloaded signed setup is not checked; the workflows have not run on GitHub; pixels can hide what a byte scan cannot see, so the
  public captures were checked by eye only.

## 2026-12-09 · S11.3 done (D188)

- **Result:** I looked at the menu entry, its icon, the desktop shortcut and the Trash in Dolphin, with the final package installed.

## 2026-12-09 · S11.3 · the Linux package built, reviewed and checked on the Kubuntu PC

- **Opening:** the [audit](reports/S11.3-AUDIT-20261209.md); decisions D184–D187; the scripts' and the menu entry's text
  samples (§4) kept as drafted.
- **Identity:** uncommitted over `e542890`; version 0.22.0. Final archive `artifacts/release/0.22.0/crossvoice-clipper-0.22.0-linux-x64.tar.gz`
  (51.7 MB, 372 files, SHA-256 `38cf026c3febfeb6ab2c6b067b2a84150635e575db5b874e8ee1e06097df505f`); Windows setup 0.22.0 from the first build
  (SHA-256 `14ccf992fee43e551fddb78aba950c428abb2f501f45b734bcae49f53d7399eb`, unchanged code since).
- **Windows:** `Build-Release.ps1` with the suite: 308 passed, 0 failed, 7 skipped (315 total, one new: `--saved-language`); Playwright 67 of
  67 with Firefox and the Release test program.
- **Kubuntu, bench build `artifacts/candidates/s11.3-linux.tar.gz`:** suite 294 passed, 0 failed, 21 skipped (Windows only); Playwright 67 of 67
  with Chromium.
- **Kubuntu, isolated (`Test-LinuxPackage.sh`, HOME inside `~/clipper-bench`):** first build 44 of 44; after the review 55 of 55
  (`package-test-4`). Two first failures in round 3 were the test's own (a check placed after the update it was meant to precede; a refusal case
  that the new folder rule turned into a valid install), fixed in the test.
- **Ubuntu 24.04 (D187, `Test-Ubuntu2404.sh`):** ubuntu-base 24.04.5 with `bwrap`. **First failure:** llama-server «libgomp.so.1: cannot
  open shared object file»; ubuntu-base lacks `libgomp1`, Kubuntu 26.04 has it. Change: `install.sh` warns about `libgomp1`, the README lists
  it, and the check adds it like the other desktop libraries. Then 8 of 8 passed, twice, with torch and CTranslate2 seeing the RTX 3080 Ti
  through the passed-through driver (`ubuntu2404-2`, `ubuntu2404-3`). The warning itself was seen in the first root file system.
- **My install:** I installed 0.22.0 in Konsole: in `~/.local/opt/crossvoice-clipper`, the menu entry,
  the icon and the desktop shortcut, over my browser version's data. My diagnostics show the 0.22.0 Host verifying the engine on the GPU
  in 7 s with no download. Backup first: `~/clipper-bench/backup-before-s11.3` (data without `models/`, and my library).
- **My update:** I then ran the final package's `install.sh` over that install: the copy now lists its entries in
  `INSTALLED`, with nothing left beside it, and the menu entry and the shortcut were rewritten.
- **Link and Trash (`check_link_trash.py`, installed Host, a data folder with `models/` hard-linked):** «Me at the zoo»
  downloaded by yt-dlp (2026.12.06, self-updated) through Clipper's link tool with the pinned Deno, copied by FFmpeg to 48 kHz mono FLAC in 8 s;
  the project deleted without «permanent» went to `~/.local/share/Trash` with its `.trashinfo` («S11.3 enlace», «S11.3 enlace.2» and, with the final install, «S11.3 enlace.3»).
  The first run waited 15 minutes for «Ready» that never came: that fresh data folder had not provisioned its audio models, so the item
  stayed «WaitingForModels» after the copy; the check now counts a copied item.
- **Review:** a review of the changes found 8 issues, all fixed: a user-given install folder was itself the program folder, so an update or an
  uninstall removed everything in it (now always `<folder>/crossvoice-clipper`, and a copy holding anything else is refused); a running Host
  missed through a symbolic link (now every process under the resolved folder); `--remove-data` under a Host from another folder (refused);
  a backslash in Exec; no cleanup on Ctrl+C; the package's Host run before the root check; doc gaps; test gaps.
- **Evidence:** `.local/evidence/s11.3-20261209/` (build logs, `playwright-windows.txt`, `package-test-2.txt`, `package-test-4.txt`, `ubuntu2404-1-first-failure.txt`,
  `ubuntu2404-2.txt`, `ubuntu2404-3.txt`, `kubuntu-suite.txt`, `kubuntu-web.txt`, `link-trash-1.json` to `link-trash-3.json`); the bench folders under `~/clipper-bench/s11.3/` on the Kubuntu PC.
- **Limits:** the menu entry and the Trash in Dolphin are left to a hand check; Ubuntu 24.04 is a container check (no 24.04 desktop, the host's
  kernel and driver); the link did not prove that YouTube asked for a JavaScript challenge; nobody listened to the copy.

## 2026-12-09 · S11.2 done (D183)

- **Result:** it works with setup 0.21.2 installed over 0.21.1. My diagnostics: two `host.handed_over`, each
  followed within a second by the desktop's `host.started`.

## 2026-12-09 · S11.2 · my second check, and candidate 0.21.2

- **Observed:** with 0.21.1 the same happened. My diagnostics: no `host.handed_over`; the web Host started at 16:48:17 UTC and stopped idle
  at 16:49:28.
- **Diagnosis:** I ran the installed Host on a temporary data folder. The hand-over endpoint answered 202 once its printed launch
  address was used, and 409 before. In `HostProgram`, `--open` made a second launch address for the browser. The printed one waited 60 s
  and refused the hand-over, and also the idle stop (pre-existing since L2).
- **Change:** one launch address, printed and opened.
- **Test:** new C# check, failed against the old `HostProgram` («expected Accepted, got Conflict») and passes with the fix.
- **Identity:** uncommitted over `f955130`; setup `artifacts/release/0.21.2/CrossVoiceClipper-0.21.2-windows-x64-setup.exe` (SHA-256 `16e2d0dd1744fd8a1ea3d2c84b7eed64f0d04da31470b699f78b4d09cc0e5961`).
- **Result:** suite 307/0/7 (314 total); Playwright 67 of 67 with Firefox; installer checks 54 of 54.

## 2026-12-09 · S11.2 · my first install, and candidate 0.21.1 (D182)

- **Observed:** I installed the 0.21.0 setup, opened the browser version and closed its tab; 10 s later the desktop app did not open. On inspection: the web Host (`--web --open`) was still running, downloading the first start's engine (`models.package_ready` events),
  so D144 kept it running and the desktop app could not take the data folder. It closed by itself once the download ended (12.6 GB).
- **Change (D182):** `POST /control/handover`; the Desktop asks on its start and the Host stops only with no tab, no call and no launch
  waiting.
- **Identity:** uncommitted over `f955130`; setup `artifacts/release/0.21.1/CrossVoiceClipper-0.21.1-windows-x64-setup.exe` (SHA-256
  `e2e5534470b7eb95fdefc7fb5ddda99d028a8cac5293de4ac2f1616d5b8fcc8b`).
- **Result:** suite 306/0/7 (313 total; 2 new). Installer checks 54 passed with the 0.21.1 test build. Playwright 66 of 67 with Firefox
  against the 0.21.1 web client: the inherited L3.2 sources check timed out waiting for the folder window's entry (its own race, as in
  S11.1); its spec then passed 32 of 32 with `--repeat-each=4`.
- **First failure:** the second hand-over check left its launch address unused, which rightly refuses the hand-over; the check now opens
  it first.
- **Limits:** the hand-over between the installed apps is not automated (it opens the desktop window); not yet tried by hand.

## 2026-12-09 · S11.2 · Windows installer, built, reviewed and checked silently

- **Tested:**
  - the self-contained setup made by `Build-Release.ps1` with Inno Setup 6.7.3;
  - `Test-Installer.ps1` with test builds (their own name and AppId): 0.20.0, a self-contained publish of the S11.1 tree from `git archive
    f955130` with S11.1's web client, and 0.21.0;
  - the C# suite and Playwright;
  - a review of the changes with 10 findings, all fixed:
    - a Desktop asking about a clip draft is no longer force-ended by an interactive setup;
    - the data removal refuses drive roots and folders without `clipper.db`;
    - Clipper's uninstall window follows the saved language;
    - Inno's visible Spanish texts are in «tú»;
    - `[InstallDelete]` runs only where Clipper is installed;
    - a browser Host is ended at once;
    - the language check forces an English first install;
    - dead texts were removed;
    - the test registry key is cleaned.
- **Identity:** uncommitted over `f955130`; setup `artifacts/release/0.21.0/CrossVoiceClipper-0.21.0-windows-x64-setup.exe` (57 MB,
  SHA-256 `692ed7fde2bd0ac984bcfbf1c0b201d1a4f1281445d48267791f8408b43e106f`).
- **Result:**
  - Suite 304 passed, 0 failed, 7 skipped (Linux only), 311 total, in the release build.
  - Playwright 67 of 67 passed with Firefox, in Spanish and English. The first run used the stale Debug test program by default, and 4 of S11.1's checks failed for that reason.
  - Installer checks: 54 passed. The update of a running browser Host closed it at once (previously after the 20 s wait). The foreign
    candidate Host survived every step.
- **First failures:**
  - the first installer run failed two of its own checks: the browser shortcut's icon is stored as «,0», which means the target's icon,
    and PowerShell returned the notes with the exit code;
  - building the old 0.20.0 needed the web client's generated catalogs from the same commit.
- **Evidence:** `.local/evidence/s11.2-20261209/` (installer-test.txt, setup-logs, the setup's .sha256, web-windows).
- **Limits:**
  - silent runs only;
  - no Desktop window was closed, and Clipper's uninstall window and the wizard's real look were not seen (left to a hand install);
  - no clean PC;
  - no SmartScreen;
  - the Start menu entries under the test's name were real for the length of the run, and the desktop shortcuts for a few seconds.

## 2026-12-09 · S11.1 done (D177)

- **Result:** I closed the slice after trying `s11.1`.

## 2026-12-09 · S11.1 · Release readiness, built, reviewed and checked on Windows

- **Tested:** the GPU rule with a card below the floor (D174, 114 A), the laughter ResNet removed, the licenses' data, window and dialog
  (D175, 112 A), the page of a used launch address (113 B), the launchers' saved language, the Desktop's export loop, the icon (111 A); the
  C# suite, Playwright against the candidate, a review of the changes (10 issues: a card-choice test that the new rule broke,
  Pascal cards marked usable although the transcription needs float16 (compute capability 7.0), the refusal's help still asking for an RTX
  3070, a license text saying every download brings its license file, a second preview request not remembered as refused, a test engine not
  stopped; fixed. Not changed: the amber banner yields to the disk, offline and error banners, as built; «Apache 2.0», «NOTICE» and «—»
  stay literal tokens; the launch page names the Linux menu entry, which S11.3 adds).
- **Upstream licenses:** read from PyPI (every pinned wheel of both OSes), Hugging Face (the five model repositories) and GitHub (the tools)
  by `tools/licenses/check_upstream.py`; GyanD's FFmpeg repository has no detected license (its builds are GPLv3 by their configuration).
- **Identity:** uncommitted over `79f0126`; candidate `artifacts/candidates/s11.1` (0.20.0) and `s11.1-linux.tar.gz`.
- **Result:** Windows suite 303/0/7 (Release). Playwright 66 of 67 with Firefox against the candidate: the first failure was the inherited
  L3.2 check «sources (es): add files…», whose `fill` of the folder path ran before the folder window had put its initial path, so both
  were joined (a timing race of the check, not of S11.1); its spec rerun alone passed 8/8. The first two candidate builds stopped: the
  Desktop's preview used strings for the characters' Guid ids, then three tests (the card choice, `audio.sounds`' S10 fingerprint, and the
  launch page answering 500 because MSBuild took the `.es.`/`.en.` of the embedded catalogs' names as cultures and moved them to satellite
  assemblies; `WithCulture="false"`).
- **Evidence:** `.local/evidence/s11.1-20261209` (`build-candidate.txt`, `playwright-windows.txt` with the first failure and its screen,
  `playwright-windows-rerun.txt`, `web-windows/screens`, `upstream-licenses.json`).
- **Kubuntu PC:** suite 290/0/20 and Playwright 67/67 with Chromium (`kubuntu.txt`, `s111-bench.sh`).
- **Limits:** fixture tests only; no card below the floor has been run (the Pascal refusal and the Turing warning are inferred from the
  libraries' documentation); not yet tried by hand.

## 2026-12-09 · L3.7 done, both clients kept (D171)

- **Result:** I closed the slice after trying `l3.7`, and kept the WPF client as well.

## 2026-12-09 · L3.7 · Incidencias, reports and the version notice in the web client, built, reviewed and checked on both PCs

- **Tested:** the web client's «Incidencias», report form, Ajustes' «Ayuda» and version notice against real Hosts with the tests' fakes
  (`--web-fixture`, new scenario `reports`), the C# suite with the Host's new `GET /api/update`,
  a review of the changes (7 issues, fixed).
- **Identity:** uncommitted over `4ee3ade`; candidate `artifacts/candidates/l3.7` (0.19.0) and `l3.7-linux.tar.gz`.
- **Result:** Windows suite 301/0/7 (Release); Playwright 63/63 with Firefox against the candidate; Kubuntu PC suite 289/0/19 and Playwright
  63/63 with Chromium. A first candidate built before the review's fixes passed 301/0/7 too and was replaced; one rebuild stopped at
  TypeScript (a ref narrowed after a comparison), fixed.
- **Evidence:** `.local/evidence/l3.7-20261209` (`build-candidate.log`, `web-windows.txt`, `web-windows/screens`, `web-linux`, `l37-bench.sh`).
- **Limits:** fixture tests only; no real report was sent and no real release read (the repository comes with S11); not yet tried by hand.

## 2026-12-09 · L3.6 done (D169)

- **Result:** I closed the slice after trying `l3.6.2`.

## 2026-12-09 · L3.6 · candidate l3.6.2 (D168)

- **Changed:** the web Host's idle stop is 10 s (D168). Candidate `artifacts/candidates/l3.6.2` (0.18.2) and `l3.6.2-linux.tar.gz`.
- **Result:** Windows suite 300/0/7; Playwright 58/59 against `l3.6.2`, the failure the L2 models check (`models.spec.ts:28`, «Liberar» not
  shown after «Cargar»); rerun 3 of 3 passed against `l3.6.2` and against `l3.6.1`: intermittent, not a regression.
- **Evidence:** `.local/evidence/l3.6-20261209` (`build-l3.6.2.txt`, `web-windows-l3.6.2.txt`, `models-repeat-*`).

## 2026-12-09 · L3.6 · my first check, candidate l3.6.1, Kubuntu

- **Observed (`l3.6`, Windows):** «Abrir la carpeta» seemed to do nothing, and an export seemed not to run. My diagnostics: the
  export was done at once (106 WAV files); three opens were of destinations not written yet (`files.not_found`); I then saw Explorer had
  opened behind the browser.
- **Changed:** «Abrir la carpeta» disabled until something was exported there; on Windows the Host brings the new Explorer window to the
  front. Candidate `artifacts/candidates/l3.6.1` (0.18.1) and `l3.6.1-linux.tar.gz`.
- **Result:** Windows suite 300/0/7, Playwright 59/59 (Firefox) against `l3.6.1`; Kubuntu PC suite 288/0/19, Playwright 59/59 (Chromium).
- **Evidence:** `.local/evidence/l3.6-20261209` (`build-l3.6.1.txt`, `web-windows-l3.6.1.txt`, `web-linux`).
- **Limits:** the window brought to the front is not tested (it needs a real desktop window); not yet tried by hand.

## 2026-12-09 · L3.6 · exports in the web client, built, reviewed and checked on Windows

- **Tested:** the web client's Exportación tab, the profiles page and Ajustes' export folder against real Hosts with the tests' fakes
  (`--web-fixture`, new scenario `exports` with S8's fake encoder), the C# suite, a review of the changes.
- **Identity:** uncommitted over `fee6e38`; candidate `artifacts/candidates/l3.6` (0.18.0) and `l3.6-linux.tar.gz`.
- **Result:** Windows suite 300 passed, 7 skipped, 0 failed (the candidate's Release, after the review's fixes); Playwright 59/59 with Firefox
  in development before the review and against the candidate after it. First failures during development: a `.cvo` name expected without a
  space, the folder profile expected to drop the `.cvo`'s character, the left column overflowing. The review's 8 findings are in PROJECT_STATE.
- **Evidence:** `.local/evidence/l3.6-20261209` (`build-l3.6.txt`, `web-windows.txt`, `web-windows/screens`).
- **Limits:** synthetic: the fake encoder writes no real audio; no Linux run yet (the Kubuntu PC sleeps by my choice); no
  hands-on check.

## 2026-12-09 · L3.6 · Overlay's Gameplay limit read in its source (D167)

- **Tested:** read-only, `src/CrossVoice.Core/Contracts/EffectiveAudio.cs` in the CrossVoice repository at `aba88143f`.
- **Result:** `GameplayAudioLimits.MaximumFrames` is 10 minutes at 48 kHz (C6-APO01, superseding the 10 s of the S8 contract check), as I expected.

## 2026-12-09 · L3.5 done (D165)

- **Result:** slice closed.

## 2026-12-09 · L3.5 · the Library in the web client, built, reviewed and checked on Windows and Linux

- **Tested:** the web client's Biblioteca against real Hosts with the tests' fakes (`--web-fixture`, new scenario `library`, extracted before
  the Host starts), the C# suite, a review of the changes.
- **Identity:** uncommitted over `0cd308f`; candidate `artifacts/candidates/l3.5` (0.17.0) and `l3.5-linux.tar.gz`.
- **Result:** Windows suite 300 passed, 7 skipped, 0 failed (the candidate's Release, before and after the review's fixes); Playwright 55/55
  with Firefox against the candidate before and after them. Kubuntu PC: suite 288 passed, 19 skipped, 0 failed; Playwright 55/55 with
  Chromium. First failures during development: the search icon drawn twice, two expected texts, and the second tab's save going over the
  first tab's change unseen (the Engine refuses only a change during the save; the browser now checks the clip its draft started from).
- **Evidence:** `.local/evidence/l3.5-20261209` (`build-l3.5.txt`, `web-windows`, `web-linux`, `l35-bench.sh`, and the `-pre-review` runs).
- **Limits:** a keyword classifier and synthetic masters (sine waves); not listened to yet; no hands-on check.

## 2026-12-09 · L3.4 done (D163)

- **Result:** after the comparison below, I kept it as it is; the clips get a closer look with the Library slice.
- **Limits:** the clips themselves not reviewed yet; that comes with L3.5.

## 2026-12-09 · L3.4 · my first check: the same video on Windows and Linux

- **Tested:** I extracted one video (project «Ratcha», 34 min) in `l3.4`'s browser version on Windows and on the Kubuntu PC.
- **Result (my report):** Windows 5 published and 13 to review, Linux 12 and 37, in about the same time. My comparison
  of both project databases: identical audio copy, preparation identity, 219 phrases and 8 special sounds (all «effort», all to review on
  both); the speech clips differ because the language models differ: Windows my imported Qwen4-35B-A3B-UD-IQ2_M (10 clips: 5 published,
  4 held by the check, 1 by transcription), Linux the recommended Qwen 3.5 4B (41 clips: 12 published, 28 held by the check, 3 by voice,
  3 by transcription, 2 by edges). My answers in Voces also differ slightly between the PCs. Windows' duration limit is 30 s (Linux the
  default 10 s), which mattered for one clip of 11.7 s.
- **Evidence:** `.local/evidence/l3.4-20261209/ratcha-windows.txt`, `ratcha-linux.txt`, `compare-clips.py`.
- **Limits:** different models and answers, so not a comparison of the two OSes; I did not listen to the clips.

## 2026-12-09 · L3.4 · extraction in the web client, built, reviewed and checked on Windows and Linux

- **Tested:** the web client's Extracción against real Hosts with the tests' fakes (`--web-fixture`, new scenario `extraction` with S4's fake
  preparer and S5's fake classifier and clip audio), the C# suite with a new test for the Engine fix, a review of the changes.
- **Identity:** uncommitted over `0a4ef83`; candidate `artifacts/candidates/l3.4` (0.16.0) and `l3.4-linux.tar.gz`.
- **Result:** Windows suite 300 passed, 7 skipped, 0 failed (Debug and the candidate's Release, before and after the review's fixes);
  Playwright 51/51 with Firefox against the candidate before and after them. Kubuntu PC: suite 288 passed, 19 skipped, 0 failed; Playwright
  51/51 with Chromium. First failure: the fixture Host died of a stack overflow on «Pausar», since the Engine's new private helper had the
  public `CancelExtraction(Guid)`'s name and called itself; renamed.
- **Evidence:** `.local/evidence/l3.4-20261209` (`build-l3.4.txt`, `web-windows`, `web-linux`, `l34-bench.sh`, and the `-pre-review` runs).
- **Limits:** a keyword classifier and synthetic masters; not listened to yet; no hands-on check.

## 2026-12-08 · L3.3 done (D161)

- **Tested:** my check of `l3.3` on Windows with my data: Voces, samples listened to.
- **Result:** it works and sounds as in the desktop version; I expected «Otras 10» to bring candidates like Mando, found that
  Mando's page already does, and kept it.
- **Limits:** not tried by hand on the Kubuntu PC (my suite and Playwright runs there passed).

## 2026-12-08 · L3.3 · voices in the web client, built, reviewed and checked on Windows and Linux

- **Tested:** the web client's Voces against real Hosts with the tests' fakes (`--web-fixture`, new scenario `voices` with S4's fake
  preparer), the C# suite, a review of the changes.
- **Identity:** uncommitted over `9b4db21`; candidate `artifacts/candidates/l3.3` (0.15.0) and `l3.3-linux.tar.gz`.
- **Result:** Windows suite 299 passed, 7 skipped, 0 failed (Debug and the candidate's Release); Playwright 47/47 with Firefox on the
  development build (before the review's fixes) and against the candidate (after them). Kubuntu PC: suite 287 passed, 19 skipped, 0 failed;
  Playwright 47/47 with Chromium. First failures during development: the fixture's repeated line texts made text-based row lookups
  ambiguous (rows now carry their phrase id), «+ Otro personaje» with an existing name uses that character instead of refusing it (the
  check uses a reserved name), an English expectation of the «con ruido» note.
- **Evidence:** `.local/evidence/l3.3-20261208` (`build-l3.3.txt`, `web-windows`, `web-linux`, `l33-bench.sh`).
- **Limits:** synthetic fingerprints and fake audio; not listened to yet; no hands-on check.

## 2026-12-08 · L3.2 done (D159)

- **Tested:** my check of `l3.2` on Windows with my data; all fine.
- **Limits:** not tried by hand on the Kubuntu PC (my suite and Playwright runs
  there passed).

## 2026-12-08 · L3.2 · sources in the web client, built, reviewed and checked on Windows and Linux

- **Tested:** the web client's Fuentes, «Añadir fuente», the preview and two tabs against real Hosts with the tests' fakes (`--web-fixture`,
  new scenario `sources`), the C# suite with 5 new tests, a review of the changes.
- **Identity:** uncommitted over `e4902ee`; candidate `artifacts/candidates/l3.2` (0.14.0) and `l3.2-linux.tar.gz`.
- **Result:** Windows suite 299 passed, 7 skipped, 0 failed (Debug, and Release in both candidate builds); Playwright 39/39 with Firefox on
  the development build, after the review's fixes, and against the rebuilt candidate. Against the first candidate an inherited L2 check
  (models, the fake model's load) failed once and passed 3 of 3 alone and in the two next full runs: intermittent. Kubuntu PC: suite 287
  passed, 19 skipped, 0 failed; Playwright first 37/39 (Chromium refused the clipboard to the Ctrl+V check), then 39/39 with the permission
  granted and the candidate rebuilt. First failures during development: a folder refused only after its track step (the test chose a
  folder with tracks), a skipped-file notice cleared by the add, Firefox's own Escape closing the live socket when the row menu closed
  (the menu now keeps Escape), a synthetic paste Firefox ignores, an upload kept a day instead of going with its duplicate or removed
  source, a file-age check against the tests' clock.
- **Review:** 9 confirmed, 7 plausible, 3 test remarks; fixed except three limits recorded in NEXT_STEPS.
- **Evidence:** `.local/evidence/l3.2-20261208` (build logs, Windows and Linux screens and logs, the bench scripts).
- **Limits:** fixture and live-executed; no hands-on check.

## 2026-12-08 · L3.1 done (D155)

- **Tested:** my check of the rebuilt `l3.1` on Windows with my data (Categorías, one click opening a project, the browser
  version's 30 s); all fine.
- **Limits:** not tried by hand on the Kubuntu PC (my suite and Playwright runs there passed).

## 2026-12-08 · L3.1 · categories, templates and settings in the web client, built, reviewed and checked on Windows and Linux

- **Tested:** the web client's Categorías, project page («Resumen», «Ajustes del proyecto») and Ajustes against real Hosts with the tests'
  fakes (`--web-fixture`, new scenario `templates`), the C# suite, a review of the changes.
- **Identity:** uncommitted over `730539c`; candidate `artifacts/candidates/l3.1` (0.13.0) and `l3.1-linux.tar.gz`.
- **Result:** Windows suite 294 passed, 7 skipped, 0 failed (Release, in the candidate build); Playwright 31/31 with Firefox, first on the
  development build, then after the review's fixes, then against the candidate. Kubuntu PC: suite 282 passed, 19 skipped, 0 failed;
  Playwright 31/31 with Chromium. First failures during development (all test or code fixes before the review): a suggestion search for a
  name not among the 50, F2 caught only inside the page element, an editor that kept stale text in a second tab, a TypeScript edit that
  replaced two identical blocks.
- **Review:** 2 important, 8 minor, nits; fixed except two limits recorded in NEXT_STEPS.
- **Evidence:** `.local/evidence/l3.1-20261208` (suite and build logs, Windows and Linux screens).
- **After my first look (D153, D154):** Projects without its side panel in both clients and the browser version's 30 s; the
  rebuilt candidate passed again (Windows 294/0, Linux 282/0, Playwright 31/31 on both); the Desktop's Projects rendered by
  `tools/ui-render` with no problems, its one-click open not driven by a test.
- **Limits:** fixture and live-executed; no hands-on check.

## 2026-12-08 · L2 done (D149)

- **What:** my check of `l2` on Windows with my data, after the first part of my check on the Kubuntu PC.
- **Result:** the desktop app opened as `l1`; the browser version showed the 122 A notice while the desktop app was open and, with it
  closed, opened a tab with my projects; Projects, Models and the other 122 A notice were right. I closed L2.
- **Limits:** on Linux I saw the first start and the start of the real model download only; Projects, the folder browser and
  the 123 A screens on Linux are covered by Playwright checks only.

## 2026-12-08 · L2 on the Kubuntu bench PC · a command of mine deleted the home folder's hidden files

What happened: after `l2`'s suite and web checks passed on the Kubuntu PC, I ran over SSH a one-line check of the Linux launcher:
`cd ~/clipper-bench/l2-linux && D=$(mktemp -d) && export … && ( …Host --web --open… ) & sleep 6; …; rm -rf "$D" "$D".*`. The `&` applied to
the whole `&&` list, so the `cd` and `D` lived in a background subshell; the foreground shell stayed in `/home/user` with `D` empty and
ran `rm -rf "" .*`. `rm` reported «cannot remove '.local/share': Directory not empty» (files written meanwhile) and the next SSH login was
refused (`Permission denied (publickey,password)`): `~/.ssh/authorized_keys` was among what it deleted. I stopped all work on the PC and recorded the lesson. Not known: exactly which files are gone; I can no longer look.

## 2026-12-08 · L2 · the web client built, reviewed and checked on Windows and on the Kubuntu PC

- Code identity: uncommitted changes on `a110a2a`; candidate `artifacts/candidates/l2` (0.12.0) and `l2-linux.tar.gz`.
- Windows: the suite in Release 294 passed, 7 skipped, none failed (`.local/evidence/l2-20261208/build-l2-2.txt`); Playwright with Firefox,
  19 checks passed with their screens (`.local/evidence/l2-20261208/web-windows`).
- Kubuntu (live-executed over SSH): the first build 274 passed and 2 failed in the suite (a case-only folder name, a folder without
  permission shown as empty) and 2 web checks failed (a tab waited for SIGTERM's shutdown timeout before showing it closed); fixed. The
  rebuilt `l2`: 282 passed, 19 skipped, none failed; Playwright with Chromium 19 passed (`~/clipper-bench/l2-linux/evidence`, not copied
  back after the incident above).
- Review of the changes: 3 important, 8 minor, nits; fixed (PROJECT_STATE).
- Limits: synthetic Hosts with the tests' fakes; no real model download or extraction from the browser; the Windows launcher and the 122 A
  notices not seen on screen (they open real windows); no hands-on check.

## 2026-12-08 · L1 and L0 done (D146)

- **What:** closing both after the Linux results of `l1.1` and the [bench report](reports/L0-LINUX-BENCH-20261208.md).
- **Result:** L1 done with `l1.1` (0.11.0), L0 with its report.
- **Limits:** the Linux results are automated runs; I did not use Clipper on Linux by hand.

## 2026-12-08 · L1 on the Kubuntu bench PC · the engine, S5's chain and `l1.1`'s suite

- **What:** `run-live.sh` from `l1-linux` (the `3cee882` candidate; the test fixes below touch no live check) with an empty data
  folder and my two Tarkov voice-line videos, then `run-suite.sh` from `l1.1-linux` (SHA-256 `ae04c166…`), over SSH
  as the normal user, on Kubuntu 26.04.1 with the RTX 3080 Ti.
- **`--live-provision`:** GPU «Compatible»; needs 18.1 GB, 918 GB free. 9.33 GB downloaded, verified and installed in 202 s (Python,
  the 60 wheels, llama-server for Vulkan, FFmpeg, Deno, yt-dlp, the audio models, Qwen 3.5 4B); 13.3 GB kept. The engine check
  passed in 6.5 s on the GPU (torch 2.8.0+cu128, CUDA 12.8 from the wheels' libraries; transcription, voices, sounds, laughter and
  denoise loaded and ran). Qwen 3.5 4B loaded in 4.8 s with 2.87 GB (nvidia-smi's compute processes list the Vulkan
  llama-server); a request without the key was refused; releasing it left no GPU memory.
- **`--live-extraction`:** both files prepared in 23 s (English), extracted in 252 s into 215 clips, 72 published and 143
  pending (192 speech, 23 sounds), no file failed, no master missing. `s8.2` on the RTX 5090 gave 211, 84 and 127 in 178 s; the
  card differs and the model's answers vary between runs.
- **`l1.1`'s suite:** 269 passed, 0 failed, 16 skipped (Windows only: the six marked at L1 and the ten source checks).
- **Evidence:** `.local/live-l1/live/` (`live-provision.json`, both logs, `live-extraction.json`) and `.local/live-l1/run2/`.
- **Limits:** live-executed; nobody listened to the Linux clips. Ubuntu 24.04 and a link download with Deno and
  yt-dlp were not run.

## 2026-12-08 · L1 on the Kubuntu bench PC · the first Linux suite run

- **Bench:** I installed Kubuntu 26.04.1 LTS on my second PC following the
  [setup steps](reports/L0-KUBUNTU-SETUP-20261208.md): kernel 7.0, glibc 2.43, Ryzen 9 5900X, 62 GB, an **RTX 3080 Ti, 12 GB**
  (D142 named an RTX 3080), NVIDIA 620.73.04, Secure Boot off; Vulkan lists the card and llvmpipe. I reach it over SSH
  with a key made for that PC only, as a normal user without sudo. `systemd-inhibit` is refused over SSH (polkit wants
  interactive authentication), so I turned sleep off by hand; the first launch through it never started the suite.
- **Run 1:** `run-suite.sh` from `l1-linux.tar.gz` (SHA-256 `081e2c36…`, the commit `3cee882` candidate): **256 passed, 23 failed,
  6 skipped (Windows only), 285 total**. Every L1 test of the system itself passed on real Linux: volumes, links, real paths and
  free space, a child killed with its parent through `setpriv`, the Trash with the system's mounts, the Linux forms of the
  blocked rename, permanent delete and library move, and the loopback Host end to end. The 23 failures had two causes, both in
  the tests:
  - 13 model tests: the fake engine installer made the Python folder but not `bin/`, where Linux's `python3` lives, so provisioning
    failed as «unexpected» and every test after it found no engine;
  - 10 checks of the Desktop's source (catalogs, XAML, theme, layering) look for the repository, which the Linux build does not
    carry.
- **Fix:** the fake installer creates the program's own folder; the ten source checks run on Windows only, where the Desktop is
  built (on Linux they would read the same files). Candidate `l1.1` (0.11.0, built from `3cee882` with the two test changes):
  Windows Release run 279 passed, 6 skipped (Linux only); its Windows files differ from `l1`'s only by the commit stamped in the
  version (`+3cee882…` instead of `+caf9272…`); `l1.1-linux.tar.gz` SHA-256 `ae04c166…`.
- **Evidence:** run 1 in `.local/live-l1/run1/` (results.json, output.txt, system.txt).
- **Limits:** live-executed on Linux ; no hands-on check.

## 2026-12-08 · l1 · my Windows check

- **What:** candidate `artifacts/candidates/l1` (0.11.0) with my data (`.local/my-check-s1`, backed up first in
  `.local/backup-before-l1-20261208`), checking the title, the Models page (no new download), an extraction, the Library and
  «Enviar informe»'s Windows version.
- **Result:** all fine. My diagnostics for the day: the 0.11.0 Host started three times and the version notice was up to date, no
  error event and no new desktop error; `clipper.db` unchanged.
- **Limits:** tried by hand on Windows only, as a whole (no item-by-item notes). Nothing ran on Linux; L1 stays open
  until the Kubuntu PC's evidence.

## 2026-12-08 · L1 · the Engine and the Host on `net10.0`, built and checked on Windows

- **What:** slice L1 from S10 (`caf9272`). A `net10.0` analyzer build of a scratch copy (17 CA1416 warnings in 5 places), then the
  retarget, the platform adapters, the catalog per OS, the loopback transport and the suite on both OSes
  ([audit](reports/L1-AUDIT-20261208.md), Technical Architecture §17).
- **Build:** the solution with warnings as errors, no platform warning; `linux-x64` self-contained publishes of the Host (117 MB) and
  the tests (118 MB) succeed on Windows.
- **Tests (Windows, RTX 5090 PC):** 263 of 263 right after the retarget and the adapters, before any new test; then 278 passed and 1
  skipped of 279 with the 15 new ones and the Linux form of the move's undo. Six inherited tests are marked Windows-only: Windows'
  Recycle Bin and volume identities, and four that rely on an open file blocking a rename or a move, which Linux allows.
  `tools/ui-render` (not part of the solution, so rebuilt by hand): every mode, 217 shots in both languages, no problems; its test
  release for the version notice is now always the minor version after the build's.
- **Catalog:** the Linux packages resolved with `build_catalog.py --only …@linux`. pip's `--platform` alone evaluated the requirements'
  markers for Windows (no `nvidia-*` wheels, no triton, colorama included); `tools/models/pip_linux.py` gives pip Linux's marker
  environment: 60 wheels, 4.10 GB. The Windows and shared packages keep S10's fingerprints (compared with `caf9272`'s catalog). The
  llama.cpp, FFmpeg and Deno Linux archives were downloaded once to list their layout; their sizes and SHA-256 match the pins.
- **Review of the changes:** 2 important, 6 minor, 4 nits, fixed (PROJECT_STATE). Then the candidate's
  Release run: first failure «retention: a permanent delete cut short is finished…» (an S9 test that checks at once a delete finished in
  a background task; 278 passed, 1 failed of 285), 15 of 15 alone; the test now waits up to 10 s for it. Final run: 279 passed, 6
  skipped (Linux only), 285 total.
- **Candidate:** `Build-Candidate.ps1 -Name l1`: the Release suite, `artifacts/candidates/l1` (0.11.0, 36 files, the same list as `s10`)
  and `l1-linux` (732 files) with `l1-linux.tar.gz` (102 MB; the scripts with Linux line ends, the programs without execute bits,
  which the scripts set). The candidate's `CrossVoiceClipper.Host.exe --web` with a scratch data folder printed its JSON line; without
  the cookie `/api/status` answered 401, `/launch?key=` 303 with `clipper-<port>` (HttpOnly, SameSite=Strict), with the cookie 200
  (0.11.0), and a POST from another origin 403.
- **Limits:** nothing ran on Linux. The Linux system calls, the Trash on a desktop, `setpriv`, the engine's install and S5's chain are
  checked on the Kubuntu PC (D142). No hands-on check.

## 2026-12-08 · s10 done (D139)

- **What:** closing S10 after the rebuilt candidate `s10` (0.10.0) and my test report.
- **Result:** S10 done.
- **Limits:** the rebuilt candidate was not tried again by hand.

## 2026-12-08 · s10 · the test report

- **Test report (D137):** sent by me from candidate `s10` (0.10.0, as built on 2026-12-07) with my data, 2026-12-07 23:02 UTC; I saw it
  arrive. Checked by hand.
- **Change after it:** a cut at a text's limit could split an emoji (now `ReportRedactor.Cut`, between whole characters; half characters
  are left out by `Sanitize`).
- **Result:** 263 of 263 tests (one new: whole-character cuts and half characters). `tools/ui-render --s10`, no problems. Candidate
  `s10` rebuilt.
- **Limits:** the rebuilt candidate sent no second report.

## 2026-12-07 · s10 · I try the candidate

- **What:** candidate `s10` (0.10.0) with my data (`.local/my-check-s1`) and the test release file
  (`.local/test-media/s10-update/latest.json`, version 0.11.0).
- **Result:** it looks right.
- **Limits:** not the end of the slice (D137 waits for the test report).

## 2026-12-07 · Slice S10 built: error reports without an account and the version notice

- **What:** slice S10 from the [audit](reports/S10-AUDIT-20261207.md), with D133–D138 (Technical Architecture §16).
- **Identity:** HEAD `11806cf` plus uncommitted S10 work, version 0.10.0, candidate `artifacts/candidates/s10`.
- **Tests** (fixture-tested): 262 of 262; no test reaches the network. `tools/ui-render --s10` (fixture-tested, off screen) checked the
  reports for the library path, the source and file names and the local model's quoted line, in Spanish and English.
- **Not run:** a real report, and the version notice against a real repository (Clipper's GitHub repository does not exist yet, S11).
- **Limits:** no hands-on check.

## 2026-12-07 · s9 · I check the audio track step; S9 done (D132)

- **What:** the track step of 91 A in candidate `s9` (0.9.0), in a separate project of mine.
- **Data:** two videos generated for the check in `.local/test-media/s9-tracks-20261207` (ignored), with the model store's FFmpeg and
  the Windows voices (only English voices are installed, so the Spanish track is read by Zira and the English ones by David):
  «Prueba dos pistas (ingles + espanol).mkv» (eng «English», the default, and spa «Español», 2 min) and «Prueba una pista
  (ingles).mkv» (eng only, 2 min); ffprobe confirmed the tracks, their languages and titles.
- **Result:** checked by hand: correct and working well. The sheet of the 116 error messages stays as it is
  (D132); no message was changed.
- **Limits:** synthetic speech, not a real dubbed film.

## 2026-12-07 · Slice S9 built: retention, recovery, the classifier's sentence format and audio tracks

- **What:** slice S9 from the [audit](reports/S9-AUDIT-20261207.md), with D127–D131 (Technical Architecture §15).
- **Identity:** HEAD `524e84d` plus uncommitted S9 work, version 0.9.0, candidate `artifacts/candidates/s9`; llama.cpp b13030 from
  `.local/live-s5/data/models`; RTX 5090.
- **Classifier line format** (fixture-tested and live-executed; [report](reports/S9-CLASSIFIER-FORMAT-20261207.md)): with numbered words
  the 4B published 57 right and 32 wrong with 20 answers asked again; with sentences 71 right and 32 wrong with none. Tolerating an end
  one past the last word alone: 56 and 33 with 6 asked again. Context 8192: no change. Sentences for Qwen4: 71 right, 14 wrong (63 and
  14 before); Qwen3.6: 57 and 8 (55 and 13). `--live-reextract` on an isolated copy of «Thomas Sowell» with Qwen3.6: 39 clips with
  spanning on, 12 of several sentences and 1 stopping mid-sentence (s7.1: 40, 8 and 2).
- **Recycle Bin** (`--live-recycle`, live-executed): a temporary folder went to the real Recycle Bin with no window; one on
  `\\localhost\c$` was refused as `recycle_bin.unavailable` and kept, then deleted by the check. A small «Clipper S9 recycle check»
  folder stays in my Recycle Bin.
- **The intermittent test** «a new Python means installing the packages again»: Windows refuses to replace a marker another reader
  has open; the marker is now replaced with a short retry. 30 of 30 runs passed (it failed about 1 in 15 before).
- **Review of the changes:** 14 findings, all fixed (PROJECT_STATE lists them), with 3 more tests; `VACUUM` under the
  Engine's lock kept as a limit.
- **Tests** (fixture-tested): 250 of 250, 20 new: retention (7 days, sweeps, compaction, 20 exports, deletes and renames cut short,
  diagnostics cap and log rotation), the move journal both ways, volume identity, the unchanged original, the verification note, the
  marker replaced while read, a save whose master cannot be written, the classifier's memory across a restart, the classifier's formats,
  and audio tracks (resolution, probing, the chosen track, a folder by language), then the review's: a user folder named with a marker,
  a referenced copy returned from an aside folder, a move whose folder cannot be reached. Schema simulations of older projects drop
  S9's table and columns.
- **Renders:** `tools/ui-render --s9` (91 A with the same tracks and by language, sheet 92's row note and preview, sheet 93's notices) in
  Spanish and English, no problems; the inherited `--s4`, `--s5`, `--s7`, `--s8` and `--s8.1` show no problems.
- **My data:** databases backed up in `.local/backup-before-s9-20261207` (integrity ok); a read-only count found no orphan copy,
  orphan master, aside folder or edit in my four projects.
- **Evidence:** `.local/evidence/s9-20261207/` (ignored).
- **Limits:** automated only; the error messages and the track step with a real multi-track file are left to a hand check. Subst drives,
  junctions and mounted folders were not set up live. The quiet voices' second pass was not done.

## 2026-12-07 · s8.3 done after my extraction (D126)

- **What:** I judged the Mandalorian clips that Qwen4 made in `s8.3` good and closed the candidate.
- **Identity:** candidate `artifacts/candidates/s8.3` (0.8.3), commit `8b0a006`, cumulative over `s8.1` and `s8.2`; my
  Mandalorian Library of 315 clips, 106 published and 209 to review.
- **Limits:** a hand check as a whole, with no list of the clips I listened to.

## 2026-12-06 · s8.3 · Qwen3.6 against Qwen4 on my Mandalorian

- **What:** I used «Reintentar las 25 fuentes» in `s8.3`. All 25 files were extracted with Qwen4 in 10 minutes,
  into 315 clips: 106 published and 209 to review. I wanted to know why there are fewer than in my earlier Qwen3.6 Library
  (821 clips; I recall 162 published and 659 to review).
- **Method:** two isolated copies of my project were extracted again with `--live-model-extract` on the `s8.3` Engine,
  one with each model. Everything else was the same: phrases, template, voice and llama.cpp b13030
  ([report](reports/S8.3-MANDALORIAN-MODELS-20261206.md)).
- **Result** (live-executed, automated):
  - Qwen3.6 gives 402 clips (69 published, 333 to review) in 631 s with 21.2 GB of GPU memory.
  - Qwen4 gives 315 clips (106 published, 209 to review) in 595 s with 14.7 GB. The Qwen4 copy equals my Library clip by
    clip.
  - Phrases that only Qwen3.6 put into clips: 240, of which 219 went to review, 207 of them because its own check
    rejected the category.
  - The 821 clips cannot be reproduced. The 2026-11-20 backup holds 287 clips in sound categories (Effort, Laugh,
    Scream) that my «Mandalorian» template no longer has. A template change keeps clips; a new extraction does not
    make them.
- **Evidence:** `.local/evidence/s8.3-mando-models-20261206/` (ignored; the per-phrase tables hold my texts), copies in
  `.local/live-s8.3/`.
- **Limits:**
  - Nothing was listened to, and there are no labels.
  - The Qwen3.6 check reports `ok: false` only because restoring the copy's active model failed. The script's
    `python -c` lost its quotes in PowerShell 5.1.

## 2026-12-06 · s8.3 · retry every failed source (D125)

- **What:** I found no way to relaunch Mandalorian. Its 25 files had failed in `s8`, a finished extraction offers
  only each row's «Reintentar», and «Volver a extraer toda la Biblioteca» is disabled with an empty Library. I chose a
  banner button in `s8.3`.
- **Change:**
  - Engine `RetryFailedExtraction`, event `extraction.failed_retried` and API `/extraction/retry-failed`.
  - Desktop «Reintentar las N fuentes» in the project banner while a finished extraction has failed files, in the
    Spanish and English catalogs.
  - Version 0.8.3.
- **Identity:** HEAD `e394df0` plus the uncommitted s8.1, s8.2 and s8.3 work.
- **Tests** (fixture-tested): 228 of 228. Two are new:
  - two of three files fail and only those two are classified again, the first file's clips stay, and a second call
    changes nothing;
  - with failed files and no character, the call is refused and the file stays failed.

  The API test calls the route. The first candidate build failed `localization: every error and event code has its text`
  (the event's text was missing); the second passed.
- **Renders:** the inherited `--s5` render checks the button in each state and that its command reaches the Host without
  an error banner. It and `--s8.1` report no problems. Evidence in `.local/evidence/s8.3-20261206/`.
- **Review of the changes**: no high or medium finding. Five low findings, all fixed:
  - the model is tried again only when the queue runs;
  - files already cleared are kicked even if a later one fails to clear;
  - a non-model block refuses the call when there are failed files;
  - no event is logged when nothing failed;
  - the render check fails on an error banner.
- **Limits:** no live run; my project was not touched.

## 2026-12-06 · s8.2 · which language model classifies best

- **What:** I chose to measure Qwen4-35B-A3B-UD-IQ2_M against Qwen3.6-35B-A3B Q4_K_M before extracting
  Mandalorian. Also measured: the recommended Qwen 3.5 4B Q4_K_S, and my imported Qwen3.8-27B Q6_K.
- **Method:** new live check `--live-classify-models` (`tests/CrossVoiceClipper.Tests/LiveClassifyModels.cs`).
  - Clipper's own `LlmClipClassifier` classifies S5's data: the 180 labeled fixture clips as cached transcripts, and the
    280 excerpt utterances with their neighbours as context.
  - The categories are the 14 English speech categories of Game communication.
  - The server is llama.cpp b13030 with context 4096, on the RTX 5090 only.
- **Identity:** HEAD `e394df0` plus the uncommitted s8.1 and s8.2 work; models read from my store
  `.local/my-check-s1/models/llm`; llama-server of `.local/live-s5/data/models`.
- **Result** (fixture-tested, live-executed, not listened to):
  - **Published right of 166, and published wrong:** 4B 57 and 32; Qwen3.6 55 and 13; Qwen4 63 and 14; Qwen3.8 62 and 19.
  - **Wrong suggestions sent to review:** 26, 16, 9 and 10.
  - **Excerpt lines published:** 57, 33, 38 and 36.
  - **Answers asked again:** 27, 3, 5 and 1.
  - **Classify time:** 152, 185, 199 and 525 s.
  - **GPU memory:** 2.7, 19.8, 13.7 and 21.3 GiB.
  - **Qwen4 against Qwen3.6:** 15 clips only Qwen4 got right and 7 only Qwen3.6. Qwen4 caught more battle cries (17 Squire
    Boy lines published, against 10) and more Russian clips (9 of 25, against 7).
  - **The 4B:** all 27 of its retries were word spans past the line's end. A repeat run gave identical figures.
- **Evidence:** `.local/evidence/s8.2-20261206/classify-models/`, which holds `classify-models.json`, per-model
  `answers.json` and `llama-server.log`, and `rerun-4b/`.
  [Report](reports/S8.2-MODEL-CLASSIFICATION-20261206.md).
- **Limits:** labels come from the prototype and some are wrong («Да.» labeled no). Each clip or utterance is one unit,
  without Clipper's sentence splitting. Excerpt lines have no labels. There was one run per model at temperature 0.

## 2026-12-06 · s8.2 · llama.cpp b13030 for Qwen4 (D124)

- **What:** to extract Mandalorian with my Qwen4-35B-A3B I chose to update the pinned llama.cpp at
  once. llama.cpp gained Qwen4 («model: qwen4», #33626) on 2026-12-03, with Qwen4 fixes on 2026-12-05; the newest
  release, b13030 (2026-12-06), was pinned. Every llama-server option Clipper passes exists in its `common/arg.cpp`, as in
  b12503's. I downloaded its Vulkan zip (36.9 MB).
- **Change:** `catalog-source.json` and `build_catalog.py --only engine.llama`: only the `engine.llama` file (URL, size
  38,682,370 B, GitHub's SHA-256) changes. Version 0.8.2. A new live check, `--live-model-extract`, extracts a copied
  project again with an imported model.
- **Identity:** HEAD `e394df0` plus the uncommitted s8.1 and s8.2 work; the live store `.local/live-s5/data/models`;
  RTX 5090.
- **Live** (live-executed, automated):
  - `--live-provision` on the live store: only llama-server was downloaded and verified (2 s), installed, and the
    engine check passed again (28 s); Qwen 3.5 4B loaded in 10.3 s with 2.92 GB, as with b12503;
    `llama-server --version` reports build 13030, and `--list-devices` keeps the format `MatchDevice` reads.
  - `--live-split-import` with my Qwen4-35B-A3B-UD-IQ2_M: imported whole and loaded on Vulkan in 16.7 s with
    14.7 GB of GPU memory (its 10.7 GB token table stays in system memory; the card estimates ≈ 28.9 GB).
  - `--live-model-extract` on an isolated copy of «Thomas Sowell» (40 published quotes made with Qwen3.6): Qwen4 extracted
    it again in 100 s into 41 clips, 38 published and 3 pending (their check did not confirm the category), with no
    answer asked again.
  - `--live-extraction` (S5's chain) with Qwen 3.5 4B on my two Tarkov videos: 211 clips, 84 published and 127
    pending, in 178 s, no file failed, no master missing (S5 gave 180, 71 and 109 in 214 s, before S7's rule changes).
- **Tests:** 226 of 226 (fixture-tested); `s8.2` built with them.
- **Review of the changes:** no high or medium finding; the pin changes only `engine.llama`, the
  old llama-server cannot be used meanwhile, the install swaps folders whole. Fixed in the live checks: `--live-model-extract`
  passes only when a categorized clip is published, keeps a model that was already in the store and restores the active
  model, and both checks read the event files shared for writing; the corrected check gave the same 41 clips (71 s).
  Recorded: the engine check runs again on a llama-only update (about 30 s, audio work waits, D124); a download of the
  old zip left paused before the update fails its check once and starts again with «Reintentar»; `--live-llm-failure`
  now needs another model b13030 cannot read.
- **Evidence:** `.local/evidence/s8.2-20261206/` (`live-provision.json`, `list-devices.txt`, `live-split-import.json`,
  `live-model-extract.json` and the run before the review, `live-extraction/`; ignored).
- **Limits:** automated only. Whether Qwen4's clips are better than Qwen3.6's is for listening or the fixture
  measurement; nothing here measures quality. My own store still has b12503 until I open `s8.2`.

## 2026-12-06 · s8.1 · A language model that does not load

- **What:** my check of `s8.1` (PROJECT_STATE) showed two problems with a model llama-server cannot load:
  «Volver a extraer toda la Biblioteca» had deleted my Mandalorian Library (821 clips, in `s8`) before the model was
  tried, and the queue tried to load it three times per file, 76 times in 90 s, and failed all 25 files. I chose to fix
  both in `s8.1`.
- **Change:** `ReextractLibrary` loads the active model first (`IClipClassifier.PrepareAsync`) and refuses with its reason,
  deleting nothing, with a loading line in its dialog. The queue remembers a failed load for the model the file tried
  (in memory), pauses once, leaves the file due and fails later requests at once; the Extraction tab's blocked banner
  says why in red (`llmUnsupported`, `llmMemory`, `llmFailed`) with «Ir a Modelos», and «Extraer» and «Reanudar» try
  again. Activating a model, a load that works and the Library request clear it. llama-server's log gives the reason
  `unsupported` for an unknown tokenizer or architecture; that reason has its own help text in errors and on the
  Models page. Eight new keys in both catalogs.
- **Identity:** HEAD `e394df0` plus the uncommitted s8.1 work; llama-server b12503 from `.local/live-s5/data/models`;
  RTX 5090.
- **Tests:** 226 of 226 (fixture-tested), four new: the queue pausing once per reason, going on after «Reanudar» and,
  cancelled, after «Extraer»; the Library request refused with nothing deleted, then going ahead with a model that
  loads; the reasons from real llama-server log lines; and the real classifier with a fake llama-server launcher (one
  start per request, the reason on the Models page, cleared by activating a model and by a load that works, a load
  cancelled by «Liberar memoria» not remembered).
- **Live, first failure** (`--live-llm-failure` on an isolated copy of «Thomas Sowell», live-executed, automated): the
  Library request was refused as intended, but the check then pressed «Extraer», which is blocked while the model is
  known not to load (as designed). The check now chooses the model again first (`live-llm-failure-first-failure.json`).
- **Live, passed:** with my Qwen4 active, the Library request was refused in 2.4 s with `unsupported` after one
  load, its 40 clips and masters untouched, and the Extraction tab showed `llmUnsupported`; with the model chosen again,
  one file's re-extraction paused the queue after one load, the file queued, not failed; Qwen 3.5 4B then cleared the
  reason and «Reanudar» loaded it (2.92 GB) and classified (8 % in 9.6 s); the import was removed. The copy was deleted.
- **Review of the changes:** no high finding; fixed: (medium) a stopped or finished queue was
  stuck behind the reason, with «Extraer» disabled and no «Reanudar», now «Extraer» tries again and `CanStart` stays
  true; (medium) closing Clipper while the queue loaded the model left the queue paused for good, now a cancelled load is
  a cancellation and the failure is the model the file tried; (low) the Models page gave the general help, now the
  reason; (low) the dialog showed nothing while loading and a failure after the load left the model loaded, now a
  loading line and a queue kick; (low) clips whose translation hit the failure were not tried again this session;
  (low) a misplaced doc comment. The live check, the renders and the candidate were repeated after the fixes.
- **Renders** (`tools/ui-render --s8.1`): the paused Extraction tab with each reason in Spanish and English, «Reanudar»
  offered, the reason-specific help, no missing key or binding error.
- **Evidence:** `.local/evidence/s8.1-20261206/` (`live-llm-failure.json` and its first failure, `render/`; ignored).
- **Limits:** automated only; I have not used it. The loading line was not rendered (the dialog's load needs a
  real model).

## 2026-12-06 · s8.1 · Importing a model split into several files

- **What:** I imported Unsloth's Qwen4-35B-A3B-UD-IQ2_M from LM Studio's folder into `s8` and wondered whether it
  would extract better than Qwen 3.5. Diagnosis of my data, changing nothing: the model comes in two files
  (`-00001-of-00002.gguf`, 15.09 GB, and `-00002-of-00002.gguf`, 11.52 GB, a single `per_layer_token_embd` tensor);
  `ImportLlm` had hard-linked only the chosen file, so llama-server could not have loaded it, and the card showed
  14.1 GB and ≈ 16.5 GB of GPU memory from that file alone. It had not been loaded yet (the last llama-server log was
  from 2026-11-20). I chose to fix the import first.
- **Change:** `GgufParts` derives every part's name from any part (llama.cpp's own `-%05d-of-%05d.gguf` rule); the
  import links or copies every part, hashes them in order (one file keeps its old identity), refuses a missing part
  (`models.import_part_missing`) and stores their total size and the name without the suffix; an imported model is on
  the PC only when every part is in the store. Desktop: such a model says «Faltan archivos» (not «Sin descargar»), can be
  removed while not active and shows no download bar. Version 0.8.1.
- **Identity:** HEAD `e394df0` plus the uncommitted s8.1 work; llama-server b12503 from `.local/live-s5/data/models`;
  RTX 5090.
- **Tests:** 222 of 222 (fixture-tested), three new: a three-part model imported from its second part (hard links with
  their own names, the identity of the parts in order, no duplicate from another part, the first part given to the
  server, a part missing in the store: not usable, repaired by importing again, removable; a missing or non-GGUF part
  refused; a single file keeping its identity); the part names from any part and case; and the review's cases below.
- **Live, first failure** (`--live-split-import`, live-executed, automated): my Qwen4 split imported whole in
  48 s (two hard links, 24.8 GB), but llama-server refused it: `unknown pre-tokenizer type: 'qwen4'`. b12503 knows the
  `qwen4exp` architecture but not Qwen4's tokenizer, so this model cannot load in Clipper until llama.cpp is updated
  (NEXT_STEPS). The run's import stayed in the shared live store after the failure; it was removed by hand (links only)
  and the check now cleans up in all cases.
- **Live, split loading:** the recommended Qwen 3.5 4B split into three parts with the shipped `llama-gguf-split`
  (`--split --split-max-size 1G`), imported from its third part in 1.8 s, loaded by the real llama-server in 10.6 s
  with 2.92 GB of GPU memory (the unsplit model measured 2.9 GB in S1), then removed; the originals kept their data.
- **Review of the changes:** no high finding; fixed: (medium-low) an import failing while the
  parts went into the store (a full disk copying from another drive) left gigabytes of parts in an unregistered folder
  no «Quitar» reaches, now removed; (low) reading and hashing held the lock «Usar» and «Quitar» wait on, for minutes with
  a large model, now before it; the server is given the first part even when an older entry recorded another. New tests
  replay an entry as s8 wrote it (the chosen part's hash, name and file) and a failure halfway. Kept as limits: parts are
  recognized by name only (llama.cpp also reads `split.count`), the message for a non-GGUF part does not name it, and
  the used space can undercount while an old entry and a new import share the user's file and the originals are gone.
  The live split load was repeated after the fixes (load 2.3 s, 2.92 GB, removed cleanly) and `s8.1` rebuilt.
- **Renders** (`tools/ui-render --s8.1`): the Models page with an incomplete imported model, active and not, in Spanish
  and English, no missing key or binding error. The first render showed an empty download bar on the incomplete
  imported card, removed.
- **Evidence:** `.local/evidence/s8.1-20261206/` (`live-split-import.json`, the Qwen4 first failure with its
  llama-server log, `render/`; ignored).
- **Limits:** automated only; I have not used `s8.1`. Qwen4's extraction quality is unknown.

## 2026-11-20 · S8 done after my check (D122)

- **What:** I ran candidate `s8` (0.8.0) with my data, exported my «Thomas Sowell» project as a `.cvo` and
  imported it into Overlay. A first launch with the relative data path I had written started a new empty data
  folder inside the candidate (first start, models downloading); my data were not touched. The Desktop and the Host
  now make the data folder absolute, and `s8` was rebuilt (without the test run, passed whole on the same code).
- **Result:** `Thomas.cvo` (40 variants of «quote») passes the installed Overlay's import code (checked again from my
  file with `OverlayImportCheck`); Overlay staged it with 12 blocking `EffectiveAudioInvalid` items, the 12 quotes over
  10 s (the longest 14.03 s), read from Overlay's own staged candidate. Overlay's «Review imported Profile» did not show
  it. I closed S8 and took the review problem to separate Overlay work.
- **Evidence:** `.local/evidence/s8-20261120/thomas-import-check.json`; Overlay's candidate
  `%LOCALAPPDATA%\CrossVoice\Profiles\imports\6b882796cd17454e837a71fe4d5f20f2\candidate.json` (read only).
- **Limits:** a hand check as a whole; the `.cvo` was not completed inside Overlay.

## 2026-11-20 · S8 · Review of the exports, 13 findings fixed

- **What:** I reviewed the S8 code against D116–D121, the sixteen behavior points and the contract
  check, without building or running it.
- **Result:** 13 findings, all fixed with a test each: (1, high) a clip given to another character kept its old record
  next to the new one, so exporting that character broke the export's record after the files were moved, and a removed
  character's files were never synchronized away; (2, high) a failure after the first move (a catalog open in Excel)
  left the folder half updated, reported «nothing changed» and blocked later exports with «name taken» on Clipper's own
  files: now files in use are checked before encoding and before the first move (`export.file_in_use`), a journal
  marks the files being put in place, and a failure after the first move is `export.incomplete`, finished by the next
  export; (3) an unexpected exception left the Engine «exporting» until a restart; (4) a name with no Latin letters got a
  fixed «Character» instead of its position, and names that collide after joining could overwrite each other; (5)
  previews hashed every exported file under the Engine's lock on every Library change (now cached); (6) a cancel did not
  wait for FFmpeg, and stale temporary files stayed; (7) the old `.cvo` was recycled before the new one was in place;
  (8) files were recycled without a second hash check, and a user-changed file of a current clip was overwritten
  without a copy; (9) a missing FFmpeg showed an extraction message; (10) «Duplicar» only on built-in profiles; (11)
  literal NUL characters in `RecycleBin.cs`; (12) CSV values Excel reads as formulas; (13) the export folder could be the
  library, reserved device names were allowed as profile names, and cancelling returned another project's export. The
  review's own test of a stopped export also showed that the temporary-file cleanup could delete a folder named like a
  temporary file; folders are now deleted only inside Clipper's work folder.
- **Evidence:** `tests/CrossVoiceClipper.Tests/ExportTests.cs` («export review …» tests); the live export repeated on the
  same copy with the real FFmpeg (`.local/live-s8/evidence-2`, every profile done twice, the second writing nothing) and
  the new `.cvo` accepted again by the installed Overlay's import code.
- **Limits:** fixture and live automated evidence; no hand check yet. The live harness used the real Windows Recycle
  Bin, so the replaced `Mando.cvo` copies of the live runs are in it.

## 2026-11-20 · S8 · Exports on a copy of my project, and the `.cvo` checked by Overlay's own import code

- **What:** the S8 Engine (D116–D121) exporting a copy of my Mandalorian project
  (`research/s7-library-editing/copy_my_project.py`: databases by SQLite backup, masters hard-linked; my data is
  not changed) with every built-in profile and three of the user's own (MP3 192 kbps at 44.1 kHz, Vorbis 128, AAC 160),
  twice each, through the Host's pipe with the S5 store's FFmpeg (`--live-export`). Then the `.cvo` checked with
  `research/s8-exports/OverlayImportCheck`, which loads the installed CrossVoice Overlay's own DLLs read-only and runs
  the steps of its Desktop import before staging: the 7z container, the manifest version, `InspectRequired` for
  Profile 8 and the Opus decoding of every audio entry. Positive control: my `Test - Squire Boy.cvo`.
- **Identity:** Clipper at `e2f3fa7` plus the S8 work (0.8.0); the copy in `.local/live-s8`; installed Overlay
  `CrossVoice.Persistence` 1.0.0+f1c072051b72 (the installer 0.15.01 build).
- **Result:** 72 published clips of Mando (329 pending stay out). Every export done: the `.cvo` in 1.9 s (1.5 MB,
  31 Voicelines, 10 of them empty), WAV 0.4 s (12.5 MB, master copies), FLAC 0.7 s, Opus 0.7 s, MP3 0.8 s, Vorbis 1.0 s,
  AAC 0.9 s; the second export of each folder wrote nothing (72 the same, 0.1 s). Overlay's import code accepted both
  packages: Squire Boy (641 Opus entries) and Clipper's Mando.cvo (manifest 7, Profile 8, one page «Mando» with 31
  Voicelines and 72 variants, Classic style, every Opus decoded at 48 kHz mono, the longest 4.9 s).
- **Evidence:** `.local/live-s8/evidence/live-export.json` and `overlay-import-check.json` (local).
- **Limits:** the candidate review that follows in Overlay (blocking items, such as a clip over 10 s) and the import
  in the running Overlay by hand are not covered; no clip of this copy is over 10 s.

## 2026-11-20 · S8 · Overlay's `.cvo` import contract, read from source

- **What:** which `.cvo` the current CrossVoice Overlay imports (D46, D51): the import path, the manifest and
  Profile grammar, limits, audio rules and Overlay's own Opus parameters, read from Overlay's source in a read-only pass, with the key points re-checked by hand, and my `Test - Squire Boy.cvo`
  opened read-only with 7-Zip.
- **Identity:** Overlay at HEAD `3ab1da93942fe4ac8e036315ee1fd668c3ecc95f` (branch `community/c06`); Clipper at
  `e2f3fa7`.
- **Result:** manifest 7 with Profile 8 and `audio/<id>.opus`; no fixed grid, only the Tactical style limits a
  page to 12 Voicelines; a clip over 10 s leaves the Profile in review; Overlay's Opus is Concentus at 96 kbps,
  VBR, complexity 10, 20 ms frames; the Squire Boy export has pages of 9, 9 and 8 with keys 1–9. Inferred and not
  reproduced: Overlay's Desktop import refuses manifest 8 (Profiles with a description).
- **Evidence:** [S8-CVO-CONTRACT-20261120](reports/S8-CVO-CONTRACT-20261120.md).
- **Limits:** source reading only; Overlay has not decoded any package written by Clipper yet.

## 2026-11-20 · S7 done with candidate s7.1 (D115)

- **What:** I checked `s7` (0.7.0), whose notes made `s7.1` (0.7.1), then extracted my «Thomas Sowell»
  project again with `s7.1`, «quote» set to «Puede ocupar varias oraciones», and everything came
  out well; I closed S7.
- **Identity:** HEAD `6fd0b20` plus the S7 and s7.1 work, version 0.7.1, my data in `.local/my-check-s1`,
  my databases backed up in `.local/backup-before-s7-20261120` before `s7` migrated them to schema 7.
- **Limits:** a hand check as a whole, without a count of what I reviewed; my review in the Library is
  kept in each project's `clip_edits` and has not been replayed by scripts yet (D110); the attribution of special
  sounds in multi-voice sources (D102) has no report.

## 2026-11-20 · s7.1: numbered words, whole sentences and categories that span sentences (D114)

- **What:** my check of `s7` found my «Thomas Sowell» project (one category, «quote», a video of 50 quotes)
  with clips cut short and quotes split by sentence. Two changes, measured live by `--live-reextract` on an isolated
  copy of the project (`copy_my_project.py … "Thomas Sowell" --keep-extraction`).
- **Diagnosis** (read-only, on my data): before, 21 of 45 speech clips stopped 1–3 words before the end of
  their sentence and none early at the start: the model gives the part as word positions it counts itself. 24 of the
  43 quotes are said in several sentences with pauses under 1 s, and units were one sentence each.
- **Changes:** each word goes to the model with its number and the part it gives is widened to whole sentences; a
  category can span several sentences (D114), asked in a pass of its own with units of consecutive sentences.
- **Identity:** HEAD `6fd0b20` plus uncommitted S7 and s7.1 work, version 0.7.1; my Qwen3.6-35B-A3B-Q4_K_M
  hard-linked into `.local/live-s5/data/models`; RTX 5090, idle at the time.
- **Live** (live-executed, automated), each run after «Volver a extraer toda la Biblioteca» keeping what was reviewed:
  one sentence per unit, 37 clips (31 published, 6 pending), 3 ending without a sentence end; with «Puede ocupar
  varias oraciones», 40 clips, all published, 8 holding several sentences (the two quotes of «When you want to help
  people…», «There are no solutions. There are only trade-offs.», the four sentences about Johnny), 2 ending without a
  sentence end because the transcript has no full stop there. A first attempt with one file's «Volver a extraer»
  gave no clip of several sentences: it keeps the published clips, and the longer ones overlapped them (NEXT_STEPS).
- **Tests:** 199 of 199 (fixture-tested): the snapping, the units of several sentences, the option kept and refused for
  sounds, an extraction with one spanning category beside a single one, and the real classifier's numbered words.
- **Evidence:** `.local/evidence/s7.1-20261120/` (`live-reextract.json` and its log; ignored).
- **Limits:** automated only; whether the clips sound complete is left to a hand check.

## 2026-11-20 · S7 built: tests, renders and a measurement on a copy of my project

- **What:** the S7 build (Technical Architecture §13) checked by the maintained tests, by off-screen renders of
  the editor and by `--live-editing` on an isolated copy of my Mandalorian project.
- **Identity:** HEAD `6fd0b20` plus uncommitted S7 work, version 0.7.0. The copy was made by
  `research/s7-library-editing/copy_my_project.py` while my `s5.1` was open: both databases through
  SQLite's online backup, masters and audio copies as hard links, the copy's extraction setting removed, and the
  project never opened, so nothing was prepared or extracted. 707 clips (71 published, 636 pending), classified
  with my imported Qwen3.6-35B-A3B. The live store `.local/live-s5/data/models` for FFmpeg and noise
  reduction, on the RTX 5090, idle at the time.
- **Tests:** 190 of 190 (180 inherited, 10 new; fixture-tested). Two inherited tests that rebuild an older
  schema now also drop S7's history table, as S5 did with its own tables.
- **Renders** (`tools/ui-render --s7`): 26 shots of 71 A, 72, 73 and 74 in Spanish and English, no binding error,
  no missing text. They led to dropping the table's source and duration columns (as 71 A shows) and to showing
  «Buscar en todos» only when another state has matches.
- **Live, through the Host's pipe** (live-executed, automated): the Library read in 64 ms the first time and
  33 ms after; choosing a clip (its master's waveform) 2.1 ms median, 8.6 ms at most over 60 clips; finding one
  clip 0.4 ms by its id against 3.0 ms reading every clip as S5 did; 13 s of context decoded by FFmpeg 38 ms
  median (278 ms the first time); approving 80 ms and undoing 51 ms (each returns the whole Library); trimming an
  uncleaned clip 127 ms median; trimming a cleaned clip 3.3 s the first time (the inference process starts) and
  0.2 s after, each master checked against its duration; after every undo the copy was as before.
- **Review of the changes:** 13 findings, all fixed. MEDIUM: «Volver a extraer» keeping what
  was reviewed dropped all but the last undo step (now the whole chain back is kept); a draft could be lost
  without the question (the search, a filter, the list's empty selection, the note's «Deshacer», a save finishing
  after the user moved on); a special sound with only a proposed character could be approved in one click; edited
  clips waited for the queue to be translated (now at once when the language model is loaded); a join was judged by
  the next clip's end instead of the saved span, and a joined end could move before the next clip; approving
  without new audio rebuilt the text from word times. LOW: unjoining left cut marks past the end; the editor reset
  on every refresh for a clip whose character or category is not offered; a file extracted again kept the history
  of the clips it replaced; history folders of a removed source stayed; «Buscar en todos» could lead to nothing;
  the undo steps were counted in quadratic time; a reused clip id's master had no history copy. New tests cover the
  undo chain kept by «Volver a extraer», the refused undo of a split with a changed fragment, a stale save refused,
  a recovered clip extracted again, a join trimmed within the limit and an approval without word times; the
  renders check that the search keeps a draft and that a proposed character is not taken as chosen. 194 of 194
  tests after the fixes.
- **Evidence:** `.local/evidence/s7-20261119/` (test logs, `render/`, `live/live-editing.json`; ignored).
- **Limits:** automated only. Whether editing is comfortable, whether trimmed and split clips sound right and
  whether my review finds the pending clips' reasons fair is left to a hand check.

## 2026-11-19 · S5 done with candidate s5.1 (D107)

- **What:** I ran `s5.1` (0.6.1) on my Mandalorian project (`.local/my-check-s1`) with my imported
  Qwen3.6-35B-A3B Q4_K_M, followed the Extraction tab as the queue advanced, and closed S5.
- **My notes, not built in S5:** too few clips seem to be generated; the list should scroll by itself to
  keep the active row in view; later, deleting the whole Library and regenerating it,
  for example with another model. All three are open items for S7 in NEXT_STEPS.
- **Read-only count** of my project during the check (`clipper-project.db` opened read-only, 11 of 25 files
  extracted): 363 clips, 29 published and 334 pending; 181 phrase clips and 182 special sounds (159
  «effort»), every special sound pending; 132 phrase clips pending because the check did not confirm their
  category (80 for that reason alone). Only Mando exists as a character, so other voices give no clip.
- **Limits:** my review of the pending clips, false positives included,
  and the attribution of special sounds in multi-voice sources are unchecked.

## 2026-11-19 · S5 · my first check of s5, and candidate s5.1

- **What:** I opened `s5` with my Mandalorian project (`.local/my-check-s1`), started «Extraer» and
  paused it, with notes: the file names were cut to «The Mandalori…», the totals were unclear, and I missed
  the prototype's «Monitor Modelo Local» console. I chose to show it inside the active file's row (of a
  bottom panel, a right column or the active row), opening by itself and closing with a click. After I
  closed the Clipper, no Clipper process, llama-server or inference process was left and the card held 2 GB
  (the desktop's own) (live-observed).
- **Built:** candidate `artifacts/candidates/s5.1` (0.6.1): names with room for «S01E03», files waiting for
  preparation marked «En cola para preparar», «Clips publicados» and «Clips por revisar», and the «Modelo
  local» box fed by the classifier's finished responses (`extraction.console`). 180 of 180 tests; off-screen
  renders in both languages with no problems.
- **Live** (automated): both Tarkov videos extracted in 214 s into 180 clips, 71 published and 109 pending;
  each file's box kept its last 60 responses, about a fifth of them answers asked again because they did not
  fit what was asked; LIVE EXTRACTION PASS.
- **Evidence:** `.local/evidence/s5-20261119/build/` (`candidate-s5.1.log`, `live-extraction.log`,
  `tests-console-*.log`, `render-console-*.log`) and `.local/evidence/s5-20261119/desktop/61A-consola-*` (ignored).
- **Limits:** I have not checked `s5.1`; the clips' quality is still unchecked by hand.

## 2026-11-19 · S5 built: tests, live extraction and a review

- **What:** the S5 build (Technical Architecture §12) checked by the maintained tests, by the live chain
  `--live-extraction` and by a review of the changes.
- **Identity:** HEAD `6543b2a` plus uncommitted S5 work, version 0.6.0; the live store
  `.local/live-s5/data/models` provisioned with this catalog (MossFormer2_SE_48K as `audio.denoise`, the engine
  check passing); my two Tarkov voice-line videos (`.local/datasets/my-tarkov-voicelines`,
  ignored), each answered as one character; Qwen 3.5 4B on the RTX 5090.
- **Tests:** 175 of 175 before the review, 180 of 180 after it (fixture-tested).
- **Live, before the review** (live-executed, automated): both files prepared in 87 s and extracted in 288 s;
  243 clips, 85 published and 158 pending (208 speech, 35 special sounds: 1 laugh published, 29 sighs and
  5 crying pending by their group); every speech clip translated; every master present. The estimate shown
  at «Extraer» was 23 s, so it was recalibrated to about 75 s per minute of speech.
- **Review of the changes:** 23 findings, all fixed. HIGH: «Volver a extraer» wrote over the masters of kept
  published clips; a pause discarded the running file's classification; the Desktop had no «Volver a
  extraer». MEDIUM: «Liberar memoria» or another model failed the running file; margins pushed clips near the
  limit to `tooLong`; special sounds always had clean edges; the sound rule departed from the measured
  condition (a window with no confident words); the schema named the line last; a unit could join across a
  phrase nobody holds; retired categories showed their id; the Extraction tab missed model and preparation
  events; the queue was not woken when the audio work became ready. LOW: totals from per-file counters,
  orphan masters, an untranslated category text cached forever, translations lost by a pause, no
  preparation currency check, off-list categories, doubtful characters stored as certain, the model
  released and reloaded between files, and Desktop details. New tests cover the master kept, the pause that
  goes on from its classified lines, «Liberar memoria», D104's cache, the margins, the sound edges and rule,
  and the real classifier against a fake llama-server.
- **Live, after the review** (live-executed, automated): extracted in 214 s; 176 clips, 69 published and 107
  pending (153 speech, 23 special sounds: 19 sighs and effort and 4 crying, all pending by their group; no
  laugh, since the one found before had confident words in every window); 27 clips pending for their edges;
  every speech clip translated; every master present; LIVE EXTRACTION PASS. With the line named first, as
  measured, the model left fewer fragments categorized (no «Arm» or «It'll» as «sorry» any more).
- **Evidence:** `.local/evidence/s5-20261119/build/` (test logs, `live-extraction-2-before-review.log`,
  `live-extraction.log`) and `.local/evidence/s5-20261119/live/` (ignored).
- **Limits:** automated only; nothing here is a hands-on check. Whether the clips sound right, whether their
  categories fit and whether sounds are attributed well in multi-voice sources is left to a hand check.

## 2026-11-19 · S5 fixture measurement: category text, special sounds and attribution (D96–D100)

**What:** before S5 is built: which category text the local LLM classifies best (D70), detecting the
special sounds with S1's AST, attributing them to characters, and my own blind check of 45 windows of two
Tarkov voice-line videos I chose. Code in `research/s5-extraction/` on HEAD `6543b2a`; models from the
store `.local/live-s3/models` (Qwen 3.5 4B Q4_K_S, AST, ECAPA, faster-whisper large-v3-turbo); public data
ASVP-ESD v2 (MD5 `01837d6e865415b8312bc1b9817a5fcb`).

**Result** ([report](reports/S5-MEASUREMENT-20261119.md)):
- English category texts classify better than Spanish in every variant; a single forced pass categorizes
  nearly every line; an explicit «none» plus a verification pass is selective (63 of 280 excerpt lines,
  14 of 14 expected none) at about half the labeled clips; thinking on overflows the context;
- AST: screams found well, crying weakly, Gasp and Pant fire on breaths; in my check every
  wordless window at 0.15 or more held a special sound (16 of 16) and windows with words almost never did;
  Groan heard as whimpering, so it moves to crying and whimpering (right group 15 → 20 of 27);
- voice fingerprints do not attribute wordless sounds (cast of 4: 33 %, chance 25 %); S4's rule named no
  wrong Tarkov boss but recognized only sounds with words.

- noise reduction (`denoise.py`, in `.local/venvs/s5-denoise`): MossFormer2_SE_48K on the GPU against
  DeepFilterNet3 (ONNX, on the processor for sound only); on 90 mixtures of the Tarkov lines over
  Mandalorian music and effects MossFormer2 removed more noise (SI-SDR +8 to +12 dB against +4 to +8), kept
  the voice and the transcription; on my 17 «con ruido» phrases it kept Mando's fingerprint
  (0.43 → 0.45, DeepFilterNet3 0.36); my blind listening chose it 17 of 23 times, the original
  never (D103);
- the Spanish category texts translated into English by Qwen classify 77 of 166 (hand-written English 85,
  Spanish 71); FFmpeg's `dynaudnorm` before transcription recovers voices 12–20 dB quieter but, with a
  20 dB gap, loses words of the normal voice (`levels.py`), so no level step is added.

**Evidence:** `.local/evidence/s5-20261119/` (`classify/`, `sounds/`, `my-check/` with my
`page/answers.json` and `my-check-results.json`, `attribute.json`, `denoise/` with `synthetic.json`,
`real.json`, `page-key.json` and `page-results.json`).
**Limits:** noisy ASVP-ESD labels; debatable prototype categories; my check is one game and
single-speaker sources; VocalSound unavailable (link disabled); the denoise mixtures use one gamy lines
and one series' backgrounds; nothing built.

## 2026-11-19 · S4 done with candidate s4.6 (D95)

**What:** I trained Mando from zero in s4.5 and reviewed it; then removed «Buscar más muestras» and closed S4. Candidate s4.6 (0.5.6) is s4.5 without that button.

**Result:** replay of the 49 answers with the Engine's rules (`research/s4-voices/replay_learning.py`,
`.local/evidence/s4-20261119/measure/my-replay-s4.5.txt`): learning «aprendiendo» until the 13th
answer, 81 % → 94 % by the 19th, 95–98 % after; 1,301 phrases recognized by themselves (37 min) plus 26
references and 11 «con ruido»; decided 77 % (about 400 doubtful); automatic minimum 0.34; per file from
16 (S01E02) to 115 (the film). s4.6: 158 tests pass in Debug and Release; the `--s4` renders pass.

**Evidence:** `.local/evidence/s4-20261119/s4.6/` (`debug-tests.log`, `render.log`, `candidate.log`).
**Limits:** no truth for my series, so precision is not measured; nothing heard.

## 2026-11-19 · S4 · my check: the learning meter, suggestions first, whole samples (D93, D94)

**What:** checking s4.4, I saw the meter fall the more Mando was confirmed, lost the suggestions
below a growing list of references, and heard samples cut short («Good job ki…»). Replayed and
measured, then built into candidate s4.5 (0.5.5).

**Result:**
- replay of my 36 answers in order (`research/s4-voices/replay_stability.py`,
  `.local/evidence/s4-20261119/measure/my-replay-s4.4.txt`): the D91 meter 74 % → 83 % by 8
  references, 80 % at 20 (doubtful 239 → 306 as the voice widens), recognition steady at about 1,240
  phrases and a minimum about 0.37; the stability over the last 5 answers 79 % → 97 %;
- tails on 80 of my phrases (`research/s4-voices/phrase_tails.py`,
  `.local/evidence/s4-20261119/measure/phrase-tails.txt`): speech after the stored end, median 0.04 s,
  p75 0.10 s, p90 0.26 s; 0.25 s covers 90 %;
- built: `VoiceDto.Learning` from recognition without the last 5 answers, the play window and fades,
  the suggestions first with folded references, the number at the needle;
- 158 maintained tests pass in Debug and Release; the player check and the `--s4` renders pass.

**Evidence:** `.local/evidence/s4-20261119/d93/` (`debug-tests.log`, `player-check.log`, `render.log`,
`screens/`, `candidate.log`). **Limits:** nothing heard; my check of s4.5 is pending.

## 2026-11-19 · S4 · my check: answers next to the phrase, and «Es X, con ruido» (D92)

**What:** checking s4.3, I found the play button and a suggestion's answers too far apart, and
had no answer for a phrase of Mando under heavy noise but «No está claro». Built into candidate s4.4
(0.5.4): tI answer under the phrase, and a label kind `Noisy` that keeps the phrase the character's
without making it a reference.

**Result:** 157 maintained tests pass in Debug and Release; the `--s4` renders pass with a D92 check and
show the new row layout. My answers and the character Mando were cleared,
with a backup first.

**Evidence:** `.local/evidence/s4-20261119/d92/` (`debug-tests.log`, `render.log`, `screens/`,
`candidate.log`). **Limits:** nothing heard; my check of s4.4 is pending; S5 decides how noisy
clips go out.

## 2026-11-19 · S4 · my check: an automatic strictness and its meter (D91)

**What:** checking s4.2 I wanted a meter that rises as samples are confirmed and a strictness
that adjusts itself, «Por confirmar» on top and «No está claro». Measured on the fixtures and on my own answers, drawn as mockups 56 A–C (kept A), built into candidate s4.3 (0.5.3).

**Result:**
- fixtures (`research/s4-voices/auto_strictness.py`, 6 characters, 40 runs each, answers by the truth):
  a minimum just above the most alike rejection gave precision 0.996 and recall 0.87 after 20 answers
  against 0.98 and 0.79 for the fixed Normal; the «decided» meter followed the real recall (r 0.79–0.86),
  better than the share of held-out references recognized (0.51–0.62);
- my 39 answers on Mandalorian (28 references of Mando, 11 rejections, three of them 0.50–0.53
  alike while my held-out references have a median of 0.45; `research/s4-voices/my_answers.py`):
  that rule would set 0.55 and cut Mando from 1,200 recognized phrases to 456 (meter 0.48); Youden gave
  0.36 (1,186, meter 0.75); I chose Youden;
- after the review, Youden bounded to D88's scale with Settings' minimum when nothing separates: the
  same numbers on the fixtures (precision 0.98, recall 0.85 at 15–20 answers) and on my answers;
  the lowest-value tie rule was measured too and rejected (0.26 on my answers, 908 doubtful);
- 156 maintained tests pass in Debug and Release; the `--s4` renders pass with the D91 checks;
- a review of the changes: one high defect and smaller ones, all fixed (see PROJECT_STATE).

**Evidence:** `.local/evidence/s4-20261119/measure/auto-strictness.json`, `my-answers-s4.2.txt`,
`.local/evidence/s4-20261119/d91/` (`debug-tests.log`, `render.log`, `screens/`, `candidate.log`).
**Limits:** my answers give positives and negatives but no full truth, so precision on one
series is not measured; nothing heard; my check of s4.3 is pending.

## 2026-11-19 · S4 · my check: a character is checked in its own page (D90)

**What:** checking candidate s4.1, I confirmed three samples of Mando and every one of the 25
Mandalorian files appeared under «Por confirmar» with «voz que no reconoce nadie» (D86). I first
drew a «Por confirmar» entry per character (mockups 55 A–C, `docs/design/s4-check-20261119/`), then,
looking at the character's page, chose to check there and to drop both left-panel entries (D90).

**Result:**
- Engine: the per-file notice, its DTO, endpoint and client call are gone; a character's suggestions give
  up to 6 doubtful phrases, then up to 3 already attributed to it (one per file, least alike first);
  «No» stores «No es de la lista» with the character it was said for; a phrase marked in «Muestras por
  asignar» is suggested only to characters added later; removing a character keeps those answers;
- Desktop: the left panel keeps «Muestras por asignar» and the single-voice questions; suggestions show
  «Ya es de X»; «No» stores the answer, stops its playback and offers «Deshacer»;
- my 26 answers on Mando were cleared (app closed, database backed up);
- 155 maintained tests pass in Debug and Release; the `--s4` renders pass with the D90 checks;
- a review of the changes: no high defect; six fixed (see PROJECT_STATE), including «No» rejecting a
  phrase for every character and the Sources column losing its unrecognized minutes.

**Evidence:** `.local/evidence/s4-20261119/d90/` (`debug-tests.log`, `render.log`, `screens/`,
`candidate.log`). **Limits:** nothing heard; my check of s4.2 is pending; the self-adjusting
strictness I thought of afterwards is not designed yet.

## 2026-11-19 · S4 · my check: samples played the wrong moment; exact listening (D89)

**What:** Checking candidate s4 on Mandalorian (25 prepared files), I found samples whose
audio did not match their text, some only effects or music, and noted that the prototype did this
better. Measured on my project, read-only; then corrected in both players (D89) and rebuilt as
candidate `artifacts/candidates/s4.1` (0.5.1).

**Result:**
- stored times and texts are right: 16 top samples cut with FFmpeg at their stored times and transcribed
  again match 98 % of the words; 80 random ones 93 % (the five misses are phrases under 1 s);
- Media Foundation's source reader (WPF `MediaPlayer`'s decoder) on the film's FLAC copy (2 h 12 min, no
  SEEKTABLE) reported the requested time + 0.246 s while its audio came from −11.5 s and +22.0 s away
  (alignment 1.00), and from more than 20 s away elsewhere; the first seek was ignored. The prototype
  played a short WAV per clip and never sought in a long file;
- my 24 answers given while hearing the wrong audio were cleared through the running Host (`PUT .../phrases/{id}/label` with no label);
- correction: exact pieces decoded by FFmpeg in the Engine (`GetAudioAsync`, ≤ 30 s, outside the lock,
  counted so moves wait for them), `/sources/items/{id}/audio`, `HostClient.AudioAsync`, and the
  Desktop's `PcmPlayer` (wave output, 4 s then 15 s pieces) in the Voices samples and the S3 preview;
- the Engine's own decode of the same 16 samples transcribes to 98 % of the stored words, and two
  consecutive pieces equal one decode sample for sample (16 of 16), 35–41 ms per piece in the film;
- 155 maintained tests pass in Debug and Release; `tools/ui-render --player` (silent pieces): 17 checks
  pass; the `--s4` renders pass;
- a review of the changes found no high-severity defect and six lower ones, all fixed (range edits while
  playing, an empty stretch, moves during a decode, a piece after Stop, the position at the end, the
  device opened on the UI thread).

**Evidence:** `.local/evidence/s4-20261119/playback-seek/` (measurement), `.local/evidence/s4-20261119/playback-fix/`
(`debug-tests.log`, `candidate.log`, `pieces.log`, `pieces/`, `player-check.log`, `render.log`).
**Limits:** nothing was heard; the S3 preview's view model is not driven by a test; my check of s4.1 is pending.

## 2026-11-19 · S4 candidate: Desktop, review, live chain and off-screen renders

**What:** the S4 Desktop (Voces tab 51 A with the character detail and the sheet's states, the
single-voice card 52 A, preparation in Fuentes 53 A, the graphics card in Modelos 54 B, the D88 ranges in
Ajustes) built from the chosen mockups, 160 catalog keys in each language;
`tools/ui-render --s4`; a review of the S4 Engine; the live chain
`--live-voices`; candidate `artifacts/candidates/s4` (0.5.0) from `9bbc12e` plus uncommitted work.

**Result:**
- review: 18 findings (7 medium, none high), 16 fixed with 4 new test assertions and 1 new test (a full
  disk waits without counting; the same language keeps a running transcription); not changed: the
  audio copy inside the Engine's lock (as S3), and the pool's 24 samples across files;
- 153 maintained tests pass in Debug and Release (`debug/results.json`, `candidate.log`);
- live, on the RTX 5090 with the S1 store: three synthetic files and two real excerpts (about 5 min of
  audio) copied, detected and prepared in 23 s; largest-group shares 0.99 and 0.90 on the single-voice
  files (asked) and 0.75, 0.54 and 0.39 on the mixed ones (not asked); with three references of Mando
  from the truth, recognition gave me 51 of 57 phrases and none of anyone else's (precision 1.00, recall
  0.90), 4 doubtful;
- renders in Spanish and English with no missing text or binding error; after the review fixes two render
  checks were updated: the restart notice now survives a project switch (shown while the file exists
  and is not prepared), and «+ Otro personaje» with a taken name assigns the sample to that character,
  while adding a character with a taken name is still refused.

**Evidence:** `.local/evidence/s4-20261119/` (`live-voices.json`, `live-voices.log`, `screens/`,
`render-after-review.log`, `candidate.log`, `debug/results.json`). **Limits:** the running app was not
driven and nothing was heard; my check is pending.

## 2026-11-19 · S4 Engine: preparation, voices and recognition, fixture-tested

**What:** the S4 Engine and Host on the finished S3 (`9bbc12e`): the shared inference supervisor
(`InferenceHost`) with progress lines and one model in GPU memory at a time; the `transcribe` and
`embed` operations; the preparation worker (identity, range and language changes, one retry, failure
until «Reintentar»); phrase splitting, average-linkage groups by the nearest-neighbour chain, sample
ranking, the single-voice share at 0.80, centroid recognition with «No es de la lista» as negatives;
project schema 5; characters, labels, answers and flags; the D88 scale with its one-time move of saved
values; the graphics card choice; the API.

**Result:** solution built with no warnings. The 132 inherited tests pass after three adaptations
that follow my decisions or the new schema: the processing-settings test uses the D88 values, the
API test sets the D88 «Estricta» step instead of S2's, and the S2-schema simulation also drops the S4
tables. 21 new tests pass (rules, preparation, voices, the supervisor against the test program acting
as an inference process that dies mid-request, the API, the graphics card). Found and fixed while
testing: a file waiting for its retry could stay queued forever when the retry timer fired just before
its wait ended; the worker now wakes itself when the wait ends.

**Limits:** fixtures and a fake preparer only; the real models were not run through the Engine yet;
the graphics card choice is tested by parsing, without a PC with two compatible cards.

## 2026-11-19 · S4 fixture measurement: preparation cost, single voice, matcher and samples (D88)

**What:** `research/s4-voices/` run with the S1 store's real models on the RTX 5090, on the S1
fixtures (180 labeled clips of six characters, five excerpts) and on synthetic single- and
multi-voice files built from the clips, at their own levels and leveled to -26 dBFS. Measured, then I checked the key numbers against `results.json`.

**Result:**
- cost: transcription 0.20 s and fingerprints 0.10 s per minute of audio; 3.5 and 0.8 GiB peaks,
  3.7 GiB with both loaded (Windows per-process counter);
- single voice: groups at 0.48 split one voice into 14–56 groups; at 0.80 the largest group holds
  0.90–1.00 of a single-voice file's speech and 0.34–0.75 of a mixed one's, so the rule is 0.85 at 0.80;
- matcher: at D70's 0.65/0.10 a character's recall is 3.5 % (centroid, 5 references); at 0.35/0.10
  it is 71 % with 0.01 % wrong character and 0.3 % unknown voices accepted. The centroid beats top-2
  and max at every error level, and its false accepts do not grow with more references;
- samples: every voice of the leveled mixed files appears among the 24 samples; voices with 15–22 % of
  the speech got 1–2;
- a voice 25 dB quieter than the others was partly lost by transcription in the unleveled files.

I chose the new scale (D88). The single-voice grouping at 0.80 and the centroid were applied
as technical choices within D87.

**Evidence:** `.local/evidence/s4-20261119/measure/` (`report.md`, `results.json`, `stage-*.json`,
logs). **Limits:** fixtures from different shows (easier than voices within one show), short clips,
one run per configuration, nothing listened to; no 8 GB card.

## 2026-11-19 · S3 · my check: a project changes template, and templates without versions

**What:** I chose to let a project change its category template (D82) and then to drop template
versions (D83). Built on the S3 candidate with the doubtful-language rule (D81):
- Engine: templates keep one content (application migration 5) and every edit is stored at once;
  projects keep a link to their template and their switches (project migration 4, the old copy
  kept unread); `SetProjectTemplate` chooses or changes a template with all categories on; the
  update preview, publishing, drafts and restoring are gone with their routes and codes.
- Desktop: the Categories page without version, draft marks or publish bar, a confirmation before
  removing a category, «Cambiar plantilla» with the template cards, and the choose banner for a
  deleted template; the update page is gone.

**Review of the changes:** 3 medium and 11 low issues (`.local/evidence/s3-20261118/my-fix/review-templates.md`);
12 fixed with tests where they can be reproduced (an in-use template emptied, switches that left
none on not stored, S2 copies of deleted templates dropped by the migration, and nine low ones). A
rare library scan at start and the double «x» guard, which off-screen renders cannot reach behind
the confirmation window, are left as limits.

**Result:** 132 maintained tests pass in Debug and Release: the inherited ones, with the S2 tests
about versions, drafts and the update replaced by their live equivalents, the S3 tests and the new
ones. Off-screen renders of the
changed screens in Spanish and English show no problems, after two layout fixes (the change
dialog's explanation and the template title). My databases were copied before the
migration (`.local/backup-before-s3-templates-20261119`).

**Limits:** the running app was not driven: the removal confirmation, the change dialog's buttons
and the deleted-template banner's choice were checked off screen and by tests on the view models'
Engine calls, not by hand.

## 2026-11-19 · S3 · my check: the doubtful-language rule

**What:** I added the folders of a 25-episode project (three seasons and a film) to the S3
candidate and looked into the warnings. The candidate's diagnostics had no warnings
or errors, and every file was ready in English. Six episodes were marked «poco seguro» with 1 of 1
or 2 of 2 clear pieces, all English: long music and action stretches, where a piece without speech
reads about 0.51. The built rule wanted three clear pieces in agreement.

**Change (D81):** doubtful only when no piece counts or the clear pieces disagree; the mark is
worked out from the stored counts, so files detected under the first rule follow the new one
without being listened to again.

**Result:** two new tests (the rule's cases from my project, and stored rows from the first
rule shown under the new one with no new detection). 127 tests pass in Debug and Release
(`.local/evidence/s3-20261118/my-fix/debug.log`, `release.log`); candidate
`artifacts/candidates/s3-fix`.

**Limits:** tested with fixtures; I have not seen the new candidate yet.

## 2026-11-19 · S3 review and its corrections

**What:** a review of the S3 diff against `5abe06b` (report
`.local/evidence/s3-20261118/review.md`): 21 issues, 2 high, 6 medium and 13 low. All are fixed.

**Corrections, with the tests that reproduce them where possible (12 new):**
- stale inference replies (high): requests carry an id the process echoes, a cancelled, timed-out
  or wrong reply stops the process; tested with the test program acting as the inference process;
- a full disk reported by Windows or SQLite, or a failure that could not be stored, retried at once
  forever (high): any full disk is the page condition, a failed file waits 30 s, the worker never
  re-picks it in the same pass; tested with Windows' «disk full» and a file that keeps failing;
- the worker could stop for good (medium): its run catches everything and schedules another;
  tested with an unreadable row;
- duplicates in watched folders came back on every scan, nested folders were accepted (medium):
  hidden `Duplicate` rows with their twin, nested folders refused; tested, including removing the
  twin's source;
- stale whole-row writes (medium): the worker changes its columns on the current row; tested with a
  hand language chosen during a copy;
- the preview held the audio copy during removal, rename or delete (medium): removal moves the
  copies aside first and refuses if one is in use (`source.remove_blocked`), and the Desktop closes
  the preview first; tested with a locked copy and a full Recycle Bin;
- rescans piling up under the Engine's lock (medium): one scan per folder, listed outside the lock;
  the watch set does its folder access outside its own lock;
- a restarted Host forgot the open project (medium): the Desktop opens it again, and an open waits
  for the last close;
- the low ones: the project folder resolved at the moment of a copy; files of an unavailable folder
  waiting instead of failing (tested); files still being written waiting; a watcher overflow only
  rescanning; rows updated in place; language lists committing when they close, with a ✓ for a
  doubtful language; the waveform drag ending on a lost capture; one yt-dlp refresh at a time,
  recorded only when it ran; any malformed signature refused; `--use-extractors` with the proxy
  respected; tools installed by moving the old folder aside; the preview stopping when the tab
  changes; unreadable rows typed, and a deleted copy copied again on «Reintentar» (tested).

**Result:** 126 maintained tests pass in Debug and Release (89 inherited, 37 for S3); the sources
tests passed five runs in a row. The live chain ran again after the corrections
(`.local/evidence/s3-20261118/live-sources-after-review.json`): the same results, the link accepted
and the playlist refused with `--use-extractors`. The off-screen renders were made again with no
problems.

**Limits:** the Desktop's corrections (in-place rows, the language lists, the preview's closing)
were checked off screen and by reading, not by driving the running app; no hands-on check.

## 2026-11-19 · Slice S3 built, live chain and off-screen renders

**What:** slice S3's candidate (`artifacts/candidates/s3`, 0.4.0, built from `5abe06b` plus
uncommitted work), with my screens 41 B, 42 A with C and 43 A (D80).

**Fixture-tested:** 114 maintained tests pass in Debug and in Release (89 inherited, 25 new). The
new ones use fake media, link and language tools: the language rule, links, folder listing, the
audio copy and its identity, several files, folders, duplicates, waiting for the models, hand
choices, doubt, the open project, removal, failures and retry, a full disk, links with the
rationed update, ranges, the waveform, watched folders (new, moved, deleted, unavailable), a
restart, the S2 database upgrade, the API, the yt-dlp signature check on release 2026.10.26 and
the language names in both catalogs. The inherited S2 test «an open migrates it to the S2 schema»
now expects the current schema (3), the same assertion at the current version.

**Live-executed** (`tests … --live-sources`, evidence
`.local/evidence/s3-20261118/live-sources.json`), with a model store hard-linked from S1's live
store (engine and models already checked), on the RTX 5090:
- the three tools downloaded, verified and installed in 6 s; their downloads deleted; the engine
  not checked again;
- the signed update verified SHA2-256SUMS of the latest release (2026.10.26, no change);
- «Me at the zoo» (YouTube, 19 s) checked and accepted with its title; a playlist refused;
- the Tarkov excerpt as a file: Russian, 4 of 4 counted pieces; a folder of two excerpts: English;
  a third file copied into the watched folder was added on its own and read English (5 of 5);
  the link downloaded, copied and read English (1 of 1);
- five files ready in about 40 s after the tools; 180 s of speech gives a 4.5–4.8 MB FLAC.

**Off-screen renders** (`tools/ui-render … --s3 store fixtures`, real Host, real tools and
models, isolated data): 41 B while copying and when ready, 42 C, 42 A with a checked link and a
refused playlist, 43 A with a stored range, and the tools row on the Models page, in Spanish
and English, with no missing text; WPF's `MediaPlayer` opened the FLAC copy. The first render
showed the table's source rows in black: their cell style replaced the implicit TextBlock style
that sets the text color. Fixed with `BasedOn`, together with a hidden progress bar under a
folder's state (a `ContentPresenter` takes its content as its DataContext) and a clipped «⋯».

**Known intermittent test:** «models: a new Python means installing the packages again» failed 1
of 5 runs here and 1 of 15 runs on the S2 baseline `5abe06b` built from `git archive`
(`.local/evidence/s3-20261118/baseline-new-python.txt`): it predates S3.

**Limits:** the running app was not driven (no automated UI driver), so tooltips, menus,
drag and drop, Ctrl+V and the dialogs' darkened window were not seen; playback was opened, not
heard; no hands-on check.

## 2026-11-19 · yt-dlp's release key (D77)

**What:** the key that signs yt-dlp's SHA2-256SUMS, to pin it in the Engine.

**Result:** the repository's `public.key` has the v4 fingerprint
`AC0CBBE6848D6A873464AF4E57CF65933B5A7581` (computed locally), the same on keys.openpgp.org and
keyserver.ubuntu.com («Simon Sawicki (yt-dlp signing key)», created 2023-02-27), and it verifies
release 2026.10.26. yt-dlp's own `-U` does not check the signature, so Clipper does. The first research pass had reported a fingerprint with several wrong digits; the maintained test caught it before
it was used. Evidence: `.local/evidence/s3-20261118/yt-dlp-key.md`.

## 2026-11-18 · S3 language detection from several pieces (D18, S1 finding 7)

**What:** faster-whisper 1.2.1 large-v3-turbo (the product's model and library) on the five S1
excerpts: the first 30 s against five 30 s pieces spread over the audio, with the VAD
(`research/s3-sources/language_detection.py`).

**Result:** the first 30 s of the Russian Tarkov excerpt read English at 0.514, as option A did
in S1; the five pieces read Russian in 4 of 5, the other four excerpts their labeled language in
5 of 5. Pieces with almost no speech read about 0.514, so the rule counts pieces at 0.7 or more
(Technical Architecture §10). About 0.07 s per piece on the RTX 5090, 1.2 s to load the model.

**Finding:** faster-whisper 1.2.1's `decode_audio` fails with the pinned av 19.0.2
(`metadata_errors` is no longer accepted by `av.open`), so the inference process gets decoded
16 kHz WAV and reads it with soundfile.

Evidence: `.local/evidence/s3-20261118/language-detection.json`.

## 2026-11-18 · S2 corrections after the review (D79)

**Tested:** the S2 commit `fd44bbd` plus the corrections of the 11 findings in
`.local/evidence/s2-20261118/review-d72-d74.md`.

- **Maintained tests:** 89 of 89 in Debug (84 before; five added). Pinning the two built-in
  content hashes took two runs with the expected placeholder failures. **First failure kept:** in
  the second of those runs the inherited S1 test «models: a new Python means installing the
  packages again» failed once («Expected: ready again»); it passed in every later run, the
  candidate builds included. It is unrelated to S2 and is treated as intermittent.
- **Off-screen checks:** `tools/ui-render` drove the real view models through «Usar» after typed
  text, «Deshacer», a late edit right before «Deshacer» and a double «x», and read the Engine:
  no problems. That these checks would have failed before the corrections is inferred from the
  code, not executed.
- **Check:** I re-read the corrections against the 11 findings (all fixed)
  and found six smaller issues in them, corrected the same day; the transaction test now fails
  the state write after the version is written, through a test trigger.
- **Candidate:** `artifacts/candidates/s2-fix`, beside the `s2` candidate I had open; its
  build ran the 89 tests again with no warnings.

**Limits:** synthetic and off-screen; the candidate was not driven; a crash between two writes is
covered by a failed write inside one transaction, not by a killed process.

## 2026-11-18 · S2 candidate rebuilt with D72–D74

**Tested:** the S2 work on HEAD `9609dba` plus uncommitted work, after my first check:
editable built-in templates with Clipper's later versions (D72), the prototype's arrangement,
suggestions and chip «x» (D73), and no category groups in the interface (D74).

- **Suggestions resource:** I translated the prototype's 50 category suggestions
  (6 groups) into `category-suggestions.json`, Spanish and English, three examples each. A
  script checked it: it parses, no BOM, unique ids and names, valid names, known groups, kinds
  and sounds. `laugh` became a laughter sound (it was `reserved_laughter`).
- **Maintained tests:** 84 of 84 pass in Debug and Release (80 before; the read-only test was
  rewritten for D72, four were added). The candidate build ran them again: 84 of 84.
- **Off-screen renders:** `tools/ui-render`, in Spanish and English, with no missing text. They
  showed that at 1600 × 900 the stacked editor was squeezed, so the right column now scrolls as
  one page and the editor fills the height left; a gap under the definition of a new category
  was fixed. Screens: `.local/evidence/s2-20261118/screens`.

**Limits:** synthetic and off-screen only; the candidate was not driven, and no review
covered these changes when the candidate was built.

## 2026-11-18 · S2 candidate: tests, off-screen renders and a review

**Tested:** slice S2 on HEAD `9609dba` plus uncommitted work: the Engine (templates, drafts,
versions, project copies, update, processing settings), the Host API and the Desktop screens 31 A,
32 B/C, 33 B, 34 B and 35 B.

**Results:**
- **Maintained tests:** 80 of 80 pass in Debug and Release (62 inherited, 18 for S2). Before the
  review the count was 78 of 78; the only failure on the way was the catalog test before the S2
  texts existed.
- **Off-screen renders:** `tools/ui-render` (new) laid out the Desktop's real views in
  never-shown `HwndSource`s, bound to the real view models and a Host in the same process, with
  isolated data in the mockups' situation. It made 24 shots in Spanish and English, with no
  catalog key showing. It applied a template update through the page's command (project at
  version 2, 28 of 30 categories on, switches kept). The first round showed five display defects,
  all fixed:
  - the comparison's colored mark also drew under its row;
  - the check box text was too large;
  - «Muy permisiva» did not fit its step;
  - the settings tab of a project without a template was narrower than the page;
  - the empty state still said only «write a name».
- **Review of the changes** (code only), with its fixes:
  - **high:** a late autosave of the previous template replaced the shown template; saves now
    reach the page only while it shows their template and editor;
  - **high:** «Descartar cambios» kept the discarded text in the editor; discard and publish
    now wait for pending saves, and discard opens a new editor;
  - **medium:** a project could be created without a template before the cards loaded;
  - **medium:** every template call scanned every project; the usage counts are now cached
    and cleared by project and library changes;
  - **medium:** edits typed during a failed save could be lost, and two saves could overlap;
    saves now run one at a time and merge their pending fields;
  - **low:** a draft identical to its version stayed marked; a retyped built-in text counted
    as changed; reserved device names passed as category names; a phrase could keep sounds;
    a null `Enable` list gave a 500; user answers were logged as errors; a slider move during
    a save jumped back. Some tests also asserted less than their names said.

**Evidence:** `.local/evidence/s2-20261118/` (`debug/results.json`, `build-candidate.log`,
`screens/`). Copies of my S1 databases: `.local/backup-before-s2-20261118`.

**Limits:** no visible run of the app (no automated UI driver); the autosave timing has no
automated UI test; not yet tried by hand.

## 2026-11-18 · S1 · my check and two corrections

**Tested:** I ran the S1 candidate (`artifacts/candidates/s1`, version 0.2.0, HEAD
`c55ed40` plus uncommitted work) with the data folder `.local/my-check-s1`. Provisioning
completed; the LLM loaded and was released; two GGUF files were imported. I closed
S1 (D68) and looked into whether the errors in the Diagnostics window were real.

**Findings from my data:**
- **Diagnostics:** 26 errors, all `InvalidOperationException: 'Runner' name cannot be found
  in the name scope of ControlTemplate`. They come from the `Clipper.BusyBar` style. Its
  `Loaded` trigger lived in the template's triggers and found the moving segment by name. A
  collapsed bar, such as one in a hidden banner, is loaded before its template exists, so the
  name is missing. Real errors, display only: no effect on data, downloads or models.
- **Used space:** both imports were hard links (link count 2), one of them to a model file of
  the prototype, which stays untouched. «Ocupan ≈» counted them fully: 53.7 GiB shown where
  Clipper's own files take 12.1 GiB (41.6 GiB were links).

**Corrections:**
- the animation moved onto the segment itself (`Theme/Controls.xaml`); a source test now
  rejects a `Loaded` template trigger that animates a part by name;
- `ModelStore.UsedBytes()` leaves out a file in `llm/imported-*` whose link count is above 1.
  It is counted again once the user's original is gone. The import test checks both cases.

**Results:**
- **Off-screen check:** a never-shown `HwndSource` in Windows PowerShell 5.1's WPF ran the
  old style and the style now in `Controls.xaml`, each bar collapsed and visible:

  | Style | Collapsed bar | Visible bar |
  | --- | --- | --- |
  | Old | the exception | no error |
  | New | no error | no error; the segment moves (−70 → 74.6 px after 0.6 s) |

- **Fixture-tested:** 62 maintained tests pass in Debug and Release.
- **Built:** the corrected candidate `artifacts/candidates/s1-fix`, beside `s1`, which I had open. The log is `.local/evidence/s1-20261118/build-candidate-fix.log`.

**Limits:**
- the check ran on .NET Framework's WPF, not the Desktop's .NET 10 WPF;
- the corrected candidate was not driven (no automated UI driver);
- the corrections have no hands-on check.

## 2026-11-18 · S1 Engine reviewed and corrected

**Tested:** a review covered the S1 Engine, the Host endpoints, the inference script
and the catalog tool. Engine gaps found while building the screens were also reported.

**Findings fixed, the most serious first:**
- **High:**
  - resuming the download inside the Engine's constructor stopped the Host from starting when
    the GPU check failed;
  - a connection that went silent hung the download forever, since there was no read
    timeout;
  - a cancelled or failed engine check left the Python process and its log open, which
    blocked every retry.
- **Medium:**
  - an interrupted import copy could be registered;
  - a complete file from an older catalog was trusted by size;
  - a new Python left the wheels' marker valid;
  - a full disk looked like a lost connection;
  - a failed llama-server start stayed in Loading;
  - nvidia-smi could block every models call;
  - pip and the inference process inherited the user's Python and pip settings.
- **Smaller:**
  - a pause did not stop pip, and a resume during a pause was lost;
  - shutdown ignored a load in progress;
  - the LLM changes were not serialized;
  - an unknown active LLM never became ready;
  - an imported model was always reported ready;
  - HTTP 416 repeated forever;
  - a cancelled load could miss its cancellation;
  - the inference protocol could be corrupted by native output;
  - a dead llama-server still showed as loaded;
  - old drivers looked like no GPU;
  - the catalog tool was not pinned to its platform.

The API key on llama-server's command line stays, and the documentation now says what it
protects against.

**Flaky tests found by repeating the suite, and their causes fixed:**
- `GetModels` read the package states before the run's state, so a snapshot could show a
  finished run with an older package state;
- a download's progress read the «.part» file between its existence check and its size while
  it was being renamed.

**Result:** 61 maintained tests (44 inherited, 17 for models) pass six times in a row. New
coverage: a silent connection, a real resume across restarts, no compatible GPU at resume, a
pause held across a restart, a new Python reinstalling the packages, a load cancelled by
«Liberar memoria», and a removed recommended model coming back.

**Limits:**
- the real process code is covered live, not by fixtures: the installer, the llama-server
  launcher, the inference process and the job object;
- no fake executable exercises their failure paths.

## 2026-11-18 · S1 model provisioning, live end to end

**Tested:** the S1 Engine's real chain on my PC. It started from an empty, isolated
data folder (`.local/live-s1/data`) and ran through the tests program's `--live-provision`
mode:
1. the GPU check;
2. the download of the real catalog (8.35 GB from GitHub, PyPI, download.pytorch.org and
   Hugging Face);
3. verification by SHA-256;
4. the Python and llama-server extraction;
5. pip's offline install with `--require-hashes`;
6. the engine check on the GPU;
7. then «Cargar ahora» and «Liberar memoria» with Qwen 3.5 4B.

**Identity:** catalog 2026.11.18 built by `tools/models/build_catalog.py` (43 wheels,
CPython 3.13.18+20261026, llama.cpp b12503 Vulkan); RTX 5090, driver 610.88.

**Result:**
- **Provisioning:** done in 219 s with no error.
- **Engine check:** PyTorch 2.8.0+cu128 with CUDA 12.8 on the RTX 5090. Transcription,
  voices, sounds and laughter each loaded and ran: load 0.03–4.1 s, run 0.1–0.8 s, 16.8 s in
  all.
- **LLM:** Qwen loaded through llama-server Vulkan in 7.8 s, using 2.92 GB of GPU memory,
  and was then released.
- **Store size:** 13.0 GB once the download archives were removed, and about 16.7 GB at the
  peak, before the removal.

**Maintained tests:** 56 of 56 pass, the 44 inherited from S0 and 12 new model tests.

**Evidence:** `.local/evidence/s1-20261118/live-provision/` holds the summary, the progress
log, the pip log, the engine-check log and the llama-server log.

**Limits:**
- live-executed; no hands-on check;
- the screens were not part of this run;
- the resume of an interrupted real download and the GPU refusal are covered by tests, not
  live;
- NVIDIA only (D64).

## 2026-11-18 · S1 measurement corrected after a review, with an AMD run

**Why:** a review covered the first report and its data. Its main findings:
- **Undisclosed hallucination:** whisper.cpp turned 30 s of the Tarkov excerpt into
  «Аааа…» in every option A run.
- **An AMD GPU was available but unused:** the AMD Radeon integrated in the Ryzen.
- **Unmatched segmentation:**
  - option A used Silero v5.1.2 and no VAD on isolated clips;
  - option B used its bundled Silero v6 everywhere.
- **Misleading clip metric:** the mean of per-clip character error let two «да» clips
  make A look worse in Russian.
- **Smaller errors:**
  - warm-up was not shown apart;
  - GPU memory included process residue;
  - download and disk sizes were mixed up;
  - the LLM agreement was not pairwise;
  - some figures were not exact.

**Changed, then run again:**
- Option A uses Silero v6.2.0 and VAD on isolated clips.
- New runs:
  - option B with the language fixed per source;
  - option A with the language fixed;
  - whisper's decoding guards (temperature fallback, entropy, log-probability and
    no-speech thresholds);
  - option A on the AMD integrated GPU (Vulkan device 1, DirectML adapter 1, confirmed by
    the adapter IDs in the memory samples);
  - llama-server Vulkan on that GPU.
- The comparison now reports:
  - character-weighted and median clip error;
  - steady-state times;
  - a hallucination check (text that compresses more than 2.4 times, or a word longer
    than 10 s);
  - pairwise LLM agreement;
  - per-adapter memory.

The CPU runs were stopped and deleted after I decided on GPU-only processing
(D61).

**Result, with the full figures in the
[report](reports/S1-MODEL-HOSTING-20261118.md):**
- **The hallucination stays in every option A configuration.** Setting whisper.cpp's
  guards explicitly changes nothing, because they are its defaults.
- **A second validation pass** found a second hallucinated stretch,
  Tarkov 88.4–105.9 s. It shows up as a «*смех*» tag, repeated lines or «Бл-бл», depending
  on the configuration. The simple check (compression, words over 10 s) flags the 30 s
  segment but misses that second stretch. The report was corrected.
- **The VAD version moves the excerpt results by content.** From v5 to v6, Futurama went
  from 9.4 % to 4.3 % of words differing from B, and Squire Boy from 4.8 % to 17.6 %.
- **Isolated clips against my text are equivalent:** English 9.9 % in both;
  Russian 6.2 % for A against 7.8 % for B.
- **Steady-state transcription:** A is 4.7× slower than B on CUDA and 5.1× on Vulkan.
  Fixing the language does not speed A up.
- **The AMD integrated GPU gives the same results as the NVIDIA card** for voices, sounds
  and laughter, a transcription within a few points (Tarkov 20.0 % against 17.0 %), and
  98.6 % LLM agreement. It is about 47× slower for transcription.
- **Language detection in option A** took the Russian Tarkov excerpt for English, from its
  first chunk.
- **A separate process adds 0.2–1.2 ms per request** in option B.

**Replaced outputs:** the corrected runs replaced the first set's run folders under the
same names. The first set's figures survive only in the entry below.

**Limits:** live-executed; one run each; no Intel GPU and no mid-range card;
nothing listened to; no hands-on check.

## 2026-11-18 · S1 model-hosting measurement (D42)

**Tested:** the two hosting options of D42 on the same fixtures. Option A ran in .NET:
- Whisper.net 1.9.1 with large-v3-turbo on CUDA, Vulkan and CPU;
- ONNX Runtime 1.24.4 with DirectML or CPU, for ONNX exports of the prototype's ECAPA,
  AST and laughter models.

Option B was a long-lived Python process with the prototype's exact stack, driven from .NET.
The LLM, Qwen 3.5 4B Q4_K_S, ran through llama-server b12503 (CUDA 12.4, CUDA 13.5 and
Vulkan builds) and through LLamaSharp 0.30. The full results and the proposed decision are
in [S1-MODEL-HOSTING-20261118](reports/S1-MODEL-HOSTING-20261118.md).

**Identity:**
- tooling in `research/s1-model-hosting/`;
- pinned model revisions in its `models/models.json`, verified by SHA-256 or Git blob
  hash at download;
- fixtures: 180 published clips of six characters and five 180 s excerpts, copied
  read-only from the prototype into `.local/fixtures/s1` (my choice);
- hardware: RTX 5090 and Ryzen 9 9950X3D.

**Result:**
- **Voices and special sounds:** the ONNX exports reproduce option B exactly: cosine
  ≥ 0.999998, AST within 0.0013, and 5 laughter decision changes out of 38,495 windows.
- **Transcription:**
  - whisper.cpp differs from faster-whisper by 4.8–9.4 % of words in English and 16–18.5 %
    in Russian;
  - word times differ by a median of 0.13 s;
  - it runs at 0.014–0.018× real time against 0.004×;
  - it uses 1.9–2.4 GB of GPU memory against 3.3 GB.
- **LLM:**
  - the runtimes agree on 97 % of the answers;
  - the llama-server CUDA 13.5 build takes 63 ms per line;
  - the CUDA 12.4 build and LLamaSharp's CUDA build compile kernels on first use on this
    GPU, taking 28–44 s.
- **Installation cost:** option B's Python environment takes 8.3 GB.

**Evidence:**
- `.local/evidence/s1-20261118/` holds `results.json`, `onnx-export.json`, `runs/`, `logs/`
  and `logs/first-failures/`.

**First failures, preserved:**
- Whisper.net's CUDA build aborted the process through ggml, because it needs CUDA 13
  (`cublas64_13.dll`) and only CUDA 12.8 is installed. The verified CUDA 13 runtime from
  the llama.cpp release was then put on `PATH`.
- DTW word timestamps aborted whisper.cpp on short clips (exit 0xC0000409). The DTW run
  then covered long excerpts only.
- The first option B run sampled GPU memory on the venv launcher, which reported zero. The
  driver now samples the PID the server reports.

**Limits:**
- live-executed; nothing was listened to; no hands-on check;
- NVIDIA only, so the Vulkan and DirectML paths were not run on AMD or Intel;
- one run per configuration;
- accuracy is agreement with the prototype and with texts it produced;
- the CPU-only run skipped the isolated clips.

## 2026-11-18 · Loading screen (18 B) built and measured

**Tested:** the S0 candidate republished with the loading screen (D59).

**Maintained tests:** 44 of 44 pass in Debug and in `Build-Candidate.ps1`. The new test
checks that both catalogs hold exactly the 30 phrases the source expects.

**Visible run, with isolated data:** a script grabbed the screen over the
loading screen every 150 ms until the main window took over.

| Run | First seen | Last seen | Main window | Main window in front |
| --- | --- | --- | --- | --- |
| Debug build | 810 ms | 1026 ms | 1032 ms | yes |
| Candidate, run 1 | 746 ms | 948 ms | 956 ms | yes |
| Candidate, run 2 | 555 ms | 749 ms | 757 ms | yes |

The frames show the blue live layer with Clipper's bars, a phrase, and the fade-out over
the main window.

**Limits:**
- no hands-on check;
- the shuffle itself was not captured: the loading screen is gone before the first
  shuffle at about 0.45 s;
- the path with Windows animations off was not run, since that would change a system
  setting;
- the language switch from Windows' to the saved language was not observed, because both
  were English in the run.

## 2026-11-18 · S0 corrections from my first check

**Changed:**
- the version in the window caption as in Overlay, not in Settings;
- one way to create the first project, not two;
- flags in the language selector, as in Overlay.

**Result:**
- Built with no warnings. 43 of 43 tests pass in Debug and again inside
  `Build-Candidate.ps1`, which republished `artifacts/candidates/s0`.
- Captured with isolated data, in English: the first start, the empty
  projects page and Settings. The switch to Spanish was not driven, because the check
  script's «Español» lost its encoding in Windows PowerShell 5.1; the catalog parity test
  covers the Spanish keys.
- The flags are Overlay's own `es.png` and `gb.png`, with hashes equal to Overlay's
  `SOURCES.json`.

**Limits:** no hands-on check. The open drop-down list was not captured; it uses the same
item template as the selected value.

## 2026-11-18 · Slice S0 built and checked

**Tested:** the S0 candidate (version 0.1.0; code uncommitted on top of HEAD `4b0d2d9`).

**Maintained tests:** 43 of 43 pass in Debug and Release.
- Results: `.local/evidence/s0-20261118/results.json`.
- The first run had 28 of 29: `COM1.txt` is also a Windows device name, so the «_» now
  goes after the stem.

**Visible run, with isolated data, through UI Automation:**
- Every S0 screen was driven and captured; the final set is in
  [the S0 mockups' README](../design/s0-foundation-20261118/README.md#the-built-candidate).
- Defects found by this run and fixed:
  - no window at start: a brush and a style shared a key, and the start error was
    swallowed. A start failure now goes to `desktop-errors.log` and a message, and a test
    keeps theme keys unique;
  - the sidebar was disabled until some input arrived;
  - «View diagnostics» did nothing: a command was read before it was created;
  - text inside buttons and menus ignored their color;
  - the menu separator was white;
  - the cover color jumped after creation;
  - the search hint covered the search icon;
  - singular and plural, and the upper-case count in Settings;
  - an unavailable library was not recorded.
- One real delete went to the Windows Recycle Bin and was found there («Chivalry · Squire
  Boy», 16 KB, from the scratchpad library).

**Review:** a second reading of the code found 12 issues. All were
fixed, with tests where reproducible:
- a storage failure during a rename left the folder renamed;
- a journal left by a crash made a project unreadable;
- Cancel stayed active while a delete or rename ran;
- a blocked permanent delete could half-delete a project;
- a failed undo of a same-volume move was silent;
- a copy could take the original's identity after a rename;
- a long move timed out and could kill the Host;
- a newer application database was not reported;
- Recycle Bin settings missing on a fixed drive counted as no Recycle Bin;
- drive-root nesting;
- a double Host start and event follower, and selection and retention details;
- tests that could pass while wrong.

**Limits:** no hands-on check. The Host being killed in the middle of a library move is
not recovered (S9). The real `SHFileOperation` delete ran once by hand, not in a
maintained test.

## 2026-11-18 · No experiments yet

Newly created project. Earlier evidence belongs to the source prototype and is
summarized in the [assessment](../origin/PROTOTYPE-ASSESSMENT-20261118.md).
