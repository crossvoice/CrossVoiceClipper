# S5 measurement · 2026-11-19

Fixture measurement for slice S5, «Speech and special-sound extraction» (D96–D100), before anything is
built. Code in [`research/s5-extraction/`](../../../research/s5-extraction/README.md); raw results in the
ignored `.local/evidence/s5-20261119/`. Every figure comes from my RTX 5090.

Evidence states: the classification and sound figures are **fixture-tested** on labeled data; the Tarkov
figures are **hand-checked** labels (I listened to 45 windows) on two real sources. Nothing
here was built into Clipper.

## 1. Data

| Set | Use | Origin and license |
| --- | --- | --- |
| 180 labeled fixture clips (`.local/fixtures/s1`) | Classification; ordinary speech as a negative | Clips I approved in the prototype, 6 characters, 150 English and 30 Russian |
| Five fixture excerpts (15 min) | Utterances without labels; the background for mixtures | Two cartoons, a stream, Squire Boy, Tarkov |
| ASVP-ESD v2 (Zenodo 7132783, MD5 checked) | Sound groups, look-alikes, attribution | CC BY 4.0; films, series and YouTube; noisy labels |
| NonverbalTTS test and dev shards | Not used (needs `pyarrow`); attribution was answered without it | Hugging Face `deepvk/NonverbalTTS`, non-commercial |
| Tarkov «Big Pipe» and «Birdeye» voice lines (D100) | My check of real detections, and attribution | Two single videos I chose, audio only |

VocalSound's official download link was disabled by Dropbox when fetched; it was not used.

## 2. Which category text classifies best (D70)

The recommended LLM (Qwen 3.5 4B Q4_K_S, llama-server, temperature 0, a strict JSON schema, thinking off)
classified each fixture clip's transcript against the Game communication template's 14 speech categories,
in batches of 5. Expected: the clip's category, or none for the five wordless laughs and the three
categories the template lacks. The 280 excerpt utterances have no labels; the share given a category shows
how selective a design is (most dialogue fits no category).

| Design | Category text | Right category (of 166) | Kept none (of 14) | Excerpt lines with a category (of 280) |
| --- | --- | ---: | ---: | ---: |
| One pass, null allowed | English definition | 112 | 0 | 280 |
| | Spanish definition | 99 | 0 | 276 |
| | English, with examples and exclusions | 106 | 0 | 263 |
| | Spanish, with examples and exclusions | 104 | 0 | 275 |
| Explicit «none», then a verification pass | English definition | 82 | 12 | 82 |
| | Spanish definition | 75 | 13 | 74 |
| | **English, with examples and exclusions** | **85** | **14** | **63** |
| | Spanish, with examples and exclusions | 71 | 13 | 66 |

- **English classifies better than Spanish** in all four pairs.
- **A single forced pass is not usable:** the 4B model almost never answers null and gives a category to
  nearly every line, «no» above all.
- **An explicit «none» plus the prototype's verification pass** (each line checked alone against its
  category's definition, `fits` true or false) makes it selective. The cost is recall: about half of the
  labeled clips. Many misses are debatable labels from the prototype («No.» labeled yes, «Start.» labeled
  sorry), or a line that needs its context.
- **Thinking on** overflowed the 8,192-token context on batches of 5 and took minutes per batch: not viable.
- **Cost:** 0.8 s per batch of 5 lines, about 0.26 s per line with verification.

## 3. Special-sound detection (D35, D96)

AST (`MIT/ast-finetuned-audioset-10-10-0.4593`, already installed by S1) scores 527 AudioSet labels; a
group's score is the highest of its labels.

**Clip by clip** (2,325 clips): screams 79–86 % found with 3 % of speech flagged; the fixture laughs 5 of 5,
ASVP-ESD laughs 48 % (its «laugh» class mixes laughter with speech); crying 40 %; sighs 61 %, but Gasp and Pant
fire on breaths and sniffles (80 % and 57 %), so they left the group. Shout, Yell and Bellow never fired on
screams. Ordinary fixture speech almost never fires a group. The prototype's laughter ResNet did worse than
AST clip by clip.

**Inside real audio** (180 ASVP-ESD sounds mixed into the excerpts, half over speech, 2 s windows moved by
1 s): laughter 43 %, screams 60 %, crying 27 %, sighs and effort 73 % with many look-alikes, at the lowest
threshold. These figures are bounded by the noisy labels.

**My check** (45 windows of the Tarkov videos, chosen blind, answered by ear):

| Windows | Heard a special sound |
| --- | ---: |
| No transcribed words, group score 0.15 or more | 16 of 16 |
| Transcribed words inside, score 0.05–0.15 | 0 of 8 |
| Transcribed words inside, score 0.4 or more | 2 of 4 |
| Peaks of laughter, screams or crying | 7 of 7 (right group 6) |
| No group at 0.05, no words (controls) | 2 of 4 (pain sounds AST calls throat clearing) |

- **Wordless is the key:** a window with transcribed words was almost always only speech.
- **The group is the weak part:** half the sounds AST called «sighs and effort» were heard as «crying or
  whimpering» (pain groans). Moving Groan to crying and whimpering raised the right group from 15 to 20 of
  27, with no new false alarm; adding Throat clearing reached 21 but fits Tarkov only.
- **Cost:** about 0.75 s per audio minute in 2 s windows, measured while the LLM was busy.

## 4. Attributing a sound to a character (D96)

S4's rule (the character whose reference centroid a fingerprint resembles most, at least 0.35 and leading
by 0.10) applied to wordless sounds:

