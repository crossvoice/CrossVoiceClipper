// D292 (248 A, 249, 251 A): images with a question in the assistant's panel, against the «images» scenario: the «library» projects with a fake model at 32,768 tokens
// that reads images; for a question with images it zooms on the second (or the first), searches the guide and answers naming the image and how many it got. «hold-images» holds it
// after its zoom. «images-model»: the model reads no images; «images-missing»: its image reader is not on this PC.
import { deflateSync } from 'node:zlib';
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

function crc(bytes: Buffer): number {
  let c = 0xFFFFFFFF;
  for (const b of bytes) {
    c ^= b;
    for (let k = 0; k < 8; k++) c = (c >>> 1) ^ (c & 1 ? 0xEDB88320 : 0);
  }
  return ~c >>> 0;
}

function chunk(type: string, body: Buffer): Buffer {
  const out = Buffer.alloc(body.length + 12);
  out.writeUInt32BE(body.length, 0);
  out.write(type, 4, 'latin1');
  body.copy(out, 8);
  out.writeUInt32BE(crc(out.subarray(4, 8 + body.length)), 8 + body.length);
  return out;
}

/** A screen of a color with a lighter band at its top, as a capture's title bar, so each thumbnail is told apart. */
function picture(width: number, height: number, [r, g, b]: readonly number[]): Buffer {
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header[8] = 8;
  header[9] = 2;
  const raw = Buffer.alloc((width * 3 + 1) * height);
  for (let y = 0; y < height; y++) {
    const band = y < height / 6 ? 90 : 0;
    for (let x = 0; x < width; x++) {
      const at = y * (width * 3 + 1) + 1 + x * 3;
      raw[at] = Math.min(255, r! + band);
      raw[at + 1] = Math.min(255, g! + band);
      raw[at + 2] = Math.min(255, b! + band);
    }
  }
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header), chunk('IDAT', deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}

const colors = [[40, 60, 110], [30, 110, 70], [120, 50, 50], [110, 90, 30], [70, 50, 120], [30, 100, 110]] as const;
const png = (width: number, height: number, color = 0, name = `capture-${width}x${height}.png`) => ({ name, mimeType: 'image/png', buffer: picture(width, height, colors[color % colors.length]!) });
type FileGiven = ReturnType<typeof png>;

async function open(page: Page, clipper: Clipper) {
  await page.goto(clipper.launch);
  await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('AssistantTab').click();
  await expect(page.getByTestId('AssistantPanel')).toBeVisible();
}

/** A line to the fixture Host, and the answer it prints. */
const say = (clipper: Clipper, line: string, answer?: string) => new Promise<void>(resolve => {
  if (answer) clipper.process.stdout!.on('data', (c: Buffer) => { if (c.toString().includes(answer)) resolve(); });
  clipper.process.stdin!.write(line + '\n');
  if (!answer) resolve();
});

const given = (files: FileGiven[]) => files.map(f => ({ name: f.name, mimeType: f.mimeType, base64: f.buffer.toString('base64') }));

/** Ctrl + V of a copied image in the box, as the browser gives it; the PC's own clipboard is not touched. */
async function pasteImage(page: Page, file: FileGiven) {
  await page.getByTestId('AssistantInput').evaluate((el, files) => {
    const data = new DataTransfer();
    for (const f of files) data.items.add(new File([Uint8Array.from(atob(f.base64), c => c.charCodeAt(0))], f.name, { type: f.mimeType }));
    const event = new Event('paste', { bubbles: true, cancelable: true });
    Object.defineProperty(event, 'clipboardData', { value: data });
    el.dispatchEvent(event);
  }, given([file]));
}

/** Pastes a text as the keyboard does: the box decides whether it goes apart. */
async function pasteText(page: Page, text: string) {
  await page.getByTestId('AssistantInput').evaluate((el, value) => {
    // As Ctrl + V in the box: it has the focus. Firefox gives no text in an event made by a page, so it is given here.
    (el as HTMLTextAreaElement).focus();
    const event = new ClipboardEvent('paste', { bubbles: true, cancelable: true });
    Object.defineProperty(event, 'clipboardData', { value: { getData: () => value } });
    if (el.dispatchEvent(event)) document.execCommand('insertText', false, value);
  }, text);
}

