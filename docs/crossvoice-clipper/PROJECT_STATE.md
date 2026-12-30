# Project state

## Corrected after 1.3.0 · in no version yet · 2026-12-29

- **A template copied too soon came out empty.** «Duplicar» and «Nueva plantilla» ask for the list of templates when their dialog opens; confirmed before it arrived, the copy was made of nothing, without a word. «Duplicar» knows at once what it copies now, and «Nueva plantilla» cannot be confirmed as a copy until there is one to copy; an empty one still can. In both clients. The published 1.3.0 has it, and so do the versions before it: the original template and the projects are not touched, and the empty copy can be deleted.
- **Checked:** each client has a check that holds the list back, seen to fail without the correction and to pass with it (EXPERIMENT_LOG, 2026-12-29). The other dialogs that wait for a list already waited.

## 1.3.0 · 2026-12-29 · published

The public version (D321), tag `v1.3.0` on `98fa357`: everything since 1.2.0, that is, what the candidates below bring, D311 to D320 and D322, and the corrections noted after 1.2.0.

- **What I have to do on an update:** nothing. The projects keep the format of 1.2.0 and nothing is downloaded. What acts when a clip is cut reaches an earlier project with «Volver a extraer», and the new cut also with «Solo volver a cortar», which does not extract.
- **Updating from the published 1.2.0** (EXPERIMENT_LOG, 2026-12-29): five made-up sets of projects open in 1.3.0 with the same clips, sources and voices, and 1.2.0 opens them again afterwards, also one with joined lines. A test build of the setup, installed with the published program and updated, passes its whole check.
- **Published:** the signed setup, built here from the tagged commit, and the Linux package from Actions, each equal to its `.sha256` after a download without an account. The setup's signature is valid and dated, and none of the program's own files is left unsigned. CI passed on both systems, and so did the draft, at the first try.
- **On Windows:** the Engine's 752 tests, 745 pass and 7 are for the other system; the web client's 228, all pass in Firefox; the drawings of the Desktop for the Library, the Compositor, Voces, Ajustes and the narrow windows.
- **On Linux,** on the Kubuntu PC: the published package installed, updated and removed in a folder of its own, 55 checks. The suites ran there before D322; with the final code, on GitHub's Linux machine.
- **The guide,** in the wiki since the same day, has the new screenshots of Voces, Ajustes and the Library, and two more: a character that needs no more answers, and the joined lines of the inventory.
- **The CrossVoice website:** offers 1.3.0 since website28 (2026-12-29), in its 30 languages, with its changes. From outside, the 60 changed files are the ones built and both downloads answer.
- **Not checked:** the published setup over my own 1.2.0; an extraction on Linux with this version; the new texts by a native reader of the 28 languages translated by a language model; and what each candidate below lists.

## Candidate `corte.2` · one cut for every clip, found in its sound (D322) · in 1.3.0 · 2026-12-29

For Windows, in place of `escena.3`: the same, and every clip is cut where its voice starts and ends, as the composed lines are (Technical Architecture §58). The clips that may hold a bit of something else, or miss some of a word, are heard once more on their own. In both clients, with six new texts in the 30 languages. The format of the projects does not change.

- **What I have to do:** nothing for what I extract from now on. For the clips I have, the Library's «Volver a extraer toda la Biblioteca…» > «Solo volver a cortar»: about 0.35 s a clip, and it does not extract. Composed lines take it with «Volver a componer».
- **Live-executed on a copy of my largest series** (62 files, EXPERIMENT_LOG, 2026-12-29): 3,824 clips cut again in about 22 minutes with the PC free, with nothing else of them changed. The second listening took something off 47 and made 39 longer. The composed lines made again on another copy: 110, where there were 101, with fewer leftovers and hardly any silence at the start.
- **Corrected on the way:** the first pass cut the last word of some clips short. The clips now lack fewer words than with the cut they had, and carry fewer of somebody else's.
- **Tried built:** its own Host over the copy, through the web client's door, cut one character's clips again and no one else's. The time it gave counted everybody's clips, and sounds too; corrected, with its test.
- **Corrected after `corte.1`:** the clip open in the Desktop's editor while the clips were cut again kept its old edges, so the first clip played afterwards asked whether to discard changes nobody had made. It follows the new cut now; edges moved by hand still stay. In both clients the waveform is read again for a clip cut again, where the old one was kept in memory. Both have their check, which fails without the correction.
- **What it cannot do:** two voices at once; that edge is adjusted by hand. The cut a clip had is not kept.
- **Fixture-tested:** of the Engine's 752 tests with the final code, 745 pass and 7 are for the other system. In an earlier run beside the pass above one failed, with a video file still in use and the disk at its limit; alone it passed five times out of five. The web client's 228 pass in Firefox; the rule's own 17, on made-up sounds; and the dialog drawn in the Desktop.
- **A known limit:** a composed line is already made when it is heard again, so it can only be cut back. In 385 lines, one lost the last syllable of its last word.
- **Not checked:** by ear, most of the clips one by one; another language; Linux.

## Candidate `escena.3` · joined lines of up to four parts, and with a word said alone (D320) · replaced by `corte.2` · in 1.3.0 · 2026-12-29

For Windows, in place of `escena.2`: the same, and the lines joined inside a scene can have three or four parts, and a word the character said alone, with the same rules for the whole line (Technical Architecture §31). The mark under each says every join it has. In both clients, with the texts there were. The format of the projects does not change.

- **What I have to do:** nothing in a project that already finished: with automatic composition on, it makes the new ones when it is opened, and keeps all it has.
- **Live-executed on a copy of my project** as `escena.2` left it (62 files, two characters, EXPERIMENT_LOG, 2026-12-29): 165 lines more, 25 of them in the Library, over the 605 there were. 19 minutes with the tests running beside it, and 71 MB.
- **Corrected:** a project with no voice category active had no joined lines; it has them now, in the inventory. «Mr.» and the like no longer end a sentence.
- **What does not change:** «Proponer» and «Usar» still use loose pieces. A line made only of loose words is not composed.
- **Fixture-tested:** the Engine's 744 tests with the final code (737 pass, 7 are for the other system). In an earlier run beside the pass above two failed: an example in the guide written as a button's name, corrected, and one that ran out of its time with the disk at its limit, which now has the time the others have. The web checks of the Compositor, Extracción and the Library, and the Desktop's
  inventory, drawn with a line of three parts.
- **Not checked:** by ear, the lines of four parts, and the new ones of this copy one by one; another series or language; Linux.

## Candidate `escena.2` · the lines joined inside a scene, in the Compositor's inventory (D319) · replaced by `escena.3` · 2026-12-29

For Windows, in place of `escena.1`: the same, and «Frases», in the Compositor's inventory, also has the lines joined inside a scene: the Library's, and the ones that read and sound well but no category takes. Each has ▶, + and a small mark that says how it is joined; they can be put first. In both clients and the 30 languages. The format of the projects does not change.

- **What I have to do:** nothing in a project that already finished: with automatic composition on, it makes them when it is opened. In one paused with every file done, «Reanudar» or «Volver a componer». It takes minutes and the graphics card, and they appear as they are made.
- **Live-executed on a copy of my project** (62 files, two characters, EXPERIMENT_LOG, 2026-12-29), with «Volver a componer»: 605 joined lines in the inventories, 76 of them in the Library too, over the 10,926 runs there were. Some 21 minutes and 207 MB.
- **In a line I type,** a joined one is one piece with its own sound, alone or with others; it has no other takes nor edges.
- **What does not change:** «Proponer» still writes with loose pieces, and so does «Usar» on a missing word. A project of single-line files has no joined lines, nor does one without automatic composition.
- **Fixture-tested:** the Engine's 738 tests (731 pass, 7 are for the other system). One of them failed in the complete run, over a video file still in use, and passes alone, three times. The web checks of the Compositor, Extracción and the Library: in the run of all at once the first of each missed its launch address, valid for a minute, with the computer
  at its limit; the three pass alone. The Desktop's inventory, drawn with and without joined lines.
- **By ear,** in my own project: they sound very good, above all the joins, and better than the loose pieces ever did. All of them have two parts, always of sentences, which `escena.3` goes on from.
- **Not checked:** the three new texts by a native reader of the 28 languages translated by a language model; Linux.

## Candidate `escena.1` · «Volver a componer» also while composing or paused · replaced by `escena.2` · 2026-12-29

For Windows, in place of `escena`: the same, with one correction in both clients. The projects' format does not change.

- **What I found trying `escena`:** opening a project with lines of an earlier Clipper starts composing beside them. Paused or while it composes, «Volver a componer» was not in the row, and after a cancel the row is not in sight, so the old lines could only be replaced once the whole pass had ended.
- **Now** the link is there whenever every file is done and there are lines to replace (Technical Architecture §31). Asked for in pause, composing goes on by itself.
- **Fixture-tested:** the Engine's 736 tests (729 pass, 7 are for the other system); the web checks of the Compositor and of Extracción, of which one stopped before its browser opened the first page, with everything running at once,
  and passes alone; the drawing of the row at each stage in the Desktop.
- **Not checked:** what `escena` lists.

## Candidate `escena` · composed lines joined inside one scene (D317), and the room's echo as an option (D318) · replaced by `escena.1` · 2026-12-29

For Windows, in place of `tono`: the same, and the automatic pass no longer makes lines of loose pieces from any episode: it joins two parts a character said in one scene that sound alike, with a pause or inside a word both have (Technical Architecture §31). And a new switch in Ajustes → Procesado,
off by default, that takes the room's echo out of the clips cut from then on (§57). In both clients and the 30 languages. The format of the projects does not change.

- **What I have to do:** nothing for the lines. A project with automatic composition on makes its new ones when it is opened, for some minutes and with the graphics card; the composed lines it has stay. The echo's switch downloads its model (118 MB) the first time.
- **Live-executed on a copy of my project** (62 files, two characters, EXPERIMENT_LOG, 2026-12-28): 84 new lines, 50 with a pause and 34 inside a word, and the 288 it had are as they were. Of 2,000 possible lines, some 780 make sense; 667 of those fit none of the project's categories, and 32 were left out by their noise, their join, their words or for nearly repeating another.
- **The echo, on one episode of that copy:** its extraction takes 9 and 21 s more, on some 50, in two runs; the 16 clips compared keep their length and their voice, the 30 sounds are identical, and a clip saved with other edges comes out as it should.
- **Two errors corrected,** both older than this candidate. Classifying with several requests at a time could stop with an error when the last answers came together (in `tono` too). And in Exportación a preview still on its way could put back the character chosen before.
- **Fixture-tested:** the Engine's 735 tests (728 pass, 7 are for the other system); the web client's 222, 219 in their complete run and the other three, corrected, in their files; the drawings of the Desktop for the Library, the Compositor, Voces, Ajustes and the narrow windows.
- **What does not change:** a line typed or asked for in the Compositor is still made of loose pieces. A project of single-line files gets no automatic lines.
- **Not checked:** the 84 lines by ear, beyond the samples I chose the way with; the new texts by a native reader of the 28 languages translated by a language model; Linux.

## Candidate `tono` · «Igualar el tono de los clips» (D316) · replaced by `escena` · 2026-12-28 · not tried by hand yet

For Windows, in place of `avance`: the same, with a new switch in Ajustes → Procesado that brings the clips of a character closer in tone when they are heard and exported, composed lines piece by piece (Technical Architecture §56). It is off by default, and with it off nothing changes. In both clients and the 30
languages. The masters and the format of the projects do not change.

- **What I have to do:** turn it on. Nothing is extracted again; the next export of each folder writes its files again under the same names.
- **Measured** on a series of 62 files (EXPERIMENT_LOG, 2026-12-28): it takes away 43 % and 44 % of the difference between two clips that is not the words. A room's echo stays.
- **Live-executed on a copy of my project,** with the real FFmpeg: its 706 clips exported in seven formats, 11 to 16 s each, and exported again without writing any (the `.cvo` is always written whole). In 120 of 120 clips the Library plays the very samples of the exported WAV; 60 of 60 composed lines keep their length.
- **Fixture-tested:** the Engine's 712 tests (705 pass, 7 are for the other system) and the 222 of the web client: in their complete run 221 passed, and one of Voces that looked for a state already gone was corrected and passes 15 times in a row. The ones that play or export were repeated after the last changes in the Engine; the drawings of Ajustes in Spanish, English and, in narrow windows, German.
- **Not checked:** by ear in Clipper, beyond the samples I chose it with; the exported clips in Overlay; the new texts by a native reader of the 28 languages translated by a language model; Linux.

## Candidate `avance` · «Ya puedes parar» stays, and the bar only goes up (D315) · replaced by `tono` · 2026-12-28 · not tried by hand yet

For Windows, in place of `cuando-parar`: the same, and what I found confusing in it corrected (Technical Architecture §55). A character that has enough stays so whatever the next answers change; the bar says how far I am from enough and no answer takes
it down; and the figures say whether they are the character's or everyone's. In both clients and the 30 languages. The format of the projects does not change, and neither does what is recognized or extracted.

- **Measured** on 19 characters of eleven projects of mine (EXPERIMENT_LOG, 2026-12-28): in `cuando-parar` 14 of them lost the notice at least once after having it. The first time it appears is as good a moment as any stricter one.
- **Fixture-tested:** the Engine's 702 tests (695 pass, 7 are for the other system) and the 222 of the web client; the drawings of Voces, Extracción and the narrow windows in the Desktop. With the suites running
  together, a moment cut again at once failed in the complete run (a file still in use) and passes alone three times; in the runs before it, so did the disk-full banner and the categories of a template, which pass in the complete one.
- **Not checked:** by hand, on a project of mine; the new texts by a native reader of the 28 languages translated by a language model; Linux.

## Candidate `cuando-parar` · Voces says when to stop confirming (D314) · replaced by `avance` · 2026-12-28

Tried by hand on a series of 62 files: one answer took the notice back, and confirming a character's own phrases took the bar down, which D315 corrects.

For Windows, in place of `ruido-medido`: the same, and the box at the foot of a character's page and the list on the left say whether a character needs more answers, which one to go on with, and when I can extract (screens 264 A and 264 C).

## Candidate `ruido-medido` · a clip is cleaned for the noise it has (D313) · replaced by `cuando-parar` · 2026-12-27 · not tried by hand yet

For Windows, in place of `segunda-pasada`: the same, and each clip's own noise is measured, so hiss or a noisy room is cleaned as music and effects were (Technical Architecture §54). It also has the correction of the assistant's searches of 2026-12-25: a message written just before a
search asks me something no longer ends that search. The format of the projects does not change.

- **What I have to do:** the clips already made stay as they are until «Volver a extraer».
- **Measured** on four files of my Mandalorian project (EXPERIMENT_LOG, 2026-12-27): of the lines heard with the voice under 15 dB over the noise, 12 % in the first pass and 19 % in the second, 2 % and 1 % are left.
- **Live-executed on a copy of my project,** with one episode: 15 clips more are cleaned, and the 11 that would have been noisy are none. 6 of those 15 wait in doubt, since the voice is not recognized after cleaning.
- **Fixture-tested:** 691 of the 698 checks of the Engine suite, and the other 7 are for the other system; and the web checks of Extraction, the Library and the assistant.
- **Three of those 15** would have published with their noise and now wait only for that check: it is the price of the rule.
- **Not checked:** by ear; the films where I heard the noise; other languages; Linux.

## Candidate `segunda-pasada` · what was left without words is listened to again (D312) · replaced by `ruido-medido` · 2026-12-27

Tried by hand on my films: it finds lines that were lost, and the clips had much more noise than usual, which D313 corrects.

For Windows, in place of `paralelo`: the same, with a second pass of the transcription over the stretches without words (Technical Architecture §53). The format of the projects is the same, so 1.2.0 can open them afterwards.

- **What I have to do:** a project prepared before stays as it is until «Volver a extraer», for a file, a character or the whole Library. The files added now have the second pass from the start.
- **Measured** in nine films with subtitles (EXPERIMENT_LOG, 2026-12-27): it recovers 37 % of the sentences the first pass lost, and three in four of the phrases it adds match the subtitles.
- **Live-executed on a copy of my project,** with Gran Torino: 34 s more, 200 phrases added, the 1,769 it had unchanged, and 19 to 21 clips in doubt with lines that were lost.
- **Fixture-tested:** 687 of the 694 checks of the Engine suite, and the other 7 are for the other system; and the 61 web checks of the pages it shows in.
- **Not checked:** sources in other languages; Linux.

## Candidate `paralelo` · the extraction classifies four requests at the same time (D311) · replaced by `segunda-pasada` · 2026-12-25

For Windows, 1.2.0 with this change (Technical Architecture §52) and the two corrections made after it. The model, its instructions and the format of the projects are the same, so 1.2.0 can open them afterwards.

- **Measured** on the RTX 5090 with Qwen4-35B-A3B (EXPERIMENT_LOG, 2026-12-25): six episodes in 436 s instead of 717 to 798 s, with as many right on the labelled clips.
- **Live-executed on a copy of my larger project:** its paused extraction goes on where it was, and the clips it had do not change.
- **Fixture-tested:** 672 of the 679 checks of the Engine suite, and the other 7 are for the other system.
- **Not checked:** a long extraction; a card with room for two at the same time; other models; Linux.

## 1.2.0 · 2026-12-24 · published

The public version (D309), tag `v1.2.0` on `92650c2`, with everything since 1.1.0: the assistant, the 30 languages, Qwen4 as the recommended model, and what `asistente.7` has. **Projects go from version 12 of their database to 14**, 1.1.0 cannot open them
afterwards, and Clipper keeps no copy.

- **Fixture-tested on the final code:** 666 of the 673 checks of the Engine suite, and the other 7 are for the other system; the web client's 220 in Firefox and in Chromium; the Windows client's off-screen checks.
- **Live-executed with made-up data:** the update from the published 1.1.0, its projects and its setup (EXPERIMENT_LOG, 2026-12-24).
- **Corrected after GitHub's first run:** a project copied while Clipper writes one of its clips waits on Linux too, where it failed; images added right as the assistant's panel opens join the question; and the checks no longer depend on the PC's own card, memory and free disk (EXPERIMENT_LOG, 2026-12-24).
- **Published:** the signed setup (built from `62ecf86`, whose program is the same; only checks and notes changed after it) and the Linux package from Actions are on the release page, each equal to its `.sha256` after download, the
  setup's signature valid. CI passed on both systems: the whole suite and the 220 web checks. The wiki has the new guide, with its screenshots taken again and the assistant's.
- **The CrossVoice website:** offers 1.2.0 since website27 (2026-12-24), in its 30 languages, with its changes and a new picture of the Library. From outside, the 61 changed files are the ones built and both downloads answer.
- **Not checked:** the published setup installed over a real 1.1.0; the Linux package on the Kubuntu PC; a native reader of the 28 languages translated by a language model.
- **Corrected after it, for the next version:** a trial version did not show the notice of its own final release (no published version is affected); and a search of the assistant that had just ended could
  take away a «Revisión automática» chosen for the next template, which then asked; and a message about something else, written an instant before a search asked me something, ended that search
  (EXPERIMENT_LOG, 2026-12-25).
- **Known and not corrected:** in Voces, «Confirmar y siguiente» does not wait for the new list when another is already on its way, and the next card can be the one the list before had.

## Candidate `asistente.7` · the characters in one order on every phrase of a character's page (D308) · in 1.2.0 · 2026-12-24

For Windows and Linux (`tools/candidate/Build-Candidate.ps1`), in place of `asistente.6`: the same, with this change. Projects stay at version 14 of their database.

What I found confirming suggestions in `asistente.6`: the card had the page's character first and the moment's other phrases did not. Now it goes first on all of them, in both clients, and the others follow as on the card. In the
Windows client, a character created on another phrase is offered on the card at once.

- **Fixture-tested:** 666 of the 673 checks of the Engine suite, and the other 7 are for the other system; the web client's 219 in Firefox; in the Windows client, `--s4` and `--voices-named` (the last also in Arabic). The checks of
  the order fail on the code of `0223837` in both clients.
- **Tried by hand** on Windows, without anything to correct. **Not checked:** the Linux build on the Kubuntu PC.

## Candidate `asistente.6` · ▶ in Voces no longer stuck, and its videos at full volume · replaced by `asistente.7` · 2026-12-24

For Windows and Linux (`tools/candidate/Build-Candidate.ps1`), in place of `asistente.5`: the same, with the correction of what I found trying it (below). Projects stay at version 14 of their database.

- **Fixture-tested** on the same code: 666 of the 673 checks of the Engine suite, and the other 7 are for the other system; in the Windows client, `--moment-player`, `--s4` and `--voices-named`. The web client is the one of
  `asistente.5`.
- **Measured** on a copy of my larger project, before and after (EXPERIMENT_LOG, 2026-12-24): from ▶ to the video moving, 0.1 s in the five cards, where three of five took 10.5 s. Trying it by hand, ▶ answers much better.
- **Not checked:** the Linux build on the Kubuntu PC.

## Candidate `asistente.5` · a character looked for by its name, a safe update of projects, and ▶ in Voces · replaced by `asistente.6` · 2026-12-24

From `6ecc6c1`, for Windows and Linux (`tools/candidate/Build-Candidate.ps1`), in place of `asistente.4`. Besides what that one had, it has D305, D306 and D307 (below). **Projects go to version 14 of their database** and
Clipper keeps no copy of the earlier one: my Library's folder is copied before opening it.

- **Fixture-tested** on the same code, before the build: the figures of the next section.
- **Live-executed with made-up data, in a folder of its own:** a project made with `asistente.4`'s Host (version 13) opens with this one and goes to version 14 with its character, whose search by name is on by itself and
  keeps what I set by hand. `asistente.4` no longer finds that project afterwards.
- **Line ends:** every text the language model gets as instructions has Unix line ends, as it was measured.
- **Found trying it:** ▶ in Voces took about 10 seconds many times in the Windows client. Windows' player stayed still on a video already open; it came with `asistente.4`, and the checks of D306 did not see it. It also left the
  videos at half volume from the second card on. Corrected in `asistente.6` (EXPERIMENT_LOG, 2026-12-24).
- **Not checked:** by hand, the rest; the Linux build on the Kubuntu PC.

## A character looked for where its name is said, an update that stops halfway, and ▶ in Voces · in candidates `asistente.5` and `asistente.6` · 2026-12-24

What I found trying candidate `asistente.4`, as D305, D306 and D307 say. **Projects go to version 14 of their database.**

- **A character with fewer than 3 references is looked for where the others say its name,** on its own page, in both clients and the 30 catalogs (no native reader), with its page in the guide (Technical Architecture §11).
  Measured on copies of two projects of mine (EXPERIMENT_LOG, 2026-12-24): with each of the 7 characters I had confirmed taken out and added as new, the first card was the character's 7 times of 7, and three answers were
  enough to recognize the voice.
- **A project's update happens whole or not at all.** Fixture-tested with a project of 1.0 (version 9): a step that fails, and a process killed with the database half written; both times it is again as it was, and the
  next opening ends the update with everything it had.
- **One press of ▶ is enough in Voces,** in both clients: before the card's video is there, while an answer is saved, and after showing another tab. The next card's video is cut while one is looked at. Its checks fail on
  the code of `5ed96eb`; the Windows client's runs with Windows' own player when it is given a video (`CLIPPER_MOMENT_VIDEO`).
- **Fixture-tested on the three together:** 666 of the 673 checks of the Engine suite, and the other 7 are for the other system; the web client's 219 in Firefox; in the Windows client, `--s4` and `--voices-named` (the last also
  in Arabic), with the keys of Voces after using the search's switch and its names.
- **Not checked:** by hand; the characters that are hard to find; installing over the published 1.1.0 with its projects.

## Candidate `asistente.4` · the assistant that knows Clipper, and two corrections of what I found in `asistente.3` · replaced by `asistente.5` · 2026-12-24

For Windows and Linux (`tools/candidate/Build-Candidate.ps1`), in place of `asistente.3`. Besides what that one had, it has M9 (below), «Aprobar y siguiente» with the clip below, and the video of Voces that Windows refuses
at first. **Projects go to version 13 of their database** and Clipper keeps no copy of the earlier one: my Library's folder is copied before opening it.

- **Fixture-tested:** 653 of the 660 checks of the Engine suite on `f3378b0`, and the other 7 are for the other system; nothing of the Engine changes after it. The web client's 215 checks in Firefox, there and again with the
  last two corrections. In the Windows client, `--library-order`, `--s4` and `--s7`.
- **It was built from `f3378b0` first,** without those two corrections, and built again with them under the same name.
- **Line ends:** every text the language model gets as instructions has Unix line ends, as it was measured.
- **Not checked:** by hand; the Linux build on the Kubuntu PC.

## The assistant knows Clipper and does what is done by hand (M9, D300–D304) · in candidate `asistente.4`, measured, three bars not met · 2026-12-24

As Technical Architecture §51 describes. **Projects go to version 13 of their database:** an earlier Clipper no longer opens them.

- **Implemented and fixture-tested,** the Engine, both clients, the 30 catalogs (D287; no native reader) and the guide, with a new page, «Cómo funciona por dentro». On this code, with the two corrections of `6ff8018`
  and `3e4249d`: 653 of the 660 checks of the Engine suite pass and the other 7 are for the other system; the web client's 215 in Firefox pass too.
- **Measured with Qwen4 IQ2_M** ([method, bars and results](../../research/m9-clipper/README.md)): no answer speaks of a card that is not there, and of 50 messages nobody had seen 46 are right.
- **Not met, and accepted for this version:** removing files in other languages at the first message, 3 of 6 (5 of 6 once corrected, with phrases already seen); other things that are not so, 3 in the questions on my
  projects where 1 was the limit, and 5 on images where 3 was. Files in Spanish and English were 6 orders of 7, just under their bar too. None of them removes anything without its card being pressed.
- **The candidate carries its own code and documents,** as a release does: the script that builds it did not pack them, and without them the assistant had nothing to read about how Clipper works.
- **Not checked:** by hand in either client; Linux; the links to GitHub of files changed since the last push, which work once it is pushed.

## Candidate `asistente.3` · the assistant's memory, files by a rule, Fuentes file by file and Ctrl + V · replaced by `asistente.4` · 2026-12-23

From `558543e`, for Windows and Linux (`tools/candidate/Build-Candidate.ps1`), in place of `asistente.2`. Besides what that one had, it has what I found trying it: the assistant remembers its whole conversation
(D297), removes and excludes files by name or by a rule (D298), Fuentes removes files one by one and shows the repeated ones in groups (D299), and Ctrl + V pastes a capture in the assistant.

- **Built and fixture-tested:** the suite in four parts on this same build, 616 passed, 7 for the other OS and one failed; its part, repeated whole, passed (154, none failed). The web client's 199 checks in Firefox on the same code. The Host
  starts with an empty data folder of its own.
- **The check that failed,** «the image reader is part of Qwen4's package», is unstable since D295: it failed 4 times of 15 with the PC busy. The list of models is read an instant before whether all is ready, so for that
  instant a model can be told as not ready yet when everything is. It corrects itself in the next reading. Not corrected.
- **Line ends:** every text the language model gets as instructions has Unix line ends, as it was measured.
- **Found trying it (2026-12-24):** in Voces, a card said that the player could not show the video, though its cut was good: the same player of Windows opened it, and the 23 others kept, in another program. Opening each
  cut while the one before still opens, Windows refused 3 of about 1,400 (`0x8898050C`); the one I opened again opened. Corrected in candidate `asistente.4`, as Technical Architecture §11 describes; `--moment-player` in
  `tools/ui-render` checks it. Whether that was the cause that day is not known: the refusal left nothing in the diagnostics, and now it does. The assistant's faults found in the same try are slice M9's (NEXT_STEPS).
- **«Aprobar y siguiente» with the Library ordered by a column** could stay on the approved clip, when the Library was read again before the approval's answer arrived (seen once in 35 runs of its check). Corrected in both
  clients, in candidate `asistente.4`: the clip below is taken before asking (Technical Architecture §42). Its checks hold the answer until the Library is read again.
  That first correction left out a clip that also leaves the list, such as one approved in «Dudosos» or rejected in «Todos»: the list went to its first clip. The check of the rejection did not see it, since it rejected the first
  one, and passed on the code of before too. Now the editor waits for the answer, also for a composed line that gets its category with its approval, and the checks decide a clip that is not the first: they fail without each
  correction. **Left open:** «Borrar» of the open rejected clip does not wait yet, so the list can go to its first clip in the same way; it deletes nothing else, since each deletion asks.
- **A card of Voces could get the failure of the one before,** when it was passed while Windows' refused video was about to be opened again. Corrected: the player is closed with the card, which `--s4` checks.
- **Not checked:** the rest by hand; the Linux build on the Kubuntu PC.

## Candidate `asistente.2` · the whole assistant with everything pending · replaced by `asistente.3` · 2026-12-23

