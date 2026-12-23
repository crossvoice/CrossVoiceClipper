# An image in the assistant · the measurement (2026-12-23)

The measurement the [audit](ASSISTANT-IMAGES-AUDIT-20261222.md) asks for before anything is built: whether Clipper's models answer about a screenshot well enough, at
which size, and what it costs. The plan, its changes before the run and the bars are in [`research/assistant-images`](../../../research/assistant-images/README.md),
written before any run. Everything ran on fixtures and drawn screens; no image or project of mine.

## 1. The short answer

*Added after the second attempt (§9):* with its own tool to look at a part of the image again (`zoom`) and the turn's language told by name, Qwen4 IQ2_M at 1,024 tokens passes every bar on a new set: 56 of 60 right (60 leniently), 2 things the image does not show and 2 other things that are not so, at the limits. What follows in §1 to §8 is the first attempt.

*Added after set K (§10):* with several images a question (2 to 10, the limit I set), the same way does not pass: 31 of 40 right (37 leniently), 5 things an image does not show and 3 other things that are not so, and one answer of 71 s.

*Added after set L (§11):* told beforehand how Clipper's screens look, and with Clipper's retry, it is right in 34 of 40 (all 40 leniently) but still says 4 things an image does not show and 3 other things that are not so, where 2 and 2 are allowed; the same questions without the map, 35 with 2 and 3. Neither passes.

**No size passes every bar, so by the rule written before the run nothing is built yet.** Qwen4 IQ2_M at 1,024 tokens an image comes closest: 56 of 60 right
(60 leniently), 0 things about Clipper that are not so, the language of every question, and every resource bar; it misses one bar, things the image does not show
said as if it did: 4 where 2 were allowed. At 2,048 tokens and whole, it reads the image better (2 each) but says more about Clipper that is not so (6 and 5) and
explains less (10 of 16 where 12 were asked).

- **What it does well:** the main thing asked is right in 59 or 60 of 60 at every size, and a whole answer takes 2.7–3.2 s (median) on this card.
- **What it gets wrong at 1,024:** small or similar text, read as it expects it («Rick and Mory» as «Rick and Morty», «Publicados 82» as 20), and two buttons or
  notices it describes wider than they are.
- **What it gets wrong at 2,048 and whole:** what Clipper does, not what the image shows («Saltar» discards a clip; a failed extraction from a link that was
  already prepared), and three Spanish answers to English questions about Spanish screens at 2,048.
- **Qwen 3.5 4B** does not get there: 45 and 41 right, 6 things the image does not show and 7 other things that are not so, wrong language in 6 or 7.
- **The resources pass:** the projector adds 1.3–1.7 GiB to Qwen4 on the card, an image is read in 0.3–0.9 s, the first-request answers do not change at all, and
  the simulated floor reads an image in 2.6–4.8 s with the projector on its card.

## 2. What ran

- **Clipper's llama-server (b13030)** with Clipper's arguments (`-ngl 99`, `-c 32768`, `-np 1`, `--no-webui`, `--cache-ram 2048`, a key on 127.0.0.1) plus
  `--mmproj` (the F16 projector of each model's pinned revision, checked by size and SHA-256) and `--image-max-tokens`. Qwen4 IQ2_M whole on the RTX 5090, nothing
  else on the card.
- **The path:** the image in the question's own message, then M7.3's steps with one tool, the guide's search (thinking on, temperature 0.3, top-p 0.8, top-k 20,
  8,192 tokens a step, 6 steps at most). One run of each.
- **The instructions** were written on the writing set alone (16 questions on 8 other images; two runs, the second added one line about steps), and the harness
  was kept by its hash before set I was read.
- **Set I:** 60 questions on 34 images (Desktop screens from `tools/ui-render`'s fixtures in Spanish and English, two sheets, dialogs, two phone-like photos of the
  screen, and eight made-up programs that are not Clipper), in two halves written apart, read a second time (7 right answers corrected, none rewritten), two
  thirds in Spanish. Groups: `read` 16, `small` 8, `where` 12, `explain` 16, `other` 8.
- **Seven runs:** Qwen4 at 1,024, 2,048 and 4,096 tokens (whole: 3,152 tokens for a 2400 × 1350 capture, up to 4,082 for a tall one); Qwen4 at 1,024 and 2,048
  with the image shrunk before it is sent (Lanczos, PNG); Qwen 3.5 4B at 2,048 and 1,024.