/** Files dragged over the panel («dragenter») or dropped on it («drop»). */
async function drag(page: Page, how: 'dragenter' | 'drop', files: FileGiven[]) {
  await page.getByTestId('AssistantMessages').evaluate((el, { how, files }) => {
    const data = new DataTransfer();
    for (const f of files) data.items.add(new File([Uint8Array.from(atob(f.base64), c => c.charCodeAt(0))], f.name, { type: f.mimeType }));
    const event = new Event(how, { bubbles: true, cancelable: true });
    Object.defineProperty(event, 'dataTransfer', { value: data });
    el.dispatchEvent(event);
  }, { how, files: given(files) });
}

const tiles = (page: Page) => page.getByTestId('AssistantImageTile');
const choose = (page: Page, files: FileGiven[]) => page.getByTestId('AssistantImageFile').setInputFiles(files);

test('assistant images: the ones added right as the panel opens wait until it has read what a question takes', async ({ page }) => {
  const clipper = await startClipper('images', 'es');
  try {
    await page.route('**/api/assistant', async route => { await new Promise(r => setTimeout(r, 1500)); await route.continue(); });
    await open(page, clipper);
    await choose(page, [png(640, 360, 0), png(800, 450, 1)]);
    await expect(tiles(page)).toHaveCount(2);
    await expect(page.getByTestId('AssistantImagesCount')).toContainText('2 imágenes');
    await expect(page.getByTestId('AssistantPanel')).not.toContainText('No se han añadido');
  } finally {
    await clipper.stop();
  }
});

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`assistant images (${language}): three added and numbered, one removed, asked with no words, the question's thumbnails, the zoom while it looks, the answer and the viewer`, async ({ page }) => {
    const clipper = await startClipper('images', language);
    try {
      await open(page, clipper);
      // Two chosen with the image button, one pasted with Ctrl + V: numbered in the order I added them.
      await expect(page.getByTestId('AssistantImageButton')).toHaveAttribute('title', es ? 'Añadir imágenes' : 'Add images');
      await choose(page, [png(640, 360, 0), png(800, 450, 1)]);
      await expect(tiles(page)).toHaveCount(2);
      await pasteImage(page, png(1200, 675, 2));
      await expect(tiles(page)).toHaveCount(3);
      await expect(tiles(page).nth(0)).toHaveAttribute('data-size', '640x360');
      await expect(tiles(page).nth(1)).toHaveAttribute('data-size', '800x450');
      await expect(tiles(page).nth(2)).toHaveAttribute('data-size', '1200x675');
      await expect(tiles(page).locator('.n')).toHaveText(['1', '2', '3']);
      // The thumbnails are drawn (the page shows no object URLs).
      await expect.poll(() => tiles(page).locator('img').evaluateAll((images: HTMLImageElement[]) => images.map(i => i.complete && i.naturalWidth > 0))).toEqual([true, true, true]);
      await expect(page.getByTestId('AssistantImagesCount')).toContainText(es ? '3 imágenes' : '3 images');
      await expect(page.getByTestId('AssistantImagesCount')).toContainText(es ? 'hasta 10 por pregunta' : 'up to 10 a question');
      await expect(page.getByTestId('AssistantImagesPrivate')).toHaveText(es ? 'Las imágenes solo las lee el modelo de tu equipo. No se guardan: se olvidan al cerrar la conversación.'
        : 'Only the model on your PC reads the images. They are not saved: they are forgotten when the conversation closes.');
      await expect(page.getByTestId('AssistantInput')).toHaveValue('');
      await expect(page.getByTestId('AssistantSend')).toBeEnabled();
      await shot(page, `251-box-${language}`);
      // «×» on the second: the third becomes the second; one more goes after them.
      await tiles(page).nth(1).getByTestId('AssistantImageRemove').click();
      await expect(tiles(page)).toHaveCount(2);
      await expect(tiles(page).nth(1)).toHaveAttribute('data-size', '1200x675');
      await expect(tiles(page).nth(1)).toHaveAttribute('data-number', '2');
      await expect(page.getByTestId('AssistantImagesCount')).toContainText(es ? '2 imágenes' : '2 images');
      await choose(page, [png(960, 540, 3)]);
      await expect(tiles(page)).toHaveCount(3);
      await expect(tiles(page).nth(2)).toHaveAttribute('data-size', '960x540');
      // Asked with no words; the model is held after its zoom.
      await say(clipper, 'hold-images', 'held-images');
      await page.getByTestId('AssistantSend').click();
      await expect(tiles(page)).toHaveCount(0);
      await expect(page.getByTestId('AssistantImagesPrivate')).toHaveCount(0);
      const question = page.getByTestId('AssistantQuestion').last();
      await expect(question.getByTestId('AssistantQuestionImage')).toHaveCount(3);
      await expect(question.getByTestId('AssistantQuestionImage').locator('.n')).toHaveText(['1', '2', '3']);
      // Shown from the Host, as they were sent.
      await expect.poll(() => question.getByTestId('AssistantQuestionImage').locator('img').evaluateAll((images: HTMLImageElement[]) => images.map(i => (i.complete ? i.naturalWidth : 0))))
        .toEqual([640, 1200, 960]);
      const looks = page.getByTestId('AssistantLooks').last();
      await expect(looks).toHaveAttribute('data-ended', 'false');
      await expect(page.getByTestId('AssistantLooksTitle')).toHaveText(es ? 'Mirando las imágenes' : 'Looking at the images');
      await expect(page.getByTestId('AssistantLooksRules')).toHaveText(es ? 'Solo mira las imágenes y la guía: no cambia nada. Se acerca a una parte de una imagen para leer lo que es pequeño.'
        : 'It only looks at the images and the guide: it changes nothing. It zooms in on part of an image to read what is small.');
      await expect(looks.getByTestId('AssistantLook')).toHaveCount(1);
      await expect(looks.getByTestId('AssistantLook').first()).toHaveAttribute('data-kind', 'zoom');
      await expect(looks.getByTestId('AssistantLook').first().locator('.k')).toHaveText(es ? 'Se acerca' : 'Zooms in');
      await expect(looks.getByTestId('AssistantLook').first().locator('.w')).toHaveText(es ? 'a la imagen 2' : 'on image 2');
      await expect(page.getByTestId('AssistantWaiting')).toHaveCount(0);
      await shot(page, `251-looks-${language}`);
      // Let go: it reads the guide and answers about the second image, and the list stays under the answer.
      await say(clipper, 'release-images');
      await expect(page.getByTestId('AssistantTurn').last()).toHaveAttribute('data-state', 'Done');
      await expect(page.getByTestId('AssistantWords').last()).toHaveText(es ? 'En la imagen 2 se ve la Biblioteca. Me has mandado 3.' : 'Image 2 shows the Library. You sent 3.');
      await expect(looks).toHaveAttribute('data-ended', 'true');
      await expect(looks.getByTestId('AssistantLook')).toHaveCount(2);
      await expect(looks.getByTestId('AssistantLook').nth(0)).toHaveAttribute('data-kind', 'zoom');
      await expect(looks.getByTestId('AssistantLook').nth(1)).toHaveAttribute('data-kind', 'guide');
      await shot(page, `251-answered-${language}`);
      // A click on the second opens it over the conversation; ← and → go from one to another, Escape closes it.
      await question.getByTestId('AssistantQuestionImage').nth(1).click();
      const viewer = page.getByTestId('AssistantImageViewer');
      await expect(viewer).toBeVisible();
      await expect(page.getByTestId('AssistantImageViewerTitle')).toHaveText(es ? 'Imagen 2 de 3' : 'Image 2 of 3');
      await expect(page.getByTestId('AssistantImageViewerSize')).toHaveText(es ? '1200 × 675' : '1,200 × 675');
      await expect(page.getByTestId('AssistantImageViewerAt')).toHaveText(es ? '2 de 3' : '2 of 3');
      await expect(page.getByTestId('AssistantImageViewerClose')).toHaveText(es ? 'Cerrar' : 'Close');
      await expect(viewer).toContainText(es ? '← y → pasan de una a otra.' : '← and → go from one to another.');
      await expect.poll(() => page.getByTestId('AssistantImageViewerImage').evaluate((i: HTMLImageElement) => (i.complete ? i.naturalWidth : 0))).toBe(1200);
      await shot(page, `251-viewer-${language}`);
      await page.keyboard.press('ArrowRight');
      await expect(viewer).toHaveAttribute('data-number', '3');
      await expect(page.getByTestId('AssistantImageViewerSize')).toHaveText(es ? '960 × 540' : '960 × 540');
      await expect(page.getByTestId('AssistantImageViewerNext')).toBeDisabled();
      await page.keyboard.press('ArrowLeft');
      await page.keyboard.press('ArrowLeft');
      await expect(viewer).toHaveAttribute('data-number', '1');
      await expect(page.getByTestId('AssistantImageViewerTitle')).toHaveText(es ? 'Imagen 1 de 3' : 'Image 1 of 3');
      await expect(page.getByTestId('AssistantImageViewerPrevious')).toBeDisabled();
      await page.getByTestId('AssistantImageViewerNext').click();
      await expect(viewer).toHaveAttribute('data-number', '2');
      await page.keyboard.press('Escape');
      await expect(viewer).toHaveCount(0);
      await question.getByTestId('AssistantQuestionImage').nth(0).click();
      await expect(viewer).toHaveAttribute('data-number', '1');
      await page.getByTestId('AssistantImageViewerClose').click();
      await expect(viewer).toHaveCount(0);
      await expect(page.getByTestId('AssistantWords').last()).toBeVisible();
    } finally {
      await clipper.stop();
    }
  });

  test(`assistant images (${language}): ten a question: the eleventh is not added, the button is dimmed and the box says why`, async ({ page }) => {
    const clipper = await startClipper('images', language);
    try {
      await open(page, clipper);
      await choose(page, Array.from({ length: 11 }, (_, i) => png(320 + 8 * i, 180, i, `capture-${i + 1}.png`)));
      await expect(tiles(page)).toHaveCount(10);
      await expect(page.getByTestId('AssistantImageAdding')).toHaveCount(0);
      await expect(tiles(page).last()).toHaveAttribute('data-number', '10');
      await expect(tiles(page).last()).toHaveAttribute('data-size', '392x180');
      await expect(page.getByTestId('AssistantImagesNote')).toHaveText(es ? 'No se ha añadido 1: caben 10 por pregunta.' : '1 was not added: a question takes 10.');
      await expect(page.getByTestId('AssistantImagesCount')).toContainText(es ? '10 imágenes' : '10 images');
      await expect(page.getByTestId('AssistantImageButton')).toBeDisabled();
      await shot(page, `251-left-${language}`);
      // One removed: room for one more, which fills the box again.
      await tiles(page).first().getByTestId('AssistantImageRemove').click();
      await expect(tiles(page)).toHaveCount(9);
      await expect(page.getByTestId('AssistantImagesNote')).toHaveCount(0);
      await expect(page.getByTestId('AssistantImageButton')).toBeEnabled();
      await pasteImage(page, png(480, 270, 5));
      await expect(tiles(page)).toHaveCount(10);
      await expect(tiles(page).last()).toHaveAttribute('data-size', '480x270');
      await expect(page.getByTestId('AssistantImagesNote')).toHaveText(es ? 'Ya hay 10, las que caben en una pregunta. Quita una para añadir otra.'
        : 'There are 10 already, as many as a question takes. Remove one to add another.');
      await expect(page.getByTestId('AssistantImageButton')).toBeDisabled();
      await shot(page, `251-full-${language}`);
      // The ten go with one question.
      await page.getByTestId('AssistantInput').fill(es ? '¿Cuál de estas tiene algo mal?' : 'Which of these has something wrong?');
      await page.getByTestId('AssistantSend').click();
      await expect(page.getByTestId('AssistantTurn').last()).toHaveAttribute('data-state', 'Done');
      await expect(page.getByTestId('AssistantQuestion').last().getByTestId('AssistantQuestionImage')).toHaveCount(10);
      await expect(page.getByTestId('AssistantQuestion').last()).toContainText(es ? '¿Cuál de estas tiene algo mal?' : 'Which of these has something wrong?');
      await expect(page.getByTestId('AssistantWords').last()).toHaveText(es ? 'En la imagen 2 se ve la Biblioteca. Me has mandado 10.' : 'Image 2 shows the Library. You sent 10.');
      await expect(page.getByTestId('AssistantImageButton')).toBeEnabled();
    } finally {
      await clipper.stop();
    }
  });

  test(`assistant images (${language}): dropped on the panel; images and a pasted text replace each other and come back; an image that cannot be used stays out`, async ({ page }) => {
    const clipper = await startClipper('images', language);
    try {
      await open(page, clipper);
      const lines = es ? ['saludo', 'recargando', 'definitiva lista', 'carcajada malvada', 'racha', 'retirada', 'emboscada', '¿quién anda ahí?']
        : ['hello', 'reloading', 'ultimate ready', 'evil laugh', 'streak', 'retreat', 'ambush', "who's there?"];
      const pasted = page.locator('.assistant-composer').getByTestId('AssistantPasted');
      await pasteText(page, lines.join('\n'));
      await expect(pasted).toHaveAttribute('data-lines', '8');
      // Dragged over the panel: where it goes, with the limits; dropped, it replaces the pasted text, which can come back.
      await drag(page, 'dragenter', [png(1280, 720, 4)]);
      const drop = page.getByTestId('AssistantImagesDrop');
      await expect(drop).toContainText(es ? 'Suelta las imágenes para preguntar por ellas' : 'Drop the images to ask about them');
      await expect(drop).toContainText(es ? 'PNG o JPG, hasta 16 MB y 8192 píxeles por lado. Hasta 10 por pregunta.' : 'PNG or JPG, up to 16 MB and 8192 pixels a side. Up to 10 a question.');
      await shot(page, `249-drop-${language}`);
      await drag(page, 'drop', [png(1280, 720, 4)]);
      await expect(drop).toHaveCount(0);
      await expect(tiles(page)).toHaveCount(1);
      await expect(tiles(page).first()).toHaveAttribute('data-size', '1280x720');
      await expect(pasted).toHaveCount(0);
      await expect(page.getByTestId('AssistantImagesReplaced')).toContainText(es ? 'Han sustituido al texto pegado: una pregunta lleva imágenes o un texto pegado, no los dos.'
        : 'They replaced the pasted text: a question carries images or a pasted text, not both.');
      await expect(page.getByTestId('AssistantImagesRestore')).toHaveText(es ? 'Recuperar el texto' : 'Bring the text back');
      await shot(page, `249-replaced-${language}`);
      await page.getByTestId('AssistantImagesRestore').click();
      await expect(pasted).toHaveAttribute('data-lines', '8');
      await expect(tiles(page)).toHaveCount(0);
      await expect(page.getByTestId('AssistantImagesReplaced')).toHaveCount(0);
      // An image chosen replaces it again; a long text pasted then replaces the image, which comes back.
      await choose(page, [png(640, 360, 1)]);
      await expect(tiles(page)).toHaveCount(1);
      await expect(pasted).toHaveCount(0);
      await pasteText(page, lines.slice(0, 6).join('\n'));
      await expect(pasted).toHaveAttribute('data-lines', '6');
      await expect(tiles(page)).toHaveCount(0);
      await expect(page.getByTestId('AssistantImagesReplaced')).toContainText(es ? 'El texto pegado ha sustituido a las imágenes' : 'The pasted text replaced the images');
      await expect(page.getByTestId('AssistantImagesRestore')).toHaveText(es ? 'Recuperar las imágenes' : 'Bring the images back');
      await shot(page, `249-replaced-by-${language}`);
      await page.getByTestId('AssistantImagesRestore').click();
      await expect(tiles(page)).toHaveCount(1);
      await expect(tiles(page).first()).toHaveAttribute('data-size', '640x360');
      await expect(pasted).toHaveCount(0);
      // A few words pasted stay where I write, beside the image.
      await pasteText(page, es ? '¿qué es esto?' : 'what is this?');
      await expect(page.getByTestId('AssistantInput')).toHaveValue(es ? '¿qué es esto?' : 'what is this?');
      await expect(tiles(page)).toHaveCount(1);
      // What is not a PNG or a JPG stays out, with its reason over the box.
      await choose(page, [{ name: 'notes.png', mimeType: 'image/png', buffer: Buffer.from('these are notes, not a picture') }]);
      await expect(page.getByTestId('AssistantImageProblem')).toHaveText(es ? 'Esa imagen no se puede usar: tiene que ser PNG o JPG.' : 'That image cannot be used: it must be PNG or JPG.');
      await expect(tiles(page)).toHaveCount(1);
      await shot(page, `249-unusable-${language}`);
    } finally {
      await clipper.stop();
    }
  });

  for (const scenario of ['images-model', 'images-missing'] as const) {
    const model = scenario === 'images-model';
    test(`assistant images (${language}, ${scenario}): the thumbnail dimmed, why, and no sending until it is removed`, async ({ page }) => {
      const clipper = await startClipper(scenario, language);
      try {
        await open(page, clipper);
        await page.getByTestId('AssistantInput').fill(es ? '¿Por qué este clip sale como dudoso?' : 'Why is this clip doubtful?');
        await expect(page.getByTestId('AssistantSend')).toBeEnabled();
        await choose(page, [png(1280, 720, 2)]);
        await expect(tiles(page)).toHaveCount(1);
        await expect(page.getByTestId('AssistantImages')).toHaveAttribute('data-dim', 'true');
        await expect(page.getByTestId('AssistantImagesNote')).toContainText(model
          ? (es ? 'no lee imágenes. Quítalas para preguntar sin ellas, o cambia de modelo en Modelos.' : 'does not read images. Remove them to ask without them, or change the model in Models.')
          : (es ? 'Falta el lector de imágenes de' : "'s image reader is missing."));
        await expect(page.getByTestId('AssistantSend')).toBeDisabled();
        await page.getByTestId('AssistantInput').press('Enter');
        await expect(page.getByTestId('AssistantTurn')).toHaveCount(0);
        await shot(page, `249-${model ? 'model' : 'missing'}-${language}`);
        await tiles(page).first().getByTestId('AssistantImageRemove').click();
        await expect(tiles(page)).toHaveCount(0);
        await expect(page.getByTestId('AssistantImagesNote')).toHaveCount(0);
        await expect(page.getByTestId('AssistantSend')).toBeEnabled();
      } finally {
        await clipper.stop();
      }
    });
  }
}

