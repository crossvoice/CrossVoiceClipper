// M4 (D254): a project's cover in the browser (183 A) and in Exportación (184 A), against the «exports» scenario: the pencil on the banner,
// «Editar portada» with an image chosen, dropped and pasted, what is not an image, the framing with the pointer, the wheel, the slider and
// the keyboard, what is kept in the project's folder, Proyectos with images and initials, and «Quitar portada».
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { deflateSync } from 'node:zlib';
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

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

/** A picture whose left half is red and whose right half is blue, with a text that must not reach the project. */
function picture(width: number, height: number): Buffer {
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header[8] = 8;
  header[9] = 2;
  const raw = Buffer.alloc((width * 3 + 1) * height);
  for (let y = 0; y < height; y++) for (let x = 0; x < width; x++) raw[y * (width * 3 + 1) + 1 + x * 3 + (x < width / 2 ? 0 : 2)] = 255;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header), chunk('tEXt', Buffer.from('Comment\0taken at home', 'latin1')),
    chunk('IDAT', deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}

const png = (width: number, height: number, name = 'poster.png') => ({ name, mimeType: 'image/png', buffer: picture(width, height) });

/** Drops or pastes files on the page, as the browser would. */
async function give(page: Page, how: 'drop' | 'paste', files: { name: string; mimeType: string; buffer: Buffer }[]) {
  await page.evaluate(({ how, files }) => {
    const data = new DataTransfer();
    for (const f of files) data.items.add(new File([Uint8Array.from(atob(f.base64), c => c.charCodeAt(0))], f.name, { type: f.mimeType }));
    const event = new Event(how, { bubbles: true, cancelable: true });
    Object.defineProperty(event, how === 'drop' ? 'dataTransfer' : 'clipboardData', { value: data });
    document.body.dispatchEvent(event);
  }, { how, files: files.map(f => ({ name: f.name, mimeType: f.mimeType, base64: f.buffer.toString('base64') })) });
}

