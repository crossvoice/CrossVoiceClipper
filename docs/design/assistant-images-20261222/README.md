# An image in the assistant · mockups (2026-12-22)

I want to paste a screenshot into the assistant, or drop an image on it, and ask about it: about Clipper or about one of my projects. These sheets draw how
the image goes into the box, its thumbnail, removing it, and how the question and its answer show it, on the panel as M6.2 and M7.3 left it. The
[audit](../../crossvoice-clipper/reports/ASSISTANT-IMAGES-AUDIT-20261222.md) has where the image goes, what it costs and the measurement it needs first.

**State:** drawn on 2026-12-22; I went with 248 A, the thumbnail in the box. On 2026-12-23 I chose several images with one question, up to 10, and drew 251 for them; 249 says the limit. I chose 250 A, the image reader with the model, and 251 A, the thumbnails in a row. I chose them on sheets that were
numbered 229 A, 231 A and 232 A: 229–231 are now the languages' (`i1-languages-20261222`), so 229 became 248, 230 is 249, 231 is 250 and 232 is 251.

## How to read the mockups

- Static PNGs of 2400 × 1350, at 2048 × 1152 logical pixels, close to a maximized window on my monitor; 248 shows three moments side by side.
- The copy is Spanish, my language; the English catalog gets the same texts. The web client does the same as the Desktop.
- **The capture is a drawn sheet:** 182 B, the Library of the made-up «Mandalorian» project. The answer reads what that sheet shows. Sizes are the catalog's;
  times are made up.
- `build.py` takes the panel and its pieces from M6.2's build.py (and so from the 194–210 sheets); `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 248 | The image in the box, in my question and in the answer | [A thumbnail in the box](png/248-imagen-A-miniatura-en-la-caja.png) | [One line, as a pasted text](png/248-imagen-B-una-linea-como-el-texto-pegado.png) | [Large, with a zone marked](png/248-imagen-C-grande-con-una-zona-marcada.png) | **A** |
| 249 | Common: [dropping it, the first wait, a model that does not read images, an order](png/249-comun.png); [what does not go with an image](png/249-comun-2-lo-que-no-va.png) | | | | |
| 250 | The image reader's download | [With the model](png/250-descarga-A-con-el-modelo.png) | [The first time I paste an image](png/250-descarga-B-la-primera-vez.png) | | **A** |
| 251 | Several images with one question | [Thumbnails in a row](png/251-varias-A-miniaturas-en-fila.png) | [In a grid](png/251-varias-B-cuadricula.png) | | **A** |
| 251 | Common: [how many](png/251-varias-comun.png) | | | | |

## Alternatives

- **248 A · A thumbnail in the box.** Pasted with Ctrl + V, dropped on the panel or chosen with the image button beside the permission's: a thumbnail at the top
  of the box with its size, and «×» on its corner to remove it. In my question the image goes at the message's width, above the words; a click opens it
  larger over the conversation, with «Cerrar». The answer is text, as always, with the guide's section it comes from.
- **248 B · One line, as a pasted text.** As 197 A draws a pasted text: a line over the box, «Captura pegada · 2400 × 1350», with «Ver» and «×». In my question
  the same line, and «Ver» unfolds the image inside the message. The conversation stays as compact as now; the image is seen only when I open it.
- **248 C · Large, with a zone marked.** The image at the panel's width over the box, with «Marcar una zona»: I drag a rectangle over what I mean, and it is drawn
  on the image the model reads, so «este clip» is the one marked. «Quitar la marca» and «Quitar la imagen». In my question the image with its mark. It costs no
  more tokens; whether the model reads the mark well has to be measured too.

## Common (249)

- **Dropping an image** on the panel shows where it goes, with the limits: PNG or JPG, up to 16 MB and 8,192 pixels a side, one a question.
- **The first image after the model loads** waits while llama-server starts again with the image reader («Preparando el modelo para leer imágenes»), with
  «Cancelar»; it stays ready until the model's memory is released.
- **A model that does not read images** (an imported one, or Qwen 3.5 4B if the measurement says so): the thumbnail dimmed, the reason and where to change the
  model; the image cannot be sent until it is removed.
- **An order with an image** («Apruébalo», with the clip open in the Library) is a card, as without one, but it always asks, also with «Revisión automática».
- **What does not go with an image:** a search in the wikis (it says that searches go without images); a pasted text and an image together (the image replaces
  the text, which can be brought back); an image that cannot be used (its reason over the box).
- **Privacy:** the box says that only the model on this PC reads the image and that it is forgotten with the conversation.

## Several images (251)

- **In the box,** a numbered thumbnail for each image, each with its «×», and how many there are against the limit: «3 imágenes · hasta 10 por pregunta». Pasting
  again or dropping more adds them after the others; the numbers are the order they are in, and the answer uses them («la segunda imagen»).
- **251 A · Thumbnails in a row.** In my question, the same thumbnails in a row above the words; a click opens the one clicked, larger, with «‹ ›» and «2 de 3».
- **251 B · In a grid.** In my question, the images at the message's width two by two, the first whole when they are odd; a click opens the one clicked the same way.
- **How many (common):** 10 a question. With the model shared between the card and system memory (its conversation is 8,192 tokens), 4: each image takes about
  1,000 tokens. With the limit reached, the image button is dimmed and the box says why; an image beyond it is not added, with the reason.

## The download (250)

- **250 A · With the model.** The model's card in Modelos says its size with the image reader: Qwen4 35B A3B 27.5 GB instead of 26.6, Qwen 3.5 4B 3.3 GB
  instead of 2.6. Every PC that already has the model checks it again and downloads that part. As built: only Qwen4's, since the 4B does not read images by the measurement; and the
  model is not checked again and works while its reader downloads.
- **250 B · The first time I paste an image.** A card in the panel says what is missing and its size, with «Ahora no» and «Descargar»; while it downloads, the
  question waits, with «Pausar». Modelos lists the image reader under its model, with «Quitar»; without it, the row says when it is downloaded.
