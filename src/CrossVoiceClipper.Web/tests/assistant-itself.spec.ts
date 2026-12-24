// M9 (D300–D304): what the assistant orders with its tools and the cards it leaves, the limit of looks, an answer's files and pages, and deleting rejected clips by hand and by the assistant, against the
// «itself» scenario: its fake model does what the question says after «>> » (WebFixture.ItselfTools). In Spanish and English.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper, type Scenario } from './clipper';

async function open(page: Page, clipper: Clipper) {
  await page.goto(clipper.launch);
  await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
}

const turns = (page: Page) => page.getByTestId('AssistantTurn');

/** Asks, and waits until it is answered. */
async function ask(page: Page, question: string, does: string) {
  const before = await turns(page).count();
  await page.getByTestId('AssistantInput').fill(`${question} >> ${does}`);
  await page.getByTestId('AssistantInput').press('Enter');
  const turn = turns(page).nth(before);
  await expect(turn).toHaveAttribute('data-state', 'Done');
  return turn;
}

async function started(page: Page, language: string, scenario: Scenario = 'itself') {
  const clipper = await startClipper(scenario, language);
  await open(page, clipper);
  await page.getByTestId('AssistantTab').click();
  await expect(page.getByTestId('AssistantPanel')).toBeVisible();
  return clipper;
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`assistant itself (${language}): files found by a query wait on the red card, whose totals follow the marks`, async ({ page }) => {
    const clipper = await started(page, language);
    try {
      const turn = await ask(page, es ? 'quita las fuentes cortas' : 'remove the short sources', `files {"action": "remove", "sql": "SELECT id FROM source_items WHERE duration_ms < 100000000"} ;; done`);
      await expect(turn.getByTestId('AssistantFile')).toHaveCount(2);
      await expect(turn.getByTestId('AssistantStepTitle')).toHaveText(es ? 'Quitar 2 archivos del proyecto' : 'Remove 2 files from the project');
      // The model's own words do not show beside a card.
      await expect(turn.getByTestId('AssistantWords').filter({ hasText: 'done' })).toHaveCount(0);
      const details = turn.getByTestId('AssistantDetails');
      const all = await details.innerText();
      await shot(page, `M9-files-${language}`);
      await turn.getByTestId('AssistantFileMark').first().uncheck();
      await expect(turn.getByTestId('AssistantStepTitle')).toHaveText(es ? 'Quitar 1 archivo del proyecto' : 'Remove 1 file from the project');
      await expect(details).not.toHaveText(all);
      await expect(turn.getByTestId('AssistantCardRun')).toHaveText(es ? 'Quitar 1' : 'Remove 1');
      await turn.getByTestId('AssistantCardRun').click();
      await expect(turn.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done');
    } finally { await clipper.stop(); }
  });

  test(`assistant itself (${language}): a project duplicated, an export profile and the Library's folder, on cards with rows`, async ({ page }) => {
    const clipper = await started(page, language);
    try {
      const profile = await ask(page, es ? 'crea el perfil Radio' : 'create the profile Radio', `export_profile {"action": "create", "name": "Radio", "target": "folder", "format": "mp3", "bitrate_kbps": 192} ;; done`);
      await expect(profile.getByTestId('AssistantRow').filter({ hasText: 'MP3' })).toContainText('192');
      await shot(page, `M9-profile-${language}`);
      await profile.getByTestId('AssistantCardRun').click();
      await expect(profile.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done');
      await profile.getByTestId('AssistantUndo').click();
      await expect(profile.getByTestId('AssistantResult')).not.toHaveAttribute('data-state', 'Done');

      const folder = await ask(page, es ? 'mueve la Biblioteca' : 'move the Library', `library_folder {"path": ${JSON.stringify(clipper.data.replaceAll('\\', '/') + '/another')}} ;; done`);
      await expect(folder.getByTestId('AssistantRow')).toHaveCount(4);
      await expect(folder.getByTestId('AssistantCardOther')).toHaveText(es ? 'Solo cambiar de carpeta' : 'Only change the folder');
      await expect(folder.getByTestId('AssistantCardRun')).toHaveText(es ? 'Mover' : 'Move');
      await shot(page, `M9-library-${language}`);

      const copy = await ask(page, es ? 'duplica el proyecto' : 'duplicate the project', `copy_project {"name": "Mando 2"} ;; done`);
      await expect(copy.getByTestId('AssistantRow').first()).toContainText('Mando 2');
      await copy.getByTestId('AssistantCardRun').click();
      await expect(copy.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done', { timeout: 30_000 });
      await page.getByTestId('NavProjects').click();
      await expect(page.getByTestId('ProjectRow').filter({ hasText: 'Mando 2' })).toHaveCount(1);
    } finally { await clipper.stop(); }
  });

  test(`assistant itself (${language}): a category's text is put right on its card before it is saved`, async ({ page }) => {
    const clipper = await started(page, language);
    try {
      const turn = await ask(page, es ? 'define bien «thanks»' : 'define “thanks” well', `define_category {"category": "thanks"} ;; define_category {"category": "thanks"} ;; done`);
      const definition = turn.getByTestId('AssistantWordsDefinition');
      await expect(definition).not.toHaveValue('');
      await turn.getByTestId('AssistantWordsShowNow').click();
      await expect(turn.getByTestId('AssistantWordsNow')).toBeVisible();
      await shot(page, `M9-define-${language}`);
      const written = await definition.inputValue();
      await definition.fill('');
      await expect(turn.getByTestId('AssistantCardRun')).toBeDisabled();
      await expect(turn.getByTestId('AssistantWordsEmpty')).toBeVisible();
      await definition.fill(written + ' X1.');
      await turn.getByTestId('AssistantCardRun').click();
      await expect(turn.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done');
      // What was typed is what was saved: the next card has it as what it says now.
      const again = await ask(page, es ? 'defínela otra vez' : 'define it again', `define_category {"category": "thanks"} ;; define_category {"category": "thanks"} ;; done`);
      await again.getByTestId('AssistantWordsShowNow').click();
      await expect(again.getByTestId('AssistantWordsNow')).toContainText('X1.');
    } finally { await clipper.stop(); }
  });

  test(`assistant itself (${language}): at the limit of looks it asks, answers with what it saw or goes on, and without a limit it only counts`, async ({ page }) => {
    const clipper = await started(page, language);
    try {
      const turn = await ask(page, es ? 'mira mucho' : 'look a lot', `look 32 ;; ${es ? 'Hay siete clips.' : 'There are seven clips.'}`);
      const more = turn.getByTestId('AssistantLooksMore');
      await expect(more).toContainText(es ? 'He mirado 30 veces sin terminar. ¿Sigo?' : '30');
      await expect(turn.getByTestId('AssistantLooksRules')).toHaveCount(0);
      // While it asks, its two buttons are what there is to press.
      await expect(turn.getByTestId('AssistantLooksStop')).toHaveCount(0);
      await expect(turn.getByTestId('AssistantLooksMoreGo')).toContainText('30');
      await shot(page, `M9-limit-${language}`);
      await turn.getByTestId('AssistantLooksMoreGo').click();
      await expect(turn.getByTestId('AssistantWords')).toHaveText(es ? 'Hay siete clips.' : 'There are seven clips.');
      await expect(turn.getByTestId('AssistantLooksTitle')).toContainText('31');
      const enough = await ask(page, es ? 'mira otra vez' : 'look again', `look 31 ;; ${es ? 'Con lo visto, siete.' : 'From what I saw, seven.'}`);
      await enough.getByTestId('AssistantLooksEnough').click();
      await expect(enough.getByTestId('AssistantWords')).toHaveText(es ? 'Con lo visto, siete.' : 'From what I saw, seven.');
      await expect(enough.getByTestId('AssistantLooksTitle')).toContainText('30');
    } finally { await clipper.stop(); }
  });

  test(`assistant itself (${language}): an answer from the code names its file on GitHub, and a fact of the internet has its page`, async ({ page }) => {
    const clipper = await started(page, language);
    try {
      const code = await ask(page, es ? '¿cuánto deja antes de un clip?' : 'how much does it leave before a clip?',
        `search_code {"words": "LeadMs"} ;; read_code {"file": "src/CrossVoiceClipper.Engine/Domain/ExtractionRules.cs"} ;; ${es ? 'Deja 100 ms (ExtractionRules.cs).' : 'It leaves 100 ms (ExtractionRules.cs).'}`);
      const file = code.getByTestId('AssistantCodeFile');
      await expect(file).toHaveCount(1);
      await expect(file).toContainText('ExtractionRules.cs');
      expect(await code.getByTestId('AssistantCode').locator('a').first().getAttribute('href')).toMatch(/^https:\/\/github\.com\/CrossVoice\/CrossVoiceClipper\/blob\/a{40}\/src\/CrossVoiceClipper\.Engine\/Domain\/ExtractionRules\.cs#L\d+(-L\d+)?$/);
      await shot(page, `M9-code-${language}`);

      const facts = es ? 'Lo dobla Invented Actor.' : 'He is dubbed by Invented Actor.';
      const web = await ask(page, es ? '¿quién dobla a Mando?' : 'who dubs Mando?',
        `internet {"about": "series", "names": ["Mando"]} ;; x ## read {"wiki": "fake", "title": "Mando"} ;; ` + JSON.stringify({ facts: [{ fact: facts, sources: [{ page: 'Mando', quote: 'he is voiced by Invented Actor' }] }], missing: [] }));
      await expect(web.getByTestId('AssistantWebQuestion')).toBeVisible();
      await shot(page, `M9-web-ask-${language}`);
      await web.getByTestId('AssistantWebGo').click();
      await expect(web.getByTestId('AssistantWords').last()).toContainText(facts);
      await expect(web.getByTestId('AssistantWords').last()).toContainText('Mando');
      await shot(page, `M9-facts-${language}`);
    } finally { await clipper.stop(); }
  });

  test(`library (${language}): a rejected clip is deleted by hand, all of them from their filter, and by the assistant, always asked first`, async ({ page }) => {
    const clipper = await started(page, language);
    try {
      // The assistant rejects first what is not rejected (252 C), and deletes only what is.
      const first = await ask(page, es ? 'borra los de follow' : 'delete the follow ones', `clips {"action": "delete", "sql": "SELECT id FROM clips WHERE state = 'Published' LIMIT 1"} ;; done`);
      await expect(first.getByTestId('AssistantCardRun')).toHaveText(es ? /Rechazar/ : /Reject/);
      await first.getByTestId('AssistantCardRun').click();
      await expect(first.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done');
      // Something changed and not saved in another clip stays when they go.
      await page.getByTestId('ProjectTabLibrary').click();
      await page.getByTestId('ClipRow').first().click();
      const category = page.getByTestId('EditorCategory');
      const had = await category.inputValue();
      const another = (await category.locator('option').evaluateAll((all, value) => (all as HTMLOptionElement[]).map(o => o.value).find(v => v !== '' && v !== value), had))!;
      await category.selectOption(another);
      const red = await ask(page, es ? 'y ahora bórralo' : 'and now delete it', `clips {"action": "delete", "sql": "SELECT id FROM clips WHERE state = 'Rejected'"} ;; done`);
      await expect(red.getByTestId('AssistantClip')).toHaveCount(2);
      await shot(page, `M9-clips-${language}`);
      // What it takes follows the marks.
      const card = red.getByTestId('AssistantCard');
      await expect(card).toContainText(es ? 'Borrar 2 clips rechazados' : 'Delete 2 rejected clips');
      const both = await card.innerText();
      await red.getByTestId('AssistantClip').last().locator('input').uncheck();
      await expect(card).toContainText(es ? 'Borrar 1 clip rechazado' : 'Delete 1 rejected clip');
      const size = (text: string) => /\(([^)]*B)\)/.exec(text)?.[1];
      expect(size(both)).toBeTruthy();
      expect(size(await card.innerText())).not.toBe(size(both));
      await red.getByTestId('AssistantCardRun').click();
      await expect(red.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done');
      await expect(red.getByTestId('AssistantUndo')).toHaveCount(0);
      await expect(category).toHaveValue(another);
      await category.selectOption(had);
      await page.getByTestId('AssistantClose').click();

      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('LibraryRejectedBar')).toHaveCount(0);
      await page.getByTestId('LibraryRejected').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(1);
      await expect(page.getByTestId('LibraryRejectedBar')).toContainText(es ? 'Los rechazados no se exportan' : 'The rejected ones are not exported');
      await expect(page.getByTestId('LibraryDeleteRejected')).toBeVisible();
      await page.getByTestId('ClipRow').first().click();
      await expect(page.getByTestId('EditorDelete')).toBeVisible();
      await shot(page, `M9-rejected-${language}`);
      // Asked first; saying no leaves it.
      await page.getByTestId('EditorDelete').click();
      await shot(page, `M9-delete-ask-${language}`);
      await page.getByTestId('ConfirmCancel').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(1);
      await page.getByTestId('LibraryDeleteRejected').click();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(0);
      await expect(page.getByTestId('LibraryRejectedBar')).toHaveCount(0);
    } finally { await clipper.stop(); }
  });

  test(`assistant itself (${language}): the Compositor's phrases are heard, marked, asked for again and sent to the Library`, async ({ page }) => {
    const clipper = await started(page, language, 'itself-composer');
    try {
      const turn = await ask(page, es ? 'haz que Mando dé las gracias' : 'make Mando say thanks', `compose_phrase {"character": "Mando", "what": "thanks a friend"} ;; done`);
      // Composing changes nothing, so it does not wait for a press; sending its phrases does.
      const card = turn.getByTestId('AssistantPhrases');
      await expect(card.first()).toBeVisible({ timeout: 30_000 });
      const phrases = card.first().getByTestId('AssistantPhrase');
      expect(await phrases.count()).toBeGreaterThan(0);
      await expect(phrases.first()).toContainText('/10');
      await shot(page, `M9-phrases-${language}`);
      // «Más» brings a card of its own, and this one stays.
      await turn.getByTestId('AssistantCardMore').first().click();
      await expect(card).toHaveCount(2, { timeout: 30_000 });
      const marks = card.last().getByTestId('AssistantPhraseMark');
      const one = turn.getByTestId('AssistantCard').last();
      for (let i = 1; i < await marks.count(); i++) await marks.nth(i).uncheck();
      await expect(one.getByTestId('AssistantCardRun')).toHaveText(es ? 'Enviar 1 a la Biblioteca' : 'Send 1 to the Library');
      await one.getByTestId('AssistantCardRun').click();
      await expect(turn.getByTestId('AssistantResult').last()).toHaveAttribute('data-state', 'Done');
      await turn.getByTestId('AssistantUndo').last().click();
      await expect(turn.getByTestId('AssistantUndo')).toHaveCount(0);

      // One alone, below the score it needs: there is nothing to choose, and its button sends it.
      const said = new Promise<void>(done => clipper.process.stdout!.on('data', (text: Buffer) => { if (text.toString().includes('low-composed')) done(); }));
      clipper.process.stdin!.write('low-compose\n');
      await said;
      const low = await ask(page, es ? 'y otra' : 'and another', `compose_phrase {"character": "Mando", "what": "one more"} ;; done`);
      await expect(low.getByTestId('AssistantPhrase')).toHaveCount(1, { timeout: 30_000 });
      await expect(low.getByTestId('AssistantPhraseMark')).toHaveCount(0);
      await expect(low.getByTestId('AssistantCard').last()).toContainText(es ? 'No ha llegado a la nota mínima' : 'It did not reach the lowest mark');
      await low.getByTestId('AssistantCardRun').click();
      await expect(low.getByTestId('AssistantResult').last()).toContainText(es ? '1 frase de Mando enviada' : '1 phrase of Mando sent');
    } finally { await clipper.stop(); }
  });
}
