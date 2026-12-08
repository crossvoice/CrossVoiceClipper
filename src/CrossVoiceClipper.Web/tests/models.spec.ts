// L2: Models in the browser (21 A with 23 A, the graphics card choice, S5's noise reduction row) and the first start's download
// (22 B), with the tests' fakes: a download that moves without leaving the process, a small catalog already installed, no card.
import { expect, test } from '@playwright/test';
import { shot, startClipper } from './clipper';

for (const language of ['es', 'en'] as const) {
  test(`models (${language}): the download moving, with its percentage in the sidebar and the note in Projects`, async ({ page }) => {
    const clipper = await startClipper('projects', language);
    try {
      await page.goto(clipper.launch);
      await expect(page.getByTestId('ModelsDownloadingNote')).toBeVisible();
      await expect(page.getByTestId('NavModelsProgress')).toBeVisible();
      await expect(page.getByTestId('FooterStatus')).toContainText('%');
      await shot(page, `22B2-projects-while-downloading-${language}`);
      await page.getByTestId('NavModels').click();
      await expect(page.getByTestId('ModelsPage')).toBeVisible();
      await expect(page.getByTestId('LlmCards')).toBeVisible();
      await expect(page.getByTestId('ModelsProgress')).toBeVisible();
      await shot(page, `21A-models-downloading-${language}`);
      expect(page.url()).toMatch(/#\/models$/);
      await page.reload();
      await expect(page.getByTestId('ModelsPage')).toBeVisible();
    } finally {
      await clipper.stop();
    }
  });

  test(`models (${language}): everything installed, the active model loaded and released, an import through the folder browser`, async ({ page }) => {
    const clipper = await startClipper('ready', language);
    try {
      await page.goto(clipper.launch + '');
      await page.getByTestId('NavModels').click();
      await expect(page.getByTestId('ActiveModelStrip')).toBeVisible();
      await expect(page.getByTestId('LoadLlm')).toBeVisible({ timeout: 20_000 });
      await shot(page, `21A-models-ready-${language}`);
      await page.getByTestId('LoadLlm').click();
      await expect(page.getByTestId('ReleaseLlm')).toBeVisible();
      await shot(page, `21A-models-loaded-${language}`);
      await page.getByTestId('ReleaseLlm').click();
      await expect(page.getByTestId('LoadLlm')).toBeVisible();
      await page.getByTestId('ImportModel').click();
      const browser = page.getByTestId('FolderBrowser');
      await expect(browser).toBeVisible();
      await browser.getByTestId('FolderPath').isVisible();
      await shot(page, `124-import-model-${language}`);
      await page.keyboard.press('Escape');
      await expect(browser).toBeHidden();
    } finally {
      await clipper.stop();
    }
  });

  test(`models (${language}): no compatible graphics card says so (23 A)`, async ({ page }) => {
    const clipper = await startClipper('no-gpu', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('NavModels').click();
      await expect(page.getByTestId('ModelsPage')).toBeVisible();
      await expect(page.getByTestId('ModelsBanner')).toBeVisible();
      await shot(page, `23A-no-gpu-${language}`);
    } finally {
      await clipper.stop();
    }
  });
}
