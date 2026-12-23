// M7.4 (D270, D271): repeated sources, against the «repeats» scenario: «Patrulla Galáctica», whose second season's first episode is there in two qualities, with a
// deleted scene inside its second episode and a Christmas special that is its third one again, all prepared and compared before the Host starts. Fuentes marks
// them in their rows (214 A); the assistant answers with Clipper's list and a card of the files left over (215 A). The model is the fixture's fake: what a question
// has after «>> » is its answer.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

async function openSources(page: Page) {
  await page.getByTestId('ProjectRow').filter({ hasText: 'Patrulla Galáctica' }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('ProjectTabSources').click();
  await expect(page.getByTestId('SourcesTab')).toBeVisible();
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`repeats (${language}): Fuentes says what each file repeats, «Sobra» on the copies left over, «Repetidos» picks them, and a file of its own is excluded too`, async ({ page }) => {
    const clipper = await startClipper('repeats', language);
    try {
      await page.goto(clipper.launch);
      await openSources(page);
      const folder = page.getByTestId('SourceRow').filter({ hasText: 'Temporada 2' });
      const special = page.getByTestId('SourceRow').filter({ hasText: 'Especial de Navidad' });
      await expect(folder.getByTestId('SourceRepeatsNotice')).toHaveText(es ? '● 2 sobran: repiten lo que se dice en otro archivo' : '● 2 left over: they repeat what other files say');
      // A file of its own that is the third episode again: left over, since the folder's copy comes first in Fuentes.
      await expect(special.getByTestId('SourceLeftOver')).toHaveText(es ? 'Sobra' : 'Left over');
      await expect(special.getByTestId('SourceRepeat')).toHaveText(es ? 'Lo mismo que «Patrulla.Galactica.S02E03.1080p.mkv» · 100 %' : 'The same as “Patrulla.Galactica.S02E03.1080p.mkv” · 100 %');

      await folder.getByTestId('SourceToggle').click();
      const rows = page.getByTestId('SourceFileRow');
      // By its name: a row's line names the other file too.
      const row = (name: string) => page.locator(`[data-testid="SourceFileRow"][data-name="${name}"]`);
      await expect(rows).toHaveCount(5);
      await expect(page.getByTestId('SourceFilterRepeats')).toHaveText(es ? 'Repetidos 2' : 'Repeated 2');
      const copy = row('Patrulla Galáctica T2x01 720p.mp4');
      await expect(copy.getByTestId('SourceLeftOver')).toHaveCount(1);
      await expect(copy.getByTestId('SourceRepeat')).toHaveText(es ? /^Lo mismo que «Patrulla\.Galactica\.S02E01\.1080p\.mkv» · \d+ %$/ : /^The same as “Patrulla\.Galactica\.S02E01\.1080p\.mkv” · \d+ %$/);
      await expect(row('Patrulla.Galactica.S02E01.1080p.mkv').getByTestId('SourceKept')).toHaveText(es ? 'Se queda' : 'Stays');
      await expect(row('Escena eliminada - El hangar.mkv').getByTestId('SourceRepeat')).toHaveText(es ? /^Está dentro de «Patrulla\.Galactica\.S02E02\.1080p\.mkv» · 100 %$/ : /^Inside “Patrulla\.Galactica\.S02E02\.1080p\.mkv” · 100 %$/);
      await expect(row('Patrulla.Galactica.S02E02.1080p.mkv').getByTestId('SourceRepeat')).toHaveText(es ? 'Contiene «Escena eliminada - El hangar.mkv»' : 'Holds “Escena eliminada - El hangar.mkv”');
      await expect(rows.getByTestId('SourceLeftOver')).toHaveCount(2);
      await shot(page, `214A-in-its-row-${language}`);

      // «Repetidos» (D299): each file that stays with its copies under it; its select-all takes the ones left over, and says so.
      await page.getByTestId('SourceFilterRepeats').click();
      await expect(rows).toHaveCount(4);
      expect(await rows.evaluateAll(all => all.map(r => (r as HTMLElement).dataset.name))).toEqual(['Patrulla.Galactica.S02E01.1080p.mkv', 'Patrulla Galáctica T2x01 720p.mp4',
        'Patrulla.Galactica.S02E02.1080p.mkv', 'Escena eliminada - El hangar.mkv']);
      await expect(page.getByTestId('SourceSelectHint')).toHaveText(es ? 'La casilla marca los que sobran; se queda uno de cada' : 'The box selects the ones left over; one of each stays');
      await page.getByTestId('SourceSelectAll').click();
      await expect(page.getByTestId('SourceSelectedCount')).toHaveText(es ? '2 seleccionados' : '2 selected');
      await expect(row('Patrulla.Galactica.S02E01.1080p.mkv').getByTestId('SourceItemSelect')).not.toBeChecked();
      await shot(page, `214A2-filter-${language}`);
      await folder.getByTestId('SourceMenu').click();
      await page.getByTestId('SourceMenuExcludeSelected').click();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('SourceFilterExcluded')).toHaveText(es ? 'Excluidos 2' : 'Excluded 2');
      await expect(folder.getByTestId('SourceRepeatsNotice')).toHaveCount(0);
      // Excluded, they still say what they repeat, and are no longer left over.
      await page.getByTestId('SourceFilterExcluded').click();
      await expect(rows).toHaveCount(2);
      await expect(rows.getByTestId('SourceRepeat')).toHaveCount(2);
      await expect(rows.getByTestId('SourceLeftOver')).toHaveCount(0);

      // D271: a file of its own, from its «⋯».
      await special.getByTestId('SourceMenu').click();
      await page.getByTestId('SourceMenuExclude').click();
      await expect(page.getByTestId('ConfirmDialog')).toContainText(es ? '¿Excluir «Especial de Navidad.mkv» del proyecto?' : 'Exclude “Especial de Navidad.mkv” from the project?');
      await page.getByTestId('ConfirmAction').click();
      await expect(special.getByTestId('SourceItemExcluded')).toHaveCount(1);
      await expect(special.getByTestId('SourceLeftOver')).toHaveCount(0);
      await special.getByTestId('SourceMenu').click();
      await page.getByTestId('SourceMenuInclude').click();
      await expect(special.getByTestId('SourceItemExcluded')).toHaveCount(0);
      await expect(special.getByTestId('SourceLeftOver')).toHaveCount(1);
    } finally {
      await clipper.stop();
    }
  });

  test(`repeats (${language}): the assistant answers with Clipper's list, its card marks the files left over, and an order waits on the same card`, async ({ page }) => {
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
      // The first request chose «sources»; the words say it is about repeated files, so Clipper's list goes with the answer.
      const answered = await ask(es ? 'Mírame las fuentes y dime cuáles están repetidas >> ABOUT sources | Hay archivos que se repiten.'
        : 'Look at my sources and tell me which are repeated >> ABOUT sources | Some files repeat others.');
      const files = answered.getByTestId('AssistantFile');
      await expect(files).toHaveCount(3);
      await expect(answered.getByTestId('AssistantFigures')).toHaveCount(0);
      await expect(answered.getByTestId('AssistantFilesMarked')).toHaveText(es ? '3 de 3 marcados' : '3 of 3 marked');
      await expect(answered.getByTestId('AssistantStepTitle')).toHaveText(es ? 'Excluir 3 archivos del proyecto' : 'Exclude 3 files from the project');
      await expect(files.filter({ hasText: 'El hangar' })).toContainText(es ? 'dentro de «Patrulla.Galactica.S02E02.1080p.mkv» · 100 %' : 'inside “Patrulla.Galactica.S02E02.1080p.mkv” · 100 %');
      await expect(answered.getByTestId('AssistantLeftOut')).toHaveText(es ? 'Otro doblaje del mismo capítulo no se encuentra: dice otras palabras.' : 'Another dubbing of the same episode is not found: it says other words.');
      await shot(page, `215A-card-${language}`);

      // The scene unmarked: two files go; «Deshacer» brings them back.
      await files.filter({ hasText: 'El hangar' }).getByTestId('AssistantFileMark').uncheck();
      await expect(answered.getByTestId('AssistantCardRun')).toHaveText(es ? 'Excluir 2' : 'Exclude 2');
      await answered.getByTestId('AssistantCardRun').click();
      const done = answered.getByTestId('AssistantResult');
      await expect(done).toHaveAttribute('data-state', 'Done');
      // It names them, so what went is seen even when the card went by itself.
      await expect(done).toContainText(es ? /2 archivos excluidos del proyecto: .*T2x01.*, Especial de Navidad\.mkv\. Sus clips se quedan en la Biblioteca/
        : /2 files excluded from the project: .*T2x01.*, Especial de Navidad\.mkv\. Their clips stay in the Library/);
      const special = page.getByTestId('SourceRow').filter({ hasText: 'Especial de Navidad' });
      await expect(special.getByTestId('SourceItemExcluded')).toHaveCount(1);
      await shot(page, `216-done-${language}`);
      await done.getByTestId('AssistantUndo').click();
      await expect(done).toHaveAttribute('data-state', 'Undone');
      await expect(special.getByTestId('SourceItemExcluded')).toHaveCount(0);

      // An order, with «Preguntar cada vez»: the same card, waiting; the model is not asked.
      const ordered = await ask(es ? 'excluye los repetidos' : 'exclude the repeated files');
      await expect(ordered.getByTestId('AssistantFile')).toHaveCount(3);
      await expect(ordered.getByTestId('AssistantCardRun')).toHaveText(es ? 'Excluir 3' : 'Exclude 3');
    } finally {
      await clipper.stop();
    }
  });
}
