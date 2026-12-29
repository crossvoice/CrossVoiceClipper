// L3.1: Ajustes in the browser (15 B with 35 B, the groups of D151), against a real Host with the tests' fakes.
import { expect, test } from '@playwright/test';
import { chooseLanguage, shot, startClipper } from './clipper';

for (const language of ['es', 'en'] as const) {
  // S11.1 (112 A, D176): «Licencias» opens the list, «Ver texto» shows a license in the dialog, «Copiar todo» copies the notices.
  test(`settings (${language}): the licenses`, async ({ page, browserName }) => {
    const clipper = await startClipper('empty', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('NavSettings').click();
      await page.getByTestId('OpenLicenses').click();
      const dialog = page.getByTestId('LicensesDialog');
      await expect(dialog).toBeVisible();
      await expect(dialog.getByTestId('LicensesIncluded')).toContainText('Apache-2.0 · NOTICE');
      await expect(dialog.getByTestId('LicensesIncluded')).toContainText('SharpCompress');
      await expect(dialog.getByTestId('LicensesDownloaded')).toContainText('FFmpeg');
      await expect(dialog.getByTestId('LicensesDownloaded')).toContainText('GPL-3.0-or-later');
      await shot(page, `112A-licenses-${language}`);
      await dialog.getByTestId('LicensesIncluded').getByRole('button').first().click();
      await expect(dialog.getByTestId('LicensesText')).toContainText('Copyright 2026 CrossVoice');
      await expect(dialog.getByTestId('LicensesText')).toContainText('Version 2.0, January 2004');
      await dialog.getByTestId('LicensesBack').click();
      await dialog.locator('.license-row', { hasText: 'FFmpeg' }).getByRole('button').click();
      await expect(dialog.getByTestId('LicensesText')).toContainText('https://ffmpeg.org/legal.html');
      await dialog.getByTestId('LicensesBack').click();
      if (browserName === 'chromium') await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
      await dialog.getByTestId('LicensesCopyAll').click();
      await expect(dialog.getByTestId('LicensesCopyAll')).toHaveText(language === 'es' ? 'Copiado' : 'Copied');
      await page.keyboard.press('Escape');
      await expect(dialog).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`settings (${language}): processing saved and kept, and the library changed through the folder browser`, async ({ page }) => {
    const clipper = await startClipper('empty', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('NavSettings').click();
      await expect(page.getByTestId('SettingsPage')).toBeVisible();
      await expect(page.getByTestId('SettingsLibraryPath')).toHaveText(clipper.library);
      await expect(page.getByTestId('Strictness_normal')).toHaveAttribute('aria-checked', 'true');
      await shot(page, `15B-settings-${language}`);
      await page.getByTestId('Strictness_strict').click();
      await expect(page.getByTestId('StrictnessSummary')).toContainText('40');
      await page.getByTestId('SettingsCustomize').click();
      await page.getByTestId('SettingsSimilarity').fill('50');
      await expect(page.getByTestId('Strictness_strict')).toHaveAttribute('aria-checked', 'false');
      await page.getByTestId('SettingsClipSeconds').fill('20');
      await expect(page.getByTestId('SettingsClipSecondsText')).toHaveText('20 s');
      await page.locator('.toggle-row').filter({ has: page.getByTestId('SettingsNoiseReduction') }).click();
      await expect(page.getByTestId('SettingsNoiseReduction')).not.toBeChecked();
      // D251 (180 A1): «Igualar el volumen de los clips», on by default.
      await expect(page.getByTestId('SettingsLevelVolume')).toBeChecked();
      await page.locator('.toggle-row').filter({ has: page.getByTestId('SettingsLevelVolume') }).click();
      await expect(page.getByTestId('SettingsLevelVolume')).not.toBeChecked();
      // D316: «Igualar el tono de los clips», off by default.
      await expect(page.getByTestId('SettingsEvenTone')).not.toBeChecked();
      await page.locator('.toggle-row').filter({ has: page.getByTestId('SettingsEvenTone') }).click();
      await expect(page.getByTestId('SettingsEvenTone')).toBeChecked();
      // D318: «Quitar el eco de la sala en los clips», off by default.
      await expect(page.getByTestId('SettingsRemoveEcho')).not.toBeChecked();
      await expect(page.getByTestId('SettingsEchoWaiting')).toHaveCount(0);
      await page.locator('.toggle-row').filter({ has: page.getByTestId('SettingsRemoveEcho') }).click();
      await expect(page.getByTestId('SettingsRemoveEcho')).toBeChecked();
      await shot(page, `35B-processing-${language}`);
      await page.waitForTimeout(800);
      await page.reload();
      await page.getByTestId('NavSettings').click();
      await expect(page.getByTestId('SettingsClipSecondsText')).toHaveText('20 s');
      await expect(page.getByTestId('StrictnessSummary')).toContainText('50');
      await expect(page.getByTestId('SettingsNoiseReduction')).not.toBeChecked();
      await expect(page.getByTestId('SettingsLevelVolume')).not.toBeChecked();
      await expect(page.getByTestId('SettingsEvenTone')).toBeChecked();
      await expect(page.getByTestId('SettingsRemoveEcho')).toBeChecked();

      // D152: the library changes from Ajustes; Projects' panel only opens it.
      await page.getByTestId('NavProjects').click();
      await expect(page.getByTestId('ProjectsEmpty')).toBeVisible();
      await expect(page.getByTestId('ChangeLibrary')).toHaveCount(0);
      await page.getByTestId('NavSettings').click();
      await page.getByTestId('ChangeLibrary').click();
      const change = page.getByTestId('ChangeLibraryDialog');
      await change.getByTestId('ChangeLibraryPick').click();
      const browser = page.getByTestId('FolderBrowser');
      await expect(browser.getByTestId('FolderPath')).not.toHaveValue('');
      await browser.getByTestId('FolderPath').fill(clipper.data);
      await browser.getByTestId('FolderPath').press('Enter');
      // The folder written is open: a new one is made in the one on screen.
      await expect(browser.locator('.fb-crumb.last')).toHaveText(clipper.data.split(/[\\/]/).pop()!);
      await browser.getByTestId('NewFolder').click();
      await browser.getByTestId('NewFolderName').fill('Otra biblioteca');
      await browser.getByTestId('NewFolderCreate').click();
      await expect(browser.getByTestId('LibraryWritable')).toBeVisible();
      await shot(page, `121A-folder-browser-${language}`);
      await browser.getByTestId('FolderChoose').click();
      await expect(change.getByTestId('ChangeLibraryPath')).toHaveValue(/Otra biblioteca$/);
      await shot(page, `15C-change-library-${language}`);
      await change.getByTestId('ChangeLibraryConfirm').click();
      await expect(change).toBeHidden();
      await expect(page.getByTestId('SettingsLibraryPath')).toHaveText(/Otra biblioteca$/);
    } finally {
      await clipper.stop();
    }
  });
}

test('settings: a language chosen in one tab applies in every tab', async ({ context }) => {
  const clipper = await startClipper('empty', 'es');
  try {
    const one = await context.newPage();
    await one.goto(clipper.launch);
    const two = await context.newPage();
    await two.goto(clipper.web);
    await expect(two.getByTestId('NavSettings')).toHaveText('Ajustes');
    await one.getByTestId('NavSettings').click();
    await chooseLanguage(one, 'SettingsLanguage', 'en');
    await expect(one.getByTestId('NavSettings')).toHaveText('Settings');
    await expect(two.getByTestId('NavSettings')).toHaveText('Settings');
  } finally {
    await clipper.stop();
  }
});