// D284: a vertical, a narrow and the smallest window, with the panel at its usual width and at its smallest. NARROW_LANGUAGES («de,ru,ar») does the same in other languages (D286).
for (const language of process.env.NARROW_LANGUAGES?.split(',') ?? ['es', 'en']) {
  test(`assistant images (${language}): ten in the box and the viewer fit a vertical, a narrow and the smallest window`, async ({ page }) => {
    const clipper = await startClipper('images', language);
    /** Everything named is inside the part of the panel that holds it, and nothing of it is wider than its room. */
    const within = async (holder: string, ids: string[], where: string) => {
      const room = (await page.getByTestId(holder).boundingBox())!;
      for (const id of ids) {
        const at = (await page.getByTestId(id).boundingBox())!;
        expect(at.x >= room.x - 1 && at.x + at.width <= room.x + room.width + 1 && at.y >= room.y - 1 && at.y + at.height <= room.y + room.height + 1, `${where}: ${id} inside ${holder}`).toBe(true);
      }
      expect(await page.getByTestId(holder).evaluate(e => e.scrollWidth <= e.clientWidth + 1), `${where}: ${holder} not wider than its room`).toBe(true);
    };
    try {
      await open(page, clipper);
      await page.getByTestId('AssistantMode').click();
      await page.getByTestId('AssistantMode-auto').click();
      await page.getByTestId('AssistantMode').click();
      await page.getByTestId('AssistantInternet-auto').click();
      await expect(page.getByTestId('AssistantInternetChip')).toBeVisible();
      await page.getByTestId('AssistantImageFile').setInputFiles([png(1600, 900, 0), png(900, 1600, 1), png(1600, 900, 2)]);
      await expect(page.getByTestId('AssistantImageTile')).toHaveCount(3);
      await page.getByTestId('AssistantSend').click();
      await expect(page.getByTestId('AssistantWords')).toBeVisible();
      await page.getByTestId('AssistantImageFile').setInputFiles(Array.from({ length: 10 }, (_, i) => png(800, 450, i, `t${i}.png`)));
      await expect(page.getByTestId('AssistantImageTile')).toHaveCount(10);

      for (const [width, height] of [[1080, 2512], [1280, 900], [800, 900], [720, 600]] as const)
        for (const panel of ['usual', 'smallest'] as const) {
          await page.setViewportSize({ width, height });
          if (panel === 'usual') await page.getByTestId('AssistantGrip').dblclick();
          else {
            await page.getByTestId('AssistantGrip').focus();
            for (let i = 0; i < 6; i++) await page.keyboard.press('ArrowRight');
          }
          await page.waitForTimeout(150);
          const where = `${width} × ${height}, ${panel}`;
          expect(Math.round((await page.getByTestId('AssistantPanel').boundingBox())!.width), where).toBe(panel === 'usual' ? 460 : 360);
          await within('AssistantPanel', ['AssistantMode', 'AssistantImageButton', 'AssistantInternetChip', 'AssistantSend', 'AssistantInput', 'AssistantImagesCount', 'AssistantImagesPrivate'], where);
          expect((await page.getByTestId('AssistantMessages').boundingBox())!.height, `${where}: a conversation above the box`).toBeGreaterThan(60);
          await shot(page, `narrow-images-box-${width}x${height}-${panel}-${language}`);
          // What the model did to an image is read whole: «Se acerca | a la imagen 2».
          expect(await page.locator('[data-testid="AssistantLook"][data-kind="zoom"] span:is(.k, .w)').evaluateAll(all => all.filter(e => {
            const lines = document.createRange();
            lines.selectNodeContents(e);
            return e.scrollWidth > e.clientWidth + 1 || new Set([...lines.getClientRects()].map(r => Math.round(r.top))).size > 1;
          }).map(e => e.textContent)), `${where}: the zoom's row`).toEqual([]);
        }

      // The box empties, so the viewer has the conversation's place; a tall capture and a wide one both leave «‹ ›» in sight.
      while (await page.getByTestId('AssistantImageRemove').count() > 0) await page.getByTestId('AssistantImageRemove').first().click();
      await page.getByTestId('AssistantQuestionImage').nth(1).click();
      for (const [width, height] of [[1080, 2512], [1280, 900], [800, 900], [720, 600]] as const) {
        await page.setViewportSize({ width, height });
        await page.waitForTimeout(150);
        for (const at of [2, 1]) {
          await within('AssistantImageViewer', ['AssistantImageViewerTitle', 'AssistantImageViewerClose', 'AssistantImageViewerImage', 'AssistantImageViewerPrevious', 'AssistantImageViewerNext'], `${width} × ${height}, image ${at}`);
          await shot(page, `narrow-images-viewer-${width}x${height}-${at}-${language}`);
          await page.keyboard.press((at === 2) !== (language === 'ar') ? 'ArrowLeft' : 'ArrowRight');
        }
      }
    } finally { await clipper.stop(); }
  });

  for (const scenario of ['images-model', 'images-missing'] as const)
    test(`assistant images (${language}, ${scenario}): why they are not read fits the smallest window and the slimmest panel`, async ({ page }) => {
      const clipper = await startClipper(scenario, language);
      try {
        await open(page, clipper);
        await choose(page, Array.from({ length: 5 }, (_, i) => png(800, 450, i, `t${i}.png`)));
        await expect(tiles(page)).toHaveCount(5);
        await page.setViewportSize({ width: 720, height: 600 });
        await page.getByTestId('AssistantGrip').focus();
        for (let i = 0; i < 6; i++) await page.keyboard.press('ArrowRight');
        await page.waitForTimeout(150);
        const room = (await page.getByTestId('AssistantPanel').boundingBox())!;
        for (const id of ['AssistantImagesNote', 'AssistantImagesCount', 'AssistantInput', 'AssistantSend']) {
          const at = (await page.getByTestId(id).boundingBox())!;
          expect(at.x >= room.x - 1 && at.x + at.width <= room.x + room.width + 1 && at.y >= room.y - 1 && at.y + at.height <= room.y + room.height + 1, `${id} inside the panel`).toBe(true);
          expect(await page.getByTestId(id).evaluate(e => e.scrollWidth <= e.clientWidth + 1), `${id} not cut`).toBe(true);
        }
        await shot(page, `narrow-images-note-${scenario}-${language}`);
      } finally { await clipper.stop(); }
    });
}
