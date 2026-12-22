# Voces suggestions: what my answers already say · measurement (2026-12-22)

Confirming voices in my «The simpsons» project, «Muestras por asignar» kept offering the characters I had already settled, and the
voices I had answered «No» to came back again and again, so the characters I was still missing were hard to find. A character's own
suggestions had the same fault in «Futurama»: Zoiberg's kept proposing Nixon's head, one actor's other voice (NEXT_STEPS, «next
correction»). This report measures both on copies of my two projects, before and after the change of D278 and D279.

## 1. The data and the replay

- **Copies.** «The simpsons» (956 files, 295,246 phrases; 8 characters created first, then 241 answers on 2026-12-18 and 19: 153
  references, 78 «No es de la lista», 3 «No» on a suggestion, 6 «Varias voces», 1 «con ruido») and «Futurama» (158 files, 64,232 phrases;
  Bender and Zoiberg; 491 answers: 217 references, 229 «No es de la lista», 40 «No» on a suggestion, 29 of them on Zoiberg's). Both
  databases were copied byte for byte with Clipper closed, without their audio; the originals were not opened.
- **The replay** (`--live-voice-pool`, `tests/CrossVoiceClipper.Tests/LiveVoicePool.cs`): an Engine on a copy, its answers taken away
  and given back in their order. Before each answer it reads Voces as a client does: «Muestras por asignar» with 500 samples (the deck
  shows the unanswered ones in that order) and every character's suggestions, with what recognition says of the phrases they show. The
  same replay runs with the build before the change and after it.
- **The measure and its bars were written before any change to the Engine** (in the evidence folder, `MEASURE.md`), with two
  amendments, each with its reason, kept below the original text (§3).

## 2. What a sample is

Only my own answer to a phrase is truth. For the samples I never answered, a stand-in that knows every answer I gave:

1. the answer I gave that phrase, at any time;
2. otherwise the character recognition gives it with all my answers;
3. otherwise my five nearest answers by fingerprint (the nearest at least 0.35 alike): mostly one character's references, that
   character, loosely; mostly «No», the voice of the nearest «No» (every «No» grouped by average linkage at 0.35);
4. otherwise an unknown voice.

At each read, on the deck's next 10 cards: **confirmed** (a character that had 3 references or more then), **rejected** (a voice of which
I had already said «No» at least once), **not known yet** (everything else: unknown voices, characters still learning, voices not turned
down yet). The stand-in knows more than the Engine does at the moment of a read, and rests on the same fingerprints.

## 3. Bars and amendments

Averages over the reads after the first 20 answers, on both projects:

| Bar | Reading |
| --- | --- |
| B1 Confirmed | after at most half of before, and at most 2 of 10 |
| B2 Rejected | after at most half of before, and at most 1 of 10 |
| B3 Not known yet | after at least 7 of 10, and more than before |
| B4 Repeats | after, no two cards in a row of one voice among the next 20, at every read |
| B5 The trap | of my answers that named a voice new to me then, at most 20 % put at the end for resembling a confirmed character |
| B6 Cost | Voces read with recognition kept: at most +50 ms at the median on «The simpsons»; with recognition built again, at most 15 % slower |
| S1 Rejected again | Zoiberg's suggestions after his 5th «No»: after at most half of before |
| S2 The character | the share of his suggestions that are him does not fall by more than 10 points |

- **Amendment 1** (after the before replays, before any change): rule 3 of the stand-in first read «doubtful for a character with all
  the answers» as that character. On «Futurama» that called the Professor («I've invented a way to turn Bender into a human») Zoiberg,
  so rule 3 became my five nearest answers. The bars did not change.
- **Amendment 2** (after part of the first after replay): S1 as written counted a suggestion within 0.5 of any «No» on Zoiberg's
  suggestions as rejected again, which also caught Zoiberg's own lines (one actor's voices sit that close); it is read with the stand-in
  as well. B4 by the stand-in counted pairs no read could have told apart (two lines the final recognition gives one character, 0.1–0.3
  alike, with no answer near them then); it is read as well as what a read can know. Both readings are given.

## 4. What decided the design

From my answers alone (`truth_table.py`, `rules_truth*.py`, `sugg_truth.py`), each answer judged against the answers given before it:

