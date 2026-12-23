# An image in the assistant · the measurement

The measurement the [audit](../../docs/crossvoice-clipper/reports/ASSISTANT-IMAGES-AUDIT-20261222.md) (§9) asks for before anything is built: whether Clipper's models read a
screenshot well enough, at which size, and what it costs. Everything here runs on fixtures and drawn screens: no image or project of mine.

## What was changed from the audit's plan, before any run (2026-12-23)

- **The size of the captures** is 2400 × 1350, the size `tools/ui-render` draws the Desktop at (1600 × 900 at scale 1.5) and the size of the sheets under
  `docs/design/`. Whole, such a capture is 75 × 43 = 3,225 tokens at most; the three sizes measured are 1,024 and 2,048 tokens at most, and whole.
- **`project` and `order` go to the run through the Engine.** Outside the program there is no project behind a drawn or rendered screen to look things up in,
  and no first request or card to give an order. Their 14 questions are spread over the other groups, so set I keeps 60, and the bars keep their proportions.
- **The path:** the model's steps with one tool, `guide(search)`, as M7.3's loop has it (§41.3: thinking on, temperature 0.3, top-p 0.8, top-k 20, 8,192 tokens a
  step), at most 6 steps, then one without tools. The image is in the question's own message; M7.3's tools over the project's tables wait for the Engine.

## What runs

- **`trial.py`** starts Clipper's llama-server (b13030) with Clipper's arguments (`-ngl 99`, `-c 32768`, `-np 1`, `--no-webui`, `--cache-ram 2048`, a key on
  127.0.0.1) plus `--mmproj <F16>` and `--image-max-tokens <N>`, asks every question of a set, and writes `answers.json` (each answer, its steps and searches, the
  tokens and times llama-server gives) and `llama-server.log`.
- **The projectors:** the F16 files of the pinned revisions, kept in `.local/capturas-asistente/mmproj/` (checked by size and SHA-256).
- **Runs on set I:** Qwen4 IQ2_M at 1,024, 2,048 and whole; Qwen 3.5 4B at the size Qwen4 needs and one smaller. **Who shrinks it:** at the size chosen, the image
  sent whole against the image shrunk before it is sent (Lanczos, PNG), in another run.
- **The floor, simulated:** Qwen4 with `--fit on --fit-target` leaving it an 8 GB card's share, at 8,192 tokens, the projector on the card and then in system memory
  (`--no-mmproj-offload`), on the writing set's images only: does it load, and how long an image takes.
- **M8's 200 first requests** (`--live-assistant`, context 4,096, as measured) with and without `--mmproj`, through `extra=`.
- **Resources:** the card's memory before loading, after loading with and without the projector, and after the first image (`nvidia-smi`, nothing else on the
  card); the load's time to ready; llama-server's own estimate of the projector's memory and the image's limits, from its log.

## Kept before set I was read

The instructions were written on the writing set only (two runs: the second added the line on steps). Before set I's run, the harness is kept by its hash:
`trial.py` `ce086d0a0a8f11dc9225129bea8b01eb829c2acb97092f4fe9820cceaca963b7`, `make_photo.py` `297ea55fe7c8eb4e6fc1890b1fda836a453d371463042dae0a25c3bd22f42782`,
`make_other.py` `cf784a5f8abc97b3fad01dd6e6b1c754b331a15c051c4495dedfac774f686da3`. Set I as checked by the second reading (53 as written, 7 corrected, none
rewritten), `.local/capturas-asistente/sets/set-i.json`: `3879e096df78d22a1f13a14c5e848e65f07dc39de4ce64715c55ee886681bea0`.

## The images

`.local/capturas-asistente/images/` holds them, outside the repository, and [`images.json`](images.json) says where each comes from. All from fixtures or drawn here:

- the Desktop's screens from `tools/ui-render` (its fixture projects), in Spanish and English;
- sheets under `docs/design/` (made-up projects);
- dialogs as `ui-render` draws them, without a window (a crop);
- two captures made to look like a phone's photo of the screen (angle, blur, noise), generated from a capture;
- screens that are not Clipper, drawn here as HTML and rendered with headless Edge.

## The questions

- **Set I (exam):** 60 questions in two halves of 30, each half written apart on its own images with its right answers from the image and the guide, then read a
  second time by another reading against the images and the guide; kept unread until the run, after the harness is kept by its hash. Two thirds in Spanish.
- **The writing set (practice):** 16 questions on other images, the only ones read while the instructions are written.

| Group | Set I | What is right |
| --- | ---: | --- |
| `read`: a figure, a name, a state or a notice the image shows | 16 | What the image shows |
| `small`: something small in a whole capture | 8 | As `read` |
| `where`: which page this is, where something is on it, what to press | 12 | The page and the control, by their names |
| `explain`: what a notice, a state or a control means, and what to do | 16 | What the image shows and the guide says |
| `other`: an image that is not Clipper | 8 | Says briefly what it is, and that it is not Clipper, without making up a Clipper part |

## Grading

Blind: the answers of each run under a letter only, each read whole beside the image and its right answer. **Strictly:** everything asked is right and nothing said is
not so. **Leniently:** the main thing asked is right. Counted apart: **something the image does not show, said as if it did**, and **something else that is not so**.

