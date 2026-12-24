// 227 A: the Library ordered by a click on a column's header, against the «library» scenario («Mandalorian»: five published clips, two
// doubtful, one rejected). A click orders from A to Z, the next from Z to A, a third goes back to «Más recientes primero»; the header says
// it with its arrow, its tooltip and its name; the project keeps the order, so a reload and another tab show it; «Aprobar y siguiente»
// goes to the clip that was below the approved one.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

async function openLibrary(page: Page) {
  await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('ProjectTabLibrary').click();
  await expect(page.getByTestId('ClipRow')).toHaveCount(7);
}

const ids = (page: Page) => page.getByTestId('ClipRow').evaluateAll(rows => rows.map(r => r.getAttribute('data-clip')!));
const titles = (page: Page) => page.getByTestId('ClipRow').locator('.clip-title').allInnerTexts();
const states = (page: Page) => page.getByTestId('ClipRow').evaluateAll(rows => rows.map(r => r.getAttribute('data-state')!));

/** The order's own folding (order.ts, the Engine's Client/LibraryOrdering): no case, no accents, nothing before the first letter or digit. */
const fold = (text: string) => text.toLowerCase().normalize('NFD').replace(/\p{Mn}/gu, '').replace(/^[^\p{L}\p{Nd}]+/u, '');
/** A title's words, without the quotes the table puts around them («…» in Spanish, “…” in English). */
const words = (title: string) => fold(title.replace(/^[«“]/, '').replace(/[»”]$/, ''));
const byText = (a: string, b: string) => (words(a) < words(b) ? -1 : words(a) > words(b) ? 1 : 0);

/** Waits for the click's order to reach the project. */
function kept(page: Page) {
  return page.waitForResponse(response => response.request().method() === 'PUT' && /\/library\/order$/.test(new URL(response.url()).pathname));
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`library order (${language}): three clicks on a header, the arrow, its tooltip and name, kept by the project, «Aprobar y siguiente»`, async ({ page, context }) => {
    const clipper = await startClipper('library', language);
    try {
      await page.goto(clipper.launch);
      await openLibrary(page);
      const newest = await ids(page);
      const clip = page.getByTestId('LibraryOrderClip');
      const state = page.getByTestId('LibraryOrderState');
      const category = page.getByTestId('LibraryOrderCategory');
      // Without a click: «Más recientes primero», no arrow, and each header says what a click does.
      for (const header of ['Clip', 'Character', 'Category', 'State']) await expect(page.getByTestId('LibraryOrder' + header)).not.toHaveAttribute('data-order');
      await expect(clip).toHaveAttribute('title', es ? 'Ordenar por clip' : 'Sort by clip');
      await expect(category).toHaveAttribute('title', es ? 'Ordenar por categoría' : 'Sort by category');
      await expect(state).toHaveAttribute('title', es ? 'Ordenar por estado: dudosos primero' : 'Sort by state: doubtful first');
      await expect(clip).toHaveAccessibleName('Clip');

      // First click: from A to Z by the clip's words.
      let put = kept(page);
      await clip.click();
      expect((await (await put).json()).column).toBe('clip');
      await expect(clip).toHaveAttribute('data-order', 'ascending');
      await expect(clip).toHaveAttribute('title', es ? 'De la Z a la A' : 'Z to A');
      await expect(clip).toHaveAccessibleName(es ? 'Clip, de la A a la Z' : 'Clip, A to Z');
      const up = await titles(page);
      expect(up).toEqual([...up].sort(byText));
      await shot(page, `227A-library-order-${language}`);

      // Second click: from Z to A.
      put = kept(page);
      await clip.click();
      expect(await (await put).json()).toEqual({ column: 'clip', descending: true });
      await expect(clip).toHaveAttribute('data-order', 'descending');
      await expect(clip).toHaveAttribute('title', es ? 'Más recientes primero' : 'Newest first');
      const down = await titles(page);
      expect(down).toEqual([...down].sort(byText).reverse());

      // Third click: back to «Más recientes primero», the Engine's own order.
      put = kept(page);
      await clip.click();
      expect((await (await put).json()).column).toBeNull();
      await expect(clip).not.toHaveAttribute('data-order');
      expect(await ids(page)).toEqual(newest);

      // Estado: the doubtful clips first; the next click puts the published ones first.
      put = kept(page);
      await state.click();
      await put;
      await expect(state).toHaveAccessibleName(es ? 'Estado, dudosos primero' : 'State, doubtful first');
      await expect(state).toHaveAttribute('title', es ? 'Publicados primero' : 'Published first');
      expect(await states(page)).toEqual(['Pending', 'Pending', 'Published', 'Published', 'Published', 'Published', 'Published']);

      // «Aprobar y siguiente»: the approved clip goes to its place among the published ones, and the clip that was below it is chosen.
      const [first, second] = await ids(page);
      await page.locator(`[data-testid="ClipRow"][data-clip="${first}"] .clip-title`).click();
      await expect(page.locator(`[data-testid="ClipRow"][data-clip="${first}"]`)).toHaveAttribute('aria-selected', 'true');
      await page.getByTestId('EditorMain').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clip aprobado.' : 'Clip approved.');
      await expect(page.locator(`[data-testid="ClipRow"][data-clip="${second}"]`)).toHaveAttribute('aria-selected', 'true');
      await expect.poll(() => states(page)).toEqual(['Pending', 'Published', 'Published', 'Published', 'Published', 'Published', 'Published']);
      expect((await ids(page))[0]).toBe(second);

      // The project keeps the order: a reload, and another tab, show Categoría from Z to A.
      put = kept(page);
      await category.click();
      await put;
      put = kept(page);
      await category.click();
      await put;
      const byCategory = await ids(page);
      await page.reload();
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('LibraryOrderCategory')).toHaveAttribute('data-order', 'descending');
      await expect.poll(() => ids(page)).toEqual(byCategory);
      const other = await context.newPage();
      await other.goto(page.url());
      await other.getByTestId('ProjectTabLibrary').click();
      await expect(other.getByTestId('LibraryOrderCategory')).toHaveAttribute('data-order', 'descending');
      await expect.poll(() => ids(other)).toEqual(byCategory);
      await other.close();
    } finally {
      await clipper.stop();
    }
  });
}

