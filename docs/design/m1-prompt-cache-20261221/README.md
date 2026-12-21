# M1 · The language model's extra memory mockups (2026-12-21)

llama-server keeps the prompts it has already read in system memory, up to 8 GB unless told otherwise. Measured, 1 GB keeps most of the
time it saves (D259, [EXPERIMENT_LOG](../../crossvoice-clipper/EXPERIMENT_LOG.md), 2026-12-21). These screens are where that amount can be
changed (D52), in the settled [visual system](../visual-system/VISUAL-SYSTEM.md) (D53).

**State:** drawn on 2026-12-21; I went with 202 A (D259).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the English catalog gets the same texts.
- 201's page is M3's Ajustes (180 A1) and 202's is M1's Modelos (172 A), on a PC at Clipper's floor.
- `build.py` reads the helpers of those two generators; `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 201 | A row in Ajustes → Procesado | [Five steps](png/201-memoria-A-escala.png) | [A list](png/201-memoria-B-lista.png) | [A number in MB](png/201-memoria-C-numero.png) | in Modelos instead (202) |
| 202 | In Modelos, with the active model | [A second line in its strip](png/202-en-modelos-A-en-la-franja.png) | [A row under the models](png/202-en-modelos-B-bajo-los-modelos.png) | [A list in the strip](png/202-en-modelos-C-lista-en-la-franja.png) | **A** |

[What each value gives](png/202-que-da-cada-valor.png) draws a line under the steps with each value's gain and cost.

## What changed when it was built

- The text is «Más memoria: clasifica un poco más rápido. Menos memoria: deja más RAM libre para otros programas.»: it says what each side
  gives, which the drawn ones did not make clear.
- The line under the steps says «Recomendado: 1 GB», or «Se aplicará la próxima vez que se cargue el modelo» while a loaded model still uses
  another amount. The gain of each value is in the user's guide.
- The icon is the memory module of 174 B.
