// M6.1 (D255, D267): a template from a pasted list, in the assistant's panel (197 A, 207, 208 A, 209 A, 210), against the «assistant» scenario: a fake model that writes one
// category for each line of the text, two of which nearly say the same and one is a sound without saying which. «hold-draft <name>» holds the writing at that category.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

async function open(page: Page, clipper: Clipper) {
  await page.goto(clipper.launch);
  await page.getByTestId('NavCategories').click();
  await page.getByTestId('AssistantTab').click();
  await expect(page.getByTestId('AssistantPanel')).toBeVisible();
}

/** Pastes as the keyboard does: the box decides whether the text goes apart. */
async function paste(page: Page, text: string) {
  await page.getByTestId('AssistantInput').evaluate((el, value) => {
    // Firefox gives no text in an event made by a page, so it is given here; the PC's own clipboard is not touched.
    const event = new ClipboardEvent('paste', { bubbles: true, cancelable: true });
    Object.defineProperty(event, 'clipboardData', { value: { getData: () => value } });
    if (el.dispatchEvent(event)) document.execCommand('insertText', false, value);
  }, text);
}

const say = (clipper: Clipper, line: string) => clipper.process.stdin!.write(line + '\n');
const row = (page: Page, name: string) => page.locator(`[data-testid=AssistantDraftRow][data-name="${name}"]`);
const draft = (page: Page) => page.getByTestId('AssistantDraft');

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';
  const names = es ? ['saludo', 'recargando', 'definitiva lista', 'definitiva casi lista', 'carcajada malvada', 'racha', 'retirada', '¿quién anda ahí?']
    : ['hello', 'reloading', 'ultimate ready', 'ultimate almost ready', 'evil laugh', 'streak', 'retreat', "who's there?"];
  const [hello, reloading, ready, almost, laugh, streak, retreat] = names as [string, string, string, string, string, string, string];
  const ask = es ? 'Crea una plantilla con esto' : 'Make a template from this';

  test(`assistant draft (${language}): a pasted list, written while I look, stopped and gone on with`, async ({ page }) => {
    const clipper = await startClipper('assistant', language);
    try {
      await open(page, clipper);
      // A few words stay in the box; a list goes apart, with its lines counted.
      await paste(page, es ? 'dos palabras' : 'two words');
      await expect(page.getByTestId('AssistantInput')).toHaveValue(es ? 'dos palabras' : 'two words');
      await page.getByTestId('AssistantInput').fill(ask);
      await paste(page, names.join('\r\n'));
      await expect(page.getByTestId('AssistantInput')).toHaveValue(ask);
      const pasted = page.locator('.assistant-composer').getByTestId('AssistantPasted');
      await expect(pasted).toContainText(es ? 'Texto pegado · 8 líneas' : 'Pasted text · 8 lines');
      await expect(page.getByTestId('AssistantPastedHint')).toContainText(es ? 'No hace falta' : 'You do not have to');
      await pasted.getByTestId('AssistantPastedShow').click();
      await expect(pasted.getByTestId('AssistantPastedText')).toContainText(reloading);
      await shot(page, `210-pasted-${language}`);
      await pasted.getByTestId('AssistantPastedRemove').click();
      await expect(pasted).toHaveCount(0);
      await paste(page, names.join('\n'));

      const held = new Promise<void>(resolve => clipper.process.stdout!.on('data', (c: Buffer) => { if (c.toString().includes('held-draft')) resolve(); }));
      say(clipper, 'hold-draft ' + ready);
      await held;
      await page.getByTestId('AssistantSend').click();
      await expect(page.getByTestId('AssistantInput')).toHaveValue('');
      const turn = page.getByTestId('AssistantTurn').first();
      await expect(turn.getByTestId('AssistantQuestion')).toContainText(ask);
      await expect(turn.getByTestId('AssistantPasted')).toHaveAttribute('data-lines', '8');
      await expect(turn.getByTestId('AssistantText')).toHaveText(es ? 'Salen 8 categorías. Para 2 ya hay una sugerencia de Clipper; las otras 6 las escribo yo.'
        : '8 categories come out of it. Clipper already has a suggestion for 2; I write the other 6.');
      // 207: every row from the start; the ones with a suggestion are ready, the others fill one by one.
      await expect(page.getByTestId('AssistantDraftRow')).toHaveCount(8);
      await expect(row(page, ready)).toHaveAttribute('data-state', 'Writing');
      await expect(row(page, hello)).toHaveAttribute('data-state', 'Ready');
      await expect(row(page, reloading)).toHaveAttribute('data-state', 'Ready');
      await expect(row(page, streak)).toContainText(es ? 'Esperando su turno' : 'Waiting its turn');
      await expect(page.getByTestId('AssistantDraftWriting')).toContainText(es ? 'Escribiendo · 2 de 6' : 'Writing · 2 of 6');
      await expect(page.getByTestId('AssistantDraftCreate')).toBeDisabled();
      await expect(draft(page)).toHaveAttribute('data-name', es ? 'Shooter por equipos' : 'Team shooter');
      // A row can be reviewed meanwhile, and stays open while the others are written.
      await row(page, reloading).getByTestId('AssistantDraftOpen').click();
      await expect(row(page, reloading).getByTestId('AssistantDraftDefinition')).not.toHaveValue('');
      await shot(page, `207-writing-${language}`);

      // «Parar» keeps what is written, and the rest is one button away.
      await page.getByTestId('AssistantDraftStop').click();
      await expect(draft(page)).toHaveAttribute('data-writing', 'false');
      await expect(row(page, streak)).toContainText(es ? 'Sin escribir' : 'Not written');
      await expect(row(page, reloading).getByTestId('AssistantDraftEditor')).toBeVisible();
      await expect(page.getByTestId('AssistantDraftWriteLeft')).toHaveText(es ? 'Escribir las 5 que faltan' : 'Write the 5 missing');
      await expect(page.getByTestId('AssistantDraftCreate')).toHaveText(es ? 'Crear plantilla con 3' : 'Create template with 3');
      await shot(page, `210-stopped-${language}`);
      // «+» starts another conversation, and the draft is the first thing in it.
      await page.getByTestId('AssistantNew').click();
      await expect(page.getByTestId('AssistantText')).toHaveText(es ? 'Este borrador te estaba esperando. No es una plantilla hasta que la crees.' : 'This draft was waiting for you. It is not a template until you create it.');
      await expect(page.getByTestId('AssistantQuestion')).toHaveCount(0);
      say(clipper, 'release-draft');
      await page.getByTestId('AssistantDraftWriteLeft').click();
      await expect(page.getByTestId('AssistantDraftWriteLeft')).toHaveCount(0);
      await expect(page.getByTestId('AssistantDraftCreate')).toHaveText(es ? 'Crear plantilla con 8' : 'Create template with 8');
      await expect(page.getByTestId('AssistantDraftMarked')).toHaveText(es ? '8 de 8 marcadas · 3 por mirar' : '8 of 8 ticked · 3 worth a look');
      await shot(page, `197A-draft-${language}`);
    } finally { await clipper.stop(); }
  });

  test(`assistant draft (${language}): each row corrected, a change in words, created, and taken back`, async ({ page }) => {
    const clipper = await startClipper('assistant', language);
    try {
      await open(page, clipper);
      await page.getByTestId('AssistantInput').fill(ask);
      await paste(page, names.join('\n'));
      await page.getByTestId('AssistantSend').click();
      await expect(page.getByTestId('AssistantDraftCreate')).toBeEnabled();

      // 210: what is worth a look says why, in its row.
      await row(page, almost).getByTestId('AssistantDraftOpen').click();
      await expect(row(page, almost).getByTestId('AssistantDraftLook')).toContainText((es ? 'Se parece mucho a ' : 'It is very like ') + ready);
      await shot(page, `208A-row-${language}`);
      await row(page, laugh).getByTestId('AssistantDraftOpen').click();
      await expect(row(page, almost).getByTestId('AssistantDraftEditor')).toHaveCount(0);
      await expect(row(page, laugh)).toContainText(es ? '· sonido' : '· sound');
      await expect(row(page, laugh).getByTestId('AssistantDraftLook')).toContainText(es ? 'falta decir cuál' : 'does not say which');
      await row(page, laugh).getByTestId('AssistantDraftSound-laughter').click();
      await expect(row(page, laugh).getByTestId('AssistantDraftLook')).toHaveCount(0);

      // Its texts are saved while I type; a name that is not valid says so, and does not hold the texts back.
      await row(page, reloading).getByTestId('AssistantDraftOpen').click();
      const editor = row(page, reloading).getByTestId('AssistantDraftEditor');
      await editor.getByTestId('AssistantDraftDefinition').fill(es ? 'Se queda sin balas.' : 'Runs out of bullets.');
      await editor.getByTestId('AssistantDraftCategoryName').fill('a/b');
      await expect(editor.getByTestId('AssistantDraftCategoryError')).toBeVisible();
      await expect(editor.getByTestId('AssistantDraftFrom')).toHaveText(es ? 'Con tu texto' : 'With your own text');
      await expect(editor.getByTestId('AssistantDraftDefinition')).toHaveValue(es ? 'Se queda sin balas.' : 'Runs out of bullets.');
      await editor.getByTestId('AssistantDraftCategoryName').fill(es ? 'sin balas' : 'no bullets');
      await expect(row(page, es ? 'sin balas' : 'no bullets')).toBeVisible();
      await row(page, es ? 'sin balas' : 'no bullets').getByTestId('AssistantDraftAddExample').click();
      await expect(row(page, es ? 'sin balas' : 'no bullets').getByTestId('AssistantDraftExample')).toHaveCount(4);
      // Written again with a few words of mine.
      await row(page, streak).getByTestId('AssistantDraftOpen').click();
      await row(page, streak).getByTestId('AssistantDraftWords').fill(es ? 'lleva varias seguidas' : 'several in a row');
      await row(page, streak).getByTestId('AssistantDraftAgain').click();
      await expect(draft(page)).toHaveAttribute('data-writing', 'false');
      await expect(row(page, streak).getByTestId('AssistantDraftWords')).toHaveValue('');
      // One without its mark does not go in, and the template takes the name I give it.
      await row(page, retreat).getByTestId('AssistantDraftMark').uncheck();
      await expect(page.getByTestId('AssistantDraftCreate')).toHaveText(es ? 'Crear plantilla con 7' : 'Create template with 7');
      await page.getByTestId('AssistantDraftName').click();
      await page.getByTestId('AssistantDraftNameField').fill('Game communication');
      await page.getByTestId('AssistantDraftNameField').press('Enter');
      await expect(page.getByTestId('AssistantDraftNameError')).toBeVisible();
      await page.getByTestId('AssistantDraftNameField').fill('Mi shooter');
      await page.getByTestId('AssistantDraftNameField').press('Enter');
      await expect(draft(page)).toHaveAttribute('data-name', 'Mi shooter');

      // 197 A: a change in words. The two joined stay, without their mark, and the draft goes with the last answer (209 A).
      await page.getByTestId('AssistantInput').fill(es ? 'Junta las dos de la definitiva en una' : 'Join the two about the ultimate');
      await page.getByTestId('AssistantInput').press('Enter');
      const second = page.getByTestId('AssistantTurn').nth(1);
      await expect(second.getByTestId('AssistantDraft')).toBeVisible();
      await expect(page.getByTestId('AssistantTurn').first().getByTestId('AssistantDraft')).toHaveCount(0);
      await expect(second.getByTestId('AssistantText')).toContainText(es ? `Juntadas en definitiva: «${ready}», «${almost}»` : `Joined in ultimate`);
      await expect(row(page, ready)).toHaveAttribute('data-on', 'false');
      await expect(row(page, es ? 'definitiva' : 'ultimate')).toHaveAttribute('data-state', 'Ready');
      await shot(page, `209A-joined-${language}`);

      // «Crear plantilla»: what was done stays in its place, and its link shows it in Categorías.
      await expect(page.getByTestId('AssistantDraftCreate')).toHaveText(es ? 'Crear plantilla con 6' : 'Create template with 6');
      // What I have just typed goes in, though it was not saved yet.
      await row(page, hello).getByTestId('AssistantDraftOpen').click();
      const greets = es ? 'Saluda a quien llega.' : 'Greets whoever comes.';
      await row(page, hello).getByTestId('AssistantDraftDefinition').fill(greets);
      await page.getByTestId('AssistantDraftCreate').click();
      const done = second.getByTestId('AssistantResult');
      await expect(done).toContainText(es ? 'Plantilla «Mi shooter» creada con 6 categorías' : 'Template “Mi shooter” created with 6 categories');
      await expect(draft(page)).toHaveCount(0);
      await second.getByTestId('AssistantLink').click();
      await expect(page.getByTestId('TemplateTitle')).toHaveText('Mi shooter');
      await shot(page, `210-created-${language}`);
      await done.getByTestId('AssistantUndo').click();
      await expect(done).toHaveAttribute('data-state', 'Undone');
      await expect(draft(page)).toHaveAttribute('data-name', 'Mi shooter');
      await expect(row(page, hello).getByTestId('AssistantDraftOpen')).toContainText(greets);
      // The link to the template that is gone shows the first one there is.
      await second.getByTestId('AssistantLink').click();
      await expect(page.getByTestId('TemplateTitle')).toHaveText('Game communication');
      // «Descartar», and back.
      await page.getByTestId('AssistantDraftDiscard').click();
      await expect(draft(page)).toHaveCount(0);
      await second.getByTestId('AssistantUndo').click();
      await expect(draft(page)).toBeVisible();
      // In a wide panel the row's texts have the fields side by side; in a narrow one the definition goes under the name.
      await page.setViewportSize({ width: 2048, height: 1152 });
      const grip = (await page.getByTestId('AssistantGrip').boundingBox())!;
      await page.mouse.move(grip.x + grip.width / 2, 500);
      await page.mouse.down();
      await page.mouse.move(grip.x - 700, 500, { steps: 4 });
      await page.mouse.up();
      await row(page, hello).getByTestId('AssistantDraftOpen').click();
      await shot(page, `208A-wide-${language}`);
      await row(page, hello).getByTestId('AssistantDraftOpen').click();
      await page.getByTestId('AssistantGrip').dblclick();
      await row(page, hello).getByTestId('AssistantDraftOpen').click();
      await shot(page, `208A-narrow-${language}`);
      const name = (await row(page, laugh).locator('b').boundingBox())!, under = (await row(page, laugh).locator('.d').boundingBox())!;
      expect(under.y).toBeGreaterThan(name.y + 8);
    } finally { await clipper.stop(); }
  });
}
