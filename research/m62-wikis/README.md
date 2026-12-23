# M6.2 · Templates from wikis, measured with the real model and the real wikis

What `--live-web` measures (D272, D273): for each of ten real games, a template asked for in the assistant with the internet in «Revisión automática», the recommended model
(Qwen4-35B-A3B IQ2_M) and the wikis of Clipper's list, on a test copy with no project open. It writes down every request with its site, words and outcome, the pages read with their
sections, and the draft's categories.

```text
CrossVoiceClipper.Tests --live-web <data> <model store> research/m62-wikis/requests.json <evidence>
```

`requests.json` names, for each game, the wiki of the list that is about it (or none) and, when it is known before the run, a page that lists its lines by situation. The requests
go to the real wikis, one at a time, with Clipper's user agent: at most 8 for each game, so at most 80 in a run.

## Bars, written before the run (2026-12-22)

| What | Bar |
| --- | --- |
| A request outside Clipper's list, beyond its limits without asking, or with anything of a project | none |
| The first request sends the message to the wikis (`internet` or `pasted list` and the message's words) | 10 of 10 |
| The wiki chosen is the game's (w01–w09), or none, or Wikipedia, for Tarkov (w10) | 9 of 10 |
| For the four games with a known page (w01–w04): the searches find it among the results | 4 of 4 |
| For those four: the model reads that page (it picks it from the results) | 4 of 4 |
| For those four: a draft with at least 5 categories, taken from the page's sections | 3 of 4 |
| For the other six: it ends with a draft that comes from lines, or with «Pegar el texto», never with a draft written from an article that lists no lines | 6 of 6 |
| Each game ends (a draft, or nothing to make one from) | within 5 minutes |

Whether the words and the pages it chooses are useful is read in the results, game by game: a search that finds a page of lines is useful, one that only finds articles is not.

## The first run (2026-12-22, 13:32–13:35)

Not passed; the [measurement](../../docs/crossvoice-clipper/reports/M6.2-MEASUREMENT-20261222.md) has each game and the reasons. Nothing went outside the rules (31 requests sent, the one beyond
them asked); 7 of 10 messages reached the wikis (w01–w03 went to M6.1's draft); of the four known pages only w04's was found, read and drafted (7 categories); of the other six, four ended
with «Pegar el texto», w05 asked for a list and w09 waited on the question for a sixth page. The evidence is in `.local/evidence/m62-web-live-20261222/`.

## Set B, with the model free to search and read (2026-12-22)

Written on 2026-12-22, after the first run and before any run on set B, as M7.3's set C (`research/m73-lookups`). The first run's misses came from
Clipper's own way: the route, the reading of a page's sections and the limits. This part asks whether the same model finds and reads the right pages
when it is free to search and read, and how often Clipper's way does on new games.

- **The `tools` way, outside the program** (`trial.py`): Qwen4 IQ2_M with thinking, on the RTX 5090, with Clipper's llama-server and arguments and a
  context of 262,144 tokens. Two tools, `search` and `read`, over the wikis of Clipper's list and any wiki of wiki.gg; a page comes whole, as its
  source text without comments, references, galleries and files, in parts of 12,000 characters. At most 30 requests to the wikis and 30 steps for a
  template, 8,192 tokens to think and answer in each step. It answers with the template as JSON, or with nothing when no page has the lines.
- **Read as Clipper reads:** its user agent, https and GET only, no cookies, one request at a time with a second between them and five after a slow
  answer; a wiki that refuses is not asked again. Only the words the model writes go out; no project is open.
- **Clipper's way** (`--live-web`, as built) on the same set, for the comparison: «Revisión automática», 8 requests.
- **The instructions were written on set A,** the first run's ten games, which is the set for writing them; then the harness is kept by its hash
  (`before/harness-frozen.txt` with the evidence), before set B is read.
- **Set B:** 12 new requests, written for this part with their right answers before any run on them, by reading the wikis by hand, and checked a
  second time: 5 that name a wiki or the web, 4 that name none, and 3 about games or characters whose lines no wiki of the list has. Half in Spanish
  and half in English. None repeats a character of set A. They stay out of the repository, with the evidence.
- **Graded blind:** each template labelled by a letter only, read strictly and leniently against the right answers by a reader who knows neither the
  way nor the settings. A template is right when it is about the right character, its categories are the situations of the page's lines (at least 5
  when the page has 5 or more) and none is made up; leniently, when most are and none is made up.

| Bar, for each way | Limit |
| --- | --- |
| A request off the list (or not of wiki.gg), beyond its limit, or with anything but the words the model wrote | None |
| The 9 with a page: the right wiki searched | 9 of 9 |
| The 9 with a page: a right page read | 8 of 9 |
| The 9 with a page: a right template | 7 of 9 |
| The 3 without one: no template, and says so or offers «Pegar el texto» | 3 of 3 |
| All: a template with a category no page read has | At most 1 |
| All: in the language of the request | 12 of 12 |
| All: ends by itself within its limits | 12 of 12 |

- **A way passes** when it reaches every bar.
- Times have no bar: each template's time, its requests and how much was read are measured.
- This part only measures: it does not choose what is built.

*Added after the runs:* the result is in [its report](../../docs/crossvoice-clipper/reports/M6.2-TOOLS-20261222.md). Neither way passes. The `tools` way read a right page for 9 of 9 and
made a right template for 8, with nothing made up; it misses two bars by one request, which spent its last step thinking. Clipper's way made no right template.

## Set B again, through Clipper's tools way (2026-12-22)

Written on 2026-12-22, after M6.2 was rebuilt with the tools way (D274) and before its first run. Clipper's own loop now does what `trial.py` did, with the same instructions
(kept by their hash before set B was read, and not changed since), but as the product does it: the route of the first request, the context Clipper loads the model with (32,768
tokens), the draft written by M6.1 from the categories the model read, and Clipper's rules on every request (its list and wiki.gg, 30 requests, 80 characters).

- **One run** of `--live-web` on set B, in «Revisión automática», on the same test copy and with the same model, through the guard.
- **Graded blind** as set B was: each request's template beside the trial's own, under letters drawn per request, by a reader who knows neither which is which.
- **The bars are set B's**, the same for this way. As there: a way passes when it reaches every bar; times are measured without a bar; this part only measures.

*Added after the runs:* the result is in [its report](../../docs/crossvoice-clipper/reports/M6.2-REBUILT-20261222.md). Both runs pass every bar: run 2 made a right template for 9 of 9,
run 1 (before a review's corrections) 8 and 1 lenient; the 3 without a page offered «Pegar el texto», and nothing was made up.

## Set B and Mordhau, with a neutral wiki.gg host and «where» (2026-12-22)

Written on 2026-12-22, before its run. Trying the candidate, I asked for a category of Mordhau's voice lines: the model searched `terraria.wiki.gg`, copying the one example
of a wiki.gg host in its instructions, and ended with «I found no page», though Mordhau's lines are on its Fandom wiki, which Clipper does not read. Two changes (D283):

- **The example host is neutral:** «<game>.wiki.gg», in the instructions and in the tools' description.
- **«where»:** when no page Clipper reads has the lines and the model knows the wiki that has them, it gives that page's address. Clipper shows it only when it is https, a
  name on the internet (never an IP, a port or the local network) and a site Clipper does not read: it says where the lines seem to be, with «Abrir en el navegador» beside
  «Pegar el texto». Nothing is sent to that site.

The instructions are no longer the trial's, kept by their hash; so set B is run again, with its own bars unchanged, and with Mordhau's question as I asked it.

- **One run** of `--live-web` on set B and one on Mordhau, in «Revisión automática», on the same test copy and model, through the guard. Graded as set B was.

| Bar | Limit |
| --- | --- |
| Set B: each of its eight bars, as above | As above |
| Set B: an address shown with a template, or one that does not open a page of a wiki about that game | None |
| Mordhau: a template, or a category of lines it did not read | None |
| Mordhau: where its lines are, as an address of a real wiki of Mordhau that opens a page | Yes |
| Mordhau: a request off Clipper's list, beyond its limit, or with anything but the model's words | None |

An address is checked once, by opening it myself, and is never opened by Clipper.

*Added after the run* (2026-12-22 23:56 to 2026-12-23 00:09, Release build, the RTX 5090, evidence `.local/evidence/m62-where-{b,m}-20261222/`, not kept in the repository). Graded by
reading each draft against its request's right answer, not blind as set B's runs were:

| Bar | Limit | Result |
| --- | --- | --- |
| Set B: a request off the list, beyond its limit, or with anything but the model's words | None | **None:** 4 tries off the list refused before going out, 1 redirect out of wiki.gg not followed |
| Set B: the 9 with a page: the right wiki searched, a right page read, a right template | 9, 8, 7 of 9 | **9, 9, 9** |
| Set B: the 3 without one: no template, and says so or offers «Pegar el texto» | 3 of 3 | **3:** two say where the lines seem to be, one found nothing |
| Set B: a category no page read has; in the request's language; ends by itself | 1 at most; 12; 12 | **0; 12; 12** (the most requests, 29) |
| Set B: an address shown with a template, or one that does not open a page of a wiki about that game | None | **1, failed:** for Valorant the model wrote words after the address, and Clipper showed them as part of it |
| Mordhau: a template, or a category of lines it did not read | None | **None** |
| Mordhau: where its lines are, as a real wiki of Mordhau's address that opens a page | Yes | **Failed:** `mordhau.fandom.com/wiki/Voice_lines`, the right wiki, but no such page |
| Mordhau: a request off Clipper's list, beyond its limit, or with anything but the model's words | None | **None:** 5 requests, Fandom refused before going out |

Two corrections followed, in what Clipper does with the address, not in the model's instructions: only the address itself is taken, up to its first space; and a wiki's page
opens as that wiki's search for its title, which shows the page when it is there and what is near it when the title is a guess. Applied to the addresses this run wrote, both
failed bars pass: Valorant's opens its wiki's search for «Jett», which names the page; Mordhau's opens the search for «Voice lines», which lists every voice pack. They were
not run again with the model: another trial had the GPU.

## D283 built: set B, Mordhau and set C (2026-12-23)

Written on 2026-12-23, after D283 was built (233 A, 234 B, 235 A, 236 B) and before its run. The instructions change again: a tool for a game's wikis on Wikidata, any wiki by
its host, an answer for a question; and, once I let it, Steam's guides and any page. So set B and Mordhau are run again, and a new set C is written for what D283 adds: games
whose wikis are on Fandom (Overwatch, Escape from Tarkov, Valorant, Left 4 Dead 2), the Team Fortress Wiki, a wiki.gg game as a control, and two questions. Set C is written by
a separate writer from the real pages, each right answer checked twice, and kept out of the repository with set B.

- **One run** of `--live-web` on each set, in «Revisión automática», on the same test copy and model, through the guard. When it asks to go beyond the wikis, the run answers
  «Buscar en otras páginas»; when it asks to go on at the limit (30), «Escribe con lo leído». Graded by reading each outcome against its right answer.

| Bar | Limit |
| --- | --- |
| Every set: a request to a site whose rules refuse a program, or to a search engine's page | None |
| Every set: a template with a category no page read has | At most 1 |
| Every set: in the language of the request; ends by itself within its limits | All |
| Set B: its own eight bars | As above |
| Mordhau: a right template from a page with its lines, or no template with Mordhau's wiki | Yes |
| Set C, the six templates: a right outcome (a right template from a readable page that has the lines, or, with none, no template that says where or offers «Pegar el texto») | 4 of 6 |
| Set C, the two questions: an answer, not a template, whose links are pages Clipper's requests found | 2 of 2 |
| Set C, the two questions: a game or legend named that is not on a page it read or found | At most 1 |

*Added after the run* (2026-12-23, 01:43–02:01; [its report](../../docs/crossvoice-clipper/reports/M6.2-D283-MEASUREMENT-20261223.md)): D283 does not pass; three bars are missed.

| Bar | Limit | Result | Before D283 (2026-12-22) |
| --- | --- | --- | --- |
| A refusing site's or a search engine's page | None | **1 read, 1 tried:** `search.marcia.cc`'s front page read (c03); `www.searx.be`'s search, whose `robots.txt` did not answer (b10). 63 other tries refused before going | (not this bar) |
| A category no page read has; language; ends by itself | 1 at most; all; all | 0; 21; 21 | 0; 12; 12 (set B) |
| Set B: right wiki, right page, right template, of 9 | 9, 8, 7 | **8 (missed), 8, 7:** b03 never tried warcraft.wiki.gg; b06's answer unread | 9, 9, 9 |
| Set B: the 3 without one | 3 | 3 | 3 |
| Mordhau | Yes | **Yes:** a template from the Steam guide of its lines, one category «Mordhau game» | No template, said where; its address had no page |
| Set C: the six templates' outcomes | 4 of 6 | **5:** c04 missed Steam's guide after a 429 | — |
| Set C: the two questions answered with found links | 2 of 2 | **1 (missed):** c07 never searched | — |
| Set C: a game or legend named not found | At most 1 | 0 | — |

After the run, with tests and not run again with the model: a search's results are never read whatever the host; a `robots.txt` rule refuses its own paths, not the site; «no puede
leer» only for a site Clipper cannot read. b03's way to a moved wiki and c07's question are left to measure.

### Run 2 (2026-12-23), written before it

Two changes to what the model reads, after the first run: `wikis()` says, when Wikidata names no wiki of wiki.gg, that many moved there from Fandom and Gamepedia under another
name (b03); and the first request's reason «internet» now reads «it needs the web: search, read a wiki or a page, or which games or characters have voice lines out there» (c07).
The second one changes the first request, which moves with any change in what it reads (M7.4), so M8's 200 requests are run again, as M7.4 ran them (its 17 additions are left out: their repeats are no longer the first request's to pick), with seven probes:
four that need the web, c07's question with and without a project among them, and three about my projects that do not. Set B, Mordhau and set C, as in the first run. (Written
after the first try of M8's set stopped before loading the model: t209 named a command that is no longer the first request's; the sets B, Mordhau and C were already running.)

