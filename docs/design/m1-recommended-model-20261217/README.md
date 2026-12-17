# M1 · Qwen4 as the recommended model mockups (2026-12-17)

Slice M1 of the [roadmap](../../crossvoice-clipper/ROADMAP.md), after the [M1 audit](../../crossvoice-clipper/reports/M1-AUDIT-20261217.md):
Qwen4 35B A3B becomes the recommended language model, keeps its experts in system memory on a card where it does not fit whole, and
Qwen 3.5 4B stays as an optional model (D244); a notice after an update with the 4B active offers the change (D245); under 32 GB of
system memory Clipper warns and suggests the 4B (D246). The screens start from the settled Models page (21 A with 23 A's banners) and
the first start's download (22 B), as the 1.1.0 Desktop shows them, in the settled [visual system](../visual-system/VISUAL-SYSTEM.md)
(D52, D53), with N1's side menu.

**State:** drawn on 2026-12-17; I went with 172 A, 173 A, 174 B and 175 A (D247).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is illustrative.** The models' figures are D244's: Qwen4 35B A3B is 26,6 GB in two files and takes ≈ 14,7 GB of a card
  whole; Qwen 3.5 4B is 2,6 GB and takes ≈ 2,9 GB. The PCs, projects, times and free space are invented.
- **The PCs.** 172, 173 and 175 are a PC at Clipper's floor: an NVIDIA GeForce RTX 3070 with 8 GB and 32 GB of system memory. There
  Qwen4 fills the ≈ 3,5 GB the card leaves the language model, keeps the rest in ≈ 20 GB of system memory and extracts about 4 times
  slower. 174 is the same card with 16 GB of system memory; there the memory warning takes the place of 172's slowness note, since
  without 32 GB the experts have nowhere to go.
- **Numbers agree across screens.** The included downloads are 3,7 + 0,2 + 1,6 + 0,1 + 0,3 + 0,2 = 6,1 GB, so the first start
  downloads 32,7 GB with Qwen4 (≈ 37 GB on disk) and 8,7 GB with the 4B (≈ 13 GB). The moment drawn has the engine and the tools
  verified and transcription at 25 %: 4,3 GB.
- 174's Models page is a 16 GB PC whose active model is still Qwen4, chosen anyway at the first start, so the suggestion has
  something to do.
- One sentence carries the slowness in Models, the first start and the update notice: «En esta tarjeta no cabe entero: parte del
  modelo irá a la memoria del sistema y extraer será unas 4 veces más lento.» 175 is drawn on the floor PC, so its notice carries it;
  on a card that holds the model whole that line is not shown.
- The Models pages end at the included models; the model folder strip under them does not change and sits below the fold.
- The caption shows 1.1.0, the baseline; the release that brings M1 carries its own number.
- The web client does the same as the Desktop.
- `build.py` writes the HTML and `render.ps1` the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 172 | The recommended model on a card it does not fit whole (Models) | [A note in the model's card](png/172-tarjeta-A-nota-en-el-modelo.png) | [A notice with the graphics card](png/172-tarjeta-B-aviso-en-la-tarjeta.png) | [A chip and the loaded state](png/172-tarjeta-C-etiqueta-y-carga.png) | **A** |
| 173 | The first start's download on that PC | [The recommended model with a note, the 4B as an option](png/173-primer-inicio-A-recomendado-con-nota.png) | [Two models side by side](png/173-primer-inicio-B-dos-opciones.png) | — | **A** |
| 174 | Under 32 GB of system memory | A warning above the models, [in Models](png/174-memoria-A-aviso-en-modelos.png) and [at the first start](png/174-memoria-A-aviso-en-el-primer-inicio.png) | In the models' rows, [in Models](png/174-memoria-B-en-los-modelos.png) and [at the first start](png/174-memoria-B-en-el-primer-inicio.png) | — | **B** |
| 175 | The notice after an update with the 4B active | [A dialog when Clipper starts](png/175-aviso-A-dialogo-al-iniciar.png) | [A banner in Proyectos](png/175-aviso-B-franja-en-proyectos.png) | [A dot on «Modelos»](png/175-aviso-C1-punto-en-modelos.png), then [the notice in Modelos](png/175-aviso-C2-en-modelos.png) | **A** |

## Alternatives

Common to all: Qwen4 35B A3B carries «Recomendado» and the description «Preciso para clasificar frases cortas y traducirlas.»; Qwen 3.5
4B loses the mark and reads «Más ligero y más rápido, a cambio de clips menos precisos.».

- **172 A · A note in the model's card.** The amber sentence sits in Qwen4's card, under its file and GPU memory; the strip shows it
  loaded, 3,5 GB of 8 GB.
- **172 B · A notice with the graphics card.** The active model strip grows a row: «Qwen4 35B A3B no cabe entero en esta tarjeta
  gráfica», with the system memory it uses (≈ 20 GB of 32 GB), the 4 times, and «Usar Qwen 3.5 4B».
- **172 C · A chip and the loaded state.** Qwen4's card carries «Más lento en esta tarjeta» where an imported model shows «No probado
  por CrossVoice», with the sentence as its tooltip; the strip says the model is loaded with part of it in system memory.
- **173 A · The recommended model with a note.** Qwen4 is the last row, with the amber sentence under it and «¿Prefieres velocidad?»
  offering «Descargar Qwen 3.5 4B en su lugar».
- **173 B · Two models side by side.** The language model leaves the table: «Modelo de lenguaje · elige uno» shows Qwen4 (chosen) and
  the 4B as two options, each with its download, its speed on this card and how precise its clips are; choosing changes the total.
- **174 A · A warning above the models.** In Models, an amber banner «Este PC tiene poca memoria para el modelo recomendado» with
  «Descargar y usar Qwen 3.5 4B». At the first start the same warning sits above the list, the 4B is the one downloaded, and «Descargar
  el recomendado de todos modos» switches it back.
- **174 B · In the models' rows.** In Models, Qwen4's card says it needs 32 GB and this PC has 16 GB; the 4B carries «Sugerido para
  este PC». At the first start both rows are listed: Qwen4 greyed, «No se descarga», with the reason and «Descargarlo igualmente»; the
  4B marked and waiting.
- **175 A · A dialog when Clipper starts.** Once, over Proyectos: the active model, the recommended one and its download, that the 4B
  stays active until the download ends, the card and the slowness; «Ahora no» or «Descargar y usar».
- **175 B · A banner in Proyectos.** The same content in one banner above the list, with «Ahora no» and «Descargar y usar».
- **175 C · Only in Modelos.** A dot on «Modelos» in the side menu (C1, with its tooltip); in Modelos the banner of B sits at the top
  (C2), and the dot goes with either answer.
