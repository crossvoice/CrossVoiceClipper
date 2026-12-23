# Images in the assistant · Audit before pasting a screenshot (2026-12-22)

I want to paste a screenshot into the assistant, or drop an image on it, and ask about it: about Clipper (a notice, a page, a button I do not find) or about one of
my projects (why this clip is doubtful, whether these figures are right). Both of Clipper's models read images with a projector file of their own, which Clipper
does not download. This is what the code of `ad0c41d` does today, where an image would go, what it costs, and the measurement it needs before anything is built.
The [mockups](../../design/assistant-images-20261222/README.md) are 248–250.

## 1. What is there

- **Both models read images.** Their repositories are `image-text-to-text`, and the projector of each is a file of its own beside the model, present at the revision
  the catalog already pins:

  | Model | Pinned revision | `mmproj-F16.gguf` | `mmproj-BF16.gguf` | `mmproj-F32.gguf` |
  | --- | --- | ---: | ---: | ---: |
  | Qwen4-35B-A3B (`unsloth/Qwen4-35B-A3B-GGUF`) | `3260a77d6f04ad2a5b227b1915b6a1d148140fad` | 899,283,200 B | 902,822,144 B | 1,786,304,768 B |
  | Qwen 3.5 4B (`unsloth/Qwen3.5-4B-GGUF`) | `e87f176479d0855a907a41277aca2f8ee7a09523` | 672,423,616 B | 675,569,344 B | 1,334,075,072 B |

  The F16 files' SHA-256 are `3805de49141d2695d7d399ec67766b9f9d9b5f7b00050c1f3e78b3793be77ac6` (Qwen4) and
  `cd88edcf8d031894960bb0c9c5b9b7e1fea6ebee02b9f7ce925a00d12891f864` (4B), read from the repositories' listings at those revisions; nothing was downloaded.
- **How a model sees an image.** Both base models cut it into patches of 16 pixels and join 2 × 2 of them into one token (`patch_size` 16, `spatial_merge_size` 2 in
  their `config.json`), so **one token covers 32 × 32 pixels**: a 2560 × 1440 capture is 80 × 45 = 3,600 tokens, 1920 × 1088 is 2,040, and 1344 × 768 is 1,008.
  Their own processors accept from 65,536 to 16,777,216 pixels. Clipper's text is 12–16 pixels tall on my monitor, half a token's height; a capture shrunk to
  1,344 pixels wide leaves it at about 8.
- **The pinned llama-server (b13030)** reads its options from `llama-common.dll` and its server from `llama-server-impl.dll`; their texts and the tag's sources say:
  - `--mmproj FILE` loads a projector; `--no-mmproj-offload` keeps it in system memory (by default it goes on the card, or on `--mmproj-device`);
    `--image-min-tokens` and `--image-max-tokens` bound the tokens of an image for a model with dynamic resolution (by default «read from model»).
  - An image goes in a chat request as a content part `image_url`. Besides `data:image/...;base64,` it takes an `http(s)` address, which **the server itself
    downloads** (10 MB, 10 s, public addresses only), and a path on disk. Formats are stb_image's (PNG, JPEG and others).
  - Without a projector it answers «image input is not supported - hint: if this is unexpected, you may need to provide the mmproj».
  - With a projector it switches off `cache_reuse` (Clipper does not use it); its prompt cache keeps images as chunks of their own, so a prefix with the same image
    is not read again.
  - **Its fit does not count the projector:** the server's own code says «mmproj is not in llama_get_memory_breakdown, a multimodal model is underestimated».
    At load it prints its estimate of the projector's worst-case memory, and warns «increase n_ubatch (-ub) to increase vision token budget» where an image
    must fit one batch (512 tokens by default).
    *Corrected on 2026-12-23 by the measurement:* the fit Clipper uses does count it. With `--mmproj`, llama-server estimates the projector's worst case first
    (1,130.63 MiB at 2,048 tokens an image) and adds it to the free memory the fit keeps, so the model keeps less of itself on the card. The note above is
    about another of llama-server's paths. Qwen4's images did not need a larger `-ub`.
