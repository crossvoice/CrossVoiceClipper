// M8 with M7.2 (D255, D256): the assistant, a panel on the right of every page (194 A, 195), against the «assistant» scenario: the «library»
// projects with a fake model that writes what the grammar allows. What a question has after «>> » is the model's own answer, its lines separated
// by « | »; the words before it say in which language I write, which is the one of the answer (D262). The figures, the cards' words and what they do are the Engine's own.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

async function openPanel(page: Page) {
  await page.getByTestId('AssistantTab').click();
  await expect(page.getByTestId('AssistantPanel')).toBeVisible();
}

async function openProject(page: Page, clipper: Clipper) {
  await page.goto(clipper.launch);
  await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
}

const turns = (page: Page) => page.getByTestId('AssistantTurn');

/** Asks and waits until the question has its answer; gives its place in the conversation. */
async function ask(page: Page, question: string) {
  const before = await turns(page).count();
  await page.getByTestId('AssistantInput').fill(question);
  await page.getByTestId('AssistantInput').press('Enter');
  const turn = turns(page).nth(before);
  await expect(turn).toHaveAttribute('data-state', 'Done');
  return turn;
}

const box = async (page: Page, id: string) => (await page.getByTestId(id).boundingBox())!;

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';
  const raw = (reply: string) => (es ? '¿Lo haces tú por mí, si puedes? >> ' : 'Can you do it for me now, please? >> ') + reply;

  test(`assistant (${language}): questions with Clipper's figures, places, a plan with its marks and «Deshacer», the card that deletes`, async ({ page }) => {
    const clipper = await startClipper('assistant', language);
    try {
      await openProject(page, clipper);
      // 194 A: closed, a tab on the right edge.
      await expect(page.getByTestId('AssistantTab')).toHaveText(es ? 'Asistente' : 'Assistant');
      await shot(page, `194A-closed-${language}`);
      await openPanel(page);
      await expect(page.getByTestId('AssistantScope')).toHaveText('Mandalorian');
      await expect(page.getByTestId('AssistantExample')).toHaveCount(4);
      await expect(page.getByTestId('AssistantFoot')).toContainText(es ? 'en tu equipo. Puede equivocarse.' : 'on your PC. It can be wrong.');
      await expect(page.getByTestId('AssistantInput')).toBeFocused();
      await shot(page, `199-empty-${language}`);

      // A question about the project: the model's words, and the figures Clipper counts.
      const missing = await ask(page, es ? '¿Qué le falta a Mando?' : 'What is Mando missing?');
      await expect(missing.getByTestId('AssistantWords').locator('code').first()).toHaveText('follow');
      await expect(missing.getByTestId('AssistantCell')).toHaveCount(6);
      await expect(missing.getByTestId('AssistantCell').locator('b')).toHaveText(['—', '—', '—', '—', '—', '—']);
      await expect(missing.getByTestId('AssistantFiguresHeading')).toHaveText(es ? 'Mando: 5 clips publicados en 2 de 18 categorías' : /^Mando: 5 published clips in 2 of 18/);
      await shot(page, `194A-coverage-${language}`);

      // Its link takes me to the Library with the filter on.
      await missing.getByTestId('AssistantLink').first().click();
      await expect(page.getByTestId('ProjectTabLibrary')).toHaveAttribute('aria-selected', 'true');

      // A request that only opens changes nothing and has no card.
      const shown = await ask(page, es ? 'Enséñame los clips dudosos' : 'Show me the doubtful clips');
      await expect(shown.getByTestId('AssistantCard')).toHaveCount(0);
      await expect(page.getByTestId('LibraryPending')).toHaveClass(/on/);
      await expect(page.getByTestId('ClipRow')).toHaveCount(2);

      // A character without clips is a choice of the filter too: its list is empty, never everyone's.
      await ask(page, raw('DO | show the published clips of "Cara Dune"'));
      await expect(page.getByTestId('LibraryCharacter').locator('option:checked')).toHaveText('Cara Dune');
      await expect(page.getByTestId('ClipRow')).toHaveCount(0);
      await ask(page, es ? 'Enséñame los clips dudosos' : 'Show me the doubtful clips');
      await expect(page.getByTestId('ClipRow')).toHaveCount(2);

      // 196 B: a plan, a mark for each step; the last one is taken off.
      const named = await ask(page, raw('ABOUT coverage of "Mando" | Mira «follow».'));
      await expect(named.getByTestId('AssistantCell').first()).toHaveText('follow2');
      const plan = await ask(page, es ? 'Desactiva «no» y «help», y quita la reducción de ruido' : 'Turn off “no” and “help”, and noise reduction too');
      const card = plan.getByTestId('AssistantCard');
      await expect(card.getByTestId('AssistantStep')).toHaveCount(3);
      await expect(card.getByTestId('AssistantCardRun')).toHaveText(es ? 'Hacer los 3' : /3/);
      await shot(page, `196B-plan-${language}`);
      await card.getByTestId('AssistantStepMark').nth(2).uncheck();
      await expect(card.getByTestId('AssistantCardRun')).toContainText('2');
      await card.getByTestId('AssistantCardRun').click();
      await expect(card.locator('[data-testid=AssistantStep][data-state=Done]')).toHaveCount(2);
      await expect(card.locator('[data-testid=AssistantStep][data-state=Skipped]')).toHaveCount(1);
      await card.getByTestId('AssistantUndo').first().click();
      await expect(card.locator('[data-testid=AssistantStep][data-state=Undone]')).toHaveCount(1);
      await shot(page, `196B-plan-done-${language}`);

      // 203 A: the clips to decide on their card, each with its mark; the button counts the ones left.
      const doubtful = await ask(page, es ? 'Aprueba los dudosos de Mando' : "Approve Mando's doubtful clips");
      const clips = doubtful.getByTestId('AssistantClip');
      await expect(clips).toHaveCount(2);
      await expect(doubtful.getByTestId('AssistantCardRun')).toContainText('2');
      await shot(page, `203A-clips-${language}`);
      await clips.first().getByTestId('AssistantClipPlay').click();
      await clips.first().getByTestId('AssistantClipMark').uncheck();
      await expect(doubtful.getByTestId('AssistantCardRun')).toContainText('1');
      await doubtful.getByTestId('AssistantCardRun').click();
      await expect(doubtful.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done');
      await expect(page.getByTestId('ClipRow')).toHaveCount(1);
      await doubtful.getByTestId('AssistantUndo').click();
      await expect(doubtful.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Undone');
      await expect(page.getByTestId('ClipRow')).toHaveCount(2);

      // The same clip on two steps of a plan has a mark on each.
      const both = await ask(page, raw('DO | approve the doubtful clips of "Mando" | reject the doubtful clips of "Mando"'));
      const steps = both.getByTestId('AssistantStep');
      await expect(steps).toHaveCount(2);
      await steps.nth(0).getByTestId('AssistantClipMark').first().uncheck();
      await expect(steps.nth(1).getByTestId('AssistantClipMark').first()).toBeChecked();
      await steps.nth(0).getByTestId('AssistantClipMark').nth(1).uncheck();
      await steps.nth(1).getByTestId('AssistantClipMark').nth(1).uncheck();
      // A step with no clip left is not one of the steps of the button.
      await both.getByTestId('AssistantCardRun').click();
      await expect(both.locator('[data-testid=AssistantStep][data-state=Skipped]')).toHaveCount(1);
      await expect(both.locator('[data-testid=AssistantStep][data-state=Done]')).toHaveCount(1);
      await expect(page.getByTestId('ClipRow')).toHaveCount(1);
      await both.getByTestId('AssistantUndo').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(2);

      // What deletes is on its own card, says what is lost, and nothing goes until it is pressed.
      const deletes = await ask(page, es ? 'Borra a Mando' : 'Delete Mando');
      const deleting = deletes.getByTestId('AssistantCard');
      await expect(deleting).toHaveAttribute('data-deletes', 'true');
      await expect(deleting.getByTestId('AssistantDetails')).not.toBeEmpty();
      await shot(page, `204-delete-${language}`);
      await deleting.getByTestId('AssistantCardCancel').click();
      await expect(deletes.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Skipped');
      await page.getByTestId('ProjectTabVoices').click();
      await expect(page.getByTestId('ProjectPage')).toContainText('Mando');

      // M7.1 (206): how Clipper is used, in the model's words with its steps, the sentence nobody can check left out, and the section it used.
      const how = await ask(page, es ? '¿Cómo se exporta a Overlay?' : 'How do I export to Overlay?');
      await expect(how.getByTestId('AssistantWords').locator('.step')).toHaveCount(2);
      await expect(how.getByTestId('AssistantWords').locator('.step b').first()).toHaveText('CrossVoice Overlay');
      await expect(how.getByTestId('AssistantWords').locator('code')).toHaveText('.cvo');
      await expect(how.getByTestId('AssistantWords')).not.toContainText('999');
      await expect(how.getByTestId('AssistantLeftOut')).toContainText(es ? 'He quitado una frase' : 'I left out a sentence');
      await expect(how.getByTestId('AssistantGuide')).toHaveAttribute('data-found', 'false');
      // 205 B: the section unfolds where its link is, and folds again.
      const link = how.getByTestId('AssistantGuideLink').first();
      await expect(link).toContainText(es ? 'Exportar › ' : 'Exporting › ');
      await link.click();
      await expect(how.getByTestId('AssistantGuideSection')).toContainText('.cvo');
      await expect(link).toHaveAttribute('aria-expanded', 'true');
      await shot(page, `205B-section-${language}`);
      // What is unfolded is read from its start: writing the next question does not take the conversation to its end.
      const scrolled = () => page.getByTestId('AssistantMessages').evaluate(el => [el.scrollTop, el.scrollHeight - el.clientHeight - el.scrollTop]);
      const [reading, below] = await scrolled();
      expect(below).toBeGreaterThan(0);
      await page.getByTestId('AssistantInput').fill('y');
      expect((await scrolled())[0]).toBe(reading);
      await page.getByTestId('AssistantInput').fill('');
      await link.click();
      await expect(how.getByTestId('AssistantGuideSection')).toHaveCount(0);
      // A name that is not in the project is said, with nothing done.
      await expect((await ask(page, raw('DO | category ?"recargar" off'))).getByTestId('AssistantText')).toContainText('recargar');
      await shot(page, `199-cannot-${language}`);
    } finally { await clipper.stop(); }
  });

  test(`assistant (${language}): Ctrl + J, the width, a narrow window over the page, from page to page, «+», waiting and «Cancelar»`, async ({ page }) => {
    const clipper = await startClipper('assistant', language);
    try {
      // The sheets' size, a maximized window on my monitor.
      await page.setViewportSize({ width: 2048, height: 1152 });
      await page.goto(clipper.launch);
      await expect(page.getByTestId('ProjectRow').first()).toBeVisible();
      await page.keyboard.press('Control+j');
      await expect(page.getByTestId('AssistantPanel')).toBeVisible();
      await expect(page.getByTestId('AssistantScope')).toHaveText(es ? 'Todo Clipper' : 'All of Clipper');
      await page.keyboard.press('Control+j');
      await expect(page.getByTestId('AssistantTab')).toBeVisible();
      await page.keyboard.press('Control+j');

      // 195: the usual width, dragged, remembered by the browser, and back with a double click.
      expect((await box(page, 'AssistantPanel')).width).toBe(460);
      const grip = await box(page, 'AssistantGrip');
      const at = { x: grip.x + grip.width / 2, y: 400 };
      await page.mouse.move(at.x, at.y);
      await page.mouse.down();
      await page.mouse.move(at.x - 60, at.y, { steps: 4 });
      await expect(page.getByTestId('AssistantWidth')).toContainText('520');
      await shot(page, `195-width-${language}`);
      await page.mouse.up();
      expect((await box(page, 'AssistantPanel')).width).toBe(520);
      await page.reload();
      await expect(page.getByTestId('AssistantPanel')).toBeVisible();
      expect((await box(page, 'AssistantPanel')).width).toBe(520);
      const again = await box(page, 'AssistantGrip');
      await page.mouse.move(again.x + 4, 400);
      await page.mouse.down();
      await page.mouse.move(2030, 400, { steps: 4 });
      await page.mouse.up();
      expect((await box(page, 'AssistantPanel')).width).toBe(360);
      await page.getByTestId('AssistantGrip').dblclick();
      expect((await box(page, 'AssistantPanel')).width).toBe(460);

      // In a narrow window it opens over the page, which keeps its own width.
      await page.setViewportSize({ width: 1200, height: 860 });
      await expect(page.getByTestId('AssistantPanel')).toHaveAttribute('data-over', 'true');
      await shot(page, `195-narrow-${language}`);
      // With some room, the panel gives way first: the page keeps what it has in the smallest window.
      await page.setViewportSize({ width: 1600, height: 900 });
      await expect(page.getByTestId('AssistantPanel')).toHaveAttribute('data-over', 'false');
      await expect.poll(async () => (await box(page, 'AssistantPanel')).width).toBe(420);
      await page.setViewportSize({ width: 2048, height: 1152 });
      await expect.poll(async () => (await box(page, 'AssistantPanel')).width).toBe(460);

      // A question outside a project, and the conversation kept from page to page.
      const most = await ask(page, es ? '¿Qué proyecto ocupa más?' : 'Which project takes the most space?');
      await expect(most.getByTestId('AssistantRow').first()).toContainText('Mandalorian');
      await page.getByTestId('NavSettings').click();
      await expect(turns(page)).toHaveCount(1);
      await page.getByTestId('NavProjects').click();
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await expect(page.getByTestId('AssistantScope')).toHaveText('Mandalorian');
      await expect(turns(page)).toHaveCount(1);
      const settings = await ask(page, raw('DO | go to settings'));
      await expect(settings.getByTestId('AssistantCard')).toHaveCount(0);
      await expect(page.getByTestId('NavSettings')).toHaveClass(/on/);
      await page.getByTestId('NavProjects').click();
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await expect(page.getByTestId('ProjectPage')).toBeVisible();
      await expect(turns(page)).toHaveCount(2);

      // 199: a question waits with «Cancelar»; the box takes no other meanwhile.
      const held = new Promise<void>(resolve => clipper.process.stdout!.on('data', (chunk: Buffer) => { if (chunk.toString().includes('held-assistant')) resolve(); }));
      clipper.process.stdin!.write('hold-assistant\n');
      await held;
      await page.getByTestId('AssistantInput').fill(es ? '¿Qué falta?' : "What's left?");
      await page.getByTestId('AssistantSend').click();
      await expect(page.getByTestId('AssistantWaiting')).toContainText(es ? 'Pensando' : 'Thinking');
      await expect(page.getByTestId('AssistantStopAsking')).toBeVisible();
      await shot(page, `199-waiting-${language}`);
      await page.getByTestId('AssistantCancelQuestion').click();
      await expect(turns(page).nth(2)).toHaveAttribute('data-state', 'Cancelled');
      clipper.process.stdin!.write('release-assistant\n');
      await expect((await ask(page, es ? '¿Qué falta?' : "What's left?")).getByTestId('AssistantFigures')).toBeVisible();

      // M7.1 (206): it is read while it is written, and «Parar» keeps what was already there.
      const halfway = new Promise<void>(resolve => clipper.process.stdout!.on('data', (chunk: Buffer) => { if (chunk.toString().includes('half-assistant')) resolve(); }));
      clipper.process.stdin!.write('half-assistant\n');
      await halfway;
      await page.getByTestId('AssistantInput').fill(es ? '¿Cómo se exporta a Overlay?' : 'How do I export to Overlay?');
      await page.getByTestId('AssistantSend').click();
      const written = turns(page).last();
      await expect(written).toHaveAttribute('data-state', 'Writing');
      await expect(written.getByTestId('AssistantWords').locator('.step').first()).toBeVisible();
      await expect(written.getByTestId('AssistantWaiting')).toContainText(es ? 'Escribiendo' : 'Writing');
      await expect(written.getByTestId('AssistantCancelQuestion')).toHaveText(es ? 'Parar' : 'Stop');
      await shot(page, `206-writing-${language}`);
      await written.getByTestId('AssistantCancelQuestion').click();
      await expect(written).toHaveAttribute('data-state', 'Cancelled');
      await expect(written.getByTestId('AssistantCancelled')).toHaveText(es ? 'La has parado aquí.' : 'You stopped it here.');
      await expect(written.getByTestId('AssistantWords').locator('.step').first()).toBeVisible();
      await expect(written.getByTestId('AssistantGuide')).toBeVisible();
      clipper.process.stdin!.write('release-assistant\n');

      // A page asked for while the panel was closed is not opened when it opens again: its link waits there.
      clipper.process.stdin!.write('hold-assistant\n');
      await page.waitForTimeout(300);
      await page.getByTestId('AssistantInput').fill(raw('DO | go to settings'));
      await page.getByTestId('AssistantSend').click();
      await expect(page.getByTestId('AssistantWaiting')).toBeVisible();
      await page.getByTestId('AssistantClose').click();
      clipper.process.stdin!.write('release-assistant\n');
      await page.waitForTimeout(800);
      await openPanel(page);
      await expect(turns(page).last()).toHaveAttribute('data-state', 'Done');
      await expect(turns(page).last().getByTestId('AssistantLink')).toBeVisible();
      await page.waitForTimeout(300);
      await expect(page.getByTestId('ProjectPage')).toBeVisible();

      // «+»: another conversation, empty, also after reloading.
      await page.getByTestId('AssistantNew').click();
      await expect(page.getByTestId('AssistantEmpty')).toBeVisible();
      await page.reload();
      await expect(page.getByTestId('AssistantEmpty')).toBeVisible();
    } finally { await clipper.stop(); }
  });

  test(`assistant (${language}): the permission, a model that only answers, and none downloaded`, async ({ page }) => {
    let clipper = await startClipper('assistant', language);
    try {
      await openProject(page, clipper);
      await openPanel(page);
      const mode = page.getByTestId('AssistantMode');
      await expect(mode).toHaveAttribute('data-mode', 'ask');
      await mode.click();
      await expect(page.getByTestId('AssistantModeMenu').locator('[role=menuitemradio][data-testid^="AssistantMode-"]')).toHaveCount(3);
      // M6.2 (D272): the internet's three modes, apart, below the actions' (198).
      await expect(page.getByTestId('AssistantModeMenu').locator('[role=menuitemradio][data-testid^="AssistantInternet-"]')).toHaveCount(3);
      await shot(page, `198-permission-${language}`);
      await page.getByTestId('AssistantMode-auto').click();
      await expect(mode).toHaveAttribute('data-mode', 'auto');
      // «Revisión automática»: what «Deshacer» takes back is done at once; what deletes still asks.
      const done = await ask(page, raw('DO | noise reduction off'));
      await expect(done.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done');
      await expect((await ask(page, es ? 'Borra a Mando' : 'Delete Mando')).getByTestId('AssistantCard')).toHaveAttribute('data-deletes', 'true');
      await shot(page, `198-automatic-${language}`);
      await done.getByTestId('AssistantUndo').click();
      await expect(done.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Undone');
      // «Desactivado»: it only answers.
      await mode.click();
      await page.getByTestId('AssistantMode-off').click();
      const refused = await ask(page, raw('DO | noise reduction off'));
      await expect(refused.getByTestId('AssistantCard')).toHaveCount(0);
      await expect(refused.getByTestId('AssistantText')).toContainText(es ? 'solo respondo' : 'only answer');
    } finally { await clipper.stop(); }

    clipper = await startClipper('assistant-answers', language);
    try {
      await openProject(page, clipper);
      if (!(await page.getByTestId('AssistantPanel').isVisible())) await openPanel(page);
      await page.getByTestId('AssistantMode').click();
      await expect(page.getByTestId('AssistantMode-ask')).toBeDisabled();
      await expect(page.getByTestId('AssistantMode-auto')).toBeDisabled();
      await shot(page, `198-only-answers-${language}`);
    } finally { await clipper.stop(); }

    // D262: with the interface in one language, a question in the other one is answered in it, its cards too; a page keeps the name it has here.
    clipper = await startClipper('assistant', language);
    try {
      await openProject(page, clipper);
      if (!(await page.getByTestId('AssistantPanel').isVisible())) await openPanel(page);
      const spoken = await ask(page, es ? 'can you speak English?' : 'me hablas en español?');
      await expect(spoken.getByTestId('AssistantText').first()).toHaveText(es ? 'Sure, I will answer in English.' : 'Claro, te contesto en español.');
      await expect(spoken.getByTestId('AssistantText').nth(1)).toContainText(es ? 'is changed in Ajustes.' : 'se cambia en Settings.');
      const card = (await ask(page, es ? "Approve Mando's doubtful clips" : 'Aprueba los dudosos de Mando')).getByTestId('AssistantCard');
      await expect(card.getByTestId('AssistantStepTitle')).toHaveText(es ? 'Approve 2 clips' : 'Aprobar 2 clips');
      await expect(card.getByTestId('AssistantCardCancel')).toHaveText(es ? 'Cancel' : 'Cancelar');
      await expect(card).toContainText(es ? '2.3 s' : '2,3 s');
      await expect(page.getByTestId('AssistantInput')).toHaveAttribute('placeholder', es ? /Pregunta algo/ : /Ask something/);
      await shot(page, `D262-other-language-${language}`);
    } finally { await clipper.stop(); }

    // The «library» scenario has no language model on disk.
    clipper = await startClipper('library', language);
    try {
      await openProject(page, clipper);
      if (!(await page.getByTestId('AssistantPanel').isVisible())) await openPanel(page);
      // Without a model there is still the guide (199): its sections are found and read.
      const nothing = await ask(page, es ? '¿Cómo recupero un clip rechazado?' : 'How do I get a rejected clip back?');
      await expect(nothing.getByTestId('AssistantNoModel')).toBeVisible();
      await expect(nothing.getByTestId('AssistantGuide')).toHaveAttribute('data-found', 'true');
      const section = nothing.getByTestId('AssistantGuideLink').filter({ hasText: es ? 'Recuperar clips rechazados' : 'Recovering rejected clips' });
      await section.click();
      await expect(nothing.getByTestId('AssistantGuideSection')).toContainText(es ? 'Recuperar' : 'Recover');
      await shot(page, `199-no-model-${language}`);
      await page.getByTestId('AssistantGoModels').click();
      await expect(page.getByTestId('NavModels')).toHaveClass(/on/);
    } finally { await clipper.stop(); }
  });
}
