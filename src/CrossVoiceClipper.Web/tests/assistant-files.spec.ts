import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

async function openSources(page: Page) {
  await page.getByTestId('ProjectRow').filter({ hasText: 'Patrulla Galáctica' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('ProjectTabSources').click();
  await expect(page.getByTestId('SourcesTab')).toBeVisible();
}

// D298: the assistant takes files out of a project by a rule about their names, on the deletion card, and excludes and includes them.
for (const language of ['es', 'en'] as const) {
  const es = language === 'es';
  test(`assistant files (${language}): files taken out by a rule wait on the deletion card with the copy that stays, and are excluded and included again`, async ({ page }) => {
    const clipper = await startClipper('repeats', language);
    try {
      await page.goto(clipper.launch);
      await openSources(page);
      await page.getByTestId('AssistantTab').click();
      const turns = page.getByTestId('AssistantTurn');
      const ask = async (question: string) => {
        const before = await turns.count();
        await page.getByTestId('AssistantInput').fill(question);
        await page.getByTestId('AssistantInput').press('Enter');
        const turn = turns.nth(before);
        await expect(turn).toHaveAttribute('data-state', 'Done');
        return turn;
      };
      const removed = await ask((es ? 'borra las fuentes que empiecen por Patrulla' : 'delete the sources that start with Patrulla') + ' >> DO | remove files starting with "Patrulla"');
      const files = removed.getByTestId('AssistantFile');
      await expect(files).toHaveCount(4);
      await expect(removed.getByTestId('AssistantStepTitle')).toHaveText(es ? 'Quitar 4 archivos del proyecto' : 'Remove 4 files from the project');
      await expect(removed.getByTestId('AssistantCardRun')).toHaveText(es ? 'Quitar 4' : 'Remove 4');
      // By the name each row starts with: another row's note may name the same file.
      const file = (name: string) => files.filter({ hasText: new RegExp('^\\s*' + name) });
      const last = file('Patrulla.Galactica.S02E03');
      await expect(last).toContainText(es ? 'Se queda «Especial de Navidad.mkv», que dice lo mismo (100 %)' : '“Especial de Navidad.mkv” stays, which says the same (100 %)');
      await expect(file('Patrulla.Galactica.S02E01')).toContainText(es ? 'También se quita «Patrulla Galáctica T2x01 720p.mp4», su otra copia' : '“Patrulla Galáctica T2x01 720p.mp4”, its other copy, goes too');
      // Pointed at, a file says its whole name and the rest of its words.
      await expect(last.locator('.t')).toHaveAttribute('title', /S02E03[^\n]*\n.*Especial de Navidad\.mkv/);
      await shot(page, `298-remove-${language}`);

      // Only the marked one goes, and the ones left stay as they were.
      for (const name of ['Patrulla.Galactica.S02E01', 'Patrulla.Galactica.S02E02', 'Patrulla Galáctica T2x01']) await file(name).getByTestId('AssistantFileMark').uncheck();
      await removed.getByTestId('AssistantCardRun').click();
      await expect(removed.getByTestId('AssistantResult')).toHaveAttribute('data-state', 'Done');
      await expect(removed.getByTestId('AssistantResult')).toContainText(es ? '1 archivo quitado del proyecto: Patrulla.Galactica.S02E03.1080p.mkv' : '1 file removed from the project: Patrulla.Galactica.S02E03.1080p.mkv');
      await expect(removed.getByTestId('AssistantUndo')).toHaveCount(0);

      // Excluded by name, and back: with «Revisión automática» too, both wait to be pressed.
      await page.getByTestId('AssistantMode').click();
      await page.getByTestId('AssistantMode-auto').click();
      await expect(page.getByTestId('AssistantMode')).toHaveAttribute('data-mode', 'auto');
      const special = page.getByTestId('SourceRow').filter({ hasText: 'Especial de Navidad' });
      const excluded = await ask((es ? 'excluye el especial' : 'exclude the special') + ' >> DO | exclude files containing "especial"');
      await expect(excluded.getByTestId('AssistantCardRun')).toBeEnabled();
      await expect(special.getByTestId('SourceItemExcluded')).toHaveCount(0);
      await excluded.getByTestId('AssistantCardRun').click();
      await expect(special.getByTestId('SourceItemExcluded')).toHaveCount(1);
      const included = await ask((es ? 'vuelve a incluir el especial de Navidad en el proyecto, que lo quiero con los otros' : 'include it again') + ' >> DO | include files containing "especial"');
      await expect(included.getByTestId('AssistantCardRun')).toHaveText(es ? 'Incluir de nuevo' : 'Include again');
      await included.getByTestId('AssistantCardRun').click();
      await expect(special.getByTestId('SourceItemExcluded')).toHaveCount(0);

      // A rule that finds nothing says so, with no card.
      const none = await ask((es ? 'borra del proyecto las fuentes que empiecen por ZZZ, que ya no las quiero' : 'delete the ones that start with ZZZ') + ' >> DO | remove files starting with "ZZZ"');
      await expect(none).toContainText(es ? 'Ningún archivo de este proyecto empieza por «ZZZ».' : 'No file of this project starts with “ZZZ”.');
      await expect(none.getByTestId('AssistantCardRun')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });
}