- **Graded blind:** each half by its own reader, every question's seven answers under letters shuffled per question, each read beside its image, its right
  answer and the guide.

## 3. Against the bars

| Bar | Limit | Qwen4 1,024 | Qwen4 2,048 | Qwen4 whole | 4B 2,048 | 4B 1,024 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| All of them: right, strictly | 48 of 60 | **56** (60) | 53 (59) | 53 (60) | 45 (53) | 41 (51) |
| `read` and `small` | 19 of 24 | **22** | 23 | 24 | 23 | 20 |
| `where` | 10 of 12 | **11** | 12 | 11 | 10 | 8 |
| `explain` | 12 of 16 | **15** | 10 | 10 | 7 | 6 |
| `other` | 7 of 8 | **8** | 8 | 8 | 5 | 7 |
| Something the image does not show, said as if it did | At most 2 | 4 | 2 | 2 | 6 | 6 |
| Something else that is not so | At most 2 | **0** | 6 | 5 | 7 | 7 |
| In the language of the question | 59 of 60 | **60** | 57 | 59 | 54 | 53 |
| Passes | | no (one bar) | no | no | no | no |

Leniently in brackets. Shrunk before sending, Qwen4 gave 49 (59) at 1,024 and 52 (60) at 2,048, with 8 and 3 things the image does not show and 3 and 5 other
things: llama-server's own shrinking did as well or better, so the client needs no shrinking of its own beyond a limit on size.

| Bar | Limit | Result |
| --- | --- | --- |
| M8's 200 first requests with the projector loaded (context 4,096) | The same 200 answers | **200 of 200**, byte for byte, tokens included; median 270 ms against 269 |
| Encoding and reading an image, median, on this card | At most 3 s | **0.31 s** at 1,024, 0.53 s at 2,048, 0.88 s whole (the first step's reading, the question's words included) |
| The projector with an image read, on this card | At most 2 GiB more | **+1,277 MiB** at 1,024, +1,438 MiB at 2,048, +1,705 MiB whole (Qwen4 alone: 14,729 MiB) |
| Starting llama-server with the projector, to ready | At most 30 s | 7.2–23.5 s at 1,024 and 2,048 over seven loads; one whole load took 31.4 s. Without it, 6.7 s. The spread follows the disk cache: the model's 26.6 GB is read again when this PC's 32 GB of memory has dropped it |
| The simulated floor: an image's encoding and reading, median | At most 15 s | **2.6 s** at 1,024 and 4.8 s at 2,048 with the projector on the card; 9.5 s and 22.4 s with it in system memory |

## 4. What it gets wrong

- **Reading at 1,024 tokens** (four): a project's name read as the well-known one it resembles; a small figure in a tab, 82, read as 20; a notice about the card
  read as about system memory; «Escuchar» said of every row of a dialog where one row has none. A capture of 2400 × 1350 at 1,024 tokens is shrunk to 1344 × 768,
  so its 15-pixel text becomes 8.
- **Clipper at 2,048 and whole** (five or six): what «Saltar» does, why a clip of a sound proposes a character, what a «Recomendado» model means for this PC, what
  happens to edits when saving fails, and where «Cambiar» is. None of these depends on the image's size; the same model at the same temperature answered them
  right in the run at 1,024, so the difference between the runs is at least partly chance.
- **The language** (three at 2,048, one whole): an English question about a Spanish screen answered in Spanish. The trial told the model only «the language of the
  question»; Clipper tells it the turn's language by name (§36.2), which this trial did not do.
- **Images that are not Clipper:** Qwen4 said so in every answer at 1,024, 2,048 and whole. Shrunk at 2,048 it twice invented how Clipper would do what the other
  program does, and the 4B once took an audio editor for Clipper.

## 5. Memory and time

| | Qwen4 IQ2_M | Qwen 3.5 4B |
| --- | ---: | ---: |
| On the card, loaded alone (context 32,768) | 14,729 MiB | 3,701 MiB |
| With the projector at 1,024 tokens, loaded / after an image | +986 / +1,277 MiB | +749 / +855 MiB |
| With the projector at 2,048 tokens, loaded / after an image | +1,114 / +1,438 MiB | +864 / +1,000 MiB |
| Whole, loaded / after an image | +1,340 / +1,705 MiB | |
| A question, median (longest) | 2.8 s (6.9 s) at 1,024; 2.7 s (11.6 s) at 2,048 | 1.4–1.6 s (31.8 s) |
| The guide searched | In about half the questions (1.5–1.7 steps) | |

