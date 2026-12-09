# S9 measurement · how a line reaches the classifier · 2026-12-07

The s8.2 measurement found the recommended Qwen 3.5 4B classifying clearly worse with Clipper's classifier than in S5
(57 published right against 85), and every one of its 27 answers asked again giving a word span past the line's end
([s8.2 report](S8.2-MODEL-CLASSIFICATION-20261206.md)). D130 lets the classifier change within S9 if the 4B improves and
Qwen4-35B-A3B and Qwen3.6-35B-A3B do not get worse on the same data. This report measures the cause and the change.

Evidence state: **fixture-tested** on S5's labeled data and **live-executed** with the real llama-server on my
RTX 5090, and on an isolated copy of one of my projects. Nothing here was listened to by me. Raw results are
in the ignored `.local/evidence/s9-20261207/` (`classify-4b`, `classify-large`, `reextract-qwen36`).

## 1. Method

- **Data, scoring and runtime:** as s8.2 (§1 there): S5's 180 labeled fixture clips and 280 excerpt utterances, the 14 English
  speech categories of Game communication, llama.cpp b13030, context 4096, one model at a time on the RTX 5090.
- **Code:** `--live-classify-models` (`tests/CrossVoiceClipper.Tests/LiveClassifyModels.cs`), with S9's options before the models:
  `format=words|sentences`, `tolerate=on|off` and `context=N`.
- **The two line formats** (`ClassifyLineFormat`, `Infrastructure/Inference/ClipClassifier.cs`):
  - **words** (S7, until S9): every word with its number («0:Hello»), and the part that does the category given as the numbers
    of its first and last word;
  - **sentences** (S9): the line as its text, as S5's measurement sent it; only a line of several sentences also comes as its
    numbered sentences («0: Hello there.»), and the part is given as sentence numbers. A line of one sentence is always the whole
    unit. The part was widened to whole sentences anyway (`ExtractionRules.SnapToSentences`, s7.1), so sentence numbers lose
    nothing.
- **Tolerance:** a last word or sentence one past the end read as an exclusive end, instead of asking again.

## 2. Results

Fixture clips (166 expect a category, 14 expect none) and excerpt lines (280, no labels):

| Model | Format | Published, right | Published, wrong | Review, right | Review, wrong | Kept none (of 14) | Excerpts published / review | Asked again | Time |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Qwen 3.5 4B | words (s8.2, as built) | 57 | 32 | 9 | 26 | 9 | 57 / 68 | 20 | 152 s |
| Qwen 3.5 4B | words, tolerant | 56 | 33 | 12 | 22 | 9 | 57 / 67 | 6 | 132 s |
| **Qwen 3.5 4B** | **sentences** | **71** | 32 | 6 | 23 | 10 | 73 / 89 | **0** | 141 s |
| Qwen 3.5 4B | sentences, tolerant | 71 | 32 | 6 | 23 | 10 | 73 / 89 | 0 | 141 s |
| Qwen 3.5 4B | sentences, context 8192 | 71 | 32 | 6 | 23 | 10 | 73 / 89 | 0 | 142 s |
| Qwen4-35B-A3B-UD-IQ2_M | words (s8.2) | 63 | 14 | 10 | 9 | 11 | 38 / 16 | 5 | 199 s |
| **Qwen4-35B-A3B-UD-IQ2_M** | **sentences** | **71** | 14 | 11 | **4** | 11 | 38 / 14 | 0 | 200 s |
| Qwen3.6-35B-A3B Q4_K_M | words (s8.2) | 55 | 13 | 14 | 16 | 11 | 33 / 37 | 3 | 185 s |
| **Qwen3.6-35B-A3B Q4_K_M** | **sentences** | **57** | **8** | 19 | 14 | 11 | 31 / 49 | 1 | 184 s |

- **The cause is the numbered words.** With the same prompt otherwise, the 4B publishes 71 right instead of 57, with as many wrong
  (32), and no answer is asked again. The words format made it count and miscount: its spans past the end were one past the last
  number, an exclusive end.
- **Tolerance alone** removes most answers asked again (20 → 6) but does not change what is classified right.
- **The context size** is not the cause: 8192 gives the same figures as 4096.
- **The large models improve too:** Qwen4 publishes 71 right instead of 63, as many wrong, and sends fewer wrong suggestions to review
  (4 instead of 9); Qwen3.6 publishes 57 right instead of 55 with fewer wrong (8 instead of 13). D130's condition holds.
- **The 4B is less selective on unlabeled lines** with sentences (73 published and 89 in review out of 280, against 57 and 68). Whether
  those extra lines are right is not known: the excerpts have no labels.
- **Still below S5's 85:** S5's measurement sent only the line, with no neighbours and no part to choose, from Python; the remaining
  difference is not measured.

The Russian clips of the fixtures stay hard for the 4B (3 of 25 published right) and better for the large models (Qwen4 12, Qwen3.6 9).

## 3. Categories that span sentences (D114), live

`--live-reextract` on an isolated copy of my «Thomas Sowell» project (one category, «quote», 43 quotes; hard links, nothing
of mine changed), with my Qwen3.6-35B-A3B Q4_K_M, as s7.1 measured it with the words format:

| | Clips | Stop mid-sentence | Hold several sentences |
| --- | ---: | ---: | ---: |
| One sentence per unit, s7.1 (words) | 37 | 3 | 0 |
| One sentence per unit, S9 (sentences) | 38 | 2 | 0 |
| «Puede ocupar varias oraciones», s7.1 (words) | 40 | 2 | 8 |
| «Puede ocupar varias oraciones», S9 (sentences) | 39 | 1 | 12 |

Spanning quotes come out whole more often (12 instead of 8). Whether they sound complete is my check.

## 4. What changed

- The classifier's default is **sentences** with the **tolerance** on (`LlmClipClassifier.Format`, `ExclusiveEndTolerated`). The words
  format stays in the code, measured and tested, for comparison.
- The reason an answer was asked again goes to the diagnostics with the file (`extraction.classification_retried`), only when it is
  really asked again, and an answer cut at the token limit says so instead of reading as broken JSON.
- Pending clips classified with the words format keep their category; they are reclassified only on the user's request, as after a
  model change (D22).

## 5. Limits

- Labels are the prototype's approved classification, some wrong or debatable (s8.2 §3): «right» is a lower bound.
- Fixture clips have no context lines; only the excerpts do. Temperature 0, one run per variant; the words run reproduced s8.2's
  figures exactly.
- English categories of one template; the live check used one project and one model.
- Nothing was listened to.
