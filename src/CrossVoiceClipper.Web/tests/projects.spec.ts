// L2: Projects in the browser (01 B, 12 B, 13 A with 32 B, 14 A, 15 C, 16 A), against a real Host with the tests' fakes.
import { expect, test } from '@playwright/test';
import path from 'node:path';
import { shot, startClipper } from './clipper';

for (const language of ['es', 'en'] as const) {
  test(`projects (${language}): the list, search, create with a template, a taken name, rename with F2, delete`, async ({ page }) => {
    const clipper = await startClipper('projects', language);
    try {
      await page.goto(clipper.launch);
      await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
      await expect(page.getByTestId('NavProjects')).toHaveClass(/on/);
      await shot(page, `01B-projects-${language}`);
      await page.getByTestId('SearchProjects').fill('tark');
      await expect(page.getByTestId('ProjectRow')).toHaveCount(1);
      await page.getByTestId('SearchProjects').fill('zzz');
      await expect(page.getByTestId('NoMatches')).toBeVisible();
      await page.getByTestId('SearchProjects').fill('');

      await page.getByTestId('CreateProject').click();
      const dialog = page.getByTestId('ProjectNameDialog');
      await expect(dialog.getByTestId('TemplateCard_squire-boy')).toBeVisible();
      await dialog.getByTestId('ProjectNameBox').fill('Mando: S1');
      await expect(dialog.getByTestId('ProjectFolderPreview')).toContainText('Mando_ S1');
      await dialog.getByTestId('TemplateCard_squire-boy').click();
      await shot(page, `13A-create-${language}`);
      await dialog.getByTestId('ProjectNameConfirm').click();
      await expect(dialog).toBeHidden();
      await expect(page.getByTestId('ProjectRow')).toHaveCount(4);
      await expect(page.getByTestId('ProjectDetail')).toContainText('Mando: S1');
      await expect(page.getByTestId('ProjectDetail')).toContainText('Mando_ S1');
      await expect(page.getByTestId('SelectedProjectTemplate')).toHaveText('Squire Boy');

      await page.getByTestId('CreateProject').click();
      await dialog.getByTestId('ProjectNameBox').fill('mando: s1');
      await dialog.getByTestId('ProjectNameConfirm').click();
      await expect(dialog.getByTestId('ProjectNameError')).toBeVisible();
      await shot(page, `13A-create-taken-${language}`);
      await page.keyboard.press('Escape');
      await expect(dialog).toBeHidden();

      await page.getByTestId('ProjectRow').filter({ hasText: 'Mando: S1' }).click();
      await page.keyboard.press('F2');
      await expect(dialog.getByTestId('ProjectNameBox')).toHaveValue('Mando: S1');
      await dialog.getByTestId('ProjectNameBox').fill('Mando S2');
      await dialog.getByTestId('ProjectNameConfirm').click();
      await expect(dialog).toBeHidden();
      await expect(page.getByTestId('ProjectDetail')).toContainText('Mando S2');

      await page.getByTestId('DeleteSelectedProject').click();
      const remove = page.getByTestId('DeleteProjectDialog');
      await expect(remove.getByTestId('DeleteConfirm')).toBeEnabled();
      await shot(page, `14A-delete-${language}`);
      await remove.getByTestId('DeleteConfirm').click();
      await expect(remove).toBeHidden();
      await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
      // The footer tells the models' download while it runs, as the Desktop's does (22 B2).
      await expect(page.getByTestId('FooterStatus')).toContainText('%');
    } finally {
      await clipper.stop();
    }
  });

  test(`projects (${language}): no projects yet, the first one inline, and the library folder changed through the folder browser`, async ({ page }) => {
    const clipper = await startClipper('empty', language);
    try {
      await page.goto(clipper.launch);
      await expect(page.getByTestId('ProjectsEmpty')).toBeVisible();
      await expect(page.getByTestId('LibraryPath')).toHaveText(clipper.library);
      await expect(page.getByTestId('CreateProject')).toHaveCount(0);
      await shot(page, `12B-empty-${language}`);
      await page.getByTestId('NewProjectName').fill('CON');
      await page.getByTestId('CreateFirstProject').click();
      await expect(page.getByTestId('ProjectRow')).toHaveCount(1);
      await expect(page.getByTestId('ProjectDetail')).toContainText('CON_');

      await page.getByTestId('DeleteSelectedProject').click();
      await page.getByTestId('DeleteConfirm').click();
      await expect(page.getByTestId('ProjectsEmpty')).toBeVisible();

      await page.getByTestId('ChangeLibrary').click();
      const change = page.getByTestId('ChangeLibraryDialog');
      await expect(change).toBeVisible();
      await change.getByTestId('ChangeLibraryPick').click();
      const browser = page.getByTestId('FolderBrowser');
      await browser.getByTestId('FolderPath').fill(clipper.data);
      await browser.getByTestId('FolderPath').press('Enter');
      await browser.getByTestId('NewFolder').click();
      await browser.getByTestId('NewFolderName').fill('Otra biblioteca');
      await browser.getByTestId('NewFolderCreate').click();
      await expect(browser.getByTestId('FolderPath')).toHaveValue(/Otra biblioteca$/);
      await expect(browser.getByTestId('LibraryWritable')).toBeVisible();
      await shot(page, `121A-folder-browser-${language}`);
      await browser.getByTestId('FolderChoose').click();
      await expect(browser).toBeHidden();
      await expect(change.getByTestId('ChangeLibraryPath')).toHaveValue(/Otra biblioteca$/);
      await shot(page, `15C-change-library-${language}`);
      await expect(change.getByTestId('ChangeLibraryConfirm')).toBeEnabled();
      await change.getByTestId('ChangeLibraryConfirm').click();
      await expect(change).toBeHidden();
      await expect(page.getByTestId('LibraryPath')).toHaveText(/Otra biblioteca$/);
    } finally {
      await clipper.stop();
    }
  });

  test(`projects (${language}): an unavailable library says so and offers another folder`, async ({ page }) => {
    const clipper = await startClipper('unavailable', language);
    try {
      await page.goto(clipper.launch);
      await expect(page.getByTestId('LibraryUnavailableBanner')).toBeVisible();
      await expect(page.getByTestId('FooterStatus')).toBeVisible();
      await shot(page, `16A-unavailable-${language}`);
      await page.getByTestId('ChooseOtherFolder').click();
      const change = page.getByTestId('ChangeLibraryDialog');
      await expect(change.getByTestId('ChangeLibraryMove')).toBeDisabled();
      // A folder outside the missing one (the data folder itself holds it, which would be nested).
      await change.getByTestId('ChangeLibraryPath').fill(path.join(clipper.data, 'Nueva biblioteca'));
      await expect(change.getByTestId('ChangeLibraryConfirm')).toBeEnabled();
      await change.getByTestId('ChangeLibraryConfirm').click();
      await expect(page.getByTestId('LibraryUnavailableBanner')).toBeHidden();
    } finally {
      await clipper.stop();
    }
  });
}
