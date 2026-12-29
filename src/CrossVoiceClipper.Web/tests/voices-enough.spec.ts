// D314 (264 A and C, 265): when a character has enough answers, in the browser: the box at the foot of its page, the bars of steps in the
// list, how many characters are ready, and where each button goes. Against the «voices» scenario: Mando with five references, Cara Dune
// with one.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

type Detail = { voice: { id: string; references: number; enough: string }; suggestions: { id: string; text: string }[] };

/** Confirms phrases that are the character's, as on the cards, until it needs no more answers. */
async function confirmUntilEnough(page: Page, name: string, says: string): Promise<{ references: number; enough: string }> {
  return await page.evaluate(async ([who, lines]) => {
    const read = async (path: string) => await (await fetch(path)).json();
    const project = ((await read('/api/projects')) as { id: string; name: string }[]).find(p => p.name === 'Mandalorian')!.id;
    const voice = ((await read(`/api/projects/${project}/voices`)) as { voices: { id: string; name: string }[] }).voices.find(v => v.name === who)!.id;
    const theirs = new RegExp(lines!);
    for (let i = 0; ; i++) {
      const detail = (await read(`/api/projects/${project}/voices/${voice}`)) as Detail;
      const state = { references: detail.voice.references, enough: detail.voice.enough };
      if (i === 30 || !['Missing', 'More', 'Almost'].includes(state.enough)) return state;
      const pool = ((await read(`/api/projects/${project}/voices?pool=200`)) as { pool: { id: string; text: string; label: string | null }[] }).pool;
      const phrase = detail.suggestions.find(p => theirs.test(p.text)) ?? pool.find(p => p.label === null && theirs.test(p.text));
      if (!phrase) return state;
      await fetch(`/api/projects/${project}/phrases/${phrase.id}/label`, {
        method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ kind: 'Voice', voiceId: voice, newVoiceName: null }),
      });
    }
  }, [name, says]);
}

const Mando = 'This is the way|I have spoken|Weapons are part|bring you in warm|Stay close kid|Bad news|bounty hunter today|need to go now|Where is the child|not how this works';
const Cara = 'could use a drink|I am retired|Let me handle this|Nice shot|Stay behind me';

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`voices (${language}): when a character needs no more answers, which one is next, and every one ready (D314)`, async ({ page }) => {
    const clipper = await startClipper('voices', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await page.getByTestId('ProjectTabVoices').click();
      const mando = page.getByTestId('VoiceEntry').filter({ hasText: 'Mando' });
      const cara = page.getByTestId('VoiceEntry').filter({ hasText: 'Cara Dune' });
      const title = page.getByTestId('VoiceStopTitle');

      // Recognized with five of ten: its steps, and no character ready yet.
      await mando.click();
      await expect(title).toHaveText(es ? 'Sigue: 5 de 10 referencias' : 'Keep going: 5 of 10 references');
      await expect(mando).toContainText(es ? '5 de 10 referencias' : '5 of 10 references');
      await expect(mando.getByTestId('VoiceSteps')).toHaveAttribute('data-done', '5');
      await expect(mando.getByTestId('VoiceSteps').locator('i')).toHaveCount(10);
      await expect(page.getByTestId('VoiceCountPhrases')).toBeVisible();
      await expect(page.getByTestId('VoiceCountOf')).toHaveText('Mando');
      await expect(page.getByTestId('VoiceLearningLabel')).toHaveText('50 %');
      await expect(page.getByTestId('VoiceStopGo')).toHaveCount(0);
      await expect(page.getByTestId('VoicesReady')).toHaveCount(0);
      await shot(page, `265-more-${language}`);

      // Not recognized yet: nothing to count.
      await cara.click();
      await expect(title).toHaveText(es ? 'A Cara Dune le faltan 2 referencias' : 'Cara Dune needs 2 more references');
      await expect(page.getByTestId('VoiceCountPhrases')).toHaveCount(0);

      // Mando has enough: the box says so, and both it and the list say who is next.
      expect((await confirmUntilEnough(page, 'Mando', Mando)).enough).toBe('Settled');
      await mando.click();
      await expect(title).toHaveText(es ? 'Ya puedes parar con Mando' : 'You can stop with Mando', { timeout: 10_000 });
      await expect(page.getByTestId('VoiceCount')).toHaveClass(/enough/);
      await expect(page.getByTestId('VoiceLearningLabel')).toHaveText('100 %');
      await expect(page.getByTestId('VoiceCountOf')).toHaveText('Mando');
      await expect(mando.getByTestId('VoiceEntryState')).toHaveText(es ? '✓ No necesita más' : '✓ Needs no more');
      await expect(mando.getByTestId('VoiceSteps')).toHaveAttribute('data-done', '10');
      await expect(cara.getByTestId('VoiceEntryState')).toHaveText(es ? '→ Sigue por aquí' : '→ Continue here');
      await expect(page.getByTestId('VoicesReady')).toContainText(es ? '1 de 2 personajes listos' : '1 of 2 characters ready');
      await expect(page.getByTestId('VoicesReady')).toContainText('Cara Dune');
      await shot(page, `264-enough-${language}`);

      // Enter on the button is the button's, not the card's.
      const go = page.getByTestId('VoiceStopGo');
      await expect(go).toHaveText(es ? 'Seguir con Cara Dune' : 'Continue with Cara Dune');
      await go.focus();
      await page.keyboard.press('Enter');
      await expect(page.getByTestId('VoicesPanelTitle')).toHaveText('Cara Dune');
      await expect(page.getByTestId('DeckDone')).toHaveCount(0);

      // Every character ready: «Ya puedes extraer», and it goes there.
      await confirmUntilEnough(page, 'Cara Dune', Cara);
      await expect(title).toHaveText(es ? 'Ya puedes extraer' : 'You can extract now', { timeout: 10_000 });
      await expect(page.getByTestId('VoiceStopText')).toHaveText(es ? 'Tus 2 personajes están listos.' : 'Your 2 characters are ready.');
      await expect(page.getByTestId('VoicesReady')).toContainText(es ? '2 de 2 personajes listos' : '2 of 2 characters ready');
      // The figures are everyone's now, and say so.
      await expect(page.getByTestId('VoiceCountOf')).toHaveText(es ? 'Todos los personajes' : 'All characters');
      await shot(page, `265-all-ready-${language}`);

      // Above the samples the list has no foot; the box stays whole.
      await page.setViewportSize({ width: 1000, height: 1700 });
      await expect(page.getByTestId('VoicesTab')).toHaveAttribute('data-layout', 'stacked');
      await expect(page.getByTestId('VoicesReady')).toHaveCount(0);
      await expect(go).toBeInViewport({ ratio: 1 });
      await shot(page, `264-vertical-${language}`);
      await page.setViewportSize({ width: 1600, height: 900 });
      await expect(go).toHaveText(es ? 'Ir a Extracción' : 'Go to Extraction');
      await go.click();
      await expect(page.getByTestId('ProjectTabExtraction')).toHaveAttribute('aria-selected', 'true');
      await page.getByTestId('ProjectTabVoices').click();
      await page.getByTestId('VoicesShowExtraction').click();
      await expect(page.getByTestId('ProjectTabExtraction')).toHaveAttribute('aria-selected', 'true');
    } finally {
      await clipper.stop();
    }
  });
}