| Test | Top match right | Recognized right | Recognized wrong |
| --- | ---: | ---: | ---: |
| ASVP-ESD sounds, cast of 4 (635) | 33 % (chance 25 %) | 9 % | 13 % |
| ASVP-ESD speech, cast of 4 (318) | 62 % | 27 % | 4 % |
| Tarkov sounds I heard, 2 bosses + 6 characters (27) | 56 % | 19 % (all 5 with words) | 0 % |

A voice fingerprint does not attribute a wordless sound: the top match is near chance and only sounds that
carry words are recognized. S4's rule stays safe (on Tarkov it named no wrong boss) but does not help.

## 5. Noise reduction on the GPU (D99)

DeepFilterNet's Python package needs `deepfilterlib`, which has no Windows wheel for Python 3.13, and
NumPy < 2; its Windows executable runs on the processor (D61). Two candidates were measured
(`research/s5-extraction/denoise.py`, downloads I approved):

- **MossFormer2_SE_48K** (Alibaba ClearerVoice-Studio, Apache-2.0, 55 M parameters): PyTorch on the GPU, a
  222 MB checkpoint (SHA-256 `03692b9f…27c6`), the model code and two small packages (`einops`,
  `rotary-embedding-torch`), with the authors' 48 kHz one-pass decoding plus a frame of silence at the end.
- **DeepFilterNet3 as ONNX** (a third-party conversion of upstream's epoch-120 checkpoint, 8.6 MB, hashes
  as published): run on the processor with the engine's onnxruntime, since only its sound was compared;
  on the GPU it would need `onnxruntime-gpu` and CUDA 13 libraries next to PyTorch's CUDA 12.

Published figures do not separate them (VoiceBank+DEMAND PESQ 3.15–3.16 against 3.17).

**Synthetic** (30 studio voice lines from my Tarkov videos over 30 music-and-effects stretches of
my Mandalorian copies, at 0, 5 and 10 dB; medians against the clean line):

| | SI-SDR 0 / 5 / 10 dB | Fingerprint to the clean line, 0 dB | Boss recognized (of 30), 0 / 5 / 10 dB | Word errors, 0 dB |
| --- | --- | ---: | --- | ---: |
| Noisy | 0.0 / 5.0 / 10.0 | 0.59 | 20 / 22 / 26 | 12 % |
| MossFormer2 | **11.6 / 15.0 / 18.4** | **0.68** | **25 / 29** / 27 | **10 %** |
| DeepFilterNet3 | 7.7 / 10.7 / 14.2 | 0.52 | 19 / 27 / **29** | 30 % |

**Real** (my 17 phrases marked «Es Mando, con ruido»): the fingerprint's median cosine to Mando's
references goes from 0.43 to 0.45 with MossFormer2 and drops to 0.36 with DeepFilterNet3; 16, 15 and 10
phrases reach 0.35.

**Cost:** MossFormer2 cleans in 3 % of the audio's duration on the RTX 5090 (about 2 s per minute of
clips); DeepFilterNet3 in 2.6 % on the processor.

**My blind listening** (23 phrases, 17 real and 6 mixtures at 0–5 dB, the original and both
cleanings in a seeded random order per phrase; hand-checked): MossFormer2 chosen 17 times (12 real, 5
mixtures), DeepFilterNet3 6 times (5 real, 1 mixture), the original never and «Igual» never.

## 6. Two smaller questions

**An English version of a user's Spanish category (D101).** Qwen translated the built-in categories'
Spanish texts into English (close to the hand-written English), and the none-plus-verification design
classified with them: 77 of 166 right, 13 of 14 kept none, 61 of 280 excerpt lines categorized; between
the hand-written English (85) and the Spanish (71).

**A level step for much quieter voices** (24 synthetic dialogues of two fixture characters, one 12 or 20 dB
quieter; share of each clip's words found, and clips with under 20 % found, of 72):

| Quieter voice at | As it is | FFmpeg `dynaudnorm` | FFmpeg `speechnorm` |
| --- | --- | --- | --- |
| −12 dB | 80 %, 10 lost | 90 %, 1 lost | 79 %, 10 lost |
| −20 dB | 68 %, 20 lost | 82 %, 10 lost | 76 %, 13 lost |
| The other voice, next to one at −20 dB | 94 %, 2 lost | 79 %, 13 lost | 93 %, 3 lost |

`dynaudnorm` recovers quiet voices but, with a large gap, damages the normal one; `speechnorm` changes
little. No level step is added in S5.

## 7. Proposals

1. Classify with each category's English texts (definition, examples, exclusions), or the user's own text
   when the category has no English; an explicit «none»; a verification pass. A line the first pass
   categorizes and the verification rejects goes to review, so it is not lost.
2. Detect special sounds with AST in 2 s windows moved by 1 s, at 0.15, only where transcription found no
   confident words; groups: laughter (Laughter, Baby laughter, Giggle, Snicker, Belly laugh, Chuckle),
   screams (Screaming, Battle cry), crying and whimpering (Crying, Baby cry, Whimper, Wail/moan, Groan),
   sighs and effort (Sigh, Grunt). The laughter ResNet is not used.
3. Attribute a sound by context, never by its fingerprint: the character of a source answered as one voice
   (D85), or of the recognized phrases right around it; a sound with neither goes to review asking who.
4. Noise reduction with MossFormer2_SE_48K on the GPU (D103): better on every objective measure and chosen
   17 of 23 times by my ear.
