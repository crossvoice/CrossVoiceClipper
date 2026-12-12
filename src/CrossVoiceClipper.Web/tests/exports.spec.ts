// L3.6: «Exportación» in the browser (81 B with sheet 83, 82 B with its dialog, the export folder in Ajustes; D120–D122, D166, D167)
// against the «exports» scenario: «Mandalorian» extracted with the tests' keyword classifier (the first episode Mando's, the second
// Cara Dune's), exported once to «WAV 48 kHz» for every character, then one of Mando's published clips rejected; S8's fake encoder,
// which «hold-export» holds; a profile of the user's own «MP3 para Discord»; the export folder inside the fixture's data; «Escape from
// Tarkov» without characters.
import { mkdirSync } from 'node:fs';
import path from 'node:path';
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

async function openExport(page: Page, project = 'Mandalorian') {
  await page.getByTestId('ProjectRow').filter({ hasText: project }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
  await page.getByTestId('ProjectTabExport').click();
  await expect(page.getByTestId('ProjectTabExport')).toHaveAttribute('aria-selected', 'true');
  await expect(page.getByTestId('ExportProfiles')).toBeVisible();
}

/** Chooses a folder in Clipper's folder window (121 A) by typing its path. */
async function pickFolder(page: Page, folder: string) {
  const browser = page.getByTestId('ExportFolderBrowser');
  await expect(browser).toBeVisible();
  await expect(browser.getByTestId('FolderPath')).not.toHaveValue('');
  await browser.getByTestId('FolderPath').fill(folder);
  await browser.getByTestId('FolderPath').press('Enter');
  await expect(browser.getByTestId('FolderPath')).toHaveValue(folder);
  await browser.getByTestId('FolderChoose').click();
  await expect(browser).toHaveCount(0);
}

const send = (clipper: Clipper, line: string) => clipper.process.stdin!.write(line + '\n');

/** Holds the next export after its first file; the fixture says so before the check goes on. */
async function holdExport(clipper: Clipper): Promise<void> {
  const held = new Promise<void>(resolve => {
    const listen = (chunk: Buffer) => { if (chunk.toString('utf8').includes('held-export')) { clipper.process.stdout!.off('data', listen); resolve(); } };
    clipper.process.stdout!.on('data', listen);
  });
  send(clipper, 'hold-export');
  await held;
}

async function secondLaunch(clipper: Clipper): Promise<string> {
  send(clipper, 'launch');
  return new Promise<string>(resolve => clipper.process.stdout!.once('data', (chunk: Buffer) => resolve(chunk.toString('utf8').trim())));
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`exports (${language}): the tab, a .cvo's Overlay page, progress and cancel in two tabs, export, synchronizing a folder, the export folder`, async ({ page, browserName }) => {
    const clipper = await startClipper('exports', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      // D166 point 1: Exportación between Biblioteca and Ajustes del proyecto, without a badge.
      // N2 (D212): «Compositor» joins between Biblioteca and Exportación.
      await expect(page.locator('[role="tab"]')).toHaveCount(8);
      await expect(page.locator('[role="tab"]').nth(5)).toHaveAttribute('data-testid', 'ProjectTabComposer');
      await expect(page.locator('[role="tab"]').nth(6)).toHaveAttribute('data-testid', 'ProjectTabExport');
      await expect(page.getByTestId('ProjectTabExport')).toHaveText(es ? 'Exportación' : 'Export');
      await page.getByTestId('ProjectTabExport').click();

      // 81 B: the profiles as cards with the project's last one chosen (WAV 48 kHz, every character), and what changes against the
      // earlier export (D118): the rejected clip's file goes to the Recycle Bin.
      await expect(page.getByTestId('ExportProfiles').getByRole('radio')).toHaveCount(5);
      await expect(page.getByTestId('ExportProfile_wav-48')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('ExportProfiles')).toContainText('MP3 para Discord');
      await expect(page.getByTestId('ExportCharacter')).toHaveValue('');
      await expect(page.getByTestId('ExportSync_del')).toContainText('1');
      await expect(page.getByTestId('ExportSync_add')).toContainText('0');
      await expect(page.getByTestId('ExportReplaces')).toContainText(es ? 'Actualiza la carpeta exportada' : 'Updates the folder exported');
      await expect(page.getByTestId('ExportDestination')).toHaveText(new RegExp(`^Exportaciones[\\\\/]Mandalorian[\\\\/]WAV 48 kHz$`));
      await expect(page.getByTestId('ExportHistoryRow')).toHaveCount(1);
      await shot(page, `81B-export-folder-${language}`);

      // A .cvo: the Overlay page with every active category as a Voiceline, empty ones dimmed (D121 point 3), and one character.
      await page.getByTestId('ExportProfile_overlay').click();
      await expect(page.getByTestId('ExportOverlayPage')).toBeVisible();
      await expect(page.getByTestId('ExportVoiceline_follow')).not.toHaveClass(/empty/);
      expect(await page.locator('.overlay-line.empty').count()).toBeGreaterThan(0);
      await expect(page.getByTestId('ExportLeftOut')).toContainText(es ? 'voicelines vacías' : 'empty voicelines');
      await expect(page.getByTestId('ExportCharacter').locator('option')).toHaveCount(2);
      await expect(page.getByTestId('ExportStart')).toContainText('.cvo');
      await expect(page.getByTestId('ExportGenerated')).toContainText(es ? '1 página' : '1 page');
      await shot(page, `81B-export-cvo-${language}`);
      // The other character: the page and the file follow the choice.
      const cara = await page.getByTestId('ExportCharacter').locator('option', { hasText: 'Cara Dune' }).getAttribute('value');
      await page.getByTestId('ExportCharacter').selectOption(cara!);
      await expect(page.getByTestId('ExportStart')).toContainText('Cara Dune.cvo');
      await expect(page.getByTestId('ExportOverlayPage')).toContainText('Cara Dune');

      // Sheet 83: an export held by the encoder shows its progress in this tab and in a second tab of the project (D166 point 5);
      // «Cancelar» in the second tab leaves the folder as it was, and both say so.
      await holdExport(clipper);
      await page.getByTestId('ExportStart').click();
      await expect(page.getByTestId('ExportRunning')).toBeVisible();
      // «exports.progress» moves the count without a read: the first of Cara Dune's two files is encoded, then the encoder waits.
      await expect(page.getByTestId('ExportProgressCount')).toHaveText(es ? '1 de 2' : '1 of 2');
      await expect(page.getByTestId('ExportStart')).toBeDisabled();
      const two = await page.context().newPage();
      await two.goto(await secondLaunch(clipper));
      await openExport(two);
      await expect(two.getByTestId('ExportRunning')).toBeVisible();
      await shot(two, `83-export-running-${language}`);
      await two.getByTestId('ExportCancel').click();
      await expect(two.getByTestId('ExportCancelled')).toHaveText(es ? 'Exportación cancelada: el destino está como estaba.' : 'Export cancelled: the destination is as it was.');
      await expect(page.getByTestId('ExportCancelled')).toBeVisible();
      await expect(page.getByTestId('ExportRunning')).toHaveCount(0);
      send(clipper, 'release-export');
      await two.close();

      // Exporting it: the result with «Abrir la carpeta» and «Copiar ruta», and a second line in the history.
      await page.getByTestId('ExportStart').click();
      await expect(page.getByTestId('ExportDone')).toBeVisible();
      await expect(page.getByTestId('ExportDone')).toContainText('Cara Dune.cvo');
      await expect(page.getByTestId('ExportHistoryRow')).toHaveCount(2);
      await expect(page.getByTestId('ExportReplaces')).toContainText(es ? 'Reemplaza el Cara Dune.cvo' : 'Replaces');
      if (browserName === 'chromium') await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
      await page.getByTestId('ExportCopyPath').click();
      if (browserName === 'chromium') expect(await page.evaluate(() => navigator.clipboard.readText())).toMatch(/Cara Dune\.cvo$/);
      await expect(page.getByTestId('GlobalBanner')).toHaveCount(0);
      await shot(page, `83-export-done-${language}`);
      await page.getByTestId('ExportDoneClose').click();
      await expect(page.getByTestId('ExportDone')).toHaveCount(0);

      // The folder again (D118): the rejected clip's file goes to the Recycle Bin, the others stay.
      // The character chosen for the .cvo stays chosen, as in the Desktop: Cara Dune's files lose nothing; every character's do.
      await page.getByTestId('ExportProfile_wav-48').click();
      await expect(page.getByTestId('ExportCharacter')).toHaveValue(cara!);
      await expect(page.getByTestId('ExportSync_del')).toContainText('0');
      await page.getByTestId('ExportCharacter').selectOption('');
      await expect(page.getByTestId('ExportSync_del')).toContainText('1');
      await page.getByTestId('ExportStart').click();
      await expect(page.getByTestId('ExportDoneText')).toContainText(es ? '0 nuevos · 0 reescritos · 1 a la Papelera' : '0 new · 0 written again · 1 to the Recycle Bin');
      await expect(page.getByTestId('ExportFirst')).toHaveCount(0);
      await expect(page.getByTestId('ExportSync_del')).toContainText('0');

      // «Cambiar» (D166 point 4): Clipper's folder window; a folder inside the library is refused at the action.
      const other = path.join(clipper.data, es ? 'Otra carpeta' : 'Other folder');
      mkdirSync(other, { recursive: true });
      await page.getByTestId('ExportChangeFolder').click();
      await pickFolder(page, clipper.library);
      await expect(page.getByTestId('ExportError')).toContainText(es ? 'La carpeta de exportación no puede estar en la Biblioteca' : "The export folder can't be in the library");
      await page.getByTestId('ExportChangeFolder').click();
      await pickFolder(page, other);
      await expect(page.getByTestId('ExportError')).toHaveCount(0);
      await expect(page.getByTestId('ExportDestination')).toHaveText(new RegExp(`^${es ? 'Otra carpeta' : 'Other folder'}[\\\\/]Mandalorian[\\\\/]WAV 48 kHz$`));
      // A folder exported nowhere yet is a first export, and «Abrir la carpeta» waits for it (my check of L3.6).
      await expect(page.getByTestId('ExportFirst')).toBeVisible();
      // (the last export's result still opens its own folder until it is closed)
      await expect(page.getByTestId('ExportOpenFolder')).toBeEnabled();
      await page.getByTestId('ExportDoneClose').click();
      await expect(page.getByTestId('ExportOpenFolder')).toBeDisabled();

      // Ajustes shows the same global folder (D117).
      await page.getByTestId('NavSettings').click();
      await expect(page.getByTestId('SettingsExportFolder')).toHaveText(other);
    } finally {
      await clipper.stop();
    }
  });

  test(`exports (${language}): the profiles page, its dialog, and a project with nothing to export`, async ({ page }) => {
    const clipper = await startClipper('exports', language);
    try {
      await page.goto(clipper.launch);
      // D166 point 1: «Exportación» in the side navigation between Modelos and Ajustes; N1 (D208): Categorías before Proyectos.
      const nav = page.locator('nav.nav button');
      await expect(nav.nth(0)).toHaveAttribute('data-testid', 'NavCategories');
      await expect(nav.nth(1)).toHaveAttribute('data-testid', 'NavProjects');
      await expect(nav.nth(2)).toHaveAttribute('data-testid', 'NavModels');
      await expect(nav.nth(3)).toHaveAttribute('data-testid', 'NavExports');
      await expect(nav.nth(4)).toHaveAttribute('data-testid', 'NavSettings');
      await page.getByTestId('NavExports').click();
      await expect(page.getByTestId('ExportProfilesPage')).toBeVisible();
      await expect(page.locator('[data-testid^="ExportProfileRow_"]')).toHaveCount(5);
      await expect(page.getByTestId('ExportProfilesFolder')).toContainText('Exportaciones');
      // Built-in profiles only duplicate; the user's own also edit.
      await expect(page.getByTestId('ExportProfileRow_overlay').getByTestId('ExportEditProfile')).toHaveCount(0);
      const mine = page.locator('[data-testid^="ExportProfileRow_"][data-name="MP3 para Discord"]');
      await expect(mine.getByTestId('ExportEditProfile')).toBeVisible();
      await shot(page, `82B-profiles-${language}`);

      // A new profile: FLAC at 44,1 kHz; a taken name is said at the field.
      await page.getByTestId('ExportNewProfile').click();
      const dialog = page.getByTestId('ExportProfileDialog');
      await expect(dialog).toBeVisible();
      await dialog.getByTestId('ExportProfileName').fill('MP3 para Discord');
      await dialog.getByTestId('ExportProfileSave').click();
      await expect(dialog.getByTestId('ExportProfileError')).toBeVisible();
      await expect(dialog.getByTestId('ExportProfileName')).toHaveClass(/invalid/);
      await dialog.getByTestId('ExportProfileName').fill('FLAC 44');
      await expect(dialog.getByTestId('ExportProfileError')).toHaveCount(0);
      await dialog.getByTestId('ExportFormat_flac').click();
      await expect(dialog.getByTestId('ExportProfileQuality')).toBeDisabled();
      await dialog.getByTestId('ExportProfileRate').selectOption('44100');
      await expect(dialog.getByTestId('ExportProfileNames')).toContainText('.flac');
      await shot(page, `82B-profile-dialog-${language}`);
      await dialog.getByTestId('ExportProfileSave').click();
      await expect(dialog).toHaveCount(0);
      const flac = page.locator('[data-testid^="ExportProfileRow_"][data-name="FLAC 44"]');
      await expect(flac).toContainText(es ? 'FLAC · Sin pérdida · 44,1 kHz mono' : 'FLAC · Lossless · 44.1 kHz mono');

      // Editing one's own: the bitrate.
      await mine.getByTestId('ExportEditProfile').click();
      await expect(dialog.getByTestId('ExportProfileName')).toHaveValue('MP3 para Discord');
      await dialog.getByTestId('ExportProfileQuality').selectOption('256');
      await dialog.getByTestId('ExportProfileSave').click();
      await expect(dialog).toHaveCount(0);
      await expect(mine).toContainText('256 kbps');

      // Duplicating a built-in one: «WAV 48 kHz copia», created as the user's own.
      await page.getByTestId('ExportProfileRow_wav-48').getByTestId('ExportDuplicateProfile').click();
      await expect(dialog.getByTestId('ExportProfileName')).toHaveValue(es ? 'WAV 48 kHz copia' : 'WAV 48 kHz copy');
      await expect(dialog.getByTestId('ExportFormat_wav')).toHaveAttribute('aria-checked', 'true');
      await dialog.getByTestId('ExportProfileSave').click();
      await expect(page.locator('[data-testid^="ExportProfileRow_"]')).toHaveCount(7);

      // Deleting one's own, with the Desktop's question.
      await flac.getByTestId('ExportEditProfile').click();
      await dialog.getByTestId('ExportProfileDelete').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await page.getByTestId('ConfirmAction').click();
      await expect(dialog).toHaveCount(0);
      await expect(flac).toHaveCount(0);
      await expect(page.locator('[data-testid^="ExportProfileRow_"]')).toHaveCount(6);

      // «Cambiar en Ajustes» shows Ajustes with the export folder.
      await page.getByTestId('ExportProfilesSettings').click();
      await expect(page.getByTestId('SettingsExportFolder')).toContainText('Exportaciones');

      // The project's remembered character removed in Voces (review of L3.6): the tab shows another one instead of asking for ever.
      await page.getByTestId('NavProjects').click();
      await openExport(page);
      await page.getByTestId('ExportProfile_overlay').click();
      const caraId = await page.getByTestId('ExportCharacter').locator('option', { hasText: 'Cara Dune' }).getAttribute('value');
      await page.getByTestId('ExportCharacter').selectOption(caraId!);
      await expect(page.getByTestId('ExportStart')).toContainText('Cara Dune.cvo');
      await page.getByTestId('ExportStart').click();
      await expect(page.getByTestId('ExportDone')).toBeVisible();
      const projectId = /#\/project\/([0-9a-f-]{36})/.exec(page.url())![1]!;
      expect(await page.evaluate(async ([p, v]) => (await fetch(`/api/projects/${p}/voices/${v}`, { method: 'DELETE' })).status, [projectId, caraId!])).toBeLessThan(300);
      await page.getByTestId('ProjectTabSummary').click();
      await page.getByTestId('ProjectTabExport').click();
      await expect(page.getByTestId('ExportStart')).toContainText('Mando.cvo');
      await expect(page.getByTestId('ExportCharacter').locator('option')).toHaveCount(1);

      // A project without characters: a .cvo needs one (83 case 5), and «Exportar» waits.
      await page.getByTestId('BackToProjects').click();
      await openExport(page, 'Escape from Tarkov');
      await expect(page.getByTestId('ExportProfile_overlay')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('ExportBlocked')).toHaveText(es ? 'Un .cvo necesita un personaje: el proyecto aún no tiene.' : 'A .cvo needs a character: the project has none yet.');
      await expect(page.getByTestId('ExportStart')).toBeDisabled();
      await shot(page, `83-export-blocked-${language}`);
    } finally {
      await clipper.stop();
    }
  });
}
