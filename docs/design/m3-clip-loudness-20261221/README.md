# M3 · One loudness for the clips mockups (2026-12-21)

Going through the published clips of a Library, some samples sound much louder than others. Composed lines already even out the
loudness of their own pieces (D222), but nothing evens out one clip against another: each master keeps the level its source had, and
the Library plays it, and every export writes it, as it is. The [measurement](../../crossvoice-clipper/reports/M3-LOUDNESS-20261221.md)
puts numbers on it: 25 dB between the quietest and loudest tenth of the 180 fixture clips, 17 dB in a test copy of my Mandalorian
Library, whose speech sits near −39 LUFS. These screens are where an even level would live (D52). They start from the 1.1.0 Desktop:
the Library is 71 A with D241's reasons, Ajustes is 161 A's Procesado group, «Ajustes del proyecto» is 161 B's and Exportación is
81 B, in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53), with N1's side menu.

**State:** drawn on 2026-12-21; I went with 180 A, heard in the Library and written by the exports, for every clip, old and new,
on by default (D251).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the English catalog gets the same texts. The setting's name follows Overlay's own «Igualar el
  volumen de los sonidos» («Even out the volume of sounds»).
- **The data is illustrative**, in the ranges measured: a Mandalorian Library cut from the episodes' mix, quiet speech around −38
  LUFS, a louder scream, a much quieter effort sound and one clip from a louder source.
- **What levelling does is the same in the three** (sheet 181): each clip is measured whole, as integrated loudness (ITU-R
  BS.1770-4, the measurement Overlay's own switch uses), and brought to −20 LUFS, never past a sample peak of −1 dBFS and never more
  than 24 dB up. The master WAV does not change; the gain is applied when a clip is played or exported.
- The caption shows 1.1.0, the baseline; the release that brings M3 carries its own number.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 180 | Where the even level lives | Automatic, a setting: [in Ajustes](png/180-volumen-A1-en-ajustes.png), [in the project](png/180-volumen-A2-en-el-proyecto.png) and [in the Library](png/180-volumen-A3-en-la-biblioteca.png) | [A, and a volume per clip](png/180-volumen-B-ajuste-por-clip.png) | [Only when exporting](png/180-volumen-C-solo-al-exportar.png) | **A** |
| 181 | [What levelling does](png/181-volumen-que-hace.png) (common) | | | | as drawn |

## Alternatives

- **180 A · Automatic, a setting.** «Igualar el volumen de los clips» joins «Reducción de ruido de fondo» in Ajustes → Procesado (A1),
  on by default, and each project can follow it or set its own in «Ajustes del proyecto» → Audio (A2), as noise reduction does (D14).
  With it on, every clip of the Library plays at the even level, extracted, edited or composed, old or new, and every export writes it
  so; the Library's detail says by how much in a chip, «Volumen igualado · +21 dB» (A3). The waveform is drawn at the level it plays.
  Turning it off brings back every clip as it was cut, since the masters never change.
- **180 B · A, and a volume per clip.** Everything in A, plus a «Volumen» row in the Library's editor: a slider from −12 to +12 dB
  around the even level, its value and «Igualar» to go back to it. Moving it is a draft, saved with «Aprobar» or «Guardar cambios»
  like the edges, undone like any edit, and exported with the clip. Drawn on «Aaargh!», still the loudest after levelling, taken down
  6 dB; its chip reads «Igualado +1 dB · tuyo −6 dB».
- **180 C · Only when exporting.** A switch in the project's «Exportación» tab, under the profiles: the exported files come out even,
  the `.cvo` too («Volumen igualado» in what will be generated), and the Library keeps playing every clip as it was cut.
- **181 · What levelling does (common).** Eight clips before and after: five phrases and a laugh from 29 dB apart to the same level;
  a scream whose peak stops it at −23; an effort sound that would need +32 dB, raised the most allowed (+24) and left a little
  quieter; a clip from a louder source taken down 8 dB.

## Questions settled with the choice (D251)

1. The even level is heard in the Library and written by the exports, not only written by the exports (C).
2. Clips already published are levelled too: at once in the Library, and the next export writes the audio folders and the `.cvo` again
   (D118 keeps the files' names and numbers); a `.cvo` already imported into Overlay stays as it was until it is exported and imported
   again. Levelling only the clips cut from now on was the other way.
3. On by default, in existing projects too, rather than off until it is switched on.
