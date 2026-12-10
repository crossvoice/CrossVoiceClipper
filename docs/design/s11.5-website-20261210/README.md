# S11.5 · Clipper on the CrossVoice website · mockups (2026-12-10)

Slice S11.5 of the [roadmap](../../crossvoice-clipper/ROADMAP.md), after the
[S11.5 audit](../../crossvoice-clipper/reports/S11.5-AUDIT-20261210.md) and its choices: a page of its own with a band on the Home,
direct downloads plus «all versions on GitHub», all 30 languages, and the link inside Overlay later. The page lives in CrossVoice
Overlay's website, so these mockups use a copy of that site's stylesheet, Manrope (OFL, `html/site/fonts/OFL.txt`) and logos, in
`html/site/`.

**State:** drawn on 2026-12-10; I went with 125 B and 126 A (D204).

## How to read the mockups

- Static PNGs at 1600 × 1900 CSS pixels, rendered at scale 1 with headless Edge (`render.ps1`); `build.py` writes the HTML.
- The copy is Spanish; the site publishes every language from its English source.
- The release facts are 1.0.0's (size, date, SHA-256). The screenshot is the settled Library mockup 71 A, standing in for a real capture.
- On the Home mockups the hero and the compatibility logos are placeholders; only the new piece is drawn in full.
- The «Clipper» link in the header and «CrossVoice Clipper» in the footer's Product column are drawn in Clipper's blue so they can be
  seen; on the real site they would be ordinary links.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 125 | Clipper's page (`/clipper/`) | [In the site's pink](png/125-clipper-A-rosa.png) | [In Clipper's blue](png/125-clipper-B-azul.png) | [Downloads first, blue](png/125-clipper-C-descarga-primero.png) | **B** |
| 126 | The band on the Home | [A strip under «Funciona con»](png/126-home-A-franja.png) | [A card in Funciones](png/126-home-B-tarjeta.png) | [A section before Overlay's download](png/126-home-C-seccion.png) | **A** |

## Alternatives

- **125 A · In the site's pink.** The Download page's layout: the title with Clipper's icon, a capture beside a card with the version
  and one row per system, then three feature tiles, the requirements and the privacy note. Clipper looks like part of the site.
- **125 B · In Clipper's blue.** The same page with Clipper's accent on the heading, buttons and tiles; the site's header and footer
  stay pink. Clipper looks like its own app, hosted by the site.
- **125 C · Downloads first.** A centred hero with two download cards (Windows, Linux), then «how it works» in four steps, the
  requirements and the privacy note; no header link, only the footer. The shortest path to the file.
- **126 A · A strip.** One line under the compatibility logos with Clipper's icon and «Conocer Clipper»; plus the header link.
- **126 B · A card.** A wide card closing the Funciones grid, with a capture; footer link only.
- **126 C · A section.** «También de CrossVoice» with a capture and three points, before Overlay's own download; plus the header link.
