// L2: the first start in the browser (11 A, then 22 B), with the language from the browser (D148 point 10) and the library folder
// chosen through the folder browser (121 A). N1 (D208): step 3 shows the templates (132 B) and ends on Categories with the chosen one
// and its welcome strip (131 A), which leads to the first project with that template (133 A).
import { expect, test } from '@playwright/test';
import { chooseLanguage, shot, startClipper } from './clipper';

for (const language of ['es', 'en'] as const) {
  test.describe(`first start (${language})`, () => {
    test.use({ locale: language === 'es' ? 'es-ES' : 'en-US' });

    test(`first start (${language}): the browser's language, the default folder, the folder browser, then the models, the templates, Categories and Projects`, async ({ page }) => {
      const clipper = await startClipper('first-start', language);
      try {
        await page.goto(clipper.launch);
        await expect(page.getByTestId('FirstStart')).toBeVisible();
        await expect(page.getByTestId('FirstStartLanguage')).toHaveAttribute('data-value', language);
        await expect(page.getByTestId('NavProjects')).toBeDisabled();
        const library = page.getByTestId('FirstStartLibrary');
        await expect(library).toHaveValue(new RegExp(`CrossVoice Clipper[\\\\/]${language === 'es' ? 'Biblioteca' : 'Library'}$`));
        await expect(page.getByTestId('FirstStartFacts')).toBeVisible();
        await shot(page, `11A-first-start-${language}`);
        // The other language applies at once, and the untouched folder follows it.
        const other = language === 'es' ? 'en' : 'es';
        await chooseLanguage(page, 'FirstStartLanguage', other);
        await expect(library).toHaveValue(new RegExp(`CrossVoice Clipper[\\\\/]${other === 'es' ? 'Biblioteca' : 'Library'}$`));
        await chooseLanguage(page, 'FirstStartLanguage', language);

        await page.getByTestId('FirstStartPick').click();
        const browser = page.getByTestId('FolderBrowser');
        await expect(browser.getByTestId('FolderPlaces')).toBeVisible();
        await expect(browser.getByTestId('FolderPath')).not.toHaveValue('');
        await browser.getByTestId('FolderPath').fill(clipper.data);
        await browser.getByTestId('FolderPath').press('Enter');
        await expect(browser.getByTestId('FolderParts')).toContainText(clipper.data.split(/[\\/]/).pop()!);
        // 124: a path that does not exist, created from the message; a name Windows refuses.
        await expect(browser.getByTestId('FolderPath')).not.toHaveValue('');
        await browser.getByTestId('FolderPath').fill(clipper.data + (process.platform === 'win32' ? '\\' : '/') + 'Nueva');
        await browser.getByTestId('FolderPath').press('Enter');
        await expect(browser.getByTestId('FolderProblem')).toBeVisible();
        await shot(page, `124-not-found-${language}`);
        await browser.getByTestId('CreateTyped').click();
        await expect(browser.getByTestId('FolderProblem')).toBeHidden();
        await browser.getByTestId('NewFolder').click();
        await browser.getByTestId('NewFolderName').fill('Mando: S1');
        await browser.getByTestId('NewFolderCreate').click();
        await expect(browser.getByTestId('NewFolderError')).toBeVisible();
        await shot(page, `124-name-invalid-${language}`);
        await browser.getByTestId('NewFolderName').fill('Biblioteca de pruebas');
        await browser.getByTestId('NewFolderCreate').click();
        await expect(browser.getByTestId('FolderPath')).toHaveValue(/Biblioteca de pruebas$/);
        await browser.getByTestId('FolderChoose').click();
        await expect(library).toHaveValue(/Biblioteca de pruebas$/);

        await page.getByTestId('FirstStartContinue').click();
        await expect(page.getByTestId('FirstStartModels')).toBeVisible();
        await shot(page, `22B-first-start-models-${language}`);
        await page.getByTestId('FirstStartModelsContinue').click();
        await expect(page.getByTestId('FirstStartTemplates')).toBeVisible();
        await expect(page.getByTestId('NavCategories')).toBeDisabled();
        await expect(page.getByTestId('TemplateCard_game-communication')).toHaveAttribute('aria-pressed', 'true');
        await expect(page.getByTestId('TemplateCard_squire-boy')).toContainText(language === 'es' ? 'Profile Squire Boy' : 'Squire Boy Profile');
        await page.getByTestId('TemplateCard_squire-boy').click();
        await shot(page, `132B-first-start-templates-${language}`);
        // «Atrás» returns to the models and «Continuar» there to the templates.
        await page.getByTestId('FirstStartTemplatesBack').click();
        await expect(page.getByTestId('FirstStartModels')).toBeVisible();
        await page.getByTestId('FirstStartModelsContinue').click();
        await page.getByTestId('TemplateCard_squire-boy').click();
        await page.getByTestId('FirstStartTemplatesContinue').click();

        await expect(page.getByTestId('CategoriesPage')).toBeVisible();
        await expect(page.getByTestId('NavCategories')).toHaveClass(/on/);
        await expect(page.getByTestId('TemplateList').locator('[aria-selected="true"]')).toContainText('Squire Boy');
        await expect(page.getByTestId('TemplatesWelcome')).toBeVisible();
        await shot(page, `131A-categories-welcome-${language}`);
        await page.getByTestId('CreateFirstProjectFromTemplate').click();
        await expect(page.getByTestId('ProjectsEmpty')).toBeVisible();
        await expect(page.getByTestId('NewProjectTemplate')).toHaveValue('squire-boy');
        await expect(page.getByTestId('LibraryPath')).toHaveText(/Biblioteca de pruebas$/);
        await expect(page.getByTestId('NavModels')).toBeEnabled();
        await shot(page, `133A-projects-empty-${language}`);
        // The empty page's link opens Categories with the template chosen there.
        await page.getByTestId('NewProjectTemplate').selectOption('game-communication');
        await page.getByTestId('EmptyShowTemplates').click();
        await expect(page.getByTestId('CategoriesPage')).toBeVisible();
        await expect(page.getByTestId('TemplateList').locator('[aria-selected="true"]')).toContainText('Game communication');
      } finally {
        await clipper.stop();
      }
    });
  });
}
