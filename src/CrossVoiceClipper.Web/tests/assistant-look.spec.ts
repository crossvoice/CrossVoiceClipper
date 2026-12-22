// M7.3 (D276, D277): the assistant looks at my project by itself, in its panel (222 A), against the «look» scenario: the «library» projects with a fake model at 32,768 tokens that
// looks at the open project with its tools (its clips, its characters, the guide) and answers. «hold-look» holds it after its first look, «hold-check» before it checks its answer.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

async function open(page: Page, clipper: Clipper) {
  await page.goto(clipper.launch);
  await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('AssistantTab').click();
  await expect(page.getByTestId('AssistantPanel')).toBeVisible();
}

async function ask(page: Page, text: string) {
  await page.getByTestId('AssistantInput').fill(text);
  await page.getByTestId('AssistantSend').click();
  await expect(page.getByTestId('AssistantInput')).toHaveValue('');
}

/** A line to the fixture Host, and the answer it prints. */
const say = (clipper: Clipper, line: string, answer?: string) => new Promise<void>(resolve => {
  if (answer) clipper.process.stdout!.on('data', (c: Buffer) => { if (c.toString().includes(answer)) resolve(); });
  clipper.process.stdin!.write(line + '\n');
  if (!answer) resolve();
});
const looks = (page: Page) => page.getByTestId('AssistantLooks').last();

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`assistant look (${language}): each look as it goes, «Parar», a last row while it thinks or checks, and the list under the answer`, async ({ page }) => {
    const clipper = await startClipper('look', language);
    try {
      await open(page, clipper);
      await say(clipper, 'hold-look', 'held-look');
      await say(clipper, 'hold-check', 'held-check');
      await ask(page, es ? '¿de quién son los clips?' : 'whose clips are these?');
      // While it thinks after its first look: the list with its own «Parar», and no waiting line.
      await expect(looks(page)).toHaveAttribute('data-ended', 'false');
      await expect(page.getByTestId('AssistantLooksTitle')).toHaveText(es ? 'Mirando tu proyecto' : 'Looking at your project');
      await expect(page.getByTestId('AssistantLooksMeter')).toContainText(es ? '1 de 30 consultas' : '1 of 30 lookups');
      await expect(looks(page).getByTestId('AssistantLook')).toHaveCount(1);
      await expect(looks(page).getByTestId('AssistantLook').first()).toHaveAttribute('data-state', 'Done');
      await expect(looks(page).getByTestId('AssistantLook').first()).toContainText(es ? 'Clips' : 'Clips');
      await expect(looks(page).getByTestId('AssistantLookFound').first()).toHaveText(es ? '1 fila' : '1 row');
      await expect(page.getByTestId('AssistantLooksWorking')).toHaveAttribute('data-checking', 'false');
      await expect(page.getByTestId('AssistantLooksWorking')).toContainText(es ? 'qué mirar o qué responder' : 'what to look at, or what to answer');
      await expect(page.getByTestId('AssistantLooksStop')).toBeVisible();
      await expect(page.getByTestId('AssistantWaiting')).toHaveCount(0);
      await shot(page, `222-thinks-${language}`);
      // While it checks its answer against what it looked at.
      await say(clipper, 'release-look');
      await expect(page.getByTestId('AssistantLooksWorking')).toHaveAttribute('data-checking', 'true');
      await expect(page.getByTestId('AssistantLooksWorking')).toContainText(es ? 'Comprueba' : 'Checks');
      await expect(looks(page).getByTestId('AssistantLook')).toHaveCount(3);
      await expect(looks(page).getByTestId('AssistantLook').nth(1)).toContainText(es ? 'Personajes' : 'Characters');
      await expect(looks(page).getByTestId('AssistantLook').nth(2)).toHaveAttribute('data-kind', 'guide');
      await expect(page.getByTestId('AssistantLooksMeter')).toContainText(es ? '3 de 30 consultas' : '3 of 30 lookups');
      await shot(page, `222-checks-${language}`);
      // Answered: the answer, and the list under it, without «Parar».
      await say(clipper, 'release-check');
      await expect(page.getByTestId('AssistantTurn').last()).toHaveAttribute('data-state', 'Done');
      await expect(page.getByTestId('AssistantWords').last()).toHaveText(es ? 'Casi todos los clips son de Mando.' : 'Nearly all the clips are Mando\'s.');
      await expect(looks(page)).toHaveAttribute('data-ended', 'true');
      await expect(page.getByTestId('AssistantLooksTitle')).toHaveText(es ? 'Lo que ha mirado · 3 consultas' : 'What it looked at · 3 lookups');
      await expect(page.getByTestId('AssistantLooksStop')).toHaveCount(0);
      await expect(page.getByTestId('AssistantLooksMeter')).toHaveCount(0);
      await shot(page, `222-answered-${language}`);
    } finally {
      await clipper.stop();
    }
  });

  test(`assistant look (${language}): «Parar» between two looks keeps what it looked at and says it did not answer`, async ({ page }) => {
    const clipper = await startClipper('look', language);
    try {
      await open(page, clipper);
      await say(clipper, 'hold-look', 'held-look');
      await ask(page, es ? '¿cuántos clips hay?' : 'how many clips are there?');
      await expect(looks(page).getByTestId('AssistantLook')).toHaveCount(1);
      await page.getByTestId('AssistantLooksStop').click();
      await expect(page.getByTestId('AssistantTurn').last()).toHaveAttribute('data-state', 'Cancelled');
      await expect(page.getByTestId('AssistantCancelled')).toHaveText(es ? 'La has parado antes de que respondiera.' : 'You stopped it before it answered.');
      await expect(looks(page)).toHaveAttribute('data-ended', 'true');
      await expect(looks(page).getByTestId('AssistantLook')).toHaveCount(1);
      await shot(page, `222-stopped-${language}`);
      await say(clipper, 'release-look');
    } finally {
      await clipper.stop();
    }
  });
}
