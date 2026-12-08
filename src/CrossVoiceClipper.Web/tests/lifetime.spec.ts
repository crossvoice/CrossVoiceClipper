// L2: the browser version's life (D144, D148 points 2-6, 123 A, sheet 125): the one-time launch address, live tabs, reconnecting
// while Clipper still answers, and a closed Clipper.
import { expect, test } from '@playwright/test';
import { shot, startClipper } from './clipper';

test('lifetime: a launch address works once; another browser gets nothing from it', async ({ browser }) => {
  const clipper = await startClipper('projects', 'es');
  try {
    const first = await browser.newContext();
    const page = await first.newPage();
    await page.goto(clipper.launch);
    await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
    expect(page.url()).not.toContain('code=');
    // Another browser, with the address it was given: a bare refusal (a browser shows its own error page for it).
    const other = await browser.newContext();
    const reused = await other.request.get(clipper.launch, { maxRedirects: 0 });
    expect(reused.status()).toBe(403);
    const bare = await other.request.get(clipper.web, { maxRedirects: 0 });
    expect(bare.status()).toBe(401);
    // The tab that used it goes on.
    await page.reload();
    await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
    await first.close();
    await other.close();
  } finally {
    await clipper.stop();
  }
});

test('lifetime: two tabs follow the same Clipper; a change in one shows in the other at once', async ({ context }) => {
  const clipper = await startClipper('projects', 'es');
  try {
    const one = await context.newPage();
    await one.goto(clipper.launch);
    const two = await context.newPage();
    await two.goto(clipper.web);
    await expect(two.getByTestId('ProjectRow')).toHaveCount(3);
    await one.getByTestId('CreateProject').click();
    await one.getByTestId('ProjectNameBox').fill('Desde otra pestaña');
    await one.getByTestId('ProjectNameConfirm').click();
    await expect(two.getByTestId('ProjectRow')).toHaveCount(4);
  } finally {
    await clipper.stop();
  }
});

for (const language of ['es', 'en'] as const) {
  test(`lifetime (${language}): a dropped stream reconnects by itself while Clipper answers, and a closed Clipper says so`, async ({ page }) => {
    const clipper = await startClipper('projects', language);
    try {
      await page.goto(clipper.launch);
      await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
      // Clipper does not answer for a moment: the banner shows and the page takes no clicks.
      await page.route('**/api/status', route => route.abort());
      clipper.process.stdin!.write('drop\n');
      await expect(page.getByTestId('Reconnecting')).toBeVisible();
      await shot(page, `123A-reconnecting-${language}`);
      await page.unroute('**/api/status');
      await expect(page.getByTestId('Reconnecting')).toBeHidden({ timeout: 15_000 });
      await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
      // Clipper ends: after 10 s without an answer the page says it closed.
      clipper.process.kill();
      await expect(page.getByTestId('Reconnecting')).toBeVisible();
      await expect(page.getByTestId('Closed')).toBeVisible({ timeout: 20_000 });
      await shot(page, `123A-closed-${language}`);
    } finally {
      await clipper.stop();
    }
  });
}

test('lifetime: seven tabs of the same Clipper all keep working (a browser opens six connections per host; review of L2)', async ({ context }) => {
  const clipper = await startClipper('projects', 'es');
  try {
    const pages = [];
    const first = await context.newPage();
    await first.goto(clipper.launch);
    await expect(first.getByTestId('ProjectRow')).toHaveCount(3);
    pages.push(first);
    for (let i = 1; i < 7; i++) {
      const page = await context.newPage();
      await page.goto(clipper.web);
      await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
      pages.push(page);
    }
    await pages[0]!.getByTestId('CreateProject').click();
    await pages[0]!.getByTestId('ProjectNameBox').fill('Séptima pestaña');
    await pages[0]!.getByTestId('ProjectNameConfirm').click();
    for (const page of pages) await expect(page.getByTestId('ProjectRow')).toHaveCount(4);
    await pages[6]!.getByTestId('SearchProjects').fill('séptima');
    await expect(pages[6]!.getByTestId('ProjectRow')).toHaveCount(1);
  } finally {
    await clipper.stop();
  }
});