- **Recognition's own doubt is a poor sign of who a phrase is.** Of the phrases doubtful for a confirmed character just before I
  answered them, I named that character 64 % of the time on «The simpsons» and 31 % on «Futurama». Moving them all to the end would have
  hidden other characters: 15 of 52 voices new to me then (29 %), among them Krusty's first three references (Moe-like at 0.53–0.60) and
  Barney's (Homer-like).
- **My nearest answers are a far better one.** «The nearest answer when at least 0.5 alike; otherwise, the nearest at 0.35 or more, 4 of
  the 5 nearest that agree» named 71 % and 86 % of my answers before I gave them, 90.4 % and 91.6 % of those right, and took 5 of 63 and 4
  of 107 voices new to me for a character I already had. Rules with lower thresholds named more and took more new voices. Replayed
  whole, the rules tried left on «The simpsons»' next 10 cards (confirmed / rejected / not known yet):

  | Rule | «The simpsons» | «Futurama» |
  | --- | --- | --- |
  | The nearest answer at 0.5 alone | 4.6 / 0.5 / 4.4 | 1.6 / 1.9 / 6.5 |
  | Or 4 of the 5 nearest agreeing, each at 0.35 or more | 3.4 / 0.2 / 5.9 | 1.3 / 2.2 / 6.5 |
  | **Or 4 of the 5 nearest agreeing, the nearest at 0.35 or more** (kept) | 2.3 / 0.3 / 6.9 | 0.6 / 0.8 / 8.6 |
  | The same from 0.30 | 2.3 / 0.8 / 6.4 (B5 10 %) | 0.6 / 0.8 / 8.6 |
- **The voices I turn down sit together.** Grouping every «No» by average linkage at 0.5 gives, in «The simpsons», 7 «No» that are Lisa,
  6 that are the film's trailer voice and 4 that are the news reader, among others; in «Futurama», 35 that are Nixon's head, 26 Leela's and
  25 the Professor's. Those are characters I was missing.
- **On a character's suggestions** the same rule would have left out 33 of my 40 «No» there before I gave them, and 17 of 212 phrases that
  were the character (8 %).

## 5. The change (D278, D279)

- **«Muestras por asignar»** (each file's first 24 varied samples, in the files' turns as before): first the samples whose voice my
  answers do not know yet (a character still learning counts as not known); then those my nearest answers name a recognized character or
  a «No»; then the rest of the files' phrases. Never two of one voice in a row while another can come between (fingerprints 0.5 alike,
  or one character named for both). The order of a sample depends only on the ones before it, so «Otras 10» goes on where the first read
  stopped. Answered samples no longer take the cards' places: the 24 (and each «Otras 10») are samples still to answer. Before, a tab
  opened after many answers in «Futurama» showed «No quedan muestras por contestar» with 3,700 varied samples left, its first 24 all
  answered.
- **A character's suggestions** leave out a doubtful phrase whose nearest answers name a «No» that counts against that character (on its
  suggestions, or in «Muestras por asignar» once it existed) or another character.
- **A voice I keep saying «No» to** (3 «No» or more, in 2 files or more, fingerprints 0.5 alike on average) is offered once as a possible
  new character under «Por confirmar» (225 A2): its phrases with the moment's video, «Crear personaje con estas N frases» (its «No» become
  the references; a name that is already a character's adds them to it) with «Deshacer», or «No me interesa», which sets those «No»
  aside until three more of that voice come. When every «No» was said on one character's suggestions, it says so.

## 6. Results

| | «The simpsons» before | after | «Futurama» before | after |
| --- | --- | --- | --- | --- |
| Confirmed, of the next 10 (strict reading) | 3.64 (0.73) | 2.26 (0.55) | 0.00 | 0.64 (0.08) |
| Rejected | 2.39 | 0.27 | 9.81 | 0.81 |
| Not known yet | 3.43 | 6.94 | 0.19 | 8.55 |
| Different voices among them | 7.46 | 8.28 | 3.22 | 9.64 |
| Reads with two of one voice in a row, next 20: by the stand-in / as a read can know | 213 / 82 of 222 | 189 / 0 | 472 / 472 of 472 | 65 / 0 |

By quarter of the session (confirmed / rejected / not known yet), «The simpsons» went from 2.8 / 0.9 / 5.3 at the start to 5.2 / 2.7 / 2.1
at the end before the change, and from 2.1 / 0.0 / 6.9 to 2.8 / 0.7 / 6.6 after: the cards no longer fill with what I already answered
as the session goes on. In «Futurama» I had stopped answering «Muestras por asignar», so its next cards stayed the same from answer 138 on
(10 of 10 voices I had turned down); after the change they are 8 of 10 not known yet.

