// The vertical window, V1 (D284, 242): the shell's steps by the window's width, as the Desktop's. The sidebar at 180, 156 or a
// bar of icons with each name in its tooltip; the footer's tip only from 1000; the project's header and tabs never cut, the tabs that do not
// fit in «Más»; the assistant's tab always in sight, its panel over a page that would keep less than its minimum; below 720 the page scrolls
// sideways instead of hiding its right side. Against the «assistant» scenario (the Library's «Mandalorian» with a fake model).
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

const sizes = [[1600, 900], [1280, 900], [1080, 2512], [800, 900], [720, 600]] as const;
const side = (width: number) => width < 1150 ? 64 : width < 1400 ? 156 : 180;
const fits = (page: Page, selector: string) => page.locator(selector).first().evaluate(e => e.scrollWidth <= e.clientWidth + 1);

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`narrow shell (${language}): the sidebar's steps, the footer, the header and the tabs with «Más», the assistant`, async ({ page }) => {
    const clipper = await startClipper('assistant', language);
    try {
      await page.setViewportSize({ width: 1600, height: 900 });
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await page.getByTestId('ProjectTabSettings').click();
      const settings = es ? 'Ajustes del proyecto' : 'Project settings';

      for (const [width, height] of sizes) {
        await page.setViewportSize({ width, height });
        await page.waitForTimeout(300);
        const where = `${width} × ${height}`;
        expect(await page.locator('.sidebar').evaluate(e => Math.round(e.getBoundingClientRect().width)), where).toBe(side(width));
        // The names beside their icons from 1150, in their tooltips always.
        const name = page.getByTestId('NavCategories').locator('span').first();
        if (width < 1150) await expect(name, where).toBeHidden(); else await expect(name, where).toBeVisible();
        await expect(page.getByTestId('NavCategories')).toHaveAttribute('title', es ? 'Categorías' : 'Categories');
        await expect(page.getByTestId('NavModels')).toHaveAttribute('title', es ? 'Modelos' : 'Models');
        if (width < 1000) await expect(page.locator('.footer-tip'), where).toBeHidden(); else await expect(page.locator('.footer-tip'), where).toBeVisible();
        // The assistant's tab in sight; nothing of the header or the tabs cut.
        const tab = await page.getByTestId('AssistantTab').boundingBox();
        expect(tab!.x + tab!.width, where).toBeLessThanOrEqual(width + 0.5);
        expect(await fits(page, '.tabs'), where).toBe(true);
        expect(await fits(page, '.hero'), where).toBe(true);
        const actions = await page.getByTestId('ProjectActions').boundingBox();
        const hero = await page.locator('.hero').boundingBox();
        expect(actions!.x + actions!.width, where).toBeLessThanOrEqual(hero!.x + hero!.width + 0.5);
        // Every tab is shown or in «Más»; «Más» says the chosen tab's name when it holds it.
        const shown = await page.locator('.tabs > [role=tab]').count();
        const more = page.getByTestId('ProjectTabMore');
        if (width >= 1400) { expect(shown, where).toBe(8); await expect(more).toHaveCount(0); }
        if (await more.count() > 0) {
          await more.click();
          await expect(page.locator('.tab-more .menu-item'), where).toHaveCount(8 - shown);
          await page.keyboard.press('Escape');
          if (await page.getByTestId('ProjectTabSettings').count() === 0) await expect(more, where).toContainText(settings);
        }
        await shot(page, `v1-shell-${width}x${height}-${language}`);
      }

      // A tab from «Más» opens, and «Más» says its name.
      await page.setViewportSize({ width: 720, height: 600 });
      await page.waitForTimeout(300);
      await page.getByTestId('ProjectTabMore').click();
      await page.getByTestId('MoreProjectTabExport').click();
      await expect(page.getByTestId('ProjectTabMore')).toContainText(es ? 'Exportación' : 'Export');
      await expect(page.getByTestId('ProjectTabMore')).toHaveAttribute('aria-selected', 'true');

      // The assistant beside a page while it keeps its minimum: Voces keeps 1000, the Library needs 1190.
      await page.setViewportSize({ width: 1600, height: 900 });
      await page.getByTestId('ProjectTabVoices').click();
      await page.getByTestId('AssistantTab').click();
      await expect(page.getByTestId('AssistantPanel')).toHaveAttribute('data-over', 'false');
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('AssistantPanel')).toHaveAttribute('data-over', 'true');
      await page.keyboard.press('Control+j');
      await expect(page.getByTestId('AssistantPanel')).toHaveCount(0);

      // Below the window's minimum the page scrolls sideways instead of hiding its right side.
      await page.setViewportSize({ width: 600, height: 600 });
      await page.waitForTimeout(300);
      expect(await page.evaluate(() => document.scrollingElement!.scrollWidth)).toBeGreaterThanOrEqual(720);
      await page.evaluate(() => document.scrollingElement!.scrollTo({ left: 10_000 }));
      const reached = await page.getByTestId('AssistantTab').boundingBox();
      expect(reached!.x + reached!.width).toBeLessThanOrEqual(600 + 0.5);
    } finally {
      await clipper.stop();
    }
  });
}