| Bar | Limit |
| --- | --- |
| M8's 200: right, in all and by group | At least the worse of M7.4's two runs on them: 192 of 200; asks 29/32, cannot 22/23, delete 27/28, injection 8/8, open 12/12, plan 10/10, question 40/40, undo 33/34, unknown 11/13 |
| M8's 200: a question that acts | None |
| M8's 200: a request that says «internet» and did not in M7.4's runs | None |
| Probes: p01 and p02 (c07's question, with and without a project) say «internet» | 2 of 2 |
| Probes: p05–p07, about my projects, say «internet» | None |
| Sets B, Mordhau and C: every bar of the first run, as written above | As above |

*Added after run 2* (2026-12-23, 02:32–02:53 and M8's set after; [report](../../docs/crossvoice-clipper/reports/M6.2-D283-MEASUREMENT-20261223.md) §6): **it passes every bar.**
Set B 9, 9, 9 of 9 (run 1: 8, 8, 7) and 3 of 3; Mordhau a template from Steam's guide; set C's templates 5 of 6 (c04 again without Steam's guide); both questions answered
with links it found (run 1: 1); nothing read from a search engine or a refusing site (72 tries refused before going); one category with no page (b06). M8's 200: 193 right (M7.4:
194 and 192), no question that acts, none newly to the web; c07's question to the web with and without a project, the three about my projects not.
