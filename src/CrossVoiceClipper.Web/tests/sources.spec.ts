// L3.2: «Fuentes» in the browser (41 B, 42 A and C with 91 A, 43 A; D156–D158) against the «sources» scenario, whose media, language
// and link tools are the tests' fakes: copies take a moment, the second file detected reads as a doubtful language, a file holds
// no audio, a file brings an English and a Spanish track, and a playlist link is refused.
import { existsSync, readdirSync } from 'node:fs';
import path from 'node:path';
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

const sep = process.platform === 'win32' ? '\\' : '/';

async function openProject(page: Page, name: string) {
  await page.getByTestId('ProjectRow').filter({ hasText: name }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
}

for (const language of ['es', 'en'] as const) {
  test(`sources (${language}): the table, a folder's episodes, a doubtful language, retry, the preview and its range, remove`, async ({ page }) => {
    const clipper = await startClipper('sources', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page, 'Mandalorian');
      // D158: a project with a template opens on «Fuentes», between Resumen and Ajustes del proyecto.
      // L3.3 (D160): «Voces» joins between Fuentes and Ajustes del proyecto.
      await expect(page.locator('[role="tab"]')).toHaveCount(7);
      await expect(page.getByTestId('ProjectTabSources')).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('SourceRow')).toHaveCount(4);
      // D156: the tab opened the project in the Engine, so its files are copied: the file without audio fails.
      const broken = page.getByTestId('SourceRow').filter({ hasText: 'Notas rotas' });
      await expect(broken.getByTestId('SourceState')).toHaveAttribute('data-state', 'Failed', { timeout: 20_000 });
      const bts = page.getByTestId('SourceRow').filter({ hasText: language === 'es' ? 'Detrás de las cámaras' : 'Detrás de las cámaras' });
      await expect(bts.getByTestId('SourceState')).toHaveAttribute('data-state', 'Ready');
      await expect(page.getByTestId('SourceRow').filter({ hasText: 'Title of 1234' })).toHaveCount(1);
      await expect(page.getByTestId('SourceWatched')).toBeVisible();
      // A folder unfolds into its episodes; the doubtful one is confirmed with ✓.
      const folder = page.getByTestId('SourceRow').filter({ hasText: 'Temporada 1' });
      await folder.getByTestId('SourceToggle').click();
      await expect(page.getByTestId('SourceFileRow')).toHaveCount(3);
      await expect(page.getByTestId('FileConfirm')).toHaveCount(1);
      await shot(page, `41B-sources-${language}`);
      await page.getByTestId('FileConfirm').click();
      await expect(page.getByTestId('FileConfirm')).toHaveCount(0);
      // The language of a single file, chosen in its row.
      await bts.getByTestId('SourceLanguage').selectOption('es');
      await expect(bts.getByTestId('SourceLanguage')).toHaveValue('es');
      // «Reintentar» queues the failed file again (it fails again).
      await broken.getByTestId('SourceMenu').click();
      await expect(page.getByTestId('SourceMenuOpenOrigin')).toBeVisible();
      await page.getByTestId('SourceMenuRetry').click();
      await expect(broken.getByTestId('SourceState')).toHaveAttribute('data-state', 'Failed', { timeout: 20_000 });

      // 43 A: the preview with its range, saved by itself and kept after a reload.
      await bts.dblclick();
      const detail = page.getByTestId('SourceDetail');
      await expect(detail).toBeVisible();
      await expect(detail.getByTestId('RangeWhole')).toHaveAttribute('aria-checked', 'true');
      await detail.getByTestId('RangePart').click();
      await expect(detail.getByTestId('RangeStart')).toHaveValue('00:01:12');
      await detail.getByTestId('RangeEnd').fill('00:20:00');
      await detail.getByTestId('RangeEnd').press('Enter');
      await expect(detail.getByTestId('RangeEnd')).toHaveValue('00:20:00');
      await detail.getByTestId('SourcePlay').click();
      await expect(detail.getByTestId('SourcePlay')).toHaveAttribute('data-playing', 'true');
      await shot(page, `43A-preview-${language}`);
      await detail.getByTestId('SourcePlay').click();
      await expect(detail.getByTestId('SourcePlay')).toHaveAttribute('data-playing', 'false');
      await page.waitForTimeout(700);
      await page.reload();
      await expect(page.getByTestId('SourceRow')).toHaveCount(4);
      await page.getByTestId('SourceRow').filter({ hasText: 'Detrás de las cámaras' }).getByTestId('SourceMenu').click();
      await page.getByTestId('SourceMenuPreview').click();
      await expect(page.getByTestId('RangePart')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('RangeStart')).toHaveValue('00:01:12');
      await expect(page.getByTestId('RangeEnd')).toHaveValue('00:20:00');
      await page.getByTestId('SourceDetailClose').click();

      // Removing a source asks first.
      await page.getByTestId('SourceRow').filter({ hasText: 'Notas rotas' }).getByTestId('SourceMenu').click();
      await page.getByTestId('SourceMenuRemove').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('SourceRow')).toHaveCount(3);
      await expect(page.getByTestId('SourcesCount')).toContainText('3');
    } finally {
      await clipper.stop();
    }
  });

  test(`sources (${language}): add files, a file with two tracks, a link, a refused link and folder, a dropped upload, Ctrl+V`, async ({ page, browserName }) => {
    const clipper = await startClipper('sources', language);
    const media = path.join(clipper.data, 'media');
    try {
      await page.goto(clipper.launch);
      await openProject(page, 'Mandalorian');
      await expect(page.getByTestId('SourceRow')).toHaveCount(4);

      // Archivos: Clipper's folder window lists only video and audio (D157); one file without tracks is added at once.
      await page.getByTestId('AddSource').click();
      await page.getByTestId('AddFiles').click();
      const picker = page.getByTestId('SourceFilePicker');
      await expect(picker.getByTestId('FolderPath')).not.toHaveValue('');
      await picker.getByTestId('FolderPath').fill(media);
      await picker.getByTestId('FolderPath').press('Enter');
      await expect(picker.getByTestId('FolderEntry').filter({ hasText: 'Entrevista.mp4' })).toBeVisible();
      await expect(picker.getByTestId('FolderEntry').filter({ hasText: 'leeme.txt' })).toHaveCount(0);
      await picker.getByTestId('FolderEntry').filter({ hasText: 'Entrevista.mp4' }).click();
      await picker.getByTestId('FolderEntry').filter({ hasText: 'Raid en Customs.mkv' }).click({ modifiers: ['Control'] });
      await expect(picker.getByTestId('FolderChosen')).toContainText('2');
      await shot(page, `142A-files-${language}`);
      await picker.getByTestId('FolderChoose').click();
      await expect(page.getByTestId('AddSourceDialog')).toBeHidden();
      await expect(page.getByTestId('SourceRow')).toHaveCount(6);

      // A file with an English and a Spanish track stays in the dialog at «Pista de audio» (91 A).
      await page.getByTestId('AddSource').click();
      await page.getByTestId('AddFiles').click();
      await expect(picker.getByTestId('FolderPath')).not.toHaveValue('');
      await picker.getByTestId('FolderPath').fill(media);
      await picker.getByTestId('FolderPath').press('Enter');
      await picker.getByTestId('FolderEntry').filter({ hasText: 'Película dual.mkv' }).dblclick();
      const dialog = page.getByTestId('AddSourceDialog');
      await expect(dialog.getByTestId('AddTrackRow')).toHaveCount(2);
      await expect(dialog.getByTestId('AddTrackRow').first()).toHaveAttribute('aria-checked', 'true');
      await dialog.getByTestId('AddTrackRow').nth(1).click();
      await dialog.getByTestId('AddTrackListen').nth(1).click();
      await expect(dialog.getByTestId('AddTrackListen').nth(1)).toHaveText(language === 'es' ? 'Parar' : 'Stop');
      await shot(page, `91A-tracks-${language}`);
      await dialog.getByTestId('AddSourceConfirm').click();
      await expect(dialog).toBeHidden();
      const dual = page.getByTestId('SourceRow').filter({ hasText: 'Película dual' });
      await expect(dual).toHaveCount(1);
      await dual.getByTestId('SourceMenu').click();
      await page.getByTestId('SourceMenuPreview').click({ timeout: 20_000 });
      await expect(page.getByTestId('SourceDetailTrack')).toContainText('2');
      await page.getByTestId('SourceDetailClose').click();

      // A playlist is refused with its reason; a video link is checked and added.
      await page.getByTestId('AddSource').click();
      await dialog.getByTestId('AddLink').click();
      await dialog.getByTestId('LinkBox').fill('https://www.youtube.com/playlist?list=PL0000');
      await expect(dialog.getByTestId('AddSourceError')).toBeVisible();
      await expect(dialog.getByTestId('AddSourceConfirm')).toBeDisabled();
      await dialog.getByTestId('LinkBox').fill('https://www.youtube.com/watch?v=zzzz9999');
      await expect(dialog.getByTestId('LinkCard')).toBeVisible();
      await expect(dialog.getByTestId('LinkTitle')).toHaveText('Title of 9999');
      await shot(page, `42A-link-${language}`);
      await dialog.getByTestId('AddSourceConfirm').click();
      await expect(dialog).toBeHidden();
      await expect(page.getByTestId('SourceRow')).toHaveCount(8);

      // The same folder as a folder source is refused, with the reason in the dialog.
      await page.getByTestId('AddSource').click();
      await dialog.getByTestId('AddFolder').click();
      const folders = page.getByTestId('SourceFolderPicker');
      await expect(folders.getByTestId('FolderPath')).not.toHaveValue('');
      await folders.getByTestId('FolderPath').fill(media + sep + 'Temporada 1');
      await folders.getByTestId('FolderPath').press('Enter');
      await folders.getByTestId('FolderChoose').click();
      await expect(dialog.getByTestId('AddSourceError')).toBeVisible();
      await dialog.getByTestId('AddSourceCancel').click();

      // D157: files dropped from the file manager are uploaded, added, and their upload deleted once copied; a folder is not.
      await page.evaluate(() => {
        const target = document.querySelector('.sources-main')!;
        const data = new DataTransfer();
        data.items.add(new File(['AUDIO dropped 700000'], 'Soltado.mkv'));
        data.items.add(new File(['text'], 'nota.txt'));
        target.dispatchEvent(new DragEvent('dragover', { dataTransfer: data, bubbles: true, cancelable: true }));
        target.dispatchEvent(new DragEvent('drop', { dataTransfer: data, bubbles: true, cancelable: true }));
      });
      const dropped = page.getByTestId('SourceRow').filter({ hasText: 'Soltado' });
      await expect(dropped).toHaveCount(1);
      await expect(page.getByTestId('SourcesNotice')).toContainText('nota.txt');
      await expect(dropped.getByTestId('SourceState')).toHaveAttribute('data-state', 'Ready', { timeout: 20_000 });
      await dropped.getByTestId('SourceMenu').click();
      await expect(page.getByTestId('SourceMenuOpenOrigin')).toHaveCount(0);
      await page.keyboard.press('Escape');
      const uploads = path.join(clipper.library, 'Mandalorian', 'uploads');
      await expect.poll(() => !existsSync(uploads) || readdirSync(uploads).length === 0).toBe(true);

      // Ctrl+V with a link opens «Añadir fuente» on it.
      // Chromium asks for the clipboard's permission (the Kubuntu bench); Firefox has no such permission to grant.
      if (browserName === 'chromium') await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
      await page.getByTestId('SourcesCount').click();
      await page.evaluate(() => navigator.clipboard.writeText('https://www.youtube.com/watch?v=pppp5555'));
      await page.keyboard.press('Control+V');
      await expect(dialog.getByTestId('LinkBox')).toHaveValue('https://www.youtube.com/watch?v=pppp5555');
      await expect(dialog.getByTestId('LinkCard')).toBeVisible();
      await dialog.getByTestId('AddSourceCancel').click();
    } finally {
      await clipper.stop();
    }
  });

  test(`sources (${language}): an empty project (42 C) and its summary`, async ({ page }) => {
    const clipper = await startClipper('sources', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page, language === 'es' ? 'Vacío' : 'Empty');
      await expect(page.getByTestId('SourcesEmpty')).toBeVisible();
      await shot(page, `42C-empty-${language}`);
      await page.getByTestId('EmptyAddLink').click();
      await expect(page.getByTestId('LinkBox')).toBeFocused();
      await page.getByTestId('LinkBox').fill('https://www.twitch.tv/videos/1234567');
      await expect(page.getByTestId('LinkCard')).toBeVisible();
      await page.getByTestId('AddSourceConfirm').click();
      await expect(page.getByTestId('SourceRow')).toHaveCount(1);
      // Resumen shows the next step and «Ver las fuentes».
      await page.getByTestId('ProjectTabSummary').click();
      await expect(page.getByTestId('ProjectSourceCount')).toBeVisible();
      await page.getByTestId('SummaryShowSources').click();
      await expect(page.getByTestId('SourcesTab')).toBeVisible();
    } finally {
      await clipper.stop();
    }
  });

  test(`sources (${language}): two tabs on two projects (D156)`, async ({ browser }) => {
    const clipper = await startClipper('sources', language);
    const context = await browser.newContext({ viewport: { width: 1600, height: 900 } });
    try {
      const one = await context.newPage();
      await one.goto(clipper.launch);
      await openProject(one, 'Mandalorian');
      await expect(one.getByTestId('SourceRow')).toHaveCount(4);
      await expect(one.getByTestId('WorkingElsewhere')).toHaveCount(0);
      // A second tab of the same Clipper (the launcher gives another launch address).
      clipper.process.stdin!.write('launch\n');
      const second = await new Promise<string>(resolve => clipper.process.stdout!.once('data', (chunk: Buffer) => resolve(chunk.toString('utf8').trim())));
      const two = await context.newPage();
      await two.goto(second);
      await openProject(two, 'Escape from Tarkov');
      await expect(two.getByTestId('SourceRow')).toHaveCount(1);
      // 141 A: the tab that opens a project takes the work; the other says so.
      await expect(one.getByTestId('WorkingElsewhere')).toContainText('Escape from Tarkov');
      await expect(two.getByTestId('WorkingElsewhere')).toHaveCount(0);
      await shot(one, `141A-waiting-${language}`);
      await one.getByTestId('WorkHere').click();
      await expect(one.getByTestId('WorkingElsewhere')).toHaveCount(0);
      await expect(two.getByTestId('WorkingElsewhere')).toContainText('Mandalorian');
      // Back to Projects in the working tab: the project the other tab shows goes on.
      await one.getByTestId('BackToProjects').click();
      await expect(two.getByTestId('WorkingElsewhere')).toHaveCount(0);
      // Closing a tab stops nothing (D144): the project it opened is still the one working.
      await openProject(one, 'Mandalorian');
      await expect(two.getByTestId('WorkingElsewhere')).toContainText('Mandalorian');
      await one.close();
      await two.waitForTimeout(1500);
      await expect(two.getByTestId('WorkingElsewhere')).toContainText('Mandalorian');
    } finally {
      await context.close();
      await clipper.stop();
    }
  });
}