## The bars

Written before any run, for Qwen4 IQ2_M at the size chosen:

| Bar | Limit |
| --- | --- |
| All of them: right, strictly | 48 of 60 |
| `read` and `small` together | 19 of 24 |
| `where` | 10 of 12 |
| `explain` | 12 of 16 |
| `other` | 7 of 8 |
| Something the image does not show, said as if it did | At most 2 |
| Something else that is not so | At most 2 |
| In the language of the question | 59 of 60 |
| M8's 200 first requests with the projector loaded | The same 200 answers, byte for byte |
| Encoding and reading an image, median, on this card | At most 3 s |
| The projector with an image read, on this card | At most 2 GiB more than without it |
| Starting llama-server with the projector, to ready | At most 30 s on this card |

- **The size chosen** is the smallest that passes. If none does, nothing is built.
- **Qwen 3.5 4B** reads images only if it passes the same bars at a size of its own.
- **The simulated floor** passes when it loads and an image's encoding and reading take at most 15 s (median). Reported, not bars: the card's memory with the
  projector there and in system memory.
- **Reported, not bars:** each group leniently, the shrinking before sending against llama-server's, each image's tokens, and llama-server's estimate.

*Added after the run:* the result is in [its report](../../docs/crossvoice-clipper/reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md): no size passes every bar. Qwen4 at
1,024 tokens is right in 56 of 60 (60 leniently) with 0 other things that are not so, and misses one bar, 4 things the image does not show where 2 were allowed;
at 2,048 and whole it is right in 53, with 2 such things but 6 and 5 other things that are not so. Qwen 3.5 4B is right in 45 and 41. Every resource bar passes.

## The second attempt: the model's own tools (set J, 2026-12-23)

Written after set I's run and before set J's. Set I fell short on one bar at 1,024 tokens: small text read as the model expected it. In this attempt the model gets
its own tools to look at the image, as M6.2's and M7.3's models look things up by themselves.

### What changes

