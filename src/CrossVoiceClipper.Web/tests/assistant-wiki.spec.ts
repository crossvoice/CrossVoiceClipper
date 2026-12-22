// M6.2 (D272–D274): a template from the wikis, in the assistant's panel (one question for the template, 221 A, 220), against the «wiki» scenario: a fake model that searches the fake
// wiki for Conduit's lines with its tools and reads the page, and a fake wiki on this PC that is the only one Clipper may read. «wiki-hold» holds its pages, «wiki-refuse» makes it
// say no, «wiki-ok» lets it answer.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

async function open(page: Page, clipper: Clipper) {
  await page.goto(clipper.launch);
  await page.getByTestId('NavCategories').click();
  await page.getByTestId('AssistantTab').click();
  await expect(page.getByTestId('AssistantPanel')).toBeVisible();
}

async function ask(page: Page, text: string) {
  await page.getByTestId('AssistantInput').fill(text);
  await page.getByTestId('AssistantSend').click();
  await expect(page.getByTestId('AssistantInput')).toHaveValue('');
}

/** A line to the fixture Host, and the answer it prints, when it prints one. */
const say = (clipper: Clipper, line: string, answer?: string) => new Promise<void>(resolve => {
  if (answer) clipper.process.stdout!.on('data', (c: Buffer) => { if (c.toString().includes(answer)) resolve(); });
  clipper.process.stdin!.write(line + '\n');
  if (!answer) resolve();
});
const web = (page: Page) => page.getByTestId('AssistantWeb').last();
const request = (page: Page, kind: string) => web(page).locator(`[data-testid=AssistantWebRequest][data-kind=${kind}]`);

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`assistant wiki (${language}): «Preguntar cada vez» asks once, then the model searches and reads, and the draft keeps its page`, async ({ page }) => {
    const clipper = await startClipper('wiki', language);
    try {
      await open(page, clipper);
      await ask(page, es ? 'Hazme una plantilla con las frases de Conduit, de la wiki' : 'Make me a template with Conduit’s lines, from the wiki');
      // One question for the template, and what would go out.
      await expect(web(page)).toHaveAttribute('data-asks', 'true');
      await expect(page.getByTestId('AssistantWebQuestion')).toHaveText(es ? '¿Lo busco en las wikis para esta plantilla?' : 'Do I search the wikis for this template?');
      await expect(page.getByTestId('AssistantWebOut')).toContainText(es ? 'Solo saldrían las palabras de las búsquedas' : "Only the searches' words");
      await shot(page, `221-asks-${language}`);
      await page.getByTestId('AssistantWebGo').click();
      // 221 A: the requests as they went, then the draft with the page it comes from.
      await expect(page.getByTestId('AssistantDraft')).toBeVisible();
      await expect(web(page)).toHaveAttribute('data-ended', 'true');
      await expect(request(page, 'search')).toHaveAttribute('data-state', 'Read');
      await expect(request(page, 'search').getByTestId('AssistantWebResult')).toHaveText(es ? '3 páginas' : '3 pages');
      await expect(request(page, 'page')).toHaveAttribute('data-state', 'Read');
      await expect(request(page, 'page').getByTestId('AssistantWebResult')).toHaveText(es ? 'leída entera' : 'read whole');
      await expect(page.getByTestId('AssistantWebMeter')).toContainText(es ? '2 de 30 peticiones' : '2 of 30 requests');
      await expect(page.getByTestId('AssistantDraftRow')).toHaveCount(3);
      await expect(page.getByTestId('AssistantDraftPages')).toContainText(es ? 'De Conduit/Voice lines · Wiki fake · Creative Commons' : 'From Conduit/Voice lines · Wiki fake · Creative Commons');
      await shot(page, `221-done-${language}`);
    } finally {
      await clipper.stop();
    }
  });

  test(`assistant wiki (${language}): «Revisión automática» goes by itself with «Parar», and the next template asks; «Pegar el texto» where a wiki says no`, async ({ page }) => {
    const clipper = await startClipper('wiki', language);
    try {
      await open(page, clipper);
      // The menu: the internet's permission apart from the actions'.
      await page.getByTestId('AssistantMode').click();
      await expect(page.getByTestId('AssistantInternet-ask')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('AssistantMode-ask')).toHaveAttribute('aria-checked', 'true');
      await shot(page, `220-menu-${language}`);
      await page.getByTestId('AssistantInternet-auto').click();
      await expect(page.getByTestId('AssistantInternetChip')).toBeVisible();
      await expect(page.getByTestId('AssistantMode')).toHaveAttribute('data-mode', 'ask');
      await say(clipper, 'wiki-hold', 'wiki-held');
      await ask(page, es ? 'Hazme una plantilla con las frases de Conduit y de Lifeline, de la wiki' : 'Make me a template with Conduit’s and Lifeline’s lines, from the wiki');
      await expect(request(page, 'search')).toHaveCount(2);
      await expect(request(page, 'page').first()).toHaveAttribute('data-state', 'Going');
      await shot(page, `221-going-${language}`);
      await page.getByTestId('AssistantWebStop').click();
      await expect(web(page)).toHaveAttribute('data-ended', 'true');
      await expect(request(page, 'page').first()).toHaveAttribute('data-state', 'Stopped');
      await say(clipper, 'wiki-ok');
      await expect(page.getByTestId('AssistantInternetChip')).toHaveCount(0);
      await expect(page.getByTestId('AssistantDraft')).toHaveCount(0);

      // A wiki that is not on the list is never asked; one that says no is not asked again, and both offer «Pegar el texto».
      await ask(page, (es ? 'Lee esta página y saca las categorías: ' : 'Read this page and take its categories: ') + 'https://apexlegends.fandom.com/wiki/Conduit/Voice_lines');
      await expect(web(page)).toHaveAttribute('data-refused', 'true');
      await expect(web(page)).toContainText(es ? 'Esta wiki no deja que un programa la lea' : 'This wiki does not let a program read it');
      await expect(web(page).getByTestId('AssistantWebOpen')).toBeVisible();
      await shot(page, `220-refused-${language}`);
      await web(page).getByTestId('AssistantWebPaste').click();
      await expect(page.getByTestId('AssistantPasteHint')).toBeVisible();
      await expect(page.getByTestId('AssistantInput')).toBeFocused();
      await say(clipper, 'wiki-refuse', 'wiki-refusing');
      await ask(page, es ? 'Hazme una plantilla con las frases de Conduit, de la wiki' : 'Make me a template with Conduit’s lines, from the wiki');
      await page.getByTestId('AssistantWebGo').click();
      await expect(request(page, 'search')).toHaveAttribute('data-state', 'Refused');
      await expect(request(page, 'search').getByTestId('AssistantWebNote')).toContainText(es ? 'no deja que un programa la lea' : 'does not let a program read it');
      await expect(page.getByTestId('AssistantTurn').last().getByTestId('AssistantWebPaste')).toBeVisible();
      // Off: nothing goes, and it says where to paste instead.
      await page.getByTestId('AssistantMode').click();
      await page.getByTestId('AssistantInternet-off').click();
      await ask(page, es ? 'Busca en la wiki las frases de Conduit' : 'Search the wiki for Conduit’s lines');
      await expect(page.getByTestId('AssistantTurn').last().getByTestId('AssistantText').first()).toContainText(es ? 'Internet está desactivado' : 'The internet is switched off');
      await expect(page.getByTestId('AssistantTurn').last().getByTestId('AssistantWeb')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });
}
