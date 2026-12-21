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
      // A load is the Host's own work: the first one of a while reads the card's memory counters cold, measured at 4.5 s in a full run,
      // so it gets the time a load can take, as «Cargar» itself above.
      await expect(page.getByTestId('ReleaseLlm')).toBeVisible({ timeout: 20_000 });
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

  // M1 (202 A, D259, D266): the system memory for what the model has already read.
  test(`models (${language}): «Memoria extra» is 2 GB, a loaded model keeps its own, and the choice stays`, async ({ page }) => {
    const text = language === 'es'
      ? { recommended: 'Recomendado: 2 GB', pending: 'Se aplicará la próxima vez que se cargue el modelo', none: 'Nada' }
      : { recommended: 'Recommended: 2 GB', pending: 'It will apply the next time the model loads', none: 'None' };
    const clipper = await startClipper('ready', language);
    try {
      await page.goto(clipper.launch + '');
      await page.getByTestId('NavModels').click();
      await expect(page.getByTestId('LoadLlm')).toBeVisible({ timeout: 20_000 });
      const step = (mib: number) => page.getByTestId(`ExtraMemory_${mib}`);
      const note = page.getByTestId('ExtraMemoryNote');
      await expect(page.getByTestId('ExtraMemorySteps').getByRole('radio')).toHaveText([text.none, '1 GB', '2 GB', '4 GB', '8 GB']);
      await expect(step(2048)).toHaveAttribute('aria-checked', 'true');
      await expect(note).toHaveText(text.recommended);
      await page.getByTestId('LoadLlm').click();
      await expect(page.getByTestId('ReleaseLlm')).toBeVisible({ timeout: 20_000 });
      await shot(page, `202A-extra-memory-${language}`);
      // The loaded model goes on with its own: the choice waits for the next load.
      await step(4096).click();
      await expect(step(4096)).toHaveAttribute('aria-checked', 'true');
      await expect(note).toHaveText(text.pending);
      await expect(page.getByTestId('ReleaseLlm')).toBeVisible();
      await shot(page, `202A-extra-memory-pending-${language}`);
      await page.getByTestId('ReleaseLlm').click();
      await expect(page.getByTestId('LoadLlm')).toBeVisible();
      await expect(note).toHaveText(text.recommended);
      await page.reload();
      await expect(step(4096)).toHaveAttribute('aria-checked', 'true', { timeout: 20_000 });
      await step(0).click();
      await expect(step(0)).toHaveAttribute('aria-checked', 'true');
      await page.reload();
      await expect(step(0)).toHaveAttribute('aria-checked', 'true', { timeout: 20_000 });
    } finally {
      await clipper.stop();
    }
  });

  test(`models (${language}): «Cargar» ends loaded even when reads made while it loaded still said «Cargando»`, async ({ page }) => {
    // The live link can miss the «cargado» event (it was reconnecting): the last read then says «Cargando», and the load's own answer, older
    // by count than that read, must not be lost. Here the Host's load answer is held 1.5 s and every read asked meanwhile says «Cargando».
    const clipper = await startClipper('ready', language);
    try {
      await page.goto(clipper.launch + '');
      await page.getByTestId('NavModels').click();
      await expect(page.getByTestId('LoadLlm')).toBeVisible({ timeout: 20_000 });
      let holding = false;
      let staleReads = 0;
      await page.route(url => url.pathname === '/api/models', async route => {
        const response = await route.fetch();
        if (!holding) { await route.fulfill({ response }); return; }
        const body = await response.json() as { runtime: { state: string } };
        body.runtime.state = 'Loading';
        staleReads++;
        await route.fulfill({ response, json: body });
      });
      await page.route('**/api/models/llm/load', async route => {
        const response = await route.fetch();
        await new Promise(resolve => setTimeout(resolve, 1500));
        holding = false;
        await route.fulfill({ response });
      });
      holding = true;
      await page.getByTestId('LoadLlm').click();
      await expect(page.getByTestId('ReleaseLlm')).toBeVisible();
      expect(staleReads).toBeGreaterThan(0);
      await page.unrouteAll({ behavior: 'wait' });
      await page.getByTestId('ReleaseLlm').click();
      await expect(page.getByTestId('LoadLlm')).toBeVisible();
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

  // S11.1 (114 A, D174): a card below the floor downloads and works, with an amber warning that stays.
  test(`models (${language}): a card below the floor is warned and works`, async ({ page }) => {
    const clipper = await startClipper('below-floor', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('NavModels').click();
      await expect(page.getByTestId('ModelsPage')).toBeVisible();
      const banner = page.getByTestId('ModelsBanner');
      await expect(banner).toContainText(language === 'es' ? 'Tu tarjeta gráfica está por debajo del mínimo' : 'Your graphics card is below the minimum', { timeout: 20_000 });
      await expect(banner).toHaveClass(/warn/);
      await expect(page.getByTestId('ModelsPage')).toContainText(language === 'es' ? 'por debajo del mínimo' : 'below the minimum');
      await shot(page, `114A-below-floor-${language}`);
    } finally {
      await clipper.stop();
    }
  });
}
