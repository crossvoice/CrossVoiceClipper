# M7.4 · Repeated sources · measurement

Whether Clipper's comparison of what is said in my files (`TextRepeats`, D270) finds my real repeats through the Engine, on copies of my projects, and how long
it takes. Written before the first run.

## What is run

- `CrossVoiceClipper.Tests.exe --live-repeats <data> <evidence> <expected.json> <project>…` opens an Engine on a test copy (databases only, every source's
  origin pointing nowhere, no project opened, so nothing is copied or prepared) and, for each project:
  - reads Fuentes as a client does and waits for the comparison worked out behind it, timing both;
  - works it out again from the phrases kept, three times, timing each;
  - writes every pair with its kind and share, what Clipper proposes to leave out and what could not be compared, and checks them against the expected pairs.
- **Copies:** The simpsons (956 files, every one transcribed, nothing extracted) with three files made from its audio and transcribed by Clipper itself (an episode at
  32 kbps mono, one without its first 2 and last 3 minutes, and three minutes of four episodes together), in a folder of their own; Rick and Mory (85 files,
  extracted); Futurama (158) and Mandalorian (25), which have no repeats. They come from the read-only copies of my databases of 2026-12-21.
- **The expected pairs** are the ones M7.3's trial found and labelled by hand with the Python comparison: 18 copies of an episode and 5 files inside another in The
  simpsons, 11 and 3 in Rick and Mory, none in the other two. They name my files, so they stay out of the repository, with the evidence.

## The bars

| Bar | Limit |
| --- | --- |
| Copies of one episode found as «the same» | 29 of 29 |
| Files inside another found as «inside» (or «the same») | 8 of 8 |
| Any other pair found as «the same» or «inside» | None |
| A pair in Futurama, or anything but «parts» in Mandalorian | None |
| Clipper's choice: one copy of each episode left over, every file inside another left over, nothing else | Every pair |
| The comparison of The simpsons' copy, worked out behind Fuentes | 3 s at most |
| A read of Fuentes with the comparison kept, over one without it | 50 ms more at most |

The recaps, clip shows, trailers and the compilation are listed with their shares and read by hand: they may be «parts» or not listed, never «the same» or «inside».

## What it does not cover

- Another dubbing never matches: words in another language are other words.
- A file with nothing transcribed, or with fewer than 40 runs of five words (music, a short clip), is not compared, and Fuentes says how many.
- One PC: this one.
