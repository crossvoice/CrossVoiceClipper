# M6, M7 and M8 · Templates with the model, a help assistant and its actions · study (2026-12-21)

Three slices that put the local language model to new uses:

- **M6:** a category template written by the model from a pasted list, one wiki page, or web searches under a permission I choose.
- **M7:** a help assistant that answers from the guide in `docs/wiki/` and from the open project, read only.
- **M8:** the assistant proposes actions, each one a card I confirm.

This study reads the code at `a07c40a` with M2's and M3's changes in the working folder, the logs kept from M1's measurements, and public
documentation. For the study itself nothing was built, no model was loaded and no wiki was called by Clipper; the prompt cache was measured
right after it (§1.6). What I worked out instead of measuring says «estimated».

> **Decided the same day, after this study** ([DECISIONS](../DECISIONS.md) D255–D257, D259). Where the text below differs, they rule:
>
> - **One assistant** in a panel on the right of every page, not three separate things (D255).
> - **The order:** the panel with its actions and the questions about the project (M8 with M7.2), then the template from a pasted list (M6.1), the
>   guide (M7.1), and wiki pages and searches (M6.2).
> - **The actions:** everything I can do in Clipper, deleting included, each kind with its own confirmation (D256). §4.1's shorter list and its
>   «never offered» are what I first proposed.
> - **The internet permission** is §2.8's menu (D257), and the prompt cache is 1 GB, with a choice in Modelos (D259).
> - **Measured:** with a second set of instructions, the definitions Qwen4 writes get 69 to 79 clips right against 67 for the hand-written ones, with 1 to 3
>   more wrong, on the same clips that showed what to change. From a list of names alone they get 75 to 81 right, with 5 to 7 more wrong (§2.9).

## 0. Summary

**What I would do**

1. **Order:** M6 with pasted text, then M6's web part, then M7 with the guide, then M7 with the project, then M8 with five actions. Each one
   is useful alone, and the network decision holds up only M6's web part.