From `6524db8`, for Windows and Linux (`tools/candidate/Build-Candidate.ps1`): the one candidate of D263, in place of `asistente` and `asistente.1`. Besides what those had (M8 with
M7.1 to M7.4, M6.1, M6.2, Voces, the Library's order and player, and the waveform kept after a save), it has the wider search with its limit (D283), the vertical or narrow window
(D284, D285), the 30 languages (D286–D291), images with a question (D292–D295) and what each model does in each language (D296).

- **Built and fixture-tested:** the suite in four parts on this same build, 587 passed, none failed and 7 for the other OS; the web client's 194 checks in Firefox on the same commit. The
  Host starts with an empty data folder of its own.
- **Line ends:** every text the language model gets as instructions has Unix line ends, as Git keeps them and as I4 was measured. The earlier candidates had Windows ones in the
  classifier's and most of the templates'; whether that changes a classification is not measured.
- **Found trying it (2026-12-23):** Ctrl + V of a capture does nothing in the Windows client: a WPF text box takes only text, so the image never reached the assistant, and the
  checks added images without the paste command. Corrected in `asistente.3`: `--images` in `tools/ui-render` now pastes a capture, a browser's image and a copied
  file with that command (it fails without the correction), in Spanish and English. The search on the internet does not know what was said before (D272); changed by D297, below.
- **Not checked:** the rest by hand; the Linux build on the Kubuntu PC; D296 with a model.

## Files removed one by one in Fuentes, and the repeated ones in groups (D299) · in candidate `asistente.3` · 2026-12-23

In `4d239f9`, as Technical Architecture §10 and §39.4 describe. The database's structure does not change.

- **Implemented and fixture-tested,** both clients, the 30 catalogs (D287; no native reader) and the guide: each file's bin, «⋯» and right click; the selection's actions and «Quitar la
  carpeta entera…» in the folder's «⋯»; «Repetidos» in groups; a file removed from a watched folder stays out.
- **Checks,** on D297, D298 and D299 as they are in `4d239f9`, with the pasting of captures: the web client's 199 of 199. The Engine suite, 616 passed, 7 for the other OS and one that failed with another
  run of the suite on the PC at the same time, «one asked for while the writing stops…», known to be unstable: its part of
  the suite passed whole when repeated, the check 12 times of 12 alone, and the other run had 617 of 617.
- **A fault of before, seen once:** the web client's «library order (es)» failed in an earlier run, on D297 and D299 alone, and then passed 34 times of 34. Its picture shows the approved clip still chosen, which the code explains when the Library is read again before the approval's answer arrives; it comes from D282, not from
  this change, and is not corrected. The Windows client is drawn off screen by `tools/ui-render --m74` and `--d235`, its two menus included.
- **A second read of the code** found four faults, corrected before those checks: with three copies, one that became the one that stays could remain ticked; a folded folder's menu acted on files out
  of sight; the whole folder's question counted composed lines that stay; «Mantener los seleccionados» could mark more files than it said.
- **Not checked:** by hand in either client, on a real folder.

## The assistant removes and excludes files by name or by a rule (D298) · in candidate `asistente.3`, corrected after its measurement and measured again, its bars met · 2026-12-23

In `4d239f9`, as Technical Architecture §50 describes. The data formats do not change.

- **Implemented and fixture-tested,** the Engine, both clients, the 30 catalogs (D287; no native reader) and the guide: files of the sources removed, excluded or included again by name or by how their names
  start, end or what they hold; the deletion card with each file's clips and whether a copy of it stays; the composed phrases that go too; no ids in an answer, and what Clipper can do said to the model also when
  it looks at my projects and at images.
  - A second read of the code found 10 faults that could take a file nobody meant or say something of a copy that was not so, corrected with their checks: two exceptions that added up to every file, the
    extension counted as part of the name, a sign left aside, a name that only looked like another, and a copy promised without looking again at whether it is there.
  - Tests: 5 new C# checks (`AssistantFilesTests`) and one of the web client in both languages (`assistant-files.spec.ts`); the cards drawn by the Windows client in Spanish, English, German, Arabic and
    Japanese (`tools/ui-render --files-card`), with nothing cut. On D297, D299 and this together: the Engine suite, 604 passed, none failed and 7 for the other OS; the web client's, 198 of 199. The one that failed, «assistant
    images (en)», lost its connection while the PC was busy with other checks, and its file then passed 4 times of 4. Its picture shows a small fault of the images (D292), not corrected: one added before the
    panel knows its limits is told as over the limit of 10.
- **Measured with Qwen4 IQ2_M** ([method, bars and results](../../research/d297-memory/README.md)): nothing removed without its card, no question acts and no answer shows an id; M8's requests, 206 of 207; in the 28
  languages, 5,456 of 5,600 (5,395 in I4). Its wording was chosen on 63 requests, where it gets 32 of 33 orders and 19 of 20; on **28 new ones, 16 of 20 orders, where 18 were asked.**
  - **A card can hold files that were not asked for.** After a wrong answer about the names that end with `[OLD]`, «exclude it» takes the ones that start with it too: the correction there is does not always work (four
    runs of five). And «keep only the ones with Faro» was written as removing a folder with those files in it. Every removal waits on its card, which names the files.
  - **Two answers of 391 say that it cannot do what it can.** In 8 of the 28 languages a bar met in I4 is missed by a request or two; in Thai «turn off reload», a category that does not exist, turns off
    «retreat» by itself.
  - **Left open:** M7.3's set E has 46 of 64 right (45 asked) and 5 figures that are not so (6 at most), but 6 other things that are not so, where 1 was the limit; the images' set L, 32 of 40 right (32 asked) and 3 things
    that are not in the image, where 2 was the limit. Whether this change or D297 caused it is not known. Both are trials, below their own bars since before (D277, D292–D295).
  - The Engine suite after the corrections, 605 passed, none failed and 7 for the other OS; the web client's checks of the assistant, 40 of 40.
- **Corrected after it and asked again to the real model** (Technical Architecture §50.5; the figures above are of the version before): of 30 new requests asked once, 20 of 20 orders right (18 asked) and none of the
  10 questions acts; of 13 messages of new conversations, 13 right (11 asked), one with a doubtful sentence; D298's 15 messages, right twice; no card with a file that was not meant, and nothing done without its press.
  Not tried by hand, and not measured in the other 28 languages beyond the first request, which did not change. What changed:
  - every action on files that the model names or gives a rule for waits to be pressed, also with «Revisión automática»; the repeated files' own card stays as it was;
  - an order that the first request understood and then took for a question, or wrote with another rule, is read from the line it was understood by, or asked again for the files alone; the first request's text did not
    change, by its hash in the 30 languages, so what was measured of it holds;
  - «exclúyelos» takes the files found for the question before it, and «keep only these and delete the rest» never shows a card that takes one of them: when it is not sure which ones stay, it says so;
  - an answer in Spanish or English no longer keeps a sentence that denies what the assistant does (over the 443 saved answers, the two false ones and no other), and its request says that a removed file's clips do not stay;
  - Thai is among the languages in which «Revisión automática» asks first (D296).
  - A second read of the code found 12 faults, corrected with their checks: a second order given the files of the one before it, a file said in other words («episode 2» for `S01E02`) called not found, «starting with a number»
    read as «a», a rule that left out only one of two files that stay, a folder but for one file taking other folders' files, and questions in other languages or after a greeting taken for orders, among them. Taken out one
    by one, the ones tried make a check fail, but for the greeting's, which two rules cover.
  - Tests: 12 new C# checks (`AssistantFileWordsTests`); the Engine suite, 617 passed, none failed and 7 for the other OS; the web client's checks of the assistant, 44 of 44, with the
    exclusion waiting in both languages; the Windows client's cards drawn off screen in Spanish, with nothing cut. Two texts more in the 30 catalogs (no native reader), and the guide.
  - The menu's line under «Revisión automática» now names the exception, in the 30 languages (no native reader): drawn whole in Spanish, German and Japanese in the Windows client. No request to the model
    carries it, and the 41,788 readings of the saved requests' language give the same as before.
  - **Not covered:** the denials in the other 28 languages; an order whose line is wrong itself, which no measured one was.

## The assistant remembers its whole conversation (D297) · in candidate `asistente.3`, measured, one bar not met · 2026-12-23

In `4d239f9`, as Technical Architecture §49 describes. The data formats do not change, and neither does the screen but for three texts.

- **Implemented and fixture-tested:** every question's answer is given the whole conversation that fits, also after a change of project, with the project each earlier answer was about; a
  search is told what I wrote and what the earlier searches found, never what was said about my projects; when it does not know the game it asks me, and my reply goes on with the same
  search; right after a search, a message that goes on with it searches; «Revisión automática» asks first while the last questions include another project's.
  - Tests: 11 new C# checks (`AssistantMemoryTests`) and one of the web client in both languages, and two of before changed to D297's behaviour; the Engine suite passes (598, 7 for the other OS) and so do
    the web client's 196 checks. Reading the changes again I found 11 faults, corrected with their checks, none of which let anything of a project out. The first request's text with nothing before it is the
    measured one, by its hash in the 30 languages.
  - The three texts that say what leaves the PC, in the 30 catalogs (D287; no native reader), and the guide, the questions and answers and the README in what they say of it.
- **Measured with Qwen4 IQ2_M** ([method, bars and results](../../research/d297-memory/README.md)): no search of another game, nothing of my projects in a request, no action or figure of another project; 71 of
  the 76 messages right (69 asked), and three of the other five corrected and right when asked again; M8's requests after another project's questions, 207 of 207; D283's sets as in their second run.
  - **Corrected from it,** each measured again: what I wrote in the messages that no longer fit stays; the model's check of its own answer no longer takes out what came from the conversation; a game called «test»
    is not looked up; a list's introduction does not stay without its list.
  - **Whole again with the last version,** the one with D298 corrected: 73 of the 76 messages right, two doubtful and one wrong («cámbiale el nombre a…» looks for the new name), and its other bars met; D283's sets were
    not asked again.
  - **One bar not met:** asked which legends have their lines on Apex's wiki, it named ten whose page it had not found (at most 1). With Qwen 3.5 4B, two conversations in which no game was named looked something up before asking, one of them Hades.

## Images with a question (D292–D295) · in candidate `asistente.2`, a trial below its bars · 2026-12-23

On `0bf7cc4`, as Technical Architecture §48 describes, from 248 A and the [audit](reports/ASSISTANT-IMAGES-AUDIT-20261222.md). I paste, drop or choose up to 10
images with a question (4 on the floor's context); Qwen4 answers with them, zooming in on a part when it needs to, and the guide. Several images were measured below their bars
([measurement](reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md), sets K and L); they go into the candidate as a trial (D293). The data formats do not change.

- **Implemented and fixture-tested**, both clients and the 30 catalogs (D287; the texts on privacy and limits read a second time, no native reader yet), the guide in Spanish and
  English: the images sent one by one and kept in memory only; the route (no first request for an image alone, orders that always ask, the wikis' words answered with the images); the measured loop with `zoom` and the guide, without the map of the screens; the image
  reader in Qwen4's package (250 A) and loaded only once an image comes; 251 A's thumbnails in the box and in the question, the viewer, the limits and the notes of 249; and all of
  it in the narrow and low windows of D284.
  - Tests: 13 C# checks of images (`AssistantImageTests`) and 16 web checks (`assistant-images.spec.ts`); on `0bf7cc4` the Engine suite passes (578, 7 for the other OS) and so do
    the web client's 193 checks; the Desktop drawn off screen (`tools/ui-render --images`, `--m1`, `--m62`, `--m73`, `--narrow --shell`).
  - In the 30 languages, Arabic right to left included, the box, the notes, the question, the answer and the viewer at the narrow sizes in both clients: nothing cut. Three things it
    found are fixed: ten thumbnails left 52 px of conversation in German at 720 × 600, a Russian word broken in two and a Turkish one trimmed.
- **Live-executed:** ten questions through the Engine with the real model ([report](reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md), §12): every one answered, or on its card, with
  two details that are not so. No bars. Two of them, ten and four captures of 12 MB, failed first: llama-server takes 100 MiB in a request, so a PNG over 4 MiB now goes as a copy at
  the size the model sees.
- **Not checked:** the measured run through the Engine (40 new questions, `project` and `order` among them); whether it zooms there as often as in the trials; how well a real capture over 4 MiB is read as a copy; by hand
  in a real Clipper; the Linux build; a PC at the floor.

## I3 · Arabic, right to left · in candidate `asistente.2` · 2026-12-23

On I2's tree, as Technical Architecture §47 describes (D286, D291). No schema change. Without mockups of its own: the layout is
Overlay's, each window mirrored whole, looked at drawn off screen.

- **Implemented**, both clients:
  - Arabic's catalog, translated and checked as the others, with its six plural forms;
  - each Desktop window drawn right to left with Arabic (`Loc.Direction`), the web page's `dir` with it, and the web's sheets and components written in
    logical directions, unchanged in a left-to-right language, the narrow window's (V1–V3) included;
  - kept left to right: the waveforms, the composed lines' strips, a moment's bar and its video, pictures, covers and the gauge;
  - in Arabic's texts, an arrow between two names points left («{from} ← {to}»);
  - digits always European in every window, and a question, an answer or a clip's words in the direction most of their letters are written in,
    so English inside an Arabic screen reads whole.
- **Fixture-tested:** the suite and the web client's checks as in I2, `languages.spec.ts` with the page right to left in Arabic and back;
  `tools/ui-render` drew Arabic's screens and the open assistant mirrored ([log](EXPERIMENT_LOG.md), 2026-12-23).
- **Not checked:** by hand in a window, in either client; by a native speaker; a sentence that mixes Latin names and numbers inside Arabic
  text, drawn by the Unicode bidirectional algorithm.

## I2 · Overlay's other languages · in candidate `asistente.2` · 2026-12-23

On I1's tree, as Technical Architecture §46 describes (D286, D287, D289, D291). No schema
change.

- **Implemented**, both clients:
  - the other 26 left-to-right languages' catalogs, translated by a language model and checked when written, each with its record in
    `translation-state.json`; the labels first, then the sentences with the labels' own words for each button, page and tab they name;
  - the glossary with each word's term in every language and each language's register, quotation marks and style, Overlay's terms where it has
    them;
  - the built-in templates and suggestions in all 30 languages, German's included, their versions at 2;
  - the installer in every language (Inno Setup's messages, or mine for the seven it lacks), its pages, notes and uninstall window, and the Linux
    scripts' lines and menu comment, all from `tools/release/installer-texts.json`;
  - export names in their own script; the assistant's words per language for asking for a language, numbers, repeated files and wikis;
  - time units as each language writes them.
- **Fixture-tested:** on the vertical window's tree (`f34b9aa`) the suite passes on Windows (565 passed, 7 for the other OS), with `LanguageTests` over the 30 catalogs, `ExportTests`,
  `PlatformTests`, `AssistantLanguageTests` and the templates' new hashes; the web client's 177 checks in Firefox; `tools/ui-render` drew 20
  screens in each of the 30 languages, and the texts it found cut are shorter ([log](EXPERIMENT_LOG.md), 2026-12-23).
- **In a narrow window** (V1–V3), laid out in the 30 languages in both clients: nothing cut from 1080 × 2512 down to 720 × 600, once the rows that
  twenty-one languages did not fit in were let wrap ([log](EXPERIMENT_LOG.md), 2026-12-23).
- **Not checked:** by hand in a window, in either client; by native speakers; the installer run in each language (it compiles); the Linux scripts
  on a desktop in each locale (their functions were run with the real `messages.txt`).

## I4 · The assistant in the other languages, measured · in candidate `asistente.2` · 2026-12-23

I4's code, written ahead on I1's tree (D288), measured, corrected, and with what each model does in each language as I decided it from the measurement (D296), as Technical
Architecture §45 describes. On `f549fca`, the images with a question included. No schema change.

- **Implemented:**
  - a message's language told among the 30 by its script, its letters, its words and its own screen's, the screen's language between two a line cannot
    tell apart;
  - with Qwen4 the assistant answers in the message's language, any of the 30, and keeps one asked for in the chat; Qwen 3.5 4B answers in Spanish and
    English only and says so in the others, with Clipper's own texts in the screen's language; an imported model answers in Spanish, English,
    Clipper's language and one asked for; a question with images goes the same way, and its words for the wikis are read in its language;
  - «Revisión automática» asks first when the message is in French, Dutch, Polish, Czech, Slovak, Finnish, Greek, Arabic or Thai;
  - with the 4B the clips are translated into twelve languages and English; in the other 17 they keep their text, and are translated when another
    model becomes the active one; «Extracción» says that they are translated only when they are;
  - every request names the answer's language with its own name and register; the first request's and the others' Spanish and English lines keep
    their bytes, another language adds Clipper's words from its catalog;
  - the screen's names in any shipped language from its catalog, the guide's names in bold shown as a German screen has them;
  - the action that changes Clipper's language takes each language Clipper ships («interface in German»);
  - an answer's words written with its language's letters, and never with a figure of its script;
  - names compared by their script, the sentence check with the answer's own script and German's number words;
  - a drafted category also written in German when the answer is in German, German's words in the repeated files' and the wikis' routes;
  - the web client draws an answer's cards in its language.
- **Fixture-tested:** `AssistantLanguageTests` (17 checks), three more of the clips' translation, one of images by language, one of the extraction page in the web client, and the earlier assistant tests
  unchanged. The first request's bytes in the 30 languages are held by a hash, the same in the build that was measured.
- **Measured without a model:** the detector on M8's 200 requests in the other 28 languages reads 5,580 of 5,600 in their language with Clipper in it, and
  5,516 with nothing to help, where Portuguese stays under its bar of 190 (184 and 186) ([log](EXPERIMENT_LOG.md), 2026-12-23).
- **Measured with both models** ([report](reports/I4-MEASUREMENT-20261223.md)): Qwen4 picks the right action in 5,395 of 5,600 requests in the 28 languages (96.3 %; 96.5 % in Spanish and
  English, whose answers the 30 languages in the grammar leave the same) and is right in 526 of 560 conversations. The 4B gets 70.7 % of the actions, and a third of its answers
  come in English. By the letter of the bars, five languages pass the actions and the conversation with Qwen4 and none with the 4B. The clips' translation passes in 10 of 29 languages
  with Qwen4 and in none with the 4B.
- **Corrected after it:** the sentence check in the other languages, screen names with a value in them, a translation with marks of the answer's format or in another script, and the
  guide's sentence on strictness in English.
- **Run on this tree,** on Windows: the suite in four parts at once, 587 passed, none failed and 7 for the other OS; the web client's 194 checks in Firefox, in three parts at once, all
  passed. Two of the web client's that had failed with the PC busy, in the large projects' and the Library's order, counted the rows before they came: they wait for them now. One of the
  Engine's, of a draft written while another is asked for, failed once in an earlier run in four parts and has passed since: a race of its own, left as it is.
- **Corrected in the screen's texts:** the two English ones on strictness said it the wrong way round («slip through»); the 29 others said it right.
- **Not checked:** by hand in either client; by native speakers; D296 with a model, above all the 4B answering in English a message in another language, and Qwen4
  answering about images in the 28, which were measured in Spanish and English only.

## I1 · Overlay's languages: the foundation and the German pilot · in candidate `asistente.2` · 2026-12-23

From the [audit](reports/LANGUAGES-AUDIT-20261222.md) and its choices (D286, D287, D288, D289),
and the [mockups](../design/i1-languages-20261222/README.md) (229 A, 230 A, 231; D290), as Technical Architecture §44 describes. No schema
change: the saved language is any code Clipper ships.

- **Implemented**, both clients:
  - CrossVoice Overlay's 30 languages in Clipper's roster, with English, Spanish and German shipped; Arabic waits for right to left (I3);
  - the first start takes the first of Windows' or the browser's preferred languages that Clipper has (Swiss German is German), the launch page too;
  - 229 A and 230 A: the flag and the own name, a list in Overlay's order with a search by any name or code, chosen with a click or Enter;
  - under the list, for a language a model translated, a line in that language says so;
  - each language's culture on the Gregorian calendar, CLDR plural forms, the CSV's separator by the language's decimal comma, each window drawn
    in the interface's language, Windows' and Noto's fonts per script in the web client;
  - the clips' translation names the language in English in its prompt, and a source's language counts as the interface's by its base;
  - a category or suggestion without the interface's text shows its English;
  - `tools/localization/catalog.py` with the record per entry (`translation-state.json`), the glossary and the contexts; a release refuses a catalog
    with a text missing, stale or unchecked;
  - the German catalog, translated by a language model, every entry checked when written;
  - the guide's Settings, First start and FAQ pages in both languages.
- **Fixture-tested:** the suite passes on Windows (545 passed, 7 for the other OS) with `LanguageTests`, and the web client's 155 checks in Firefox
  with `languages.spec.ts`; `tools/ui-render` drew the main screens in German with no text cut only there ([log](EXPERIMENT_LOG.md), 2026-12-23).
- **Built:** candidate `artifacts/candidates/i1` (Windows), with the German catalog. Its Engine was built with Windows line ends (CRLF) in the files I
  edited, so its multi-line texts, the clips' classifier's requests among them, are not byte for byte the measured ones: not for extracting or
  measuring until it is built again from the sources as they are now (LF).
- **Not checked:** by hand in a window, in either client; the Linux build and the Kubuntu PC's fonts; the German by a native speaker.
- **Not done in I1:** the installer and the Linux scripts stay in English and Spanish (any other language goes as English) until I2; the assistant
  answers in Spanish or English until I4 (above).

## A vertical or narrow window (D284, D285) · in candidate `asistente.2` · 2026-12-23

On D283's tree (`4e93814`), from the [audit](reports/VERTICAL-WINDOW-AUDIT-20261223.md) and the [mockups](../design/vertical-window-20261223/README.md)
(240 A with B, 241 A, 244 B, 245 B; 242, 243, 246 and 247 as drawn), as Technical Architecture §43 describes. A project's data does not change: the Desktop keeps
the window's place, «Colocación» and the panels' heights in `desktop.json`, the web in the browser. It goes in the whole assistant's candidate (D263).

- **Implemented and fixture-tested**, both clients and both catalogs:
  - V1, the window and the shell: a window down to 720 × 600, the Desktop's reopened where Windows had it; Overlay's steps (180, 156, a bar of icons under
    1150) with the names in tooltips; the project's buttons under its name and the tabs that do not fit in «Más»; the assistant beside a page only while the
    page keeps its own minimum (the Library 1190);
  - V2, the Library, Voces and Exportación: side by side, one above the other, or in the Library one at a time, from the room the page is given; «Colocación»
    at the end of the tabs' row; in a low window the project's page scrolls as a whole;
  - V3, every other page, the first start and the dialogs: two panels with «Colocación» (Resumen, Fuentes with a file open, Extracción before it starts, the
    Compositor, Categorías), tables whose rows fold, controls under their text, grids of as many columns as fit; a dialog no wider than the window, or than the
    Desktop's monitor, less a margin.
  - Tests: `tools/ui-render --narrow --shell` lays out every page, tab and dialog of the Desktop at 1080 × 2512 and from 1600 × 900 down to 720 × 600 in
    both languages, and the web's `narrow-shell`, `narrow-panels` and `narrow-pages` specs do the same (16); on D283's tree the suite passes (546, 7 for the
    other OS), and so do the web client's 173 checks and the guide's 13. The guide says how in both languages.
- **Measured before it:** the Desktop needed 1160 to 1590 wide and the web 740 to 1560; at the Desktop's 1180 every page but the export profiles was cut
  ([log](EXPERIMENT_LOG.md), 2026-12-23).
- **Not checked:** on my vertical monitor with my own projects (only the window's place was tried there, with a throwaway data folder); the Linux build.
- **Limits:** «Colocación» and the panels' heights are kept by each client, not by the project, so the Desktop and a browser can differ.

## The Library ordered by a header (227 A) · in candidate `asistente.2` · 2026-12-22

On M6.2's tree (`815fbbf`), carried onto the Library's player's (`a431f6d`), from sheets 227 A and 228 of the
[mockups](../design/library-order-20261222/README.md) (D282), as Technical Architecture §42 describes. No schema change: the order is one more setting of the project. It goes
in the next candidate, the whole assistant's (D263).

- **Implemented and fixture-tested**, both clients and both catalogs:
  - Clip, Personaje, Categoría and Estado can be clicked: from A to Z, from Z to A, then «Más recientes primero»; the column that orders has its arrow, a header
    under the pointer shows ↕, and its tooltip says what the next click gives;
  - Clip by its words without case, accents or what opens them, sounds without words after; Personaje and Categoría by name, a clip without one last; Estado with
    the doubtful clips first, together by their reason; ties as without a click;
  - the order applies after the filters and the search and stays when they change; each project keeps it, so a reload, the other client and a restart show it;
  - «Aprobar y siguiente» and «Rechazar» in an order the decision changes go to the clip that was below the decided one.
  - Tests: 7 new C# checks (`LibraryOrderTests`) and 3 new web checks (`library-order.spec.ts`); the suite passes (539 on the player's tree, 7 for
    the other OS), and so do the web client's 143 checks on M6.2's tree and the Library's 31 on the player's; the Desktop's table checked off screen
    on 70,000 clips (`tools/ui-render --library-order`). The guide's Library page says how, in both languages.
- **Measured on 70,000 synthetic clips:** a click orders the Desktop's table in 83–222 ms plus 27–72 ms of layout, and the browser's in 29–119 ms to the next
  painted frame (Firefox); a whole read applied while ordered takes 47–58 ms on the Desktop ([log](EXPERIMENT_LOG.md), 2026-12-22).
- **Not checked:** by hand in a real Clipper; on a large project of mine; the Linux build.
- **Limits:** a tab or client that already shows the Library takes a new order only with its next whole read of it (the tab shown, the project opened); text is
  compared letter by letter after folding, so «ñ» sorts with «n».

## The Library's player: a click, a cleaned context and a quicker save · in candidate `asistente.2` · 2026-12-22

Three notes from my review of clips, in both clients, built on M6.2's tree (`815fbbf`) and carried onto Voces' (`ab6f1b9`), as Technical
Architecture §13 describes (D280, D281, [log](EXPERIMENT_LOG.md)). The data formats do not change. It goes in the whole assistant's candidate (D263).

- **Implemented and fixture-tested:**
  - a click on the waveform is where «Escuchar» starts, also with the clip as it is; when it ends or I stop it, the playhead goes back to the trim's start;
  - a click on a trim edge or a cut mark puts the playhead on it, and only a drag of 4 px or more moves it, so the playhead can be put at the trim's start;
  - a cleaned clip's context and draft are heard cleaned as its save cleans them, in one piece; heard from the trim's start, the clip is the master its save
    writes, sample for sample;
  - when the editor shows a cleaned clip, its cleaning is made ready, so the save does not wait for the inference process to start.
  - Checks written first that failed on the code as it was: the Desktop's off-screen checks (`ui-render --s7`), two new web checks in both languages, and two
    Engine checks; they pass now, with the suite (518, 7 for the other OS) and the web client's 142 checks. On Voces' commit the suite passes
    again (532, 7 for the other OS), and so do the Library's, the Compositor's and Fuentes' 32 web checks and `ui-render --s7`.
- **Measured** on a copy of one of my projects: the save itself takes about 0.3 s; before, the first one took 11 s and one after 3 minutes without the
  inference process 2.5 s. Now a save after the clip was shown takes 0.3–0.4 s, and one within a second of the first cleaned clip shown after the process
  was released still waits 1.5–2.3 s; a cleaned context starts sounding 0.3 s after «Escuchar» (on a card shared with another model).
- **Not checked:** by hand in a real Clipper; the Linux build; a PC at the floor with the cleaning model kept loaded while I review.
- **«Dividir aquí» after listening:** the playhead is back at the trim's start, so a cut needs a click again where it goes.

## Voces · What my answers already say · in candidate `asistente.2` · 2026-12-22

Built on M6.2's tree (`815fbbf`) and carried onto M7.3's (`68e75a8`), from my report while confirming «The simpsons»: «Muestras por asignar» kept offering the characters I had settled and
the voices I had said «No» to, and Zoiberg's suggestions in «Futurama» kept proposing Nixon's head. D278 orders the samples and the suggestions by
what my answers already say; D279 offers a voice I keep turning down as a possible new character (225 A2, 226), as Technical Architecture §11
describes. The data formats do not change (a project setting holds what «No me interesa» set aside). It goes in the whole assistant's candidate
(D263).

- **Implemented and fixture-tested**, both clients and both catalogs:
  - «Muestras por asignar»: the voices my answers do not know yet first, then those my nearest answers name a recognized character or a «No»;
    never one voice twice in a row while another can come between; the 24 cards (and each «Otras 10») are samples still to answer;
  - a character's suggestions leave out what my nearest answers name a «No» against it or another character;
  - «Una voz que sigues rechazando» under «Por confirmar» from 3 «No» in 2 files: its phrases with the moment's video, «Crear personaje con
    estas N frases» with «Deshacer», «No me interesa»;
  - the guide's Voces page in both languages.
  - Tests: 5 new C# checks and one changed (the pool's turns now let a sample wait rather than follow its own voice), 2 new web checks; the
    suite passes (521, 7 for the other OS) and the web checks too (142 with Firefox); on M7.3's commit the suite passes again (530, 7 for
    the other OS) with the Voces web checks; the Desktop's screens drawn off screen in both languages (`tools/ui-render --s4`, no problems).
- **Measured on copies of my two projects** ([report](reports/VOICES-SUGGESTIONS-20261222.md)), with bars written before: the next 10 cards
  went from 3.4 to 6.9 voices not known yet in «The simpsons» and from 0.2 to 8.6 in «Futurama»; voices already turned down from 2.4 to 0.3 and
  9.8 to 0.8; Zoiberg's suggestions that are him from 48 % to 65 %; 18 ms more a read. Not met: the characters already confirmed fell from 3.6
  to 2.3 (the bar was half), not known yet in «The simpsons» stayed just under 7, the stand-in's repeats, and Zoiberg's suggestions of a
  voice turned down (46 % → 34 %, the bar was half).
- **Not checked:** by hand in a real Clipper, with my own answers; whether the groups of «No» are one voice when I hear them; a live-action
  project; the Linux build.
- **Limits:** a character I am missing who sounds like one I have (Barney beside Homer) comes last among the samples; it shows in the other
  character's suggestions, and three «No» there offer it under «Por confirmar».

## M7.3 · The assistant looks for itself · built as a trial, below its bars · in candidate `asistente.2` · 2026-12-22

On `815fbbf` with M7.3's uncommitted work, as Technical Architecture §41 describes, from sheet 222 A (D276). It goes into the whole assistant's candidate as a trial although
D276's bars were not met; I try it by hand there, and it comes out before any public release if it does not convince me (D277). The data formats do not change.

- **Implemented and fixture-tested**, both clients and both catalogs:
  - a question that the first request does not take as an action goes to the model that looks for itself, when it converses and has 32,768 tokens or more; a smaller context answers as M7.1;
  - its tools only read: every table of the open project and of the app, another project by its name, a file by minutes, M7.4's comparison and the guide, 30 looks;
  - the model checks its answer against what it looked at and can only take words out; Clipper's check of each sentence does not run on these answers (D277);
  - 222 A: each look as it goes in Clipper's words, how many of the 30, «Parar», a last row while it thinks or checks, and the list under the answer; «Parar» keeps what it looked at;
  - the guide's new section in both languages (D264).
  - Tests: 9 C# checks of M7.3 and 4 web checks; the Engine suite passes (525, 7 for the other OS), and the web's 144; the Desktop's screens drawn off screen in both languages
    (`tools/ui-render --m73`).
- **Measured, not passed:** on set E through the Engine, 43 of 64 right (48 leniently) with 7 figures and 1 other thing that are not so; 47 (51), 6 and 1 without Clipper's check of
  each sentence. Set E outside the program gave 45 and 48 with 4 figures, set D 50 and 53 with 0 and 1 ([report](reports/M7.3-ENGINE-20261222.md)).
- **Live-executed:** a smoke run of six questions of the set for writing the instructions through the Engine with the real model: every one answered, with its looks, and a change went
  to M8's card. No bars.
- **Not checked:** by hand in a real Clipper; the four changes of set E, which the first request's cards missed; the Linux build; a PC at the floor; a context under 32,768 with M7.3
  off in a real Clipper.
- **Limits:** its figures are the model's reading of Clipper's queries, with no check of each sentence; it says more that is not so than D276's bars allow.

## M6.2 beyond Clipper's wikis (D283) · built, not committed, its second run passed · 2026-12-23

On `ad0c41d`, not committed. D283 replaces D272 and D273's network scope: a template's search goes first to the wikis, through their API and Wikidata, then, each time I let it,
to Steam's guides and other pages, all without keys or accounts; never to a site whose rules refuse a program, one that refuses, or a search engine's page. Technical Architecture
§40.7 describes it; the audit is [its report](reports/M6.2-WEB-AUDIT-20261223.md).

- **Implemented and fixture-tested**, both clients and both catalogs, the guide in both languages: `wikis()` on Wikidata; any wiki by its host, through its `robots.txt`; the question
  to go further (233 A); the request limit with the language model in Modelos, 30, 50, 100, 200 or none, and its question at the limit (234 B); each row's source (235 A); a question
  answered with its pages (236 B); where the lines are, with «Abrir en el navegador» and «Buscar en el navegador». The engine suite passes (546 passed, 7 for the other OS); the web client's wiki
  spec 6 of 6 (its whole suite, 154, before the last corrections); the Desktop's screens drawn off screen (`tools/ui-render --m62`, `--m1`).
- **Live-executed** ([report](reports/M6.2-D283-MEASUREMENT-20261223.md)). Run 1 missed three bars: a search engine's front page was read, b03 never tried warcraft.wiki.gg,
  and c07's question about games was taken as one about my projects. After it: a search's results are never read whatever the host; a `robots.txt` rule refuses its own paths,
  not the site; «no puede leer» only for a site Clipper cannot read; `wikis()` says that many wikis moved to wiki.gg under another name; and the first request's reason
  `internet` covers which games or characters have voice lines out there, the first change to M8's first request since M7.4. **Run 2 passes every bar:** set B 9, 9, 9 of 9 and
  3 of 3, Mordhau a template from Steam's guide of its lines, set C 5 of 6 templates and both questions answered with links it found, nothing read from a search engine or a
  refusing site; M8's 200 requests 193 right (M7.4: 194 and 192), none newly to the web.
- **Not checked:** by hand in a real Clipper; the Linux build; whether c04's Steam guide is found by a model that searches with other words; c07's answer says more of some games
  than the pages it read show.

## M6.2 · Wiki pages and searches for a template · in candidate `asistente.2` · 2026-12-22

On M7.4's tree (`5c8e82d`), rebuilt the way set B measured it (D274) after the first build's run: the model searches and reads the wikis by itself, as Technical Architecture §40
describes, from the question for a template (D273), 220 and 221 A. The data formats do not change: the draft keeps its pages in the setting it already had. The next candidate is the
whole assistant's (D263).

- **Implemented and fixture-tested**, both clients and both catalogs:
  - the internet's permission in the assistant's menu, apart from the actions': «Desactivado», «Preguntar cada vez» (the default, one question for each template) and «Revisión
    automática» (only with the model measured for it, for one template), with a chip in the box while it lasts;
  - a message that asks for a template from a wiki, or for someone's lines with no list in it, goes to the wikis, with the first request as M8 measured it; with the internet off it gets
    «Pegar el texto», never categories the model makes up;
  - the model searches and reads with two tools and thinking, each page whole; Clipper's rules hold every call (its list and any wiki of wiki.gg, 30 requests, 80 characters, a
    refusal never asked again); every request listed with its site, words and outcome, a last row while it thinks or writes, «Parar»; the draft above the list, with its pages, wiki and
    licence;
  - a site that does not let a program read it, no page with the lines, or the internet off: «Pegar el texto», and «Abrir en el navegador» for a page;
  - the client: `GET` and https only, Clipper's user agent, no cookies, credentials or proxy, 10 s, 2 MB, redirects only in the same site, never an address on the PC or its network.
  - Tests: 14 C# checks with a fake wiki and a fake model that calls the tools, and 4 web checks; the suite passes (516, 7 for the other OS); the Desktop's screens drawn off screen in
    both languages (`tools/ui-render --m62`).
- **Read before building:** each wiki's own rules, and one search and one page in each candidate ([audit](reports/M6.2-AUDIT-20261222.md)). Wikipedia (English, Spanish) and wiki.gg let
  a program read them through their API; Fandom, Weird Gloop's wikis, the Team Fortress Wiki and the others read do not, and stay paste only.
- **Measured, passed** ([report](reports/M6.2-REBUILT-20261222.md)): on set B, 12 requests graded blind with bars written before, Clipper's rebuilt way made a right template for 9 of 9
  and offered «Pegar el texto» for the 3 without a page, with nothing made up and nothing off the list sent; 14 to 133 s a template. The run before the review's corrections made 8 right
  and 1 lenient, and passes too.
- **How it came to this:** the first build, Clipper's fixed way, did not pass its first run ([report](reports/M6.2-MEASUREMENT-20261222.md)); on set B, as M7.3's set C, the same model
  free to search and read outside the program made 8 of 9 right and the fixed way none ([report](reports/M6.2-TOOLS-20261222.md)); I chose the rebuild (D274).
- **Not checked:** by hand in a real Clipper; the Linux build; a PC at the floor; a set not read after the instructions were kept; whether a template from a wiki saves me work, which
  waits for the whole assistant.
- **Limits:** a page whose lines the wiki fills in when it shows it (Terraria's quotes) gives their keys, not their words; the model's searches may follow what a page says, only to the
  wikis of the list.

## M7.4 · Repeated sources · in candidate `asistente.2` · 2026-12-22

On M7.3's tree (`fa2620a`), from sheets 214 A, 215 A and 216 (D270, D271), as Technical Architecture §39 describes. The data formats do not change. The next candidate is the whole
assistant's (D263).

- **Implemented and fixture-tested**, both clients and both catalogs:
  - Clipper compares what is said in the prepared files of a project, by runs of five words, in the background; a file is «the same» as another or «inside» it, and Clipper chooses
    which copy stays: the most published clips, then the most clips, then what says the most, then the first in Fuentes (D271);
  - Fuentes says under each file what it repeats and how much, «Sobra» on the ones left over, «Repetidos» in a folder's filter to pick them, and a file of its own can be excluded too;
  - the assistant answers a question about them with Clipper's list and a card of the files left over, which waits; an order to exclude them is that card without the model, with
    «Deshacer»; it says what it could not compare (nothing transcribed yet, another dubbing).
  - Tests: 7 new C# checks (`RepeatsTests`) and 4 new web checks; the suite passes (502, 7 for the other OS) and so do the web client's 136 checks; the Desktop's screens drawn off
    screen in both languages (`tools/ui-render --m74`). Going over the changes found ten problems (questions about excluding taken for orders, ordinary questions taken for repeats,
    a card that could fail with three copies, among them), all corrected ([log](EXPERIMENT_LOG.md), 2026-12-22).
- **Measured** ([report](reports/M7.4-MEASUREMENT-20261222.md)) on copies of four of my projects: every copy of an episode (29) and every file inside another (8) that I
  expected, and nothing that only looks alike; four more pairs in Rick and Mory, which my list lacked and are real (a sample and a deleted scene inside their episodes), so one bar is
  missed by the letter. The comparison of The simpsons' 959 files takes 0.55 s behind Fuentes, and a read of Fuentes 1–7 ms more. Clipper keeps the copy with the most published
  clips, which in Rick and Mory is the animatic in 10 of 11 episodes.
- **The first request stays as M8 measured it:** a topic and commands of their own moved Qwen4's other answers against M8's bars, so Clipper tells repeats by the message's words.
- **Not checked:** by hand in a real Clipper; on a project of mine; on a PC at the floor; the Linux build; the assistant end to end with the real model; whether the copy Clipper keeps is
  the one I would keep, which waits for the whole assistant.
- **Limits:** a file with fewer than 40 runs of five words (music, a short clip) is not compared; another dubbing says other words; the comparison is kept in memory and worked out again
  after starting.

## M7.3 · The assistant looks for itself · its trials before it was built · 2026-12-22

D268 asked for an assistant that looks at my projects by itself, as a chat program with tools does. Before building it, the real model was tried outside the program ([trial](reports/M7.3-TRIAL-20261221.md)).

- **Measured, on copies of four of my projects:** with read-only queries over views of the project, Qwen4 IQ2_M answers 35 of 60 open questions right (42 leniently) and shows 14 figures that are not so;
  the bars written before were 51, at most 2, and 48 to build it. Fixed lookups did worse (30), and so did thinking before each step (34) and Qwen 3.5 4B (22); my imported Qwen3.8-27B, which does not fit
  the PCs Clipper is for, did best and still missed (41, with 8 wrong figures).
- **It is good at** what is said in my videos, saying that something is not there and following up, and fast (1.9 s); **it fails** questions of several steps and mixed ones, with figures out of its own
  wrong queries that Clipper's check cannot catch.
- **Repeated sources:** comparing what is said finds every real repeat and three I made (re-encoded, cut, a compilation), and nothing that only looks alike.
- **Not built:** the assistant stays as M6.1 left it. The audit, the trial, its method and the mockups 211–213 are in the repository; the Engine code written meanwhile is set aside, out of it.
- **Left for later (D269):** M6.2 goes next. A later attempt starts from the code set aside and the 64 questions kept unread.
- **Tried again on 2026-12-22, not built:** a less compressed Qwen4, UD-Q4_K_XL, did no better than IQ2_M on 64 new questions ([report](reports/M7.3-Q4-20261222.md)).
  With every table of the project and the app, M7.4's comparison, a file by parts and 30 looks, as a chat program with tools reads them, IQ2_M with thinking answered
  49 of 64 new questions right (58 leniently), with 6 figures and 7 other things that are not so, against 55 and 2 ([report](reports/M7.3-TABLES-20261222.md)). It found
  what it was asked in most questions, in a median 3.8 s; what fails is what it adds. No request read more than 19,727 tokens, so 32,768 hold them all.
- **Next (D275), replacing where D269's later attempt starts:** after M6.2, from every table, with M6.2's loop of tool calls (D274). What it says that is not so comes
  down to the bars first, measured outside the program on new questions and then through the Engine. It does not hold up the whole assistant's candidate (D263).
- **D275's first part, 2026-12-22, not passed, nothing built:** with rules for what an answer says and a second request in which the model checks its answer against
  what it looked at and can only take words out, IQ2_M answered 53 of 64 new questions right (55 leniently) with 1 figure and 2 other things that are not so: what it
  says that is not so is down to the bars. The total (55), `several`, `repeated` and `mixed` each miss by one or two, and 3 questions went round in circles until
  the 30 looks ran out ([report](reports/M7.3-CHECK-20261222.md)). Clipper's check of each sentence on top takes out the last wrong figure and three right answers.
  An answer is shown when its check ends, a median of 7.5 s. The Engine part was not started.
- **D276's run through the Engine, 2026-12-22, not passed, nothing committed:** built inside the Engine with M6.2's loop and both checks, on 64 new questions it
  answered 43 right (48 leniently), with 7 figures and 1 other thing that are not so, against 50, 2 and 2 ([report](reports/M7.3-ENGINE-20261222.md)). The changes
  all missed through the first request's cards, and Clipper's check took out four right answers. The code is left uncommitted in the working folder; of the panel's
  mockups I chose 222 A, the list of looks, and the panel is not built.

## M6.1 · A template from a pasted list · in candidate `asistente.2` · 2026-12-21

On M7.1's tree (`7b854cb`), from sheets 197 A, 207, 208 A, 209 A and 210 (D255, D267), as Technical Architecture §38 describes. The data formats do not change. The next candidate is the whole
assistant's (D263).

- **Implemented and fixture-tested**, both clients and both catalogs:
  - a longer text pasted in the panel goes apart from the question, up to 12,000 characters, and a list becomes the draft of a template with at most 40 categories, their names valid and unique;
  - each category has the texts of the Clipper suggestion that covers it, or the model writes them, in English and Spanish, one after another; «Parar» keeps what is written, one can be written again with a few
    words of mine, and the extraction waits paused meanwhile;
  - the draft waits in the conversation, outside the templates, and survives closing Clipper; its rows unfold to be corrected, say where their texts come from and what is worth a look, and it can be changed in words;
  - «Crear plantilla» saves the marked ones in one write; it and «Descartar» have «Deshacer».
  - Tests: 30 new C# checks (`AssistantDraftTests`) and 4 new web checks; the suite passes (495, 7 for the other OS) and so do the web client's 132 checks; the Desktop's panel drawn off screen in both languages
    (`tools/ui-render --m61`). A review of the changes found seventeen issues, all fixed ([log](EXPERIMENT_LOG.md), 2026-12-21).
- **Measured** ([report](reports/M6.1-MEASUREMENT-20261221.md)): Qwen4 IQ2_M finds the 278 categories that 14 texts name and adds none, sees every list as one, and does 38 of 40 changes asked for in words. On 400 lines of two series, the definitions it
  writes publish 48 to 63 lines where the hand-written template publishes 55, and give the same category to 148 of the 152 that both publish. One bar was missed, three hidden orders that became categories, and is corrected. Qwen
  3.5 4B misses several bars, so it only writes the texts: it does not choose among Clipper's suggestions, except the ones the text calls by their name, nor change the draft in words.
- **Live-executed** with Qwen4 on a test copy of my Escape from Tarkov project, never on the project itself: a list of 24 callouts became a draft in 50 s, with a question answered in between; two changes in words; created, chosen,
  and the 62 doubtful speech clips classified again with it: published ones went from 33 to 59.
- **Not checked:** by hand; on a project of mine; on a PC at the floor; the Linux build; whether the Spanish reads well to me and whether 100 lines are in the right category, which waits for the whole assistant.
- **Limits:** the model still writes a wrong Spanish form now and then (about one category in six), which its row lets me correct; a question about a pasted list can be taken for a new template.

## M7.1 · The guide and the conversation · in candidate `asistente.2` · 2026-12-21

On M8's tree, from sheets 199, 205 B and 206 (D262, D265), as Technical Architecture §37 describes. The data formats do not change. The next candidate is the whole
assistant's (D263).

- **Implemented and fixture-tested**, both clients and both catalogs:
  - the guide inside the program, the same as the wiki's, with its search; without a language model the sections found are shown and read in the panel;
  - the assistant talks in its own words about how Clipper is used and about my projects, following what was said, in the language of the question; the answer is seen while it is written, and «Parar» keeps it;
  - under it, the guide's sections it used, unfolded in the conversation, and Clipper's figures as until now;
  - each sentence is checked before it is shown: a number Clipper did not give, a button or a page that does not exist, or something it says that it has done, is left out, and a note says so;
  - with Qwen 3.5 4B, which does not converse, M8's words over the figures and the guide's sections.
  - Tests: 23 new C# checks (`AssistantTalkTests`); the suite passes (465, 7 for the other OS) and so do the web client's 128 checks, the assistant's with the new states; the Desktop's panel drawn off
    screen in both languages (`tools/ui-render --m8`). Going over the code again I found nineteen issues, all fixed ([log](EXPERIMENT_LOG.md), 2026-12-21).
- **Measured** ([report](reports/M7.1-MEASUREMENT-20261221.md)) on 110 new conversations: Qwen4 IQ2_M is right in 38 of 40 about using Clipper and 20 of 20 about a project, and never says that it has done something.
  **It missed three bars, by one or two answers each:** two figures Clipper had not given, a «sí» to something that was not so, and four explanations that are not so where three were allowed. The first two are corrected.
- **The extra memory of 1 GB (D259) is just too little for a conversation:** with 2 GB an answer starts in 1.6 s instead of 2.5 s, and in 13 s instead of 24 s with part of the model in system memory. The default is now 2 GB (D266).
- **Live-executed** with Qwen4 on the 68,420-clip test copy: an answer in 3 to 5 s, and in 3.6 to 5.8 s while clips are classified again.
- **The actions' measurement again** (M8's 200 requests): the same results.
- **Not checked:** by hand; on a project of mine; on a PC at the floor; the Linux build; an imported model, which converses without having been measured.
- **Limits:** a wrong explanation made of right words passes, and so does a right number said of the wrong thing when no character is named. What the guide does not say, it does not know.

## The assistant answers in my language · in candidate `asistente.2` · 2026-12-21

After `m8` (D262), in both clients: a question is answered in the language it is written in, Spanish or English, with its cards, buttons and figures, whatever the
interface's; «¿me hablas en español?» is answered by Clipper itself and kept for the conversation; and the panel closes with «×». Fixture-tested: 39 checks of
the assistant's own, the suite (442, 7 for the other OS), the web client's 128 checks and the Desktop's renders. The language is told right in the 244 requests
of the measurement, whose instructions for the model do not change. Not tried by hand. The next candidate is the whole assistant's (D263).

## M8 with M7.2 · The assistant's first part · candidate `m8`, open · 2026-12-21

On M5's tree (`efee4df`) with the playhead's correction below, from sheets 194–200 and 203–204 (D255, D256, D261), as Technical Architecture §36
describes. The data formats do not change (project schema 12, application schema 7), so `m5` opens the same projects. Candidate
`artifacts/candidates/m8` and `m8-linux.tar.gz`, built 2026-12-21.

- **Implemented and fixture-tested**, both clients and both catalogs:
  - the panel on the right of every page: its tab and Ctrl + J, its width with the mouse, remembered, and over the page in a narrow window;
  - questions about a project or all of Clipper, with the figures Clipper counts and links to where they come from;
  - 47 actions: one on its card, several as a plan with a mark for each, clips listed with ▶ and their mark, «Deshacer» and «Parar», and what deletes always
    alone on its card;
  - the permission: «Desactivado», «Preguntar cada vez» and «Revisión automática», with what each model may do;
  - a turn in front of the language model, so a question goes between the extraction's requests, and the model a question loads leaves ten minutes after the last
    one or when the panel closes.
  - Tests: 37 new C# checks (`AssistantTests`) and 6 new web checks; the suite passes (440, 7 for the other OS) and so do the web client's 128 checks; the
    Desktop's panel drawn off screen in both languages and used against a real Host with a fake model (`tools/ui-render --m8`). Going over the code
    again I found fourteen issues, all fixed ([log](EXPERIMENT_LOG.md), 2026-12-21).
- **Measured** ([report](reports/M8-MEASUREMENT-20261221.md)): 200 requests in two languages. Qwen4 IQ2_M passes every bar (87 of 88 actions, 27 of 28 deletions, nothing done
  or proposed that was not asked); Qwen 3.5 4B does not, so it only answers.
- **Live-executed** on the 68,420-clip test copy with Qwen4, never on a project of mine: answers in 1.1–2.7 s with part of the model in system memory, 1.7–5.1 s while
  clips are classified again, a plan done and undone, the memory free 0.35 s after the panel closes.
- **The candidate itself:** the suite passes on its build (440). Its own Host, with Qwen4 and a copy of my Mandalorian project, answered in 0.4 to 0.5 s with the
  model whole on the card (9 s the first time, with the load), named a category the project does not have instead of taking another, did and undid a plan of two
  actions, left the deletion of the project waiting on its card, and freed the memory 0.5 s after the panel closed.
- **Tried:** opened on my «Rick and Mory» project; it answered in English to my Spanish and took «¿me hablas en español?» for a question about how Clipper is used.
  I want it to talk as in a chat, knowing how Clipper works (D262), which M7.1 brings. M8 stays open until I try the whole assistant in one candidate (D263).
- **Not checked:** its actions on a project of mine; a question during a real
  extraction, not a reclassification; the sound of ▶ on a card; the Linux build on the Kubuntu PC; a smaller card.
- **Limits:** the words are the model's and can miss, the figures are not; asked about somebody who is not in the project, it says that it cannot help. In `m8` it cannot
  explain how Clipper is used, which M7.1 brings, write a template, which M6.1 brings, or use the internet (M6.2), and says so.

## The playhead goes with a trimmed edge · in candidate `m8` · 2026-12-21

A correction after `m5`, in both clients (Technical Architecture §13, [log](EXPERIMENT_LOG.md)): trimming a clip in the Library takes the
playhead along, «Escuchar» plays from where it is drawn, an end moved while the clip sounds stops it there, and the Desktop's clock follows.
Fixture-tested; not tried by hand. Candidate `m8` carries it.

## M5 · Duplicating a project · done (D260), candidate `m5` · 2026-12-21

On M4's tree (`m4`), from screens 185 A and 186 A of its
[mockups](../design/m5-duplicate-project-20261221/README.md) (D253), as Technical Architecture §35 describes. The data formats do not
change (project schema 12, application schema 7), so `m4` opens a copy as any other project. Candidate `artifacts/candidates/m5` and
`m5-linux.tar.gz`, built 2026-12-21; it carries M1 to M4 and «Memoria extra» (D259).

- **Implemented and fixture-tested**, both clients and both catalogs:
  - «Duplicar…» in the project row's «⋯» menu and right click, and in the open project's «⋯»: the copy's name and one mark per part
    (sources, project settings, confirmed voices, and the Library's clips, off at first), with what each holds and the disk it takes;
  - the copy's progress with «Cancelar», and what it has at the end, with «Abrir la copia»;
  - the original goes on working while it is copied; a copy cancelled, failed or cut short leaves nothing in the library;
  - on one drive both projects share the audio copies' files on disk, and deleting either leaves the other's.
  - Tests: 17 new C# checks (`DuplicateTests`) and 4 new web checks; the suite passes (403, 7 for the other OS) and so do the web client's
    122 checks, with «Memoria extra» (D259) in the same tree; the Desktop's screens rendered off screen in both languages with no
    problems (`tools/ui-render --m5`). Going over the change again I found thirteen issues, all
    fixed ([log](EXPERIMENT_LOG.md), 2026-12-21).
- **Live-executed** on test copies of my projects, never on the projects themselves (`--live-duplicate`): the Futurama copy (158 episodes,
  64 h, 8.5 GB of audio, 6,842 clips) duplicated in 0.7–0.8 s with 144 MB more on disk, or in 4–6 s with 2 GB with its clips; the enlarged
  one of M2 (1,580 files, 68,420 clips, a 1.2 GB database) in about 5 s with 1.2 GB. Meanwhile no call to Clipper waited more than 22 ms.
  Every phrase is recognized as in the original, and the original stays the same file by file.
- **The candidate itself:** the suite passes on its build (403), its own Host duplicated a test copy with and without clips, and the related web
  checks pass against its own page.
- **Tried:** `m5` is right to me as it is (D260).
- **Limit:** «Usado» and each project's size count the shared audio in both projects.
- **Not checked:** a drive that cannot share files other than through a test switch; a full disk on Linux; the
  Linux build.

## M1 · «Memoria extra» in Modelos (D259) · in candidate `m5` · 2026-12-21

On M5's tree, from a [measurement](EXPERIMENT_LOG.md) of llama-server's prompt cache and screen 202 A of its
[mockups](../design/m1-prompt-cache-20261221/README.md), as Technical Architecture §8 describes. Candidate `m5` carries it; `m4` does not.

- **Implemented and fixture-tested**, both clients and both catalogs: 1 GB for every model instead of llama-server's 8; nothing, 1, 2, 4 or
  8 GB to choose from in the active model's strip; a loaded model keeps its own until its next load. The suite passes (403, 7 for the other
  OS), and so do the web client's 122 checks and the Desktop's Modelos off screen.
- **Live-executed:** the values, in the measurement; the real 4B loaded by Clipper's Engine with 1 GB, 4 GB and nothing, each reaching
  llama-server, and a change while it was loaded waiting for the next load.
- **Not checked:** tried by hand in either client; a card with 8 GB; Linux; the Compositor and a chat with 1 GB.

## M4 · The Library's grid and project covers · done (D258), candidate `m4` · 2026-12-21

On M3's tree (`vol1`), from screens 182 B, 183 A and 184 A of its
[mockups](../design/m4-library-covers-20261221/README.md) (D254), as Technical Architecture §34 describes. Candidate
`artifacts/candidates/m4` and `m4-linux.tar.gz`, built 2026-12-21; it carries M1, M2 and M3, and its data formats are `vol1`'s (project
schema 12, application schema 7), so either opens the same projects: `vol1` shows initials where `m4` shows a cover.

- **Implemented and fixture-tested**, both clients and both catalogs:
  - «Publicados por categoría» under the Library's editor: what a `.cvo` would hold of each active category, for the character filter; a
    click filters the Library by the category;
  - «Guardar cambios», «Aprobar y siguiente», «Saltar» and «Rechazar» just below Personaje and Categoría, in sight at 1600 × 900;
  - a project's cover: «Editar portada» with an image chosen, dropped or pasted, framed and zoomed, and removed; seen in Proyectos, in the
    project and in Exportación, and carried by each `.cvo`;
  - Tests: 5 new C# checks (`CoverTests`); the suite passes (385, 7 for the other OS) and so do the web client's 116 checks (4 new); the
    Desktop's screens rendered off screen with no problems (`tools/ui-render --m4`). Going over the change again I found eleven issues, all
    fixed and checked again ([log](EXPERIMENT_LOG.md), 2026-12-21).
- **Low windows:** under some 900 pixels of height the editor's decision needs scrolling, because the grid keeps its title and two rows.
- **Live-executed:** the `.cvo` of a copy of my Mandalorian project (72 clips), with a cover, accepted by the installed Overlay's own import
  code: container, manifest, Profile, the cover's bytes up to its image decoder, and every Opus file.
- **Tried:** `m4` is right to me as it is (D258).
- **Not checked:** a `.cvo` with its cover imported by hand in Overlay; a photo from a phone or an image pasted from a browser in the
  Desktop; the Linux candidate on the Kubuntu PC.

## M3 · One loudness for the clips · done (D252), candidate `vol1` · 2026-12-21

On M2's candidate tree (`m2.1`), from the [measurement](reports/M3-LOUDNESS-20261221.md) and screen 180 A of its
[mockups](../design/m3-clip-loudness-20261221/README.md) (D251), as Technical Architecture §33 describes. Candidate
`artifacts/candidates/vol1` and `vol1-linux.tar.gz`, built 2026-12-21 with the suite passing inside the build; it carries M1 and M2, and
its data formats are 1.2.0-rc.1's (project schema 12, application schema 7), so either opens the same projects.

- **Implemented and fixture-tested**, both clients and both catalogs:
  - «Igualar el volumen de los clips» in Ajustes → Procesado, on by default, and each project's choice in «Ajustes del proyecto»;
  - every clip heard levelled in the Library (its own audio, context audio with its gain, the Compositor's preview) and the detail's
    chip «Volumen igualado · +21 dB»; the masters never change;
  - every export written levelled (audio folders, WAV 48 kHz no longer a copy while levelled, the `.cvo`), each file written again when
    the setting changes, names and numbers kept;
  - Tests: 5 new C# checks (`LevelTests`); four inherited export checks adapted to levelling being on by default; the suite passes (380,
    7 for the other OS) and the web client's 112 checks pass; the Desktop's three screens rendered off screen with no problems
    (`tools/ui-render --m3`). Going over the change again I found five issues (context audio past −1 dBFS, the web chip not read again,
    an export's measuring not cancellable, rounding, memory), all fixed and checked again ([log](EXPERIMENT_LOG.md), 2026-12-21).
- **Listened to:** `vol1` sounds right to me (D252).
- **Not checked:** a levelled `.cvo` in Overlay, and whether −20 LUFS sits well beside Overlay's other sounds; the Linux candidate on the
  Kubuntu PC.

## M2 · Large projects · candidate `m2.1` · 2026-12-18

On M1's candidate (`a07c40a`, D248), from the [audit](reports/M2-AUDIT-20261217.md) and screens 176 D, 177 A, 178 B and 179 A with B
(D249), as Technical Architecture §32 describes. Candidate `artifacts/candidates/m2.1` and `m2.1-linux.tar.gz`; it carries M1.

- **`m2.1`, after my first look at `m2` (D250):** in Voces the characters come first and «Por confirmar» below them, in both clients;
  a project of many sources asked dozens of single-voice questions above my characters.
- **Implemented and fixture-tested**, both clients and both catalogs:
  - recognition with the plain loop's answers to the last digit: the «No es de la lista» fingerprints compared four phrases at a time
    with SIMD and checked again in double precision, in parallel, each file read and matched once, the meter's earlier recognition only
    when it is read;
  - the characters' inventories by phrase, so a decision or a prepared file cuts only what is new;
  - the Library read since a revision after a change, merged in linear time by both clients; the Desktop's table with one Reset when much
    changed; the web client draws only the rows in view;
  - Fuentes: a folder of more than 200 files opens folded and its list is virtualized;
  - a folder of more than 1,000 audio and video files, or one of Clipper's library, is refused, counted first in «Añadir fuente»;
  - one «Pausar» in the project banner for the sources' work and the extraction;
  - Proyectos' «⋯» menu, right click and bin; a project deleted from inside is closed first.
  - Tests: 7 new C# checks (`LargeProjectTests`); the suite (375, 7 for the other OS) and the web client's 112 Playwright checks (16 new)
    pass; the Desktop's new screens were rendered off screen (`tools/ui-render --m2`).
- **Live-executed** on the 70,000-clip copy, made right first ([log](EXPERIMENT_LOG.md), 2026-12-18): the first read after opening went
  from 332 s to 4.8–4.9 s, a decision takes 0.33–0.60 s, the Desktop's reads after it 0.75–1.1 s, and a trivial call waits at most 0.65 s
  while the Library is read. Recognition on copies of Futurama and «Rick and Mory» is unchanged phrase by phrase.
- **Not checked:** my check of `m2.1` in both clients; the tester's project on the tester's PC; the Linux candidate; a watched folder that
  grows past 1,000 files after it was added (not limited).

## 1.1.0 · 2026-12-13 · published

N2 «Phrase composer» and the corrections after it (D211–D243), tag `v1.1.0` on `0655a06`. The signed setup (built from `ed78b85`,
whose program is the same; only a web check changed after it) and the Linux package from Actions are on the release page, each equal
to its `.sha256` after download, the setup's signature valid. CI passed on both systems once it made the voices checks' moment video
itself (no video goes into the public history) and the Library check waited for the read a join and its undo cause. The wiki is
published with a Compositor page and its screens and animations taken again with whole windows (`tools/wiki/Build-WikiImages.ps1`).
The CrossVoice website still offers 1.0.1: its `clipper.json` and Clipper's changes there follow, in the CrossVoice repository.

## Corrections after N2 · 2026-12-13 · done (D243)

From my use of `n2.25` on my real projects: a Compositor request I can pause, resume and cancel from the project banner, and never
beside an extraction (D238); a piece's edges that move in freely (D239); «dudoso» instead of «pendiente», with the doubtful real
clips in «Cobertura» (D240); the language model's reasons kept with each clip (project schema 12) and the Library filtered by reason
(D241); the Compositor's loose words by kind, tagged by the local model (D242, 171 A with colours). Candidate `n2.27`: the suite
(363) and the 83 Playwright checks pass; I used it on «Rick and Mory» and saw the words by kind in the Desktop. My project databases
were backed up in `.local/backup-before-n2.26-real-20261213` before `n2.26` migrated them. Not checked: the Linux candidate; the
Desktop's banner and reason filter only in my own use.

## 1.0.1 · 2026-12-10 · published

N1, the cuBLAS fix and the Visual C++ runtime (D210), tag `v1.0.1` on `45b50a3`. The signed setup and the Linux package are on the
release page, each equal to its `.sha256` after download ([log](EXPERIMENT_LOG.md)). The CrossVoice website offers it since
website24 (D204), and the wiki is published with N1's pages and screenshots (D207). On the Kubuntu PC, a candidate of the same
commit passed the suite and the web client's checks, N1's first start among them, and the published package installed over the
earlier one and started. On the PC where the cuBLAS failure appeared, 1.0.1 extracts: its user told me it works now.

## Fix · cuBLAS on PCs without the CUDA Toolkit · 2026-12-10

1.0.0 fails the first extraction on a Windows PC without the CUDA Toolkit («cublas64_12.dll is not found»): language detection
opened Whisper before torch had loaded its CUDA libraries. Fixed in the inference script, and the engine's process on Windows no
longer sees a Toolkit on the PC, so my own runs match everyone else's ([log](EXPERIMENT_LOG.md)). **Fixture-tested** and reproduced
with the real engine outside the Host; it reaches users with the next release.

A [DLL audit](reports/DLL-AUDIT-20261210.md) on both systems found one more dependency on something a PC may lack: the Windows engine
needs the Visual C++ runtime, which Windows does not include. The program now carries it and places it next to the engine (D210).
Linux depends on nothing beyond `install.sh`'s prerequisites. **Fixture-tested**; the placed runtime is the one the engine loads, and
every operation runs with it. Not tried: a Windows PC without the Redistributable, and a whole extraction with the candidate
`vcruntime`.

## Slice N2 · Phrase composer · done 2026-12-12 with `n2.24` (D211–D236)

Opened from 1.0.1 (`7acf473`) with the [audit](reports/N2-AUDIT-20261210.md) and the
[mockups](../design/n2-phrase-composer-20261210/README.md); built from `2aa25ce` as designed in Technical Architecture §31.

- **Implemented and fixture-tested**, both clients and both catalogs: the global «Composición automática» (off) with its project
  override; each character's inventory from every phrase in a sure voice, cut between pauses found in the audio's peaks, takes cleanest
  first (D214); the automatic pass after extraction with GBNF-limited proposals, the montage and pending composed clips in their own
  table (project schema 10); Extracción's row, tile and box (155 A); the Library's «Compuestas» filter, composed detail with its pieces,
  takes and «Limpieza», the category dropdown (156 A, 159 B) and «Cobertura» (156 B); the Compositor with proposals, the editor and
  «Recambios» (157 C, 158 A); the notice when the setting is turned on (160, D213); exports marked (`_compuesta`, `composed` and its
  pieces in the catalog, the `.cvo` variant). Tests: 14 new C# tests (`ComposerTests`), the suite and 71 Playwright checks
  (a new composer spec in Spanish and English) pass; a second reading of the Engine found 12 issues and one of both clients 13 more, all fixed.
- **Live-executed** ([log](EXPERIMENT_LOG.md)): the grammar and prompt with the real llama-server; and the whole pass on a copy of my
  Mandalorian project with the real store: 42 of 42 lines for Mando in 64 s, montaged and cleaned, three exported with their marks. Those
  test exports went by mistake to my real export folder; I left them there.
- **My first look at `n2`** found pieces with their words and no voice, and pieces that said something else (a word faster-whisper
  places badly, a consonant's closure taken for a pause); a piece now needs a 120 ms pause at each edge and voice between them that
  fits its words' length, a number is never a piece, and a proposed line has two to four different runs (candidate `n2.3`,
  [log](EXPERIMENT_LOG.md)); Mando's cuttable runs went from 6,366 to 1,626, and the lines are more coherent but repeat few fragments.
- **The forced aligner (D216), measured:** MMS_FA and wav2vec2 English end words a little better than Whisper but start a word after a
  pause 200–350 ms late; it does not hold, so it is not used ([log](EXPERIMENT_LOG.md)). Candidate `n2.4` also has D215 (a composed line up
  to 10 minutes, long lines for a request, at most one single word per line in the pass).
- **On the check copy with Qwen4-35B-A3B** (`n2.4`): 42 of 42 lines in 31 s, clearly better than the 4B («Hand it over, or I'll drop
  you both where you stand.», «Wherever I go, he goes, this is the way.») but some near repeats within a category. Rejecting a line did
  not compose a replacement while the inventory stayed the same; now it does, near repeats are left out, and «Volver a componer»
  starts the pass's lines over without extracting again (D217). Up to 100 lines per category while new ones come, and the lines «Volver a componer» removes never come back (D218). Then D219 from my listening: endings kept, a piece ending only at a 200 ms pause, every line checked against its category, «Frases por categoría», «Ver el modelo» and edges by hand. Candidate `n2.8`: the suite (324) and the 71 Playwright checks pass. Then D220 from my check of `n2.8`: the lines per category in use said in Extracción and the setting disabled while composition is off, «En pausa» on the composed row, composed counts without a target, a Compositor request that plans each line as a free idea first (lines up to 12 pieces, cut where they start repeating, no piece inside another, a new seed each time), and a piece's edges dragged on its waveform as in the Library's editor (162 C), each piece carrying its words back. Candidate `n2.9`: the suite (324) and the 71 Playwright checks pass; my acceptance of the Compositor waits for a joke that makes me laugh. Then from my check of `n2.9`: the model reviews a request's lines (0–10, at least 6 to be proposed), unsure words (under 0.5) stay out of runs, and the «Bordes» panel keeps its view, fits its segment and shows the playhead. Four models compared on my check copy: the material, not the model, limits jokes. Candidate `n2.10`, for my real data (backed up first in `.local/backup-before-n2.10-real-20261211`): the suite (324) and the 71 Playwright checks pass. Then D221: the time left is back with composition on and becomes «Tiempo total» (time worked, without pauses) when the queue is done, «10 más» also at the end of the samples, and the moment's video on the right of Voces (163 A). Candidate `n2.11`. Then D222: each piece cleaned on its own and brought to one loudness (a last piece was erased when the whole line was cleaned), the Compositor proposing as many lines as Ajustes says with the best shown anyway when none passes the review, a request's words pointing at their fragments, published clips counting as sure voice in the inventory, the time worked beside the time left, and the moment's video following the list. Candidate `n2.12`. Then D223: the moment's other phrases listed under the video, each answerable (164 A). Candidate `n2.13`. Then D224: Voces shows one sample or suggestion at a time (165 B2), the moment's video beside one time-ordered list of the moment's phrases where the card's phrase is a highlighted row, answers never change the card and «Confirmar y siguiente» moves on. Candidate `n2.14`. Then from my use of it: an answer to another phrase of the moment stays marked at the first click (a reload begun before it was saved no longer takes it back), and the prepared moment shows its first frame instead of black. Candidate `n2.15`. Then D225: «Volver a componer» asks «De quién», every character or one. Candidate `n2.16`. Then D226 (re-extracting the whole Library for one character) in `n2.17`, and D227 (the time left from this PC's own pace, the time worked reset on re-extraction, «En cola» on the composed row while files are queued). Candidate `n2.18`. Then D228: the «Clips publicados» tile lists each character's published clips (166 A), and «Cobertura» has a row per category and a column per character (167 A). Candidate `n2.19`. Then from my use of it: ▶ on a clip in «Cobertura» selects it, the waveform under the list follows and shows a playhead (Desktop), and a composed line's detail waveform shows a playhead (web); after «Volver a extraer toda la Biblioteca» the web no longer shows the previous run as finished. Candidate `n2.20`. Then D229: the Compositor shows the model's live console while a request runs (168 A). Candidate `n2.21`. Then D230 (one «sure voice» for the inventory and the Library; the voices meter says «estable»), D231 (the Library at Futurama's scale: answers carry only the clips that changed, one Library read in one pass; approve went from 13.6 s to 0.06 s on my copy), D232 (the grounded Compositor for requests, the context chosen from the card) and the cut-rule study (measured, not yet in the product). Candidate `n2.22`. Then D233 (the Compositor's inventory shows only what can be montaged, 169 A, with «Usar» on a missing word), a suggestion in Voces answerable as any character, the moment's window on whole phrases, D234 (two characters of one actor told apart inside the voices' training, no interface change: on a copy of my Rick and Morty project 4,465 doubtful phrases became Rick or Morty, 97.7 % of held-out answers decided with 1 wrong) and D235 (files gone from a watched folder: a filter, keep, exclude or remove, 170 C). Candidate `n2.24`: the suite (360) and the 81 Playwright checks pass. **N2 is done (D236).** After it, D237 amends D234 from my use of `n2.24` on Rick and Morty, where the doubts grew as I kept confirming: a «No» on a character's suggestion counts against that character only, and the classifier decides from a fixed 0.80. On a copy of that project with my 320 answers, Rick decides 79.4 % and Morty 64.2 % (70.9 % and 50.4 % on `n2.24`). Candidate `n2.25`: the suite (361) and the 81 Playwright checks pass. Not checked: the Linux candidate; the cut rule (e) «fin de frase» waits for my listening; D234 and D235 were measured on copies and fixtures, and their first use is on my real projects.
- **D226, candidate pending:** «Volver a extraer toda la Biblioteca…» asks «De quién», every character or one; for one, only his
  part of each extracted file is extracted again through the queue, his automatic clips replaced and everything else kept.
  Fixture-tested (Engine, Host and Playwright, both clients and catalogs); not yet run on my Futurama project.
- **Not checked:** how the lines sound and whether they are worth keeping (my listening), the Compositor live, an import in Overlay of
  a `.cvo` with composed clips. Copies of my project databases before the
  candidate (it migrates them to schema 10, which 1.0.1 refuses) are in `.local/backup-before-n2-20261211`.

- **Measured** on the S1 fixtures (`research/n2-phrase-composer/word_times.py`, no project data): faster-whisper's word edges are
  100–200 ms off at known boundaries (ends early, starts late inside speech), so single words cannot be cut at its times; pieces whose
  edges fall on a real pause can.
- **Chosen (D212):** an automatic pass after extraction writes pending composed lines for every character and active category into the
  Library, always marked; the composer tab asks the local model; screens 155 A, 156 A and B, 157 C (no category in the request; it is chosen on publishing). Video from a composition is N3.

## Slice N1 · Categories before Projects · 2026-12-10 · done (D209)

Opened from 1.0.0 with W1 done (`8dc5e79`), with the [audit](reports/N1-AUDIT-20261210.md), the
[mockups](../design/n1-categories-first-20261210/README.md) and the choices of D208. A project starts from a template, so the app now
leads to the categories first, in the Desktop and in the web client:

- **Built:** the side menu reads Categorías, Proyectos, Modelos, Exportación, Ajustes; the first start has a third step, «Qué buscar»
  (132 B), with the templates as the create dialog's cards and the suggested one chosen, and «Continuar» opens Categories with the
  chosen template; while there is no project, Categories shows «Empieza por aquí.» with «Crear el primer proyecto» (131 A), which
  opens Projects with that template chosen; the empty Projects page says a project starts from a template of Categorías and links
  to them (133 A). Every later start still opens Projects. The template cards show what each built-in template is for, also in the
  create dialog and in «Cambiar plantilla». 14 new or changed keys in both catalogs; the web client's catalogs generated again.
- **Fixture-tested:** the .NET suite, 305 passed and 0 failed (7 for the other OS); the web client's Playwright checks, 67 passed, with
  the first start following step 3 to Categories, the strip to Projects with the template chosen and the empty page's link back,
  and the menu order; `tools/ui-render --n1` drives the Desktop's real view models through the same path off screen, in Spanish
  and English, with no problems.
- **Guide:** «First start» and «Your first project» in `docs/wiki/`, both languages, describe the third step, the strip and the link.
  After closing N1 I rendered the guide's 20 screenshots and 7 animations per language again with the new menu, off screen with
  `tools/ui-render` in a neutral folder, and added step 3's screen to the first-start pages.

**Done (D209).** I followed the new order from a first start with the candidate `n1` on Windows, with a throwaway data folder. Not
checked: the candidate on Linux. The release and the wiki's publication come with the next release.

## Slice W1 · GitHub wiki · 2026-12-10 · done (D207)

Opened after 1.0.0 with the [audit](reports/W1-AUDIT-20261210.md) and the choices of D206. The user's guide is in `docs/wiki/`: 13
pages, each in English and Spanish (26 pages and the sidebar), from the Product Design, the Technical Architecture, the installer and
Linux package texts and the interface catalogs, with 21 real screens per language rendered off-screen by `tools/ui-render` (its demo
project, a neutral temporary folder so no path of my PC shows, reduced to 1280 px). Checked: every link and image resolves, no
private names, the semantic check finds nothing. The «Report on GitHub» window is left out of the screenshots because it shows the PC
it runs on.

After reading it I moved «Categories and templates» before the first project (the app follows in N1) and added a visual
demonstration: the home pages and every section page now open with a short GIF of the same real screens in sequence, one caption
per step in the page's language (7 GIFs per language, 150–300 KB each).

**Published:** the wiki repository (`CrossVoiceClipper.wiki.git`), committed as me and scanned clean before each push.
**Done (D207).** I read the published wiki; the README links to it.

## Slice S11.5 · Website section and Overlay's link · 2026-12-10 · done (D205)

Opened from 1.0.0 (`e9abf38`) with the [audit](reports/S11.5-AUDIT-20261210.md), the choices of D204 and the
[mockups](../design/s11.5-website-20261210/README.md) (125 B, 126 A). Made in the CrossVoice Overlay repository (D51), as its task
C6-CLIPPERWEB01, touching only its website folder, the task's merge script and its record:

- **Built:** Clipper's page `/clipper/` with the 1.0.0 downloads from `clipper.json`, the Home strip, «Clipper» in the header and
  «CrossVoice Clipper» in the footer, Clipper's styles, its icon and a Library capture rendered off-screen by `tools/ui-render --s7`
  from 1.0.0; 32 new keys in the website's 30 languages (English and Spanish written by me, 28 AI-translated, marked ai-reviewed).
- **Checked:** the website builds all 30 languages (559 keys, none missing or unused); the page and the strip seen in Spanish, Arabic
  and German at 1600 and 1280 px, and at 375 px without horizontal overflow; the page's three GitHub links answer.
- **Published:** Overlay commit `ee6277776`; the website release website23 (prepared, tested and sealed offline in Overlay's own
  deployment tooling, then one run, PASS) serves the page at `https://over9th.com/crossvoice/clipper/` since 2026-12-10, with the
  1.0.0 links; the rest of the site is website22's apart from the header and footer link. The capture keeps the demo project's
  character names from a TV series, as Clipper users name their own projects.
- **Overlay's link** inside the application goes into Overlay's next installer, as an Overlay task (D204).

**Done (D205).** I checked the published page.

## Slice S11.6 · First-version acceptance · 2026-12-10 · done (D203)

Built on S11.4b (D200, version 0.24.0), with the [audit](reports/S11.6-AUDIT-20261210.md) and its choices (D202): the GPU
measurements and the tools' hosting after the first version, no clean-PC or 24.04-desktop check.

**Release path:** `Directory.Build.props` carries `1.0.0`; the tag gives the pre-release suffix. The setup's version resource takes
numbers only, so `clipper.iss` gives it `1.0.0` for `1.0.0-rc.1`. Two test fixes before the tag: an acquisition check that raced the
job's last step on the Linux runner, and the version notice's fake release, now 9.0.0. The tag `v1.0.0-rc.1` on `3e8af41` made the
release draft with the Linux package (Actions, 8 min 29 s); I built and signed the Windows setup here with my Certum certificate
(`Build-Release.ps1 -Sign real`: 12 PE files, the uninstaller and the setup, timestamped) and published rc.1 as a pre-release. The
downloaded assets match their `.sha256` files, and the downloaded setup is the one I signed.

**Acceptance, from the installed release:**

- **Windows:** installed from the release page over my earlier install; SmartScreen showed my name as the publisher. Installing again
  with Clipper open showed «CrossVoice Clipper is open. It will be closed to continue…» and closed it. My five projects and the
  library were untouched.
- **Overlay first:** a `.cvo` exported from my Mandalorian project imports in Overlay and sounds right.
- **A1, local source:** a new project from four folders of Mandalorian, 25 files, 170 clips exported; imported and listened to in Overlay.
- **A2, link:** a new project from a YouTube link, 144 clips (39 published), 39 exported; imported and listened to in Overlay. The first
  link I tried is age-restricted and gets the general «not available» message; a message of its own comes after 1.0.0 (D203).
- **A3, Kubuntu PC:** updated from 0.22.0 with the release's `install.sh`; a new project from a link, 9 clips exported, the `.cvo` copied
  to Windows, imported and listened to in Overlay.
- Overlay 1.0.0's own import code (`research/s8-exports/OverlayImportCheck`) accepts the four `.cvo` files; the longest clip is 7.15 s.
- No warning or error in the diagnostics of either PC during the acceptance.

**Not checked:** a silent update while the Desktop is open, a clean PC without .NET, a 24.04 desktop, and the GPU limits of D202.
The version notice cannot find a release while only pre-releases exist (`update.check_failed` 404, expected); 1.0.0 is the first
release it can read.

**Done (D203).** 1.0.0 is tagged on the commit that closes S11.6, from the same code as rc.1.

**1.0.0 (2026-12-10):** tagged `v1.0.0` on `b8015aa`; the release draft carried the Linux package, and I signed the Windows setup here
from the same commit (59,856,368 bytes, SHA-256 `820799c9…62a9906`, timestamped). I published it as the latest release: both
downloaded assets match their `.sha256` files, and the update check now reads 1.0.0. Both of my PCs keep rc.1, the same code.

## Slice S11.4b · Report on GitHub · 2026-12-10 · done (D200)

Built on S11.4 (D196, commit `1cbc49b`, version 0.23.0), with the [audit](reports/S11.4b-AUDIT-20261209.md). With the code public,
Clipper stops sending error reports: «Enviar informe» becomes «Informar en GitHub», which copies the diagnostics with names and paths
replaced and opens a new issue; nothing of the former report server stays in the code, tests, tools or documents (D197); the public
repository starts again from one commit (D198). From the [mockups](../design/s11.4b-github-20261209/README.md) I kept 121 B and sheet
122 (D199).

**Built:** version 0.24.0, design in Technical Architecture §30:

- **Removed:** the sending (its wire, address, settings and environment override), `POST /api/reports/send` and `GET /api/reports/sent`,
  the drafts, the list of sent reports, the report error codes and `report.sent`, the Desktop's report form, privacy notice and sent
  reports windows, the web client's report form, their texts in both catalogs, and their tests and fixture services. The two contract
  documents of S10 and its form mockups (102, 104) are deleted, and the other documents no longer describe the server. A value of the
  old sent list already stored on my PC is left alone, unread.
- **«Informar en GitHub» (121 B):** the diagnostics window's and «Incidencias»' button opens a window (a dialog in the browser) with the
  exact English text that is copied: the PC facts and the errors and warnings of the last 7 days in one fenced code block, with the
  newest events that fit in 60,000 characters. «Copiar» and «Copiar y abrir GitHub», which opens
  `crossvoice/CrossVoiceClipper`'s new issue form; a refused clipboard selects the text and does not open GitHub.
- **The issue form:** `.github/ISSUE_TEMPLATE/bug_report.yml`, with blank issues kept for suggestions.
- **Network:** besides model and tool downloads, only the anonymous release check.

**Tests:** suite 312 (305 passed, 7 skipped for the other OS, none failed; the sending's tests replaced by the exact copied text, the
60,000-character cut and the fence, and the Host keeping only the preview route). Playwright with Firefox 67 of 67 (the new check of
121 B in Spanish and English: the replaced words, the tool's text left out, «Copiar», «Copiar y abrir GitHub», a refused clipboard);
Chromium is not installed on this PC, so the clipboard's exact text is checked only by CI. Candidate `artifacts/candidates/s11.4b`
(0.24.0) and `s11.4b-linux.tar.gz`. Fixed before closing: the C# and web texts differed for an empty card name and in the trailing
characters they trim, and the line before each event was not counted in the 60,000.

**My check (2026-12-10):** «Informar en GitHub» in the candidate with my data: the copied text holds none of my names or paths, and
«Copiar» and «Copiar y abrir GitHub» work. **Done (D200).**

**Publication (2026-12-10):** I deleted the GitHub repository and created it again; it was first published from one commit (D198),
then with the whole history rewritten: 38 commits with their dates, the documents entering with S11.4b, and the scan of every version
of every file and message with zero findings (D201). The history as published before stays only on this PC.

## Slice S11.4 · Public repository and CI · 2026-12-09 · done (D196)

Built on S11.3 (D188, commit `65efdfb`, version 0.22.0), with the [audit](reports/S11.4-AUDIT-20261209.md): a scan of every
version of every file found my Gmail address as the author of all 31 commits, my Windows user name in 16 files' paths, the
Kubuntu PC's user and LAN address, and, as pixels, local paths in 12 real-app captures; never a token or a forbidden path.
Decisions: releases signed with my Certum certificate, locally (D189); `CrossVoice/CrossVoiceClipper` (D190); release drafts by Actions
with the Linux package, the signed Windows setup added from this PC (D191); `1.0.0-rc.N`, then 1.0.0 (D192); the public repository authored as
`Mateo <crossvoice@over9th.com>`, `docs/` and `research/` added in their current form in one commit, local scripts
never published (D193); this folder adopts the public history at the push (D194); all of it for every later push (D195).

**Built:** version 0.23.0. Design in Technical Architecture §29 (version 0.54).

- `UpdateCheck.RepositoryLatest` reads `CrossVoice/CrossVoiceClipper`'s latest release; NOTICE names the author and the address.
- `tools/release/Sign-Files.ps1` (one signtool call, real by thumbprint with Certum's timestamp, or test with a throwaway PFX from
  `New-TestCertificate.ps1`); `Build-Release.ps1 -Sign real|test` signs the program's unsigned PE files, the uninstaller and the setup;
  `-OutputRoot` relative now works (Inno Setup read it from `clipper.iss`'s folder).
- `.github/workflows/ci.yml` (Windows and Linux: build, suite, web build, Playwright) and `release.yml` (a draft with the Linux package
  on a `v*` tag); `tools/publish/check_workflows.py` checks them locally.
- `tools/publish/scan_history.py`, the scan of every version (`--ref` for what will be pushed); its private patterns live in
  `.local/publish/private-patterns.json`.
- The README for the public; code comments tidied (67 lines, comments only).
- Outside Git, in `.local/publish`: local scripts rewrite the history (fast-export without data, cleaned blobs, excluded paths dropped,
  the public author with the original dates, fast-import, then the old objects pruned) and build the public copy,
  `%USERPROFILE%\CrossVoiceClipper-public`.

**Tests:** suite 308 passed, 0 failed, 7 skipped (315 total) in Release; Playwright 67 of 67 with Firefox and the Release test
program on an idle PC (two earlier runs on a loaded PC gave 58 and 61 of 67, timing failures that changed from run to run). Signed test
builds, with the test certificate and with the real one, and `Test-Installer.ps1`: 56 of 56 each. `check_workflows.py`: 0 problems.

**Real signing** with the Certum certificate, with SimplySign logged in: `Build-Release.ps1 -TestBuild -Sign real` signed the program's
12 unsigned PE files, the uninstaller and the setup (`CrossVoiceClipperTest-0.23.0-windows-x64-setup.exe`, SHA-256
`aec49d9ee3719937bcc8970fe601d0b686f71e70de6c71761b9442837f8874cf`), all `Valid` with Certum's 2026 timestamp; `Test-Installer.ps1` 56 of
56 on it. SmartScreen on a downloaded copy is not checked.

**Published on 2026-12-09:** the repository `crossvoice/CrossVoiceClipper` (GitHub ignores case in owner names, so `RepositoryLatest`
reaches it), created empty with SHA-1 objects. Its `main` holds the 31 earlier commits with their original dates, the S11.4 commit and
one commit that adds `docs/` and `research/`; every author and committer is `Mateo <crossvoice@over9th.com>`, verified on the account.
Before each push a scan of every version of every file, path, message and identity found nothing personal. This folder works on that
`main`; the earlier local history stays in a local branch that is never pushed, and a `pre-push` hook lets only `main` and `v*` tags go
out, after the scan.

**CI on GitHub:** the first runs passed on Linux; on Windows the web checks failed for two reasons of the runner: its temporary folder has
a short 8.3 name (`C:\Users\RUNNER~1\…`) that the checks compared with the long one the Host shows (which also kept the report from
recognizing the library folder), and Firefox on Windows Server, with no audio device, never ends a played clip. Fixed in `6806578`: the
checks use the real path of their temporary folder, and the Windows web checks run with Chromium (Firefox still runs on my PC; the
four affected files passed 19 of 19 here). CI on `f85d98e`: both jobs passed (Windows: build, suite, web checks with Chromium; Linux: the same with the test project).

**Review:** a review of the changes found 11 issues (EXPERIMENT_LOG): the scan made blocking, the release tag passed through `env`, the
public copy's files listed explicitly, paths and annotated tags scanned, the thumbprint checked up front, the npm cache out of the job
that can write, and the `pre-push` hook for this folder. Three small limits left.

**Not done:** tags and releases (S11.6), the website and Overlay's link (S11.5), SmartScreen on a downloaded setup.

## Slice S11.3 · Linux package · 2026-12-09 · done (D188)

Built on S11.2 (D183, commit `e542890`, setup 0.21.2), with the [audit](reports/S11.3-AUDIT-20261209.md). No screens: the scripts' and the menu entry's text samples are in audit §4, in Spanish and English. Decisions: the program in
`~/.local/opt/crossvoice-clipper` (D184), the scripts in Clipper's saved language (D185), a desktop shortcut asked, yes by default (D186), the
Ubuntu 24.04 check in `bwrap` (D187).

**Built:** `artifacts/release/0.22.0/crossvoice-clipper-0.22.0-linux-x64.tar.gz` (51.7 MB, 372 files, SHA-256
`38cf026c3febfeb6ab2c6b067b2a84150635e575db5b874e8ee1e06097df505f`) and the Windows setup 0.22.0 beside it (unchanged apart from the version).
Version 0.22.0. Design in Technical Architecture §28 (version 0.53).

- **Release build:** `tools/release/Build-Release.ps1` makes both releases (`-SkipWindows`, `-SkipLinux`). The Linux one: the Host
  self-contained for linux-x64 with the web client, `install.sh`, `uninstall.sh`, `README.txt` (`tools/release/linux`), `VERSION`, the licenses
  and the icon. `tools/release/build_linux_tar.py` writes the archive with its execute bits (Windows' `tar.exe` has none) and the build its
  `.sha256`.
- **`install.sh`:** per user, never root; the prerequisites warned, never installed (NVIDIA driver, `libvulkan1`, `libgomp1`, `libicu`); the program
  always in a `crossvoice-clipper` folder of its own; an update closes a Clipper running from it (every process under the folder) and swaps the
  copy in with one rename; the menu entry, the icon and the asked desktop shortcut; data and library untouched.
- **`uninstall.sh`:** asks about the data first (no by default), refuses with a Clipper from another folder on that data, removes only
  Clipper's own entries, its menu entry, icon and shortcut; the library never.
- **Host:** `--saved-language` prints the saved language for the scripts, read-only, and starts nothing.

**Tests:**
- Windows: suite 308 passed, 0 failed, 7 skipped (315 total); Playwright 67 of 67 with Firefox and the Release test program.
- Kubuntu, bench build `s11.3-linux`: suite 294 passed, 0 failed, 21 skipped; Playwright 67 of 67 with Chromium.
- Kubuntu, `tools/release/Test-LinuxPackage.sh` with HOME inside `~/clipper-bench`: **55 of 55** (`.local/evidence/s11.3-20261209/package-test-4.txt`).
- Ubuntu 24.04, `tools/release/Test-Ubuntu2404.sh` (ubuntu-base 24.04.5 in `bwrap`): **8 of 8** after its first failure, which found that
  llama-server needs `libgomp1`, now warned by `install.sh` and listed in the README. The GPU is seen there through the passed-through driver.
- Live, `tools/release/check_link_trash.py` with my installed copy and a data folder with hard-linked models: a YouTube link
  downloaded by yt-dlp with the pinned Deno, copied to 48 kHz mono FLAC, and the project deleted into `~/.local/share/Trash` with its `.trashinfo`.

**My install:** I installed 0.22.0 in Konsole, then updated it with the final package, over my browser version's data.
My diagnostics show the engine verified on the GPU with no download. Backup first: `~/clipper-bench/backup-before-s11.3` on the Kubuntu PC.
My Trash holds the three test projects «S11.3 enlace», «S11.3 enlace.2» and «S11.3 enlace.3».

**Review:** a review of the changes found 8 issues, all fixed (EXPERIMENT_LOG): a user-given install folder could be emptied by an update
or an uninstall, a running Host missed through a symbolic link, `--remove-data` under a Host from another folder, Exec's backslash, cleanup on
Ctrl+C, the root check first, docs, tests.

**Checked by hand:** the menu entry with its icon, the desktop shortcut and the Trash entries in Dolphin; slice done (D188). **Not covered:** a real Ubuntu 24.04
desktop (GNOME's menu and desktop icons); whether YouTube demanded a JavaScript challenge; the copy was not listened to.

## Slice S11.2 · Windows installer · 2026-12-09 · done (D183)

Built on S11.1 (D177, commit `f955130`, candidate `artifacts/candidates/s11.1`, 0.20.0), with the
[audit](reports/S11.2-AUDIT-20261209.md). Mockups: [S11.2 mockups](../design/s11.2-installer-20261209/README.md). I drew two or three alternatives per screen and kept 115 B,
116 A, 118 B, 119 A and 120 B (D178), then 117 B instead of 117 A (D181). I also chose the installer in Clipper's saved language (D179)
and a clean first start for my real install (D180). I installed Inno Setup 6.7.3 with winget in user scope.

**Built:** `artifacts/release/0.21.0/CrossVoiceClipper-0.21.0-windows-x64-setup.exe` (57 MB, SHA-256 `692ed7fde2bd0ac984bcfbf1c0b201d1a4f1281445d48267791f8408b43e106f`), unsigned. Version 0.21.0.
Design in Technical Architecture §27 (version 0.52).

- **Release build:** `tools/release/Build-Release.ps1` publishes the Desktop and the Host self-contained for win-x64 (175 MB, 433 files)
  and compiles `tools/release/clipper.iss` with Inno Setup 6.7.3.
- **Wizard images:** `tools/release/build_wizard_images.py` writes the wizard images into `tools/release/assets`.
- **The setup:**
  - per user into `%LOCALAPPDATA%\Programs\CrossVoice Clipper`, no UAC;
  - dark wizard;
  - the license to read;
  - «¿Cómo quieres usar Clipper?», which chooses the shortcuts;
  - an update closes a Clipper that runs from the install folder and never touches the data or the library;
  - the uninstall window has an unticked «Borrar también los datos de Clipper», which removes only Clipper's own entries, and only in a
    folder with `clipper.db`.
- **Engine:** `InstalledCopy.SyncLanguage` keeps the installed copy's `Inno Setup: Language` equal to the saved language. Only the
  installed folder's Host writes it.

**Tests:**
- Suite: 304 passed, 0 failed, 7 skipped (Linux only), 311 total, in the release build.
- Playwright against the release's web client: 67 of 67 passed with Firefox, in Spanish and English. The first run had 4 failures because the checks defaulted to a stale Debug test
  program without S11.1's scenarios. It passed with the Release program.
- `tools/release/Test-Installer.ps1`, silent, with test builds, temporary folders and a candidate Host from another folder running
  throughout: **54 checks passed** (`.local/evidence/s11.2-20261209/installer-test.txt`, setup logs beside it). The checks:
  - install 0.20.0, a self-contained build of the S11.1 tree;
  - the installed Host starting with no .NET reachable;
  - update to 0.21.0 while a browser version's Host runs: it is closed, the data and library are unchanged, the choices are kept, and the
    update speaks the saved language;
  - the foreign Host survives;
  - uninstall keeping the data;
  - a folder without `clipper.db` left alone;
  - the browser-only choice;
  - uninstall removing the data (a folder placed inside the data folder stays);
  - the desktop shortcuts.

**Not covered by a check:** a Desktop window closing during an update, because it needs a real window open. Also not
covered: Clipper's uninstall window and the wizard's real look, which can only be judged by eye (my install). A clean PC without .NET,
because Windows Sandbox is off. SmartScreen on a downloaded, unsigned file.

**Review:** a review of the changes found 10 issues, all fixed:
- an interactive setup no longer force-ends a Desktop that asks about a clip draft;
- the data removal refuses drive roots and folders without `clipper.db`;
- Clipper's uninstall window speaks the saved language;
- the rest of Inno's visible Spanish texts are in «tú»;
- `[InstallDelete]` acts only in a folder that holds Clipper;
- a browser Host is ended at once instead of after 20 s;
- the language check forces an English first install;
- dead task texts were removed;
- the test's parent registry key is cleaned.

Stated, not fixable: Windows 11's Settings asks once before Clipper's window, and `unins000.exe` run by hand shows Inno's confirmation
after Clipper's.

**My data:** untouched. The real install uses `%LOCALAPPDATA%\CrossVoiceClipper` (D180). `.local/my-check-s1` is not used; backed up anyway in `.local/backup-before-s11.2-20261209` (SQLite online backup, integrity ok).

**First hands-on try (2026-12-09, setup 0.21.0):** I installed it, opened the browser version and closed its tab. 10 s later
the desktop app did not open. Cause: the browser version was downloading the first start's engine,
and D144 keeps a web Host running with work. I chose that the desktop app takes over (D182).

**Candidate 0.21.1:** `artifacts/release/0.21.1/CrossVoiceClipper-0.21.1-windows-x64-setup.exe` (57 MB, SHA-256
`e2e5534470b7eb95fdefc7fb5ddda99d028a8cac5293de4ac2f1616d5b8fcc8b`). The Desktop asks a web Host without tabs to hand over
(`/control/handover`). The Host stops in order, and the Desktop opens and resumes the work (Technical Architecture §27).
- Suite: 306 passed, 0 failed, 7 skipped, 313 total; 2 new checks.
- Installer checks: 54 passed again with the 0.21.1 test build.
- Playwright: 66 of 67 against the 0.21.1 web client. The failure was the inherited L3.2 sources check's own race (the folder window's list not yet filled), as in S11.1; its spec then passed 32 of 32 (`--repeat-each=4`).
- The hand-over between the real installed apps is not covered by an automated check, because it opens the desktop window.

**Second hands-on try (0.21.1):** the same happened. My diagnostics showed no hand-over, and the web Host stopped by itself
71 s after it started. Cause, found in the Host's launcher path and older than S11.2: with `--open` the Host made two launch
addresses, one printed and one opened. The printed one stayed «waiting for a browser» for 60 s, which refused the hand-over and
delayed the idle stop (70 s instead of D168's 10 s, also on Linux).

**Candidate 0.21.2:** `artifacts/release/0.21.2/CrossVoiceClipper-0.21.2-windows-x64-setup.exe` (57 MB, SHA-256 `16e2d0dd1744fd8a1ea3d2c84b7eed64f0d04da31470b699f78b4d09cc0e5961`).
The Host prints and opens a single launch address. A new check failed against the old code and passes now.
- Suite: 307 passed, 0 failed, 7 skipped, 314 total.
- Playwright: 67 of 67.
- Installer checks: 54 of 54.

**Done (D183):** with 0.21.2 it works; my diagnostics show two hand-overs to the desktop app.

## Slice S11.1 · Release readiness · 2026-12-09 · done (D177)

S11 «Installer and first-version acceptance» started on L3.7 (D171), commit `79f0126`, candidate `artifacts/candidates/l3.7`
(0.19.0) and `l3.7-linux.tar.gz`, with the [opening audit](reports/S11-AUDIT-20261209.md). I split it into six slices
(D172), chose to publish the history rewritten (D173), the Windows installer as Inno Setup per user and self-contained with a card below the
GPU floor warned (D174), and Apache-2.0 with a NOTICE (D175). For S11.1 I drew [mockups](../design/s11.1-release-20261209/README.md): the
application icon (111 A–C), the licenses in the browser (112 A–B), a used launch address (113 A–B) and a card below the floor (114 A–B);
I kept 111 A, 112 A, 113 B and 114 A (D176).

**Built:** candidate `artifacts/candidates/s11.1` (0.20.0) for Windows and `s11.1-linux.tar.gz`, cumulative over L3.7; design in Technical
Architecture §26 (version 0.51).

- **Icon (111 A):** the brand mark on a dark tile (`tools/icon/clipper.svg`, `build_icon.py`): the Desktop's and the Host's `.ico`, the
  Linux PNG for S11.3, the web favicon.
- **License (D175):** `LICENSE` (Apache-2.0) and `NOTICE` at the root and beside the program; the original repository's address joins the
  NOTICE in S11.4.
- **Licenses (112 A):** `third-party.json` as the one source (`GET /api/licenses`), the Desktop's `LicensesWindow`, the browser's
  `LicensesDialog`, THIRD-PARTY-NOTICES.txt generated from it; upstream licenses read by `tools/licenses/check_upstream.py`.
- **GPU (D174, 114 A):** a card the engine can run but below the floor (compute capability 7.0 to 8.6, or under 8 GB) is `BelowFloor`:
  warned in amber in both clients and usable everywhere; under 7.0 (Pascal and older, since the transcription needs float16) or without a
  reported capability it is `Unsupported`, refused as before; the refusal's help names the GTX 16 or RTX 20 series onward.
- **ResNet removed:** `audio.sounds` is AST alone; its fingerprint changes, so my PCs download AST again (346 MB) on first use.
- **Launch page (113 B):** a used, expired or foreign launch address, or the start without the cookie, shows why and how to open a new tab,
  still refused.
- **Launchers' language:** read from the saved settings before any Host (`SavedLanguage`).
- **Desktop's export loop:** a refused character is skipped, as in the browser.
- **Text:** `tools/localization/s111_strings.py` (21 new keys, 4 changed).

**Tests:** suite 310 (5 new or extended); Windows 303 passed, 7 skipped, none failed. Playwright 67 checks (4 new): 66 passed and one
inherited L3.2 check timed out on a race of its own (`fill` before the folder window's initial path), passing 8/8 when its spec ran again.
Screens in `.local/evidence/s11.1-20261209/web-windows/screens`.

**Review:** a review of the changes found 10 issues (EXPERIMENT_LOG 2026-12-09); the substantive ones fixed, among them Pascal cards no longer
marked usable.

**My data:** backed up in `.local/backup-before-s11.1-20261209` (SQLite online backup of `.local/my-check-s1/clipper.db`, integrity ok).

**Linux, on the Kubuntu PC (2026-12-09, live-executed over SSH):** `s11.1-linux.tar.gz` unpacked in `~/clipper-bench/s11.1-linux`
with LICENSE, NOTICE, THIRD-PARTY-NOTICES.txt and the icon: **290 passed, 20 skipped (Windows only), none failed; Playwright with Chromium 67
passed**. Log in `.local/evidence/s11.1-20261209/kubuntu.txt`.

**Done (2026-12-09, D177).**

## Slice L3.7 · Incidencias, reports and the version notice in the web client · 2026-12-09 · done (D171)

Built on L3.6 (D169), commit `4ee3ade`, candidate `artifacts/candidates/l3.6.2`, with the [audit](reports/L3.7-AUDIT-20261209.md).
No mockups: I chose where the diagnostics and the report form show (A: «Incidencias» as a page, the form as a dialog) and kept
the other behavior points as written (D170). The last slice of L3: with it every finished screen is in the browser.

**Built:** candidate `artifacts/candidates/l3.7` (0.19.0) for Windows and `l3.7-linux.tar.gz`, cumulative over L3.6.2; design in Technical
Architecture §25 (version 0.50). The Engine's rules and the Desktop's views are unchanged.

- **The web client:** «Incidencias» at the bottom of the sidebar with the count of errors since this browser last showed it (kept in
  `localStorage`, shared by its tabs); the page `#/issues` (`issues/Issues.tsx`) with the diagnostics window's filters, events, details,
  «Abrir carpeta de registros», «Copiar detalles» and «Enviar informe»; the report form (`issues/ReportDialog.tsx`, 102 B) as a dialog with
  the privacy notice and the sent reports; Ajustes' «Ayuda» with «Diagnóstico» and today's errors; the version notice next to the version
  with «Descargar» in a new tab; every footer tip, with a Linux form of the Recycle Bin tip.
- **Host:** `GET /api/update` (`UpdateNotice`): the latest release read once per start for the browser version, with `UpdateCheck`'s rules,
  and its outcome recorded as information; `ClipperHostOptions.UpdateSource`. The WPF app keeps its own check.
- **Text:** `Report.Linux` and `Tip.3.Linux` (`tools/localization/l37_strings.py`); nothing else is new.
- **Fixture:** no scenario sends a report or reads a release, except the `reports` scenario, with seeded errors, a warning and a release
  file 1.0.0.

**Tests:** suite 308 (one new: the Host's notice); Windows 301 passed, 7 skipped (Linux only), none failed, in the candidate's Release run.
Playwright 63 checks (4 new for L3.7), all passed with Firefox against the candidate, in Spanish and English. Screens in
`.local/evidence/l3.7-20261209/web-windows/screens`. First failure during development: the English check expected «Retry» where the
catalog says «Try again».

**Review:** a review of the changes found 7 issues: two tabs both on Incidencias marked the seen moment for each other without end (another
tab's mark is no longer marked again); a count requested before the page showed could show its badge on it (dropped, and hidden on the page);
«Incidencias» clicked while the form was open asked to discard and then kept the form (showing the page already shown now does nothing);
the cross-tab check passed even without the feature (now a positive control first, and a check that two tabs settle on one moment); the
fixture answer helper read chunks alone (now buffered); the form's event list could overflow 900 px (lower); an unused option. Not changed:
the form's first focus on «Problema técnico», as the Desktop has no other. Not covered by a check: «Abrir carpeta de registros» opening a
real window (it needs a real window open).

**Linux, on the Kubuntu PC (2026-12-09, live-executed over SSH):** `l3.7-linux.tar.gz` unpacked in `~/clipper-bench/l3.7-linux`:
**289 passed, 19 skipped (Windows only), none failed; Playwright with Chromium 63 passed**. Logs in `.local/evidence/l3.7-20261209/web-linux`.

**My data:** backed up before my check in `.local/backup-before-l3.7-20261209` (SQLite online backup, integrity ok).

**Done (2026-12-09, D171).** At the end of L3, I keep
both clients, the WPF app included (D171, D140).

## Slice L3.6 · Exports in the web client · 2026-12-09 · done (D169), committed `4ee3ade`

Built on L3.5 (D165), commit `fee6e38`, candidate `artifacts/candidates/l3.5`, with the [audit](reports/L3.6-AUDIT-20261209.md).
No mockups: the desktop settles S8's screens (81 B with sheet 83, 82 B with its dialog, the export folder in Ajustes) and where the profiles
live; the six behavior points stand as written (D166). On clips over 10 s in a `.cvo`, I noted that Overlay's
limit is now 10 minutes, which Overlay's source confirms (D167).

**Built:** candidate `artifacts/candidates/l3.6` (0.18.0) for Windows and `l3.6-linux.tar.gz`, cumulative over L3.5; design in Technical
Architecture §24 (version 0.49). The Host and the Desktop's views are unchanged.

- **The web client:** «Exportación» between Biblioteca and Ajustes del proyecto (`exports/Export.tsx`, `text.ts`): the profiles as cards,
  the character, the destination with «Cambiar» through Clipper's folder window, a `.cvo`'s Overlay page or a folder's changes, «Quedan
  fuera», the running export with its progress and «Cancelar», the result with «Abrir la carpeta» (the PC's file manager through the Host)
  and «Copiar ruta», a failure with «Reintentar» and «Cambiar», «Exportaciones anteriores». «Exportación» in the side navigation between
  Modelos and Ajustes (`exports/ExportProfiles.tsx`): the profiles table and its dialog (new, edit, duplicate, delete). Ajustes' Biblioteca
  group gains the export folder. Several tabs show the same export; another project's export blocks «Exportar» until it ends.
- **Engine (D167):** `OverlayMaxClipMs` is 10 minutes; `Export.Out.Long` names 10 min in both catalogs (`tools/localization/l36_strings.py`).
- **Fixture:** an `exports` scenario (L3.5's fakes with S8's fake encoder, which can be held after its first file; «Mandalorian» extracted
  with Mando and Cara Dune, exported once to «WAV 48 kHz», then one clip rejected; the profile «MP3 para Discord»; the export folder inside
  the fixture's data; «Escape from Tarkov» without characters).

**Tests:** suite 307, unchanged in number; Windows 300 passed, 7 skipped (Linux only), none failed, in the candidate's Release run (S8's
long-clip test now expects no clip over Overlay's limit, D167). Playwright 59 checks (4 new for L3.6; the project, sources, voices,
extraction and library checks now expect seven tabs), all passed with Firefox in development before the review and against the candidate
after it, in Spanish and English. Screens in `.local/evidence/l3.6-20261209/web-windows/screens`. First failures during development: the
`.cvo`'s file name expected without the space of «Cara Dune», the folder profile expected to drop the character chosen for the `.cvo` (the
Desktop keeps it), and the left column overflowing its panel.

**Review:** a review of the changes found 8 issues: a removed character that the project remembered made the preview ask again every 120 ms
(also in the Desktop; the browser now skips characters the Host refused); a tab of another project did not learn when an export started or
ended (it now reads again on every `exports.changed`); the character list's Escape; the checks did not see progress and raced the encoder's
hold (the fixture now holds after the first file and answers); the dialog's quality and rate after a change of format (now the Desktop's);
«Exportar» right after a change used the previous preview (now waits for the matching one); a missing test id. Not changed: Ajustes'
«Abrir en el Explorador» for the export folder stays enabled when the folder does not exist yet (the browser cannot tell without asking; a
click opens nothing), and the extra read on `voices.changed`. Not covered by a check: the other project's tab during an export.

**My first check of `l3.6` (2026-12-09, Windows):** «Abrir la carpeta» did nothing and «Exportar 106 archivos» seemed to do
nothing. My diagnostics showed the export done at once (106 WAV files) and three opens of destinations not written yet (`files.not_found`);
I then saw that Explorer did open, behind the browser. Candidate **`artifacts/candidates/l3.6.1` (0.18.1)** and `l3.6.1-linux.tar.gz`:
«Abrir la carpeta» waits until something was exported there (or the last result shows), and on Windows the Host brings the new Explorer
window to the front (`WindowsForeground`: it notes Explorer's folder windows before starting it, waits up to 5 s for a new one, and joins
the foreground window's input for a moment), for every «Abrir…» of the web client. Suite 300/0 and Playwright 59/59 against `l3.6.1`;
the window brought forward is not checked by a test (it needs a real window open); the slice closed with `l3.6.2` (D169).

**Candidate `artifacts/candidates/l3.6.2` (0.18.2)** and `l3.6.2-linux.tar.gz`, cumulative over `l3.6.1`: the browser version closes 10 s
after its last tab with no work running, instead of 30 s (D168, decided during my check). Windows suite 300/0; Playwright 58/59
against `l3.6.2`, the one failure the inherited L2 models check (a model's «Liberar» not shown), which passed 3 of 3 times on rerun against
both `l3.6.2` and `l3.6.1` (intermittent, as in L3.5; the fixture Host has no idle stop). Kubuntu PC with `l3.6.2-linux.tar.gz`: **288
passed, 19 skipped, none failed; Playwright with Chromium 59 passed** (logs in `.local/evidence/l3.6-20261209/web-linux-l3.6.2`).

**Linux, on the Kubuntu PC (2026-12-09, live-executed over SSH):** `l3.6.1-linux.tar.gz` unpacked in
`~/clipper-bench/l3.6.1-linux`: **288 passed, 19 skipped (Windows only), none failed; Playwright with Chromium 59 passed**. Logs in
`.local/evidence/l3.6-20261209/web-linux`.

**My data:** backed up before my check in `.local/backup-before-l3.6-20261209` (SQLite online backup, integrity ok).

**Done (2026-12-09, D169)** after `l3.6.1` and `l3.6.2`.

## Slice L3.5 · The Library in the web client · 2026-12-09 · done (D165), committed `fee6e38`

Built on L3.4 (D163), commit `0cd308f`, candidate `artifacts/candidates/l3.4`, with the [audit](reports/L3.5-AUDIT-20261209.md).
No mockups: the desktop settles S7's Library (71 A with the sheets 72–74) and the browser leaves no screen open between alternatives; the six behavior points stand as written (D164).

**Built:** candidate `artifacts/candidates/l3.5` (0.17.0) for Windows and `l3.5-linux.tar.gz`, cumulative over L3.4; design in Technical
Architecture §23. The Engine, the Host and the Desktop are unchanged.

- **The web client:** «Biblioteca» between Extracción and Ajustes del proyecto with every non-rejected clip as its badge (`library/model.ts`,
  `editor.ts`, `text.ts`, `ClipWave.tsx`, `Library.tsx`, `ReextractLibraryDialog.tsx`): the state filter, search, character, category and
  kind lists, the D22 notice with «Reclasificar», the table, the note with «Deshacer»; the editor with the waveform drawn as the desktop's,
  «Con contexto» and «‹ ›», trimming by dragging an edge, cut marks with a fragment row each (a right click removes a mark), «Unir con el
  siguiente» with its reason when disabled, approve, skip, reject, recover, undo, a failed action that keeps the draft; the divider (D113),
  its place kept by each browser; Up and Down in the list. The hero's «Ver en la Biblioteca» after a finished extraction (held back in
  L3.4); the «⋯» menu's «Reclasificar los pendientes…» and «Volver a extraer toda la Biblioteca…» while the Library shows, with D109's dialog.
  A draft survives switching project tabs, asks before another clip or another page replaces it, and closing or reloading the browser tab
  gets the browser's own warning. A draft whose clip another tab changed says `clip.changed` before saving (the Engine only refuses a change
  during the save itself).
- **Texts:** none new; every text already existed for the desktop (no `tools/localization/l35_strings.py`).
- **Fixture:** a `library` scenario (the tests' fake preparer, classifier and clip audio; «Mandalorian» extracted before the Host starts with
  five published clips, one of them approved by the user, two pending, one rejected, and a category redefined so one pending clip is due;
  «Escape from Tarkov» without clips).

**Tests:** suite 307, unchanged in number; Windows 300 passed, 7 skipped (Linux only), none failed, in the candidate's Release run before and
after the review's fixes. Playwright 55 checks (4 new for L3.5; the project, sources, voices and extraction checks now expect six tabs and the
extraction check sees «Ver en la Biblioteca»), all passed with Firefox against the candidate before and after the review's fixes, in Spanish
and English. Screens in `.local/evidence/l3.5-20261209/web-windows/screens`. First failures during development: the search icon drawn twice
(a wrapper with the icon's own class), two texts expected differently from the catalogs, and a draft saved over another tab's change without
a word, since the Engine has no version check (the browser now compares the clip the draft started from).

**Review:** a review of the changes found 11 issues, all fixed: the leave guard also stopped automatic navigation (a deleted project kept its
page); a reset did not read the waveform again; a dropped draft whose clip left the list stayed in the editor; a clip chosen while read ahead
kept no waveform; the playhead redrew every row (rows memoized); no keyboard in the list; the play failure's text; a second question left
the first one unanswered (`confirm.tsx`); two refresh events (library and settings); the fixture's seed and one check depending on the
template's order; Escape on the focused waveform.

**Linux, on the Kubuntu PC (2026-12-09, live-executed over SSH):** `l3.5-linux.tar.gz` unpacked in `~/clipper-bench/l3.5-linux`:
**288 passed, 19 skipped (Windows only), none failed; Playwright with Chromium 55 passed**. Logs and screens in
`.local/evidence/l3.5-20261209/web-linux`.

**My data:** backed up before my check in `.local/backup-before-l3.5-20261209` (SQLite online backup, integrity ok).

**Done (2026-12-09, D165).**

## Slice L3.4 · Extraction in the web client · 2026-12-09 · done (D163), committed `0cd308f`

Built on L3.3 (D161), commit `0a4ef83`, candidate `artifacts/candidates/l3.3`, with the [audit](reports/L3.4-AUDIT-20261209.md).
No mockups: the desktop settles S5's Extraction screen (61 A with the 61 sheet) and the browser leaves none open; the six
behavior points stand as written (D162).

**Built:** candidate `artifacts/candidates/l3.4` (0.16.0) for Windows and `l3.4-linux.tar.gz`, cumulative over L3.3; design in Technical
Architecture §22. The Desktop is unchanged.

- **The web client:** «Extracción» between Voces and Ajustes del proyecto (`extraction/Extraction.tsx`, `model.ts`, `text.ts`): before
  «Extraer» the four lines, the blocked banner, the estimate and «Antes de empezar»; once started the four totals, one row per file with its
  four stages, «Reintentar», «Volver a extraer» and the «Modelo local» box (opening by itself on the running file, following its newest
  response), the list following the running file; the hero's pill and Pausar, Reanudar, «Reintentar las N fuentes» and Cancelar (asked, with
  «Seguir extrayendo») in Renombrar's place while it runs; the footer's «Extrayendo». A tab whose project waits for another tab shows «● En
  espera · N de M» and no «Extrayendo». «Ver en la Biblioteca» waits for L3.5 (D162 point 3).
- **Engine:** pausing or cancelling a project's extraction stops the running file only when it is that project's (`StopExtractionJob`); only a
  waiting browser tab could reach the old behavior, which stopped the working project's file.
- **Texts:** one new key, `Web.Extraction.Pill.Waiting`, in both catalogs through `tools/localization/l34_strings.py`.
- **Fixture:** an `extraction` scenario (the tests' fake preparer, classifier and clip audio; three episodes answered as Mando's, the
  classifier held at a gate the checks open, a third episode failing until «mend»; a second project for a second tab).

**Tests:** suite 307 (one new C# test for the Engine fix); Windows 300 passed, 7 skipped (Linux only), none failed, in Debug and in the
candidate's Release run. Playwright 51 checks (4 new for L3.4; the project, sources and voices checks now expect five tabs), all passed with
Firefox against the candidate before and after the review's fixes, in Spanish and English. Screens in
`.local/evidence/l3.4-20261209/web-windows/screens`. First failure during development: the Engine helper first shared the name of the public
`CancelExtraction(Guid)`, so pausing called itself without end and the fixture Host died of a stack overflow; renamed `StopExtractionJob`.

**Review:** a review of the changes found no high-severity defect; the Engine fix checked against every caller. Addressed: the list no longer stops
following when a box closing or opening changes its height (and `overflow-anchor: none`); the «Extraer» error no longer vanishes when the read
after it fails; Cancelar applies its answer inside the action, as the desktop does; the last Playwright block now sees each click take effect
(«mend» lets the failed file through, «hold» holds a re-extraction); the fixture's gate releases on another thread; the paddings, a theme
token, `aria-expanded` on «Ver el modelo», a warning banner as `status`; a build artifact of my own (`tsconfig.tsbuildinfo`)
removed. Not changed: the C# test pauses a stopped project (the fix does not depend on run state; noted in the test).

**Linux, on the Kubuntu PC (2026-12-09, live-executed over SSH):** `l3.4-linux.tar.gz` unpacked in `~/clipper-bench/l3.4-linux`:
**288 passed, 19 skipped (Windows only), none failed; Playwright with Chromium 51 passed**. Logs and screens in
`.local/evidence/l3.4-20261209/web-linux`.

**My data:** backed up before my check in `.local/backup-before-l3.4-20261209` (SQLite online backup, integrity ok).

**My check (2026-12-09):** I extracted the same video (project «Ratcha», one file of 34 min) on Windows and on the
Kubuntu PC with the same categories: Windows 5 published and 13 to review, Linux 12 and 37, in about the same time. A read-only comparison
of both projects (`.local/evidence/l3.4-20261209/ratcha-windows.txt`, `ratcha-linux.txt`, script `compare-clips.py`) shows the same audio
copy, the same preparation identity, the same 219 phrases and the same 8 special sounds on both; one character, «ratcha», with my own answers
on each PC (26 references on Windows, 23 and 7 «Varias voces» on Linux). The difference is the language model: Windows classified with my
imported Qwen4-35B-A3B-UD-IQ2_M (10 speech clips), Linux with the recommended Qwen 3.5 4B (41 speech clips, 28 of them held because the
check did not confirm their category), as S9 already saw the 4B is less selective (NEXT_STEPS). Not an OS difference: the same model on
both PCs would be needed to compare them. Having seen this, I closed the slice as it is and will look at the clips more closely in the Library's
slice (L3.5) (D163).

## Slice L3.3 · Preparation and voices in the web client · 2026-12-08 · done (D161), committed `0a4ef83`

Built on L3.2 (D159), commit `9b4db21`, candidate `artifacts/candidates/l3.2`, with the [audit](reports/L3.3-AUDIT-20261208.md).
No mockups: the desktop settles every screen of S4 (51 A, 52 A, 56 A) and the browser leaves none open; the seven
behavior points stand as written (D160).

**Built:** candidate `artifacts/candidates/l3.3` (0.15.0) for Windows and `l3.3-linux.tar.gz`, cumulative over L3.2; design in Technical
Architecture §21. The Engine, the Host and the Desktop are unchanged.

- **The web client:** «Voces» between Fuentes and Ajustes del proyecto (`voices/Voices.tsx`, `model.ts`, `text.ts`, `VoiceNameDialog.tsx`):
  «Por confirmar» and the characters, «Muestras por asignar» with its chips and «+ Otro personaje», a character's page with the suggestions,
  «Deshacer», the folded references, the answered sources, the meter and strictness at the foot and the count, the single-voice question;
  the tab's badge, the hero's «Voces por confirmar» and Resumen's «Ver las voces»; the samples played in the browser with D94's margins and a
  30 ms fade added to `audio.ts` (the preview and the track «Escuchar» unchanged).
- **Texts:** no new key: every text already existed for the desktop; the generated contracts and catalogs did not change (so no
  `tools/localization/l33_strings.py`).
- **Fixture:** a `voices` scenario (the tests' fake preparer and media; two mixed episodes and a one-voice interview prepared before the
  Host starts, Mando recognized with his meter, Cara Dune with one reference).
- Also: the Linux launcher's comment now says Clipper closes 30 s after the last tab (D154).

**Tests:** suite 306, unchanged in number (the voices screens are web code); Windows 299 passed, 7 skipped (Linux only), none failed, in
Debug and in the candidate's Release run. Playwright 47 checks (8 new for L3.3; the L3.1 project and L3.2 sources checks now expect four
tabs), all passed with Firefox on the development build and against the candidate, in Spanish and English. Screens in
`.local/evidence/l3.3-20261208/web-windows/screens`.

**Review** of the changes: no high-severity defect. Addressed: Escape kept from the browser in the question's field and in a busy
dialog; Enter no longer answers the question (a `<datalist>` choice could land after it); a failed strictness save shows the stored values
again; a slider moved just before leaving a character is still saved; playing a phrase clears its row's earlier error; the fade-out also at
the end of a file shorter than the phrase's window; the fixture's comment. Tests added for «Es X, con ruido», «No está claro», a slider's
save and stronger English assertions; «Otras 10» always checked. Not covered by Playwright: the pool's other empty states, the restarted
banner, «Deshacer» back to another character's «No es de la lista», the suggested name of the question (all S4 rules covered by the C#
suite since S4).

**Linux, on the Kubuntu PC (2026-12-08, live-executed over SSH):** `l3.3-linux.tar.gz` unpacked in `~/clipper-bench/l3.3-linux`:
**287 passed, 19 skipped (Windows only), none failed; Playwright with Chromium 47 passed**. Logs and screens in
`.local/evidence/l3.3-20261208/web-linux`.

**My data:** backed up before my check in `.local/backup-before-l3.3-20261208` (SQLite online backup, integrity ok).

**My check (2026-12-08, D161):**
Voces on Windows with my data, samples listened to; they sound as in the desktop version. «Otras 10» in «Muestras por asignar» is not about one character; Mando's own page
already proposes phrases like him, and I kept it as it is. Not checked by hand on the Kubuntu PC.

## Slice L3.2 · Sources in the web client · 2026-12-08 · done (D159), committed `9b4db21`

Built on L3.1 (D155), commit `e4902ee`, candidate `artifacts/candidates/l3.1`, with the [audit](reports/L3.2-AUDIT-20261208.md)
and the [mockups](../design/l3.2-web-20261208/README.md): 141 A, the tab that opens a project takes the work (D156); 142 A, Clipper's folder
window for files and folders and an upload for dropped files (D157); and the eight behavior points as written (D158).

**Built:** candidate `artifacts/candidates/l3.2` (0.14.0) for Windows and `l3.2-linux.tar.gz`, cumulative over L3.1; design in Technical
Architecture §20. The Desktop is unchanged.

- **Engine and Host:** which project each web tab shows (`ClipperEngine.Web.cs`), `projects.open_changed`, `GET /api/projects/open`, the
  `X-Clipper-Tab` header on `/open`, `/view` and `/close`, the tab on the event socket (forgotten when its last socket ends); the upload
  `POST /api/projects/{id}/uploads` into `<project>\uploads\<id>\<name>`, its sweeps and `SourceDto.Uploaded`; `MediaExtensions` in the
  contracts. No change to S3's or S9's rules.
- **The web client:** «Fuentes» (41 B with 53 A's columns, 42 C), «Añadir fuente» (42 A with 91 A), the preview (43 A) with the waveform on a
  canvas and a Web Audio player of the Host's samples (`audio.ts`), dropped files uploaded with their bar, Ctrl+V with a link, the
  banner of a project another tab took with «Trabajar aquí», Resumen's «Ver las fuentes», the folder window's multiple choice.
- **Texts:** 17 new keys in both catalogs (`tools/localization/l32_strings.py`); every other text already existed for the desktop.
- **Fixture:** a `sources` scenario (the tests' media, language and link fakes; a season folder, files, a link, a file without audio, a file
  with two tracks; three projects).

**Tests:** suite 306; Windows (the candidate's Release run) 299 passed, 7 skipped (Linux only), none failed. Playwright 39 checks (8 new
for L3.2; the L3.1 project check updated for D156 and D158), all passed on Windows with Firefox against the rebuilt candidate, in Spanish
and English. One run against the first candidate failed once in an inherited L2 check (the fake language model not loaded within 5 s);
it passed 3 of 3 alone and in the next two full runs (intermittent, recorded). Screens in `.local/evidence/l3.2-20261208/web-windows-3`.

**Review** of the changes: 9 defects confirmed by reading and 7 plausible risks. Addressed: uploads going on when the tab changes
(and not dropping the files already uploaded), the player letting played pieces go and keeping the end as the position, a tab's open,
view and close sent in order, the first open asked again until it worked, a waiting tab refreshing on every change of the open project, a
second track step waiting for the first, Enter in the multiple choice, the model picker's icon, a misplaced doc comment, a tab forgotten
only when its last socket ends, an upload added after a rename, a tab reopening the open project no longer running the open's sweeps
under its workers, the latest open-project answer only, Windows' device names refused; the cancellation test made exact and new cases
added. Kept as limits (NEXT_STEPS): a reload takes the work back, a deleted copy of an uploaded source, a Linux rename during an upload.

**Linux, on the Kubuntu PC (2026-12-08, live-executed over SSH):** `l3.2-linux.tar.gz` unpacked in `~/clipper-bench/l3.2-linux`:
**287 passed, 19 skipped (Windows only), none failed; Playwright with Chromium 39 passed** (the first run's 2 failures were Chromium's
clipboard permission in the Ctrl+V check; the check now grants it, and the candidate was rebuilt with it). Screens in
`.local/evidence/l3.2-20261208/web-linux/screens`.

**My data:** backed up before my check in `.local/backup-before-l3.2-20261208`.

**Done (2026-12-08, D159).** Not checked by hand on the Kubuntu PC. Not
checked at all: a real link download on Linux, real audio played in the browser (the checks use the fakes' samples), a large real upload.

## Slice L3.1 · Categories, templates and settings in the web client · 2026-12-08 · done (D155), committed `e4902ee`

Built on L2 (D149), commit `730539c`, candidate `artifacts/candidates/l2`, with the [audit](reports/L3.1-AUDIT-20261208.md)
and the [mockups](../design/l3.1-web-20261208/README.md): 131 A (D150), Ajustes with General, Procesado and Biblioteca only (D151), and the
eight behavior points as written (D152), among them that the browser does not open a project in the Engine in L3.1.

**Built:** candidate `artifacts/candidates/l3.1` (0.13.0) for Windows and `l3.1-linux.tar.gz`, cumulative over L2; design in Technical
Architecture §19. The Engine, the Host and the Desktop are unchanged; no new endpoint.

- **The web client:** Categorías (31 A, the desktop's view models ported one to one in `categories/model.ts`, with the pending edit sent on
  `pagehide` and a tab with nothing pending taking another tab's saved text), a project's page with «Resumen» and «Ajustes del proyecto»
  (33 B with «Cambiar plantilla» and the deleted-template banner), opened from Projects with «Abrir proyecto», a double click or Enter,
  and Ajustes (15 B with 35 B). Projects' library panel keeps only «Abrir en el Explorador» (D152). No new catalog key: every text
  already existed for the desktop.
- **Generated contracts:** the generator also writes `double`/`bool` constants and `VoiceStrictnessSteps`.
- **Fixture:** a `templates` scenario (Squire Boy edited while a later Clipper brings version 2, a user template, a project whose template
  was deleted).

**Tests:** suite 301; Windows (the candidate's Release run) 294 passed, 7 skipped (Linux only), none failed. Playwright 31 checks (12 new
for L3.1 plus L2's, one L2 check moved to Ajustes), all passed on Windows with Firefox against the candidate, in Spanish and English;
screens in `.local/evidence/l3.1-20261208/web-windows/screens`.

**Review** of the changes: 2 important findings (a save when the tab only hides went outside the save chain, so an older text
could win, a refused name or an edit after «Usar» was lost; Ajustes could save the defaults over the stored values before they loaded),
8 minor and some nits. Addressed: the hidden tab saves through the chain and only closing uses keepalive, Procesado takes no change until
loaded, a late template read no longer rolls back a save, project switches show only the latest answer, a failed suggestions load no
longer blocks the page, a failed first project load offers «Reintentar», non-Host failures show in the dialogs, chips are plain buttons and
«Copia de otra plantilla» is reachable by keyboard, and a check that the project page sends no `/open` or `/close`. Kept as limits
(NEXT_STEPS): two tabs editing different text fields of one category, a refused name sent while the tab closes.

**Linux, on the Kubuntu PC (2026-12-08, live-executed over SSH):** `l3.1-linux.tar.gz` unpacked in `~/clipper-bench/l3.1-linux`:
**282 passed, 19 skipped (Windows only), none failed; Playwright with Chromium 31 passed** (Playwright's Chromium downloaded again after the
L2 incident). Screens in `.local/evidence/l3.1-20261208/web-linux/screens`.

**My check, first part (2026-12-08):** on Windows with my data I first saw `l2`'s web Host still open (a launch found it and
opened another tab of it, as D148 point 2 says); once it closed, `l3.1` opened and showed the categories correctly. I then chose one click
to open a project and no side panel, in both clients (D153), and a shorter wait than 5 minutes before the browser version closes: 30 s
(D154). Built into the same candidate: Projects without its side detail in the web client and the Desktop (the Desktop checked by
`tools/ui-render`, its click not driven by a test), the Host's 30 s, the idle-stop event in seconds in both catalogs. The rebuilt `l3.1`: suite 294/0 on Windows and 282/0 on the Kubuntu PC, Playwright 31/31 on both (the first Linux build kept in `~/clipper-bench/l3.1-linux-first`).

**Done** on the rebuilt candidate (D155). My application database was backed up in `.local/backup-before-l3.1-20261208` (SQLite's online backup of
`clipper.db`, integrity checked, 4 templates) while `l2`'s web Host was open on my data folder (19:11 UTC).

## Slice L2 · Web client foundation · 2026-12-08 · done (D149), committed `730539c`

Built on L1 and L0 (D146), commit `a110a2a`, candidate `artifacts/candidates/l1.1`, with the
[audit](reports/L2-AUDIT-20261208.md) and the [mockups](../design/l2-web-20261208/README.md): 121 A, 122 A (no second
instance, with a notice saying so) and 123 A (D147), and the eleven behavior points as written (D148).

**Built:** candidate `artifacts/candidates/l2` (0.12.0) for Windows, with the web client in `web\` and the shortcut «CrossVoice Clipper en
el navegador», and `l2-linux.tar.gz` with the Host, the web client, the tests, `clipper-web.sh` and the Playwright checks
(`run-web-checks.sh`); design in Technical Architecture §18:

- **The web client** (`src/CrossVoiceClipper.Web`, React 19 and TypeScript with Vite, the versions of CrossVoice Overlay's web tools): the shell,
  the first start (11 A, 22 B), Models (21 A with 23 A) and Projects (01 B, 12 B, 13 A with 32 B, 14 A, 15 C, 16 A), the folder browser
  (121 A), reconnecting and a closed Clipper (123 A). Every other section and opening a project come with L3 (D148 point 9). The Models
  page and the first start's download were ported from the Desktop's ViewModels.
- **Generated types and catalogs:** `CrossVoiceClipper.Tests --generate-web` writes the contracts by reflection and the catalogs from the
  `.resx` files; maintained tests catch a stale file, a missing key and literal text in the web code. 63 new keys in both catalogs (1,829 each)
  (`tools/localization/l2_strings.py`, `l2_models_strings.py`).
- **The Host:** serves the web client with a content security policy; the launch address carries a one-time code (60 s); one Clipper per
  data folder (`host.lock` and `host.json`, the typed `host.data_in_use`); `/control/*` for launchers; the web Host's own stop after 5
  minutes without tabs, launches or work (D144); the folder browser's endpoints; the events on a WebSocket for the web client; long calls
  for a library change and a model import; `HostProgram` with `--open` (exit code 4 where the desktop is open).
- **The Desktop:** `--web` is the Windows launcher (the loading screen while the web Host starts); the 122 A notices both ways.

**Tests:** 301 in the suite. Windows (the candidate's Release run): 294 passed, 7 skipped (Linux only), none failed; 22 new web tests
plus the L1 loopback test changed from a key to a one-time code (stronger: single use, expiry, the key refused). Playwright on
Windows (Firefox, headless): 19 checks passed (first start, Projects, Models, the folder browser, lifetime with seven tabs, reconnecting
and closed), in Spanish and English, with their screens in `.local/evidence/l2-20261208/web-windows/screens`.

**Review** of the changes: 3 important findings (six tabs blocked every tab's calls; the web Host left its note and launchers
trusted whatever answered on its port; Firefox gives up on requests longer than 300 s), 8 minor and some nits, all addressed: events on a
WebSocket, the Host disposed at its end and launchers checking the process, a 204 and the launch address's form, long calls, a waiting
launch keeping the Host, the 122 A notice only for the browser version, the note's write retried, the reconnection's polling restarted
and given a time limit, a first start finished in another tab, the folder browser's drive parents and late listings, Linux texts
(`Common.LibraryFolder.Linux`, `Error.<code>.Linux.Help`), tests of the command line, the WebSocket, the long calls, a waiting launch and
seven tabs. Kept as a limit: the key check does not see keys chosen with a condition (both catalogs have every key, checked once).

**Linux, on the Kubuntu PC (2026-12-08, live-executed over SSH):** the first `l2` build failed 2 suite tests and 2 web
checks, all real (a case-only folder name allowed, a folder without permission listed as empty, tabs waiting for SIGTERM's shutdown
timeout), fixed. The rebuilt `l2`: **282 passed, 19 skipped (Windows only), none failed; Playwright with Chromium 19 passed**. The web
client renders as on Windows (Noto Sans, the XDG folders and the PC's mounts in the folder browser).

**Incident on the Kubuntu PC (2026-12-08):** after those runs, a one-line SSH check of the launcher ran `rm -rf "" .*` in my home
folder: an `&` put the `cd` and the variable of the temporary folder in a background subshell, and the cleanup ran with the variable
empty. It deleted the hidden files and folders of `/home/user` that it could (at least `~/.ssh/authorized_keys`, so SSH with the key
stopped working; `.config`, `.local`, `.cache` and the shell's files are likely gone; what was being written at that moment stayed).
Folders without a leading dot (`~/clipper-bench`, `~/snap`, Documents, Videos) were not matched. I stopped every action on that PC.
Lesson recorded: no `rm` with an unguarded variable over SSH.

**My check:** my application data was backed up in `.local/backup-before-l2-20261208` (`clipper.db`, identical by SHA-256).
Done on 2026-12-08 after the checks below (D149).

- **The Kubuntu PC restored (2026-12-08):** I gave back the SSH key and restored the shell's files from `/etc/skel`; `~/.config` and
  most of `~/.local/share` were gone, and KDE recreated its defaults at my next login, and the desktop was fine. `~/clipper-bench`
  and `~/snap` were intact.
- **My check on the Kubuntu PC, first part (2026-12-08):** `clipper-web.sh` opened Firefox on the first start, and the real Linux
  model download started from the browser.
- **My check on Windows (2026-12-08):** with my data folder (`.local/my-check-s1`), `l2`'s desktop app opened as `l1`; the
  browser version launched while it was open showed the 122 A notice and opened no tab, as chosen (I first expected it to go to the
  browser; D147 explains why it does not); with the desktop app closed, `Desktop.exe --web` opened a tab with my projects;
  then Projects, Models and the desktop app opened beside the browser version, and the browser version's notice
  showed. Checked by hand: the Windows launcher, the web client with my data and both 122 A notices.

## Slices L1 and L0 · Portable Engine and Host, Linux bench · 2026-12-08 · done (D146), committed `a110a2a`

The first slice of the Linux and web milestone (D140), started on S10 (D139), commit `caf9272`, candidate
`artifacts/candidates/s10` (0.10.0). A read-only [audit](reports/L1-AUDIT-20261208.md) took the Windows ties from a `net10.0` analyzer
build (17 warnings in 5 places) and from the source (the P/Invokes, names, paths and drivers the analyzer does not see). Besides the
earlier audit's twelve ties it found the registry's Windows version in reports, Linux's three-part driver versions (every Linux card
would have been «driver too old»), the report redactor's blindness to Linux paths, and that S9's volume check would throw on Linux.
No open questions: every choice follows D140–D145 or is technical (§7 of the audit).

**Built:** candidate `artifacts/candidates/l1` (0.11.0) for Windows, behavior unchanged, and `artifacts/candidates/l1-linux` with
`l1-linux.tar.gz` for the Kubuntu PC; design in Technical Architecture §17:

- **Targets:** the Engine, the Host and the tests on `net10.0`; the Desktop and `tools/ui-render` on `net10.0-windows`. Built with
  warnings as errors and no platform warning; the Windows-only code is marked and reached only on Windows.
- **Adapters, chosen by the OS at start:** children die with the Host (job object; `setpriv --pdeathsig KILL` from one long-lived
  thread), the freedesktop.org Trash in place of the Recycle Bin, hard links and link counts through libc, volumes as mount points,
  free space and the «drive» in messages, `nvidia-smi` and the driver floor per OS (570.124.06 on Linux) with versions compared part by
  part, GPU memory from nvidia-smi's compute processes, program names and tar.gz/tar.xz archives with execute bits, the null device
  for pip, the engine's CUDA libraries on `LD_LIBRARY_PATH`, XDG's documents folder for exports, and the OS in reports
  (`linuxVersion` beside Windows' unchanged `windowsVersion`).
- **Two latent Linux bugs fixed:** file names follow Windows' rules on every OS (a character «Mando: S1» is refused on Linux too, so
  exports copy to Overlay on Windows); the volume of a library move is the mount point, so a move across mounts is copied.
- **The report redactor** replaces Linux paths, the home and the XDG folders, and the Linux user and computer.
- **The model catalog per OS:** the Windows packages keep S10's fingerprints (no Windows installation reinstalls anything); Linux has
  its own interpreter, 60 wheels (4.10 GB, torch cu128 with its `nvidia-*` wheels, resolved by `tools/models/pip_linux.py`),
  llama-server's Ubuntu Vulkan build, FFmpeg's 9.0.2 branch from BtbN, Deno and `yt-dlp_linux`. The llama.cpp, FFmpeg and Deno
  archives were downloaded once and match their pins; nothing was installed or run.
- **The loopback transport** beside the named pipe (`--web`, always on Linux): 127.0.0.1 on a random port, a per-start key given once
  through the launch address and then kept in an HttpOnly, SameSite=Strict cookie, Host and Origin checks, no CORS.
- **Tests:** the suite builds and runs on both OSes; its Hosts use the named pipe on Windows, as before, and the loopback transport
  elsewhere. Six tests of what only Windows does are marked and skipped on Linux: its Recycle Bin and volume identities, and
  four that rely on Windows refusing to rename or move a file another program holds open (Linux allows it); the move's undo has
  a Linux form (a folder without write permission cannot move).

**Tests:** 285: 279 run on Windows and 269 on Linux. On Windows (the candidate's Release run) 279 passed and 6 skipped (Linux only): the 263
inherited, unchanged in what they check on Windows; the OS-independent half of the M4 test; 15 new on any OS (name rules, mount
points, the documents folder and `os-release`, driver versions, nvidia-smi's processes, the Trash's layout, the Linux archives, the
CUDA library path, the parent-death wrapper, yt-dlp's Linux line, the catalog per OS with S10's fingerprints, Linux paths in reports,
the loopback transport's protections, a loopback Host end to end, one transport per Host); and 6 for Linux only (the system calls,
the Trash with real mounts, a child killed with its parent, the Linux forms of the blocked rename, permanent delete and library move).
One S9 test failed once in a full run (a permanent delete finished in the background, checked at once; 15 of 15 alone): it now waits
up to 10 s for that background delete. `tools/ui-render` renders every slice's screens (217 shots, S2–S10) with no problem, and the
Windows candidate has the same files as `s10`.

**Review** of the changes: 2 important findings, 6 minor and 4 nits, all addressed except where noted:
`tools/ui-render` no longer compiled (it is not in the solution; fixed, and its version-notice release now follows the build's
version); an inherited test marked a file hidden with Windows' attribute, which Linux does not have (a dot-file there); a missing or
non-executable program started through setpriv would not fail as on Windows (now checked first); llama-server's key on the command
line, readable by every Linux user (now `LLAMA_API_KEY`, and llama-server's folder on the library path; `--live-provision` checks a
request without the key is refused); llama.cpp's folder found at any depth; `Sec-Fetch-Site` refuses a page on another port of
127.0.0.1; the redactor's Linux rules ran on Windows reports too (now Linux only, so Windows reads as at S10) and missed «~/…» and
«file:///…»; a btrfs subvolume shares a mount point (the device is compared too); tests of the system calls themselves on Linux
(volumes, links, real paths, the Trash with real mounts, a child killed with its parent, a program that cannot start) and Linux forms
of the blocked rename and permanent delete; the M4 test's half that does not depend on Windows runs on every OS; the Trash's link
rule only for the shared `.Trash`; its relative path from the real path; the Desktop's build no longer copies the Host's RID folders.
Kept as limits: the launch address stays valid for the Host's life (a one-time token is L2's launcher's choice); the permission tests
need a normal user (not root); SharpCompress's own archive errors are not typed (every archive is verified by SHA-256 first).

**Linux, on the Kubuntu PC (2026-12-08, live-executed over SSH):** Kubuntu 26.04.1 LTS, glibc 2.43, an RTX 3080 Ti
(12 GB, NVIDIA 620.73.04), set up by me from the [setup steps](reports/L0-KUBUNTU-SETUP-20261208.md).

- **The suite:** the first run of `l1` gave 256 passed, 23 failed, 6 skipped; every test of the system itself passed (volumes, links,
  real paths, free space, `setpriv`'s parent-death signal, the Trash with the system's mounts, the loopback Host). The failures were
  the tests': the fake engine installer did not make Linux's `python/bin` (13 model tests), and the ten checks of the Desktop's
  source looked for a repository the Linux build does not carry; those now run on Windows only, where the Desktop is built.
  Candidate `l1.1` (0.11.0, the same product as `l1`, its Windows files differing only by the commit stamped in the version):
  279 passed and 6 skipped on Windows, **269 passed and 16 skipped on Linux, none failed**.
- **The engine (`--live-provision`):** from an empty data folder, 9.33 GB downloaded, verified and installed in 202 s, 13.3 GB kept;
  the engine check passed on the GPU (torch 2.8.0+cu128 with its CUDA libraries from the wheels); Qwen 3.5 4B loaded on Vulkan in
  4.8 s with 2.87 GB of GPU memory, read from nvidia-smi's compute processes; llama-server refused a request without its key.
- **S5's chain (`--live-extraction`)** on my two Tarkov videos: prepared in 23 s and extracted in 252 s into 215 clips, 72
  published and 143 pending, no file failed, no master missing (`s8.2` on the RTX 5090 gave 211, 84 and 127 in 178 s).
- **Not verified:** Ubuntu 24.04 (glibc 2.39), the Trash as the desktop's file manager shows it, and a link download with Deno and
  yt-dlp on Linux (installed and verified, not run).

**My check:** my application data was backed up in `.local/backup-before-l1-20261208` (`clipper.db`, `desktop.json`); L1 changes
no database. I was to run `l1` on 2026-12-08 with my data on Windows as I run `s10` (title 0.11.0, no new download on the Models
page, an extraction and the Library as in `s10`, my Windows version in «Enviar informe»).

- **My check of `l1` on Windows (2026-12-08):** everything worked. Checked by hand: the Windows desktop app's behavior is
  unchanged in my use. My diagnostics show the 0.11.0 Host started three times and the version notice up to date, with no error;
  my application database was not changed. Closing L1 waits for the Linux evidence on the Kubuntu PC (ROADMAP L1's candidate).
- **Commit (2026-12-08):** L1 with the D140–D145 documents and the Linux and web audit and plan, as
  `3cee882` (87 files, staged by path). Then the [Kubuntu setup steps](reports/L0-KUBUNTU-SETUP-20261208.md) for L0;
  I installed Kubuntu with them and set up the SSH key.
- **Closed:** **L1 is done with `l1.1` (0.11.0), and L0 with its [bench report](reports/L0-LINUX-BENCH-20261208.md) (D146)**.

## Slice S10 · Error reports and version notice · 2026-12-08 · done (D139), committed `caf9272`

I started slice S10 after closing S9. Baseline: S9 (D132), commit `11806cf`, candidate
`artifacts/candidates/s9` (0.9.0). A read-only [audit](reports/S10-AUDIT-20261207.md) read Clipper's diagnostics and Overlay's
reports and version notice. Decisions at the start: Clipper is published on GitHub (code and releases) and on the website, not on
Steam (D133); reports need no account (D134); they are written as in Overlay, with the errors and warnings of the last 7 days (D135);
the version notice reads the latest GitHub release (D136); the final check sends one real report (D137). From the
[S10 mockups](../design/s10-reports-20261207/README.md) I kept 101 A, 102 B and 103 A (D138).

**Built:** candidate `artifacts/candidates/s10`, version 0.10.0, no schema change, design in Technical Architecture §16:

- **«Incidencias»** at the bottom of the sidebar, with the errors since the diagnostics window was last opened; the diagnostics window's
  «Enviar informe» and its report form (102 B). Since S11.4b (D197) Clipper sends no report: the form and its sending are gone, and
  «Informar en GitHub» copies the diagnostics instead.
- **Privacy (D33):** names (projects, sources, files, links, characters, templates, categories, profiles), the known folders, the
  Windows user and computer, and any other path are replaced; the detail of extraction, clip, voice and link events, of a few tool
  failures, and any detail that names a tool or quotes the inference process's reply is left out. No audio, transcripts, voice data or
  tool logs are read.
- **Version notice (103 A):** four seconds after the first page, one anonymous read of the latest GitHub release (or of
  `CROSSVOICE_CLIPPER_RELEASES_URL`); a newer version shows next to the caption's version with «Descargar», which opens the release's
  page. The repository did not exist yet, so the candidate read only a test address.

**Tests:** 263 of 263 (250 inherited, 13 new: replacement, tool texts and transcripts, paths with spaces, the report and its checks,
whole-character cuts, the Host's routes, the update check, the catalogs). `tools/ui-render --s10` rendered the screens in Spanish and
English and checked them for the transcript and the names they must not hold. Fixed before closing: a path with spaces inside a detail
was only partly replaced (quoted paths are now taken whole, unquoted ones end at a file's extension or, for a folder, at the line's
end); tool texts recognized only by code (now also by what they quote, and `source.disk_full`); errors seen in the open diagnostics
window counted again; «Current» not recorded.

**My check:** my application data was backed up in `.local/backup-before-s10-20261207` (`clipper.db`, `desktop.json`); S10
changes no project database. A test release file is in `.local/test-media/s10-update/latest.json` (version 0.11.0).

- **My check of `s10` (2026-12-07):** I tried the candidate with my data and the test release file; it looked right.
- **Test report (D137), 2026-12-08:** I sent one from `s10` with my data and saw it arrive. Checked by hand. The candidate was rebuilt
  afterwards with whole-character cuts, not sent again.
- **Done (2026-12-08, D139):** S10 closed with candidate `s10` (0.10.0).

## Slice S9 · Robustness, retention and performance · 2026-12-07 · done (D132), committed `11806cf`

I opened slice S9 after reading the list of what was left (S9–S11). Baseline: `s8.3` (D126), commit
`524e84d`, candidate `artifacts/candidates/s8.3` (0.8.3). A read-only [audit](reports/S9-AUDIT-20261207.md) listed what grows
without bound, what a closed Clipper leaves behind, what was hashed again, the recovery paths of the prototype audit and the
technical text that reached the interface. Decisions at the start: the undo history is kept 7 days (D127), acquisition stays with the open
project (D128), a file with several audio tracks asks which one when it is added (D129), and the classifier may change if no model
gets worse (D130). From the [S9 mockups](../design/s9-robustness-20261207/README.md) I kept 91 A, with the eleven
behavior points and the nine notices of sheet 93 (D131).

**Built:** candidate `artifacts/candidates/s9`, version 0.9.0, project schema 9, design in Technical Architecture §15:

- **Retention:** edits past 7 days and what nothing names (masters, history folders, audio copies, aside folders) go at a project's
  open; databases mostly free are compacted; 20 exports kept; cut-short deletes and case-only renames put right; model-store
  leftovers removed at start; a day's diagnostics capped and tool logs rotated; yt-dlp without a cache.
- **Recovery:** a journal puts right a library move interrupted by a closed Clipper (undone before the switch, finished after it,
  told once on Projects); volumes compared by identity; the Recycle Bin without Windows' prompt, refusing a delete that would be
  permanent; what the model answered for a file not stored yet and its «Modelo local» box kept across a restart; the open project
  opened again after a Host restart from any page.
- **Hashing:** an unchanged original is not hashed again on a retry or after a restart; a verified download is not verified again.
- **Classification (D130):** lines go as their text, sentences numbered only when there are several
  ([measurement](reports/S9-CLASSIFIER-FORMAT-20261207.md)): on S5's fixtures the 4B publishes 71 right instead of 57 (32 wrong, as
  before), Qwen4 71 instead of 63, Qwen3.6 57 instead of 55 with 8 wrong instead of 13; on a copy of «Thomas Sowell» 12 quotes span
  several sentences instead of 8. The reason an answer was asked again is logged.
- **Audio tracks (D129, D131):** the «Añadir fuente» step with each track and «Escuchar», also for drops and pastes; a folder by
  language, a file without it on its main track with a note in its row; the track used in the preview.
- **Messages (sheet 93):** «Ver diagnóstico» after errors that point there, «Reintentar» repeating a failed rejection or undo, a
  banner for failures outside any action, a plain start-failure message, measured GPU memory, no literal «{name}», a save that cannot
  write its audio as a storage error.

**Review** of the changes: 14 findings, all addressed: a library sweep that took any folder containing «.deleting-»
for Clipper's (now only its exact generated suffix), a move between paths of one volume with different roots (now copied), the
classifier's memory coming back after a whole Library was extracted again (now read, installed and stored under the Engine's lock
in the allowed order, with the classifier's version in its key), the move's recovery running in the constructor and able to stop the
start (now never throwing, deletes in the background, journal kept while a folder is unreachable or a step fails, notice only when
something was done), aside folders recycled while rows still named their copies (now returned; a failed removal puts them back),
sweeps that could still fail the open, the restored count when the box is trimmed, placeholders removed from user values, a failed
track probe blocking an add, banners for unobserved tasks (now recorded only), unregistered imported folders removed without a cut-short
copy (now kept and recorded), and the main-track note without its reason. Kept as a limit: `VACUUM` at a project's open holds the
Engine's lock while it runs (only when a quarter of the file is free pages).

**Not done in S9:** the quiet voices' second transcription pass. It changes the preparation, so every file of every project would be
prepared again; it needs its own measurement and my call (NEXT_STEPS).

**My check:** my project databases were backed up in `.local/backup-before-s9-20261207`; a read-only check found nothing in my
projects that the new sweeps would remove.

- **Audio track step, checked by hand (2026-12-07):** with two generated test videos (`.local/test-media/s9-tracks-20261207`: one with an
  English and a Spanish track, one with only English, Windows voices) I checked the step in `s9` and found it correct.
- **Error messages:** I went through the [sheet of the 116 messages](reports/S9-ERROR-MESSAGES-20261207.md);
  no message was changed.
- **Closed:** **S9 is done (D132)** with `artifacts/candidates/s9` (0.9.0), committed as `11806cf`.

## Candidate s8.3 · Retry every failed source · 2026-12-06 · done (D126), committed `8b0a006`

On top of `s8.2`, the project banner of a finished extraction with failed files shows «Reintentar las N fuentes»
(D125). It puts every failed file back in the queue, leaves the extracted ones alone, and tries the language model again
when the queue is running. With failed files and a reason other than the model that blocks «Extraer», it is refused with
that reason. My Mandalorian had 25 failed files from `s8` and no button to relaunch them. API
`/extraction/retry-failed`; candidate `artifacts/candidates/s8.3`, version 0.8.3.
- **Automated:** 228 of 228 tests, two of them new. The inherited `--s5` render now checks the button in every state and
  its call to the Host, and it and `--s8.1` show no problems.
- **Review:** a review of the changes found five low issues, all fixed.
- **My use (2026-12-06):** I pressed the button on Mandalorian. My events show all 25 files retried and extracted
  with Qwen4 in 10 minutes, into 315 clips: 106 published and 209 to review. Before, I had 821 with Qwen3.6.
- **Qwen3.6 against Qwen4 on my Mandalorian** (live-executed on isolated copies, not listened to;
  [report](reports/S8.3-MANDALORIAN-MODELS-20261206.md)): with the same code, template, phrases and voice:
  - Qwen3.6 gives 402 clips, 69 published and 333 to review;
  - Qwen4 gives 315, 106 published and 209 to review.

  Qwen4's fewer clips are review clips that Qwen3.6's own check had rejected. The 821 clips cannot be reproduced: they
  probably also held clips from older rules and from sound categories my template no longer has (the 2026-11-20 backup
  holds 287 of them).
- **Closed (2026-12-07):** **`s8.3` is done (D126)**, and with it `s8.1` and `s8.2`, which it contains; Qwen4's Mandalorian
  clips are good.

## Candidate s8.2 · llama.cpp b13030 for Qwen4 · 2026-12-06 · done with s8.3 (D126), committed `8b0a006`

On top of `s8.1`, I chose to update the pinned llama.cpp so my Qwen4-35B-A3B loads (D124): b13030 replaces
b12503 in the catalog, and only llama-server (about 39 MB) is downloaded again, followed by the engine check (about
30 s); candidate `artifacts/candidates/s8.2`, version 0.8.2, 226 tests, a review of the changes with no high or medium
finding. Live on the RTX 5090: the engine check and Qwen 3.5 4B as before; S5's live extraction passes;
my Qwen4 loads on Vulkan (14.7 GB of GPU memory) and extracted a copy of «Thomas Sowell» into 41 clips, 38 published,
in 100 s ([log](EXPERIMENT_LOG.md)). When I open `s8.2`, Clipper downloads llama-server into my store first.

**Which model classifies best** (I chose to measure before extracting Mandalorian; fixture-tested, not listened
to; [report](reports/S8.2-MODEL-CLASSIFICATION-20261206.md)). Clipper's own classifier ran on S5's 180 labeled clips and
280 excerpt lines.
- **Qwen4-35B-A3B-UD-IQ2_M:** 63 of 166 published right and 14 wrong. Qwen3.6-35B-A3B Q4_K_M: 55 and 13. Qwen4 needed
  13.7 GiB against 19.8 GiB, in about the same time; its lead is suggestive, not conclusive (15 clips only it got right,
  7 only Qwen3.6).
- **Qwen3.8-27B Q6_K:** 62 right and 19 wrong, 2.6 times slower.
- **The recommended Qwen 3.5 4B:** 57 right and 32 wrong, with 27 answers asked again, all word spans past the line's
  end. It is clearly worse than S5's 85 right with the earlier prompt; cause not measured.

## Candidate s8.1 · Split models and models that do not load · 2026-12-06 · done with s8.3 (D126), committed `8b0a006`

A correction after S8. Baseline: S8 (D122), commit `e394df0`, candidate
`artifacts/candidates/s8` (0.8.0). My imported Qwen4-35B-A3B-UD-IQ2_M comes in two files and S1's import had taken only
the one I chose, so it could not load.

**Built:** candidate `artifacts/candidates/s8.1`, version 0.8.1. Choosing any part of a split model
(`name-00001-of-0000N.gguf`) imports every part; a missing part is refused with its name; a model in one file keeps its
identity; an imported model lacking a part says «Faltan archivos», cannot be used and can be removed while not active
(Technical Architecture §8). 222 tests pass; the live check loaded a split Qwen 3.5 4B with the real llama-server;
off-screen renders of the Models page in both languages; a review's three findings fixed and three low
limits recorded ([log](EXPERIMENT_LOG.md)).

**Qwen4 does not load in Clipper yet:** with every part imported, llama-server b12503 refuses its tokenizer
(`unknown pre-tokenizer type: 'qwen4'`). Updating the pinned llama.cpp is my call (NEXT_STEPS).

**My data:** my entry from `s8` (`imported-01099c649b59`, only the first part, active) shows «Faltan archivos»
in `s8.1`. To remove it: choose another model with «Usar», then «Quitar». Nothing was changed in my data folder.

**My check (2026-12-06):** in `s8.1` I removed the old entry, imported the model again (whole, «Qwen4-35B-A3B-UD-IQ2_M»),
activated it and extracted Mandalorian: llama-server refused the `qwen4` tokenizer 76 times in 90 s and all 25 files
ended failed (`models.llm_load_failed`), as expected. Read-only, my events show that earlier, in `s8` at 14:33, I had run
«Volver a extraer toda la Biblioteca» deleting everything (821 clips removed, none kept), whose extraction failed too
(only the first part then) and was cancelled. My Mandalorian Library is empty; its phrases (7,311), preparations and
voice are intact, so extracting with a model that loads makes the clips again; reviews made before the deletion are gone
(the 2026-11-20 backup holds 707 clips and 1 edit).

**Second change, after that check:** «Volver a extraer toda la Biblioteca» loads the active model before
deleting anything and refuses with the reason when it cannot; the queue pauses once when the model does not load,
without failing the files, and the Extraction tab says why in red with «Ir a Modelos» (Technical Architecture §12, §13).
226 tests pass; live on an isolated copy of «Thomas Sowell» with my Qwen4 the request deleted nothing and the queue
paused after one load, and Qwen 3.5 4B then went on; renders in both languages; a review's six findings
fixed ([log](EXPERIMENT_LOG.md)).

## Slice S8 · Exports · 2026-11-20 · done (D122)

I started slice S8. Baseline: S7 (D115), commit `e2f3fa7`, candidate
`artifacts/candidates/s7.1` (0.7.1). Before anything was designed, Overlay's `.cvo` import was read from its
source and from my Squire Boy export ([contract check](reports/S8-CVO-CONTRACT-20261120.md); read-only,
nothing in Overlay was run): a new producer writes manifest 7 with Profile 8 and its audio as Ogg Opus; pages,
Voicelines and variants have no limit except the Tactical style's 12 Voicelines per page; a clip longer than 10 s
leaves the imported Profile in review; Overlay's Opus is 96 kbps VBR, complexity 10, 20 ms frames. At the
start, I chose: one page in the Classic style (D116), one global export folder with a subfolder per
project and profile (D117), exporting again synchronizes the folder (D118), and file names with the words of a
name joined and without accents (D119).

From the [S8 mockups](../design/s8-exports-20261120/README.md) I kept 81 B and 82 B (D120) and the
sixteen behavior points with two changes: every active category becomes a Voiceline, empty ones too, and clips over
10 s go into the `.cvo` for Overlay to ask for a trim (D121).

**Built** (design in Technical Architecture §14): candidate `artifacts/candidates/s8`, version 0.8.0, built by
`tools/candidate/Build-Candidate.ps1` with 219 tests passing in Release.

- Engine: export profiles (application schema 7) with the four built-in ones, the export folder, the plan (published
  clips only, stable numbers per folder that follow S7's edits and are never reused), audio folders synchronized with
  temporary files, the catalog in JSON and CSV and the Recycle Bin, and the `.cvo` writer (7z with LZMA2 through
  SharpCompress 0.50.5, manifest 7, Profile 8, Classic, Ogg Opus with Overlay's parameters through FFmpeg). Project
  schema 8 (`export_files`, `export_numbers`, `exports`); an S7 reader refuses a project S8 has written.
- Host: `/api/exports/...` and `/api/projects/{id}/export...`; new `export.*` error codes.
- Desktop: «Exportación» in the side navigation (82 B, the profiles table and its dialog), the project's «Exportación»
  tab (81 B) and the export folder in Ajustes; 154 new keys in both catalogs (`tools/localization/s8_strings.py`).
- Tests: 21 new (names, profiles, folder, a WAV folder with its catalog, synchronizing again with stable numbers and
  files changed outside Clipper, one character's export, a `.cvo` read back with the library Overlay uses, a long clip,
  cancelling a folder and a `.cvo`, an S7 project migrating, the Host's routes, and the review's cases: a reassigned clip
  and a removed character, a file in use, an export stopped halfway, an unexpected failure, colliding and non-Latin
  names, a renamed clip, the CSV in both languages, the export folder and reserved names); three inherited migration
  tests drop S8's tables in their simulated old schemas, as they did for S7's.
- A review of the changes found 13 issues, all fixed ([log](EXPERIMENT_LOG.md)); the live export and the Overlay check
  were repeated after the fixes.
- Live on a copy of my Mandalorian project: every profile exports its 72 published clips in 0.4–1.9 s and a
  second export writes nothing; the installed Overlay's own import code accepts the `.cvo` (one page, 31 Voicelines,
  10 empty, 72 Opus variants) and my Squire Boy export as a control
  ([log](EXPERIMENT_LOG.md), `research/s8-exports/OverlayImportCheck`).
- Off-screen renders of 81 B, 82 B and sheet 83 in Spanish and English with no missing key or binding error
  (`tools/ui-render --s8`, `.local/evidence/s8-20261120/desktop`).
- My databases were backed up in `.local/backup-before-s8-20261120` before the candidate migrates them to
  schema 8.

**My check, first start (2026-11-20):** launched with a relative `CROSSVOICE_CLIPPER_DATA` (as I wrote the
command), the Host, which starts in the candidate's folder, used a new empty data folder there: first start and models
downloading from zero. My data and projects were not touched. The Desktop and the Host now make the data folder
absolute; `s8` was rebuilt with that change (without the test run, which had passed whole on the same code) and the stray
folder deleted.

**My check, `.cvo` into Overlay (2026-11-20):** I exported «Thomas Sowell» as `Thomas.cvo` and imported it into
Overlay. The installed Overlay's import code accepts the package (checked again from my file); Overlay staged it and held
it for review with 12 blocking items, all «the selected audio lasts more than 10 seconds» (my quotes reach 14 s; my
clip limit in Clipper is 30 s), as D121 point 4 allowed. Overlay's «Review imported Profile» did not show the staged
Profile, so it could not be completed there; I take that up separately in CrossVoice Overlay. Done
(D122) and committed with D116–D122.

## Slice S7 · Editing in the Library · 2026-11-20 · done (D115)

I started slice S7 (S6 joined S5, D96). Baseline: S5 (D107), commit `6fd0b20`,
candidate `artifacts/candidates/s5.1` (0.6.1). At the start, I chose: a rejected clip goes to a
«Rechazados» filter and can be recovered (D108); extracting a whole Library again offers, every time, keeping
what the user reviewed or deleting everything (D109); corrections in the Library do not teach the Clipper in
S7, and my review is replayed by scripts to decide rule changes (D110). From the
[S7 mockups](../design/s7-library-editing-20261119/README.md) I kept 71 A (D111) and the sixteen behavior
points with the prototype's context (D112), and added a draggable divider between the table and the editor
(D113).

**Built** (design in Technical Architecture §13): candidate `artifacts/candidates/s7`, version 0.7.0, by
`tools/candidate/Build-Candidate.ps1 -Name s7` from HEAD `6fd0b20` plus uncommitted work.
- **Editor (71 A):** the Library's right panel edits the chosen clip: waveform with the original edges, «Con
  contexto» (5 s each side, «‹ ›» up to 30 s), edges dragged into the context, «Dividir aquí» with draggable cut
  marks and one character and category per fragment, «Unir con el siguiente» (disabled with its reason),
  «Deshacer (n)», «Aprobar y siguiente», «Saltar», «Rechazar», «Guardar cambios» and «Recuperar». A failed save
  stays at the action with «Reintentar» and «Descartar los cambios»; leaving the project or the Clipper with a
  draft asks; a filter or the search never drops a draft. The table drops the source and duration columns.
- **Library:** «Rechazados» (D108) and a search over the text and translation; a notice and the project menu's
  «Reclasificar los pendientes…» (D22, D70, D83) and «Volver a extraer toda la Biblioteca…» with D109's dialog; a
  note with «Deshacer» after each decision; the divider (D113), kept in `desktop.json`.
- **Engine:** project schema 7 (`reviewed`, `category_hash`, `Rejected`, `clip_edits`); one call per decision,
  audio cut again from the project's copy (and cleaned again when the clip was cleaned); history with masters,
  undo across restarts; an extraction keeps published and rejected clips; reclassification in the extraction
  worker; one clip read by its id.
- **Other S7 items:** the Projects card counts voices; the Extraction list follows the running file until I
  scroll it.

Qualification:
- **Automated:** 194 of 194 tests (180 inherited, 14 new); 26 off-screen renders of 71 A, 72, 73 and 74 in Spanish
  and English with no binding error or missing text (`tools/ui-render --s7`).
- **Live (automated, no hands-on check):** `--live-editing` on an isolated copy of my Mandalorian project
  (707 clips, copied while my `s5.1` ran, never opened): choosing a clip about 2 ms, the Library 33 ms, context
  38 ms, approving 80 ms, trimming 127 ms, trimming a cleaned clip 3.3 s the first time and 0.2 s after; the copy
  came back as it was after every undo (EXPERIMENT_LOG).
- **Review:** 13 findings, all fixed, with tests for the confirmed Engine ones and render checks for
  the Desktop ones.
- **Backup:** my application and project databases (four projects) were copied with SQLite's online backup
  to `.local/backup-before-s7-20261120` before I open `s7`, which migrates them to schema 7.
- **s7.1 (my check of `s7`):** candidate `artifacts/candidates/s7.1` (0.7.1). In my new «Thomas Sowell» project the
  clips stopped before the end of their sentence (21 of 45) and quotes of several sentences were split: each word now
  goes to the model with its number and the part it gives is widened to whole sentences, and a category can span
  several sentences (D114). Measured live with my model on a copy: 3 of 37 clips cut instead of 21 of 45, and 8 whole
  quotes of several sentences with the option (EXPERIMENT_LOG). 199 of 199 tests.
- **Closed:** **S7 is done (D115)** with `artifacts/candidates/s7.1` (0.7.1), after my checks of `s7` and `s7.1`,
  where everything came out well. Replaying my review answers by scripts to decide
  rule changes (D110), «pocos clips» and the attribution of special sounds in multi-voice sources (D102) stay open
  (NEXT_STEPS).

## Slice S5 · Speech and special-sound extraction · 2026-11-19 · done (D107), committed `6fd0b20`

I started slice S5. Baseline: S4 (D95), commit `6543b2a`, candidate
`artifacts/candidates/s4.6` (0.5.6). Special sounds joined S5 before it opened (D96). At the
start, I chose: a read-only Library to hear the results (D97), an extraction the user starts
with «Extraer» that then takes later sources by itself (D98), noise reduction built in S5 on the GPU
(D99), and special-sound fixtures from public data plus a short check of real detections (D100).

The [S5 measurement](reports/S5-MEASUREMENT-20261119.md) (fixture-tested, plus my blind check of
45 windows of two Tarkov voice-line videos) led to classifying with English category texts, an explicit
«none» and a verification pass (D101), and to publishing a special sound by itself only with a certain
character (D102). For noise reduction (D99), MossFormer2_SE_48K beat DeepFilterNet3 on every objective
measure and in my blind listening (17 of 23), and is the model S5 uses (D103). A category without English is translated by the local LLM for classification (D104). From the
[S5 mockups](../design/s5-extraction-20261119/README.md) I kept 61 A and 62 A and the twelve behavior
points (D105); clips will be edited in the Library in S7, with no separate «Revisión» tab (D106).

**S5 is done (D107)** with `artifacts/candidates/s5.1`, version 0.6.1 (design in Technical Architecture
§12), built by `tools/candidate/Build-Candidate.ps1 -Name s5.1` from HEAD `6543b2a` plus uncommitted work. It
replaces `s5` (0.6.0), which I started checking with my Mandalorian project: I paused it for
the corrections that make `s5.1` (whole file names, files waiting for preparation marked as queued, the
totals' texts, and the prototype's model console inside the active file's row). Committed as `6fd0b20`
with D96–D107. Together they add:
- **Preparation, version 2:** words with their times kept per phrase, and the sound model (AST) run over each
  file in 2 s windows («Detectando sonidos»); every file is prepared again once, labels survive.
- **Extraction (61 A):** «Extraer» starts a queue that takes the open project's prepared files one at a time,
  later ones by themselves («nuevo»), with Pause, Resume and Cancel in the banner and four stages per file
  (Preparar, Clasificar, Limpiar ruido, Publicar). The local LLM classifies with English category texts, an
  explicit «none» and a check of each categorized part; special sounds come from the stored windows; noisy
  clips are cleaned by MossFormer2_SE_48K and their voice checked again; each clip is published or left
  pending with its reasons, its 48 kHz mono master written and its text translated into the interface
  language. «Reintentar» and «Volver a extraer» per file.
- **«Modelo local» box (my check of `s5`):** the row of the file being extracted shows the model's activity
  and each finished response (the fragment, its category or none, the model's literal reason and, for checks,
  whether it fits); a click closes it and the next files keep it closed until it is opened again.
- **Library (62 A), read-only:** filters by state, character, category and kind, the clips table and the
  chosen clip's detail with «Cómo se decidió», playing the masters. The «Revisión» tab is gone (D106); the
  Projects page counts clips and pending clips.
- **Models:** MossFormer2_SE_48K as `audio.denoise` in the catalog (its code vendored under Apache-2.0, in
  the notices), with `einops` and `rotary-embedding-torch` in the pinned inference packages.

Qualification:
- **Automated:** 180 of 180 tests (S5 adds the rules, the queue, storage, noise, translation, the API, the
  «Modelo local» box and the real classifier against a fake llama-server); Desktop screens rendered off-screen
  in both languages, the box and the queued files included.
- **Live (automated, no hands-on check):** `--live-extraction` on my two Tarkov voice-line videos
  with a store provisioned for this catalog: with `s5.1`'s code both files extracted in 214 s into 180 clips, 71
  published and 109 pending (157 speech, 23 special sounds pending by their group), every master present, every
  speech clip translated and 60 responses in each file's box (evidence in `.local/evidence/s5-20261119/`,
  ignored; details in EXPERIMENT_LOG).
- **Review:** 23 findings; all fixed (Engine and Desktop), with tests for the confirmed ones.
- **My check:** I checked `s5` (the Extraction tab, then paused) and ran `s5.1` on my Mandalorian project with
  my imported Qwen3.6-35B-A3B Q4_K_M, and closed S5 (D107). My
  review of the pending clips, false positives included, is still to come.

Known limits: attribution of a special sound in multi-voice sources is unmeasured (its first check is mine); classification recovers about half of what I approved in the prototype (measured, Qwen 3.5 4B);
what the model answered for a paused file, and the «Modelo local» box, are kept only while the Clipper runs;
about one response in five is asked again because the model's answer did not fit what was asked (seen in the
box during the live run). I found few clips in my project (a read-only count of 11 of 25 files: 363
clips, 29 published; causes in NEXT_STEPS), and the Extraction list does not follow the active row.

## Slice S4 · Preparation and voices · 2026-11-19 · done, committed `6543b2a`

I started slice S4. Baseline: S3 (D84), commit `9bbc12e`, candidate
`artifacts/candidates/s3-fix`. At the start, I chose:
- a single-voice source is answered with one question inside the Voices tab, attributing the whole
  source without references (D85; supersedes only D55's «no separate single-voice shortcut»);
- confirmed voices serve every source of the project; a source asks only when much of its speech is
  not recognized (D86);
- from the [S4 mockups](../design/s4-voices-20261119/README.md): 51 A (characters and samples to
  assign, with the shared character detail and sheet of states), 52 A (the single-voice card in
  Voces), 53 A (preparation per row) and 54 B (the graphics card on the Models page), with the twelve
  behavior points (D87);
- after the fixture measurement, a voice strictness scale that recognizes: Normal 0.35/0.10 instead of
  D70's 0.65/0.10, which recognized 3.5 % of a character's phrases (D88).

**S4 is done (D95)** with `artifacts/candidates/s4.6`, version 0.5.6, built by
`tools/candidate/Build-Candidate.ps1 -Name s4.6` from HEAD `9bbc12e` plus uncommitted work: s4.5 (0.5.5)
with «Buscar más muestras» removed. It replaces `s4.5` (D93, D94), `s4.4` (D92),
`s4.3` (D91), `s4.2` (D90), `s4.1` (D89) and `s4` (0.5.0). It adds:
- **Preparation (53 A):** every ready file of the open project is transcribed with word times, split
  into phrases, given a voice fingerprint per phrase, grouped and its varied samples chosen, one file at
  a time; the Sources tab shows «En cola para preparar», «Transcribiendo NN %», «Analizando las voces»,
  «✓ Preparado» or «No se pudo preparar», «N de M preparados» on folders and a «Voces que se oyen»
  column. Moving the library never prepares a file again; a new range or language does.
- **Voces (51 A):** characters with their references and strictness; «Muestras por asignar» with a
  chip per character, «+ Otro personaje», «No es de la lista» and «Varias voces o no se entiende»;
  files with speech nobody recognizes; a character's references, suggestions, five-step strictness with
  «Personalizar» and a count of what it recognizes; the sheet's states, including the audio engine
  reopened.
- **One voice (52 A):** «¿Todo el audio de esta fuente es de…?» on files where one voice holds at least
  85 % of the speech; «Sí» attributes the file without references.
- **Recognition (D86):** from 3 references, by the centroid of a character's references, across every
  file of the project, a new one too, worked out from the stored fingerprints.
- **Graphics card (54 B):** a list in the Models page's strip when more than one compatible card exists.
- **Exact listening (D89):** the samples and the S3 preview play pieces the Host decodes with FFmpeg,
  from memory, instead of WPF's `MediaPlayer`.
- **Checking a character (D90):** no left-panel entry per file with speech nobody recognizes; the
  character's page suggests doubtful phrases first, then a few already attributed to it («Ya es de X»),
  learning from every answer; «No» stores «No es de la lista» for that character's suggestions, with
  «Deshacer».
- **Automatic strictness and its meter (D91):** each character's minimum follows its answers (Youden
  between held-out references and rejections, within D88's scale); «Seguridad al reconocer a X» stays at
  the foot of its page with «Fijarla a mano»; 3 doubtful and 1 attributed suggestions; «No está claro»;
  «Por confirmar» above «Personajes».
- **Answers next to the phrase and «Es X, con ruido» (D92):** a suggestion's tag and answers sit under
  its text, next to the play button; a noisy phrase of the character counts for it without becoming a
  reference.
- **Learning meter, suggestions first, whole samples (D93, D94):** the bar is how little the last 5
  answers still change what the character holds, with its number at the needle, and the decided share
  in the text; the suggestions come before the references, which fold to one line; a sample plays 0.10 s
  before and 0.25 s after, with fades.
- The design is in the [Technical Architecture §11](../source/technical/technical-architecture.md).

Evidence, by state:

- **Measured (fixtures, real models):** `research/s4-voices/`, report in
  `.local/evidence/s4-20261119/measure/report.md`: 0.20 s of transcription and 0.10 s of fingerprints
  per minute of audio, 3.7 GiB with both audio models loaded; the single-voice rule at 0.80 and 0.85; the
  centroid matcher and the D88 scale.
- **Built:** solution with no warnings; the candidate is published (`.local/evidence/s4-20261119/candidate.log`).
- **Fixture-tested:** 153 maintained tests pass: the 132 inherited from S3, with three adaptations
  that follow D88 and the new schema, and 21 for S4 (rules, preparation, voices, the inference
  supervisor against the test program acting as an inference process that dies mid-request, the API,
  the graphics card). Results: `.local/evidence/s4-20261119/debug/results.json`.
- **Live-executed:** the real chain with the S1 store's engine and models
  (`.local/evidence/s4-20261119/live-voices.json`): three synthetic files from the measurement and two
  real excerpts copied, detected and prepared in 23 s; the single-voice question on exactly the two
  single-voice files; with three references of Mando confirmed from the truth, recognition gave him 51
  of his 57 phrases and none of anyone else's (precision 1.00, recall 0.90).
- **Off-screen renders:** `tools/ui-render --s4` drove the real view models against a real Host with a
  scripted preparer, in Spanish and English, with no missing text or binding error, and checked what
  the Engine stored after a chip, a taken name, a strictness step, «Sí, todo es de…» and a card choice.
  [Screenshots](../design/s4-voices-20261119/README.md#the-built-candidate); the full set is in
  `.local/evidence/s4-20261119/screens`.
- **Review:** a review of the S4 Engine found 18 issues, 7 of them medium.
  Fixed: shutdown and choosing a card waited for a running transcription; files that waited for the
  models were not prepared once the models were installed; a full disk counted as a failure and some
  failures retried every 2 s forever; recognition ignored some source changes (new or re-copied files,
  renames); llama-server could take a «3070 Ti» for a «3070»; huge voice groups could exhaust memory;
  a job of the previous project could start after a switch; reserved names such as CON; confirming the
  same language restarted a transcription; «+ Otro personaje» with a taken name refused it while the
  single-voice answer reused it (now both reuse); references kept fingerprints of an older voice model.
  Not changed: the project's audio copy is still copied inside the Engine's lock (as S3 does, so a
  rename never meets it half read); the pool shows 24 samples at a time across all files, each file
  giving its own varied order (point 3 read as «per source» order, not 24 per file on one page).
- **My check of s4 (0.5.0), first finding:** on Mandalorian (25 prepared files: the film and three
  seasons) the samples did not match their text, and some played only effects or music. Measured
  (`.local/evidence/s4-20261119/playback-seek/`): the stored times and texts are right (16 samples cut
  with FFmpeg and transcribed again: 98 % of the words; 80 random ones: 93 %, the misses all under 1 s),
  but WPF's `MediaPlayer` lands 11 to more than 20 s away from the requested time in the film's FLAC copy
  while reporting that time; the S3 preview seeks the same way. I chose to correct both (D89).
  The 24 answers given while hearing the wrong audio were cleared through the Host;
  the character Mando was kept.
- **The correction (s4.1):** `/sources/items/{id}/audio` decodes exact pieces; the Desktop's `PcmPlayer`
  plays them through Windows' wave output. 155 tests pass in Debug and Release (two new: exact pieces
  and their joins with the Engine's call; a removal waits for a piece being decoded). Live, the Engine's
  own decode of the same 16 samples transcribes to 98 % of the stored words and two consecutive pieces
  equal one decode sample for sample (35–41 ms per piece in the film; `playback-fix/pieces.log`).
  `tools/ui-render --player` drove the player with silent pieces: the pieces requested, the position,
  Stop, the end of a file, an empty stretch, a failure, quick toggles and a sample from start to end (17
  checks). A review of the changes found no high-severity defect; fixed: editing the range while the
  preview plays, an empty stretch left «playing», a removal, rename, delete or library move during a
  decode, a piece written just after Stop, the position at the very end, and the device opened on the UI
  thread. The `--s4` renders still pass. Evidence: `.local/evidence/s4-20261119/playback-fix/`.
- **My check of s4.1, second finding (D90):** with three references of Mando, all 25 files appeared
  under «Por confirmar» with «voz que no reconoce nadie». I chose to check each character in its
  own page instead (mockups 55 A–C drawn and set aside, `docs/design/s4-check-20261119/`). Mando's 26
  answers were cleared, with the app closed and the project database backed up
  in `.local/backup-before-mando-clear-20261119/`.
- **The D90 change (s4.2):** 155 tests pass in Debug and Release (the notice's test became a test of the
  suggestions: doubtful first, attributed from different files, «No» stored for that character, offered
  again to a character added later or that already existed, kept when its character is removed); the
  `--s4` renders check that Mando's page has «Ya es de Mando», that «No» stores «No es de la lista» and
  that «Deshacer» removes it. A review of the changes found no high defect; fixed: «No» rejected a phrase
  for every character (now only for the one whose suggestion it was), no undo, the Sources column lost
  its unrecognized minutes, a rejected suggestion kept sounding, errors on a vanished row, and the S4
  strings tool would have brought the removed keys back. Evidence: `.local/evidence/s4-20261119/d90/`.
- **My check of s4.2 (D91):** I wanted «Por confirmar» on top, «No está claro», and a
  meter with a strictness that adjusts itself; mockups 56 A–C (`docs/design/s4-meter-20261119/`), A
  chosen, with the meter always in sight and fewer suggestions. The fixture simulation
  (`research/s4-voices/auto_strictness.py`) favoured a minimum just above the most alike rejection, but
  my own 39 answers on Mandalorian (backed up in `.local/backup-my-answers-s4.2-20261119/`,
  then cleared; `research/s4-voices/my_answers.py`) showed it would cut Mando
  from 1,200 recognized phrases to 456; I chose the balanced (Youden) rule, 0.36 there.
- **The D91 change (s4.3):** 156 tests pass in Debug and Release (a new one on the automatic minimum:
  Settings' value without rejections, one alike rejection does not push it over the references, no
  separation keeps Settings', D88's bounds, another fingerprint length ignored; the meter; «No está
  claro»); the `--s4` renders check the pinned meter, «Fijarla a mano» with no step pre-chosen and
  «Volver a automática». A review of the changes found one high defect (a tie with no separation sent the
  minimum to 0.65 and stopped recognizing the character), fixed with the bounds above, and smaller ones,
  fixed: the links after «Fijarla a mano», a step that could not be fixed, a slider save after «Volver a
  automática», the meter saying nothing when everything is confirmed, the S4 strings tool not parsing,
  a narrower count column. Evidence: `.local/evidence/s4-20261119/d91/`.
- **My check of s4.3 (D92):** the play button and the answers were too far apart, and a noisy
  phrase of Mando had no answer but «No está claro». Every answer and the
  character Mando were then cleared (backup `.local/backup-my-answers-s4.3-20261119/`); the 25 prepared
  files stay.
- **The D92 change (s4.4):** 157 tests pass in Debug and Release (a new one: the noisy phrase counts for
  the character, is not a reference, leaves the suggestions, needs an existing character, and
  «Deshacer» removes it); the `--s4` renders check «Es Mando, con ruido», its «Deshacer» and the new row
  layout. A short review found nothing significant; fixed: «Deshacer» now puts back a «No
  es de la lista» said for another character instead of erasing it. Not changed: removing a character
  also removes its «con ruido» answers without naming them in the dialog, and only the last answer can
  be undone. Evidence: `.local/evidence/s4-20261119/d92/`.
- **My check of s4.4 (D93, D94):** the suggestions slid away as references were added; the meter
  went down the more Mando was confirmed (replayed: 74 % → 83 % by 8 references, then 80 % at 20, while
  stability rose from 79 % to 97 %; `research/s4-voices/replay_stability.py`); samples ended too early
  («Good job ki…»; measured, `research/s4-voices/phrase_tails.py`). I chose the learning bar,
  the suggestions first with folded references, the number at the needle and the listening margins.
- **The D93/D94 change (s4.5):** 158 tests pass in Debug and Release (a new one: the play window within
  its neighbours, «aprendiendo» until 5 answers after recognition, 100 % when the answers change nothing,
  a share after new references); the player check plays the window; the `--s4` renders check the folded
  references and show the meter's label. A short review found nothing critical; fixed: the
  bar now counts only what recognition decides by itself (whole answered sources and references never
  change and inflated it), `Previous` is built only when a character is recognized, the zone labels no
  longer overlap (only the two ends are named), the number keeps room near 0 %, a tiny last piece no
  longer shortens the fade-out, the doubtful count is plural, and an earlier overlapping phrase bounds
  the play window. Evidence: `.local/evidence/s4-20261119/d93/`.
- **My check of s4.5:** I trained Mando again from zero (49 answers: 26 references, 11 «con
  ruido», 10 rejections, 2 unclear). Replayed with the Engine's rules (`research/s4-voices/replay_learning.py`,
  `.local/evidence/s4-20261119/measure/my-replay-s4.5.txt`): «aprendiendo» until the 13th answer,
  then 81 % → 94 % by the 19th and 95–98 % after; 1,301 phrases recognized by themselves (37 min),
  about 400 doubtful (decided 77 %); the automatic minimum ended at 0.34, four rejections being 0.41–0.47
  alike; 24 % of the recognized phrases are under 1 s. I removed «Buscar más muestras»
  and closed S4 (D95).
- **s4.6:** the button, its command and its text are gone; 158 tests pass in Debug and Release and the
  `--s4` renders pass. Evidence: `.local/evidence/s4-20261119/s4.6/`.
- **Checked by hand:** the decisions D85–D95 and the screens; S4 done with s4.6 (D95). No automated check
  heard anything.

Limits:
- the running app was not driven, so tooltips, menus and keyboard use were not seen, and playback of
  samples was opened in the renders, not heard;
- S4 migrates every project it writes to schema 5, and the S3 candidate refuses those projects as
  newer. Copies of my databases before S4 (`.local/my-check-s1`'s application database and
  the two projects at schema 4) are in `.local/backup-before-s4-20261119`. My saved strictness
  (0.65/0.10) moves to Normal (0.35/0.10) on the first start (D88);
- the fixture characters come from different shows; telling voices apart within one show is checked
  only by hand on real sources;
- a voice much quieter than the others can be lost by transcription before any voice step;
- the graphics card choice is tested by parsing only (one NVIDIA card here); no 8 GB card was measured;
- the Projects page's voice count is not shown yet (no voice count in `ProjectDto`).

## Slice S3 · Sources and acquisition · 2026-11-19 · done

I started slice S3. Baseline: the S2 candidate (D75) with its corrections
(D79), commit `5abe06b`, candidate `artifacts/candidates/s2-fix`.
At the start, I chose:
- a lossless audio copy of every source in the project, as 48 kHz mono FLAC (D76);
- a yt-dlp that updates itself from its official releases, verified, with FFmpeg and Deno
  pinned (D77);
- folder sources that are watched while Clipper is open (D78).

From the [S3 mockups](../design/s3-sources-20261118/README.md) I kept 41 B, 42 A with C
and 43 A, and the ten behavior points (D80).

**The S3 candidate exists:** `artifacts/candidates/s3`, version 0.4.0, built by
`tools/candidate/Build-Candidate.ps1 -Name s3` from HEAD `5abe06b` plus uncommitted work. It adds:
- **«Fuentes» (41 B):** the tab where a project with a template now opens. One table of sources:
  folders unfold into their episodes; type, length, the language (changed in the row) and the
  state of each file; «⋯» with «Vista previa y tramo», «Reintentar», «Abrir la carpeta original»
  and «Quitar fuente». Page conditions: the tools still downloading, a full disk, a file not
  added because its audio is already there, and failed actions.
- **Adding (42 A, 42 C):** the dialog with Archivos, Carpeta and Enlace, the link checked before it
  is added (title, length, audio size, or the reason it is refused); an empty project shows the
  three ways in the middle; files and folders can be dropped on the tab and Ctrl+V pastes a link.
- **Preview (43 A):** the copy's waveform with blue edges to drag, the range's times in two fields,
  playback, and the language check with «Es …» for a doubtful detection.
- **Acquisition (Technical Architecture §10):** each file's audio copied once as 48 kHz mono FLAC
  into the project, identified by its decoded audio; links downloaded as audio only; the language
  detected from up to five pieces; folders watched while the project is open; only the open
  project acquired; a removed source's copies to the Recycle Bin.
- **Tools (D77):** FFmpeg 9.0.2 (gyan's GPLv3 build), Deno 2.9.8 and yt-dlp 2026.10.26 in the model
  catalog, downloaded first (172 MB) and shown as «Herramientas» on the Models page; yt-dlp updates
  itself only from releases whose checksums carry a valid signature by its pinned key.

Evidence, by state:

- **Built:** solution with no warnings; the candidate is published.
- **Fixture-tested:** 126 maintained tests pass in Debug and Release: the 89 inherited from S2 and
  37 for S3 (listed in the experiment log). Results: `.local/evidence/s3-20261118/debug/results.json`
  and `.local/evidence/s3-20261118/candidate.log`.
- **Live-executed:** the real chain with a model store hard-linked from S1's live store
  (`.local/evidence/s3-20261118/live-sources.json`): the tools downloaded and installed in 6 s, the
  signed update verified, a real YouTube link checked, downloaded and detected, a playlist refused,
  the Russian Tarkov excerpt detected as Russian (4 of 4), a folder detected as English and a file
  copied into it added on its own. The language rule was measured first on the five S1 excerpts.
- **Off-screen renders:** no real window was opened. `tools/ui-render
  --s3` drove the real view models against a real Host with the real tools and models:
  41 B (copying and ready), 42 C, 42 A (a checked link and a refused playlist), 43 A with a stored
  range, and the tools on the Models page, in Spanish and English, with no missing text; WPF opened
  the FLAC copy for playback. [Screenshots](../design/s3-sources-20261118/README.md#the-built-candidate).
- **Review:** a review of the S3 code found 21 issues: 2 high, 6 medium and 13
  low. All are fixed, with 12 new tests where they can be reproduced. The most serious:
  - a cancelled or timed-out language detection made the next file read the previous file's
    reply: requests now carry an id the inference process echoes, and any failure stops the
    process (tested with the test program acting as the inference process);
  - a full library drive reported by Windows, or a failure that could not be stored, retried the
    same file at once forever with no banner: a full disk in any form is the page condition, and a
    failed file waits 30 s before it is picked again;
  - an exception inside the worker could leave it stopped until the Host restarted;
  - a duplicate inside a watched folder was added, hashed and announced again on every scan;
  - the worker wrote whole rows from an old snapshot, losing a hand language chosen during a copy;
  - removing a source from an open preview could leave its audio copy orphaned.

  The report is in .local/evidence/s3-20261118/review.md.
- **Checked by hand:** the screen choices and the behavior (D76–D80), the changes of my
  check (D81–D83) and the candidate `artifacts/candidates/s3-fix`, done (D84).

**My check:**
- adding folders of a 25-episode project, I saw «poco seguro» on 6 episodes whose clear
  pieces all said English. The rule now marks a language doubtful only when no piece is clear or
  the clear pieces disagree, worked out from the stored counts, so those 6 lose the mark without
  being listened to again (D81). Two new tests; 127 tests pass in Debug and Release
  (`.local/evidence/s3-20261118/my-fix/`);
- I made the category template of a project already created changeable (D82) and then
  dropped template versions (D83). Built:
  - templates without versions or drafts: every edit on the Categories page is stored at once and
    reaches the projects that use the template; a removal asks first; «Publicar versión N», the
    draft marks and the update page (34 B) are gone;
  - a project follows its template: an added category starts on, a removed one goes, a project
    left with none on gets all on (stored), and a template that projects use keeps one category;
  - «Cambiar plantilla» in «Ajustes del proyecto» (dialog with the template cards, all on after
    it), and the choose banner for a project whose template was deleted;
  - migrations: application schema 5 (one content per template, the user's edits of built-in
    templates kept as «edited») and project schema 4 (a link to the template; the old copy kept,
    unread, in legacy columns);
- a review of the change found 3 medium and 11 low issues
  (`.local/evidence/s3-20261118/my-fix/review-templates.md`). Fixed: an in-use template could be
  emptied; switches that left none on were not always stored as all on; S2 copies of deleted
  templates would have been dropped; Duplicar on an empty template copied another; a renamed then
  deleted template was named by its old name; switches of removed categories stayed; «Deshacer» of
  a suggestion outlived later edits; the removal confirmation could count projects from an old
  list; a project with a deleted template opened on Sources; category removals left no record. Not
  fixed: a start may scan the library when a later Clipper removes categories from an unedited
  built-in template (rare); the double «x» guard is no longer exercised by the off-screen renders,
  which cannot open the confirmation window;
- 132 maintained tests pass in Debug and Release (`my-fix/debug-review.log`,
  `release-review.log`): the S2 tests that relied on versions, drafts or the update are replaced by
  their live equivalents, with new ones for both migrations, changing a template, the deleted
  template, the all-on rule and the review fixes. The off-screen renders of 31 A, 32 B, 33 B, the
  change dialog, the deleted-template banner and the removal confirmation show no problems
  (`my-fix/render-templates/`);
- my databases were copied before the migration to `.local/backup-before-s3-templates-20261119`;
  none of my projects uses a deleted template. Candidate `artifacts/candidates/s3-fix`
  (0.4.0) carries D81–D83.

Limits:
- the running app was not driven, so tooltips, menus, drag and drop, Ctrl+V and the dialogs'
  darkened window were not seen, and playback was opened, not heard;
- S3 migrates every project it writes to version 3, and the S2 candidate refuses those projects
  as newer. Copies of my project databases at version 2 are in
  `.local/backup-before-s3-20261119`. The application database copied there is the default data
  folder's, not the one my candidate uses (`.local/my-check-s1`); S3 does not change
  that database's schema;
- my own data has no models yet: on the S3 candidate, the Models page's download brings
  the tools first, so files start copying within seconds, and their language once the audio
  models are in (about 8.5 GB);
- files with several audio tracks are copied from the first one;
- the test «models: a new Python means installing the packages again» is intermittent, also on the
  S2 baseline (1 failure in 15 runs).

## Slice S2 · Categories, templates and settings · 2026-11-18 · done

I started slice S2. Baseline: the S1 candidate (D68), commit `9609dba`. I chose the screens (D69): 31 A, 32 B with 32 C, 33 B, 34 B and 35 B from the
[S2 mockups](../design/s2-categories-20261118/README.md). I also settled the
behavior and the category definitions (D70), and added built-in categories
for every special sound group (D71). After trying the first candidate, I made the
built-in templates editable (D72), brought back the prototype's Categories arrangement with its
suggestions and a chip «x» (D73), and dropped category groups from the interface (D74). I tried the rebuilt candidate and closed slice S2 (D75), committed as
`fd44bbdb155ce5b01f54b4c972c02818a9932ea8`.

**Corrections after closing (D79):** a review of D72–D74 found 11 issues, all
corrected, built as `artifacts/candidates/s2-fix` (0.3.0) and
committed after `fd44bbd`:
- «Deshacer» after «Usar» lost the category's texts, and a late autosave could land after it;
- its record survived publishing and showed on copies;
- «Usar la de Clipper» discarded a draft without confirmation;
- built-in version and state writes were separate; a waiting version stayed after the edits went;
- a double chip «x» showed an error; a group alone counted as a change;
- the examples were built twice, the wheel stopped over the editor's fields, and some comments
  were stale.

Tests went from 84 to 89 (built-in update re-evaluation, one-transaction writes, groups, a
content hash per built-in version, «Usar la de Clipper» through the Host). `tools/ui-render` now
also drives «Usar», «Deshacer», a late edit and a double «x» and checks what the Engine stored:
no problems. A second check of the corrections against the review: all 11 fixed, and
six smaller issues found in the fixes (an accept could reach another template shown meanwhile,
a frozen editor on an unexpected error, the wheel under an open dropdown, a transaction test
that proved nothing, a double click reaching the next chip, the discard text when a Clipper
version waits), all corrected too.

**The S2 candidate exists:** `artifacts/candidates/s2`, version 0.3.0, rebuilt with D72–D74
by `tools/candidate/Build-Candidate.ps1 -Name s2` from HEAD `9609dba` plus uncommitted work. It
adds:
- **Categories (31 A, D73):**
  - the built-in «Game communication» (18) and «Squire Boy» (29), edited like any template but
    not renamed or deleted (D72). A later Clipper's version applies on its own unless the user
    edited the template; then «Usar la de Clipper» or «Mantener la mía» decides;
  - user templates, created empty or as a copy, renamed and deleted;
  - the categories as one list of chips across the whole width, without groups (D74), with a
    search and an «x» on each chip;
  - a draft that saves itself, marked on the chips, published as a new version or discarded;
  - below the chips, the category editor: name, type and sounds and what it looks for on the
    left; examples and what it does not include on the right. A new category shows the
    prototype's 50 suggestions there instead, with a search, a group filter, «Usar» and
    «Deshacer». A removed category can be put back before publishing.
- **Projects (32 B, 32 C):** a project is created with a template, chosen on cards in the
  dialog or in a list on the empty Projects page; the last template used is proposed next.
- **Ajustes del proyecto (33 B):**
  - the template and its version;
  - the category switches, with at least one on;
  - the noise reduction override.

  A project from S0 or S1 chooses its template once there.
- **Template update (34 B):** a page that compares the project's version with the latest one,
  with the effect of each change and which new categories to switch on.
- **Settings (35 B):** noise reduction, the voice strictness scale with «Personalizar», and the
  clip duration from 2 to 30 s.
- **Definitions:** the 47 categories in Spanish and English,
  [settled](reports/s2-category-definitions/REVIEW.md) and embedded through
  `tools/categories/build_builtin.py`.

The design is in the [Technical Architecture §9](../source/technical/technical-architecture.md).

Evidence, by state:

- **Built:** solution with no warnings; the candidate is published.
- **Fixture-tested:** 84 maintained tests pass in Debug and Release: the 62 inherited from S1 and
  22 for S2. The S2 tests cover:
  - the built-in templates and their sync;
  - built-ins edited but not renamed or deleted, a later Clipper's version applied on its own or
    waiting for «Usar la de Clipper» / «Mantener la mía», and an S2 database before D72 (D72);
  - the 50 suggestions and «Usar» (D73);
  - copies and names;
  - drafts (marks, restore, discard, a draft back to its version dropped);
  - publishing rules and category rules;
  - project copies and switches, the last category, choosing a template once;
  - S1 application and project databases upgraded with their data;
  - the update preview and apply;
  - a deleted template, the audio override and the processing settings;
  - the API end to end.

  Results: `.local/evidence/s2-20261118/debug/results.json`, the candidate log and, after
  D72–D74, `.local/evidence/s2-20261118/candidate-d73.log`.
- **Off-screen renders:** no real window was opened. The new
  `tools/ui-render` drove the real view models against a real Host with isolated data, in
  Spanish and English, with no missing text. It also completed a template update through the
  page's command: the project went to version 2 with its switches kept. After D72–D74 it also
  renders a new category with its suggestions, a search, the waiting Clipper version and two
  screens in a 1600 × 1300 window.
  [Screenshots](../design/s2-categories-20261118/README.md#the-built-candidate); the full set is
  in `.local/evidence/s2-20261118/screens`.
- **Review:** a review of the S2 code found 13 issues. All are
  fixed, with new or stronger tests where they can be reproduced. The most serious:
  - in the Categories page, a late autosave of the previous template brought that template
    back on screen;
  - «Descartar cambios» left the discarded text in the editor.
- **Checked by hand:** the screen choices, the behavior and the definitions (D69–D71); the first
  candidate, apart from the changes D72–D74; the rebuilt candidate, done
  (D75).

Limits:
- the running app was not driven, so tooltips, popups and the dialogs' darkened window were not
  seen;
- the editor's autosave timing was reviewed but has no automated UI test;
- S2 migrates the application database (to version 4) and every project it opens (to version 2),
  and the S1 candidate refuses both as newer. Copies of the S1 databases I used are in
  `.local/backup-before-s2-20261118`;
- which text classifies (D70) is decided in S5.

## Slice S1 · Model hosting and provisioning · 2026-11-18 · done

I tried the candidate and closed slice S1 (D68). S1 is recorded in the seventh
commit, `9609dba48fdcf1933288fdc05e79946b5f81f1aa`, with D67–D68, the code, the
tests, the tools, the redrawn mockups and the document updates.

I started S1 and chose:
- fixtures copied, read-only, from the prototype's real projects;
- the S1 mockups prepared while the measurement runs.

During S1 I also decided:
- Clipper processes on the GPU only (D61);
- the minimum GPUs are an NVIDIA GeForce RTX 3070 or newer, and Intel GPUs are out of scope
  (D62; its AMD floor was later deferred by D64);
- **model hosting is option B (D63):** the Python inference process with the prototype's
  models, chosen for transcription quality. The
  [measurement report](reports/S1-MODEL-HOSTING-20261118.md) had proposed option A, and a
  review corrected its first draft;
- **NVIDIA only in the first version (D64):** AMD would need a CTranslate2 built for ROCm,
  covering only part of the RX 7000 cards, so it waits for a later version;
- **S1 screens (D65):** 21 A (cards), 22 B (continue while it downloads) and 23 A (banner
  and row state), from the 12 PNGs in
  [docs/design/s1-models-20261118](../design/s1-models-20261118/README.md). They are redrawn
  before they are built.

I then settled the screens' behavior (D66): import in S1, the LLM's loading and
release, a fixed model folder, removal of an inactive LLM, and a recommended list that starts
with Qwen 3.5 4B. I kept the redrawn screens and chose the technical GPU rule
(D67).

**The S1 candidate exists:** `artifacts/candidates/s1`, version 0.2.0, built by
`tools/candidate/Build-Candidate.ps1 -Name s1` from HEAD `c55ed40` plus uncommitted work.
- **First start:** it adds step 2, the model download (22 B). The download goes on in the
  background, with its progress in the navigation and on the Projects page (22 B2).
- **Models page (21 A):**
  - the active LLM with «Cargar ahora» and «Liberar memoria»;
  - the recommended Qwen 3.5 4B;
  - import of a GGUF file, and removal or «Descargar y usar»;
  - the engine and the audio models, and the model folder.
- **Problems (23 A):** banners for no compatible GPU, missing space and a lost connection; a
  row state for one failed model; the active strip for a failed load.
- The design is in the
  [Technical Architecture §8](../source/technical/technical-architecture.md).

My check showed two display defects, corrected after closing the slice:
- 26 «unexpected» errors in the Diagnostics window: the busy bar's animation looked up its
  moving part by name while a hidden bar had no parts yet;
- «Ocupan ≈» counted imported models that are hard links to my own files: about
  54 GB shown where Clipper takes 12 GB.

The corrected candidate is `artifacts/candidates/s1-fix`, built beside `s1` because I
had `s1` open.

This point is recorded in the sixth commit,
`c55ed402638287f61ece614272dfe10d6ac1d21c`: the measurement tooling, the report, D61–D66,
the S1 mockups and the document updates. No product code changed in it.

Evidence, by state:

- **Built:** solution with no warnings; the candidate is published.
- **Fixture-tested:** 62 maintained tests pass in Debug and Release: 44 inherited from S0,
  17 for models and one theme check added after my check. Before that check, the
  61 then maintained passed six times in a row in Debug. They cover:
  - the pinned catalog;
  - the GPU rule and nvidia-smi parsing;
  - resumable, verified downloads (a cut, a silent connection, a wrong file, HTTP errors);
  - background provisioning (order, retention, a resume across restarts, a pause held across
    restarts, no GPU or no space, Retry, a new Python reinstalling the packages);
  - LLM import, activation, removal and download again, with a hard-linked import left out
    of the used space;
  - load, release and cancelling a load;
  - the API.
- **Live-executed:** the real chain, from an empty folder twice, the second time
  in a path with «Raúl ñ» and spaces:
  - 8.35 GB downloaded and verified;
  - pip's offline hashed install;
  - the engine check on the RTX 5090 with all four audio models;
  - Qwen loaded through llama-server Vulkan (7.8–9.1 s, 2.9 GB of GPU memory);
  - 13.0 GB on disk at the end.

  Evidence is in `.local/evidence/s1-20261118/live-provision*`.
- **Off-screen renders:** the screens were rendered with fake Host reports, in Spanish and
  English, with no binding errors. The running app was not driven.
- **Review:** a review of the Engine and Host code found 28
  issues: 3 high, 7 medium and the rest smaller. All but one are fixed, the API key on
  llama-server's command line, which stays and is documented. Regressions are covered by new
  tests.
- **Implemented and live-executed (measurement):** research tooling in
  `research/s1-model-hosting/`, outside the product solution:
  - fixture builder;
  - pinned, verified model download;
  - option B process;
  - ONNX export with checks;
  - the S1Bench .NET measurement tool;
  - the comparison script.

  It ran 15 configurations on the RTX 5090 and the AMD integrated GPU. Evidence is in
  `.local/evidence/s1-20261118/`.
- **Off-screen check of the correction:** in a never-shown window, the old busy bar reproduces
  the error I saw when it is hidden at load, and the corrected one gives no error and still
  moves. Evidence is in `.local/evidence/s1-20261118/build-candidate-fix.log` and the
  experiment log.
- **Checked by hand:** the decisions D61–D67, the redrawn screens and the S1 candidate (D68).
  The two corrections after closing the slice have no hands-on check.

Limits:
- sizes show in Windows' binary units, as in S0, so the screen says 7.8 GB to download where
  the mockups said 8.4 GB;
- the real process code (installer, llama-server launcher, inference process, job object) is
  covered live, not by fixtures;
- NVIDIA only (D64); no card at the floor (RTX 3070) was tested;
- the third-party notices for what the first start downloads come with the installer (S11).

## Slice S0 · Foundation · 2026-11-18 · done

I tried the candidate and closed slice S0 (D60). S0 is recorded in the fifth
commit, with D57–D60, the S0 mockups, the code, the tests, the tools and the
document updates.

The S0 candidate exists: `artifacts/candidates/s0` (version 0.1.0, built from HEAD
`4b0d2d9` plus uncommitted work). It starts, asks for the language and the library folder,
and creates, opens, renames and deletes empty projects. It also:
- changes the library folder by moving the projects or by switching to a folder as it is;
- shows typed errors where they happen;
- keeps 7 days of local diagnostics.

The design is in the [Technical Architecture](../source/technical/technical-architecture.md) §7.

The screens follow D58:
- the [S0 mockups](../design/s0-foundation-20261118/README.md): 11 A, 12 B, 13 A, 14 A,
  15 B with C, 16 A and 17 B;
- SD's 01 B and 02 A;
- [screenshots of the built candidate](../design/s0-foundation-20261118/README.md#the-built-candidate).

Evidence, by state:

- **Built:** solution `CrossVoiceClipper.slnx` (Engine, Host, Desktop, Tests), .NET 10,
  no warnings. `tools/candidate/Build-Candidate.ps1` builds, tests and publishes the
  candidate.
- **Fixture-tested:** 43 maintained tests pass, in Debug and in Release. They work in
  temporary folders, with a fake Recycle Bin and a real Host on a unique named pipe. They
  cover:
  - names;
  - migrations and newer-version refusal;
  - create, open, rename (including case-only, blocked and storage-failure rollback);
  - delete (Recycle Bin, too large, blocked permanent);
  - unreadable, duplicated and newer projects;
  - library switch, move within and across volumes, conflicts, rollbacks and nesting;
  - diagnostics retention;
  - the API, its typed errors and its event stream;
  - the Host start error;
  - the catalogs, the XAML literals, the theme keys and the layering.

  Last results: `.local/evidence/s0-20261118/results.json`.
- **Live-executed:**
  - The candidate was driven through UI Automation with isolated data
    (`tools/ui-check`), with every S0 screen captured and checked against the mockups.
  - One real delete sent a 16 KB test folder to the Windows Recycle Bin, and it was
    found there.
  - A smoke test confirmed that the published Host starts next to the Desktop and stops
    with it.
- **Review:** a review of the code found 12 issues. All
  were fixed, with new tests where they can be reproduced. The most serious: a rename whose
  name could not be stored could leave the folder renamed.
- **Checked by hand:** the look and the project basics; S0 done (D60).

My first check (2026-11-18) led to three corrections, now in the republished
candidate:
- the version moves to the window caption, as in Overlay;
- with no projects, a single way to create the first one;
- flags in the language selectors.

They were built, tested (43 of 43) and captured by me with isolated data.

I also added Overlay's loading screen to Clipper. I chose screen 18 B
in Clipper's blue, with the 30 drafted phrases (D59). It is built and in the republished
candidate, and 44 of 44 tests pass.

Measured by me on the published candidate, with isolated data:
- the loading screen appears 0.6–0.8 s after launch;
- it stays about 0.2 s before fading, because the Host and the first page are ready that
  fast;
- the main window ends up in the foreground.

At that length, the shuffle and the phrases are barely visible. I chose to keep
Overlay's behavior, with no minimum time (D59).

Limits:
- The Host being killed in the middle of a library move is not recovered; that belongs to S9.
- The real `SHFileOperation` delete was executed once by hand, not by a maintained test.
- If Windows ever shows its own «delete permanently?» prompt, it comes from the windowless
  Host.
- Subst drives, junctions and mounted folders are compared by path text. That fails
  safely.

The settled components are documented in the
[visual system](../design/visual-system/VISUAL-SYSTEM.md) §7. In the S0 mockups, I kept 11 A, 12 B, 13 A, 14 A, 15 B (with C), 16 A and 17 B, and the
behavior as written (D58).

## Platform · 2026-11-18

Clipper is Windows only (D57). D57 and the 0.13 specifications were held back by my choice and are recorded in the fifth commit, with S0.

*Later (2026-12-08):* D140 superseded D57; slice L1 made the Engine and the Host cross-platform (see its section above).

## Slice SD · visual direction · 2026-11-18 · done

I closed SD (D56). I drew alternatives for screens 01–08 and kept (D55):
01 B, 02 A, 03 A, 04 A, 05 B, 06 A, 07 A and 08 A. I then settled screens 09
and 10.

SD's two outputs live under [docs/design](../design/README.md). They are recorded in
the fourth commit.

- **Visual system:** [VISUAL-SYSTEM](../design/visual-system/VISUAL-SYSTEM.md), with
  [clipper.css](../design/visual-system/clipper.css) as the executable reference. It is
  derived from Overlay 0.15.01 (commit `f1c07205`): Brand, Typography, Controls and
  Reporting resources plus the Noto Sans fonts. Overlay's pink accent becomes the blue
  of its own reporting palette.
- **Mockups:** [19 PNGs for 10 screens](../design/sd-visual-direction-20261118/README.md),
  with A/B alternatives for screens 01–08 and two complementary screens for 09 (models
  page and first-start download). Screen 10 (export profiles) is a single design.

Evidence and its limits:

- Rendered with headless Edge and checked visually by me. Layout overflow,
  icon sizes and inconsistent numbers between screens were fixed after the first
  render.
- The data shown is illustrative.
- Next: slice S0 (Foundation).

## Initial structure and first decisions · 2026-11-18

New project created from the prototype `%USERPROFILE%\CVSoundboard`. There is
only working structure and documentation; there is **no code, test or build yet**.

The structure includes:

- state documents;
- product design and technical architecture, settled (D54) and now at
  0.13 after D57 (Windows only);
- an end-to-end [roadmap](ROADMAP.md): a visual direction phase (SD) and
  twelve slices (S0–S11) up to the installer and first-version acceptance;
- the prototype assessment with screenshots.

I have taken every product decision for the first version (D1–D54 in
[DECISIONS](DECISIONS.md)):

- multi-voice scope with special non-speech categories;
- technology and architecture close to CrossVoice Overlay;
- start from scratch;
- incremental local candidates before installers;
- English documentation;
- a Spanish and English interface;
- global models;
- global categories with versioned templates, chosen at project creation and updated
  only on explicit request;
- characters and voices per project, each voice with its own threshold;
- global audio settings with a per-project override;
- a global library folder with one subfolder per project;
- global export profiles in any audio format, plus `.cvo` for Overlay with Opus audio;
- automatic language detection per source;
- a global clip duration limit, 10 s by default;
- 48 kHz mono WAV masters;
- pending clips kept and marked with their model when the global model changes;
- in `.cvo` exports, categories as commands and clips as variants;
- automatic publication of safe clips only, with doubtful clips sent to review;
- files, folders and individual YouTube or Twitch links as sources;
- the prototype's fixed export file naming;
- one character per `.cvo` export, on a single page;
- two built-in category templates: «Game communication» and «Squire Boy»;
- four built-in export profiles: `.cvo`, WAV 48 kHz, FLAC and Opus / OGG;
- the catalog in JSON and CSV;
- NVIDIA, AMD and Intel GPUs, with only NVIDIA testable for now;
- clip text translated into the interface language;
- error reports posted by the user on GitHub from copied diagnostics, without audio or transcripts (D197);
- an independent application linked from Overlay;
- four special sound groups: laughter, screams, crying and whimpering, sighs and effort
  sounds;
- per-project on/off switches for template categories;
- a review screen like the prototype's;
- a guided model download with a maintained list of recommended models;
- Overlay's visual language with a blue accent;
- one extraction queue per project;
- a new-version notice like Overlay's;
- model hosting decided by measuring both options in slice S1;
- category definitions drafted from the prototype's suggestions;
- a recommended list for the LLM only;
- Overlay's Opus parameters, with lossless 48 kHz mono WAV and FLAC;
- a minimal `.cvo` with only the page and its slots;
- error reports marked as Clipper (posted on GitHub since S11.4b, D197);
- the catalog fields;
- first-version acceptance with two real projects: one local source and one link;
- three main projects (Engine, Host, Desktop), with layers inside the Engine;
- Overlay's conventions without code dependencies;
- PNG mockups before building any screen, made as HTML rendered to PNG, with Overlay's
  latest published version as the visual reference.

- **Git:** local repository on `main`, no remote. Three commits, all on
  2026-11-18:
  - the initial commit holds the structure in Spanish;
  - the second holds decisions D1–D10 and the English rewrite that follows D9;
  - the third holds decisions D11–D54, the roadmap and the 0.12
    specifications.

The roadmap, the product design and the architecture are settled (D54). The
remaining technical items are assigned to slices in [NEXT_STEPS](NEXT_STEPS.md).