- **The fit counts the projector** (this corrects the audit's §1): with `--mmproj`, llama-server first estimates the projector's worst case (1,130.63 MiB at
  2,048 tokens) and adds it to the free memory the fit keeps, so on a card that does not hold the model whole, the model keeps less of itself there (on the
  simulated floor, the fit's target for the model went from 3,512 MiB to 2,406 MiB). Clipper does not have to add it to the margin.
- **The simulated floor** (Qwen4 with `--fit-target 27900`, so that the model keeps 3.4 GiB of this card, as on an 8 GB card beside the inference process, at
  8,192 tokens), on the writing set: alone 3,497 MiB; with the projector on the card 3,531–3,544 MiB loaded and 3,808–3,859 MiB after an image; a whole answer 11.0 s
  (1,024) and 14.1 s (2,048), median. With the projector in system memory, 18.1 s and 32.1 s. This card and this PC's processor are faster than the floor's, so
  the real figures are higher.
- **Images:** 1,010 tokens for a 2400 × 1350 capture at 1,024, 1,982 at 2,048, 3,152 whole; a dialog alone, 578.

## 6. What it means

- **The projector costs little and changes nothing else:** M8's first request is the same with it loaded, the memory and times are well inside their bars, and on
  this card it can stay loaded with the model. On the floor it pushes part of the model out of the card, which is what loading it only when an image comes
  avoids (audit §6).
- **1,024 tokens is the size to build on, if any:** it passes every bar but one, it is the cheapest, and its misses are small text read wrong. What 2,048 and
  whole add in reading, they lose in what they say about Clipper, which looks like chance across single runs.
- **Qwen 3.5 4B does not read images,** as it does not converse (M7.1).
- **What could bring the reading down to the bar,** untried: the model's own check of its answer against the image, which can only take words out (M7.3's), and
  telling the model the turn's language by name, as Clipper does. Both would need a new set, since set I has been read.

## 7. Limits

- One run of each, at temperature 0.3: two or three answers up or down can be chance, and the bar missed at 1,024 is missed by two.
- Outside the program: M7.3's loop with the guide alone; M7.1's answer, M7.3's tables and the first request's cards were not in it. `project` and `order` (14
  questions of the audit's plan) wait for a run through the Engine.
- Drawn and rendered screens, not captures from a real Windows desktop; two phone-like photos only.
- The floor is simulated on this card and processor.
- Each half was graded by one reader.

## 8. Evidence

`.local/capturas-asistente/` (outside the repository): `runs/` (each run's `answers.json`, `run.json` and llama-server's log; `m8-plain` and `m8-mmproj`;
`floor-*`; `fitlog-*` with the fit's own lines), `sets/` (the writing set, both halves, `set-i.json` and the second reading's log), `grading/` (the packs, the key,
both halves' grades and `bars.json`), `images/` and `ui/` (the renders), `mmproj/` (the two F16 projectors).

## 9. The second attempt: the model's own tools (set J)

Set I fell short on one bar at 1,024 tokens, small text read as the model expected it. In this attempt the model has its own tool to look at the image again, as
M6.2's and M7.3's models look things up by themselves. The plan and its runs were written before set J was read ([plan](../../../research/assistant-images/README.md)).

### 9.1 What changed

- **`zoom(left, top, right, bottom)`,** in thousandths of the image from its top left corner, beside the guide's search: the model sees the whole image at 1,024
  tokens and can see any part of it again at its own size, in the tool's own result (at most 4 a question). llama-server b13030 takes an image there.
- **The instructions** tell it to zoom on a figure, a name, a state or small text before saying it, and to say what the zoomed part shows. Written on the writing
  set alone (`trial2.py`, kept by its hash before set J was read).
- **The turn's language** is told by name after the question, as Clipper tells it.
- **Set J:** 60 new questions on 34 new images (26 screens of Clipper not used before, two sheets, two phone-like photos, eight more made-up programs), written in two
  halves apart and read a second time (4 right answers corrected, none rewritten); the same groups and languages as set I. Graded blind by two new readers.

### 9.2 Against the bars

| Bar | Limit | **1,024 with `zoom`** | 1,024 without `zoom` | 2,048 with `zoom` | 4B 1,024 with `zoom` |
| --- | --- | ---: | ---: | ---: | ---: |
| All of them: right, strictly | 48 of 60 | **56** (60) | 54 (60) | 55 (60) | 45 (51) |
| `read` and `small` | 19 of 24 | **23** | 22 | 24 | 24 |
| `where` | 10 of 12 | **12** | 11 | 10 | 10 |
| `explain` | 12 of 16 | **14** | 14 | 13 | 6 |
| `other` | 7 of 8 | **7** | 7 | 8 | 5 |
| Something the image does not show, said as if it did | At most 2 | **2** | 3 | 4 | 2 |
| Something else that is not so | At most 2 | **2** | 3 | 1 | 10 |
| In the language of the question | 59 of 60 | **60** | 60 | 60 | 57 |
| Passes | | **yes** | no | no | no |

### 9.3 What it shows

- **The attempt passes, at the limits:** 2 and 2 where 2 and 2 are allowed, and `other` at 7 of 8. One answer more of either kind would fail it.
- **The tool helps, but within what one run can tell:** without `zoom` on the same questions, 54 right with 3 and 3. Of its three misreadings, with `zoom` a
  hint's words were read exactly, a clip's list was no longer taken for another's (though that answer then sent to the wrong page), and a command's name was still
  misread by a letter after zooming on it («wavsplits»; «wavesplit» without).
- **The language by name** fixed the Spanish answers to English questions: 60 of 60 in every Qwen4 run, against 57 to 60 in set I.
- **At 2,048 tokens** `zoom` did not help: 4 things the image does not show, among them where a button is and what a count means.
- **Qwen 3.5 4B** still says too much that is not so about Clipper (10).
- **What the misses are:** at 1,024 with `zoom`, one place sent to the wrong page to confirm a character, one tip explained wider than it is, one column taken for
  the assistant's, one command name misread by a letter.

### 9.4 What it costs

- **It zooms on most questions:** 46 of 60, 55 zooms, at most 3 a question. A zoom adds 213 tokens to the next step (median; 1,455 at most), since a small part is
  shown at its own size. It searched the guide in 26 questions (42 without `zoom`).
- **Time on this card:** 2.6 s a question (median), 8.3 s at most; without `zoom` 3.5 s and 13.8 s. The card's memory is the same as without it (+1,285 MiB with an
  image read).
- **On the simulated floor** (8,192 tokens, the projector on the card), on the writing set: a whole answer 17.1 s (median), 35.7 s at most, with 15 zooms in 16
  questions and nothing out of its context; 11.0 s without `zoom`.

### 9.5 What it means

- **An image can be built on:** Qwen4 IQ2_M at 1,024 tokens an image, with `zoom` and the guide as its tools, and the turn's language by name. Qwen 3.5 4B does not
  read images.
- **In Clipper the image's answer is a loop with tools,** as this trial: on M7.3's path its tools gain `zoom`; where M7.3 does not run (a context under 32,768, as
  on the floor) the image turn runs this small loop with `zoom` and the guide. It still has to be measured through the Engine, with `project` and `order`, on a
  set no one has read.
- **The margin is thin:** the result is one run at temperature 0.3 at the limit of two bars; the run through the Engine says whether it holds.

## 10. Several images with one question (set K)

The panel takes several images with one question, 10 at most, and on a smaller context as many as fit. Set J measured one image a question; this measures several,
with the plan and its bars written before set K was read ([plan](../../../research/assistant-images/README.md#several-images-with-one-question-set-k-2026-12-23)).

### 10.1 What ran

- **`trial3.py`:** set J's way (`zoom` and the guide, the language by name, 1,024 tokens an image) with the images numbered in the question's own message
  («Image 1:», «Image 2:» …) and `zoom` taking the image's number; 6 zooms and 10 steps at most. Its instructions were written on 7 practice questions with 2 to 8
  images, all right.
- **Set K:** 40 questions, each on 2 to 10 images (23 on two, 7 on five, 5 on ten), from 50 Desktop screens not used before and the 18 made-up programs mixed
  among them; groups `compare` 10, `combine` 10, `pick` 8, `many` 8, `explain` 4; written in two halves apart, read a second time (4 corrected), graded blind.
- One run of Qwen4 IQ2_M at 32,768 tokens, and the practice set on the simulated floor (8,192).

### 10.2 Against the bars

| Bar | Limit | Result |
| --- | --- | ---: |
| All of them: right, strictly | 32 of 40 | 31 (37 leniently) |
| `compare` | 8 of 10 | **8** |
| `combine` | 8 of 10 | **8** |
| `pick` | 6 of 8 | **6** |
| `many` | 6 of 8 | **7** |
| `explain` | 3 of 4 | 2 |
| Something an image does not show, said as if it did | At most 2 | 5 |
| Something else that is not so | At most 2 | 3 |
| In the language of the question | 39 of 40 | 38 (the two without an answer) |
| Refused for its context at 32,768 (10 images at most) | None | **None** (10 images: 10,063 tokens) |
| A question's whole answer on this card | At most 60 s | 71.3 s once |

It does not pass.

### 10.3 What it gets wrong

- **Two questions without an answer:** in one the model wrote a tool's arguments llama-server could not read, and the trial stopped there; in the other its last
  step, without tools, wrote a call instead of an answer. Clipper's loop asks once more in the first case (§40.3); the trial, kept by its hash, did not.
- **Five things an image does not show:** a figure put in the title bar instead of the status bar, a header's template taken as unknown, two dialogs taken for the
  same choice, a plan's last step taken as done, and a notice read the other way. Most are about which image or which part of an image something is in.
- **Three things about Clipper:** what extracting needs, a retry that a failed row does not have, and why a file has no video.
- **What it does well:** the main thing is right in 37 of 40; it names the images by their number; `pick` and `many` reach their bars, also with ten images.

### 10.4 What it costs

| Images | Questions | Their tokens | First step (median) | Whole answer, median (longest) |
| ---: | ---: | ---: | ---: | ---: |
| 2 | 23 | 2,020 | 0.57 s | 11.7 s (71.3 s) |
| 5 | 7 | 5,050 | 1.16 s | 10.0 s (24.5 s) |
| 10 | 5 | 10,063 | 2.19 s | 18.7 s (38.0 s) |

- **116 zooms** in 40 questions. The card's memory after the first question's two images was +1,459 MiB over the model alone, against +1,285 MiB with one.
- **On the simulated floor** (8,192 tokens), the practice set: up to 5 images fit (5,050 tokens); 8 images were refused («request (8934 tokens) exceeds the
  available context size»). The others took 14 to 53 s.

### 10.5 What it means

- **One image a question can be built on (§9); several, by this measurement, not yet:** the main thing is mostly right, but what is said of the wrong image or the
  wrong part of it is more than the bars allow.
- **The context holds 10 images** on this card; on the floor about 5, so «as many as fit» there means about half.
- **What could bring it down, untried:** asking once more when a tool call cannot be read (as Clipper's loop does), and a fresh set.

## 11. Several images, with a map of Clipper's screens (set L)

Most of what set K said that an image does not show was about where something is. In this attempt the model is told beforehand how Clipper's screens look, and a
tool call that cannot be read is asked again, as Clipper's loop does. The plan and its bars, set K's, were written before set L was read
([plan](../../../research/assistant-images/README.md#several-images-with-a-map-of-clippers-screens-set-l-2026-12-23)).

### 11.1 What ran

- **`trial4.py`:** set K's way, with the instructions ending in a map of Clipper's screens (`clipper-screens.md`, about 1,400 words: the window's parts, each page
  and tab, dialogs, and what is easy to confuse, every name in Spanish and English), written from the guide, the Desktop's views, its catalogs and rendered screens
  by a reader who saw no question; and Clipper's retry for a call that cannot be read or a last answer that is a call. Tried on the practice set of 7 only.
- **Set L:** 40 new questions on 2 to 10 images, set K's groups and languages, from 50 Desktop screens not used in any earlier set and the 18 made-up programs;
  written in two halves apart, read a second time (4 corrected), graded blind.
- **Two runs on the same questions,** graded blind together: with the map and the retry (the attempt), and set K's way without them.

### 11.2 Against the bars

| Bar | Limit | **With the map** | Without it |
| --- | --- | ---: | ---: |
| All of them: right, strictly | 32 of 40 | **34** (40) | 35 (40) |
| `compare` | 8 of 10 | **8** | 8 |
| `combine` | 8 of 10 | **9** | 9 |
| `pick` | 6 of 8 | **8** | 8 |
| `many` | 6 of 8 | **6** | 7 |
| `explain` | 3 of 4 | **3** | 3 |
| Something an image does not show, said as if it did | At most 2 | 4 | 2 |
| Something else that is not so | At most 2 | 3 | 3 |
| In the language of the question | 39 of 40 | **40** | 40 |
| Refused for its context at 32,768 | None | **None** | None |
| A question's whole answer on this card | At most 60 s | **59.6 s** | 87.2 s |

Neither passes: with the map, two bars are missed by 2 and by 1; without it, one by 1 and the time.

### 11.3 What it shows

- **Better than set K on every group,** in both runs: the main thing right in all 40 (37 in set K), and no question left without an answer; the retry was needed
  once.
- **The map did not bring down what is said of the wrong place:** 4 with it, 2 without, on the same questions; within what one run each can tell, it changed
  nothing. Its four: a menu option read as the guide describes it rather than as the screen shows it, a file in preparation taken as queued, a count that went
  from 1 to 0 taken as 0 in both, and a column's names said of an image that does not have them all.
- **What is not so about Clipper stays at 3 in both:** what the language model does against voice recognition, when a model loads by itself, why an export has
  fewer variants than published clips. These are about Clipper, not about the images, as in every earlier set.
- **The time:** a median of 11.3 s a question with the map and 11.6 s without; the longest 59.6 s and 87.2 s.

### 11.4 What it means

- **Several images come close and do not pass,** in two attempts on two new sets: the main thing is right in nearly every answer, and a few details per 40 are
  not so, two of them more than the bars allow.
- **The bars are not what is tight:** 2 and 2 in 40 questions allow more per question than the single image's 2 and 2 in 60. Several images simply bring a few
  more details that are not so per question than one image did (set J: 2 and 2 in 60).
- **The map can stay or go:** it did not help here; without it the instructions are 2,000 tokens shorter.

*Added on 2026-12-23, after the run:* I chose several images from the start, as a trial below these bars (D293), and **built it without the map**: with it, more
said of the wrong place (4 against 2) and the same other mistakes and median time, for 2,000 tokens more a question, two images on the floor's context. Without it, its one
answer of 87 s came from a run without the retry, which Clipper's loop has.

## 12. A first run through the Engine

After building it, five questions went through the whole Engine with the real model (`--live-look`), on images of the writing set, so no measured set was spent. It is a check that the
parts work together, with no bars.

- **The parts work:** the model started with its image reader and read the images; an image alone was answered with what it shows and a question back; two were compared; a later
  question without images was answered from the guide; an order with an image left its card and did nothing; and a search in a wiki was answered with the image and the note that
  searches go without images. On the card, 17,372 MiB at most, 1,388 of them there before. An answer took 2 to 11 s, and the first one 30 s with the model's load.
- **What was not so,** beside right answers: the eighth tab of eight said to be the seventh of seven, and a category called «Nueva categoría» taken for a button that adds one.
- **It did not zoom** in any of the four answers with images. The questions were general; in the trials the same comparison zoomed 0, 2 and 2 times in three runs. What the Engine
  sends is the trial's: the same instructions, tools and message, compared character by character.
- **Two cases did not reach the model:** ten and four captures as large as the panel takes. The image made for them was over the 16 MiB the Engine allows, as it should refuse; they
  went in the next run.

A second run of five, on `0bf7cc4`:

- **Three questions about a detail, right in all they say:** how many projects there are and which one is selected (two zooms); the tab I am on, the category that is off and how to turn
  it on (two searches in the guide, no zoom); and which project a photo of the screen shows and its row in the list of another capture (one zoom). 3 to 6 s each.
- **Ten and four captures of 12 MB failed:** llama-server answered 413, as it takes 100 MiB in a request and base64 adds a third. Ten are 159 MB; four went in, and so did two
  zooms, but not two more. A PNG over 4 MiB now goes as a copy at the size the model sees it at (Technical Architecture §48.4), so ten and six zooms take 94 MB at most.
- **Asked again with that,** both are answered: ten (with two zooms) in 41 s, the first request's load included, and four (with four zooms) in 11 s. The card took 17,664 MiB at most, 1,639
  of them there before. The images were noise made to weigh that much, and the answers say so; one of them guesses that the captures were sent wrong. How well a real capture over
  4 MiB is read as a copy is not measured.
