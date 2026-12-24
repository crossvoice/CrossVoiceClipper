// L3.4: «Extracción» in the browser (61 A with the 61 sheet, D105, D162) against the «extraction» scenario: «Mandalorian» with three
// episodes prepared and answered as Mando's, the tests' keyword classifier held at a gate (the first episode stays «Clasificando» until
// the check sends «release»), the third episode failing its classification every time; «Escape from Tarkov» with one prepared file for a
// second tab to take the work (D156).
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

async function openExtraction(page: Page, project = 'Mandalorian') {
  await page.getByTestId('ProjectRow').filter({ hasText: project }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('ProjectTabExtraction').click();
  await expect(page.getByTestId('ProjectTabExtraction')).toHaveAttribute('aria-selected', 'true');
}

async function secondLaunch(clipper: Clipper): Promise<string> {
  clipper.process.stdin!.write('launch\n');
  return new Promise<string>(resolve => clipper.process.stdout!.once('data', (chunk: Buffer) => resolve(chunk.toString('utf8').trim())));
}

const row = (page: Page, stage: string) => page.locator(`[data-testid="ExtractionRow"][data-stage="${stage}"]`);

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`extraction (${language}): before «Extraer», the queue with its stages and the model box, pause, resume, cancel kept, a failed file, retry`, async ({ page }) => {
    const clipper = await startClipper('extraction', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      // D162 point 1: Extracción between Voces and Ajustes del proyecto, without a badge.
      // N2 (D212): «Compositor» joins between Biblioteca and Exportación.
      await expect(page.locator('[role="tab"]')).toHaveCount(8);
      await expect(page.locator('[role="tab"]').nth(3)).toHaveAttribute('data-testid', 'ProjectTabExtraction');
      await expect(page.getByTestId('ExtractionPill')).toHaveCount(0);
      await page.getByTestId('ProjectTabExtraction').click();

      // Before «Extraer» (61, shared): the four lines, «Antes de empezar», the estimate; nothing blocks it.
      await expect(page.getByTestId('ExtractionBefore')).toBeVisible();
      await expect(page.getByTestId('ExtractionTitle')).toHaveText(es ? 'Extraer los clips de Mandalorian' : 'Extract the clips of Mandalorian');
      await expect(page.getByTestId('ExtractionPrepared')).toHaveText(es ? '3 fuentes preparadas' : '3 prepared sources');
      await expect(page.getByTestId('ExtractionVoices')).toHaveText(es ? '1 personaje reconocido' : '1 recognized character');
      await expect(page.getByTestId('ExtractionVoiceList')).toContainText('Mando');
      await expect(page.getByTestId('ExtractionEstimate')).toContainText('3');
      await expect(page.getByTestId('ExtractionBlocked')).toHaveCount(0);
      await expect(page.getByTestId('RenameProject')).toBeVisible();
      await shot(page, `61-before-${language}`);

      // «Extraer»: the totals, one row per file with its stages; the running file's «Modelo local» box opens by itself.
      await page.getByTestId('StartExtraction').click();
      await expect(page.getByTestId('ExtractionQueue')).toBeVisible();
      await expect(page.getByTestId('ExtractionRow')).toHaveCount(3);
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');
      await expect(page.getByTestId('FooterStatus')).toContainText(es ? 'Extrayendo Mandalorian' : 'Extracting Mandalorian');
      // «Renombrar» gives its place to the extraction's buttons (61 A).
      await expect(page.getByTestId('RenameProject')).toHaveCount(0);
      await expect(page.getByTestId('PauseExtraction')).toBeVisible();
      await expect(page.getByTestId('CancelExtraction')).toBeVisible();
      const running = row(page, 'Classifying');
      await expect(running).toHaveCount(1);
      await expect(running.getByTestId('ExtractionRowName')).toHaveText('S01E01.mkv');
      await expect(running.locator('.stage').nth(0)).toHaveAttribute('data-state', 'done');
      await expect(running.locator('.stage').nth(1)).toHaveAttribute('data-state', 'current');
      await expect(running.getByTestId('ModelConsole')).toBeVisible();
      await expect(running.getByTestId('ModelConsoleText')).toHaveText(es ? 'Las respuestas del modelo aparecerán aquí al terminar cada una.' : "The model's answers appear here as each one finishes.");
      await expect(page.getByTestId('ExtractionSources')).toHaveText(es ? '0 de 3' : '0 of 3');
      await shot(page, `61A-running-${language}`);
      // A click closes the box.
      await running.getByTestId('ToggleModelConsole').click();
      await expect(running.getByTestId('ModelConsole')).toHaveCount(0);

      // Pausar and Reanudar (61 sheet, case 2): the file waits; the box the user closed stays closed.
      await page.getByTestId('PauseExtraction').click();
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● En pausa · 0 de 3' : '● Paused · 0 of 3');
      await expect(page.getByTestId('ResumeExtraction')).toBeVisible();
      await expect(page.getByTestId('PauseExtraction')).toHaveCount(0);
      await expect(page.getByTestId('FooterStatus')).not.toContainText(es ? 'Extrayendo' : 'Extracting');
      await expect(row(page, 'Queued')).toHaveCount(3);
      await page.getByTestId('ResumeExtraction').click();
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');
      await expect(row(page, 'Classifying')).toHaveCount(1);
      await expect(page.getByTestId('ModelConsole')).toHaveCount(0);
      await row(page, 'Classifying').getByTestId('ToggleModelConsole').click();
      await expect(row(page, 'Classifying').getByTestId('ModelConsole')).toBeVisible();

      // Cancelar asks first (61 sheet, case 3); «Seguir extrayendo» keeps it running.
      await page.getByTestId('CancelExtraction').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await expect(page.getByTestId('ConfirmCancel')).toHaveText(es ? 'Seguir extrayendo' : 'Keep extracting');
      await expect(page.getByTestId('ConfirmText')).toContainText(es ? 'Todavía no ha terminado ninguna fuente.' : 'No source has finished yet.');
      await expect(page.getByTestId('ConfirmText')).toContainText('S01E01.mkv');
      await shot(page, `61-cancel-${language}`);
      await page.getByTestId('ConfirmCancel').click();
      await expect(page.getByTestId('ConfirmDialog')).toHaveCount(0);
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');

      // The classifier lets the files through: two are extracted, the third fails twice (61 sheet, case 7; s8.3).
      clipper.process.stdin!.write('release\n');
      await expect(page.getByTestId('ExtractionPill')).toHaveText(
        es ? '● Extracción terminada · 1 fuente no se pudo extraer' : "● Extraction finished · 1 source couldn't be extracted", { timeout: 20_000 });
      await expect(page.getByTestId('ExtractionSources')).toHaveText(es ? '2 de 3' : '2 of 3');
      await expect(page.getByTestId('FooterStatus')).not.toContainText(es ? 'Extrayendo' : 'Extracting');
      await expect(page.getByTestId('PauseExtraction')).toHaveCount(0);
      await expect(page.getByTestId('CancelExtraction')).toHaveCount(0);
      await expect(page.getByTestId('RetryFailedExtraction')).toHaveText(es ? 'Reintentar la fuente' : 'Retry the source');
      // L3.5 (D164): a finished extraction with clips shows «Ver en la Biblioteca» in the hero.
      await expect(page.getByTestId('ExtractionShowLibrary')).toHaveText(es ? 'Ver en la Biblioteca' : 'View in the Library');
      const failed = row(page, 'Failed');
      await expect(failed.getByTestId('ExtractionRowName')).toHaveText('S01E03.mkv');
      await expect(failed.getByTestId('ExtractionRowState')).toHaveText(es ? 'No se pudo extraer' : "Couldn't be extracted");
      await expect(failed.getByTestId('RetryExtraction')).toBeVisible();
      await expect(row(page, 'Done')).toHaveCount(2);
      const first = page.locator('[data-testid="ExtractionRow"]').filter({ hasText: 'S01E01.mkv' });
      await expect(first.getByTestId('ExtractionRowState')).toContainText('·');
      await expect(first.getByTestId('ReextractSource')).toBeVisible();
      await expect(page.getByTestId('ExtractionPublished')).not.toHaveText('0');
      // 166 A: the tile lists each character's published clips on its right; Mando is the only one, so his count is the total.
      const published = page.getByTestId('PublishedCharacter');
      await expect(published).toHaveCount(1);
      await expect(published.first()).toContainText('Mando');
      await expect(published.first().getByTestId('PublishedCharacterCount')).toHaveText((await page.getByTestId('ExtractionPublished').textContent())!);
      await expect(page.getByTestId('PublishedCharacterMore')).toHaveCount(0);
      // A finished file keeps its box while Clipper runs: the model's responses as it gave them.
      if (await first.getByTestId('ModelConsole').count() === 0) await first.getByTestId('ToggleModelConsole').click();
      await expect(first.getByTestId('ModelConsoleText')).toContainText(es ? 'Propuesta de clasificación · grupo 1 de 1' : 'Classification proposal · group 1 of 1');
      await expect(first.getByTestId('ModelConsoleText')).toContainText(es ? 'Fragmento: Follow me now' : 'Fragment: Follow me now');
      await expect(first.getByTestId('ModelConsoleHeader')).toContainText(es ? 'terminado' : 'finished');
      await shot(page, `61A-finished-${language}`);

      // «Reintentar la fuente» puts the failed file back; with its cause gone («mend») it is extracted this time.
      clipper.process.stdin!.write('mend\n');
      await page.getByTestId('RetryFailedExtraction').click();
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '✓ Extracción terminada · 3 fuentes' : '✓ Extraction finished · 3 sources', { timeout: 20_000 });
      await expect(page.getByTestId('RetryFailedExtraction')).toHaveCount(0);
      await expect(row(page, 'Failed')).toHaveCount(0);
      await expect(page.getByTestId('ExtractionSources')).toHaveText(es ? '3 de 3' : '3 of 3');
      // «Volver a extraer» extracts a done file again: held at the classifier, it shows running, then done once let through.
      clipper.process.stdin!.write('hold\n');
      await first.getByTestId('ReextractSource').click();
      await expect(first).toHaveAttribute('data-stage', 'Classifying');
      await expect(page.getByTestId('ExtractionSources')).toHaveText(es ? '2 de 3' : '2 of 3');
      clipper.process.stdin!.write('release\n');
      await expect(first).toHaveAttribute('data-stage', 'Done', { timeout: 20_000 });
      await expect(page.getByTestId('ExtractionSources')).toHaveText(es ? '3 de 3' : '3 of 3');
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`extraction (${language}): two tabs on one project move together; a tab whose project waits says «En espera»`, async ({ browser }) => {
    const clipper = await startClipper('extraction', language);
    const context = await browser.newContext({ viewport: { width: 1600, height: 900 } });
    try {
      const one = await context.newPage();
      await one.goto(clipper.launch);
      await openExtraction(one);
      const two = await context.newPage();
      await two.goto(await secondLaunch(clipper));
      await openExtraction(two);
      // D162 point 5: «Extraer» in one tab shows in the other, the running file's box included.
      await one.getByTestId('StartExtraction').click();
      await expect(two.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');
      await expect(row(two, 'Classifying').getByTestId('ModelConsole')).toBeVisible();
      await two.getByTestId('PauseExtraction').click();
      await expect(one.getByTestId('ExtractionPill')).toHaveText(es ? '● En pausa · 0 de 3' : '● Paused · 0 of 3');
      await one.getByTestId('ResumeExtraction').click();
      await expect(two.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');

      // D162 point 4: another tab takes the work for another project; this project's queue waits where it was.
      await two.getByTestId('BackToProjects').click();
      await openExtraction(two, 'Escape from Tarkov');
      await expect(one.getByTestId('WorkingElsewhere')).toContainText('Escape from Tarkov');
      await expect(one.getByTestId('ExtractionPill')).toHaveText(es ? '● En espera · 0 de 3' : '● Waiting · 0 of 3');
      await expect(one.getByTestId('FooterStatus')).not.toContainText(es ? 'Extrayendo' : 'Extracting');
      await expect(row(one, 'Classifying')).toHaveCount(0);
      await expect(row(one, 'Queued')).toHaveCount(3);
      await shot(one, `61-waiting-${language}`);
      // Its buttons keep the choice: paused here, it stays paused when it works again.
      await one.getByTestId('PauseExtraction').click();
      await expect(one.getByTestId('ExtractionPill')).toHaveText(es ? '● En pausa · 0 de 3' : '● Paused · 0 of 3');
      await one.getByTestId('WorkHere').click();
      await expect(one.getByTestId('WorkingElsewhere')).toHaveCount(0);
      await expect(one.getByTestId('ExtractionPill')).toHaveText(es ? '● En pausa · 0 de 3' : '● Paused · 0 of 3');
      await one.getByTestId('ResumeExtraction').click();
      await expect(one.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');
      await expect(row(one, 'Classifying')).toHaveCount(1);
      await expect(one.getByTestId('FooterStatus')).toContainText(es ? 'Extrayendo Mandalorian' : 'Extracting Mandalorian');
      // The other tab's project, which never started, still offers «Extraer».
      await expect(two.getByTestId('WorkingElsewhere')).toContainText('Mandalorian');
      await expect(two.getByTestId('ExtractionBefore')).toBeVisible();
    } finally {
      await context.close();
      await clipper.stop();
    }
  });
}

// D296: Qwen 3.5 4B translates the clips into some languages only; the Engine says whether the model in use does.
test('extraction: the line on the translation only when the model in use translates into Clipper\'s language', async ({ page }) => {
  const clipper = await startClipper('extraction', 'en');
  try {
    let translates = true;
    await page.route(url => /\/api\/projects\/[^/]+\/extraction$/.test(url.pathname), async route => {
      const response = await route.fetch();
      await route.fulfill({ response, json: { ...await response.json(), translates } });
    });
    await page.goto(clipper.launch);
    await openExtraction(page);
    await page.getByTestId('StartExtraction').click();
    await expect(page.getByTestId('ExtractionRow')).toHaveCount(3);
    await expect(page.getByTestId('ExtractionTranslation')).toHaveText('The clips are translated into English afterwards, without stopping the extraction.');
    translates = false;
    await page.getByTestId('BackToProjects').click();
    await openExtraction(page);
    await expect(page.getByTestId('ExtractionRow')).toHaveCount(3);
    await expect(page.getByTestId('ExtractionTranslation')).toHaveCount(0);
  } finally {
    // A read still on its way when Clipper closes is not this check's.
    await page.unrouteAll({ behavior: 'ignoreErrors' });
    await clipper.stop();
  }
});
