// L3.5: «Biblioteca» in the browser (71 A with the sheets 72–74, D106, D108–D114, D164) against the «library» scenario: «Mandalorian»
// extracted with the tests' keyword classifier (two episodes answered as Mando's): five published clips (one approved by the user), two
// pending because the check did not confirm their category, one rejected by the user; the category «thanks» redefined after the
// extraction, so its pending clip is due (D22); «Cara Dune» without clips; «Escape from Tarkov» without clips.
import { expect, test, type Locator, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

async function openLibrary(page: Page, project = 'Mandalorian') {
  await page.getByTestId('ProjectRow').filter({ hasText: project }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('ProjectTabLibrary').click();
  await expect(page.getByTestId('ProjectTabLibrary')).toHaveAttribute('aria-selected', 'true');
}

/** A clip's row, found once by its line and then by its id. */
async function clipRow(page: Page, text: string): Promise<Locator> {
  const id = await page.getByTestId('ClipRow').filter({ hasText: text }).first().getAttribute('data-clip');
  expect(id).not.toBeNull();
  return page.locator(`[data-testid="ClipRow"][data-clip="${id}"]`);
}

async function choose(page: Page, text: string) {
  const row = await clipRow(page, text);
  await row.locator('.clip-title').click();
  await expect(row).toHaveAttribute('aria-selected', 'true');
  await expect(page.getByTestId('ClipDetailTitle')).toContainText(text);
  return row;
}

/** Where a time of the editor's waveform is on the screen. */
async function waveX(page: Page, attribute: 'start' | 'end' | 'position' | number): Promise<{ x: number; y: number }> {
  const wave = page.getByTestId('EditorWaveform');
  const box = (await wave.boundingBox())!;
  const duration = Number(await wave.getAttribute('data-duration'));
  const ms = typeof attribute === 'number' ? attribute : Number(await wave.getAttribute(`data-${attribute}`));
  return { x: box.x + (box.width * ms) / duration, y: box.y + 50 };
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`library (${language}): filters, search, the editor with context, trim, split, join, approve, reject and recover, undo, reclassify`, async ({ page }) => {
    const clipper = await startClipper('library', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      // D164 point 1: Biblioteca between Extracción and Ajustes del proyecto, with every clip that is not rejected as its badge.
      // N2 (D212): «Compositor» joins between Biblioteca and Exportación.
      await expect(page.locator('[role="tab"]')).toHaveCount(8);
      await expect(page.locator('[role="tab"]').nth(4)).toHaveAttribute('data-testid', 'ProjectTabLibrary');
      await expect(page.getByTestId('LibraryBadge')).toHaveText('7');
      await page.getByTestId('ProjectTabLibrary').click();

      // 71 A: the counts, the table, the first clip in the editor, the D22 notice.
      await expect(page.getByTestId('LibraryAll')).toHaveText(es ? 'Todos 7' : 'All 7');
      await expect(page.getByTestId('LibraryPublished')).toHaveText(es ? 'Publicados 5' : 'Published 5');
      await expect(page.getByTestId('LibraryPending')).toHaveText(es ? 'Dudosos 2' : 'Doubtful 2');
      await expect(page.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 1' : 'Rejected 1');
      await expect(page.getByTestId('ClipRow')).toHaveCount(7);
      await expect(page.getByTestId('ClipRow').first()).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('ClipEditor')).toBeVisible();
      // D251 (180 A3): the clip's level while the project evens out its clips.
      await expect(page.getByTestId('ClipDetailLevel')).toHaveText(new RegExp((es ? 'Volumen igualado · ' : 'Volume evened out · ') + '[+−]?\\d+ dB'));
      await expect(page.getByTestId('LibraryDue')).toContainText(es ? 'se clasificaron con un texto anterior de «thanks»' : 'were classified with an older text of “thanks”');
      await expect(page.getByTestId('ClipReviewed')).toHaveCount(1);
      await shot(page, `71A-library-${language}`);

      // The pending filter, the search and «Buscar en todos» (73, case 8).
      await page.getByTestId('LibraryPending').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(2);
      await expect(page.getByTestId('ClipDetailReason')).toHaveText(es ? 'La categoría no está clara' : "The category isn't clear");
      await expect(page.getByTestId('EditorMain')).toHaveText(es ? 'Aprobar y siguiente' : 'Approve and next');
      // D241: the model's own words for its category and its check, under «Cómo se decidió».
      await expect(page.getByTestId('ClipDetailModelReason')).toHaveText(es ? 'Modelo: «keyword»' : 'Model: «keyword»');
      await expect(page.getByTestId('ClipDetailCheckReason')).toHaveText(es ? 'Comprobación: «does not fit»' : 'Check: «does not fit»');
      await expect(page.getByTestId('ClipDetailNoReason')).toHaveCount(0);
      // D241: the doubtful clips filtered by why they wait; the choices are the reasons they have.
      const reasons = page.getByTestId('LibraryReason');
      await expect(reasons.locator('option').first()).toHaveText(es ? 'Todos los motivos' : 'All reasons');
      await expect(reasons.locator('option[value="category"]')).toHaveText(es ? 'La categoría no está clara' : "The category isn't clear");
      await reasons.selectOption('category');
      const unclear = await page.getByTestId('ClipRow').count();
      expect(unclear).toBeGreaterThanOrEqual(1);
      expect(unclear).toBeLessThanOrEqual(2);
      await reasons.selectOption('');
      await expect(page.getByTestId('ClipRow')).toHaveCount(2);
      await page.getByTestId('LibrarySearch').fill('light');
      await expect(page.getByTestId('ClipRow')).toHaveCount(0);
      await page.getByTestId('LibrarySearchAll').click();
      await expect(page.getByTestId('LibraryAll')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('ClipRow')).toHaveCount(1);
      await expect(page.getByTestId('ClipDetailTitle')).toContainText('Follow the light');
      await page.getByTestId('LibrarySearch').fill('');
      await expect(page.getByTestId('ClipRow')).toHaveCount(7);

      // A clip in the editor: its meta, «Cómo se decidió», playing from the table.
      const first = await choose(page, 'Follow me now');
      await expect(page.getByTestId('ClipDetailMeta')).toContainText('S01E01.mkv');
      await expect(page.getByTestId('ClipDetailHow')).toContainText(es ? 'Voz de Mando reconocida' : "Mando's voice recognized");
      await expect(page.getByTestId('EditorWaveform')).not.toHaveAttribute('data-peaks', '0');
      await first.getByTestId('ClipPlay').click();
      await expect(first.getByTestId('ClipPlay')).toHaveClass(/on/);
      await expect(page.getByTestId('ClipDetailPlay')).toHaveClass(/on/);
      await first.getByTestId('ClipPlay').click();
      await expect(first.getByTestId('ClipPlay')).not.toHaveClass(/on/);

      // «Con contexto» (D112 point 2): 5 s each side, «‹ ›» add 5 s more.
      const clipLength = Number(await page.getByTestId('EditorWaveform').getAttribute('data-duration'));
      await page.getByTestId('EditorContextView').click();
      await expect(page.getByTestId('EditorMoreBefore')).toBeVisible();
      await expect.poll(async () => Number(await page.getByTestId('EditorWaveform').getAttribute('data-duration'))).toBeGreaterThan(clipLength + 5000);
      const context = Number(await page.getByTestId('EditorWaveform').getAttribute('data-duration'));
      await page.getByTestId('EditorMoreAfter').click();
      await expect.poll(async () => Number(await page.getByTestId('EditorWaveform').getAttribute('data-duration'))).toBe(context + 5000);
      await shot(page, `72-context-${language}`);
      await page.getByTestId('EditorClipView').click();
      await expect(page.getByTestId('EditorMoreBefore')).toHaveCount(0);

      // Trimming by dragging an edge (72, case 1): a draft; «Deshacer» drops it.
      await expect(page.getByTestId('EditorMain')).toBeDisabled();
      const start = await waveX(page, 'start');
      const end = await waveX(page, 'end');
      await page.mouse.move(start.x + 1, start.y);
      await page.mouse.down();
      await page.mouse.move(start.x + (end.x - start.x) * 0.25, start.y, { steps: 5 });
      await page.mouse.up();
      await expect.poll(async () => Number(await page.getByTestId('EditorWaveform').getAttribute('data-start'))).toBeGreaterThan(100);
      await expect(page.getByTestId('EditorMain')).toHaveText(es ? 'Guardar cambios' : 'Save changes');
      await expect(page.getByTestId('EditorMain')).toBeEnabled();
      // The playhead goes with the edge, «Escuchar» plays from it, and a second trim after playing takes both along again.
      const wave = page.getByTestId('EditorWaveform');
      const edgeAt = async (name: 'position' | 'start' | 'end') => Math.round(Number(await wave.getAttribute(`data-${name}`)));
      const listen = async () => {
        const asked = page.waitForRequest(r => /\/sources\/items\/[^/]+\/audio\?start=/.test(r.url()));
        await page.getByTestId('EditorListen').click();
        return Number(new URL((await asked).url()).searchParams.get('start'));
      };
      const firstStart = await edgeAt('start');
      expect(await edgeAt('position')).toBe(firstStart);
      const firstAsked = await listen();
      await expect.poll(() => edgeAt('position'), { intervals: [40] }).toBeGreaterThan(firstStart);
      await expect(page.getByTestId('ClipDetailPlay')).not.toHaveClass(/on/, { timeout: 15_000 });
      expect(await edgeAt('position')).toBe(firstStart);
      const edge = await waveX(page, 'start');
      await page.mouse.move(edge.x + 1, edge.y);
      await page.mouse.down();
      await page.mouse.move(edge.x + (end.x - start.x) * 0.2, edge.y, { steps: 5 });
      await page.mouse.up();
      const secondStart = await edgeAt('start');
      expect(secondStart).toBeGreaterThan(firstStart + 100);
      expect(await edgeAt('position')).toBe(secondStart);
      expect(await listen() - firstAsked).toBe(secondStart - firstStart);
      await page.getByTestId('EditorListen').click();
      // A playhead the end leaves outside goes back to the start; one still inside stays where it was put.
      const inside = await waveX(page, secondStart + (await edgeAt('end') - secondStart) * 0.8);
      await page.mouse.click(inside.x, inside.y);
      const put = await edgeAt('position');
      const tail = await waveX(page, 'end');
      await page.mouse.move(tail.x - 1, tail.y);
      await page.mouse.down();
      await page.mouse.move(tail.x - (tail.x - inside.x) * 0.5, tail.y, { steps: 5 });
      expect(await edgeAt('position')).toBe(put);
      await page.mouse.move(inside.x - (tail.x - inside.x), tail.y, { steps: 5 });
      await page.mouse.up();
      expect(await edgeAt('end')).toBeLessThan(put);
      expect(await edgeAt('position')).toBe(secondStart);
      await page.getByTestId('EditorUndo').click();
      await expect(page.getByTestId('EditorWaveform')).toHaveAttribute('data-start', '0');
      await expect(page.getByTestId('EditorWaveform')).toHaveAttribute('data-position', '0');
      await expect(page.getByTestId('EditorMain')).toBeDisabled();

      // Splitting (72, case 2): a cut at the playhead makes two fragments, each with its character and category; a right click removes it.
      const middle = await waveX(page, clipLength / 2);
      await page.mouse.click(middle.x, middle.y);
      await page.getByTestId('EditorSplit').click();
      await expect(page.getByTestId('EditorFragment')).toHaveCount(2);
      await shot(page, `72-split-${language}`);
      const cut = Number((await page.getByTestId('EditorWaveform').getAttribute('data-cuts'))!.split(',')[0]);
      const mark = await waveX(page, cut);
      await page.mouse.click(mark.x, mark.y, { button: 'right' });
      await expect(page.getByTestId('EditorFragment')).toHaveCount(0);
      await expect(page.getByTestId('EditorCharacter')).toBeVisible();

      // A draft asks before another clip is chosen (D112 point 11): keeping it stays; discarding moves on.
      await page.mouse.click(middle.x, middle.y);
      await page.getByTestId('EditorSplit').click();
      const other = await clipRow(page, 'Follow the light');
      await other.locator('.clip-title').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await page.getByTestId('ConfirmCancel').click();
      await expect(page.getByTestId('ClipDetailTitle')).toContainText('Follow me now');
      await expect(page.getByTestId('EditorFragment')).toHaveCount(2);
      await other.locator('.clip-title').click();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('ClipDetailTitle')).toContainText('Follow the light');

      // Joining with the next clip (72, case 3), saved, then undone from the note (73, case 3); the last clip of a file cannot join.
      await expect(page.getByTestId('EditorJoin')).toBeDisabled();
      await expect(page.getByTestId('EditorJoinHelp')).toHaveAttribute('title', es ? /clip siguiente empieza/ : /next clip starts/);
      await choose(page, 'Follow me now');
      await expect(page.getByTestId('EditorJoin')).toBeEnabled();
      await page.getByTestId('EditorJoin').click();
      await expect(page.getByTestId('EditorJoined')).toContainText('Thanks for the help friend');
      await page.getByTestId('EditorMain').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clips unidos.' : 'Clips joined.');
      await expect(page.getByTestId('ClipRow')).toHaveCount(6);
      await expect(page.getByTestId('ClipDetailTitle')).toContainText('Follow me now');
      await expect(page.getByTestId('ClipDetailTitle')).toContainText('Thanks for the help friend');
      await page.getByTestId('LibraryNoticeUndo').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Cambio deshecho.' : 'Change undone.');
      await expect(page.getByTestId('ClipRow')).toHaveCount(7);
      // A join dropped with «Deshacer» shows the clip's waveform again (review of L3.5).
      await choose(page, 'Follow me now');
      await page.getByTestId('EditorJoin').click();
      await expect(page.getByTestId('EditorJoined')).toBeVisible();
      await page.getByTestId('EditorUndo').click();
      await expect(page.getByTestId('EditorJoined')).toHaveCount(0);
      await expect(page.getByTestId('EditorWaveform')).not.toHaveAttribute('data-peaks', '0');
      // The list answers Up and Down, as the Desktop's.
      const chosen = await page.locator('[data-testid="ClipRow"][aria-selected="true"]').getAttribute('data-clip');
      await page.getByTestId('LibraryClips').focus();
      await page.keyboard.press('ArrowDown');
      await expect(page.locator('[data-testid="ClipRow"][aria-selected="true"]')).not.toHaveAttribute('data-clip', chosen!);
      await page.keyboard.press('ArrowUp');
      await expect(page.locator('[data-testid="ClipRow"][aria-selected="true"]')).toHaveAttribute('data-clip', chosen!);

      // Approving a pending clip moves on (D112 point 7); the counts follow.
      await page.getByTestId('LibraryPending').click();
      await expect(page.getByTestId('ClipDetailTitle')).toContainText('Maybe follow the river');
      // D231: the answer holds the approved clip only, and the tab does not read the whole Library again for its own decision.
      // The join and its «Deshacer» above are two changes in a row, so the tab reads the Library once more 600 ms later, as it should;
      // on a slow machine that read lands after this point, so the count starts once it is done.
      await page.waitForTimeout(1500);
      const reads: string[] = [];
      const counting = (request: { method(): string; url(): string }) => {
        if (request.method() === 'GET' && /\/api\/projects\/[^/]+\/clips$/.test(new URL(request.url()).pathname)) reads.push(request.url());
      };
      page.on('request', counting);
      const answer = page.waitForResponse(response => /\/clips\/[^/]+\/save$/.test(new URL(response.url()).pathname));
      await page.getByTestId('EditorMain').click();
      const approved = await (await answer).json() as { partial: boolean; library: { clips: unknown[] } };
      expect(approved.partial).toBe(true);
      expect(approved.library.clips).toHaveLength(1);
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clip aprobado.' : 'Clip approved.');
      await expect(page.getByTestId('LibraryPending')).toHaveText(es ? 'Dudosos 1' : 'Doubtful 1');
      await expect(page.getByTestId('LibraryPublished')).toHaveText(es ? 'Publicados 6' : 'Published 6');
      await expect(page.getByTestId('ClipDetailTitle')).toContainText('Maybe thanks for that');
      // «clips.changed» arrives and the 600 ms refresh would have run by now.
      await page.waitForTimeout(1500);
      page.off('request', counting);
      expect(reads).toEqual([]);

      // Rejecting (D108) and recovering from «Rechazados».
      await page.getByTestId('EditorReject').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clip rechazado.' : 'Clip rejected.');
      await expect(page.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 2' : 'Rejected 2');
      await page.getByTestId('LibraryRejected').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(2);
      await choose(page, 'Maybe thanks for that');
      await expect(page.getByTestId('ClipDetailReason')).toHaveText(es ? 'Rechazado por ti' : 'Rejected by you');
      await expect(page.getByTestId('EditorMain')).toHaveText(es ? 'Recuperar' : 'Recover');
      await shot(page, `73-rejected-${language}`);
      await expect(page.getByTestId('EditorReject')).toHaveCount(0);
      await page.getByTestId('EditorMain').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clip recuperado: vuelve a estar dudoso.' : 'Clip recovered: it is doubtful again.');
      await expect(page.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 1' : 'Rejected 1');
      await expect(page.getByTestId('LibraryPending')).toHaveText(es ? 'Dudosos 1' : 'Doubtful 1');

      // Reclassifying the due clip (D22): asked, then done by the extraction worker; the notice goes.
      await page.getByTestId('LibraryAll').click();
      await page.getByTestId('LibraryReclassify').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await expect(page.getByTestId('ConfirmText')).toBeVisible();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('LibraryDue')).toHaveCount(0, { timeout: 20_000 });

      // The «⋯» menu has the Library's actions while it shows (D164 point 1); the whole-Library dialog with both choices (D109).
      await page.getByTestId('ProjectMenu').click();
      await expect(page.getByTestId('LibraryMenuReclassify')).toBeDisabled();
      await page.getByTestId('LibraryMenuReextract').click();
      await expect(page.getByTestId('ReextractDialog')).toBeVisible();
      await expect(page.getByTestId('ReextractKeepText')).toContainText(es ? 'Se quedan 3 clips' : '3 clips stay');
      await shot(page, `74-reextract-${language}`);
      await page.getByTestId('ReextractCancel').click();
      await expect(page.getByTestId('ReextractDialog')).toHaveCount(0);
      await page.getByTestId('ProjectTabSettings').click();
      await page.getByTestId('ProjectMenu').click();
      await expect(page.getByTestId('LibraryMenuReextract')).toHaveCount(0);
      await page.keyboard.press('Escape');

      // The divider (D113): dragged left, the editor is wider; the browser keeps its place.
      await page.getByTestId('ProjectTabLibrary').click();
      const divider = page.getByTestId('LibraryDivider');
      const before = Number(await divider.getAttribute('data-width'));
      const at = (await divider.boundingBox())!;
      await page.mouse.move(at.x + 8, at.y + 200);
      await page.mouse.down();
      await page.mouse.move(at.x - 92, at.y + 200, { steps: 5 });
      await page.mouse.up();
      await expect.poll(async () => Number(await divider.getAttribute('data-width'))).toBe(before + 100);
      await page.reload();
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('LibraryDivider')).toHaveAttribute('data-width', String(before + 100));
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`library (${language}): «Escuchar» from a click, then from the trim's start; a cleaned clip heard cleaned with its context`, async ({ page }) => {
    const clipper = await startClipper('library', language);
    try {
      // A cleaned clip in the editor has its cleaning made ready at once, so its save does not wait for it to start.
      const ready = page.waitForRequest(r => r.method() === 'POST' && /\/clips\/cleaning$/.test(new URL(r.url()).pathname));
      await page.goto(clipper.launch);
      await openLibrary(page);
      await choose(page, 'Follow me now');
      await ready;
      const wave = page.getByTestId('EditorWaveform');
      const at = async (name: 'position' | 'start' | 'end') => Math.round(Number(await wave.getAttribute(`data-${name}`)));
      const asked = (pattern: RegExp) => page.waitForRequest(r => pattern.test(r.url()));
      const ended = () => expect(page.getByTestId('ClipDetailPlay')).not.toHaveClass(/on/, { timeout: 15_000 });

      // The clip as it is: a click on the waveform is where «Escuchar» starts the clip...
      const point = await waveX(page, (await at('end')) * 0.6);
      await page.mouse.click(point.x, point.y);
      const clicked = await at('position');
      expect(clicked).toBeGreaterThan(300);
      const master = asked(/\/clips\/[^/]+\/audio\?start=/);
      await page.getByTestId('EditorListen').click();
      expect(Math.abs(Number(new URL((await master).url()).searchParams.get('start')) - clicked)).toBeLessThanOrEqual(1);
      // ...and once it has played, the playhead is back at the trim's start, where the next «Escuchar» starts.
      await ended();
      expect(await at('position')).toBe(await at('start'));
      const again = asked(/\/clips\/[^/]+\/audio\?start=/);
      await page.getByTestId('EditorListen').click();
      expect(Number(new URL((await again).url()).searchParams.get('start'))).toBe(0);
      await ended();

      // With context: a click before the clip starts there, and the clip is cleaned with its context as its save cleans it, in one
      // piece up to the clip's end; then the playhead is back at the trim's start.
      const clipLength = Number(await wave.getAttribute('data-duration'));
      await page.getByTestId('EditorContextView').click();
      await expect.poll(async () => Number(await wave.getAttribute('data-duration'))).toBeGreaterThan(clipLength + 5000);
      const before = await waveX(page, (await at('start')) / 2);
      await page.mouse.click(before.x, before.y);
      const put = await at('position');
      expect(put).toBeLessThan(await at('start'));
      const context = asked(/\/sources\/items\/[^/]+\/audio\?start=/);
      await page.getByTestId('EditorListen').click();
      const cleaned = new URL((await context).url());
      expect(cleaned.searchParams.get('clean')).toBe('true');
      expect(Math.abs(Number(cleaned.searchParams.get('length')) - ((await at('end')) - put))).toBeLessThanOrEqual(1);
      await page.getByTestId('EditorListen').click();
      await ended();
      expect(await at('position')).toBe(await at('start'));

      // A clip that was not cleaned is heard from the copy as it is.
      await choose(page, 'Thanks for the help friend');
      await page.getByTestId('EditorContextView').click();
      await expect.poll(async () => Number(await wave.getAttribute('data-duration'))).toBeGreaterThan(5000);
      const raw = asked(/\/sources\/items\/[^/]+\/audio\?start=/);
      await page.getByTestId('EditorListen').click();
      expect(new URL((await raw).url()).searchParams.get('clean')).toBeNull();
      await page.getByTestId('EditorListen').click();
    } finally {
      await clipper.stop();
    }
  });

  test(`library (${language}): a click on a trim edge or a cut mark puts the playhead on it; only a drag of 4 px or more trims`, async ({ page }) => {
    const clipper = await startClipper('library', language);
    try {
      await page.goto(clipper.launch);
      await openLibrary(page);
      await choose(page, 'Thanks for the help friend');
      const wave = page.getByTestId('EditorWaveform');
      const at = async (name: 'position' | 'start' | 'end') => Math.round(Number(await wave.getAttribute(`data-${name}`)));
      await expect(wave).not.toHaveAttribute('data-peaks', '0');
      const press = async (point: { x: number; y: number }, moved = 0) => {
        await page.mouse.move(point.x, point.y);
        await page.mouse.down();
        if (moved !== 0) await page.mouse.move(point.x + moved, point.y);
        await page.mouse.up();
      };
      const start = await at('start');
      const end = await at('end');
      const middle = Math.round((start + end) / 2);
      const edge = await waveX(page, 'start');

      // A click 3 px inside the start edge puts the playhead on the trim's start, and trims nothing.
      await press(await waveX(page, middle));
      expect(Math.abs(await at('position') - middle)).toBeLessThanOrEqual(20);
      await press({ x: edge.x + 3, y: edge.y });
      expect(await at('position')).toBe(start);
      expect(await at('start')).toBe(start);
      await expect(page.getByTestId('EditorMain')).toBeDisabled();
      // A hand that moves 2 px while it presses is still a click.
      await press(await waveX(page, middle));
      await press({ x: edge.x + 3, y: edge.y }, 2);
      expect(await at('position')).toBe(start);
      expect(await at('start')).toBe(start);
      // The end edge too.
      const tail = await waveX(page, 'end');
      await press({ x: tail.x - 3, y: tail.y });
      expect(await at('position')).toBe(end);
      await expect(page.getByTestId('EditorMain')).toBeDisabled();
      // Only a drag trims.
      await press({ x: edge.x + 3, y: edge.y }, 40);
      expect(await at('start')).toBeGreaterThan(start);
      await expect(page.getByTestId('EditorMain')).toBeEnabled();
      await page.getByTestId('EditorUndo').click();
      await expect(wave).toHaveAttribute('data-start', String(start));

      // A cut mark: a click on it puts the playhead there and leaves it where it is.
      await press(await waveX(page, middle));
      await page.getByTestId('EditorSplit').click();
      const cut = Number((await wave.getAttribute('data-cuts'))!.split(',')[0]);
      expect(cut).toBeGreaterThan(start);
      await press(await waveX(page, start + 300));
      const mark = await waveX(page, cut);
      await press({ x: mark.x + 2, y: mark.y });
      expect(await at('position')).toBe(cut);
      await expect(wave).toHaveAttribute('data-cuts', String(cut));
      await page.getByTestId('EditorUndo').click();
    } finally {
      await clipper.stop();
    }
  });

  test(`library (${language}): a published clip saved with new edges comes back with its waveform, also as the list's second clip`, async ({ page }) => {
    // 2026-12-22, on the Desktop: the saved clip came back under a new id, the list's first clip was chosen for a moment, its read-ahead
    // of the next two took the new clip's waveform from the editor, and the frame stayed empty without a word.
    const clipper = await startClipper('library', language);
    try {
      await page.goto(clipper.launch);
      await openLibrary(page);
      await page.getByTestId('LibraryPublished').click();
      await expect(page.getByTestId('ClipRow').first()).toHaveAttribute('aria-selected', 'true');
      const second = page.getByTestId('ClipRow').nth(1);
      const before = await second.getAttribute('data-clip');
      await second.locator('.clip-title').click();
      await expect(second).toHaveAttribute('aria-selected', 'true');
      const wave = page.getByTestId('EditorWaveform');
      await expect(wave).not.toHaveAttribute('data-peaks', '0');
      const end = Number(await wave.getAttribute('data-end'));
      const head = await waveX(page, 'start');
      const tail = await waveX(page, 'end');
      await page.mouse.move(tail.x - 1, tail.y);
      await page.mouse.down();
      await page.mouse.move(tail.x - (tail.x - head.x) * 0.2, tail.y, { steps: 5 });
      await page.mouse.up();
      await expect.poll(async () => Number(await wave.getAttribute('data-end'))).toBeLessThan(end - 100);
      await expect(page.getByTestId('EditorMain')).toHaveText(es ? 'Guardar cambios' : 'Save changes');
      // The masters read slowly, as from a busy disk: the new clip's waveform comes when its read ends, whoever asked for it, and not
      // from the Library read again meanwhile.
      await page.route(url => /\/clips\/[^/]+\/audio$/.test(url.pathname), async route => {
        await new Promise(resolve => setTimeout(resolve, 1500));
        await route.continue();
      });
      await page.getByTestId('EditorMain').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Cambios guardados.' : 'Changes saved.');
      // Its new id, in its place and chosen, with its waveform.
      await expect(second).not.toHaveAttribute('data-clip', before!);
      await expect(second).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('EditorMain')).toBeDisabled();
      await expect(wave).not.toHaveAttribute('data-peaks', '0');
    } finally {
      await clipper.stop();
    }
  });

  test(`library (${language}): two tabs on one project, a changed clip, the whole Library again, the empty Library, leaving with a draft`, async ({ page, context }) => {
    const clipper = await startClipper('library', language);
    try {
      await page.goto(clipper.launch);
      await openLibrary(page);
      const address = page.url();
      const other = await context.newPage();
      await other.goto(address);
      await other.getByTestId('ProjectTabLibrary').click();
      await expect(other.getByTestId('ClipRow')).toHaveCount(7);

      // A decision in one tab shows in the other (D164 point 5).
      await choose(page, 'Thanks again');
      await page.getByTestId('EditorReject').click();
      await expect(other.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 2' : 'Rejected 2');
      await expect(other.getByTestId('ClipRow')).toHaveCount(6);

      // A draft in the second tab whose clip the first tab changes: its save says the clip changed and keeps the draft (D112 point 11).
      const light = await choose(other, 'Follow the light');
      await other.getByTestId('EditorCharacter').selectOption({ label: 'Cara Dune' });
      await expect(other.getByTestId('EditorMain')).toBeEnabled();
      await choose(page, 'Follow the light');
      // Another category than the clip's, whatever the template's order.
      const category = page.getByTestId('EditorCategory');
      const current = await category.inputValue();
      const another = await category.locator('option').evaluateAll((options, value) => (options as HTMLOptionElement[]).map(o => o.value).find(v => v !== '' && v !== value), current);
      await category.selectOption(another!);
      await expect(page.getByTestId('EditorMain')).toBeEnabled();
      await page.getByTestId('EditorMain').click();
      await expect(page.getByTestId('LibraryNotice')).toBeVisible();
      await expect(light.locator('.catchip')).not.toHaveText('follow');
      await other.getByTestId('EditorMain').click();
      await expect(other.getByTestId('EditorSaveError')).toContainText(es ? 'El clip cambió mientras tanto' : 'The clip changed meanwhile');
      await expect(other.getByTestId('EditorSaveError')).toContainText(es ? 'Tus cambios siguen aquí.' : 'Your changes are still here.');
      // D254: the decision is inside the editor's scroll; the whole failure is brought into view.
      await expect(other.getByTestId('EditorSaveError')).toBeInViewport({ ratio: 0.99 });
      await shot(other, `73-changed-${language}`);
      // «Descartar los cambios» shows the clip as the other tab left it.
      await other.getByTestId('EditorDiscard').click();
      await expect(other.getByTestId('EditorSaveError')).toHaveCount(0);
      await expect(other.getByTestId('EditorCharacter')).toHaveValue(await page.getByTestId('EditorCharacter').inputValue());
      await expect(other.getByTestId('EditorCategory')).toHaveValue(await page.getByTestId('EditorCategory').inputValue());
      // Closing a tab with a draft gets the browser's own leave warning (D164 point 4).
      await other.getByTestId('EditorCharacter').selectOption({ label: 'Cara Dune' });
      const warning = other.waitForEvent('dialog');
      await other.close({ runBeforeUnload: true });
      const dialog = await warning;
      expect(dialog.type()).toBe('beforeunload');
      await dialog.accept();

      // Leaving the project with a draft asks with Clipper's question; keeping it stays, discarding leaves (D164 point 4).
      await choose(page, 'Follow me now');
      await page.getByTestId('EditorJoin').click();
      await page.getByTestId('NavModels').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await page.getByTestId('ConfirmCancel').click();
      await expect(page.getByTestId('ClipEditor')).toBeVisible();
      // Another tab of the project keeps the draft.
      await page.getByTestId('ProjectTabSources').click();
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('EditorJoined')).toBeVisible();
      await page.getByTestId('BackToProjects').click();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('ProjectRow').first()).toBeVisible();

      // The empty Library leads to Extracción.
      await openLibrary(page, 'Escape from Tarkov');
      await expect(page.getByTestId('LibraryEmpty')).toBeVisible();
      await expect(page.getByTestId('LibraryBadge')).toHaveCount(0);
      await page.getByTestId('LibraryShowExtraction').click();
      await expect(page.getByTestId('ProjectTabExtraction')).toHaveAttribute('aria-selected', 'true');
      await page.getByTestId('BackToProjects').click();

      // «Volver a extraer toda la Biblioteca», keeping what was reviewed (D109): Extracción shows, and the Library is made again.
      await openLibrary(page);
      await page.getByTestId('ProjectMenu').click();
      await page.getByTestId('LibraryMenuReextract').click();
      await expect(page.getByTestId('ReextractKeep')).toHaveAttribute('aria-pressed', 'true');
      // The extraction's reads are answered 1.5 s late meanwhile: the finished run from before never shows again (with its «Ver en la
      // Biblioteca», which would go from under the pointer as soon as the new run is read).
      let held = 0;
      await page.route(url => /\/api\/projects\/[^/]+\/extraction$/.test(url.pathname), async route => {
        held++;
        await new Promise(resolve => setTimeout(resolve, 1500));
        await route.continue();
      });
      await page.getByTestId('ReextractAction').click();
      await expect(page.getByTestId('ReextractDialog')).toHaveCount(0);
      await expect(page.getByTestId('ProjectTabExtraction')).toHaveAttribute('aria-selected', 'true');
      // At once and again while the reads are held, not «eventually»: the button must not be there at any moment.
      expect(await page.getByTestId('ExtractionShowLibrary').count()).toBe(0);
      await page.waitForTimeout(700);
      expect(await page.getByTestId('ExtractionShowLibrary').count()).toBe(0);
      expect(held).toBeGreaterThan(0);
      await page.unrouteAll({ behavior: 'wait' });
      await expect(page.getByTestId('ExtractionShowLibrary')).toBeVisible({ timeout: 20_000 });
      await page.getByTestId('ExtractionShowLibrary').click();
      await expect(page.getByTestId('ProjectTabLibrary')).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 2' : 'Rejected 2');
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`library (${language}): the clips cut again without extracting (D322)`, async ({ page }) => {
    const clipper = await startClipper('library', language);
    try {
      await page.goto(clipper.launch);
      await openLibrary(page);
      const rows = page.getByTestId('ClipRow');
      const before = await rows.allTextContents();
      const badge = await page.getByTestId('LibraryBadge').textContent();
      // One of them is open in the editor meanwhile, its waveform read.
      await choose(page, 'Follow me now');
      const wave = page.getByTestId('EditorWaveform');
      await expect(wave).not.toHaveAttribute('data-peaks', '0');
      const length = async () => Number(await wave.getAttribute('data-end')) - Number(await wave.getAttribute('data-start'));
      const old = await length();
      const id = await page.locator('[data-testid="ClipRow"][aria-selected="true"]').getAttribute('data-clip');
      const open = async () => {
        await page.getByTestId('ProjectMenu').click();
        await page.getByTestId('LibraryMenuReextract').click();
      };
      await open();
      const recut = page.getByTestId('ReextractRecut');
      await expect(recut).toHaveAttribute('aria-pressed', 'false');
      await expect(page.getByTestId('ReextractAction')).toHaveText(es ? 'Volver a extraer' : 'Extract again');
      const model = await page.getByTestId('ReextractModel').textContent();
      await recut.click();
      await expect(recut).toHaveAttribute('aria-pressed', 'true');
      await expect(page.getByTestId('ReextractKeep')).toHaveAttribute('aria-pressed', 'false');
      await expect(page.getByTestId('ReextractWipe')).toHaveAttribute('aria-pressed', 'false');
      await expect(page.getByTestId('ReextractAction')).toHaveText(es ? 'Volver a cortar' : 'Cut again');
      await expect(page.getByTestId('ReextractModel')).toContainText(es ? 'No se extrae nada otra vez' : 'Nothing is extracted again');
      await expect(page.getByTestId('ReextractRecutText')).toContainText(es ? 'Los que cortaste a mano' : 'The ones you cut by hand');
      await shot(page, `74-recut-${language}`);
      // The choice stays when a character is chosen, and going back to the first one says the model again.
      const who = page.getByTestId('ReextractWho');
      const mando = await who.locator('option', { hasText: 'Mando' }).getAttribute('value');
      await who.selectOption(mando!);
      await expect(recut).toHaveAttribute('aria-pressed', 'true');
      await expect(page.getByTestId('ReextractWipe')).toBeDisabled();
      await who.selectOption('');
      await page.getByTestId('ReextractKeep').click();
      await expect(page.getByTestId('ReextractModel')).toHaveText(model!);
      await recut.click();
      await who.selectOption(mando!);
      const request = page.waitForRequest(r => r.url().endsWith('/clips/reextract') && r.method() === 'POST');
      await page.getByTestId('ReextractAction').click();
      expect((await request).postDataJSON()).toEqual({ keepReviewed: true, voiceId: mando, onlyCut: true });
      await expect(page.getByTestId('ReextractDialog')).toHaveCount(0);
      await expect(page.getByTestId('ProjectTabExtraction')).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('ExtractionShowLibrary')).toBeVisible({ timeout: 20_000 });
      const sound = page.waitForRequest(r => new URL(r.url()).pathname.endsWith(`/clips/${id}/audio`));
      await page.getByTestId('ExtractionShowLibrary').click();
      // The open clip has its new edges and its new sound's waveform, and playing another one asks nothing.
      await sound;
      await expect.poll(length).not.toBe(old);
      await expect(wave).not.toHaveAttribute('data-peaks', '0');
      const other = page.locator('[data-testid="ClipRow"][aria-selected="false"]').first();
      const chosen = page.locator(`[data-testid="ClipRow"][data-clip="${await other.getAttribute('data-clip')}"]`);
      await chosen.locator('button').first().click();
      await expect(chosen).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('ConfirmText')).toHaveCount(0);
      // The same clips, with the same texts, categories and decisions.
      await expect(page.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 1' : 'Rejected 1');
      await expect(page.getByTestId('LibraryBadge')).toHaveText(badge!);
      const words = (rowsText: string[]) => rowsText.map(r => r.replace(/[\d:,.]+\s?s?/g, '')).sort();
      await expect.poll(async () => words(await rows.allTextContents())).toEqual(words(before));
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`library (${language}): the whole Library again for one character (D226)`, async ({ page }) => {
    const clipper = await startClipper('library', language);
    try {
      await page.goto(clipper.launch);
      await openLibrary(page);
      await page.getByTestId('ProjectMenu').click();
      await page.getByTestId('LibraryMenuReextract').click();
      const who = page.getByTestId('ReextractWho');
      // «Todos los personajes» by default, as before; then each character with its clips.
      await expect(who.locator('option:checked')).toHaveText(es ? 'Todos los personajes' : 'Every character');
      const all = await page.getByTestId('ReextractKeepText').textContent();
      const mando = await who.locator('option', { hasText: 'Mando' }).getAttribute('value');
      const mandoClips = await page.getByTestId('ClipRow').count() + 1;
      await expect(who.locator('option', { hasText: 'Mando' })).toHaveText(`Mando (${mandoClips} clips)`);
      await expect(who.locator('option', { hasText: 'Cara Dune' })).toHaveText('Cara Dune (0 clips)');
      // Cara Dune has no clips: nothing reviewed of hers, and «Borrar todo» is for every character only.
      await who.selectOption({ label: 'Cara Dune (0 clips)' });
      await expect(page.getByTestId('ReextractKeepText')).toHaveText(es
        ? 'Todavía no has revisado ningún clip de Cara Dune: se rehacen sus 0 clips, con las frases que ahora se reconocen como suyas.'
        : "You haven't reviewed any of Cara Dune's clips yet: their 0 clips are made again, with the lines now recognized as theirs.");
      await expect(page.getByTestId('ReextractModel')).toContainText(es ? 'Se extraen otra vez las frases de Cara Dune' : "Cara Dune's lines are extracted again");
      await expect(page.getByTestId('ReextractWipe')).toBeDisabled();
      await expect(page.getByTestId('ReextractWipeText')).toHaveText(es ? 'Borrar todo es solo para todos los personajes.' : 'Deleting everything is only for every character.');
      // Mando's counts are his: the one approved and the one rejected stay, his automatic ones are made again.
      await who.selectOption(mando!);
      await expect(page.getByTestId('ReextractKeepText')).toContainText(es ? 'Se quedan 2 clips de Mando: 1 aprobados o editados y 1 rechazados.' : "2 of Mando's clips stay: 1 approved or edited and 1 rejected.");
      expect(await page.getByTestId('ReextractKeepText').textContent()).not.toBe(all);
      await shot(page, `74-reextract-voice-${language}`);
      const request = page.waitForRequest(r => r.url().endsWith('/clips/reextract') && r.method() === 'POST');
      await page.getByTestId('ReextractAction').click();
      expect((await request).postDataJSON()).toEqual({ keepReviewed: true, voiceId: mando, onlyCut: false });
      await expect(page.getByTestId('ReextractDialog')).toHaveCount(0);
      await expect(page.getByTestId('ProjectTabExtraction')).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('ExtractionShowLibrary')).toBeVisible({ timeout: 20_000 });
      await page.getByTestId('ExtractionShowLibrary').click();
      await expect(page.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 1' : 'Rejected 1');
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });
}
