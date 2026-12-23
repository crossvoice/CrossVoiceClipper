// I1 (229 A, 230 A, sheet 231, D290): Overlay's list with a search, in Ajustes and at the first start, and German as the
// pilot: the search finds a language by any of its names, only a click or Enter chooses, the page follows at once, and a language a model
// translated says so under the selector.
import { readdirSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { expect, test } from '@playwright/test';
import { shot, startClipper } from './clipper';

test('languages: the list searches by any name, chooses only on a click or Enter, and German says it was translated by a model', async ({ page }) => {
  const clipper = await startClipper('empty', 'es');
  try {
    await page.goto(clipper.launch);
    await page.getByTestId('NavSettings').click();
    const field = page.getByTestId('SettingsLanguage');
    await expect(field).toHaveAttribute('data-value', 'es');
    await expect(page.getByTestId('LanguageTranslated')).toHaveCount(0);

    // The list opens with the search taking the keys; a search alone chooses nothing.
    await field.click();
    const search = page.getByTestId('SettingsLanguageSearch');
    await expect(search).toBeFocused();
    await expect(page.getByTestId('SettingsLanguage-es')).toHaveAttribute('aria-selected', 'true');
    await search.fill('alemán');
    await expect(page.getByTestId('SettingsLanguageList').getByRole('option')).toHaveCount(1);
    await expect(page.getByTestId('SettingsLanguage-de')).toContainText('Deutsch');
    await search.fill('german');
    await expect(page.getByTestId('SettingsLanguage-de')).toBeVisible();
    await search.fill('xyz');
    await expect(page.getByTestId('SettingsLanguageList')).toContainText('Ningún idioma con ese nombre.');
    await search.press('Escape');
    await expect(field).toHaveAttribute('data-value', 'es');
    await expect(page.getByTestId('NavSettings')).toHaveText('Ajustes');

    // Enter takes the first one shown; the page is German at once, with the line under the selector.
    await field.click();
    await page.getByTestId('SettingsLanguageSearch').fill('deu');
    await page.getByTestId('SettingsLanguageSearch').press('Enter');
    await expect(page.getByTestId('NavSettings')).toHaveText('Einstellungen');
    await expect(field).toHaveAttribute('data-value', 'de');
    await expect(page.getByTestId('LanguageTranslated')).toBeVisible();
    await shot(page, '229A-settings-de');

    // A reload keeps it, and back to Spanish there is no line.
    await page.reload();
    await expect(page.getByTestId('NavSettings')).toHaveText('Einstellungen');
    await page.getByTestId('SettingsLanguage').click();
    await page.getByTestId('SettingsLanguage-es').click();
    await expect(page.getByTestId('NavSettings')).toHaveText('Ajustes');
    await expect(page.getByTestId('LanguageTranslated')).toHaveCount(0);
  } finally {
    await clipper.stop();
  }
});

test('languages: a browser that prefers Swiss German starts in German (sheet 231)', async ({ browser }) => {
  const context = await browser.newContext({ locale: 'de-CH' });
  const page = await context.newPage();
  const clipper = await startClipper('first-start', 'de');
  try {
    await page.goto(clipper.launch);
    await expect(page.getByTestId('FirstStart')).toBeVisible();
    await expect(page.getByTestId('FirstStartLanguage')).toHaveAttribute('data-value', 'de');
    await expect(page.getByTestId('LanguageTranslated')).toBeVisible();
    await shot(page, '230A-first-start-de');
  } finally {
    await clipper.stop();
    await context.close();
  }
});

// I3: Arabic draws the page right to left, the navigation on the right, and Spanish again left to right.
test('languages: Arabic draws the page right to left (I3)', async ({ page }) => {
  const clipper = await startClipper('empty', 'es');
  try {
    await page.goto(clipper.launch);
    await page.getByTestId('NavSettings').click();
    await expect(page.locator('html')).toHaveAttribute('dir', 'ltr');
    await page.getByTestId('SettingsLanguage').click();
    await page.getByTestId('SettingsLanguageSearch').fill('árabe');
    await page.getByTestId('SettingsLanguageSearch').press('Enter');
    await expect(page.getByTestId('SettingsLanguage')).toHaveAttribute('data-value', 'ar');
    await expect(page.locator('html')).toHaveAttribute('dir', 'rtl');
    const width = page.viewportSize()!.width;
    expect((await page.getByTestId('NavSettings').boundingBox())!.x).toBeGreaterThan(width / 2);
    await shot(page, 'i3-settings-ar');
    await page.reload();
    await expect(page.locator('html')).toHaveAttribute('dir', 'rtl');
    await page.getByTestId('SettingsLanguage').click();
    await page.getByTestId('SettingsLanguage-es').click();
    await expect(page.locator('html')).toHaveAttribute('dir', 'ltr');
    expect((await page.getByTestId('NavSettings').boundingBox())!.x).toBeLessThan(width / 2);
  } finally {
    await clipper.stop();
  }
});

// I3: a margin, a padding or an edge of one side is written as the line's start or end, so Arabic mirrors it. What runs in time is drawn left to right
// inside its own box, and a menu at a place of the window is put there by its coordinates.
test('languages: the sheet and the components write one-sided styles as start and end (I3)', () => {
  const src = fileURLToPath(new URL('../src/', import.meta.url));
  const time = /wave|moment|gauge|composed|phraseStartMs|learningPercent|s\.from|Math\.min\(100|x\((start|end|position)\)|place\.x|left: number/;
  const wrong: string[] = [];
  const uneven = (value: string) => { const part = value.trim().split(/\s+/); return part.length === 4 && part[1] !== part[3]; };
  for (const file of readdirSync(src, { recursive: true, encoding: 'utf8' }).filter(f => /\.(css|tsx)$/.test(f))) {
    readFileSync(src + file, 'utf8').split(/\r?\n/).forEach((line, i) => {
      const css = file.endsWith('.css');
      const side = css
        ? /(^|[\s;{])(left|right|(margin|padding|border)-(left|right)(-\w+)?|text-align:\s*(left|right))\s*[:;]/.test(line)
        : /[{\s,](margin|padding|border)(Left|Right)\w*:|textAlign: '(left|right)'|[{\s,](left|right): /.test(line);
      const four = [...line.matchAll(css ? /[\s;{](?:margin|padding):([^;}]+)/g : /[{\s,](?:margin|padding): '([^']+)'/g)].some(m => uneven(m[1]));
      if ((side || four) && !time.test(line)) wrong.push(`${file}:${i + 1}: ${line.trim().slice(0, 120)}`);
    });
  }
  expect(wrong).toEqual([]);
});
