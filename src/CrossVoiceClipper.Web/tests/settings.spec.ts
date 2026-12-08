// L3.1: Ajustes in the browser (15 B with 35 B, the groups of D151), against a real Host with the tests' fakes.
import { expect, test } from '@playwright/test';
import { shot, startClipper } from './clipper';

for (const language of ['es', 'en'] as const) {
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
      await page.locator('.toggle-row').click();
      await expect(page.getByTestId('SettingsNoiseReduction')).not.toBeChecked();
      await shot(page, `35B-processing-${language}`);
      await page.waitForTimeout(800);
      await page.reload();
      await page.getByTestId('NavSettings').click();
      await expect(page.getByTestId('SettingsClipSecondsText')).toHaveText('20 s');
      await expect(page.getByTestId('StrictnessSummary')).toContainText('50');
      await expect(page.getByTestId('SettingsNoiseReduction')).not.toBeChecked();

      // D152: the library changes from Ajustes; Projects' panel only opens it.
      await page.getByTestId('NavProjects').click();
      await expect(page.getByTestId('ProjectsEmpty')).toBeVisible();
      await expect(page.getByTestId('ChangeLibrary')).toHaveCount(0);
      await page.getByTestId('NavSettings').click();
      await page.getByTestId('ChangeLibrary').click();
      const change = page.getByTestId('ChangeLibraryDialog');
      await change.getByTestId('ChangeLibraryPick').click();
      const browser = page.getByTestId('FolderBrowser');
      await browser.getByTestId('FolderPath').fill(clipper.data);
      await browser.getByTestId('FolderPath').press('Enter');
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
    await one.getByTestId('SettingsLanguage').selectOption('en');
    await expect(one.getByTestId('NavSettings')).toHaveText('Settings');
    await expect(two.getByTestId('NavSettings')).toHaveText('Settings');
  } finally {
    await clipper.stop();
  }
});