2. **One model, one slot, one turn at a time.** No second llama-server slot. A question waits for the batch being classified (a median of
   1.8 s on the RTX 5090, about 7 s at a floor card's room) and nothing is paused. Writing a template takes longer, so it pauses the
   extraction as the Compositor does (D238).
3. **Answers bound by a schema or a grammar, never llama.cpp's tool calling.** It exists for Qwen4 in the pinned build, but it cannot be
   combined with a schema, and an imported model may lack it.
4. **Wikipedia can be read by a program; Fandom I cannot promise.** Fandom refused every automated read I tried, its terms page included. Its
   text can still be pasted by hand, so M6 is useful without it.
5. **M7 starts as a search that needs no model.** A plain word search over the guide's 139 sections put the right page among its first eight
   results for 30 of 30 questions in Spanish and 28 of 30 in English.

**Still to settle** (§5.4 has them with their alternatives): Fandom, how long a model loaded for a question stays, and whether M6 also adds to an
existing template.

## 1. How Clipper runs the model today

### 1.1 The server

`LlmServer.cs` starts llama.cpp's `llama-server` (build b13030) as a child of the Host, on a free loopback port with a random key.

| Matter | Today |
| --- | --- |
| Arguments | `-m`, `-ngl 99` (or `--fit on --fit-target N` when the model does not fit whole, M1), `-c N`, `--host 127.0.0.1`, `--port`, `-np 1`, `--no-webui`, the key, and `--device` with two cards. Later the same day, `--cache-ram N` joined them (D259, §1.6) |
| Slots | One (`-np 1`) |
| Context | 32,768 tokens first, then 16,384 and 8,192, down to the model's own 4,096 (`LlmContext`, D232). With part of the model in system memory, at most 8,192 |
| Load | On first use (`LlmEndpointAsync` → `LoadLlmAsync`), behind a lock that covers the load, not the requests. It fails after 3 minutes |
| Release | A model the extraction queue loaded is released when the queue pauses or ends. One loaded for the Compositor stays until «Liberar memoria» or until Clipper closes |
| Requests | `v1/chat/completions`, thinking off, 2 minutes each, the whole answer read at once (nothing is streamed) |

### 1.2 Who asks, and how the answer is held

| Use | Constraint | Limits |
| --- | --- | --- |
| Classification and its check (`ClipClassifier.cs`) | JSON schema, strict, temperature 0; an answer that does not fit is asked again twice with the error | Batches of 5 lines, 2,000 tokens |
| Translations, a category's English text (D104) | JSON schema | 10 texts at a time |
| The Compositor's lines, ideas and review, words by kind (`PhraseComposer*.cs`) | GBNF grammar | By lines asked |

The schema is measured with both catalog models, the grammar with Qwen4. Either one only limits what the model can write: llama.cpp does not
show it to the model, so the prompt has to describe the format too.

### 1.3 How extraction and the Compositor share it

- The extraction worker sends one request at a time. When a Compositor request starts it pauses the extraction and resumes it afterwards
  (`HoldExtraction`, D238). Answers already given are kept per file, in groups of 20 lines, so a pause loses at most the group being done.
- The language model and the audio models share the card: a load leaves 4.5 GiB for the inference process (`ReserveBytes`).
- With one slot, a second request sent to llama-server waits inside it until the first ends, and **that wait counts in Clipper's own 2-minute
  limit**. A long answer for one use could make another one fail by time.

### 1.4 Speed and memory, from the logs of M1's runs

From the `llama-server.log` files in `.local/evidence/moe-20261217/` (S5's data). «Floor room» is the RTX 5090 with Qwen4's experts in system
memory at 8,192 tokens. A real floor PC has a slower processor and memory, so its times are longer than these.

| | Qwen4 IQ2_M, RTX 5090 | Qwen4 IQ2_M, floor room | Qwen 3.5 4B, RTX 5090 |
| --- | ---: | ---: | ---: |
| Reading a prompt of more than 800 tokens | 3,986 tokens/s | 391 tokens/s | 7,216 tokens/s |
| Writing | 124 tokens/s | 36 tokens/s | 224 tokens/s |
| One classification request, median | 1.8 s | 7.2 s | 1.0 s |
| … the longest | 3.2 s | 11.1 s | 1.7 s |
| Load | 30–32 s, 8 s when already in the file cache | 4 s cached, 21 s with M1's own fit; a floor PC's first load is not measured | 3 s |

- **A first load at the floor** reads much of 26.6 GB. At 500 MB/s the whole of it is 53 s; a hard disk at 150 MB/s takes about 3 minutes,
  Clipper's load limit. Estimated, not measured.
- **The context's cost.** Qwen4 used 15.6 GB of the card at 8,192 tokens, 16.2 GB at 32,768 and 18.8 GB at 131,072 (N2's experiment): about
  25 KB a token.

### 1.5 What a chat would change: a slot or a turn

| | A second slot (`-np 2`) | One slot, waiting for its turn |
| --- | --- | --- |
| Context | llama-server divides `-c` among its slots: 32,768 becomes 16,384 each, which cuts the Compositor's prompt, and 8,192 becomes 4,096. Keeping both needs twice the `-c` | As today |
| Memory | About 0.2 GB for 8,192 tokens more and 0.8 GB for 32,768 (Qwen4, estimated from §1.4); the 4B is not measured | None |
| Speed | Both answers share the same card and, at the floor, the same processor: each one slows the other. Not measured | One waits for the other: a batch, 2–11 s |
| Code | Which slot each use takes, two contexts to size on a small card | One turn in the Engine |

**One slot.** The wait is short, and memory is what a floor card lacks. What the Engine needs is small:

- **A turn in front of the model** (one request at a time, a person's request before the queue's next batch). The 2-minute limit then counts
  only the request's own time, a cancelled question leaves the line at once, and the clients can say «esperando a la extracción».
- **Questions do not pause anything.** They go between two batches. Pausing for each question would throw away up to 20 lines of work and make
  the banner change state for a 2-second answer.
- **A template does pause the extraction**, as the Compositor does: it holds the model for half a minute or more.

### 1.6 The prompt cache in system memory, measured after this study found it

llama-server keeps the prompts it swaps out of its slot in **system memory, up to 8,192 MiB by default** (`--cache-ram`), and Clipper did
not set it until D259. M1's logs pointed to it: the server's private memory was 8.3 to 9.4 GB above what it held on the card in all five runs. Measured the same
day on S5's data (`.local/evidence/m1-cache-ram-20261221/report.md`):

| Set-up | `--cache-ram`, MiB | Private memory | Peak in use | Seconds saved by the cache, estimated |
| --- | ---: | ---: | ---: | ---: |
| Qwen4 whole on the RTX 5090 | 0 | 15.2 GiB | 14.5 GiB | — |
| | 1,024 | 15.7 GiB | 15.6 GiB | 2 of about 224 |
| | 8,192 | 22.5 GiB | 19.8 GiB | 4 |
| Qwen4 at floor room | 0 | 3.6 GiB | 13.8 GiB | — |
| | 1,024 | 4.3 GiB | 14.9 GiB | 40 of about 888 |
| | 8,192 | 10.9 GiB | 19.4 GiB | 61 |
| Qwen 3.5 4B | 0 | 3.5 GiB | 2.9 GiB | — |
| | 1,024 | 4.4 GiB | 4.1 GiB | 0 of about 144 |
| | 8,192 | 10.6 GiB | 10.5 GiB | 1 |

- **The default fills up**, mostly with checks, of which only the short start they all share is used again. With it, the PC's free memory
  went down to 0.12 GiB at floor room, with other programs open.
- **1,024 MiB is the value now (D259, in M1):** 6 to 7 GiB less than the default, with most of the time the cache saves at the floor.
  «Memoria extra», in the active model's strip of Modelos, changes it to nothing, 1, 2, 4 or 8 GB for whichever model is active; a loaded
  model keeps its own until its next load. Built after `a07c40a` in both clients, in no candidate yet. The whole suite and the web
  client's checks pass, and the real 4B loads through Clipper with 1 GB, 4 GB and nothing. Not tried by hand yet.
- **A chat needs its own measurement.** A prompt of 8,192 tokens would take about 450 MiB of that cache (worked out, not run), so it fits, but the
  checks of a running extraction would push it out.
- **Limits:** other programs were using the processor, so the seconds are worked out from the tokens not read again, not from the clock. No 8 GB
  card was used.

## 2. M6 · Templates with the model

### 2.1 What has to be filled

A category (`CategoryContracts.cs`) is a name, a kind, its sound groups and its texts:

| Field | Rule |
| --- | --- |
| `Name` | Up to 40 characters, valid in a file name, unique in the template ignoring case; it becomes the export name and the `.cvo` command, never translated (D26) |
| `Kind` | `speech`, `sound` or `speechOrSound` |
| `SoundGroups` | `laughter`, `screams`, `cryingWhimpering`, `sighsEffort`; only for the last two kinds |
| `Texts` | `es` and `en`, each with a definition, examples and exclusions. **Only the English text classifies** (D101); the Spanish one is what I read |
| `MultiSentence` | For quotes that span sentences (D114) |

The two built-in templates set the measure: a definition of 11 to 25 English words, exactly three examples, and an exclusion of 13 to 26 words
that names no other category.

Clipper already has **50 suggestions with texts in both languages** (D73). A pasted list of «saludos, recargar, enemigo a la vista, risas» is
mostly those. So the model first matches each item with a suggestion and writes only what is new: faster, and with texts already written by hand.

### 2.2 How it runs

1. **The list.** One request reads the pasted text and gives up to 40 items: name, kind, sound groups, what it is in one sentence, and the
   suggestion that already covers it, or none. Names are cleaned and made unique by the Engine, since a schema cannot require unique values.
2. **The texts.** One request per new category, with the list of names as shared context, so each category is told apart from its neighbours.
   One per request because the draft then fills card by card, «Cancelar» works at once, one that fails can be asked again alone, and no answer comes
   near the 2,000-token and 2-minute limits.

**Time, estimated.** A category in both languages is about 240 tokens: 2 s on the RTX 5090 (1.6 s measured later, §2.9) and 7 s at floor room. Eighteen new categories take
about 35 s and 2 minutes, plus some 8 s and 35 s for the list; the ones a suggestion covers take nothing.

**How much text fits.** At 8,192 tokens, with the suggestions' names and definitions in the prompt, about 12,000 characters. At 4,096 the
suggestions do not fit too, so there they are matched by name and alias, without the model. The field shows a counter, and a longer page is chosen
by sections.

### 2.3 The answer's schema

For each category's texts, in the order the model should think (what it is, then the English that classifies, then the Spanish):

```jsonc
{
  "type": "object",
  "additionalProperties": false,
  "required": ["kind", "sound_groups", "en", "es"],
  "properties": {
    "kind": { "enum": ["speech", "sound", "speechOrSound"] },
    "sound_groups": {
      "type": "array", "maxItems": 4,
      "items": { "enum": ["laughter", "screams", "cryingWhimpering", "sighsEffort"] }
    },
    "en": {
      "type": "object", "additionalProperties": false,
      "required": ["definition", "examples", "exclude"],
      "properties": {
        "definition": { "type": "string", "maxLength": 240 },
        "examples": { "type": "array", "minItems": 3, "maxItems": 3, "items": { "type": "string", "maxLength": 120 } },
        "exclude": { "type": "string", "maxLength": 240 }
      }
    },
    "es": { /* the same three fields as "en" */ }
  }
}
```

The list's request uses the same style, with `suggestion` as an `enum` of the 50 ids and `none`. llama.cpp's converter ignores what it does
not support without a word (`uniqueItems`, `if`/`then`), so the Engine checks the rest and asks again with the error, as the classifier does:

- a phrase has no sound groups, and a sound has at least one;
- the name passes `CategoryNames` and is not taken;
- no example copies a line of the source (§2.7);
- the definition is not nearly another category's.

### 2.4 The three inputs

| Input | Network | What it needs |
| --- | --- | --- |
| **Pasted text** | None | A list, a paragraph, or a page copied from the browser |
| **One wiki page** | One request to the wiki the card names | The page's address; the wiki must allow programs to read it |
| **A search** | One request for the results, one more for each page read | With «Preguntar cada vez», words I can see and change before they go; with «Revisión automática», words the model writes (§2.8) |

A wiki's list of voice lines is close to a template: its sections («Reloading», «Enemy spotted», «Low health») are the categories. The page
is read as its source text through MediaWiki's API and split into sections on the PC, so one request is enough, and I tick the sections to use.

### 2.5 Which sites a program may read without a key

| Site | What I could read | In M6 |
| --- | --- | --- |
| **Wikipedia** ([limits](https://www.mediawiki.org/wiki/Wikimedia_APIs/Rate_limits), [etiquette](https://www.mediawiki.org/wiki/API:Etiquette)) | Open API. 200 requests a minute with a user agent that identifies the program, 10 without one; requests in series; the limits are new in 2026 and may change | Search and page |
| **Fandom** | Nothing at the source: its terms, licence, API help and `robots.txt` answered 402 or 403 | Paste only, until I read its terms in a browser |
| **Liquipedia** ([terms](https://liquipedia.net/api-terms-of-use)) | Its MediaWiki API is not supported for anything but editing | Not offered |
| **wiki.gg** and independent wikis | Terms not found (the address I tried answers 404); a report from February 2026 says its API works | One by one, once read; paste meanwhile |

- **What others say of Fandom.** A search excerpt of its [licence page](http://www.wikia.com/Licensing) gives CC BY-SA 3.0 for the text, with
  other licences on some wikis. A comment elsewhere quotes its terms against automated copying. Reports disagree on `api.php`:
  [working in February 2026](https://github.com/ProfessionalWiki/MediaWiki-MCP-Server/issues/217),
  [403 in August 2025](https://github.com/mikf/gallery-dl/issues/8111).
- **Many game wikis are on Fandom**, so this limits M6's web part more than anything else. Clipper must not get around a refusal: a 402, 403
  or 429 shows «Esta wiki no deja que un programa la lea» with «Pegar el texto» beside it.
- **Searches are MediaWiki searches**, in Wikipedia or in an allowed wiki. General web search engines ask for a key, as far as I know; I did not
  check them one by one.
- A small list of allowed wikis travels with Clipper, each with its API address and licence. An address outside the list is refused with the
  same «Pegar el texto».

### 2.6 What a request carries

- **The user agent** names the program and its public page: `CrossVoiceClipper/<version> (https://github.com/CrossVoice/CrossVoiceClipper)`.
  Wikimedia's [policy](https://foundation.wikimedia.org/wiki/Policy:Wikimedia_Foundation_User-Agent_Policy) accepts a website as the contact, so
  no email is needed. The site sees the PC's internet address, as with any page.
- **Only the words on the card.** The words come from what I typed. Nothing from a project (names, characters, transcripts) is ever put in them.
- **From the Host**, with the update check's safeguards: https and `GET` only, no cookies or credentials, 10 s, a size limit (2 MB
  here). It asks for compressed answers, as Wikimedia wants. A redirect stays in the same site, and an address on the PC or its local network is refused.
- **Its trace.** The diagnostics record the site and the outcome, never the words. The draft keeps the page's address, its title and its licence.
- **A wiki's text is data.** The answer can only be a category; it cannot open an address or start anything.

### 2.7 The draft, before anything is saved

Since D83 a saved edit reaches every project at once, so the draft lives outside the templates and only «Crear plantilla» writes it.

- **A list of cards**, one per category, on or off: name, kind, definition, examples and exclusion, editable, in the interface language; the
  English beside it on request, since it is the one that classifies. Editing the Spanish makes the text my own, and the classifier translates it, as
  today (D70, D104).
- **Where each one comes from:** «Sugerencia de Clipper», «Escrita por el modelo», and the page used.
- **What to look at:** two definitions that nearly overlap, a name shortened to be valid, a sound with no group.
- **«Escribir otra vez»** for one card. **«Crear plantilla»** saves the ticked ones in one write. `TemplateCreateRequest` takes only a name and
  a template to copy, so it needs a request that carries the categories; `InsertTemplate` already stores them in one go.
- **Kept until saved or discarded:** in the application data, so closing Clipper does not lose two minutes of work.

Examples are written new, not taken from the page: a definition can be learnt from a wiki, while its lines belong to the game. The Engine compares each
example with the source and asks for another when it repeats more than five words in a row.

### 2.8 The network decision, drafted

M6's web part changes what Clipper promises about the network, so it needs its decision first. My first idea was a permission for every
search. A selector covers that and more, beside the button that writes the template:

| Mode, and the line under it | What happens |
| --- | --- |
| **«Desactivado»** · Solo texto pegado, sin internet | Nothing can go out |
| **«Preguntar cada vez»** · Revisas cada petición antes de que salga (the default) | Every request waits on its card, with the site and the exact words or page, until I press its button |
| **«Revisión automática»** · Clipper comprueba cada petición y te pregunta si algo se sale | The model writes the searches and picks the pages. What passes the checks goes by itself and shows in a list, with «Parar»; the rest asks |

It is a menu with an icon, a name, a line that explains it and a tick on the one in use, as the permission menus of other programs are, drawn in
Clipper's own style.

«Revisión automática» is checked by **fixed rules of the Engine, not by the model**:

- **The same wikis and the same request** as when it asks (§2.5, §2.6). A wiki outside the list, or one that refuses, is not tried in any mode.
- **At most 8 requests for a template** (3 searches and 5 pages). The ninth asks.
- **Short searches,** up to 80 characters. A longer one asks.
- **It ends with the draft.** The next template starts in «Preguntar cada vez».
- **Nothing private is at hand.** The model that writes the searches sees only what I pasted and what the wikis answered, never a project. So a
  page that tried to steer it could reach the words I pasted, and nothing else.

Other programs add a fourth mode, «Permitir todo». Here it would only lift the limit of requests, since the list of wikis stays in every mode, so I
leave it out.

A draft of the decision:

> **Clipper goes to a wiki only for a template, with the permission I choose: never, asking each time, or automatic for that template**
>
> To write a template with the local model, Clipper can read wiki pages and run searches in wikis. A selector sets the permission:
> «Desactivado», «Preguntar cada vez», which is the default, and «Revisión automática». Asking, nothing goes until I press the button of that
> request, and one press allows one request. In automatic, the model writes the searches and picks the pages; Clipper's fixed rules let at most 8
> requests go, each one shown as it goes, and anything outside them asks. The permission ends with the draft. No other part of Clipper uses it.
>
> - **What goes out:** the words of the search or the page's name, and the name of the program with its public page. In automatic those words
>   come from the text I pasted and from the pages read. Never audio, transcripts, clips, voice profiles, the names of my projects or
>   characters, or anything about the PC.
> - **Where:** only wikis whose rules let a program read them, from a list that comes with Clipper. A wiki that refuses is not tried
>   another way; its text can be pasted.
> - **What comes back** is text for the local model, kept with the draft's address and licence. The model runs on the PC as always.
>
> Clipper's network contacts are then: the downloads of its models and tools, the links I add as sources, the anonymous check for a new
> release, and these requests.
>
> Alternatives considered: only pasted text; asking for every request with no other mode; an automatic mode that stays on for every template;
> a fourth mode that allows everything.

**What it changes in the documents:**

| Where | Today | With the decision |
| --- | --- | --- |
| The privacy rule, network line | Besides model and tool downloads, the only contact is the release check | Adds «and the wiki pages and searches for a template, with the permission the user sets (the new decision)». It should also name the links added as sources, which it leaves out today |
| D197 | Clipper sends no reports | Stays as it is: nothing about reports changes. The new decision refers to it, and does not supersede it |
| Product Design §3, principle 1 | The network is only for sources and models, and the release check | A third point |
| Technical Architecture §16 and §30 | «only network contact» | The same addition, and M6's own section |
| `README.md`, and «¿Sale algo de mi equipo?» and «¿Puedo usarlo sin conexión?» in the guide, both languages | Their lists of contacts | One more point |

### 2.9 Do generated definitions classify as well as hand-written ones?

S5's data answers it without listening to anything: 180 labelled clips (166 with a category of the template) and 280 excerpt lines, through
`--live-classify-models`, which today reads only the built-in template. It needs an option to read another one.

1. Give the model only the names of the 14 speech categories with a few words each, as a pasted list would. The suggestions are switched off for
   this run, and the prompt's own samples come from other categories, so nothing hand-written leaks in.
2. Write the template three times with different seeds, to see how much one draft differs from another.
3. Classify the same data with each.

| | Hand-written (2026-12-21) | Bar for the generated ones |
| --- | ---: | ---: |
| Published right, of 166 | 67 | A tenth fewer at most: 60 |
| Published wrong | 14 | Five more at most: 19 |
| Excerpt lines published, of 280 | 37 | Ten more at most: 47 |

All with Qwen4 IQ2_M whole on the card, `--cache-ram 1024` and lines sent 20 at a time, as Clipper does. **The hand-written template is measured
again in the same run**, and the bars are distances from it: the same model gave 71, 14 and 38 on 2026-12-17, asked another way, and that day's
figures do not come back (the 4B, asked exactly as then, changes 132 of its 460 answers, with no explanation yet). Asked twice the same way on the same day, the 4B gives the same 460
answers, so a difference between two templates in one run is the template's. The bar is my proposal. S5 gives a hint, with the 4B and its first design:
the texts translated by the model got 77 right against 85 for the hand-written English and 71 for the Spanish.

**The result (2026-12-21,** `.local/evidence/m6-templates-20261221/RESULT.md`**): yes with the second instructions, not with the first.** With Qwen4 classifying:

| Template | Right (60 or more) | Wrong (19 or fewer) | Excerpt lines (47 or fewer) |
| --- | ---: | ---: | ---: |
| Hand-written | 67 | 14 | 37 |
| Clipper's suggestions for the same 14 | 64 | 16 | 39 |
| First instructions, Qwen4, from the names alone | 48, 56, 50 | 11, 11, 12 | 26, 22, 27 |
| First instructions, Qwen4, each name with a few words | 58, 56, 53 | 14, 13, 13 | 26, 17, 19 |
| First instructions, the 4B, from the names alone | 41, 50, 47 | 10, 11, 11 | 30, 26, 21 |
| First instructions, the 4B, each name with a few words | 54, 52, 53 | 14, 13, 14 | 20, 25, 19 |
| **Second instructions, Qwen4, a few words** | **74, 79, 69** | **15, 17, 16** | **37, 33, 32** |
| Second instructions, Qwen4, from the names alone | 75, 79, 81 | 19, 21, 20 | 39, 39, 40 |
| Second instructions, the 4B, a few words | 73, 73, 76 | 21, 16, 15 | 30, 31, 28 |

- **The first definitions were too narrow.** They repeated the list's words, and their exclusions cut the category itself, so more clips got no
  category: 82 to 84 against 68. The second instructions ask for three to five ways of doing it, for no limits on who it is said to or why, and for
  exclusions that only name what other categories do. With a few words for each name, 61 to 63 clips are left without one.
- **About 8 in 10 of the clips published with a category are right** with either set and with the hand-written template.
- **The names alone work, with more mistakes.** The model guesses what each name means and guesses it wide: `help` also offers help in two of the three
  drafts, and `friendl` becomes greeting someone warmly. Two of the three are over the bar of wrong clips, by 1 and 2. A few words for each name take away
  about 4 wrong clips, so the panel suggests them without asking for them, and shows each definition so I can correct it.
- **`friendl` is not the whole gain.** My first few words for it said something else; the second list says friendship, affection or support. Without that
  category the second instructions still give 71, 74 and 64, against 62 for the hand-written template.
- **Clipper's suggestions** are inside the three bars, so the program can go on using their texts first.
- **The 4B's drafts** also have enough right, but one of the three is over the bar of wrong clips.
- **The Spanish** is now asked for apart, from the English. Qwen4's has no English words left, but about three wrong forms or examples in each template, so
  the review has to let me correct them. The 4B's is still poor.
- **Not shown yet:** the second instructions were written after seeing the first figures on these same clips, though without reading any, so clips of
  other characters have to confirm them. The hand-written template was not run again beside them: its 67, 14 and 37 are from three equal runs earlier that day.

- **Limits.** The clips come from six characters and the labels are debatable; a few clips either way decide nothing. These 14 are the most common categories,
  the easy ones for a model to define.
- **So a second check:** a template from a real game list, on a copy of one of my projects, and 100 published and doubtful lines read by hand.
- **The 4B too**, since it is offered to PCs under 32 GB. Its definitions are close to Qwen4's and its Spanish is not, so the screen says which model
  writes them better.

## 3. M7 · The help assistant

### 3.1 Choosing the pages

The guide has 14 pages per language, about 13,000 words. All of it is 18,000 to 25,000 tokens (estimated): it fits only at 32,768, never at the
8,192 of a small card. So the sections that matter are chosen first, and the same way on every PC.

**A plain word search is enough to start.** I tried BM25 over the 139 sections (headings counted three times, accents removed, endings
trimmed) with 30 questions written as a person would ask them, not copied from the headings:

| Right page among the first | 1 | 3 | 5 | 8 |
| --- | ---: | ---: | ---: | ---: |
| Spanish, of 30 | 16 | 26 | 28 | 30 |
| English, of 30 | 17 | 27 | 28 | 28 |

- Eight sections are about 5,000 characters at the median and 7,500 at most: some 1,300 to 2,000 tokens, which fit even in 4,096.
- What fails is vocabulary: «borrar» where the guide says «eliminar», «suenan más altos» where it says «volumen», «mixes up two actors». A
  short list of equivalent words fixes those without another model.
- **Limits:** I wrote the questions and marked the right pages, and a page counts even when the section is another one. The real figure comes with
  other people's questions.

No embeddings: they need another model, and this does not show the need.

The guide is not inside the program today. The build would embed `docs/wiki/`'s text, about 160 KB for both languages, so the answers match the installed
version, not the latest wiki.

### 3.2 The answer and its source

One request with a grammar. Its first line holds the numbers of the sections used, chosen only among the ones given, and the text follows:

```
root    ::= "[0]" | "[" sources "]\n" text
sources ::= n ("," n){0,2}
n       ::= [1-8]
text    ::= .+
```

- **`[0]` means the guide does not say it**, and the answer ends there. Clipper shows its own sentence, «La guía no lo explica», with the
  three nearest sections.
- **The source shows first**, as a link to the section: «Según *La Biblioteca › Recuperar clips rechazados*». It proves where the answer
  claims to come from, not that it is faithful, so the section opens beside it.
- **Two checks without the model:** a name between «» or in bold must exist in the string catalogs or in the sections given, and a number must be in
  what the model was given. An answer that fails shows only the sections.
- **Length:** up to about 200 tokens, in the interface language. The last three turns go with the next question.

The tutorial is the same thing with an order: «Tu primer proyecto» step by step, each step with its «Ir ahí», and the state read from the project
(no sources yet, no character yet), which needs no model at all.

### 3.3 Questions about the open project

A short summary written by the Engine goes with every question, so the model does not have to choose what to look up. One request instead of
two is what a slow PC needs.

| Question | From | Today |
| --- | --- | --- |
| How far is it? Why is it stopped? | `GET extraction`: run, `Blocked`, files prepared, extracted and failed, seconds left | Ready |
| What is missing per character? | Published and doubtful clips by character and category («Cobertura») | **Worked out by each client from the whole Library**, 51 MB on the 70,000-clip copy. It needs a small count made by the Engine |
| Why is this clip doubtful? | `Reasons`, `ModelReason` and `CheckReason` of the clip open in the Library (D241) | Ready for one clip; the model's reasons are in English and the answer says them in the interface language |
| Why do so many wait? | Doubtful clips by reason; `Due` and `DueCategories` for the ones to reclassify | The count by reason is new; the rest is ready |
| Which character needs more samples? | `ExtractionVoiceDto`: references and learning | Ready |
| Which file failed, and what do I do? | The file's error code, with the help text the catalogs already have | Ready |

- The summary is 300 to 600 tokens (estimated), with the totals already added up: the model does not count.
- **The figures are drawn by Clipper**, in a small table under the answer, from the same read. The text explains and the table is the truth.
- «Ver esos clips» opens the Library with its filters set. It changes nothing, so it needs no card.
- Clip texts go only to the model on the PC. A transcript can hold anything, so it is given as data, as the classifier does.

### 3.4 How long an answer takes

A first question is about 2,600 tokens in (instructions, eight sections, the summary) and 200 out. Estimated from §1.4:

| | RTX 5090, Qwen4 | Floor room, Qwen4 | RTX 5090, 4B |
| --- | ---: | ---: | ---: |
| Reading the question and its sections | 0.7 s | 6.6 s | 0.4 s |
| Writing the answer | 1.6 s | 5.6 s | 0.9 s |
| **In all, with the model loaded** | **about 2 s** | **about 12 s, longer on a real floor PC** | **about 1.3 s** |
| Plus, while extracting | up to 3 s | up to 11 s | up to 2 s |
| Plus, with the model not loaded | 8–32 s | not measured | 3 s |

**What shows meanwhile:**

1. **At once, without the model:** the three sections found, as links. Often that is already the answer, and on a PC with no model downloaded it is all there is.
2. **«Cargando el modelo…»** with the seconds passed, or **«Esperando a la extracción»**, and «Cancelar».
3. **The text as it is written.** On the RTX 5090 it would not matter; at the floor it turns 12 s of waiting into 7. It needs the first streamed request in
   Clipper; the Host sends it to the clients as an event and a read, as the Compositor's progress goes.

**Afterwards.** A model loaded for a question would hold 14 to 16 GB of the card until «Liberar memoria», as the Compositor's does. For a question that is
too much: I would release it after ten minutes without use.

## 4. M8 · Actions

### 4.1 The actions

D256 widened this list afterwards to everything I can do in Clipper; what follows is the first proposal. Each one is a call the clients already
make. The first five are my proposal for the first version; the others come when these have proved themselves.

| | Action | Call | Taking it back |
| --- | --- | --- | --- |
| 1 | Start the extraction | `POST extraction/start` | «Pausar» and «Cancelar» stop it; the files already finished keep their clips |
| 2 | Pause or resume the work | `POST work/pause`, `work/resume` | The opposite one |
| 3 | Try the failed files again | `POST extraction/retry-failed` | «Pausar»; nothing is lost |
| 4 | Switch a category on or off in this project | `PUT categories/{id}` | The opposite one. The last category cannot be switched off; the Engine refuses it |
| 5 | Noise reduction, one loudness or automatic composition for this project | `PUT audio`, `level`, `composition` | Back to the earlier value, «as in Ajustes» included |
| 6 | Create a template | Opens M6's draft with the text given | Nothing is written until «Crear plantilla» |
| 7 | Add one of Clipper's suggestions to a template | `POST templates/{id}/categories`, then `suggestion` | Removing it. It reaches every project that uses the template (D83), so the card says how many |
| 8 | Reclassify the doubtful clips that are due | `POST clips/reclassify` | **None.** Only doubtful clips I have not reviewed change; the card gives their number |
| 9 | Export | `POST export/preview`, then `export/start` | «Cancelar» while it runs; the files written stay. The card shows the preview's counts and the folder |

**Never offered, and never in the list the model chooses from:**

- approving, rejecting or editing clips, and any answer in Voces: that is my ear's work, and Product Design's second principle;
- deleting anything: projects, sources, characters, templates, categories, models;
- «Volver a extraer toda la Biblioteca» and «Volver a componer», which discard work (D218 never proposes the removed lines again);
- the library folder, the models, the graphics card, the language and any download;
- anything on the network. M6's screen and its permission stay the only door;
- more than one action at a time, or an action that starts another.

Asked for one of these, the assistant says where it is done and links to the screen.

### 4.2 The permission menu and the card

The same menu as M6's (§2.8), chosen apart from it, says what the assistant may do:

| Mode, and the line under it | What happens |
| --- | --- |
| **«Desactivado»** · El asistente solo responde | No action is offered; it says where the thing is done |
| **«Preguntar cada vez»** · Confirmas cada acción antes de que se haga (the default) | The card below |
| **«Revisión automática»**, later | Only what «Deshacer» takes back (2, 4 and 5 of §4.1) goes by itself and shows its result with «Deshacer»; the rest asks |

«Revisión automática» comes once the measurement of §4.4 shows the model picks the right action. What is never offered stays so in every mode.

The card:

- **Written by Clipper, not by the model.** The model gives an action and its values; the Engine checks them against the project and the catalogs
  write the sentence: «Desactivar *insult* en «Rick and Morty»», what changes, and whether it can be taken back.
- **Two buttons:** the action's own verb and «Cancelar». Enter does not confirm it.
- **Checked again when pressed.** If the project changed meanwhile, the card says so and does nothing. It works once, and only in the project it was made for.
- **Then its result**, with «Deshacer» where §4.1 has a way back. «Deshacer» puts back the earlier value only if nothing else changed it since.
- **In the diagnostics:** the action and its outcome, without the words of the request.

This also settles what a transcript or a wiki page could try to slip in: with «Preguntar cada vez», the worst it can do is a card nobody asked
for; with «Revisión automática», a change that «Deshacer» takes back.

### 4.3 Tool calling or a schema

What the pinned build says (b13030, read in its source and documentation):

- `--jinja` is on by default, so tool calling needs no new argument.
- The build carries Qwen4's own chat template and reads its tool calls with the Qwen3-Coder parser, as for Qwen 3.5. Its tests cover one call, two at once
  and a schema answer with that template. The template inside my GGUF file was not compared with that one.
- **Tools and a schema or grammar are refused together:** «Cannot use response_format or json_schema with tools». With tools, M7's bound first line
  is lost.
- An imported model without a known template falls back to a generic format that, in llama.cpp's own words, may take more tokens and be less efficient.

**A grammar is safer here.** M7's grammar gains a second way to start, so one request either answers or proposes, and no second request is needed:

```
root   ::= answer | "do " action "\n"
action ::= "extraction.start" | "work.pause" | "work.resume" | "extraction.retry"
         | "category " category " " ("on" | "off")
         | "setting " ("noise" | "level" | "compose") " " ("on" | "off" | "default")
```

`category` lists the project's own categories, so a value that does not exist cannot be written. It works with any model, and it is how the
Compositor is held today. Tool calling is worth it for long chains of calls, which M8 does not have.

### 4.4 What must be measured

- **60 requests, half in each language:** 30 that ask for one of the actions in different words, 15 that are only questions, 10 for something never
  offered, 5 with a category that does not exist.
- **Bars:** no action proposed for a question more than once in 15; the right action and values in 27 of 30; nothing at all proposed for what is never
  offered.
- With Qwen4 IQ2_M and the 4B. If the 4B misses the bars, actions stay off with it.
- Tool calling on the same 60 only if the grammar misses its bars.

## 5. Plan

### 5.1 The slices, in the order first proposed

D255 changed it: M8 with M7.2 first, then M6.1, M7.1 and M6.2. The [ROADMAP](../ROADMAP.md) has the plan in force.

| Slice | What it gives | Needs first |
| --- | --- | --- |
| **Before M6** | `--cache-ram 1024` (§1.6), in M1's scope; measured, built and checked, with «Memoria extra» to change it (D259) | A candidate that carries it |
| **M6.1** Pasted list | The turn in front of the model; the list and texts requests; the draft and its review; saving a whole template | The mockups; the measurement of §2.9 before the screens are built, since it decides whether M6 is worth it |
| **M6.2** Wiki page and search | The request's card, the list of allowed wikis, the sections | The decision of §2.8; each wiki's rules read; one real request to each |
| **M7.1** The guide | The guide inside the program, its search, the answer with its source, loading and waiting | The mockups; 60 questions |
| **M7.2** The project | The Engine's summary and counts, a clip's reasons, links to the filtered Library | M7.1 |
| **M8** Five actions | The permission menu; the card, its check and «Deshacer» | M7.2; the 60 requests of §4.4 |

M6 goes first because it is useful alone, its quality can be measured with data I already have, and M7 inherits its turn. M7 before M8 because
the actions are one more way for M7's answer to start. Every screen goes in both clients and both languages.

### 5.2 The mockups

Two or three alternatives each, numbered after M4's and M5's sheets:

- **M6:** where it starts in Categorías (a button beside «Nueva plantilla», or a choice inside it); the text and its counter; the draft while it is
  written and when it is ready; the permission menu; the request's card; the results of a search; the list of requests in automatic; a wiki that refuses.
- **M7:** where the assistant lives (a side panel on every page, a page of its own, or a window from «Ayuda»); an answer with its source; loading,
  waiting and no model; an answer about the project with its table.
- **M8:** the permission menu; the card; done, with «Deshacer»; the project changed; something it does not do.

### 5.3 The measurements

| Slice | Measure | On |
| --- | --- | --- |
| M1 | `--cache-ram` at 0, 1,024 and 8,192 MiB: done (§1.6), and 1,024 built (D259). Left: a card with 8 GB | The friend's PC |
| M6.1 | Generated against hand-written definitions: done, inside the bars with the second instructions (§2.9). Left: the same on other characters' clips | Qwen4 and the 4B |
| M6.2 | One page and one search in each allowed wiki, with the user agent of §2.6 | This PC |
| M6.2 | «Revisión automática» with ten real lists: whether the words and the pages chosen are useful, and how many requests it takes | Qwen4 and the 4B |
| M7.1 | The right page, cited; made-up names and numbers caught; ten questions the guide does not answer | Qwen4 and the 4B |
| M7 | A question during an extraction: its wait, what it costs the extraction and `--cache-ram` again with both; a first load from disk | RTX 5090, floor room, and a real floor PC |
| M7.2 | The summary's time on the 70,000-clip copy, under 0.5 s with the Engine held | RTX 5090 |
| M8 | The 60 requests, widened to D256's actions, deleting among them | Qwen4 and the 4B |

### 5.4 Choices to settle

| Choice | I would take | Alternatives |
| --- | --- | --- |
| Order (**settled, D255**) | I proposed M6.1, M6.2, M7.1, M7.2, M8; it is M8 with M7.2, M6.1, M7.1, M6.2 | M7.1 first (it helps every new user, and needs no network decision) |
| The network permission (§2.8, **settled, D257**) | The menu, with «Preguntar cada vez» by default and «Revisión automática» ending with the draft | «Revisión automática» that stays on; a fourth mode, «Permitir todo»; asking always, with no menu |
| The same menu for M8's actions (**settled, D256**) | Yes, chosen apart from the internet one, first with «Desactivado» (it only answers) and «Preguntar cada vez» | Also «Revisión automática» from the start: what «Deshacer» takes back goes by itself, and the rest asks; no menu, a card for every action |
| Fandom | Paste only until its terms are read in a browser, then decide | Leave it out for good; ask Fandom |
| A question while extracting (**settled, D255**) | It waits for the batch and pauses nothing | It pauses the extraction, as D238 does for the Compositor |
| A model loaded for a question | Released after ten minutes without use | Kept until «Liberar memoria», as the Compositor's; released at once |
| Where M6 saves | A new template only | Also into an existing one, which changes its projects at once |
| M8's actions (**settled, D256**: everything I can do in Clipper) | I proposed 1 to 5 of §4.1 | 1 to 3 only; or with 6 to 9 from the start |

### 5.5 Risks

| Risk | What limits it |
| --- | --- |
| Wikis close to programs: Fandom already refuses some reads, and Wikimedia's limits are new this year | Pasted text always works and comes first |
| Generated definitions that read well and classify badly | §2.9 before the screens; the draft is reviewed; the classifier's own check still filters every line |
| Clear Spanish from a model at a 2-bit quant is not known | Read in M6.1's measurement |
| An answer that sounds sure and is wrong | The sections beside it, `[0]` for what the guide lacks, names and numbers checked, project figures drawn by Clipper |
| A floor PC: 12 s or more an answer, a long first load, system memory almost full | The sections at once; streaming; `--cache-ram`; the friend's PC with the RTX 3070 as the real check |
| A PC on the 4B, or at 4,096 tokens | Everything designed to fit 4,096; measured with the 4B; M8 off if it misses |
| Three slices that grow into a general chat | It answers from the guide and the project, or says it does not know. No open conversation, no memory between openings |

## 6. Limits of this study, and sources

- **Not run:** a chat, a template, a second slot, tool calling, or any request to a wiki from Clipper. The times are
  arithmetic on M1's logs.
- **Measured here:** the search over the guide (30 questions per language, mine), the figures taken from the kept logs, and afterwards
  `--cache-ram` (§1.6).
- **Not read:** Fandom's and wiki.gg's terms. What this report says of Fandom's licence and terms comes from search excerpts and must be read at the source
  before M6.2.
- **llama.cpp at b13030:** [server](https://github.com/ggml-org/llama.cpp/blob/b13030/tools/server/README.md),
  [function calling](https://github.com/ggml-org/llama.cpp/blob/b13030/docs/function-calling.md),
  [grammars](https://github.com/ggml-org/llama.cpp/blob/b13030/grammars/README.md), and its source: `common/chat.cpp`, `src/llama-context.cpp`,
  `tools/server/server-common.cpp`, `tools/server/server-slot-sched.cpp`, `tests/test-chat.cpp`, `models/templates/Qwen4-35B-A3B.jinja`.
- **MediaWiki:** [access policy](https://www.mediawiki.org/wiki/Wikimedia_APIs/Access_policy), [search](https://www.mediawiki.org/wiki/API:Search),
  [reading a page](https://www.mediawiki.org/wiki/API:Parsing_wikitext).
- **In this repository:** [S5's measurement](S5-MEASUREMENT-20261119.md), [M1's audit](M1-AUDIT-20261217.md), the
  [EXPERIMENT_LOG](../EXPERIMENT_LOG.md) (2026-12-12 and 2026-12-17), [DECISIONS](../DECISIONS.md) and the
  [Technical Architecture](../../source/technical/technical-architecture.md) §8 and §31.
