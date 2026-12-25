// D310: one made-up project from «Extraer» to the Compositor against the «tour» scenario (WebTour.cs): «Orbit Patrol», three episodes with
// Captain Vega and Nox. Its seven screens are the steps of «demo-extraer-revisar», the animation of the README and of the guide's first page,
// so nothing in them fails and every line and name is made up.
import { expect, test } from '@playwright/test';
import { shot, startClipper } from './clipper';

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`tour (${language}): extract, follow it, open the Library, listen to a doubtful clip, trim it with context, the coverage and a new line`, async ({ page }) => {
    const clipper = await startClipper('tour', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: es ? 'Patrulla Orbital' : 'Orbit Patrol' }).click();
      await page.getByTestId('ProjectTabExtraction').click();
      await expect(page.getByTestId('ExtractionPrepared')).toHaveText(es ? '3 fuentes preparadas' : '3 prepared sources');
      await expect(page.getByTestId('ExtractionVoices')).toHaveText(es ? '2 personajes reconocidos' : '2 recognized characters');
      await shot(page, `tour-1-before-${language}`);

      // The first episode is done and the second waits with the model's first answers on the screen.
      await page.getByTestId('StartExtraction').click();
      await expect(page.getByTestId('ExtractionSources')).toHaveText(es ? '1 de 3' : '1 of 3', { timeout: 20_000 });
      const running = page.locator('[data-testid="ExtractionRow"][data-stage="Classifying"]');
      await expect(running.getByTestId('ExtractionRowName')).toHaveText('S01E02.mkv');
      await expect(running.getByTestId('ModelConsoleText')).toContainText('Here they come');
      await shot(page, `tour-2-running-${language}`);

      clipper.process.stdin!.write('release\n');
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '✓ Extracción terminada · 3 fuentes' : '✓ Extraction finished · 3 sources', { timeout: 20_000 });
      await expect(page.locator('[data-testid="ExtractionRow"][data-stage="Failed"]')).toHaveCount(0);
      await expect(page.getByTestId('PublishedCharacter')).toHaveCount(2);
      await shot(page, `tour-3-finished-${language}`);

      // The one doubtful clip, whole and then with its context.
      await page.getByTestId('ExtractionShowLibrary').click();
      await expect(page.getByTestId('LibraryPending')).toHaveText(es ? 'Dudosos 1' : 'Doubtful 1');
      await expect(page.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 0' : 'Rejected 0');
      const doubtful = page.getByTestId('ClipRow').filter({ hasText: 'Maybe wait for the others' });
      await doubtful.locator('.clip-title').click();
      await expect(page.getByTestId('ClipDetailTitle')).toContainText('Maybe wait for the others');
      await expect(page.getByTestId('EditorWaveform')).not.toHaveAttribute('data-peaks', '0');
      if (es) await expect(doubtful).toContainText('Quizá esperar a los demás.');
      // From the top of the list, so Nox's laugh is on the screen too.
      await doubtful.evaluate(row => {
        let list = row.parentElement;
        while (list && list.scrollHeight <= list.clientHeight) list = list.parentElement;
        if (list) list.scrollTop = 0;
      });
      await shot(page, `tour-4-library-${language}`);
      await page.getByTestId('EditorContextView').click();
      await expect(page.getByTestId('EditorMoreBefore')).toBeVisible();
      await expect(page.getByTestId('EditorWaveform')).not.toHaveAttribute('data-peaks', '0');
      await shot(page, `tour-5-context-${language}`);

      // What each character has, by category.
      await page.getByTestId('LibraryViewCoverage').click();
      await expect(page.getByTestId('CoverageCharacter')).toHaveCount(2);
      await page.locator('[data-testid="CoverageCell"][data-category="hold"]').first().click();
      await expect(page.getByTestId('CoverageCellTitle')).toHaveText('Captain Vega · hold');
      await page.locator('[data-testid="CoverageClip"][data-state="Pending"]').click();
      await expect(page.getByTestId('CoverageClip')).toHaveCount(2);
      await page.locator('.coverage-scroll').evaluate(list => { list.scrollTop = 0; });
      await shot(page, `tour-6-coverage-${language}`);

      // A new line made of the words she said.
      await page.getByTestId('ProjectTabComposer').click();
      await page.getByTestId('ComposerRequest').fill(es ? 'Algo para animar a la tripulación' : 'Something to cheer up the crew');
      await page.getByTestId('ComposerPropose').click();
      await expect(page.getByTestId('Proposal')).toHaveCount(3, { timeout: 15_000 });
      await shot(page, `tour-7-composer-${language}`);
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });
}