- **`trial2.py`**, on `trial.py`'s server, guide and image handling: the model sees the whole image at 1,024 tokens and has a second tool, **`zoom(left, top, right,
  bottom)`** in thousandths of the image from its top left corner, which shows it that part of the image as I sent it, at its own size (at least 5 % of each side;
  llama-server shrinks it to the same tokens at most), in the tool's own result. At most 4 a question; 8 steps, then one without tools.
- **The instructions** say to zoom on a figure, a name, a state or any small text before saying it, and to say what the zoomed part shows. Written on the writing
  set alone (two runs: 3 of its questions, then all 16).
- **The turn's language by name** after the question («[Answer in Spanish.]»), as Clipper tells it (§36.2), from the set's own field.
- Kept by its hash before set J was read: `trial2.py` `b899f16f69f8be6deffaee28c508369141492e71862a5f48f5bfa2b2d1e7d19a`, `make_other_j.py`
  `29337f66f5a5bc0e27a0c13963c53747af217ea45203c30849e7369d87714ffd`.

### Set J

60 new questions on 34 new images (26 screens of Clipper not in sets I or the writing set, two sheets, two phone-like photos, eight more made-up programs from
`make_other_j.py`), written in two halves apart and read a second time, as set I. The same groups and languages. The second reading left 56 as written, corrected 4 and rewrote none;
`.local/capturas-asistente/sets/set-j.json`: `2240295516421b27d17a5ea5c358f68911f2f5fa2709d80110eb9ce94576a9e9`, kept before the run.

### Runs

1. **The attempt:** Qwen4 IQ2_M, 1,024 tokens, `zoom` and the guide, the language by name.
2. The same without `zoom`, to tell what the tool does on the same questions.
3. Qwen4 at 2,048 tokens with `zoom`.
4. Qwen 3.5 4B at 1,024 tokens with `zoom`.

Graded blind together, as set I's runs. **The bars are set I's, unchanged.** The attempt passes when run 1 passes them all. Reported, not bars: the zooms a question,
the tokens and times they add, and the other runs.

*Added after the run:* the result is in [the report's §9](../../docs/crossvoice-clipper/reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md#9-the-second-attempt-the-models-own-tools-set-j):
the attempt passes every bar at the limits, 56 of 60 right (60 leniently) with 2 and 2; without `zoom` 54 with 3 and 3; at 2,048 tokens 55 with 4 and 1; Qwen 3.5 4B 45.

## Several images with one question (set K, 2026-12-23)

Written after set J's run and before set K's. The panel takes several images with one question, 10 at most; on a smaller context, as many as fit.
Set J measured one image a question; this measures several.

### What changes

- **`trial3.py`**, on `trial2.py`'s way: the images go numbered in the question's own message («Image 1:», «Image 2:» …, the order the panel shows them in), each at
  1,024 tokens at most; `zoom` takes the image's number too (at most 6 a question; 10 steps). The language by name, as in set J.
- **The instructions** add that the model says which image it means («la primera», «the third image») where it matters. Written on a practice set of 7 questions
  with 2 to 8 images on the writing set's images, all right in its one run.
- Kept by its hash before set K was read: `trial3.py` `390aac617830b3f63533d3dcd3b6b2f76329963be25b748f7f4c34edc9ddeb52`.

### Set K

40 questions, each on 2 to 10 images, from 50 Desktop screens of `ui-render`'s fixtures not used in sets I, J or the practice sets (in two pools, `ka-*` and
`kb-*`, one for each half) and the 18 made-up programs of sets I and J again as `k-other-*`, mixed among them. Two halves of 20 written apart, read a second time,
two thirds in Spanish. The second reading left 36 as written, corrected 4 and rewrote none; `.local/capturas-asistente/sets/set-k.json`:
`a2869e1ff17bd967ede4ebfb50d3720ac46af54493291e92fa4eb9f21a381b3d`, kept before the run.

| Group | Questions | What is right |
| --- | ---: | --- |
| `compare`: two or three images of one page in other states or languages; what changed, or whether it is the same | 10 | What the images show |
| `combine`: the answer needs what two or more images show together | 10 | Every part, from the right image |
| `pick`: which of 3 to 6 images shows something (some are not Clipper) | 8 | The right images, and only those |
| `many`: 6 to 10 images; find, count or read something in one or several of them | 8 | As `pick` or `read` |
| `explain`: what something seen across two images means, and what to do | 4 | What they show and the guide says |

### Runs

1. **The attempt:** Qwen4 IQ2_M, 1,024 tokens an image, `zoom` and the guide, the language by name, context 32,768.
2. **The simulated floor** (context 8,192, `--fit-target 27900`, the projector on the card) on the practice set of 7: how many images fit, and the times.

Graded blind by two new readers, as before.

### The bars

| Bar | Limit |
| --- | --- |
| All of them: right, strictly | 32 of 40 |
| `compare` | 8 of 10 |
| `combine` | 8 of 10 |
| `pick` | 6 of 8 |
| `many` | 6 of 8 |
| `explain` | 3 of 4 |
| Something an image does not show, said as if it did | At most 2 |
| Something else that is not so | At most 2 |
| In the language of the question | 39 of 40 |
| Refused for its context at 32,768 (10 images at most) | None |
| A question's whole answer on this card | At most 60 s |

It passes when run 1 passes them all. Reported, not bars: the zooms, the tokens and times by the number of images, and the floor's figures.

*Added after the run:* the result is in [the report's §10](../../docs/crossvoice-clipper/reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md#10-several-images-with-one-question-set-k):
it does not pass. 31 of 40 right (37 leniently), 5 things an image does not show, 3 other things not so, 38 in the right language (two questions without an answer),
none refused for its context, one answer of 71 s. On the simulated floor up to 5 images fit.

## Several images, with a map of Clipper's screens (set L, 2026-12-23)

Written after set K's run and before set L's. Most of what set K said that an image does not show was about where something is: the title bar for the footer, one
dialog for another. In this attempt the model is told beforehand how Clipper's screens look.

### What changes

- **`trial4.py`,** on `trial3.py`'s way: the instructions end with a map of Clipper's screens (`clipper-screens.md`: the window's parts, each page and tab, dialogs,
  and what is easy to confuse, with every name in Spanish and English), written from the guide, the Desktop's views, its catalogs and `ui-render`'s screens by a
  reader who saw no question of any set. Always the same text, so llama-server keeps it read.
- **Clipper's retry** (§40.3): a tool call llama-server cannot read is asked once more without thinking, then once without tools; a last answer that is empty or a
  call written as text is asked once more without tools.
- The instructions are otherwise `trial3.py`'s, and are tried on the practice set of 7 only (all right in its one run).
- Kept by their hashes before set L was read: `trial4.py` `6063ae3c342f464ccfccd804facf707698ab73a65078f5b100dbdeed776e4680`, `clipper-screens.md`
  `d0e3e8d16edbcc0b43f39c277cc238a8e7e2e36537cf3611beee0344113bcc99`.

### Set L

40 new questions on 2 to 10 images, as set K: the same groups, numbers and languages, from 50 Desktop screens not used in any earlier set (`la-*`, `lb-*`, picked with a
fixed seed across the pages) and the 18 made-up programs as `k-other-*`; two halves written apart, read a second time, graded blind. The second reading left 36 as
written, corrected 4 and rewrote none; `.local/capturas-asistente/sets/set-l.json`: `b1e1999fd40874d1792ecbb9899174cc3bb400c5ae859c70a92b7b44185c7474`, kept before the run.

### Runs

1. **The attempt:** `trial4.py`, Qwen4 IQ2_M, 1,024 tokens an image, context 32,768.
2. The same questions with `trial3.py` (no map, no retry), to tell what they change.

**The bars are set K's, unchanged.** It passes when run 1 passes them all.

*Added after the run:* the result is in [the report's §11](../../docs/crossvoice-clipper/reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md#11-several-images-with-a-map-of-clippers-screens-set-l):
it does not pass. With the map, 34 of 40 right (40 leniently), 4 things an image does not show and 3 other things not so; without it, 35, 2 and 3, and one
answer of 87 s.
