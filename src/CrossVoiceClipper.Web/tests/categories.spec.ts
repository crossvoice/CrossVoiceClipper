// L3.1: Categories in the browser (31 A as D73, D74 and D83 left it), against a real Host with the tests' fakes: the «templates»
// scenario has Squire Boy edited while a later Clipper brings its version 2, a user template «Tarkov PMC» and three projects.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

async function openCategories(page: Page, launch: string) {
  await page.goto(launch);
  await page.getByTestId('NavCategories').click();
  await expect(page.getByTestId('CategoriesPage')).toBeVisible();
}

for (const language of ['es', 'en'] as const) {
  test(`categories (${language}): templates, chips and search, add, edit with autosave and a refused name, suggestions, remove`, async ({ page }) => {
    const clipper = await startClipper('templates', language);
    try {
      await openCategories(page, clipper.launch);
      await expect(page.getByTestId('TemplateList').getByRole('option')).toHaveCount(3);
      await page.getByTestId('Template_game-communication').click();
      await expect(page.getByTestId('TemplateTitle')).toHaveText('Game communication');
      await expect(page.getByTestId('CategoryCount')).toContainText('18');
      await shot(page, `31A-categories-${language}`);
      await page.getByTestId('SearchCategories').fill('ye');
      await expect(page.locator('[data-testid^="Category_"]')).toHaveCount(1);
      await expect(page.getByTestId('CategoryCount')).toContainText('1');
      await page.getByTestId('ClearCategorySearch').click();
      await expect(page.locator('[data-testid^="Category_"]')).toHaveCount(18);
      // The tooltip of a chip: its kind, then what it looks for.
      await expect(page.locator('[data-testid^="Category_"]').first()).toHaveAttribute('title', /\n./);

      // A user template: a new category opens on the suggestions; its definition saves itself.
      await page.getByTestId('TemplateList').getByRole('option', { name: /Tarkov PMC/ }).click();
      await expect(page.getByTestId('TemplateTitle')).toHaveText('Tarkov PMC');
      await page.getByTestId('AddCategory').click();
      await page.getByTestId('AddCategoryName').fill('Scav');
      await page.getByTestId('AddCategoryConfirm').click();
      await expect(page.getByTestId('AddCategoryDialog')).toBeHidden();
      await expect(page.getByTestId('CategoryTitle')).toHaveText('Scav');
      await expect(page.getByTestId('CategorySuggestions')).toBeVisible();
      await shot(page, `31A-new-category-${language}`);
      await page.getByTestId('CategoryDefinition').fill('El hablante avisa de un scav cerca.');
      await page.getByTestId('KindSpeechOrSound').click();
      await expect(page.getByTestId('CategorySounds')).toBeVisible();
      await page.getByTestId('Sound_screams').click();
      // A taken name is refused at the field; the rest is saved.
      await page.getByTestId('CategoryName').fill('Yes');
      await expect(page.getByTestId('CategoryNameError')).toBeVisible();
      await shot(page, `31A-name-taken-${language}`);
      await page.getByTestId('CategoryName').fill('Scav PMC');
      await expect(page.getByTestId('CategoryNameError')).toBeHidden();
      await page.waitForTimeout(1200);
      await page.reload();
      await page.getByTestId('TemplateList').getByRole('option', { name: /Tarkov PMC/ }).click();
      const scav = page.locator('[data-testid^="Category_"]', { hasText: 'Scav PMC' });
      await expect(scav).toHaveCount(1);
      await scav.locator('.cat-chip-name').click();
      await expect(page.getByTestId('CategoryDefinition')).toHaveValue('El hablante avisa de un scav cerca.');
      await expect(page.getByTestId('KindSpeechOrSound')).toHaveAttribute('aria-checked', 'true');
      await expect(page.getByTestId('Sound_screams')).toHaveAttribute('aria-pressed', 'true');

      // «Usar» a suggestion, then «Deshacer».
      await page.getByTestId('AddCategory').click();
      await page.getByTestId('AddCategoryName').fill('Nueva');
      await page.getByTestId('AddCategoryConfirm').click();
      await expect(page.getByTestId('CategoryTitle')).toHaveText('Nueva');
      await page.locator('[data-testid^="UseSuggestion_"]').first().click();
      await expect(page.getByTestId('UndoSuggestion')).toBeVisible();
      await expect(page.getByTestId('CategoryName')).not.toHaveValue('Nueva');
      await page.getByTestId('UndoSuggestion').click();
      await expect(page.getByTestId('CategoryName')).toHaveValue('Nueva');

      // Removing a category asks first, naming what the projects lose.
      const chip = page.locator('[data-testid^="Category_"]', { hasText: 'Nueva' });
      await chip.locator('[data-testid^="RemoveCategory_"]').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await shot(page, `31A-remove-${language}`);
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeHidden();
      await expect(chip).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`categories (${language}): new, duplicate, rename and delete a template, and Clipper's version of an edited built-in one`, async ({ page }) => {
    const clipper = await startClipper('templates', language);
    try {
      await openCategories(page, clipper.launch);
      await page.getByTestId('NewTemplate').click();
      const dialog = page.getByTestId('TemplateNameDialog');
      await dialog.getByTestId('TemplateNameBox').fill('Vacía');
      await dialog.getByTestId('TemplateStartEmpty').click();
      await dialog.getByTestId('TemplateNameConfirm').click();
      await expect(dialog).toBeHidden();
      await expect(page.getByTestId('TemplateTitle')).toHaveText('Vacía');
      await expect(page.getByTestId('TemplateEmpty')).toBeVisible();
      await expect(page.getByTestId('DuplicateTemplate')).toBeDisabled();

      await page.getByTestId('Template_game-communication').click();
      await page.getByTestId('DuplicateTemplate').click();
      await expect(dialog.getByTestId('TemplateNameBox')).toHaveValue(/Game communication/);
      await dialog.getByTestId('TemplateNameConfirm').click();
      await expect(dialog).toBeHidden();
      await expect(page.getByTestId('CategoryCount')).toContainText('18');

      await page.getByTestId('TemplateMenu').click();
      await page.getByTestId('TemplateRename').click();
      await dialog.getByTestId('TemplateNameBox').fill('Tarkov PMC');
      await dialog.getByTestId('TemplateNameConfirm').click();
      await expect(dialog.getByTestId('TemplateNameError')).toBeVisible();
      await dialog.getByTestId('TemplateNameBox').fill('Comunicación');
      await dialog.getByTestId('TemplateNameConfirm').click();
      await expect(page.getByTestId('TemplateTitle')).toHaveText('Comunicación');

      await page.getByTestId('TemplateMenu').click();
      await page.getByTestId('TemplateDelete').click();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('TemplateList').getByRole('option')).toHaveCount(4);

      // Built-in templates are edited, not renamed or deleted (D72); an edited one asks about Clipper's version.
      await page.getByTestId('Template_squire-boy').click();
      await expect(page.getByTestId('TemplateMenu')).toHaveCount(0);
      await expect(page.getByTestId('BuiltInUpdate')).toBeVisible();
      await shot(page, `31A-builtin-update-${language}`);
      if (language === 'es') {
        await page.getByTestId('KeepBuiltIn').click();
        await expect(page.getByTestId('BuiltInUpdate')).toBeHidden();
      } else {
        await page.getByTestId('AcceptBuiltIn').click();
        await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
        await page.getByTestId('ConfirmAction').click();
        await expect(page.getByTestId('BuiltInUpdate')).toBeHidden();
        await expect(page.getByTestId('CategoryDefinition')).toHaveValue('Definition 2');
      }
    } finally {
      await clipper.stop();
    }
  });
}

test('categories: a template duplicated before the dialog has its list is copied whole, and a new one waits for what it copies', async ({ page }) => {
  const clipper = await startClipper('templates', 'es');
  try {
    await openCategories(page, clipper.launch);
    await page.getByTestId('Template_game-communication').click();
    await expect(page.getByTestId('CategoryCount')).toContainText('18');
    // The list the dialog asks for is held until it is let go.
    let held = Promise.resolve();
    let letGo = () => {};
    const hold = () => { held = new Promise<void>(done => { letGo = done; }); };
    await page.route('**/api/templates', async route => { if (route.request().method() === 'GET') await held; await route.continue(); });
    const dialog = page.getByTestId('TemplateNameDialog');
    const confirm = dialog.getByTestId('TemplateNameConfirm');

    hold();
    await page.getByTestId('DuplicateTemplate').click();
    const created = page.waitForResponse(r => r.request().method() === 'POST' && r.url().endsWith('/api/templates'));
    await confirm.click();
    expect((await created).request().postDataJSON()).toMatchObject({ copyFrom: 'game-communication' });
    letGo();
    await expect(dialog).toBeHidden();
    await expect(page.getByTestId('TemplateTitle')).toHaveText('Game communication (copia)');
    await expect(page.getByTestId('CategoryCount')).toContainText('18');

    hold();
    await page.getByTestId('NewTemplate').click();
    await dialog.getByTestId('TemplateNameBox').fill('Otra');
    await expect(confirm).toBeDisabled();
    await dialog.getByTestId('TemplateNameBox').press('Enter');
    await dialog.getByTestId('TemplateStartEmpty').click();
    await expect(confirm).toBeEnabled();
    await dialog.getByTestId('TemplateStartCopy').click({ position: { x: 12, y: 12 } });
    await expect(confirm).toBeDisabled();
    letGo();
    await expect(confirm).toBeEnabled();
    await expect(dialog.getByTestId('TemplateCopySource')).toHaveValue('squire-boy');
    await expect(dialog).toBeVisible();
  } finally {
    await clipper.stop();
  }
});

test('categories: a pending edit is kept when the tab reloads, and two tabs follow each other', async ({ context }) => {
  const clipper = await startClipper('templates', 'es');
  try {
    const one = await context.newPage();
    await openCategories(one, clipper.launch);
    const two = await context.newPage();
    await two.goto(clipper.web + '#/categories');
    await expect(two.getByTestId('CategoriesPage')).toBeVisible();
    await one.getByTestId('TemplateList').getByRole('option', { name: /Tarkov PMC/ }).click();
    await two.getByTestId('TemplateList').getByRole('option', { name: /Tarkov PMC/ }).click();
    // Inside the 600 ms pause, the tab reloads (D152 point 2).
    await one.getByTestId('CategoryDefinition').fill('Guardada al recargar.');
    await one.reload();
    await one.getByTestId('NavCategories').click();
    await one.getByTestId('TemplateList').getByRole('option', { name: /Tarkov PMC/ }).click();
    await expect(one.getByTestId('CategoryDefinition')).toHaveValue('Guardada al recargar.');
    // The other tab shows the edit at once (D152 point 3).
    await expect(two.getByTestId('CategoryDefinition')).toHaveValue('Guardada al recargar.');
    await one.getByTestId('CategoryName').fill('Renombrada');
    await expect(two.locator('[data-testid^="Category_"]', { hasText: 'Renombrada' })).toHaveCount(1);
  } finally {
    await clipper.stop();
  }
});
