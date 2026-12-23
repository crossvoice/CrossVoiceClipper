// The vertical window, V2 (D285, 240 A with B, 244 B, 245 B): the pages of two panels. The Library side by side while
// both fit, one above the other in a page taller than wide, the list and the clip one at a time in a page too narrow and wider than tall;
// a narrow table puts each clip's state under its words. Voces with the characters above the samples, Exportación in one column in the
// order things are chosen. «Colocación» chooses side by side or one above the other, and which goes first, kept for each page.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

const fits = (page: Page, selector: string) => page.locator(selector).first().evaluate(e => e.scrollWidth <= e.clientWidth + 1);
const box = async (page: Page, testId: string) => (await page.getByTestId(testId).boundingBox())!;
const layout = (page: Page, testId: string) => page.getByTestId(testId).getAttribute('data-layout');
/** Whether the project's page scrolls as a whole (the page under the tabs keeps the least height it is used at). */
const scrollsAsAWhole = (page: Page) => page.locator('.content').evaluate(e => e.scrollHeight > e.clientHeight + 1);

async function size(page: Page, width: number, height: number) {
  await page.setViewportSize({ width, height });
  await page.waitForTimeout(300);
}

async function arrange(page: Page, item: 'ArrangeWindow' | 'ArrangeBeside' | 'ArrangeStacked' | 'ArrangeFirstFirst' | 'ArrangeSecondFirst') {
  await page.getByTestId('ProjectArrange').click();
  await page.getByTestId(item).click();
  await page.waitForTimeout(200);
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`narrow panels (${language}): the Library side by side, one above the other or one at a time, and «Colocación»`, async ({ page }) => {
    const clipper = await startClipper('library', language);
    try {
      await page.setViewportSize({ width: 1600, height: 900 });
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('ClipRow').first()).toBeVisible();
      await expect(page.getByTestId('ProjectArrange')).toHaveAttribute('title', es ? 'Colocación de esta página' : "This page's layout");

      // By the window.
      await expect.poll(() => layout(page, 'Library')).toBe('beside');
      expect(await fits(page, '.tabs')).toBe(true);
      expect(await scrollsAsAWhole(page)).toBe(false);
      await shot(page, `v2-library-1600x900-${language}`);

      await size(page, 1080, 2512);
      await expect.poll(() => layout(page, 'Library')).toBe('stacked');
      const table = await box(page, 'LibraryTable');
      const detail = await box(page, 'LibraryDetail');
      expect(table.y + table.height).toBeLessThan(detail.y);
      await expect(page.getByTestId('LibraryDivider')).toHaveAttribute('aria-orientation', 'horizontal');
      expect(await fits(page, '.clip-head')).toBe(true);
      await shot(page, `v2-library-1080x2512-${language}`);

      // One at a time: a click on a row opens its clip in the whole page, «Siguiente» goes on, «Volver a la lista» goes back.
      await size(page, 1280, 900);
      await expect.poll(() => layout(page, 'Library')).toBe('turns');
      await expect(page.getByTestId('LibraryDetail')).toBeHidden();
      await page.getByTestId('ClipRow').first().locator('.clip-title').click();
      await expect(page.getByTestId('LibraryDetail')).toBeVisible();
      await expect(page.getByTestId('LibraryTable')).toBeHidden();
      await expect(page.getByTestId('LibraryDeckWhere')).toHaveText(es ? /^Clip 1 de \d+$/ : /^Clip 1 of \d+$/);
      await page.getByTestId('LibraryDeckNext').click();
      await expect(page.getByTestId('LibraryDeckWhere')).toHaveText(es ? /^Clip 2 de \d+$/ : /^Clip 2 of \d+$/);
      await shot(page, `v2-library-1280x900-clip-${language}`);
      await page.getByTestId('LibraryDeckBack').click();
      await expect(page.getByTestId('LibraryTable')).toBeVisible();
      await expect(page.getByTestId('ClipRow').nth(1)).toHaveAttribute('aria-selected', 'true');

      // The filters' lists under the search, and a narrow table with the state under the words.
      await size(page, 720, 600);
      const search = await page.locator('.library-filters > :first-child').boundingBox();
      const filters = await page.locator('.library-filters').boundingBox();
      expect(Math.abs(search!.width - filters!.width)).toBeLessThan(2);
      await expect(page.locator('.clip-head > :nth-child(5)')).toBeHidden();
      await expect(page.getByTestId('ClipRow').first().locator('.clip-state-under')).toBeVisible();
      expect(await fits(page, '.clip-head')).toBe(true);
      expect(await fits(page, '.tabs')).toBe(true);
      // A low window: the project's page scrolls as a whole and the list shows rows.
      expect(await scrollsAsAWhole(page)).toBe(true);
      expect((await box(page, 'LibraryClips')).height).toBeGreaterThanOrEqual(120);
      await page.locator('.content').evaluate(e => e.scrollTo({ top: e.scrollHeight }));
      await shot(page, `v2-library-720x600-${language}`);
      await page.locator('.content').evaluate(e => e.scrollTo({ top: 0 }));

      // «Colocación»: one above the other with the clip first; side by side where both do not fit stays one above the other.
      await size(page, 1280, 900);
      await arrange(page, 'ArrangeStacked');
      await arrange(page, 'ArrangeSecondFirst');
      await expect.poll(() => layout(page, 'Library')).toBe('stacked');
      expect((await box(page, 'LibraryDetail')).y).toBeLessThan((await box(page, 'LibraryTable')).y);
      await shot(page, `v2-library-1280x900-clip-first-${language}`);
      await arrange(page, 'ArrangeBeside');
      await expect.poll(() => layout(page, 'Library')).toBe('stacked');
      await size(page, 1600, 900);
      await expect.poll(() => layout(page, 'Library')).toBe('beside');
      expect((await box(page, 'LibraryDetail')).x).toBeLessThan((await box(page, 'LibraryTable')).x);
      // Kept for the next time, for this page only.
      expect(await page.evaluate(() => window.localStorage.getItem('clipper.arrange.library'))).toBe('{"place":"beside","secondFirst":true}');
      await page.goto(clipper.web);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('ClipRow').first()).toBeVisible();
      await page.getByTestId('ProjectArrange').click();
      await expect(page.getByTestId('ArrangeBeside')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('ArrangeSecondFirst')).toHaveAttribute('aria-checked', 'true');
      await page.keyboard.press('Escape');
      await arrange(page, 'ArrangeWindow');
      await arrange(page, 'ArrangeFirstFirst');
      await expect.poll(() => layout(page, 'Library')).toBe('beside');
      expect((await box(page, 'LibraryTable')).x).toBeLessThan((await box(page, 'LibraryDetail')).x);
      // «Colocación» only where a page has two panels.
      await page.getByTestId('ProjectTabSettings').click();
      await expect(page.getByTestId('ProjectArrange')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`narrow panels (${language}): Voces with the characters above the samples`, async ({ page }) => {
    const clipper = await startClipper('voices', language);
    try {
      await page.setViewportSize({ width: 1600, height: 900 });
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await page.getByTestId('ProjectTabVoices').click();
      await expect(page.getByTestId('VoicesPanel')).toBeVisible();
      await expect.poll(() => layout(page, 'VoicesTab')).toBe('beside');

      for (const [width, height] of [[1080, 2512], [800, 900], [720, 600]] as const) {
        await size(page, width, height);
        const where = `${width} × ${height}`;
        await expect.poll(() => layout(page, 'VoicesTab'), where).toBe('stacked');
        const list = await box(page, 'VoicesList');
        const panel = await box(page, 'VoicesPanel');
        expect(list.y + list.height, where).toBeLessThan(panel.y);
        expect(await fits(page, '.voices-scroll'), where).toBe(true);
        expect(await fits(page, '.tabs'), where).toBe(true);
        // One above the other, the samples keep 420; where the window is lower, the project's page scrolls as a whole.
        expect(panel.height, where).toBeGreaterThanOrEqual(400);
        if (height <= 600 || height >= 2000) expect(await scrollsAsAWhole(page), where).toBe(height <= 600);
        await shot(page, `v2-voices-${width}x${height}-${language}`);
      }

      // The samples first.
      await arrange(page, 'ArrangeSecondFirst');
      expect((await box(page, 'VoicesPanel')).y).toBeLessThan((await box(page, 'VoicesList')).y);
      await shot(page, `v2-voices-720x600-samples-first-${language}`);
      await arrange(page, 'ArrangeFirstFirst');
    } finally {
      await clipper.stop();
    }
  });

  test(`narrow panels (${language}): Exportación in one column, in the order things are chosen`, async ({ page }) => {
    const clipper = await startClipper('exports', language);
    try {
      await page.setViewportSize({ width: 1600, height: 900 });
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await page.getByTestId('ProjectTabExport').click();
      await expect(page.getByTestId('ExportGenerated')).toBeVisible();
      await expect.poll(() => layout(page, 'ExportTab')).toBe('beside');
      await expect(page.getByTestId('ExportPreview').getByTestId('ExportSummary')).toBeVisible();
      await shot(page, `v2-export-1600x900-${language}`);

      // One column: the profiles two by two, the character beside the destination, what will be generated and the action under them,
      // then the page the .cvo creates at its own height.
      await size(page, 1080, 2512);
      await expect.poll(() => layout(page, 'ExportTab')).toBe('stacked');
      const choices = await box(page, 'ExportChoices');
      const preview = await box(page, 'ExportPreview');
      expect(choices.y + choices.height).toBeLessThan(preview.y);
      await expect(page.getByTestId('ExportChoices').getByTestId('ExportSummary')).toBeVisible();
      await expect(page.getByTestId('ExportChoices').getByTestId('ExportActions')).toBeVisible();
      const profiles = page.getByTestId('ExportProfiles').locator('[role=radio]');
      expect(Math.abs((await profiles.nth(0).boundingBox())!.y - (await profiles.nth(1).boundingBox())!.y)).toBeLessThan(2);
      const character = await page.getByTestId('ExportCharacter').boundingBox();
      const destination = await box(page, 'ExportDestinationField');
      expect(character!.x + character!.width).toBeLessThan(destination.x);
      // Nothing stretched: the preview is as tall as what it holds, the Overlay page's cells keep their height.
      expect(preview.y + preview.height).toBeLessThan(2512 - 400);
      await shot(page, `v2-export-1080x2512-${language}`);
      await page.getByTestId('ExportProfile_overlay').click();
      await expect(page.getByTestId('ExportVoiceline_follow')).toBeVisible();
      const cells = await page.locator('[data-testid^="ExportVoiceline_"]').all();
      expect(cells.length).toBeGreaterThan(4);
      for (const cell of cells) expect((await cell.boundingBox())!.height).toBeLessThanOrEqual(40);
      const overlay = await box(page, 'ExportPreview');
      expect(overlay.y + overlay.height).toBeLessThan(2512 - 400);
      await shot(page, `v2-export-1080x2512-overlay-${language}`);

      // Narrower: the profiles one under the other; nothing cut.
      await size(page, 720, 600);
      await expect.poll(() => layout(page, 'ExportTab')).toBe('stacked');
      expect((await profiles.nth(1).boundingBox())!.y).toBeGreaterThan((await profiles.nth(0).boundingBox())!.y + 20);
      expect(await fits(page, '.export-left'), '720').toBe(true);
      expect(await fits(page, '.tabs'), '720').toBe(true);
      await shot(page, `v2-export-720x600-${language}`);

      // What will be generated first.
      await size(page, 1080, 2512);
      await arrange(page, 'ArrangeSecondFirst');
      expect((await box(page, 'ExportPreview')).y).toBeLessThan((await box(page, 'ExportChoices')).y);
      await arrange(page, 'ArrangeFirstFirst');
    } finally {
      await clipper.stop();
    }
  });
}
