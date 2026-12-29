// N2: the phrase composer in the browser (155 A, 156 A/B, 157 C, 158 A, 159 B, 160, 161 A/B, D212) against the «composer» scenario:
// «Mandalorian» with one episode of Mando's, its audio with a pause around every word but one fluent line, only «follow», «thanks» and «insult»
// active and automatic composition on for the project (off in Ajustes): the pass composed lines pending, and a line typed in the Compositor
// («Thanks friend, follow.», three pieces) waits without a category. The fake model answers the Compositor with a fixed list.
import { expect, test, type Locator, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

async function openProject(page: Page) {
  await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
}

/** A clip's row, found once by its line and then by its id. */
async function clipRow(page: Page, text: string | RegExp): Promise<Locator> {
  const id = await page.getByTestId('ClipRow').filter({ hasText: text }).first().getAttribute('data-clip');
  expect(id).not.toBeNull();
  return page.locator(`[data-testid="ClipRow"][data-clip="${id}"]`);
}

/** D229: the fixture's next Compositor request reviews one line good and holds its second round; the fixture says so first. */
async function holdCompose(clipper: Clipper, stage?: string): Promise<void> {
  const held = new Promise<void>(resolve => {
    const listen = (chunk: Buffer) => { if (chunk.toString('utf8').includes('held-compose')) { clipper.process.stdout!.off('data', listen); resolve(); } };
    clipper.process.stdout!.on('data', listen);
  });
  clipper.process.stdin!.write(stage ? `hold-compose ${stage}\n` : 'hold-compose\n');
  await held;
}

const TypedLine = /Thanks friend, follow/;
const exact = (text: string) => new RegExp('^' + text + '$');
const count = async (locator: Locator) => Number(/\d+/.exec((await locator.textContent()) ?? '')![0]);
const attribute = async (locator: Locator, name: string) => Number(await locator.getAttribute(name));

/** «Tiempo total» once the queue is done: what it spent working, as durations are written («Menos de 1 min», «3 min», «1 h 05 min»). */
async function expectTotalTime(page: Page, es: boolean) {
  await expect(page.getByTestId('ExtractionTimeLeft')).toHaveCount(0);
  const tile = page.locator('.extraction-tile', { has: page.getByTestId('ExtractionTotalTime') });
  await expect(tile).toContainText(es ? 'TIEMPO TOTAL' : 'TOTAL TIME');
  await expect(tile).toContainText(es ? 'Trabajando, sin pausas' : 'Working, without pauses');
  await expect(page.getByTestId('ExtractionTotalTime')).toHaveText(es ? /^(Menos de 1 min|\d+ min|\d+ h \d+ min)$/ : /^(Under 1 min|\d+ min|\d+ h \d+ min)$/);
}

/** 162 C: grabs an edge of the open «Bordes» waveform (just inside the frame when it sits on its border) and moves it <dx> pixels;
 * <release> false keeps the button down; ±Infinity goes past the frame's side. Returns where the pointer left the edge, in the file's milliseconds, and what a pixel is worth. */
async function dragEdge(page: Page, edge: 'start' | 'end', dx: number, release = true): Promise<{ expected: number; perPixel: number }> {
  const wave = page.getByTestId('PieceEdgesWaveform');
  await expect(wave).not.toHaveAttribute('data-peaks', '0');
  await wave.scrollIntoViewIfNeeded();
  const box = (await wave.boundingBox())!;
  const duration = await attribute(wave, 'data-duration');
  const at = await attribute(wave, edge === 'start' ? 'data-start' : 'data-end');
  const viewStart = await attribute(page.getByTestId('PieceEdgesView'), 'data-view-start');
  const x = Math.min(Math.max(box.x + (box.width * at) / duration, box.x + 2), box.x + box.width - 2);
  const y = box.y + box.height / 2;
  await page.mouse.move(x, y);
  await page.mouse.down();
  // An infinite move goes just past the frame's side, still inside the page.
  const target = dx === Infinity ? box.x + box.width + 20 : dx === -Infinity ? box.x - 20 : x + dx;
  await page.mouse.move(target, y, { steps: 6 });
  if (release) await page.mouse.up();
  const fraction = Math.min(Math.max((target - box.x) / box.width, 0), 1);
  return { expected: viewStart + fraction * duration, perPixel: duration / box.width };
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`composer (${language}): Extracción's composed row, tile and box; the Library's «Compuestas», the composed detail, its takes, the category dropdown and Cobertura`, async ({ page }) => {
    const clipper = await startClipper('composer', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page);
      // The Compositor between Biblioteca and Exportación, with the characters that have an inventory as its badge.
      await expect(page.locator('[role="tab"]')).toHaveCount(8);
      await expect(page.locator('[role="tab"]').nth(5)).toHaveAttribute('data-testid', 'ProjectTabComposer');
      await expect(page.getByTestId('ProjectTabComposer')).toContainText('Compositor');
      await expect(page.getByTestId('ComposerBadge')).toHaveText('1');

      // 155 A: the «Compuestas» tile (only the composed number: there is no target), «Frases compuestas» done and «Composición por personaje».
      await page.getByTestId('ProjectTabExtraction').click();
      await expect(page.getByTestId('ExtractionComposed')).toHaveText(exact('\\d+'));
      // The time tile stays beside «Compuestas»: five tiles; the pass done, it says the time the queue spent working.
      await expect(page.locator('.extraction-tile')).toHaveCount(5);
      await expectTotalTime(page, es);
      await expect(page.locator('.extraction-tile', { has: page.getByTestId('ExtractionPending') })).toContainText(es ? 'Clips reales en la Biblioteca' : 'Real clips in the Library');
      await expect(page.getByTestId('CompositionRow')).toHaveAttribute('data-stage', 'Done');
      await expect(page.getByTestId('CompositionState')).toHaveText(es ? 'Terminada' : 'Done');
      await expect(page.getByTestId('CompositionStage')).toHaveCount(4);
      await expect(page.locator('[data-testid="CompositionStage"][data-state="done"]')).toHaveCount(4);
      await expect(page.getByTestId('CompositionCharacter')).toHaveCount(1);
      await expect(page.getByTestId('CompositionCharacter')).toContainText('Mando');
      await expect(page.getByTestId('CompositionCharacter')).toContainText(es ? 'tramos cortables' : 'cuttable runs');
      // The box note says the lines per category the pass uses (3 in this scenario); each character's count has no «of N», and its bar is
      // full once the pass is done.
      await expect(page.getByTestId('CompositionBox')).toContainText(es ? 'hasta 3 por categoría activa' : 'up to 3 per active category');
      await expect(page.getByTestId('CompositionLines')).toHaveText(exact(es ? '\\d+ frases?' : '\\d+ lines?'));
      await expect(page.getByTestId('CompositionLines')).not.toContainText(es ? ' de ' : ' of ');
      await expect(page.getByTestId('CompositionBar')).toHaveAttribute('data-state', 'full');
      await expect(page.getByTestId('ComposingPill')).toHaveCount(0);
      await shot(page, `155A-composition-${language}`);

      // D217: «Volver a componer» asks first; cancelled, nothing changes; confirmed, the row goes back to work and ends done again, and the
      // real clips stay as they were.
      const realPublished = await page.getByTestId('ExtractionPublished').textContent();
      await page.getByTestId('Recompose').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await expect(page.getByTestId('ConfirmDialog')).toContainText(es ? '¿Volver a componer?' : 'Compose again?');
      await expect(page.getByTestId('ConfirmText')).toContainText(es ? 'Los clips reales no se tocan.' : 'Real clips are not touched.');
      // «De quién»: every character by default, or one, each with its own pending lines; the text counts what the choice removes.
      const mandoId = (await page.getByTestId('CompositionCharacter').first().getAttribute('data-voice'))!;
      const choice = page.getByTestId('ConfirmChoice');
      await expect(page.getByTestId('ConfirmDialog')).toContainText(es ? 'De quién' : 'Whose lines');
      await expect(choice).toHaveValue('');
      await expect(choice.locator('option')).toHaveCount(2);
      await expect(choice.locator('option').first()).toHaveText(es ? /^Todos los personajes \(\d+ dudosas?\)$/ : /^Every character \(\d+ doubtful\)$/);
      await expect(choice.locator(`option[value="${mandoId}"]`)).toHaveText(es ? /^Mando \(\d+ dudosas?\)$/ : /^Mando \(\d+ doubtful\)$/);
      const pendingAll = Number(/\d+/.exec((await choice.locator('option').first().textContent())!)![0]);
      const pendingMando = Number(/\d+/.exec((await choice.locator(`option[value="${mandoId}"]`).textContent())!)![0]);
      await choice.selectOption(mandoId);
      await expect(page.getByTestId('ConfirmText')).toContainText(pendingMando === 1 ? (es ? 'la frase compuesta dudosa' : 'The doubtful line')
        : (es ? `Se quitan las ${pendingMando} frases` : `The ${pendingMando} doubtful lines`));
      await choice.selectOption('');
      await expect(page.getByTestId('ConfirmText')).toContainText(pendingAll === 1 ? (es ? 'la frase compuesta dudosa' : 'The doubtful line')
        : (es ? `Se quitan las ${pendingAll} frases` : `The ${pendingAll} doubtful lines`));
      await page.getByTestId('ConfirmCancel').click();
      await expect(page.getByTestId('ConfirmDialog')).toHaveCount(0);
      await expect(page.getByTestId('CompositionRow')).toHaveAttribute('data-stage', 'Done');
      // Every stage the row shows from now on is recorded, so a pass quicker than a check is still seen working.
      await page.evaluate(() => {
        const w = window as unknown as { stages: string[] };
        w.stages = [];
        new MutationObserver(() => {
          const stage = document.querySelector('[data-testid="CompositionRow"]')?.getAttribute('data-stage');
          if (stage && w.stages[w.stages.length - 1] !== stage) w.stages.push(stage);
        }).observe(document.body, { subtree: true, attributes: true, attributeFilter: ['data-stage'], childList: true });
      });
      // Mando's alone: the request names him.
      await page.getByTestId('Recompose').click();
      await page.getByTestId('ConfirmChoice').selectOption(mandoId);
      const recomposeRequest = page.waitForRequest(r => r.url().includes('/composition/recompose'));
      await page.getByTestId('ConfirmAction').click();
      expect(new URL((await recomposeRequest).url()).search).toBe(`?voice=${mandoId}`);
      await expect(page.getByTestId('ConfirmDialog')).toHaveCount(0);
      await expect.poll(() => page.evaluate(() => (window as unknown as { stages: string[] }).stages.some(s => s !== 'Done')), { timeout: 20_000 }).toBe(true);
      await expect(page.getByTestId('CompositionRow')).toHaveAttribute('data-stage', 'Done', { timeout: 30_000 });
      await expect(page.getByTestId('CompositionState')).toHaveText(es ? 'Terminada' : 'Done');
      await expect(page.getByTestId('ExtractionPublished')).toHaveText(realPublished!);
      // Every character (the default) names none. The request is answered here with the extraction as it is, so this check composes nothing.
      const allUrls: string[] = [];
      await page.route('**/api/projects/*/composition/recompose*', async route => {
        allUrls.push(route.request().url());
        const response = await route.fetch({ url: route.request().url().replace(/\/composition\/recompose.*$/, '/extraction'), method: 'GET' });
        await route.fulfill({ response });
      });
      await page.getByTestId('Recompose').click();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('ConfirmDialog')).toHaveCount(0);
      await page.unrouteAll({ behavior: 'wait' });
      expect(allUrls).toHaveLength(1);
      expect(new URL(allUrls[0]!).search).toBe('');
      await expect(page.getByTestId('CompositionRow')).toHaveAttribute('data-stage', 'Done');
      // D219: «Ver el modelo»: what the model was asked for each category, newest first, and what became of every line.
      await page.getByTestId('ShowComposerModel').click();
      const consoleBox = page.getByTestId('ComposerConsole');
      await expect(consoleBox).toContainText(es ? 'Modelo local · frases compuestas' : 'Local model · composed lines');
      await expect(consoleBox.getByTestId('ComposerConsoleEntry').first()).toContainText('Mando · ');
      const used = consoleBox.locator('[data-testid="ComposerConsoleLine"][data-outcome="used"]').first();
      await expect(used).toContainText(es ? 'Usada' : 'Used');
      await expect(used.locator('span').first()).toHaveCSS('font-style', 'normal');
      // D317: the pass writes no lines, so it has no ideas: it says which ones read well.
      await expect(consoleBox.locator('[data-testid="ComposerConsoleLine"][data-outcome="idea"]')).toHaveCount(0);
      await expect(consoleBox.locator('[data-testid="ComposerConsoleLine"][data-outcome="reads"]').first()).toContainText(es ? 'Se lee como una sola frase' : 'Reads as one line');
      // D319: one with no place in the Library is kept for the Compositor, said as the good news it is.
      const kept = consoleBox.locator('[data-testid="ComposerConsoleLine"][data-outcome="inventory"]').first().locator('span').last();
      await expect(kept).toHaveText(es ? 'Añadida al inventario del Compositor' : "Added to the Compositor's inventory");
      await expect(kept).toHaveAttribute('style', /--active/);
      await shot(page, `219-composer-model-${language}`);
      await page.getByTestId('ShowComposerModel').click();
      await expect(consoleBox).toHaveCount(0);

      // Rendering of two stages this scenario's quick pass does not hold long enough to look at, with the Host's answer changed in the
      // browser: composing, every character's bar is indeterminate; paused with lines still to compose, the row says «En pausa».
      let forced: string | null = null;
      let queued = false;
      let rewritten = 0;
      await page.route('**/api/projects/*/extraction', async route => {
        const response = await route.fetch();
        const body = await response.json() as { composition: { stage: string; voiceName: string | null }; secondsWorked: number; items: { stage: string }[] };
        if (forced) { body.composition.stage = forced; body.composition.voiceName = 'Mando'; body.secondsWorked = 1500; rewritten++; }
        if (queued) body.items[0]!.stage = 'Queued';
        await route.fulfill({ response, json: body });
      });
      for (const [stage, bar, state] of [['Montaging', 'working', null], ['Paused', 'empty', es ? 'En pausa · Reanudar sigue componiendo' : 'Paused · Resume goes on composing']] as const) {
        forced = stage;
        await page.reload();
        await page.getByTestId('ProjectTabExtraction').click();
        await expect(page.getByTestId('CompositionRow'), `${rewritten} answers rewritten`).toHaveAttribute('data-stage', stage);
        await expect(page.getByTestId('CompositionBar')).toHaveAttribute('data-state', bar);
        if (state) await expect(page.getByTestId('CompositionState')).toHaveText(state);
        // «Volver a componer» is there too: the lines an earlier Clipper made are replaced without composing beside them first.
        await expect(page.getByTestId('Recompose')).toBeVisible();
        await expect(page.getByTestId('ExtractionComposed')).toHaveText(exact('\\d+'));
        // While the pass still has work, the time left shows, not the total.
        await expect(page.getByTestId('ExtractionTimeLeft')).toBeVisible();
        // With 25 minutes worked so far, the label says so beside the time left.
        await expect(page.locator('.extraction-tile', { has: page.getByTestId('ExtractionTimeLeft') }))
          .toContainText(es ? 'TIEMPO RESTANTE · LLEVAS 25 min' : 'TIME LEFT · 25 min SO FAR');
        await expect(page.getByTestId('ExtractionTotalTime')).toHaveCount(0);
        await expect(page.locator('.extraction-tile')).toHaveCount(5);
      }
      forced = null;
      // A file still to extract (a re-extraction): the row waits in line as the files do, without «Volver a componer»; «Ver el modelo» stays.
      queued = true;
      await page.reload();
      await page.getByTestId('ProjectTabExtraction').click();
      await expect(page.getByTestId('CompositionRow')).toHaveAttribute('data-stage', 'Done');
      await expect(page.getByTestId('CompositionState')).toHaveText(es ? 'En cola' : 'Queued');
      await expect(page.getByTestId('Recompose')).toHaveCount(0);
      await expect(page.getByTestId('ShowComposerModel')).toBeVisible();
      queued = false;
      await page.unrouteAll({ behavior: 'wait' });
      await page.reload();
      await page.getByTestId('ProjectTabExtraction').click();
      await expect(page.getByTestId('CompositionRow')).toHaveAttribute('data-stage', 'Done');
      // Every file done again: as before.
      await expect(page.getByTestId('CompositionState')).toHaveText(es ? 'Terminada' : 'Done');
      await expect(page.getByTestId('Recompose')).toBeVisible();

      // 156 A: the «Compuestas» filter after «Rechazados»; every row carries the mark.
      await page.getByTestId('ProjectTabLibrary').click();
      const composedTab = page.getByTestId('LibraryComposed');
      await expect(composedTab).toContainText(es ? 'Compuestas' : 'Composed');
      await composedTab.click();
      // The Library may still be taking the last lines of «Volver a componer» in: the filter's count and its rows settle together.
      await expect.poll(async () => (await page.getByTestId('ClipRow').count()) === (await count(composedTab))).toBe(true);
      const composed = await count(composedTab);
      // After «Volver a componer» the removed lines are never proposed again (D218), so the fake model has few new ones.
      expect(composed).toBeGreaterThan(0);
      await expect(page.getByTestId('ClipRow')).toHaveCount(composed);
      await expect(page.getByTestId('ClipComposedMark')).toHaveCount(composed);
      // ▶ on a row that is not the chosen one chooses it: the detail shows that line, and its waveform's playhead moves while it plays.
      expect(composed).toBeGreaterThan(1);
      await expect(page.locator('[data-testid="ClipRow"][aria-selected="true"]')).toHaveCount(1);
      const targetId = (await page.locator('[data-testid="ClipRow"][aria-selected="false"]').first().getAttribute('data-clip'))!;
      const target = page.locator(`[data-testid="ClipRow"][data-clip="${targetId}"]`);
      const targetTitle = ((await target.locator('.clip-title').textContent()) ?? '').trim();
      await target.getByTestId('ClipPlay').click();
      await expect(target).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('ClipEditor')).toHaveAttribute('data-clip', targetId);
      await expect(page.getByTestId('ClipDetailTitle')).toHaveText(targetTitle);
      await expect(page.getByTestId('ClipDetailPlay')).toHaveClass(/on/);
      await expect.poll(async () => Number(await page.getByTestId('ComposedWave').getAttribute('data-position')), { timeout: 10_000 }).toBeGreaterThan(0);
      const startedAt = Number(await page.getByTestId('ComposedWave').getAttribute('data-position'));
      await expect.poll(async () => Number(await page.getByTestId('ComposedWave').getAttribute('data-position')), { timeout: 10_000 })
        .toBeGreaterThan(startedAt);
      await expect(page.getByTestId('ComposedPlayhead')).toBeVisible();
      if (await page.getByTestId('ClipDetailPlay').getAttribute('class').then(c => c?.includes('on'))) await page.getByTestId('ClipDetailPlay').click();
      await expect(page.getByTestId('ComposedWave')).toHaveAttribute('data-position', '-1');

      // 159 B: the typed line has no category: «—», its reason, «Categoría» with its hint, and «Aprobar y siguiente» waits.
      const typed = await clipRow(page, TypedLine);
      await expect(typed).toContainText('—');
      await expect(typed).toContainText(es ? 'Compuesta: elige su categoría al publicarla' : 'Composed: choose its category when publishing it');
      await typed.locator('.clip-title').click();
      await expect(page.getByTestId('ClipEditor')).toHaveAttribute('data-composed', 'true');
      await expect(page.getByTestId('ComposedPieces')).toHaveText(es ? 'Frase compuesta · 3 piezas' : 'Composed line · 3 pieces');
      await expect(page.getByTestId('ClipDetailMeta')).toContainText(es ? 'sin categoría' : 'no category');
      await expect(page.getByTestId('ClipDetailMeta')).toContainText(es ? 'escrita en el Compositor' : 'written in the Compositor');
      await expect(page.getByTestId('PieceRow')).toHaveCount(3);
      await expect(page.getByTestId('ComposedWave')).toHaveAttribute('data-joins', '2');
      await expect(page.getByTestId('ComposedWave')).not.toHaveAttribute('data-peaks', '0');
      await expect(page.getByTestId('ComposedNever')).toContainText(es ? 'Mando nunca dijo esta frase entera' : 'Mando never said this whole line');
      await expect(page.getByTestId('EditorUndo')).toHaveCount(0);
      await expect(page.getByTestId('EditorWaveform')).toHaveCount(0);
      await expect(page.getByTestId('ComposedCategory')).toBeVisible();
      await expect(page.getByTestId('ComposedCategoryHint')).toContainText(es ? 'Llegó del Compositor sin categoría' : 'It came from the Compositor without a category');
      await expect(page.getByTestId('EditorMain')).toHaveText(es ? 'Aprobar y siguiente' : 'Approve and next');
      await expect(page.getByTestId('EditorMain')).toBeDisabled();
      await expect(page.getByTestId('EditorAdjust')).toHaveText(es ? 'Ajustar en el Compositor' : 'Adjust in the Compositor');
      // «thanks» was said twice between pauses: two takes; «‹ ›» montages the clip again with the other one.
      const first = page.getByTestId('PieceRow').first();
      await expect(first).toContainText(es ? '«Thanks»' : '“Thanks”');
      await expect(first.getByTestId('PieceSource')).toContainText('S01E01');
      await expect(first.getByTestId('PieceTake')).toHaveText(es ? 'toma 1 de 2' : 'take 1 of 2');
      // Takes come cleanest first, each with how clean it is; «Recambios» is the Compositor's, not the Library's.
      await expect(first.getByTestId('PieceClean')).toContainText(es ? 'Limpieza' : 'Clean');
      await expect(page.getByTestId('PieceReplacements')).toHaveCount(0);
      await shot(page, `159B-no-category-${language}`);
      await first.getByTestId('PieceNextTake').click();
      await expect(page.getByTestId('PieceRow').first().getByTestId('PieceTake')).toHaveText(es ? 'toma 2 de 2' : 'take 2 of 2');
      await expect(page.getByTestId('ClipDetailTitle')).toContainText(TypedLine);
      // ▶ of a piece plays it alone: one piece reference.
      const audio = page.waitForRequest(r => r.url().includes('/composer/audio'));
      await page.getByTestId('PieceRow').nth(2).getByTestId('PiecePlay').click();
      expect(((await audio).postDataJSON() as { pieces: unknown[] }).pieces).toHaveLength(1);
      await expect(page.getByTestId('PieceRow').nth(2).getByTestId('PiecePlay')).toHaveClass(/on/);
      await page.getByTestId('PieceRow').nth(2).getByTestId('PiecePlay').click();
      await expect(page.getByTestId('PieceRow').nth(2).getByTestId('PiecePlay')).not.toHaveClass(/on/);
      // 162 C: «Bordes»: the piece's file with its edges to drag. «Clip» shows the take; «Con contexto» 0.5 s around it.
      const piecesCalls: { pieces: { itemId: string; startMs: number; endMs: number }[] }[] = [];
      page.on('request', r => { if (r.url().includes('/pieces')) piecesCalls.push(r.postDataJSON()); });
      // After a montage the clip comes back under a new id with «Bordes» still open as it was.
      const openEdges = async () => {
        await expect(page.getByTestId('EditorSaving')).toHaveCount(0);
        await expect(page.getByTestId('PieceRow').nth(1).getByTestId('PieceEdges')).toHaveAttribute('aria-expanded', 'true');
        await expect(page.getByTestId('PieceEdgePanel')).toBeVisible();
      };
      await page.getByTestId('PieceRow').nth(1).getByTestId('PieceEdges').click();
      await openEdges();
      const panel = page.getByTestId('PieceEdgePanel');
      const start = await attribute(page.getByTestId('PieceEdgeStart'), 'data-ms');
      const end = await attribute(page.getByTestId('PieceEdgeEnd'), 'data-ms');
      await expect(panel).toContainText(es ? 'Arrastra los bordes azules' : 'Drag the blue edges');
      await expect(page.getByTestId('PieceEdgesClipView')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('PieceEdgesView')).toHaveAttribute('data-view-start', String(start));
      await expect(page.getByTestId('PieceEdgesView')).toHaveAttribute('data-view-end', String(end));
      await expect(page.getByTestId('PieceEdgesReset')).toBeDisabled();
      await expect(page.getByTestId('PieceEdgesListen')).toHaveText(es ? 'Escuchar' : 'Listen');
      await page.getByTestId('PieceEdgesContextView').click();
      await expect(page.getByTestId('PieceEdgesView')).toHaveAttribute('data-view-start', String(Math.max(0, start - 500)));
      await expect(page.getByTestId('PieceEdgesView')).toHaveAttribute('data-view-end', String(end + 500));
      await expect(page.getByTestId('PieceEdgesWaveform')).toHaveAttribute('data-duration', String(end + 500 - Math.max(0, start - 500)));
      await expect(page.getByTestId('PieceEdgesWaveform')).not.toHaveAttribute('data-peaks', '0');
      await page.getByTestId('PieceEdgesReset').scrollIntoViewIfNeeded();
      await shot(page, `162C-edges-${language}`);
      // The end dragged 30 px to the right grows by what 30 px are worth; nothing is montaged until the pointer lets go, and then once,
      // which keeps the clip chosen under its new id.
      const moved = await dragEdge(page, 'end', 30, false);
      const grown = await attribute(page.getByTestId('PieceEdgeEnd'), 'data-ms');
      expect(grown - end).toBeGreaterThan(25 * moved.perPixel);
      expect(Math.abs(grown - moved.expected), `grown ${grown}, expected ${moved.expected}`).toBeLessThanOrEqual(moved.perPixel + 1);
      expect(piecesCalls).toHaveLength(0);
      await page.mouse.up();
      await expect.poll(() => piecesCalls.length).toBe(1);
      expect(piecesCalls[0]!.pieces).toHaveLength(3);
      expect(piecesCalls[0]!.pieces[1]!.startMs).toBe(start);
      expect(piecesCalls[0]!.pieces[1]!.endMs).toBe(grown);
      await expect(page.getByTestId('ClipDetailTitle')).toContainText(TypedLine);
      await openEdges();
      await expect(page.getByTestId('PieceEdgesContextView')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('PieceEdgeEnd')).toHaveAttribute('data-ms', String(grown));
      await expect(page.getByTestId('PieceEdgesReset')).toBeEnabled();
      // «Clip» now reaches the dragged end, with the take's own end as its mark.
      await page.getByTestId('PieceEdgesClipView').click();
      await expect(page.getByTestId('PieceEdgesView')).toHaveAttribute('data-view-start', String(start));
      await expect(page.getByTestId('PieceEdgesView')).toHaveAttribute('data-view-end', String(grown));
      // Far past the end it stops 0.5 s after the take's own end; «Restablecer» takes it back to the take's own edges, in one montage.
      const reset = async (calls: number) => {
        await openEdges();
        await page.getByTestId('PieceEdgesReset').click();
        await expect.poll(() => piecesCalls.length).toBe(calls);
        expect(piecesCalls[calls - 1]!.pieces[1]!.startMs).toBe(start);
        expect(piecesCalls[calls - 1]!.pieces[1]!.endMs).toBe(end);
        await openEdges();
        await expect(page.getByTestId('PieceEdgeStart')).toHaveAttribute('data-ms', String(start));
        await expect(page.getByTestId('PieceEdgeEnd')).toHaveAttribute('data-ms', String(end));
        await expect(page.getByTestId('PieceEdgesReset')).toBeDisabled();
      };
      await page.getByTestId('PieceEdgesContextView').click();
      await dragEdge(page, 'end', Infinity);
      await expect.poll(() => piecesCalls.length).toBe(2);
      expect(piecesCalls[1]!.pieces[1]!.startMs).toBe(start);
      expect(piecesCalls[1]!.pieces[1]!.endMs).toBe(end + 500);
      await openEdges();
      await expect(page.getByTestId('PieceEdgeEnd')).toHaveAttribute('data-ms', String(end + 500));
      await reset(3);
      // Far before the start it stops 0.5 s before the take's own start, and that line is montaged once, still the same line.
      await dragEdge(page, 'start', -Infinity);
      await expect.poll(() => piecesCalls.length).toBe(4);
      expect(piecesCalls[3]!.pieces[1]!.startMs).toBe(Math.max(0, start - 500));
      expect(piecesCalls[3]!.pieces[1]!.endMs).toBe(end);
      await openEdges();
      await expect(page.getByTestId('PieceEdgeStart')).toHaveAttribute('data-ms', String(Math.max(0, start - 500)));
      await expect(page.getByTestId('PieceEdgeEnd')).toHaveAttribute('data-ms', String(end));
      await expect(page.getByTestId('EditorSaveError')).toHaveCount(0);
      await expect(page.getByTestId('EditorError')).toHaveCount(0);
      await expect(page.getByTestId('ClipDetailTitle')).toContainText(TypedLine);
      expect(piecesCalls).toHaveLength(4);
      await reset(5);
      await expect(page.getByTestId('ClipDetailTitle')).toContainText(TypedLine);
      await expect(page.getByTestId('PieceRow').nth(1).getByTestId('PieceTake')).toHaveText(es ? 'toma 1 de 2' : 'take 1 of 2');
      // Choosing a category lets it be approved with it.
      const published = await count(page.getByTestId('LibraryPublished'));
      await page.getByTestId('ComposedCategory').selectOption('thanks');
      await expect(page.getByTestId('ComposedCategoryHint')).toHaveCount(0);
      await expect(page.getByTestId('EditorMain')).toBeEnabled();
      await page.getByTestId('EditorMain').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clip aprobado.' : 'Clip approved.');
      await expect(page.getByTestId('LibraryPublished')).toHaveText((es ? 'Publicados ' : 'Published ') + (published + 1));
      await expect(page.getByTestId('LibraryComposed')).toHaveText((es ? 'Compuestas ' : 'Composed ') + composed);
      // Published, its takes no longer change: that would unpublish it.
      const approved = await clipRow(page, TypedLine);
      await approved.locator('.clip-title').click();
      await expect(page.getByTestId('ClipDetailState')).toHaveText(es ? '✓ Publicado' : '✓ Published');
      await expect(page.getByTestId('PieceRow').first().getByTestId('PieceNextTake')).toBeDisabled();
      await expect(page.getByTestId('PieceRow').first().getByTestId('PiecePreviousTake')).toBeDisabled();

      // A line of the pass: its reason and «propuesta por»; rejected, it leaves «Compuestas» and is recovered from «Rechazados».
      await page.getByTestId('LibraryPending').click();
      const pass = page.locator('[data-testid="ClipRow"]', { has: page.getByTestId('ClipComposedMark') }).first();
      await expect(pass).toContainText(es ? 'Compuesta: escúchala antes de publicarla' : 'Composed: listen to it before publishing it');
      const passId = (await pass.getAttribute('data-clip'))!;
      await pass.locator('.clip-title').click();
      await expect(page.getByTestId('ClipDetailMeta')).toContainText(es ? 'propuesta por' : 'proposed by');
      await expect(page.getByTestId('ComposedCategory')).toHaveCount(0);
      // D317: its two parts are of one scene: the second says how it is joined, and neither has other takes or edges to drag.
      await expect(page.getByTestId('PieceRow')).toHaveCount(2);
      await expect(page.getByTestId('PieceJoin')).toHaveCount(1);
      await expect(page.getByTestId('PieceJoin')).toHaveText(es ? /^unida (con una pausa|dentro de «.+»)$/ : /^joined (with a pause|inside «.+»)$/);
      await expect(page.getByTestId('PieceNextTake')).toHaveCount(0);
      await expect(page.getByTestId('PieceEdges')).toHaveCount(0);
      await page.getByTestId('EditorReject').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clip rechazado.' : 'Clip rejected.');
      await expect(page.getByTestId('LibraryNoticeUndo')).toHaveCount(0);
      await expect(page.getByTestId('LibraryComposed')).toHaveText((es ? 'Compuestas ' : 'Composed ') + (composed - 1));
      await page.getByTestId('LibraryRejected').click();
      const rejected = page.locator(`[data-testid="ClipRow"][data-clip="${passId}"]`);
      await expect(rejected.getByTestId('ClipComposedMark')).toBeVisible();
      await rejected.locator('.clip-title').click();
      await expect(page.getByTestId('EditorMain')).toHaveText(es ? 'Recuperar' : 'Recover');
      await page.getByTestId('EditorMain').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clip recuperado: vuelve a estar dudoso.' : 'Clip recovered: it is doubtful again.');
      await expect(page.getByTestId('LibraryComposed')).toHaveText((es ? 'Compuestas ' : 'Composed ') + composed);
      await page.getByTestId('LibraryComposed').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(composed);
      await shot(page, `156A-composed-${language}`);

      // 156 B turned by 167 A (D228): «Cobertura» has a row per active category and a column per character with clips (Mando's; Cara Dune
      // has none), «R +C» in each cell, and never scrolls sideways.
      await page.getByTestId('LibraryViewCoverage').click();
      await expect(page.getByTestId('LibraryCoverage')).toBeVisible();
      await expect(page.locator('.coverage-head')).toContainText(es ? 'Categoría' : 'Category');
      await expect(page.getByTestId('CoverageCharacter')).toHaveCount(1);
      await expect(page.getByTestId('CoverageCharacter')).toHaveText('Mando');
      const mandoVoice = (await page.getByTestId('CoverageCharacter').getAttribute('data-voice'))!;
      await expect(page.getByTestId('CoverageRow')).toHaveCount(3);
      for (const category of ['follow', 'thanks', 'insult'])
        await expect(page.locator(`[data-testid="CoverageRow"][data-category="${category}"]`)).toContainText(category);
      await expect(page.getByTestId('CoverageCell')).toHaveCount(3);
      await expect(page.locator(`[data-testid="CoverageCell"][data-voice="${mandoVoice}"]`)).toHaveCount(3);
      const scroller = page.locator('.coverage-scroll');
      expect(await scroller.evaluate(e => e.scrollWidth <= e.clientWidth)).toBe(true);
      for (const cell of await page.getByTestId('CoverageCell').all()) {
        const real = Number(await cell.getAttribute('data-real'));
        const doubtful = Number(await cell.getAttribute('data-doubtful'));
        const pending = Number(await cell.getAttribute('data-composed'));
        // D240: «R +D +C», the doubtful real clips in amber and the doubtful composed lines in violet.
        await expect(cell).toHaveText(real === 0 && doubtful === 0 && pending === 0 ? '—'
          : `${real}` + (doubtful > 0 ? ` +${doubtful}` : '') + (pending > 0 ? ` +${pending}` : ''));
      }
      const thanks = page.locator('[data-testid="CoverageCell"][data-category="thanks"]');
      // R: «Thanks for the help friend», «Thanks again friend» and the composed line approved above are published; C: the pass's pending lines.
      await expect(thanks).toHaveAttribute('data-real', '3');
      const waiting = Number(await thanks.getAttribute('data-composed'));
      const doubtful = Number(await thanks.getAttribute('data-doubtful'));
      expect(waiting).toBeGreaterThan(0);
      await thanks.click();
      await expect(page.getByTestId('CoverageCellTitle')).toHaveText('Mando · thanks');
      await expect(page.getByTestId('CoverageCellCounts')).toHaveText(es ? `3 reales · ${doubtful} dudosos · ${waiting} compuestas` : `3 real · ${doubtful} doubtful · ${waiting} composed`);
      await expect(page.getByTestId('CoverageClip')).toHaveCount(3 + doubtful + waiting);
      // The rows answer the keyboard.
      await page.getByTestId('CoverageClip').first().focus();
      await page.keyboard.press('Enter');
      await expect(page.getByTestId('CoverageClip').first()).toHaveClass(/on/);
      await page.locator('[data-testid="CoverageClip"][data-state="Pending"][data-composed="true"]').first().focus();
      await page.keyboard.press(' ');
      await expect(page.locator('[data-testid="CoverageClip"].on')).toHaveAttribute('data-state', 'Pending');
      await expect(page.getByTestId('CoverageWave')).toBeVisible();
      await expect(page.getByTestId('CoverageApprove')).toHaveText(es ? 'Aprobar' : 'Approve');
      await shot(page, `156B-coverage-${language}`);
      await page.getByTestId('CoverageClip').first().getByTestId('CoverageClipPlay').click();
      await expect(page.getByTestId('CoverageClip').first().getByTestId('CoverageClipPlay')).toHaveClass(/on/);
      await page.getByTestId('CoverageApprove').click();
      await expect(page.getByTestId('LibraryNotice')).toContainText(es ? 'Clip aprobado.' : 'Clip approved.');
      await expect(thanks).toHaveAttribute('data-composed', String(waiting - 1));
      await expect(thanks).toHaveAttribute('data-real', '4');
      await page.getByTestId('LibraryViewClips').click();
      await expect(page.getByTestId('LibraryTable')).toBeVisible();
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`composer (${language}): the grounded composer's stages in the live console and the part its review says fails (D232)`, async ({ page }) => {
    const clipper = await startClipper('composer', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page);
      await page.getByTestId('ProjectTabComposer').click();
      await page.getByTestId('ComposerRequest').fill(es ? 'Un chiste' : 'A joke');
      const stages = [
        ['preparing', es ? '● Preparando el material de Mando…' : "● Preparing Mando's material…"],
        ['ideas', es ? '● Escribiendo las ideas · ronda 2' : '● Writing the ideas · round 2'],
        ['lines', es ? '● Montando las frases · ronda 2' : '● Building the lines · round 2'],
      ] as const;
      for (const [stage, text] of stages) {
        await holdCompose(clipper, stage);
        await page.getByTestId('ComposerPropose').click();
        await expect(page.getByTestId('ComposerLiveStage')).toHaveText(text, { timeout: 15_000 });
        // The review names the part that fails, in the interface's language; a line that fails nothing shows only its score and reason.
        const low = page.getByTestId('ComposerLiveRow').filter({ hasText: 'stay down womp rat friend' });
        await expect(low).toHaveText(es ? '«stay down womp rat friend» → revisión 4/10 · falla el giro · «a natural line for him»'
          : '«stay down womp rat friend» → review 4/10 · the turn fails · «a natural line for him»');
        await expect(page.getByTestId('ComposerLiveRow').filter({ hasText: 'follow me now thanks for the help friend' }))
          .toHaveText(es ? '«follow me now thanks for the help friend» → revisión 8/10 · «a natural line for him»' : '«follow me now thanks for the help friend» → review 8/10 · «a natural line for him»');
        if (stage === 'ideas') await shot(page, `D232-composer-grounded-${language}`);
        clipper.process.stdin!.write('release-compose\n');
        await expect(page.getByTestId('ComposerLive')).toHaveCount(0, { timeout: 15_000 });
      }
    } finally {
      await clipper.stop();
    }
  });

  test(`composer (${language}): the inventory as 169 A, «Frases» and «Palabras» with ▶ and +, the fluent words' switch, and «Usar» on a missing word (D233)`, async ({ page }) => {
    const clipper = await startClipper('composer', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page);
      await page.getByTestId('ProjectTabComposer').click();
      const inventory = page.getByTestId('ComposerInventory');
      await expect(page.getByTestId('ComposerInventorySummary')).toHaveText(es ? /^Solo lo que se puede montar: \d+ frases enteras, \d+ tramos, \d+ unidas$/ : /^Only what can be montaged: \d+ whole lines, \d+ runs, \d+ joined$/);
      // «Frases» first: one row per run the montage can cut, shortest first; the fluent line is one run as a whole, its words are not.
      const phrasesTab = page.getByTestId('ComposerInventoryPhrases');
      await expect(phrasesTab).toHaveAttribute('aria-checked', 'true');
      await expect(phrasesTab).toHaveText(es ? /^Frases \d+$/ : /^Lines \d+$/);
      const runs = page.getByTestId('ComposerRun');
      await expect(runs).toHaveCount(await count(phrasesTab));
      await expect(page.getByTestId('ComposerInventorySearch')).toHaveAttribute('placeholder', es ? 'Buscar en las frases' : 'Search the lines');
      const lengths = async () => (await runs.evaluateAll(rows => rows.map(r => Number(r.getAttribute('data-ms')))));
      const shortest = await lengths();
      expect(shortest).toEqual([...shortest].sort((a, b) => a - b));
      await expect(page.getByTestId('ComposerInventorySort')).toContainText(es ? 'Ordenar: más cortas primero · más largas · A–Z · unidas primero' : 'Sort: shortest first · longest · A–Z · joined first');
      await page.locator('[data-testid="ComposerInventorySortOption"][data-sort="longest"]').click();
      const longest = await lengths();
      expect(longest).toEqual([...shortest].sort((a, b) => b - a));
      await page.locator('[data-testid="ComposerInventorySortOption"][data-sort="az"]').click();
      await expect(page.locator('[data-testid="ComposerInventorySortOption"][data-sort="az"]')).toHaveClass(/on/);
      await page.locator('[data-testid="ComposerInventorySortOption"][data-sort="shortest"]').click();
      await expect(runs.filter({ hasText: /^.Talking all at once/ })).toHaveCount(1);
      await expect(page.locator('[data-testid="ComposerRun"][data-key="talking"]')).toHaveCount(0);
      await expect(page.getByTestId('ComposerShowFluent')).not.toBeChecked();
      await expect(inventory.locator('.toggle-row')).toHaveText(es ? 'Mostrar también las 4 palabras que solo dijo en habla seguida' : 'Also show the 4 words it said only in fluent speech');
      await shot(page, `169A-inventory-${language}`);
      // The search keeps the rows with every word searched; ▶ plays a run; + opens «Escribir la frase» with the run in the line.
      await page.getByTestId('ComposerInventorySearch').fill('talking');
      const talking = page.locator('[data-testid="ComposerRun"]:not([data-join])');
      await expect(talking).toHaveCount(1);
      await expect(runs.filter({ hasNotText: /talking/i })).toHaveCount(0);
      await talking.getByTestId('ComposerRunPlay').click();
      await expect(talking.getByTestId('ComposerRunPlay')).toHaveClass(/on/);
      await talking.getByTestId('ComposerRunPlay').click();
      await expect(talking.getByTestId('ComposerRunPlay')).not.toHaveClass(/on/);
      await talking.getByTestId('ComposerRunInsert').click();
      await expect(page.getByTestId('ComposerEditor')).toHaveAttribute('data-kind', 'write');
      const line = page.getByTestId('ComposerEditorLine');
      await expect(line).toHaveValue(/^Talking all at once\.?$/);
      await page.getByTestId('ComposerInventorySearch').fill('zzz');
      await expect(page.getByTestId('ComposerInventoryNoMatch')).toHaveText(es ? 'Nada coincide con la búsqueda.' : 'Nothing matches the search.');
      await page.getByTestId('ComposerInventorySearch').fill('');

      // «Palabras»: only the words cut between pauses, a click puts one at the caret; the switch also shows the fluent ones, dim and not
      // insertable.
      await page.getByTestId('ComposerInventoryWords').click();
      await expect(page.getByTestId('ComposerInventoryWords')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('ComposerInventorySearch')).toHaveAttribute('placeholder', es ? 'Buscar en las palabras' : 'Search the words');
      const words = page.getByTestId('ComposerWord');
      await expect(words).toHaveCount(await count(page.getByTestId('ComposerInventoryWords')));
      await expect(page.locator('[data-testid="ComposerWord"][data-cuttable="false"]')).toHaveCount(0);
      // D242 (171 A with colours): the words by kind, as the fixture's model tags them, each section and word in its kind's colour.
      const verbs = page.locator('[data-testid="ComposerKindGroup"][data-kind="verb"]');
      await expect(verbs.getByTestId('ComposerKindTitle')).toHaveText(es ? 'Verbos' : 'Verbs', { timeout: 15_000 });
      await expect(verbs.locator('[data-testid="ComposerWord"]', { hasText: /^follow$/ })).toHaveClass(/kind-verb/);
      await expect(page.locator('[data-testid="ComposerKindGroup"][data-kind="noun"]').locator('[data-testid="ComposerWord"]', { hasText: /^friend$/ })).toHaveCount(1);
      await expect(page.locator('[data-testid="ComposerKindGroup"]').first()).toHaveAttribute('data-kind', 'noun');
      await expect(page.getByTestId('ComposerKindsNote')).toHaveCount(0);
      await shot(page, `171A-words-by-kind-${language}`);
      await page.locator('[data-testid="ComposerWord"]', { hasText: /^thanks$/ }).click();
      await expect(line).toHaveValue(/^Talking all at once\.? thanks$/);
      await line.press('Home');
      await page.locator('[data-testid="ComposerWord"]', { hasText: /^follow$/ }).click();
      await expect(line).toHaveValue(/^follow Talking all at once\.? thanks$/);
      await inventory.locator('.toggle-row').click();
      await expect(page.getByTestId('ComposerShowFluent')).toBeChecked();
      const fluent = page.locator('[data-testid="ComposerWord"][data-cuttable="false"]');
      await expect(fluent).toHaveCount(4);
      await expect(fluent.filter({ hasText: /^talking$/ })).toBeDisabled();
      await expect(page.locator('[data-testid="ComposerKindGroup"]').last()).toHaveAttribute('data-kind', 'fluent');
      await shot(page, `169A-words-${language}`);

      // A word said only in fluent speech: its row offers the runs that hold it, each with ▶ and «Usar», which puts the run in place of the
      // line's words it says and montages again.
      await line.fill('talking thanks');
      await page.getByTestId('ComposerMontage').click();
      const missing = page.getByTestId('MissingWord');
      await expect(missing).toHaveCount(1);
      await expect(missing.getByTestId('MissingSwapsHelp')).toHaveText(es ? 'Sí la dijo dentro de estos tramos. «Usar» cambia «talking» por el tramo entero:'
        : 'It did say it inside these runs. «Use» swaps «talking» for the whole run:');
      const swap = missing.getByTestId('MissingSwap');
      await expect(swap).toHaveCount(1);
      await expect(swap).toHaveAttribute('data-key', 'talking all at once');
      await swap.getByTestId('MissingSwapPlay').click();
      await expect(swap.getByTestId('MissingSwapPlay')).toHaveClass(/on/);
      await shot(page, `169A-swap-${language}`);
      await swap.getByTestId('MissingSwapUse').click();
      await expect(line).toHaveValue(/^Talking all at once\.? thanks$/);
      await expect(page.getByTestId('MissingWord')).toHaveCount(0);
      await expect(page.getByTestId('PieceRow')).toHaveCount(2);
      await expect(page.getByTestId('ComposerSave')).toBeEnabled();
      // No run holds «cookies»: the row keeps its help.
      await line.fill('thanks cookies');
      await page.getByTestId('ComposerMontage').click();
      await expect(page.getByTestId('MissingWord')).toContainText(es ? 'Cámbiala por otra palabra' : 'Change it for another word');
      await expect(page.getByTestId('MissingSwap')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`composer (${language}): the lines joined inside a scene are rows of the inventory, marked, with ▶ and +, and go into a line as one piece (D319)`, async ({ page }) => {
    const clipper = await startClipper('composer', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page);
      await page.getByTestId('ProjectTabComposer').click();
      const runs = page.getByTestId('ComposerRun');
      const joined = page.locator('[data-testid="ComposerRun"][data-join]');
      const summary = await page.getByTestId('ComposerInventorySummary').innerText();
      const [, , total] = summary.match(/\d+/g)!.map(Number);
      await expect(joined).toHaveCount(total!);
      await expect(page.getByTestId('ComposerRunJoin')).toHaveCount(total!);
      // «unidas primero» puts them before the loose runs; the search finds them by their words.
      await page.locator('[data-testid="ComposerInventorySortOption"][data-sort="joined"]').click();
      await expect(runs.nth(total! - 1)).toHaveAttribute('data-join', /^(pause|word)( (pause|word))*$/);
      await expect(runs.nth(total!)).not.toHaveAttribute('data-join', /.+/);
      const pause = page.locator('[data-testid="ComposerRun"][data-join="pause"]').first();
      await expect(pause.getByTestId('ComposerRunJoin')).toHaveText(es ? 'unida con una pausa' : 'joined with a pause');
      const word = page.locator('[data-testid="ComposerRun"][data-join="word"]').first();
      await expect(word.getByTestId('ComposerRunJoin')).toHaveText(es ? /^unida dentro de «\S+»$/ : /^joined inside «\S+»$/);
      await shot(page, `D319-inventory-${language}`);
      await word.getByTestId('ComposerRunPlay').click();
      await expect(word.getByTestId('ComposerRunPlay')).toHaveClass(/on/);
      await word.getByTestId('ComposerRunPlay').click();
      // One of three parts says its two joins (D320), and plays whole too.
      const three = page.locator('[data-testid="ComposerRun"][data-join="word pause"]').first();
      await expect(three.getByTestId('ComposerRunJoin')).toHaveText(es ? /^unida dentro de «\S+» · unida con una pausa$/ : /^joined inside «\S+» · joined with a pause$/);
      await three.getByTestId('ComposerRunPlay').click();
      await expect(three.getByTestId('ComposerRunPlay')).toHaveClass(/on/);
      await three.getByTestId('ComposerRunPlay').click();

      // + writes it in the line; montaged with a loose word, its two parts have no other takes nor edges, and the word does.
      const says = (await word.getAttribute('data-key'))!;
      await word.getByTestId('ComposerRunInsert').click();
      const line = page.getByTestId('ComposerEditorLine');
      await line.press('End');
      await line.pressSequentially(' thanks');
      await page.getByTestId('ComposerMontage').click();
      const pieces = page.getByTestId('PieceRow');
      await expect(pieces).toHaveCount(3);
      await expect(page.getByTestId('MissingWord')).toHaveCount(0);
      await expect(pieces.nth(1).getByTestId('PieceJoin')).toHaveAttribute('data-join', 'word');
      for (const i of [0, 1]) {
        await expect(pieces.nth(i).getByTestId('PieceEdges')).toHaveCount(0);
        await expect(pieces.nth(i).getByTestId('PieceReplacements')).toHaveCount(0);
      }
      await expect(pieces.nth(2).getByTestId('PieceEdges')).toHaveCount(1);
      await shot(page, `D319-line-${language}`);
      expect(says.split(' ').length).toBeGreaterThan(3);
      await page.getByTestId('ComposerSave').click();
      await expect(page.getByTestId('ComposerEditorSaved')).toBeVisible({ timeout: 15_000 });
    } finally {
      await clipper.stop();
    }
  });

  test(`composer (${language}): while «Proponer» works, the project banner is the request's, with Pausar, Reanudar and Cancelar as an extraction's`, async ({ page }) => {
    const clipper = await startClipper('composer', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page);
      await page.getByTestId('ProjectTabComposer').click();
      await expect(page.getByTestId('ComposerRequestPill')).toHaveCount(0);
      await page.getByTestId('ComposerRequest').fill(es ? 'Un chiste' : 'A joke');
      await holdCompose(clipper);
      await page.getByTestId('ComposerPropose').click();
      const pill = page.getByTestId('ComposerRequestPill');
      await expect(pill).toHaveText(es ? 'Componiendo · ronda 2 de 3' : 'Composing · round 2 of 3', { timeout: 15_000 });
      // The extraction's pill and buttons and «Renombrar» give their place to the request's.
      await expect(page.getByTestId('ExtractionPill')).toHaveCount(0);
      await expect(page.getByTestId('RenameProject')).toHaveCount(0);
      await expect(page.getByTestId('ResumeComposerRequest')).toHaveCount(0);
      await page.getByTestId('PauseComposerRequest').click();
      await expect(pill).toHaveText(es ? 'Composición en pausa · ronda 2 de 3' : 'Composing paused · round 2 of 3');
      await expect(pill).toHaveClass(/warn/);
      await expect(page.getByTestId('ComposerLiveStage')).toHaveText(es ? '● En pausa · el modelo local no está trabajando' : '● Paused · the local model is not working');
      await expect(page.getByTestId('PauseComposerRequest')).toHaveCount(0);
      await shot(page, `composer-banner-paused-${language}`);
      await page.getByTestId('ResumeComposerRequest').click();
      await expect(pill).toHaveText(es ? 'Componiendo · ronda 2 de 3' : 'Composing · round 2 of 3');
      // «Cancelar»: the request ends without lines, and the banner is the extraction's again.
      await page.getByTestId('CancelComposerRequest').click();
      await expect(page.getByTestId('ComposerProposing')).toHaveCount(0, { timeout: 15_000 });
      await expect(pill).toHaveCount(0);
      await expect(page.getByTestId('Proposal')).toHaveCount(0);
      await expect(page.getByTestId('ComposerPropose')).toBeEnabled();
      clipper.process.stdin!.write('release-compose\n');
    } finally {
      await clipper.stop();
    }
  });

  test(`composer (${language}): the Compositor's inventory, proposals, «Más», the editor, «A la Biblioteca»; the settings row with the notice once; the project override`, async ({ page }) => {
    const clipper = await startClipper('composer', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page);
      const badge = await count(page.getByTestId('LibraryBadge'));

      // 157 C as 169 A (D233): Mando's inventory, only what can be montaged; its words cut between pauses with a count on hover, the search.
      await page.getByTestId('ProjectTabComposer').click();
      await expect(page.getByTestId('ComposerInventoryTitle')).toHaveText(es ? 'Inventario de Mando' : "Mando's inventory");
      await expect(page.getByTestId('ComposerInventorySummary')).toContainText(es ? 'tramos' : 'runs');
      await page.getByTestId('ComposerInventoryWords').click();
      await expect(page.locator('[data-testid="ComposerWord"]', { hasText: 'talking' })).toHaveCount(0);
      const follow = page.locator('[data-testid="ComposerWord"]', { hasText: /^follow$/ });
      await expect(follow).toHaveAttribute('data-cuttable', 'true');
      await expect(follow).toHaveAttribute('title', es ? 'follow · dicha 3 veces' : 'follow · said 3 times');
      await page.getByTestId('ComposerInventorySearch').fill('fol');
      await expect(page.getByTestId('ComposerWord')).toHaveCount(1);
      await page.getByTestId('ComposerInventorySearch').fill('');
      await page.getByTestId('ComposerInventoryPhrases').click();
      await expect(page.getByTestId('ComposerCharacter')).toHaveValue(/.+/);

      // «Proponer» waits for a request; while the model works (its answer held back here) it says so and «Proponer» waits; then up to
      // Ajustes' lines per category (3 in this scenario), each piece underlined, with the model's review; ▶ plays the line.
      await expect(page.getByTestId('ComposerPropose')).toBeDisabled();

      // D229 (168 A): while a request runs, its live console. The fixture's model reviews one line good and the rest low, so a second
      // round is asked, and holds it: the stage, the round of three, the time and one good line of the three wanted over the bar; round 1's
      // idea, each line with its review (a low one in the warning colour) or why it was left out (muted), and round 2 asked.
      await page.getByTestId('ComposerRequest').fill(es ? 'Un chiste' : 'A joke');
      await holdCompose(clipper);
      await page.getByTestId('ComposerPropose').click();
      await expect(page.getByTestId('ComposerLiveStage')).toHaveText(es ? '● Escribiendo la ronda 2' : '● Writing round 2', { timeout: 15_000 });
      await expect(page.getByTestId('ComposerLiveCounts')).toHaveText(es ? /^Ronda 2 de 3 · \d+:\d\d · 1 de 3 buenas$/ : /^Round 2 of 3 · \d+:\d\d · 1 of 3 good$/);
      await expect(page.getByTestId('ComposerLive')).toContainText(es ? 'Modelo local · en directo' : 'Local model · live');
      await expect(page.getByTestId('ComposerLive')).toContainText(es ? 'las razones del modelo, en inglés' : "the model's reasons, in English");
      const rows = page.getByTestId('ComposerLiveRow');
      await expect(rows.first()).toHaveText(es ? 'Ronda 1 · pidiendo 6 frases…' : 'Round 1 · asking for 6 lines…');
      await expect(rows.nth(1)).toHaveText('idea: Mando thanks a friend and asks him to follow');
      await expect(rows.nth(1)).toHaveAttribute('data-kind', 'idea');
      const good = rows.filter({ hasText: 'follow me now thanks for the help friend' });
      await expect(good).toHaveText(es ? '«follow me now thanks for the help friend» → revisión 8/10 · «a natural line for him»' : '«follow me now thanks for the help friend» → review 8/10 · «a natural line for him»');
      await expect(good).not.toHaveClass(/warn/);
      const low = rows.filter({ hasText: 'stay down womp rat friend' });
      await expect(low).toHaveText(es ? '«stay down womp rat friend» → revisión 4/10 · «a natural line for him»' : '«stay down womp rat friend» → review 4/10 · «a natural line for him»');
      await expect(low).toHaveClass(/warn/);
      const out = rows.filter({ hasText: 'cookies please' });
      await expect(out).toHaveAttribute('data-outcome', 'missing');
      await expect(out).toHaveClass(/muted/);
      await expect(out).toContainText(es ? '→ fuera: una palabra que no dijo entre pausas' : '→ left out: a word it never said between pauses');
      await expect(rows.last()).toHaveText(es ? 'Ronda 2 · pidiendo 6 frases…' : 'Round 2 · asking for 6 lines…');
      await expect(page.getByTestId('ComposerPropose')).toBeDisabled();
      await expect(page.getByTestId('Proposal')).toHaveCount(0);
      await shot(page, `168A-composer-live-${language}`);
      // The request ends: its proposals replace the console.
      clipper.process.stdin!.write('release-compose\n');
      await expect(page.getByTestId('ComposerProposing')).toHaveCount(0, { timeout: 15_000 });
      await expect(page.getByTestId('ComposerLive')).toHaveCount(0);
      await expect(page.getByTestId('Proposal')).toHaveCount(1);
      await expect(page.getByTestId('Proposal').first()).toContainText('Follow me now');
      await expect(page.getByTestId('Proposal').first().getByTestId('ProposalScore')).toHaveText('8/10 · a natural line for him');
      // In «Ver el modelo», the model's idea for the next line is an aside, not a line: its text in italics, its reason in a neutral colour.
      await page.getByTestId('ProjectTabExtraction').click();
      await page.getByTestId('ShowComposerModel').click();
      const idea = page.getByTestId('ComposerConsole').locator('[data-testid="ComposerConsoleLine"][data-outcome="idea"]').first();
      await expect(idea).toContainText('Mando thanks a friend and asks him to follow');
      await expect(idea).toContainText(es ? 'Idea del modelo para la frase siguiente' : "The model's idea for the next line");
      await expect(idea.locator('span').first()).toHaveCSS('font-style', 'italic');
      await page.getByTestId('ShowComposerModel').click();
      await page.getByTestId('ProjectTabComposer').click();

      await page.getByTestId('ComposerRequest').fill(es ? 'Algo para despedirse' : 'Something to say goodbye');
      await page.route('**/api/projects/*/composer/propose', async route => { await new Promise(r => setTimeout(r, 1000)); await route.continue(); });
      await page.getByTestId('ComposerPropose').click();
      await expect(page.getByTestId('ComposerProposing')).toBeVisible();
      await expect(page.getByTestId('ComposerPropose')).toBeDisabled();
      await expect(page.getByTestId('ComposerProposing')).toHaveCount(0, { timeout: 15_000 });
      await page.unrouteAll({ behavior: 'wait' });
      await expect(page.getByTestId('Proposal')).toHaveCount(3);
      const proposal = page.getByTestId('Proposal').first();
      await expect(proposal).toContainText('Follow me now');
      // The fake model's review gives every line 10, in its own words.
      for (const card of await page.getByTestId('Proposal').all()) await expect(card.getByTestId('ProposalScore')).toHaveText('10/10 · a natural line for him');
      await expect(page.getByTestId('ComposerLowScoreNote')).toHaveCount(0);
      await expect(page.getByTestId('ComposerMore')).toHaveText(es ? 'Más' : 'More');
      await expect(proposal.locator('.piece-u')).toHaveCount(2);
      await expect(proposal.getByTestId('ProposalPieces')).toHaveText(es ? '2 piezas · todas cortadas entre pausas' : '2 pieces · all cut between pauses');
      await shot(page, `157C-composer-${language}`);
      await proposal.getByTestId('ProposalPlay').click();
      await expect(proposal.getByTestId('ProposalPlay')).toHaveClass(/on/);
      await proposal.getByTestId('ProposalPlay').click();
      await expect(proposal.getByTestId('ProposalPlay')).not.toHaveClass(/on/);
      // «A la Biblioteca»: pending, without a category; the card says so and the Library counts it.
      await proposal.getByTestId('ProposalSave').click();
      await expect(proposal.getByTestId('ProposalSent')).toHaveText(es ? 'Enviada a la Biblioteca, como dudosa' : 'Sent to the Library, doubtful');
      await expect(proposal.getByTestId('ProposalSave')).toBeDisabled();
      await expect(page.getByTestId('LibraryBadge')).toHaveText(String(badge + 1));
      // «Más» leaves out what was shown.
      await page.getByTestId('ComposerMore').click();
      await expect(page.getByTestId('Proposal')).toHaveCount(3);
      await expect(page.getByTestId('Proposal').first()).toContainText('Thanks again friend');
      await expect(page.getByTestId('Proposal').filter({ hasText: 'Follow me now' })).toHaveCount(0);

      // 158 A: «Ajustar» opens the editor in the proposals' place; a word Mando never said between pauses keeps it from the Library.
      await page.getByTestId('Proposal').first().getByTestId('ProposalAdjust').click();
      await expect(page.getByTestId('ComposerEditor')).toHaveAttribute('data-kind', 'adjust');
      await expect(page.getByTestId('ComposerEditorTitle')).toHaveText(es ? 'Ajustar la frase' : 'Adjust the line');
      await expect(page.getByTestId('Proposal')).toHaveCount(0);
      await page.getByTestId('ComposerEditorLine').fill('thanks friend cookies');
      await page.getByTestId('ComposerMontage').click();
      await expect(page.getByTestId('MissingWord')).toHaveCount(1);
      await expect(page.getByTestId('MissingWord')).toContainText(es ? '«cookies»: Mando no la dijo entre pausas' : '«cookies»: Mando did not say it between pauses');
      await expect(page.getByTestId('ComposerEditorSummary')).toContainText(es ? 'falta 1 palabra' : '1 word missing');
      await expect(page.getByTestId('ComposerSave')).toBeDisabled();
      await expect(page.getByTestId('ComposerListen')).toBeDisabled();
      await shot(page, `158A-editor-${language}`);
      await page.getByTestId('ComposerEditorLine').fill('thanks friend');
      await page.getByTestId('ComposerMontage').click();
      await expect(page.getByTestId('MissingWord')).toHaveCount(0);
      await expect(page.getByTestId('PieceRow')).toHaveCount(2);
      await expect(page.getByTestId('ComposerSave')).toBeEnabled();
      // An edit after «Montar» needs «Montar» again before «A la Biblioteca».
      await page.getByTestId('ComposerEditorLine').fill('friend thanks');
      await expect(page.getByTestId('ComposerSave')).toBeDisabled();
      await page.getByTestId('ComposerMontage').click();
      await expect(page.getByTestId('PieceRow').first()).toContainText(es ? '«friend.»' : '“friend.”');
      await expect(page.getByTestId('ComposerSave')).toBeEnabled();
      // «Recambios» («like Lego»): the piece's takes cleanest first, each playable; «Usar» swaps one in; the arrows stay.
      const piece = page.getByTestId('PieceRow').first();
      await piece.getByTestId('PieceReplacements').click();
      const list = page.getByTestId('PieceReplacementList').first();
      await expect(list).toContainText(es ? 'Otras tomas de las mismas palabras' : 'Other takes of the same words');
      await expect(list.getByTestId('PieceReplacement')).toHaveCount(2);
      await expect(list.locator('[data-testid="PieceReplacement"][data-take="0"]').getByTestId('PieceReplacementInUse')).toHaveText(es ? 'En uso' : 'In use');
      await expect(list.getByTestId('PieceReplacement').first()).toContainText(es ? 'Limpieza' : 'Clean');
      await list.locator('[data-testid="PieceReplacement"][data-take="1"]').getByTestId('PieceReplacementPlay').click();
      await expect(list.locator('[data-testid="PieceReplacement"][data-take="1"]').getByTestId('PieceReplacementPlay')).toHaveClass(/on/);
      await shot(page, `158A-replacements-${language}`);
      await list.locator('[data-testid="PieceReplacement"][data-take="1"]').getByTestId('PieceReplacementUse').click();
      await expect(piece.getByTestId('PieceTake')).toHaveText(es ? 'toma 2 de 2' : 'take 2 of 2');
      await expect(list.locator('[data-testid="PieceReplacement"][data-take="1"]').getByTestId('PieceReplacementInUse')).toBeVisible();
      await expect(list.locator('[data-testid="PieceReplacement"][data-take="0"]').getByTestId('PieceReplacementUse')).toBeVisible();
      await piece.getByTestId('PiecePreviousTake').click();
      await expect(piece.getByTestId('PieceTake')).toHaveText(es ? 'toma 1 de 2' : 'take 1 of 2');
      await piece.getByTestId('PieceNextTake').click();
      await expect(piece.getByTestId('PieceTake')).toHaveText(es ? 'toma 2 de 2' : 'take 2 of 2');
      // 162 C: «Bordes» in the editor moves only the line's reference: the end dragged 10 px to the left, «Escuchar» (as ▶) plays the piece
      // with the new end, and «A la Biblioteca» sends it.
      const second = page.getByTestId('PieceRow').nth(1);
      await second.getByTestId('PieceEdges').click();
      const endBefore = await attribute(page.getByTestId('PieceEdgeEnd'), 'data-ms');
      const shrunk = await dragEdge(page, 'end', -10);
      const endAfter = await attribute(page.getByTestId('PieceEdgeEnd'), 'data-ms');
      expect(endBefore - endAfter).toBeGreaterThan(5 * shrunk.perPixel);
      expect(Math.abs(endAfter - shrunk.expected), `after ${endAfter}, expected ${shrunk.expected}`).toBeLessThanOrEqual(shrunk.perPixel + 1);
      await expect(page.getByTestId('PieceEdgesReset')).toBeEnabled();
      // No playhead while the piece is quiet; while it plays, one that starts at the piece's start and moves over it.
      const edgesWave = page.getByTestId('PieceEdgesWaveform');
      await expect(edgesWave).toHaveAttribute('data-position', '-1');
      await page.evaluate(() => {
        const w = window as unknown as { playheads: number[] };
        w.playheads = [];
        const wave = document.querySelector('[data-testid="PieceEdgesWaveform"]')!;
        new MutationObserver(() => w.playheads.push(Number(wave.getAttribute('data-position'))))
          .observe(wave, { attributes: true, attributeFilter: ['data-position'] });
      });
      const piecePlay = page.waitForRequest(r => r.url().includes('/composer/audio'));
      await page.getByTestId('PieceEdgesListen').click();
      const played = (await piecePlay).postDataJSON() as { pieces: { endMs: number }[] };
      expect(played.pieces).toHaveLength(1);
      expect(played.pieces[0]!.endMs).toBe(endAfter);
      await expect(second.getByTestId('PiecePlay')).toHaveClass(/on/);
      const pieceStart = await attribute(edgesWave, 'data-start');
      const pieceEnd = await attribute(edgesWave, 'data-end');
      await expect.poll(() => page.evaluate(() => (window as unknown as { playheads: number[] }).playheads.filter(p => p >= 0)), { timeout: 10_000 })
        .toEqual(expect.arrayContaining([expect.any(Number), expect.any(Number)]));
      await expect.poll(async () => Math.max(...await page.evaluate(() => (window as unknown as { playheads: number[] }).playheads)), { timeout: 10_000 })
        .toBeGreaterThan(pieceStart);
      const heads = await page.evaluate(() => (window as unknown as { playheads: number[] }).playheads.filter(p => p >= 0));
      expect(heads[0]).toBe(pieceStart);
      expect(Math.max(...heads)).toBeLessThanOrEqual(pieceEnd);
      await shot(page, `162C-edges-playhead-${language}`);
      if (await second.getByTestId('PiecePlay').getAttribute('class').then(c => c?.includes('on'))) await second.getByTestId('PiecePlay').click();
      await expect(edgesWave).toHaveAttribute('data-position', '-1');
      await page.getByTestId('ComposerListen').click();
      await expect(page.getByTestId('ComposerSave')).toBeEnabled();
      const saveRequest = page.waitForRequest(r => r.url().includes('/composer/save'));
      await page.getByTestId('ComposerSave').click();
      expect(((await saveRequest).postDataJSON() as { pieces: { endMs: number }[] }).pieces[1]!.endMs).toBe(endAfter);
      await expect(page.getByTestId('ComposerEditorSaved')).toHaveText(es ? 'Enviada a la Biblioteca, como dudosa' : 'Sent to the Library, doubtful');
      await expect(page.getByTestId('LibraryBadge')).toHaveText(String(badge + 2));
      await page.getByTestId('ComposerBack').click();
      await expect(page.getByTestId('Proposal')).toHaveCount(3);
      // A second «Más» leaves out both earlier batches: the model has nothing else.
      await page.getByTestId('ComposerMore').click();
      await expect(page.getByTestId('ComposerNoProposals')).toBeVisible();
      await expect(page.getByTestId('Proposal')).toHaveCount(0);
      await page.getByTestId('ComposerRequest').fill('');
      await expect(page.getByTestId('ComposerMore')).toBeDisabled();
      await page.getByTestId('ComposerWrite').click();
      await expect(page.getByTestId('ComposerEditorTitle')).toHaveText(es ? 'Escribir la frase' : 'Write the line');
      await expect(page.getByTestId('ComposerEditorLine')).toHaveValue('');
      await expect(page.getByTestId('ComposerMontage')).toBeDisabled();

      // «Ajustar en el Compositor» from the Library: the clip's line and pieces in the editor.
      await page.getByTestId('ProjectTabLibrary').click();
      await page.getByTestId('LibraryComposed').click();
      const row = await clipRow(page, TypedLine);
      await row.locator('.clip-title').click();
      await page.getByTestId('EditorAdjust').click();
      await expect(page.getByTestId('ProjectTabComposer')).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('ComposerEditorTitle')).toHaveText(es ? 'Ajustar la frase' : 'Adjust the line');
      await expect(page.getByTestId('ComposerEditorLine')).toHaveValue(TypedLine);
      await expect(page.getByTestId('PieceRow')).toHaveCount(3);

      // «Ver el modelo» lists the request too: each used line with the model's review of it (the fake model gives every line 10).
      await page.getByTestId('ProjectTabExtraction').click();
      await page.getByTestId('ShowComposerModel').click();
      const requests = page.getByTestId('ComposerConsoleEntry').filter({ hasText: es ? 'Algo para despedirse' : 'Something to say goodbye' });
      await expect(requests.first()).toBeVisible();
      const usedLine = requests.locator('[data-testid="ComposerConsoleLine"][data-outcome="used"]').first();
      // «{score}/10 · {review}»: the review is the model's own words (the fake model's are fixed), or nothing.
      await expect(usedLine.getByTestId('ComposerConsoleScore')).toHaveText(/^10\/10( · \S.*)?$/);
      await expect(usedLine.getByTestId('ComposerConsoleScore')).toHaveCSS('font-style', 'normal');
      await expect(requests.locator('[data-outcome="lowScore"]')).toHaveCount(0);
      await page.getByTestId('ShowComposerModel').click();

      // The project's override never shows the notice, even before it was ever seen.
      await page.getByTestId('ProjectTabSettings').click();
      await expect(page.getByTestId('ProjectComposition')).toHaveValue('on');
      await page.getByTestId('ProjectComposition').selectOption('global');
      await expect(page.getByTestId('ProjectComposition')).toHaveValue('global');
      await page.getByTestId('ProjectComposition').selectOption('on');
      await expect(page.getByTestId('ProjectComposition')).toHaveValue('on');
      await expect(page.getByTestId('ComposerNotice')).toHaveCount(0);

      // 161 A and 160: «Composición automática» in Ajustes, off by default; turning it on shows the notice once, and it stays on.
      await page.getByTestId('NavSettings').click();
      const composition = page.getByTestId('SettingsComposition');
      await expect(composition).not.toBeChecked();
      // «Frases por categoría» only counts with automatic composition on: off, it is disabled and says so.
      const perCategory = page.getByTestId('SettingsPerCategory');
      const perCategoryOff = page.getByTestId('SettingsPerCategoryOff');
      await expect(perCategory).toBeDisabled();
      await expect(perCategoryOff).toHaveText(es ? 'Solo con la composición automática activada.' : 'Only with automatic composition on.');
      const toggle = page.locator('.toggle-row').filter({ has: composition });
      await toggle.click();
      const notice = page.getByTestId('ComposerNotice');
      await expect(notice).toBeVisible();
      await expect(notice).toContainText(es ? 'Antes de componer frases' : 'Before composing lines');
      await expect(page.getByTestId('ComposerNoticeMarks')).toContainText(es ? 'Clipper las marca como compuestas' : 'Clipper marks them as composed');
      await expect(notice).not.toContainText(es ? 'no se pueden quitar' : 'cannot be removed');
      await shot(page, `160-notice-${language}`);
      // The Host's answer to «Entendido» held back 1.5 s: turned off and on at once meanwhile, the notice does not come back.
      let dismissed = 0;
      await page.route('**/api/settings/composer-notice', async route => {
        await new Promise(resolve => setTimeout(resolve, 1500));
        dismissed++;
        await route.continue();
      });
      await page.getByTestId('ComposerNoticeOk').click();
      await expect(notice).toHaveCount(0);
      await expect(composition).toBeChecked();
      await toggle.click();
      await expect(composition).not.toBeChecked();
      await toggle.click();
      await expect(composition).toBeChecked();
      await expect(notice).toHaveCount(0);
      expect(dismissed).toBe(0);
      await expect.poll(() => dismissed).toBe(1);
      await page.unrouteAll({ behavior: 'wait' });
      await expect(notice).toHaveCount(0);
      await expect(perCategory).toBeEnabled();
      await expect(perCategoryOff).toHaveCount(0);
      await shot(page, `161A-settings-${language}`);
      await toggle.click();
      await expect(composition).not.toBeChecked();
      await expect(perCategory).toBeDisabled();
      await expect(perCategoryOff).toBeVisible();
      await toggle.click();
      await expect(composition).toBeChecked();
      await expect(perCategory).toBeEnabled();
      await page.waitForTimeout(300);
      await expect(notice).toHaveCount(0);
      await page.waitForTimeout(800);
      await page.reload();
      await page.getByTestId('NavSettings').click();
      await expect(page.getByTestId('SettingsComposition')).toBeChecked();
      // D219: «Frases por categoría»: 100 by default; under 3 is refused at the field, 3 is saved.
      await expect(perCategory).toBeEnabled();
      await expect(perCategory).toHaveValue('100');
      await perCategory.fill('2');
      await expect(page.getByTestId('SettingsPerCategoryError')).toContainText(es ? 'Ese valor está fuera de su margen' : 'That value is out of range');
      await perCategory.fill('3');
      await expect(page.getByTestId('SettingsPerCategoryError')).toHaveCount(0);
      await page.waitForTimeout(800);
      await page.reload();
      await page.getByTestId('NavSettings').click();
      await expect(page.getByTestId('SettingsPerCategory')).toHaveValue('3');
      // After a reload, turning it off and on again shows no notice either.
      await toggle.click();
      await expect(composition).not.toBeChecked();
      await toggle.click();
      await expect(composition).toBeChecked();
      await page.waitForTimeout(300);
      await expect(notice).toHaveCount(0);

      // 161 B: the project fixes it for itself; turned off, Extracción looks as before N2.
      await page.getByTestId('NavProjects').click();
      await openProject(page);
      await page.getByTestId('ProjectTabSettings').click();
      const override = page.getByTestId('ProjectComposition');
      await expect(override).toHaveValue('on');
      await expect(override.locator('option[value="global"]')).toHaveText(es ? 'Como en Ajustes (activada)' : 'As in Settings (on)');
      await shot(page, `161B-project-${language}`);
      await override.selectOption('off');
      await expect(override).toHaveValue('off');
      await page.getByTestId('ProjectTabExtraction').click();
      await expect(page.getByTestId('CompositionRow')).toHaveCount(0);
      await expect(page.getByTestId('ExtractionComposed')).toHaveCount(0);
      // Four tiles; every file done, the time tile says the total.
      await expect(page.locator('.extraction-tile')).toHaveCount(4);
      await expectTotalTime(page, es);
      await page.getByTestId('ProjectTabSettings').click();
      await expect(page.getByTestId('ProjectComposition')).toHaveValue('off');
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });
}