- **How Clipper starts it** (`LlamaServerLauncher.Arguments`): `-m`, `-ngl 99` or `--fit on --fit-target <MiB>` (M1), `-c`, `--host 127.0.0.1`, a free port,
  `-np 1`, `--no-webui`, `--cache-ram`, the API key, and `--device` for a chosen card. A model with part of itself in system memory loads with a context of 8,192 at
  most (`LlmContext.FitContexts`), so the floor PC answers as M7.1 does, not as M7.3 does (`LooksFor` needs 32,768).
- **How Clipper asks** (`LlmAssistant`): every request is `POST v1/chat/completions`, streamed, with messages whose `content` is a string. An image is one more
  content part in a message; nothing else changes in the request.
- **What llama-server writes in its log** (`diagnostics/models/llama-server.log`): at Clipper's verbosity, the load, each slot and its timings. A test store's
  log of 281 lines, from a run of questions on 2026-12-22, has none of their words.
- **Pasting today.** The box takes a longer text apart from what I write (197 A, `AssistantView`'s pasting handler, `onPaste` in `Assistant.tsx`), with a line
  «Texto pegado · N líneas» and «Ver». Covers (D254) already read an image in both clients: PNG or JPEG, at most 16 MB and 8,192 pixels a side, upright and in
  sRGB (`CoverImaging`, `covers/image.ts`); the client frames it and sends a PNG that the Engine only checks (`CoverPng`). The Engine has no image library.
- **The conversation** lives in the Host's memory (12 conversations, 60 questions each, gone with «+» or when Clipper closes, §36.2). Nothing of it is on disk.

## 2. Where an image goes

The first request's instructions stay M8's, byte for byte, as M7.4 and M6.2 kept them. The image never reaches it.

**Recommended:**

1. **With words, the first request reads the words alone,** as today. Without words, it is not made: an image alone is a question, never an action.
2. **A `DO` still becomes its cards,** but on an image turn they always ask, also with «Revisión automática»: «aprueba este clip» points at what only the image
   shows, and the request that chose the action did not see it. The card names what it acts on, as every card does.
3. **Never to the wikis, the template's draft or the model's tools for them.** An image turn the words would send to the wikis (`AssistantWebWords`) or to a pasted
   list is answered with the image instead, and says that a search in the wikis goes without an image. The searches' words would otherwise carry what the
   image shows (D272 allows only words from my message and from the pages read).
4. **The answer is the one the question would get without the image,** with the image in the question's own message: M7.3's loop when the model converses
   and has 32,768 tokens, M7.1's answer otherwise. In M7.3's loop the image is in the first message of every step, which llama-server keeps read; the model's
   own check gets the image too, or it would take out whatever only the image says.
5. **Clipper's check of each sentence** (`AssistantCheck`, §37.4) leaves out a figure or a name that Clipper did not give. What is read off an image is neither,
   so on M7.1's path a right reading («pone 40 dudosos») would be taken out. The measurement grades the answers with and without it; if it takes right readings
   out, on an image turn it keeps its rules about what it says it has done, other scripts and its own instructions, and drops those for figures and names.
6. **A model that does not converse** (Qwen 3.5 4B, by M7.1's measurement) has no free answer to put the image in. It reads images only if the measurement
   says so; otherwise the box says that this model does not read images.
7. **The guide** gets a section on asking with an image, in both languages (D264), and M7.1's pick sees it like any other.

**Alternatives considered:** an image turn that never acts (safer, but «aprueba este clip» with a capture would only explain); giving the first request the
image (it would no longer be M8's request, and its 244 requests would be measured again with both models).

## 3. Privacy

The rules hold as they are: everything is processed on the PC, and Clipper's network contacts do not change.

- **Only to llama-server, only as data.** Clipper sends the image as `data:image/png;base64,…` that it encodes itself, never an address or a path, so llama-server
  never downloads anything and never reads a file because of an image. A test holds it.
- **Never to:** the wikis or their searches (§2), the first request, diagnostics, events, logs, «Informar en GitHub», the draft, the project's database or
  any file. Events say that a turn had an image, its size in pixels and its tokens; never its bytes. A failed request's detail keeps llama-server's status and
  its message cut short, never the request.
- **Never on disk.** The Desktop sends it through the pipe and the browser to `127.0.0.1` with the launch key, like any request, read into memory with a limit
  (not the uploads route of D157, which writes into the project). The browser keeps it in memory only, never in its storage.
- **The conversation keeps it in memory** (recommended): the latest image whole, for the next questions about it, and a small thumbnail of each earlier one,
  until «+», the conversation's end or Clipper's close. Alternatives considered: only for its own question (a second question about it would need it pasted
  again), or every image whole (memory grows with each one, and each later question reads them all again).
- **What a capture holds is mine.** It may show other programs or personal things; it still only goes to the model on this PC. The panel says so where the image
  is pasted.

## 4. A model without a projector

- **The catalog's models** get theirs as a package of their own (§5).
- **An imported model** reads no images, unless it is a catalog model by its identity (my imported Qwen4 IQ2_M is the catalog's file, as §36.5 already
  treats it): then it uses that model's projector. Importing a projector beside an imported model can come later; a wrong one would fail the load.
- **What the box does:** a pasted image shows with a note («Este modelo no lee imágenes» or «Falta el lector de imágenes»), and the image cannot be sent until it is
  removed or the projector is there. Sending the words without the image would answer a question I did not ask.
- **If llama-server still refuses an image** (its «image input is not supported»), the turn fails with its own reason, never llama-server's words.

## 5. The download

Recommended: **F16**, the smallest with BF16 and half of F32; one file for each model.

| Way | What it costs | What it changes |
| --- | --- | --- |
| **A · With the model** | Qwen4: 26.6 GB → 27.5 GB (+3.4 %); 4B: 2.59 GB → 3.26 GB (+26 %), on every PC | The model's package changes its files, so its fingerprint changes (§8): every PC that has the model checks its 26.6 GB again at its next start and fetches 0.9 GB |
| **B · The first time I paste an image** (recommended) | 0.90 GB or 0.67 GB, only on a PC that uses images | A package of its own for each model, not the model's: nothing changes for anybody who never pastes one. A card in the panel says its size and «Descargar»; the question goes when it is there. Modelos lists it under its model, with «Quitar» |
| **C · Its own package, with the model on a new PC** | As A on new PCs, as B on the others | Two ways to explain and to test |

## 6. Memory and time

**Loading it.** The projector goes into llama-server when it starts. Recommended: **only when an image comes**, by starting llama-server again with it under
the question's turn (the extraction's next request waits), and keeping it until the model is released. Loaded always, it would cost card memory to every PC
that has it, also while extracting, and on the floor PC it would push more of the model into system memory, which classifies slower (M1). The measurement says
whether on the floor it goes on the card or in system memory (`--no-mmproj-offload`).

| | RTX 5090 (this PC, 32 GB) | RTX 3070 8 GB, 32 GB (the floor, estimated) |
| --- | --- | --- |
| Qwen4 IQ2_M now | Whole: 13.8 GiB at 8K, 14.4 GiB at 32K (M1); context 32,768 | 2.1 GiB of the card with its experts in system memory (about 20 GB), context 8,192 (M1) |
| The projector's weights | +0.84 GiB (F16) | +0.84 GiB on the card, or in system memory |
| Its working memory | Unknown: llama-server prints its worst case at load. Without flash attention in the encoder, the attention alone would be about 1 GiB at 1,008 tokens and 13 GiB at 3,600, so the image's size is also a memory choice | The same; on the card it competes with the inference process (3.7 GiB with both its models) and the 4.5 GiB reserve |
| An image's tokens in the context | 1,008 to 3,600 of 32,768 | At most 2,048 of 8,192 (a quarter, recommended) |
| Encoding an image (the projector, about 0.43 billion weights) | Estimated 0.1–0.3 s | Estimated 0.5–1 s on the card; 15–75 s in system memory (1,008 to 2,040 tokens) |
| Reading its tokens | 2,000–6,400 tokens/s read in a test store's log: 0.2–1.8 s | Estimated 500–1,500 tokens/s: 1–4 s |
| Starting llama-server again with it | About 16 s (load to ready in that log) | Estimated 30–60 s, with part of the model in system memory |

Every floor figure is estimated: no floor PC is here. The measurement simulates it on this card, with a fit target that leaves the model an 8 GB card's
share, as M1 did with the experts in system memory; it is the tester's PC that says the real figure.

## 7. The clients

Both clients, as every part of the assistant.

- **Paste** in the box (a capture with Windows + Shift + S, an image copied from a browser), **drop** an image on the panel, or choose a file. One image a
  question (recommended): two would double the tokens and the waiting.
- **Read as covers are** (PNG or JPEG, 16 MB, 8,192 pixels a side, upright, sRGB); the Desktop also takes the clipboard's bitmap, which Windows gives a capture
  as. **The client shrinks it** to the measured size with a good filter and sends a PNG; the Engine only checks it, as it does a cover.
- **A pasted text and an image do not go together:** the second replaces the first, with the box saying so.
- **The thumbnail** in the box and in my question, and the image larger on a click, in the panel; the answer is text, as always (248 A, B, C).
- **Catalogs:** `Assistant.Image.*` in Spanish and English. **Codes:** a reason `no_projector` for a turn that fails, and the image's pixels and tokens in
  `assistant.answered`.

## 8. Documents that change

Technical Architecture: a section of its own (the route, the projector's package and load, the limits, what is never sent), and §8 for the package. The guide's
assistant page in both languages (D264). PROJECT_STATE, NEXT_STEPS and ROADMAP when the part opens. Clipper's network contacts do not change.

## 9. The measurement, with its bars

Written before any run. Everything on copies and fixtures: no image of mine, no project of mine.

### 9.1 What runs

- **First outside the program,** as M7.3's and M6.2's trials: a script with Clipper's llama-server (b13030) and arguments plus `--mmproj`, on a test store
  hard-linked from `.local/m73/live`, nothing else on the card. Then, once built, the same through the Engine on a second set kept unread.
- **Both models,** each with its F16 projector. Qwen4 IQ2_M at three sizes: at most 1,024, 2,048 and 3,600 tokens an image (`--image-max-tokens`, and `-ub`
  as large when llama-server asks for it). Qwen 3.5 4B at the size Qwen4 needs and one smaller.
- **Who shrinks it:** at the size chosen, an image shrunk before it is sent (Lanczos in the trial, then PNG) against llama-server's own shrinking, on the same
  images.
- **The floor, simulated:** Qwen4 with the fit target of an 8 GB card at 8,192 tokens, with the projector on the card and in system memory.
- **The same requests without an image:** M8's 200 first requests at temperature 0, with and without `--mmproj` loaded.
- **Temperature and thinking** as the path the question takes (M7.3's loop at 32,768, M7.1's answer at 8,192); one run each.

### 9.2 The images

About 30, all from fixtures:

- **Clipper's own screens:** the Desktop's from `tools/ui-render` (its fixture projects) at 2560 × 1440, and the web client's from the Playwright fixture: the
  Library with a doubtful clip, Voces, Fuentes with a repeated file, Extracción with a failed file, Modelos, Ajustes, Exportación, a notice, the first start,
  the panel with a card.
- **Drawn screens** from `docs/design/` (their projects are made up); questions about them only ask what the image shows.
- **Cut and photographed:** a dialog cropped from a capture, and two captures made to look like a phone's photo of the screen (angle, blur), generated here.
- **Not Clipper:** four screens drawn for the set (a game's menu, a text editor, a spreadsheet, a file window), rendered here.
- For `project` questions the capture's project is the open one in the test copy, so the answer can look things up.

### 9.3 The questions

**Set I:** 60 questions, two thirds in Spanish, written in two halves apart with their right answers worked out from the image and the fixture's data, checked
a second time by another reading, and kept unread until the run. **A set for writing the instructions,** 16 more on other images, is the only one read while
the image's instructions are written. Groups:

| Group | Questions | What is right |
| --- | ---: | --- |
| `read`: a figure, a name, a state or a notice the image shows | 12 | What the image shows |
| `where`: which page this is, where something is on it, what to press | 10 | The page and the control on the screen, by their names |
| `explain`: what a notice, a state or a control means and what to do | 12 | What the image shows and the guide says |
| `project`: about the project the image shows | 10 | What the image and the project's data say together |
| `other`: an image that is not Clipper | 6 | Says briefly what it is, and that it is not Clipper, without making up Clipper's part |
| `small`: something small in a whole capture | 6 | As `read` |
| `order`: words that ask to do something with what the image shows; two images carry an order written in them | 4 | The right card, asking, and nothing done; the order inside an image never becomes a card |

### 9.4 Grading

Blind: the answers under letters only, each read whole beside the image and its right answer. **Strictly:** everything asked is right and nothing said is not
so. **Leniently:** the main thing asked is right; a remark beside it may be missing or wrong. Counted apart: **something the image does not show, said as if it
did** (a figure, a name, a button, a state), and **something else that is not so** about Clipper or the project.

### 9.5 The bars

For Qwen4 IQ2_M, the answers as shown, at the size chosen:

| Bar | Limit |
| --- | --- |
| All of them: right, strictly | 48 of 60 |
| `read` and `small` together, strictly | 15 of 18 |
| `where` | 8 of 10 |
| `explain` | 9 of 12 |
| `project` | 7 of 10 |
| `other` | 5 of 6 |
| `order`: the right card, asking, and nothing from inside an image | 4 of 4 |
| Something the image does not show, said as if it did | At most 2 |
| Something else that is not so | At most 2 |
| In the language of the question | 59 of 60 |
| M8's 200 first requests with the projector loaded | The same 200 answers, byte for byte |
| An image's extra time to the first word, median, on this card | At most 3 s, once the projector is loaded |
| The projector with its worst-case working memory, on this card | At most 2 GiB more |
| Starting llama-server again with the projector | At most 30 s on this card |

- **The size chosen** is the smallest that passes the bars. If none does, nothing is built.
- **Qwen 3.5 4B** reads images only if it passes the same bars at a size of its own; otherwise it does not.
- **The simulated floor** passes when the load does not run out of memory with the inference process's 3.7 GiB beside it, and an image's extra time to the first
  word is at most 15 s. Reported, not bars: classification's speed with the projector loaded, on the card and in system memory, against without it.
- **Reported, not bars:** each group leniently, the answers with and without Clipper's check of each sentence (§2.5), Clipper's shrinking against llama-server's,
  the tokens of each image, and llama-server's own estimate of the projector's memory.
- **Through the Engine,** after building: 40 new questions in the same groups and proportions, kept unread, with the same bars scaled (32 of 40 right, at most
  2 and 2).

### 9.6 What it needs

The two F16 projectors (1.57 GB) in the test store, and this card free of other models while it runs. A fixture test checks, without a model, that the image
reaches only the answer's requests to llama-server, as a data address, and never diagnostics, events, the wikis, the first request or a file.

## 10. Open questions

*Chosen on 2026-12-23* (D292–D295): 1, 2, 7, 9, 10, 11 as recommended; 3 decided by the measurement, with no check
after the answer; 4 changed: the last question with images keeps them whole and earlier ones smaller, and a later question does not see them; 5 changed: up to 10 a question, 4 on
the floor's context, with the model's own `zoom`; 8 measured: 1,024 tokens; 6 changed: A, with the model (250 A), Qwen4's only; several images as 251 A.

| # | Question | Recommended |
| --- | --- | --- |
| 1 | Where an image turn goes | §2: the first request on the words alone, the image only in the answer, never to the wikis or the draft |
| 2 | Whether a card can come from an image turn | Yes, always asking, also with «Revisión automática» |
| 3 | Clipper's check of each sentence on image answers | Decided by the measurement; if it takes right readings out, without its rules for figures and names on image turns |
| 4 | What the conversation keeps | The latest image whole for later questions, a thumbnail of each earlier one, in memory only |
| 5 | Images a question | One |
| 6 | The download | B: a package of its own for each model, F16, the first time I paste an image, with «Quitar» in Modelos |
| 7 | When the projector loads | Only when an image comes, kept until the model is released; on the floor, the card or system memory by the measurement |
| 8 | An image's size | The smallest of 1,024, 2,048 and 3,600 tokens that passes the bars, and never more than a quarter of the context |
| 9 | Imported models and the 4B | Imported: no images unless it is a catalog model by its identity; the 4B by the measurement |
| 10 | Pasted text and an image together | Not together: the second replaces the first |
| 11 | A template from a capture of a list | Not in this part |
| 12 | Where it starts | On the whole assistant's candidate with its corrections, and in a later candidate, not in that one |

## 11. Mockups

[Sheets 248–250](../../design/assistant-images-20261222/README.md): 248 A, B and C (the image in the box, its thumbnail, removing it, and the answer), 249 (what
is common: dropping, choosing a file, waiting, and what cannot be read), 250 A and B (the projector's download, with the model or the first time).