/** A color of the image the page shows as a cover, at a fraction of its width. */
const colorAt = (page: Page, testId: string, at: number) => page.getByTestId(testId).first().getByTestId('CoverImage').evaluate((img: HTMLImageElement, at) => {
  const canvas = document.createElement('canvas');
  canvas.width = img.naturalWidth;
  canvas.height = img.naturalHeight;
  const context = canvas.getContext('2d')!;
  context.drawImage(img, 0, 0);
  const [r, , b] = context.getImageData(Math.min(canvas.width - 1, Math.floor(at * canvas.width)), Math.floor(canvas.height / 2), 1, 1).data;
  return `${img.naturalWidth}x${img.naturalHeight} ${r! > b! ? 'red' : 'blue'}`;
}, at);

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`covers (${language}): the pencil, an image chosen, dropped and pasted, the framing, Proyectos, the .cvo, removing it`, async ({ page }) => {
    const clipper = await startClipper('exports', language);
    try {
      await page.goto(clipper.launch);
      await expect(page.getByTestId('CoverImage')).toHaveCount(0);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();

      // 183 A1: the pencil shows under the pointer, and the cover opens the panel.
      const cover = page.getByTestId('ProjectCover');
      await expect(cover).toHaveAttribute('title', es ? 'Editar portada' : 'Edit cover');
      await expect(cover.locator('.cover-pencil')).toHaveCSS('opacity', '0');
      await cover.hover();
      await expect(cover.locator('.cover-pencil')).toHaveCSS('opacity', '1');
      await shot(page, `183A1-pencil-${language}`);
      await cover.click();
      const dialog = page.getByTestId('ProjectCoverDialog');
      await expect(dialog).toBeVisible();
      await expect(dialog.getByTestId('CoverSave')).toBeDisabled();
      await expect(dialog.getByTestId('CoverRemove')).toHaveCount(0);
      await expect(dialog.getByTestId('CoverState')).toHaveText(es ? 'Sin portada, el proyecto muestra sus iniciales.' : 'Without a cover, the project shows its initials.');
      await expect(dialog.getByTestId('CoverPreview')).toContainText('MA');
      await shot(page, `183A2-empty-${language}`);

      // What is not an image, a damaged one, several files and an empty clipboard say so.
      const file = page.getByTestId('CoverFile');
      const error = dialog.getByTestId('CoverError');
      await file.setInputFiles({ name: 'notes.png', mimeType: 'image/png', buffer: Buffer.from('not a picture') });
      await expect(error).toHaveText(es ? 'Ese archivo no es una imagen PNG o JPEG.' : 'That file is not a PNG or JPEG image.');
      await file.setInputFiles({ name: 'cut.png', mimeType: 'image/png', buffer: picture(400, 200).subarray(0, 60) });
      await expect(error).toContainText(es ? 'está dañada o incompleta' : 'is damaged or incomplete');
      await give(page, 'drop', [png(40, 40), png(40, 40)]);
      await expect(error).toHaveText(es ? 'Suelta un solo archivo de imagen.' : 'Drop a single image file.');
      await give(page, 'paste', []);
      await expect(error).toHaveText(es ? 'No hay ninguna imagen copiada para pegar.' : 'There is no copied image to paste.');
      await expect(dialog.getByTestId('CoverSave')).toBeDisabled();

      // Pasted, then another dropped in its place, then the one that stays, chosen.
      const stage = dialog.getByTestId('CoverStage');
      await give(page, 'paste', [png(100, 100)]);
      await expect(dialog.getByTestId('CoverSource')).toHaveText((es ? 'Imagen pegada' : 'Pasted image') + ' · 100 × 100');
      await expect(error).toHaveCount(0);
      await give(page, 'drop', [png(300, 600, 'tall.png')]);
      await expect(dialog.getByTestId('CoverSource')).toHaveText('tall.png · 300 × 600');
      await expect(stage).toHaveAttribute('data-region', '0,150,300,300');
      await file.setInputFiles(png(1600, 800));
      await expect(dialog.getByTestId('CoverSource')).toHaveText('poster.png · 1600 × 800');

      // The framing starts filled; the keyboard, the pointer, the wheel and the slider move it, and it never leaves the image.
      await expect(stage).toHaveAttribute('data-region', '400,0,800,800');
      await expect(stage).toBeFocused();
      const box = (await stage.boundingBox())!;
      const center = { x: box.x + box.width / 2, y: box.y + box.height / 2 };
      await page.mouse.move(center.x, center.y);
      await page.mouse.down();
      await page.mouse.move(center.x + 600, center.y + 80, { steps: 4 });
      await page.mouse.up();
      await expect(stage).toHaveAttribute('data-region', '0,0,800,800');
      await stage.press('Shift+ArrowRight');
      await expect(stage).toHaveAttribute('data-region', '155,0,800,800');
      await stage.press('+');
      await expect(stage).toHaveAttribute('data-region', /^\d+,\d+,69[56],69[56]$/);
      await page.mouse.move(center.x, center.y);
      await page.mouse.wheel(0, -240);
      await expect(stage).toHaveAttribute('data-region', /^\d+,\d+,60[4-6],60[4-6]$/);
      // A touchpad's small move zooms its part, and a sideways one nothing.
      await page.mouse.wheel(40, 0);
      await page.mouse.wheel(0, -50);
      await expect(stage).toHaveAttribute('data-region', /^\d+,\d+,56[3-6],56[3-6]$/);
      await dialog.getByTestId('CoverZoom').fill('1');
      await expect(stage).toHaveAttribute('data-region', /^\d+,\d+,100,100$/);
      await dialog.getByTestId('CoverWhole').click();
      await expect(stage).toHaveAttribute('data-region', '0,0,1600,800');
      await expect(dialog.getByTestId('CoverWhole')).toBeDisabled();
      await shot(page, `183A2-whole-${language}`);

      // A save that fails says so, and the next problem takes its place.
      await page.route('**/api/projects/*/cover', route => route.request().method() === 'PUT' ? route.fulfill({ status: 500, contentType: 'application/json', body: JSON.stringify({ code: 'project.cover_failed', args: { name: 'Mandalorian' } }) }) : route.continue());
      await dialog.getByTestId('CoverSave').click();
      await expect(error).toBeVisible();
      const failed = await error.textContent();
      await give(page, 'drop', [png(40, 40), png(40, 40)]);
      await expect(error).toHaveText(es ? 'Suelta un solo archivo de imagen.' : 'Drop a single image file.');
      expect(failed).not.toContain(es ? 'Suelta' : 'Drop');
      await page.unroute('**/api/projects/*/cover');

      // Chosen again it starts filled; its right side is kept.
      await file.setInputFiles(png(1600, 800));
      await expect(stage).toHaveAttribute('data-region', '400,0,800,800');
      for (let i = 0; i < 4; i++) await stage.press('Shift+ArrowRight');
      await expect(stage).toHaveAttribute('data-region', '800,0,800,800');
      await shot(page, `183A2-framed-${language}`);
      await dialog.getByTestId('CoverSave').click();
      await expect(dialog).toHaveCount(0);
      await expect(page.getByTestId('ProjectPage').getByTestId('CoverImage')).toHaveCount(1);
      await expect.poll(() => colorAt(page, 'ProjectPage', 0.05)).toBe('800x800 blue');
      // The image fills the cover, corner to corner.
      const image = (await page.getByTestId('ProjectCover').getByTestId('CoverImage').boundingBox())!;
      expect([Math.round(image.width), Math.round(image.height)]).toEqual([96, 96]);
      const kept = path.join(clipper.library, 'Mandalorian', 'cover.png');
      const bytes = readFileSync(kept);
      expect([bytes.readUInt32BE(16), bytes.readUInt32BE(20), bytes[24], bytes[25]]).toEqual([800, 800, 8, 6]);
      expect(bytes.includes('taken at home')).toBe(false);
      await shot(page, `183A4-in-the-project-${language}`);

      // 184 A: the .cvo takes it; an audio folder does not.
      await page.getByTestId('ProjectTabExport').click();
      await expect(page.getByTestId('ExportProfile_wav-48')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('ExportCover')).toHaveCount(0);
      await page.getByTestId('ExportProfile_overlay').click();
      await expect(page.getByTestId('ExportCover')).toBeVisible();
      await page.getByTestId('ExportCharacter').selectOption({ label: await page.getByTestId('ExportCharacter').locator('option', { hasText: 'Mando' }).innerText() });
      await expect(page.getByTestId('ExportProfileName')).toHaveText('Mando · Mandalorian');
      await expect(page.getByTestId('ExportCover')).toContainText(es ? 'Con la portada del proyecto' : "With the project's cover");
      await shot(page, `184A-export-${language}`);

      // 183 A3: Proyectos shows the image; the other project keeps its initials, and its menu offers the panel too.
      await page.getByTestId('BackToProjects').click();
      const row = page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' });
      const other = page.getByTestId('ProjectRow').filter({ hasText: 'Escape from Tarkov' });
      await expect(row.getByTestId('CoverImage')).toHaveCount(1);
      await expect(other.getByTestId('CoverImage')).toHaveCount(0);
      await expect(other.locator('.cover')).toHaveText('ET');
      await row.getByTestId('ProjectRowMore').click();
      await expect(page.getByTestId('ProjectRowMenuCover')).toHaveText(es ? 'Editar portada…' : 'Edit cover…');
      await shot(page, `183A3-projects-${language}`);
      // «Renombrar» shows the project's own cover, not initials.
      await page.getByTestId('ProjectRowMenuRename').click();
      await expect(page.getByTestId('ProjectNameDialog').getByTestId('CoverImage')).toHaveCount(1);
      await page.keyboard.press('Escape');
      await row.getByTestId('ProjectRowMore').click();
      await page.getByTestId('ProjectRowMenuCover').click();
      await expect(dialog.getByTestId('CoverState')).toHaveText(es ? 'Esta es la portada actual. Elige otra imagen para cambiarla.' : 'This is the current cover. Choose another image to change it.');
      await expect(stage.locator('canvas')).toHaveCount(1);
      await expect(dialog.getByTestId('CoverSave')).toBeDisabled();

      // Escape changes nothing; «Quitar portada» goes back to the initials.
      await page.keyboard.press('Escape');
      await expect(dialog).toHaveCount(0);
      expect(existsSync(kept)).toBe(true);
      await row.getByTestId('ProjectRowMore').click();
      await page.getByTestId('ProjectRowMenuCover').click();
      await dialog.getByTestId('CoverRemove').click();
      await expect(dialog).toHaveCount(0);
      await expect(row.getByTestId('CoverImage')).toHaveCount(0);
      await expect(row.locator('.cover')).toHaveText('MA');
      expect(existsSync(kept)).toBe(false);
    } finally {
      await clipper.stop();
    }
  });
}
