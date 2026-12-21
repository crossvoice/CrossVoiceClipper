// M4 (D254, 182 B): the grid of published clips by category under the Library's editor, and the editor's decision just below the character
// and the category, against the «exports» scenario: «Mandalorian» with published clips of Mando and of Cara Dune.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

/** The grid as shown: each category with its count. */
const counts = async (page: Page) => Object.fromEntries(await page.getByTestId('LibraryCategoryCell').evaluateAll(cells =>
  cells.map(c => [(c as HTMLElement).dataset.category!, Number((c as HTMLElement).dataset.count)] as [string, number])));
const sum = (of: Record<string, number>) => Object.values(of).reduce((a, b) => a + b, 0);

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`library grid (${language}): what a .cvo would hold, by character; a click filters by the category; the decision in sight`, async ({ page }) => {
    const clipper = await startClipper('exports', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await page.getByTestId('ProjectTabLibrary').click();
      const grid = page.getByTestId('LibraryCategoryGrid');
      const total = page.getByTestId('LibraryCategoryGridTotal');
      await expect(grid).toBeVisible();
      await expect(grid).toContainText(es ? 'Publicados por categoría' : 'Published by category');

      // Every character together: each published clip counted once.
      const published = Number(/\d+/.exec(await page.getByTestId('LibraryPublished').innerText())![0]);
      const all = await counts(page);
      expect(sum(all)).toBe(published);
      await expect(total).toHaveText((es ? 'Todos los personajes' : 'All characters') + ' · ' + published);
      const active = Object.keys(all).length;
      expect(active).toBeGreaterThan(5);

      // One character at a time: their counts add up to everyone's.
      const characters = page.getByTestId('LibraryCharacter');
      const byName: Record<string, Record<string, number>> = {};
      for (const name of ['Mando', 'Cara Dune']) {
        await characters.selectOption({ label: name });
        await expect(total).toHaveText(new RegExp(`^${name} · \\d+$`));
        byName[name] = await counts(page);
        expect(sum(byName[name]!)).toBeGreaterThan(0);
        expect(Object.keys(byName[name]!)).toHaveLength(active);
      }
      for (const category of Object.keys(all)) expect(byName['Mando']![category]! + byName['Cara Dune']![category]!).toBe(all[category]);

      // A click is the category list's own choice: the list shows it, the table follows, and the list takes it off.
      await characters.selectOption({ label: 'Mando' });
      const category = Object.entries(byName['Mando']!).sort((a, b) => b[1] - a[1])[0]![0];
      const cell = page.locator(`[data-testid="LibraryCategoryCell"][data-category="${category}"]`);
      await expect(cell).toHaveAttribute('aria-pressed', 'false');
      await cell.click();
      await expect(page.getByTestId('LibraryCategory')).toHaveValue(category);
      await expect(cell).toHaveAttribute('aria-pressed', 'true');
      const name = await cell.locator('span').innerText();
      const rows = page.getByTestId('ClipRow');
      expect(await rows.count()).toBeGreaterThanOrEqual(byName['Mando']![category]!);
      for (const row of await rows.all()) { await expect(row.locator('.catchip')).toHaveText(name); await expect(row).toContainText('Mando'); }
      expect(await counts(page)).toEqual(byName['Mando']);
      await shot(page, `182B-one-character-${language}`);
      await page.getByTestId('LibraryCategory').selectOption('');
      await expect(page.locator('[data-testid="LibraryCategoryCell"][aria-pressed="true"]')).toHaveCount(0);
      await characters.selectOption('');

      // A category without any clip is not in the list, so its cell cannot be clicked either.
      const listed = await page.getByTestId('LibraryCategory').locator('option').evaluateAll(o => o.map(x => (x as HTMLOptionElement).value));
      const unused = Object.keys(all).find(c => !listed.includes(c))!;
      const empty = page.locator(`[data-testid="LibraryCategoryCell"][data-category="${unused}"]`);
      await expect(empty).toBeDisabled();
      await expect(empty).toContainText('—');

      // 1600 × 900: a doubtful clip's whole decision is in sight, below its character and category and above «Cómo se decidió».
      await page.getByTestId('LibraryPending').click();
      await expect(page.getByTestId('EditorMain')).toHaveText(es ? 'Aprobar y siguiente' : 'Approve and next');
      const bottom = async (id: string) => { const b = (await page.getByTestId(id).boundingBox())!; return b.y + b.height; };
      const top = async (id: string) => (await page.getByTestId(id).boundingBox())!.y;
      for (const id of ['EditorMain', 'EditorSkip', 'EditorReject']) {
        expect(await top(id)).toBeGreaterThanOrEqual(await bottom('EditorCategory'));
        expect(await bottom(id)).toBeLessThanOrEqual(await bottom('ClipEditorScroll'));
        expect(await bottom(id)).toBeLessThanOrEqual(await top('ClipDetailHow'));
      }
      expect(await top('LibraryCategoryGrid')).toBeGreaterThanOrEqual(await bottom('LibraryDetail'));
      await shot(page, `182B-low-window-${language}`);
      // In a 1080p window every category of the grid is in sight, and the waveform has its whole height.
      await page.setViewportSize({ width: 1920, height: 1040 });
      await expect.poll(() => page.locator('.category-cells').evaluate(e => e.scrollHeight - e.clientHeight)).toBeLessThanOrEqual(1);
      await expect.poll(async () => Math.round((await page.getByTestId('EditorWaveform').boundingBox())!.height)).toBe(132);
      await shot(page, `182B-1080-${language}`);
      await page.setViewportSize({ width: 1600, height: 900 });

      // Approving a doubtful clip counts it at once.
      const now = (await page.getByTestId('EditorCategory').inputValue());
      await page.getByTestId('EditorMain').click();
      await expect(page.locator(`[data-testid="LibraryCategoryCell"][data-category="${now}"]`)).toHaveAttribute('data-count', String(all[now]! + 1));
      await expect(total).toHaveText(new RegExp(` · ${published + 1}$`));

      // «Cobertura» has its own table: the grid leaves its place to the chosen cell's clips.
      await page.getByTestId('LibraryViewCoverage').click();
      await expect(page.getByTestId('LibraryCoverage')).toBeVisible();
      await expect(grid).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });
}