| Bar | Result |
| --- | --- |
| B1 Confirmed | **Not met.** «The simpsons» 3.64 → 2.26: down by 38 %, not by half, and above 2 (the strict reading, my answers and recognition only, 0.73 → 0.55). «Futurama» 0 → 0.64: under 2, but «half of before» cannot hold from zero |
| B2 Rejected | Met: 2.39 → 0.27 and 9.81 → 0.81 |
| B3 Not known yet | «Futurama» met (0.19 → 8.55); «The simpsons» 3.43 → 6.94, just under 7: **not met** |
| B4 Repeats | By the stand-in, **not met** (189 of 222 and 65 of 472 reads still have a pair, against 213 and 472); as a read can know, met (0 pairs) |
| B5 The trap | Met: 4 of 52 (8 %) and 1 of 87 (1 %). The four on «The simpsons» are Barney's first references, which my answers then called Homer, and one «No» Krusty-like |
| B6 Cost | Met. Timed alone, the builds taking turns, every 20 answers (`timing.txt`): with recognition kept 116 → 134 ms at the median (+18 ms); built again 558 → 561 ms |
| S1 Rejected again | **Not met:** Zoiberg's suggestions after his 5th «No» are a voice I turned down 46 % → 34 % of the time by the stand-in (100 % → 100 % as first written); Bender's 44 % → 8 % |
| S2 The character | Met: Zoiberg's suggestions are him 48 % → 65 %, Bender's 25 % → 55 % |

What the bars not met mean:

- **B1 on «The simpsons».** Most of the 2.26 are the stand-in's loose reading: samples whose five nearest answers, among every answer
  I ended up giving, are mostly one character's. The Engine only knows the answers given before each read, and with a looser rule it took
  more new voices for known characters (B5). What remains are mostly Homer-like lines that no answer was near yet.
- **B4 by the stand-in.** Two lines of one character 0.1–0.3 alike, with no answer near them, are two unknown voices for any read.
- **S1.** In the last quarter of the session Zoiberg's doubtful phrases are mostly the voice I kept turning down; the rule leaves out the
  ones near my «No», and the rest are further than 0.5 from every one of them. The possible new character is what takes them out: named
  (Nixon, the Professor), they become a character and leave his doubtful phrases.

## 7. The trap, as it shows

The one case the rule gets wrong is the one I was warned about: a character I am still missing who sounds like one I have. In «The
simpsons», Barney's first three references would have gone to the end of «Muestras por asignar», since my nearest answers were Homer's.
They are not lost: they are doubtful for Homer, so Homer's suggestions show them; a «No» there keeps them from his suggestions, and three
such «No» in two files offer the voice under «Por confirmar» («Has dicho 3 veces que no era Homer a una voz que suena igual»), where I can
name it Barney.

## 8. Limits

- The stand-in knows every answer I gave, not what I would answer to the cards the change brings up; only using it tells that.
- Two projects, both cartoons with few actors for many characters, where this is hardest; a live-action project was not replayed.
- The groups of «No» are offered from their fingerprints; whether a group is one voice is what I hear before naming it.
- The replay reads the Engine through its own calls, not through a client; the clients were checked by their tests (§9).

## 9. Tests

Engine: `VoiceTests` (the pool test now checks that a sample waits rather than follow its own voice) and five new tests in
`VoiceAnswersTests.cs` (the nearest answers' rule, the spread, the order with a «No», the cards' count, the possible new character named,
undone and set aside, and the Nixon case with a blended fake voice). Web: two new Playwright checks in `voices.spec.ts` (225 A2 in Spanish
and English). Desktop: `tools/ui-render --s4` draws 225 A2 and checks naming, «Deshacer» and «No me interesa». The whole suite passes (521 C#
checks, 7 for the other OS; 142 web checks with Firefox).

## 10. Evidence

In the evidence folder of this measurement (outside the repository): `MEASURE.md`, the scripts (`analyze.py`, `truth_table.py`,
`knn_truth.py`, `knn_trap.py`, `rules_truth*.py`, `sugg_truth.py`, `groups_peek.py`), the replays (`evidence/*-before`, `*-after`, and the
rules tried: `*-after-k1`, `*-after-agree435`, `*-after-any430`), the measures (`evidence/*-measure.txt`) and `evidence/timing.txt`.
