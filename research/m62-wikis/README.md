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
