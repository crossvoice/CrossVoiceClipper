// L3.3: «Voces» in the browser (51 A with 52 A and 56 A, D85–D94, D160) against the «voices» scenario, whose files the tests' fake
// preparer prepared before the Host started: two episodes where Mando, Cara Dune and Greef take turns, an interview with one voice
// (the single-voice question); Mando recognized with five references and answers enough for his meter, Cara Dune with one.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

async function openVoices(page: Page) {
  await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('ProjectTabVoices').click();
  await expect(page.getByTestId('VoicesTab')).toBeVisible();
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`voices (${language}): the tab, its badge and pill, a sample answered and cleared, a new character from a sample, playing`, async ({ page }) => {
    const clipper = await startClipper('voices', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      // D160: Voces between Fuentes and Ajustes del proyecto, its badge in the warning color and the hero's «Voces por confirmar».
      await expect(page.locator('[role="tab"]')).toHaveCount(6);
      await expect(page.locator('[role="tab"]').nth(2)).toHaveAttribute('data-testid', 'ProjectTabVoices');
      await expect(page.getByTestId('VoicesBadge')).toHaveText('2');
      await expect(page.getByTestId('VoicesBadge')).toHaveClass(/warn/);
      await expect(page.getByTestId('VoicesAttention')).toBeVisible();
      // Resumen's «Ver las voces».
      await page.getByTestId('ProjectTabSummary').click();
      await page.getByTestId('SummaryShowVoices').click();
      await expect(page.getByTestId('ProjectTabVoices')).toHaveAttribute('aria-selected', 'true');

      // 51 A: «Por confirmar» first (the samples and the question), then the characters; the samples show first.
      await expect(page.getByTestId('VoicesPending').getByTestId('QuestionEntry')).toHaveCount(1);
      await expect(page.getByTestId('VoiceEntry')).toHaveCount(2);
      await expect(page.getByTestId('PoolEntry')).toHaveAttribute('aria-pressed', 'true');
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText(es ? 'Muestras por asignar' : 'Samples to assign');
      const mando = page.getByTestId('VoiceEntry').filter({ hasText: 'Mando' });
      await expect(mando.getByTestId('VoiceEntryState')).toContainText(es ? 'Se reconoce' : 'Recognized');
      await expect(mando.getByTestId('VoiceEntryState')).toContainText('%');
      await expect(page.getByTestId('VoiceEntry').filter({ hasText: 'Cara Dune' }).getByTestId('VoiceEntryState')).toHaveText(es ? '● Faltan muestras' : '● Needs more samples');
      await shot(page, `51A-voices-${language}`);

      // A chip answers at once and a second click clears it.
      const sample = page.getByTestId('SampleRow').filter({ has: page.locator('[data-testid="SpeakerChip"][aria-pressed="false"]') })
        .filter({ hasNot: page.locator('[aria-pressed="true"]') }).first();
      const row = page.locator(`[data-phrase="${await sample.getAttribute('data-phrase')}"]`);
      const cara = row.getByTestId('SpeakerChip').filter({ hasText: 'Cara Dune' });
      await cara.click();
      await expect(cara).toHaveAttribute('aria-pressed', 'true');
      await cara.click();
      await expect(cara).toHaveAttribute('aria-pressed', 'false');
      await row.getByTestId('ChipNotListed').click();
      await expect(row.getByTestId('ChipNotListed')).toHaveAttribute('aria-pressed', 'true');
      await expect(row.getByTestId('ChipNotListed')).toHaveClass(/negative/);
      await row.getByTestId('ChipNotListed').click();
      await expect(row.getByTestId('ChipNotListed')).toHaveAttribute('aria-pressed', 'false');

      // «+ Otro personaje»: a name a file cannot hold says why at the field, Escape cancels, a new name creates the character with
      // this sample (an existing character's name would use that character, §11).
      await row.getByTestId('ChipOther').click();
      await row.getByTestId('NewCharacterName').fill('CON');
      await row.getByTestId('NewCharacterName').press('Enter');
      await expect(row.getByTestId('NewCharacterError')).toBeVisible();
      await row.getByTestId('NewCharacterName').press('Escape');
      await expect(row.getByTestId('NewCharacterName')).toHaveCount(0);
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
      await row.getByTestId('ChipOther').click();
      await row.getByTestId('NewCharacterName').fill('Greef Karga');
      await row.getByTestId('NewCharacterName').press('Enter');
      await expect(page.getByTestId('VoiceEntry')).toHaveCount(3);
      await expect(page.getByTestId('VoicesBadge')).toHaveText('3');
      await expect(row.getByTestId('SpeakerChip').filter({ hasText: 'Greef Karga' })).toHaveAttribute('aria-pressed', 'true');

      // A sample plays in the browser (D89, D94) and stops by itself at its end; a second click stops it at once.
      const play = row.getByTestId('PhrasePlay');
      await play.click();
      await expect(play).toHaveAttribute('aria-label', es ? 'Parar' : 'Stop');
      await expect(play).toHaveAttribute('aria-label', es ? 'Escuchar' : 'Listen', { timeout: 10_000 });
      await play.click();
      await expect(play).toHaveAttribute('aria-label', es ? 'Parar' : 'Stop');
      await play.click();
      await expect(play).toHaveAttribute('aria-label', es ? 'Escuchar' : 'Listen');
      await expect(page.getByTestId('PhrasePlayError')).toHaveCount(0);
      // «Otras 10» brings more samples.
      const before = await page.getByTestId('SampleRow').count();
      await page.getByTestId('VoicesMore').click();
      await expect.poll(() => page.getByTestId('SampleRow').count()).toBeGreaterThan(before);
    } finally {
      await clipper.stop();
    }
  });

  test(`voices (${language}): a character's page with its suggestions, references, meter and strictness; rename and remove`, async ({ page }) => {
    const clipper = await startClipper('voices', language);
    try {
      await page.goto(clipper.launch);
      await openVoices(page);
      await page.getByTestId('VoiceEntry').filter({ hasText: 'Mando' }).click();
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText('Mando');
      await expect(page.getByTestId('VoicePill')).toHaveText(es ? '✓ 5 referencias' : '✓ 5 references');
      // 56 A with D93 and D94: the meter at the foot with its percentage at the needle, and the count of what it recognizes.
      await expect(page.getByTestId('VoiceMeter')).toBeVisible();
      await expect(page.getByTestId('VoiceLearningLabel')).toContainText('%');
      await expect(page.getByTestId('VoiceCount')).toBeVisible();
      await expect(page.getByTestId('VoiceValues')).toContainText(es ? 'automática' : 'Automatic');
      // D94: the suggestions first, the references folded to one line.
      await expect(page.getByTestId('SuggestionRow').first()).toBeVisible();
      await expect(page.getByTestId('ReferencesLine')).toHaveText(es ? '5 referencias' : '5 references');
      await expect(page.getByTestId('ReferenceRow')).toHaveCount(0);
      await shot(page, `51-character-${language}`);

      // «No» (D90) leaves the list with «Deshacer»; «Deshacer» puts it back.
      const first = `[data-phrase="${await page.getByTestId('SuggestionRow').first().getAttribute('data-phrase')}"]`;
      await page.locator(first).getByTestId('HideSuggestion').click();
      await expect(page.getByTestId('Rejected')).toBeVisible();
      await expect(page.getByTestId('VoiceSuggestions').locator(first)).toHaveCount(0);
      await page.getByTestId('UndoReject').click();
      await expect(page.getByTestId('Rejected')).toHaveCount(0);
      await expect(page.getByTestId('VoiceSuggestions').locator(first)).toHaveCount(1);
      // «Es X» makes it a reference.
      await page.locator(first).getByTestId('ConfirmSuggestion').click();
      await expect(page.getByTestId('ReferencesLine')).toHaveText(es ? '6 referencias' : '6 references');
      await page.getByTestId('ToggleReferences').click();
      await expect(page.getByTestId('ReferenceRow')).toHaveCount(6);
      await page.getByTestId('VoiceReferences').locator(first).getByTestId('RemoveReference').click();
      await expect(page.getByTestId('ReferenceRow')).toHaveCount(5);
      // «Es X, con ruido» (D92) and «No está claro» (D91) leave the list with their own note and «Deshacer».
      const noisy = `[data-phrase="${await page.getByTestId('SuggestionRow').first().getAttribute('data-phrase')}"]`;
      await page.locator(noisy).getByTestId('NoisySuggestion').click();
      await expect(page.getByTestId('Rejected')).toContainText(es ? 'con ruido' : 'noisy');
      await expect(page.getByTestId('VoiceSuggestions').locator(noisy)).toHaveCount(0);
      await page.getByTestId('UndoReject').click();
      await expect(page.getByTestId('VoiceSuggestions').locator(noisy)).toHaveCount(1);
      await page.locator(noisy).getByTestId('UnclearSuggestion').click();
      await expect(page.getByTestId('Rejected')).toContainText(es ? 'No está claro' : 'Unclear');
      await page.getByTestId('UndoReject').click();
      await expect(page.getByTestId('Rejected')).toHaveCount(0);
      await expect(page.getByTestId('VoiceSuggestions').locator(noisy)).toHaveCount(1);

      // «Fijarla a mano» shows the five steps; a step fixes the values; «Volver a automática» undoes it (D91).
      await page.getByTestId('VoiceFix').click();
      await expect(page.getByTestId('VoiceManual')).toBeVisible();
      await page.getByTestId('VoiceStep_strict').click();
      await expect(page.getByTestId('VoiceStep_strict')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('VoiceValues')).toContainText(es ? 'fijada a mano · parecido mínimo 40 % · ventaja 13 %' : 'set by hand · minimum similarity 40 % · lead 13 %');
      await expect(page.getByTestId('VoiceEntry').filter({ hasText: 'Mando' })).toContainText(es ? 'exigencia estricta' : 'strict strictness');
      // «Personalizar»: a slider is saved 400 ms after it stops, and the step no longer matches («personalizada»).
      await page.getByTestId('VoiceCustomize').click();
      await expect(page.getByTestId('VoiceSliders')).toBeVisible();
      await page.getByTestId('VoiceSimilarity').focus();
      await page.keyboard.press('ArrowRight');
      await page.keyboard.press('ArrowRight');
      await expect(page.getByTestId('VoiceValues')).toContainText('42 %');
      await expect(page.getByTestId('VoiceEntry').filter({ hasText: 'Mando' })).toContainText(es ? 'exigencia personalizada' : 'custom strictness', { timeout: 5_000 });
      await expect(page.getByTestId('VoiceStep_strict')).toHaveAttribute('aria-checked', 'false');
      await shot(page, `56A-meter-manual-${language}`);
      await page.getByTestId('VoiceAutomatic').click();
      await expect(page.getByTestId('VoiceManual')).toHaveCount(0);
      await expect(page.getByTestId('VoiceValues')).toContainText(es ? 'automática' : 'Automatic');

      // Rename and remove from «⋯», as in the desktop.
      await page.getByTestId('VoiceMenu').click();
      await page.getByTestId('VoiceMenuRename').click();
      await page.getByTestId('VoiceNameBox').fill('Cara Dune');
      await page.getByTestId('VoiceNameConfirm').click();
      await expect(page.getByTestId('VoiceNameError')).toBeVisible();
      await page.getByTestId('VoiceNameBox').fill('Din Djarin');
      await page.getByTestId('VoiceNameConfirm').click();
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText('Din Djarin');
      await page.getByTestId('VoiceEntry').filter({ hasText: 'Cara Dune' }).click();
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText('Cara Dune');
      await expect(page.getByTestId('VoiceMeterText')).toContainText(es ? 'Le faltan 2 referencias' : 'It needs 2 more references');
      await page.getByTestId('VoiceMenu').click();
      await page.getByTestId('VoiceMenuRemove').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('VoiceEntry')).toHaveCount(1);
      // «Añadir personaje».
      await page.getByTestId('AddCharacter').click();
      await page.getByTestId('VoiceNameBox').fill('Grogu');
      await page.getByTestId('VoiceNameConfirm').click();
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText('Grogu');
      await expect(page.getByTestId('VoiceEntry')).toHaveCount(2);
    } finally {
      await clipper.stop();
    }
  });

  test(`voices (${language}): the single-voice question, «Cambiar la respuesta», and two tabs on one project`, async ({ page, context }) => {
    const clipper = await startClipper('voices', language);
    try {
      await page.goto(clipper.launch);
      await openVoices(page);
      // 52 A (D85): three samples and «¿Todo el audio de esta fuente es de…?».
      await page.getByTestId('QuestionEntry').click();
      await expect(page.getByTestId('VoicesQuestion')).toBeVisible();
      await expect(page.getByTestId('VoicesPanelTitle')).toContainText('Entrevista');
      await expect(page.getByTestId('QuestionSample')).toHaveCount(3);
      await expect(page.getByTestId('QuestionYes')).toBeDisabled();
      await shot(page, `52A-question-${language}`);
      await page.getByTestId('QuestionName').fill('Pedro Pascal');
      await expect(page.getByTestId('QuestionYes')).toContainText('Pedro Pascal');
      await page.getByTestId('QuestionYes').click();
      // The answered character shows, with the source answered whole and «Cambiar la respuesta».
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText('Pedro Pascal');
      await expect(page.getByTestId('AnsweredRow')).toHaveCount(1);
      await expect(page.getByTestId('QuestionEntry')).toHaveCount(0);
      await page.getByTestId('ChangeAnswer').click();
      await expect(page.getByTestId('QuestionEntry')).toHaveCount(1);
      // «No, hay más voces»: its samples join «Muestras por asignar».
      await page.getByTestId('QuestionEntry').click();
      await page.getByTestId('QuestionNo').click();
      await expect(page.getByTestId('QuestionEntry')).toHaveCount(0);
      await expect(page.getByTestId('PoolEntry')).toHaveAttribute('aria-pressed', 'true');

      // D160: two tabs on one project move together.
      const second = await context.newPage();
      await second.goto(clipper.web);
      await openVoices(second);
      const sample = page.getByTestId('SampleRow').filter({ hasNot: page.locator('[aria-pressed="true"]') }).first();
      const one = `[data-phrase="${await sample.getAttribute('data-phrase')}"]`;
      await page.locator(one).getByTestId('ChipMixed').click();
      await expect(second.locator(one).getByTestId('ChipMixed')).toHaveAttribute('aria-pressed', 'true', { timeout: 10_000 });
      // What is being typed in one tab stays when the other answers.
      const other = second.getByTestId('SampleRow').filter({ hasNot: second.locator('[aria-pressed="true"]') }).nth(1);
      const otherRow = second.locator(`[data-phrase="${await other.getAttribute('data-phrase')}"]`);
      await otherRow.getByTestId('ChipOther').click();
      await otherRow.getByTestId('NewCharacterName').fill('Kuiil');
      await page.locator(one).getByTestId('ChipMixed').click();
      await expect(second.locator(one).getByTestId('ChipMixed')).toHaveAttribute('aria-pressed', 'false', { timeout: 10_000 });
      await expect(otherRow.getByTestId('NewCharacterName')).toHaveValue('Kuiil');
      await second.close();
    } finally {
      await clipper.stop();
    }
  });

  test(`voices (${language}): the audio models missing (51 sheet, case 2)`, async ({ page }) => {
    const clipper = await startClipper('sources', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Escape from Tarkov' }).click();
      await page.getByTestId('ProjectTabVoices').click();
      await expect(page.getByTestId('VoicesModelsMissing')).toBeVisible();
      await expect(page.getByTestId('VoicesPoolState')).toBeVisible();
      await page.getByTestId('VoicesShowModels').click();
      await expect(page.getByTestId('NavModels')).toHaveClass(/on/);
    } finally {
      await clipper.stop();
    }
  });
}