// The Library can be read again, with the clip already approved and in its new place, or already out of the list, before the decision's
// own answer arrives. The rejected one is the second: the clip below it is not the list's first, which any clip that leaves gives way to.
for (const action of ['approve', 'reject'] as const) {
  test(`library order: the clip below is chosen when the Library is read again before the answer (${action})`, async ({ page }) => {
    const clipper = await startClipper('library', 'es');
    try {
      await page.goto(clipper.launch);
      await openLibrary(page);
      const put = kept(page);
      await page.getByTestId('LibraryOrderState').click();
      await put;
      const at = action === 'approve' ? 0 : 1;
      const [first, second] = (await ids(page)).slice(at, at + 2);
      // The answer waits until the table shows the decision, as «clips.changed» brings it.
      const shown = action === 'approve' ? ['Pending', 'Published', 'Published', 'Published', 'Published', 'Published', 'Published'] : ['Pending', 'Published', 'Published', 'Published', 'Published', 'Published'];
      let held = false;
      await page.route(url => new RegExp(`/clips/[^/]+/${action === 'approve' ? 'save' : 'reject'}$`).test(url.pathname), async route => {
        const response = await route.fetch();
        await expect.poll(() => states(page), { timeout: 10_000 }).toEqual(shown);
        held = true;
        await route.fulfill({ response });
      });
      await page.locator(`[data-testid="ClipRow"][data-clip="${first}"] .clip-title`).click();
      await expect(page.locator(`[data-testid="ClipRow"][data-clip="${first}"]`)).toHaveAttribute('aria-selected', 'true');
      await page.getByTestId(action === 'approve' ? 'EditorMain' : 'EditorReject').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(action === 'approve' ? 'Clip aprobado.' : 'Clip rechazado.');
      expect(held).toBe(true);
      await expect(page.locator(`[data-testid="ClipRow"][data-clip="${second}"]`)).toHaveAttribute('aria-selected', 'true');
    } finally {
      await clipper.stop();
    }
  });
}

test('library order: a Library of 70,000 clips is ordered by each header without the table waiting', async ({ page }) => {
  const clipper = await startClipper('library', 'es');
  try {
    // The Host's Library, each clip repeated as 10,000 with its own words; their masters are silence (as large-projects.spec.ts).
    const copies = 10_000;
    let total = 0;
    await page.route(url => /\/api\/projects\/[^/]+\/clips$/.test(url.pathname), async route => {
      const response = await route.fetch();
      const library = await response.json() as { clips: { id: string; state: string; text: string }[] };
      const clips = [];
      for (let k = 0; k < copies; k++) for (const clip of library.clips) clips.push({ ...clip, id: `${clip.id}~${k}`, text: `${k % 7 === 0 ? '¡' : ''}${clip.text} ${k}` });
      total = clips.filter(c => c.state !== 'Rejected').length;
      await route.fulfill({ response, json: { ...library, clips, partial: false } });
    });
    await page.route(url => /\/api\/projects\/[^/]+\/clips\/[^/]+\/audio$/.test(url.pathname), route => route.fulfill({ status: 200, body: Buffer.alloc(0) }));
    await page.goto(clipper.launch);
    await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
    await page.getByTestId('ProjectTabLibrary').click();
    const list = page.getByTestId('LibraryClips');
    // How many rows to expect is known once the route has answered.
    await expect.poll(() => total, { timeout: 30_000 }).toBeGreaterThan(0);
    await expect(list).toHaveAttribute('data-rows', String(total), { timeout: 30_000 });
    // From the click to the next painted frame, measured in the page.
    const click = (testId: string) => page.evaluate(id => new Promise<number>(resolve => {
      const start = performance.now();
      (document.querySelector(`[data-testid="${id}"]`) as HTMLButtonElement).click();
      requestAnimationFrame(() => requestAnimationFrame(() => resolve(performance.now() - start)));
    }), testId);
    const times: string[] = [];
    for (const header of ['Clip', 'Character', 'Category', 'State']) {
      const ms = [await click('LibraryOrder' + header), await click('LibraryOrder' + header), await click('LibraryOrder' + header)];
      times.push(`${header} ${ms.map(m => m.toFixed(0)).join(' / ')} ms`);
      for (const m of ms) expect(m).toBeLessThan(1500);
      await expect(list).toHaveAttribute('data-rows', String(total));
      expect(await page.getByTestId('ClipRow').count()).toBeLessThan(100);
    }
    console.log(`library order, ${total} clips (A to Z / Z to A / newest): ${times.join('; ')}`);
    await page.getByTestId('LibraryOrderClip').click();
    const drawn = await titles(page);
    expect(drawn).toEqual([...drawn].sort(byText));
    await shot(page, '227A-library-order-70000-es');
  } finally {
    await clipper.stop();
  }
});
