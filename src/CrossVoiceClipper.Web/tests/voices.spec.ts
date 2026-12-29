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

  test(`voices (${language}): the tab, its badge and pill, one sample at a time: answers that never move on, Confirmar y siguiente, Saltar, Anterior, Deshacer, the moment's phrases`, async ({ page }) => {
    const clipper = await startClipper('voices', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      // D160: Voces between Fuentes and Ajustes del proyecto, its badge in the warning color and the hero's «Voces por confirmar».
      // N2 (D212): «Compositor» joins between Biblioteca and Exportación.
      await expect(page.locator('[role="tab"]')).toHaveCount(8);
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
      // D315: no percentage here; the bar of the character's page has it.
      await expect(mando.getByTestId('VoiceEntryState')).toHaveText(es ? '✓ Se reconoce · aprendiendo' : '✓ Recognized · learning');
      await expect(page.getByTestId('VoiceEntry').filter({ hasText: 'Cara Dune' }).getByTestId('VoiceEntryState')).toHaveText(es ? '● Faltan muestras' : '● Needs more samples');
      await shot(page, `51A-voices-${language}`);

      // D224 (165 B2): one sample at a time. Its moment's video on the left, prepared and paused; on the right «Este momento», every
      // phrase of those seconds in time order with the sample's own row highlighted and its answers numbered.
      const deck = page.getByTestId('Deck');
      const card = page.getByTestId('DeckCard');
      const video = page.getByTestId('MomentVideo');
      const confirm = page.getByTestId('DeckConfirm');
      await expect(card).toBeVisible();
      await expect(page.getByTestId('DeckProgress')).toHaveText(new RegExp((es ? '^Muestras por asignar · 1 de ' : '^Samples to assign · 1 of ') + '\\d+$'));
      await expect(video).toHaveAttribute('src', /^\/api\/projects\/[0-9a-f-]+\/sources\/items\/[0-9a-f-]+\/moment\/video\?start=\d+&end=\d+$/);
      expect(await video.evaluate(v => (v as HTMLVideoElement).paused)).toBe(true);
      await expect(page.getByTestId('MomentPhrasesCount')).toContainText(es ? 'frases, en orden' : 'phrases, in order');
      await expect(page.getByTestId('MomentPhrase').first()).toBeVisible();
      await expect(confirm).toBeDisabled();
      await shot(page, `165B2-sample-${language}`);
      const firstId = await card.getAttribute('data-phrase');

      // Answering never changes the card: key 2 is the second character, a second press clears it; key 4 is «No es de la lista».
      const answers = card.locator('.deck-answer');
      await page.keyboard.press('2');
      await expect(answers.nth(1)).toHaveAttribute('aria-pressed', 'true');
      await expect(confirm).toBeEnabled();
      await page.waitForTimeout(600);
      await expect(card).toHaveAttribute('data-phrase', firstId!);
      await page.keyboard.press('2');
      await expect(answers.nth(1)).toHaveAttribute('aria-pressed', 'false');
      await expect(confirm).toBeDisabled();
      await page.keyboard.press('4');
      await expect(card.getByTestId('CardAnswerNotListed')).toHaveAttribute('aria-pressed', 'true');
      await expect(card).toHaveAttribute('data-phrase', firstId!);

      // Another phrase of the moment: ▶ moves the video to its start and plays it; its answer is saved and does not move on either.
      const section = page.getByTestId('MomentPhrases');
      const neighbourId = await page.getByTestId('MomentPhrase').filter({ hasNot: page.locator('[aria-pressed="true"]') }).first().getAttribute('data-moment-phrase');
      const neighbour = section.locator(`[data-moment-phrase="${neighbourId}"]`);
      const offset = Math.max(0, (Number(await neighbour.getAttribute('data-start')) - Number(await section.getAttribute('data-window-start'))) / 1000);
      await neighbour.getByTestId('PhrasePlay').click();
      await expect.poll(() => video.evaluate(v => !(v as HTMLVideoElement).paused)).toBe(true);
      const at = await video.evaluate(v => (v as HTMLVideoElement).currentTime);
      expect(at).toBeGreaterThanOrEqual(offset - 0.05);
      expect(at).toBeLessThan(offset + 2);
      await page.getByTestId('MomentPlayPause').click();
      await expect.poll(() => video.evaluate(v => (v as HTMLVideoElement).paused)).toBe(true);
      await neighbour.getByTestId('ChipMixed').click();
      await expect(neighbour.getByTestId('ChipMixed')).toHaveAttribute('aria-pressed', 'true');
      await page.waitForTimeout(800);
      await expect(neighbour.getByTestId('ChipMixed')).toHaveAttribute('aria-pressed', 'true');
      await expect(card).toHaveAttribute('data-phrase', firstId!);
      await neighbour.getByTestId('ChipMixed').click();
      await expect(neighbour.getByTestId('ChipMixed')).toHaveAttribute('aria-pressed', 'false');

      // n2.14: two other phrases answered one right after the other both show answered at once and stay answered through the refreshes
      // that follow (a load of the phrases already on its way never takes an answer back), and are stored.
      const open = page.getByTestId('MomentPhrase').filter({ hasNot: page.locator('[aria-pressed="true"]') });
      expect(await open.count()).toBeGreaterThanOrEqual(2);
      const pair = [await open.nth(0).getAttribute('data-moment-phrase'), await open.nth(1).getAttribute('data-moment-phrase')]
        .map(phraseId => section.locator(`[data-moment-phrase="${phraseId}"]`).getByTestId('ChipMixed'));
      await pair[0]!.click();
      await pair[1]!.click();
      for (let i = 0; i < 40; i++) {
        expect(await pair[0]!.getAttribute('aria-pressed'), `the first answer after ${i * 50} ms`).toBe('true');
        expect(await pair[1]!.getAttribute('aria-pressed'), `the second answer after ${i * 50} ms`).toBe('true');
        await page.waitForTimeout(50);
      }
      const momentProject = (await video.getAttribute('src'))!.split('/')[3];
      const cardPhrase = (await (await page.request.get(new URL(`/api/projects/${momentProject}/voices?pool=24`, page.url()).href)).json()) as { pool: { id: string; itemId: string; startMs: number; endMs: number }[] };
      const shown = cardPhrase.pool.find(p => p.id === firstId)!;
      const stored = (await (await page.request.get(new URL(`/api/projects/${momentProject}/sources/items/${shown.itemId}/moment/phrases?start=${shown.startMs}&end=${shown.endMs}`, page.url()).href)).json()) as { phrases: { id: string; label: string | null }[] };
      for (const chip of pair) {
        const phraseId = await chip.locator('xpath=ancestor::*[@data-moment-phrase][1]').getAttribute('data-moment-phrase');
        expect(stored.phrases.find(p => p.id === phraseId)?.label).toBe('Mixed');
        await chip.click();
        await expect(chip).toHaveAttribute('aria-pressed', 'false');
      }

      // Enter confirms: the next card is the first of the Engine's list after the answer, with its own moment, paused.
      const firstSrc = await video.getAttribute('src');
      const firstText = await page.getByTestId('DeckCardText').innerText();
      await page.keyboard.press('Enter');
      await expect(card).not.toHaveAttribute('data-phrase', firstId!);
      const secondId = await card.getAttribute('data-phrase');
      const project = firstSrc!.split('/')[3];
      const pool = (await (await page.request.get(new URL(`/api/projects/${project}/voices?pool=24`, page.url()).href)).json()) as { pool: { id: string; label: string | null }[] };
      expect(secondId).toBe(pool.pool.find(p => p.label === null && p.id !== firstId)!.id);
      await expect(page.getByTestId('DeckProgress')).toContainText(es ? ' · 2 de ' : ' · 2 of ');
      await expect(video).not.toHaveAttribute('src', firstSrc!);
      expect(await video.evaluate(v => (v as HTMLVideoElement).paused)).toBe(true);
      await expect(page.getByTestId('DeckDone')).toContainText((es ? 'Hecho: ' : 'Done: ') + firstText + ' → ' + (es ? 'No es de la lista' : 'Not on the list'));
      await expect(confirm).toBeDisabled();

      // «Saltar» (→) moves on without answering; «Anterior» (←) comes back.
      await page.keyboard.press('ArrowRight');
      await expect(card).not.toHaveAttribute('data-phrase', secondId!);
      const thirdId = await card.getAttribute('data-phrase');
      await page.getByTestId('DeckSkip').click();
      await expect(card).not.toHaveAttribute('data-phrase', thirdId!);
      await page.getByTestId('DeckPrevious').click();
      await expect(card).toHaveAttribute('data-phrase', thirdId!);
      await page.keyboard.press('ArrowLeft');
      await expect(card).toHaveAttribute('data-phrase', secondId!);

      // «Deshacer» takes the confirmed card back, without its answer.
      await page.getByTestId('DeckUndo').click();
      await expect(card).toHaveAttribute('data-phrase', firstId!);
      await expect(card.getByTestId('CardAnswerNotListed')).toHaveAttribute('aria-pressed', 'false');
      await expect(confirm).toBeDisabled();

      // «+ Otro personaje»: a name a file cannot hold says why at the field, Escape cancels, a new name creates the character with this
      // sample (an existing character's name would use that character, §11). A key typed in the name answers nothing.
      await card.getByTestId('CardAnswerAdd').click();
      await card.getByTestId('NewCharacterName').fill('CON');
      await card.getByTestId('NewCharacterName').press('Enter');
      await expect(card.getByTestId('NewCharacterError')).toBeVisible();
      await card.getByTestId('NewCharacterName').press('Escape');
      await expect(card.getByTestId('NewCharacterName')).toHaveCount(0);
      await expect(page.getByTestId('Reconnecting')).toHaveCount(0);
      await card.getByTestId('CardAnswerAdd').click();
      await card.getByTestId('NewCharacterName').press('4');
      await expect(card.getByTestId('CardAnswerNotListed')).toHaveAttribute('aria-pressed', 'false');
      await card.getByTestId('NewCharacterName').fill('Greef Karga');
      await card.getByTestId('NewCharacterName').press('Enter');
      await expect(page.getByTestId('VoiceEntry')).toHaveCount(3);
      await expect(page.getByTestId('VoicesBadge')).toHaveText('3');
      await expect(card.getByTestId('CardAnswerCharacter').filter({ hasText: 'Greef Karga' })).toHaveAttribute('aria-pressed', 'true');
      await expect(card).toHaveAttribute('data-phrase', firstId!);

      // «Reproducir» plays the moment's video, «Pausa» stops it.
      await page.getByTestId('MomentPlayPause').click();
      await expect.poll(() => video.evaluate(v => !(v as HTMLVideoElement).paused)).toBe(true);
      await page.getByTestId('MomentPlayPause').click();
      await expect.poll(() => video.evaluate(v => (v as HTMLVideoElement).paused)).toBe(true);
      await expect(deck).toBeVisible();
    } finally {
      await clipper.stop();
    }
  });

  test(`voices (${language}): a character's suggestions one at a time, references, meter and strictness; rename and remove`, async ({ page }) => {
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
      // D224: the suggestions one at a time, the references folded to one line.
      const card = page.getByTestId('DeckCard');
      await expect(card).toBeVisible();
      await expect(page.getByTestId('DeckProgress')).toHaveText(new RegExp((es ? '^Sugerencias de Mando · 1 de ' : '^Suggestions for Mando · 1 of ') + '\\d+$'));
      await expect(page.getByTestId('ReferencesLine')).toHaveText(es ? '5 referencias' : '5 references');
      await expect(page.getByTestId('ReferenceRow')).toHaveCount(0);
      // The suggested character's four quick answers, then the project's other characters and «+ Otro personaje».
      await expect(card.locator('.deck-answer')).toHaveCount(6);
      await expect(card.getByTestId('CardAnswerYes')).toContainText(es ? 'Es Mando' : "It's Mando");
      await expect(card.getByTestId('CardAnswerCharacter')).toHaveCount(1);
      await expect(card.getByTestId('CardAnswerCharacter').filter({ hasText: 'Mando' })).toHaveCount(0);
      await expect(card.getByTestId('CardAnswerAdd')).toBeVisible();
      // The phrase may be another character's: answering it so keeps the card, and a second click takes the answer back.
      await card.getByTestId('CardAnswerCharacter').click();
      await expect(card.getByTestId('CardAnswerCharacter')).toHaveAttribute('aria-pressed', 'true');
      await expect(card.getByTestId('CardAnswerYes')).toHaveAttribute('aria-pressed', 'false');
      await expect(page.getByTestId('DeckConfirm')).toBeEnabled();
      await card.getByTestId('CardAnswerCharacter').click();
      await expect(card.getByTestId('CardAnswerCharacter')).toHaveAttribute('aria-pressed', 'false');
      await expect(page.getByTestId('ReferencesLine')).toHaveText(es ? '5 referencias' : '5 references');
      await shot(page, `51-character-${language}`);
      // Key 1 is «Es Mando»: a reference at once, on the same card; «Confirmar y siguiente» moves on and «Deshacer» takes it back.
      const id = await card.getAttribute('data-phrase');
      await page.keyboard.press('1');
      await expect(card.getByTestId('CardAnswerYes')).toHaveAttribute('aria-pressed', 'true');
      await expect(page.getByTestId('ReferencesLine')).toHaveText(es ? '6 referencias' : '6 references');
      await expect(card).toHaveAttribute('data-phrase', id!);
      await page.getByTestId('ToggleReferences').click();
      await expect(page.getByTestId('ReferenceRow')).toHaveCount(6);
      await page.getByTestId('ToggleReferences').click();
      await page.getByTestId('DeckConfirm').click();
      await expect(page.getByTestId('DeckDone')).toBeVisible();
      await expect(page.locator(`[data-testid="DeckCard"][data-phrase="${id}"]`)).toHaveCount(0);
      await page.getByTestId('DeckUndo').click();
      await expect(card).toHaveAttribute('data-phrase', id!);
      await expect(page.getByTestId('ReferencesLine')).toHaveText(es ? '5 referencias' : '5 references');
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

  // D307 (261 A, 262). «Kid» is only said to someone: Mando says «Stay close kid» twice in each episode, and the others talk around it.
  test(`voices (${language}): a new character is looked for where their name is said, until their voice is recognized`, async ({ page }) => {
    const clipper = await startClipper('voices', language);
    try {
      await page.goto(clipper.launch);
      await openVoices(page);
      await page.evaluate(async () => {
        const projects = await (await fetch('/api/projects')).json() as { id: string; name: string }[];
        await fetch(`/api/projects/${projects.find(p => p.name === 'Mandalorian')!.id}/voices`, {
          method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ name: 'Mr. Kid' }),
        });
      });
      const entry = page.getByTestId('VoiceEntry').filter({ hasText: 'Mr. Kid' });
      const looked = es ? '● Se busca donde dicen su nombre' : '● Looking where their name is said';
      await expect(entry.getByTestId('VoiceEntryState')).toHaveText(looked);
      await entry.click();
      const search = page.getByTestId('NameSearch');
      const toggle = page.getByTestId('NameSearchSwitch');
      const text = page.getByTestId('NameSearchText');
      const card = page.getByTestId('DeckCard');
      await expect(toggle).toBeChecked();
      await expect(text).toHaveText(es ? 'Dicen «Kid» 4 veces en 2 archivos. Primero, la voz que más se repite cerca de su nombre.'
        : '“Kid”: said 4 times in 2 files. First, the voice that comes back most near the name.');
      await expect(page.getByTestId('NameSearchNames').locator('.pill')).toHaveText(['Kid']);
      await expect(card.locator('.pill')).toHaveText(es ? /^Voz repetida en 2 archivos$/ : /^Voice repeated in 2 files$/);
      // D308: every row offers the characters in the card's order, the page's own first, though it is the last of the project.
      const others = (await card.getByTestId('CardAnswerCharacter').allTextContents()).map(text => text.replace(/^\d+\s*/, ''));
      expect(others.length).toBeGreaterThan(1);
      const rows = page.getByTestId('MomentPhrase');
      await expect(rows.first()).toBeVisible();
      for (let i = 0; i < await rows.count(); i++) await expect(rows.nth(i).getByTestId('SpeakerChip')).toHaveText(['Mr. Kid', ...others]);

      // Every card says where the name is said: marked in its phrase of the moment, or under the card when that phrase is not among them.
      let marked = 0, told = 0;
      for (let i = 0; i < 8 && await card.count() > 0; i++) {
        await expect(page.getByTestId('SaidName').or(page.getByTestId('DeckCardSaid'))).toHaveCount(1);
        if (await page.getByTestId('SaidName').count() === 1) {
          await expect(page.getByTestId('SaidName')).toHaveText('kid');
          await expect(page.getByTestId('MomentPhrase').filter({ has: page.getByTestId('SaidName') })).toContainText(es ? 'aquí dicen su nombre' : 'their name is said here');
          if (marked++ === 0) await shot(page, `261A-name-search-${language}`);
        } else {
          await expect(page.getByTestId('DeckCardSaid')).toContainText(es ? /^Dicen su nombre en \d+:\d+: «Stay close kid/ : /^Their name is said at \d+:\d+: “Stay close kid/);
          told++;
        }
        const id = await card.getAttribute('data-phrase');
        await page.getByTestId('DeckSkip').click();
        await expect(page.locator(`[data-testid="DeckCard"][data-phrase="${id}"]`)).toHaveCount(0);
      }
      expect(marked).toBeGreaterThan(0);
      expect(marked + told).toBeGreaterThan(2);

      // Another name: its × takes one out, Enter adds what is written, and the cards are the new name's.
      await page.getByTestId('NameSearchChange').click();
      await page.getByTestId('NameSearchNew').fill('drink');
      await page.getByTestId('NameSearchNew').press('Enter');
      await expect(page.getByTestId('NameSearchRemove')).toHaveText(['Kid', 'drink']);
      await shot(page, `262-change-the-name-${language}`);
      await page.getByTestId('NameSearchRemove').first().click();
      await page.getByTestId('NameSearchSave').click();
      await expect(page.getByTestId('NameSearchNames').locator('.pill')).toHaveText(['drink']);
      await expect(card).toBeVisible();
      await expect(page.getByTestId('SaidName').or(page.getByTestId('DeckCardSaid'))).toContainText('drink');

      // Nobody says it: that is said, and the samples are a click away. Written and saved without Enter.
      await page.getByTestId('NameSearchChange').click();
      await page.getByTestId('NameSearchRemove').click();
      await page.getByTestId('NameSearchNew').fill('Zorn');
      await page.getByTestId('NameSearchSave').click();
      await expect(text).toContainText(es ? 'Nadie dice «Zorn» en los archivos preparados.' : 'Nobody says “Zorn” in the prepared files.');
      await expect(page.getByTestId('DeckEmpty')).toBeVisible();
      await shot(page, `262-nobody-${language}`);
      await page.getByTestId('NameSearchSamples').click();
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText(es ? 'Muestras por asignar' : 'Samples to assign');
      await entry.click();

      // Without names, its own again; Enter on «Guardar» saves them, and what the deck does with Enter waits.
      await page.getByTestId('NameSearchChange').click();
      await page.getByTestId('NameSearchRemove').click();
      await expect(page.getByTestId('NameSearchNew')).toBeFocused();
      await page.keyboard.press('Tab');
      await expect(page.getByTestId('NameSearchSave')).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(page.getByTestId('NameSearchNames').locator('.pill')).toHaveText(['Kid']);
      await expect(card).toBeVisible();

      // With the fifth name the keyboard goes to «Guardar», and a digit answers nothing. Its own left as they were are not saved as mine.
      await page.getByTestId('NameSearchChange').click();
      for (const name of ['one', 'two', 'three', 'four']) {
        await page.getByTestId('NameSearchNew').fill(name);
        await page.getByTestId('NameSearchNew').press('Enter');
      }
      await expect(page.getByTestId('NameSearchNew')).toHaveCount(0);
      await expect(page.getByTestId('NameSearchSave')).toBeFocused();
      await page.keyboard.press('1');
      await expect(card.getByTestId('CardAnswerYes')).toHaveAttribute('aria-pressed', 'false');
      for (let left = 5; left > 1; left--) await page.getByTestId('NameSearchRemove').last().click();
      await expect(page.getByTestId('NameSearchNew')).toBeFocused();
      const saves: string[] = [];
      page.on('request', request => { if (/\/named$/.test(request.url())) saves.push(request.url()); });
      await page.getByTestId('NameSearchSave').click();
      await expect(page.getByTestId('NameSearchNames').locator('.pill')).toHaveText(['Kid']);
      expect(saves).toEqual([]);

      // Off by hand; one that cannot be saved stays as it was; on again, and the keys still answer the card.
      await page.route(/\/named$/, route => route.abort());
      await search.locator('.toggle-row').click();
      await expect(page.getByTestId('NameSearchError')).toBeVisible();
      await expect(toggle).toBeChecked();
      await page.unrouteAll({ behavior: 'ignoreErrors' });
      await search.locator('.toggle-row').click();
      await expect(toggle).not.toBeChecked();
      await expect(text).toHaveText(es ? 'Apagado: sus sugerencias salen solo de las muestras que le asignes.' : 'Off: their suggestions come only from the samples you assign them.');
      await expect(page.getByTestId('DeckEmpty')).toBeVisible();
      await expect(entry.getByTestId('VoiceEntryState')).toHaveText(es ? 'Asígnale muestras' : 'Assign it samples');
      await shot(page, `262-off-${language}`);
      await search.locator('.toggle-row').click();
      await expect(card).toBeVisible();
      await expect(entry.getByTestId('VoiceEntryState')).toHaveText(looked);

      // Three confirmed: the voice is recognized, and the search turns itself off.
      for (let i = 1; i <= 3; i++) {
        await expect(card).toBeVisible();
        const id = await card.getAttribute('data-phrase');
        await page.keyboard.press('1');
        await expect(card.getByTestId('CardAnswerYes')).toHaveAttribute('aria-pressed', 'true');
        await expect(page.getByTestId('ReferencesLine')).toHaveText(es ? (i === 1 ? '1 referencia' : `${i} referencias`) : (i === 1 ? '1 reference' : `${i} references`));
        await page.keyboard.press('Enter');
        await expect(page.locator(`[data-testid="DeckCard"][data-phrase="${id}"]`)).toHaveCount(0);
        await expect(page.getByTestId('Deck')).toHaveAttribute('aria-busy', 'false');
      }
      await expect(toggle).not.toBeChecked();
      await expect(text).toHaveText(es ? 'Apagado: su voz ya se reconoce, y sus sugerencias salen de ella. Puedes volver a encenderlo.'
        : 'Off: their voice is recognized now, and their suggestions come from it. You can turn it on again.');
      await expect(entry.getByTestId('VoiceEntryState')).toContainText(es ? 'Se reconoce' : 'Recognized');
      await shot(page, `262-off-by-itself-${language}`);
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
      // Both tabs, opened on the same list, show the same first card (the first tab's deck kept the card it had before the interview's
      // samples joined, so it opens again); an answer in one shows in the other, which keeps its card and what is being typed in it.
      await page.goto(clipper.web);
      await openVoices(page);
      const id = await page.getByTestId('DeckCard').getAttribute('data-phrase');
      const twin = second.locator(`[data-testid="DeckCard"][data-phrase="${id}"]`);
      await expect(twin).toBeVisible();
      await page.getByTestId('DeckCard').getByTestId('CardAnswerMixed').click();
      await expect(twin.getByTestId('CardAnswerMixed')).toHaveAttribute('aria-pressed', 'true', { timeout: 10_000 });
      await twin.getByTestId('CardAnswerAdd').click();
      await twin.getByTestId('NewCharacterName').fill('Kuiil');
      await page.getByTestId('DeckCard').getByTestId('CardAnswerMixed').click();
      await expect(twin.getByTestId('CardAnswerMixed')).toHaveAttribute('aria-pressed', 'false', { timeout: 10_000 });
      await expect(twin.getByTestId('NewCharacterName')).toHaveValue('Kuiil');
      await second.close();
    } finally {
      await clipper.stop();
    }
  });

  test(`voices (${language}): a voice I keep saying «No» to (225 A2): offered with its moment's video, named, undone, set aside`, async ({ page }) => {
    const clipper = await startClipper('voices', language);
    try {
      await page.goto(clipper.launch);
      await openVoices(page);
      await expect(page.getByTestId('NewVoiceEntry')).toHaveCount(0);
      // D278: three or more «No» to Greef in both episodes (the scenario gave two).
      await page.evaluate(async () => {
        const projects = await (await fetch('/api/projects')).json() as { id: string; name: string }[];
        const id = projects.find(p => p.name === 'Mandalorian')!.id;
        const voices = await (await fetch(`/api/projects/${id}/voices?pool=200`)).json() as { pool: { id: string; text: string; label: string | null }[] };
        for (const phrase of voices.pool.filter(p => p.label === null && /Good to see you|Half up front|Take the puck/.test(p.text)))
          await fetch(`/api/projects/${id}/phrases/${phrase.id}/label`, {
            method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ kind: 'Other', voiceId: null, newVoiceName: null }),
          });
      });
      const entry = page.getByTestId('NewVoiceEntry');
      await expect(entry).toHaveCount(1, { timeout: 10_000 });
      await expect(entry).toContainText(es ? 'Una voz que sigues rechazando' : 'A voice you keep turning down');
      await expect(entry.getByTestId('VoiceEntryState')).toHaveText(es ? '● ¿Es un personaje?' : '● Is it a character?');
      await entry.click();
      await expect(page.getByTestId('VoicesNewVoice')).toBeVisible();
      await expect(page.getByTestId('VoicesPanelTitle')).toContainText(es ? 'Has dicho «No»' : 'You said «No»');
      // Its phrases with the moment's video, as the deck has it: the first one in the video, ▶ on another takes the video to it.
      const phrases = page.getByTestId('NewVoicePhrase');
      expect(await phrases.count()).toBeGreaterThanOrEqual(3);
      await expect(page.getByTestId('NewVoiceVideo')).toHaveAttribute('src', /\/moment\/video\?start=\d+&end=\d+$/);
      await expect(phrases.first()).toContainText(es ? 'en el vídeo' : 'in the video');
      const second = await phrases.nth(1).getAttribute('data-phrase');
      await phrases.nth(1).getByTestId('PhrasePlay').click();
      await expect(page.locator(`[data-testid="NewVoicePhrase"][data-phrase="${second}"]`)).toContainText(es ? 'en el vídeo' : 'in the video');
      await expect(page.getByTestId('NewVoiceCreate')).toBeDisabled();
      await shot(page, `225A2-new-voice-${language}`);

      // Named: a new character with its «No» as references, its page shown, and «Deshacer».
      await page.getByTestId('NewVoiceName').fill('Greef');
      await expect(page.getByTestId('NewVoiceCreate')).toContainText(es ? 'Crear personaje con estas' : 'Create the character with these');
      await page.getByTestId('NewVoiceCreate').click();
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText('Greef');
      await expect(page.getByTestId('NewVoiceNotice')).toContainText(es ? '«Greef» creado con sus' : '«Greef» created with its');
      await expect(page.getByTestId('NewVoiceEntry')).toHaveCount(0);
      await page.getByTestId('NewVoiceUndo').click();
      await expect(page.getByTestId('NewVoiceNotice')).toHaveCount(0);
      await expect(page.getByTestId('VoiceEntry').filter({ hasText: 'Greef' })).toHaveCount(0);
      await expect(page.getByTestId('NewVoiceEntry')).toHaveCount(1);

      // «No me interesa»: it leaves «Por confirmar».
      await page.getByTestId('NewVoiceEntry').click();
      await page.getByTestId('NewVoiceAside').click();
      await expect(page.getByTestId('NewVoiceEntry')).toHaveCount(0);
      await expect(page.getByTestId('PoolEntry')).toHaveAttribute('aria-pressed', 'true');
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

// D306: ▶ answered only once the card's video was there, and not at all while an answer was saved; what was pressed before was lost.
test('voices: one press of ▶ is enough before the video is there and while the answer is saved, and the next card is cut meanwhile', async ({ page }) => {
  const clipper = await startClipper('voices', 'es');
  try {
    const asked: string[] = [];
    let holdMoments: Promise<void> | null = null;
    let holdVoices: Promise<void> | null = null;
    await page.route(/\/sources\/items\/[0-9a-f-]+\/moment\?/, async route => {
      asked.push(route.request().url());
      if (holdMoments) await holdMoments;
      await route.continue().catch(() => {});
    });
    await page.route(/\/voices\?pool=/, async route => {
      if (holdVoices) await holdVoices;
      await route.continue().catch(() => {});
    });
    const gate = () => { let open = () => {}; const held = new Promise<void>(done => { open = done; }); return { held, open }; };
    await page.goto(clipper.launch);
    await openVoices(page);
    const card = page.getByTestId('DeckCard');
    const video = page.getByTestId('MomentVideo');
    const play = page.getByTestId('MomentPlayPause');
    const playing = () => video.evaluate(v => !(v as HTMLVideoElement).paused && (v as HTMLVideoElement).currentTime > 0);
    await expect(video).toBeVisible();

    // The next card's moment is asked for while this one is looked at, and passing to it asks for that same one.
    await expect.poll(() => new Set(asked).size).toBe(2);
    const ahead = asked[asked.length - 1]!;
    const src = await video.getAttribute('src');
    await page.getByTestId('DeckSkip').click();
    await expect(video).not.toHaveAttribute('src', src!);
    expect((await video.getAttribute('src'))!.split('?')[1]).toBe(ahead.split('?')[1]);
    await expect.poll(() => new Set(asked).size).toBe(3);

    // Pressed once before the video is there: the button says so at once, and it plays when it is. Pressed twice, it does not.
    let slow = gate();
    holdMoments = slow.held;
    await page.getByTestId('DeckSkip').click();
    await expect(video).toHaveCount(0);
    await expect(play).toHaveText('Reproducir');
    await play.click();
    await expect(play).toHaveText('Pausa');
    await play.click();
    await expect(play).toHaveText('Reproducir');
    await card.getByTestId('PhrasePlay').click();
    await expect(play).toHaveText('Pausa');
    slow.open();
    holdMoments = null;
    await expect.poll(playing).toBe(true);
    await expect(play).toHaveText('Pausa');
    await play.click();
    await expect(play).toHaveText('Reproducir');

    // Pressed while the answer is saved: it is the next card's.
    const before = await card.getAttribute('data-phrase');
    await page.keyboard.press('4');
    await expect(page.getByTestId('DeckConfirm')).toBeEnabled();
    await page.waitForTimeout(600);
    slow = gate();
    holdVoices = slow.held;
    await page.getByTestId('DeckConfirm').click();
    await expect(page.getByTestId('Deck')).toHaveAttribute('aria-busy', 'true');
    await play.click();
    await expect(play).toHaveText('Pausa');
    expect(await playing()).toBe(false);
    slow.open();
    holdVoices = null;
    await expect(card).not.toHaveAttribute('data-phrase', before!);
    await expect.poll(playing).toBe(true);

    // Not pressed, the next card stays paused, as always (D224).
    await page.getByTestId('DeckSkip').click();
    await expect(video).toBeVisible();
    await page.waitForTimeout(500);
    expect(await playing()).toBe(false);
    await expect(play).toHaveText('Reproducir');
  } finally {
    await clipper.stop();
  }
});

test('voices: what ▶ asked with no card left is not of the one that comes later, and a card passed is not waited for (D306)', async ({ page }) => {
  const clipper = await startClipper('voices', 'es');
  try {
    let only: string | null = null;
    let answered = false;
    let passing = 0;
    let holdVoices: Promise<void> | null = null;
    await page.route(/\/voices\?pool=/, async route => {
      if (holdVoices) await holdVoices;
      if (only === null) { await route.continue().catch(() => {}); return; }
      passing += 1;
      const response = await route.fetch().finally(() => { passing -= 1; });
      const data = await response.json();
      data.pool = data.pool.filter((p: { id: string }) => p.id === only).map((p: object) => answered ? { ...p, label: 'Mixed' } : p);
      data.poolMore = 0;
      await route.fulfill({ response, json: data });
    });
    let open = () => {};
    let holdMoments: Promise<void> | null = null;
    const given: string[] = [];
    page.on('requestfailed', request => { if (/\/moment\?/.test(request.url())) given.push(request.url()); });
    await page.route(/\/sources\/items\/[0-9a-f-]+\/moment\?/, async route => {
      if (holdMoments) await holdMoments;
      await route.continue().catch(() => {});
    });
    await page.goto(clipper.launch);
    await openVoices(page);
    const card = page.getByTestId('DeckCard');
    const video = page.getByTestId('MomentVideo');
    const play = page.getByTestId('MomentPlayPause');
    await expect(video).toBeVisible();

    // Passed while its video is on its way, its request is given up.
    holdMoments = new Promise<void>(done => { open = done; });
    await page.waitForTimeout(500);
    await page.getByTestId('DeckSkip').click();
    await expect(play).toBeVisible();
    await page.getByTestId('DeckSkip').click();
    const before = given.length;
    await page.getByTestId('DeckSkip').click();
    await expect.poll(() => given.length).toBeGreaterThan(before);
    open();
    holdMoments = null;
    await expect(video).toBeVisible();

    // The last card: ▶ pressed while its answer is saved asks for a next one there is not.
    only = await card.getAttribute('data-phrase');
    await card.getByTestId('CardAnswerMixed').click();
    await expect(page.getByTestId('DeckConfirm')).toBeEnabled();
    await page.waitForTimeout(600);
    answered = true;
    holdVoices = new Promise<void>(done => { open = done; });
    // A list asked for just before would serve the answer's too, without being held.
    await expect.poll(() => passing).toBe(0);
    await page.waitForTimeout(100);
    await page.getByTestId('DeckConfirm').click();
    await expect(page.getByTestId('Deck')).toHaveAttribute('aria-busy', 'true');
    await play.click();
    await expect(play).toHaveText('Pausa');
    open();
    holdVoices = null;
    await expect(card).toHaveCount(0);

    // Samples come later (another tab's answer reads the list again): the first one is shown paused (D224).
    const last = only;
    only = null;
    await page.evaluate(async phrase => {
      const projects = await (await fetch('/api/projects')).json() as { id: string; name: string }[];
      const id = projects.find(p => p.name === 'Mandalorian')!.id;
      await fetch(`/api/projects/${id}/phrases/${phrase}/label`, {
        method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ kind: 'Other', voiceId: null, newVoiceName: null }),
      });
    }, last);
    await expect(video).toBeVisible();
    await page.waitForTimeout(800);
    expect(await video.evaluate(v => (v as HTMLVideoElement).paused && (v as HTMLVideoElement).currentTime === 0)).toBe(true);
    await expect(play).toHaveText('Reproducir');
  } finally {
    await clipper.stop();
  }
});

