// M1 (D244–D247): Qwen4 35B A3B as the recommended model, in the browser, on an RTX 3070 with 8 GB where it does not fit whole. 172 A: its
// card in Models says it will be slower there; 173 A: the first start keeps it chosen, with the same note and the 4B to download in its
// place; 174 B: with 16 GB of system memory the 4B is suggested and downloaded, and the recommended model is listed greyed with «Descargarlo
// igualmente»; 175 A: a PC updated with the 4B active is offered the recommended model once.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

const text = {
  es: {
    slower: 'En esta tarjeta no cabe entero: parte del modelo irá a la memoria del sistema y extraer será unas 4 veces más lento.',
    memory: 'Necesita 32 GB de memoria del sistema y este PC tiene 16 GB.',
    qwen4: 'Preciso para clasificar frases cortas y traducirlas.',
    small: 'Más ligero y más rápido, a cambio de clips menos precisos.',
    recommendedRow: 'Qwen4 35B A3B · recomendado',
    instead: 'Descargar Qwen 3.5 4B en su lugar',
    preferSpeed: '¿Prefieres velocidad? Qwen 3.5 4B (',
    notDownloaded: 'No se descarga',
    suggested: 'Sugerido para este PC',
    subtitle: 'Qwen4 35B A3B publica la mitad de clips equivocados que Qwen 3.5 4B.',
    now: 'Qwen 3.5 4B · tu modelo activo',
    activates: 'Se activará al terminar la descarga',
  },
  en: {
    slower: 'It does not fit whole on this card: part of the model will go to system memory and extracting will be about 4 times slower.',
    memory: 'It needs 32 GB of system memory and this PC has 16 GB.',
    qwen4: 'Precise at classifying short phrases and translating them.',
    small: 'Lighter and faster, at the cost of less precise clips.',
    recommendedRow: 'Qwen4 35B A3B · recommended',
    instead: 'Download Qwen 3.5 4B instead',
    preferSpeed: 'Rather have speed? Qwen 3.5 4B (',
    notDownloaded: 'Not downloaded',
    suggested: 'Suggested for this PC',
    subtitle: 'Qwen4 35B A3B publishes half as many wrong clips as Qwen 3.5 4B.',
    now: 'Qwen 3.5 4B · your active model',
    activates: 'Becomes active when the download ends',
  },
};

/** Step 1 of the first start with the library inside the check's own folder, then step 2. */
async function toModelsStep(page: Page, clipper: Clipper) {
  await page.goto(clipper.launch);
  await expect(page.getByTestId('FirstStart')).toBeVisible();
  await page.getByTestId('FirstStartLibrary').fill(clipper.data + (process.platform === 'win32' ? '\\' : '/') + 'Biblioteca');
  await page.getByTestId('FirstStartContinue').click();
  await expect(page.getByTestId('FirstStartModels')).toBeVisible();
}

/** Clicks a model action until its effect shows: a click made while the models' store finishes the step's own start is not taken (the
 * store runs one command at a time), as on the Desktop. */
async function clickUntil(page: Page, testId: string, effect: () => Promise<void>) {
  await expect(async () => {
    const button = page.getByTestId(testId).first();
    if (await button.isVisible() && await button.isEnabled()) await button.click({ timeout: 2000 });
    await effect();
  }).toPass({ timeout: 30_000 });
}

function card(page: Page, name: string) {
  return page.getByTestId('LlmCard').filter({ hasText: name });
}

for (const language of ['es', 'en'] as const) {
  const say = text[language];
  test.describe(`recommended model (${language})`, () => {
    test.use({ locale: language === 'es' ? 'es-ES' : 'en-US' });

    test(`recommended model (${language}): 172 A, Qwen4 is recommended and slower on an 8 GB card, each model with its description`, async ({ page }) => {
      const clipper = await startClipper('m1-floor', language);
      try {
        await page.goto(clipper.launch);
        await page.getByTestId('NavModels').click();
        await expect(page.getByTestId('ModelsPage')).toBeVisible();
        const qwen4 = card(page, 'Qwen4 35B A3B');
        const small = card(page, 'Qwen 3.5 4B');
        await expect(page.getByTestId('LlmCard').first()).toContainText('Qwen4 35B A3B');
        await expect(qwen4.locator('.pill.info')).toHaveCount(1);
        await expect(small.locator('.pill.info')).toHaveCount(0);
        await expect(qwen4).toContainText(say.qwen4);
        await expect(small).toContainText(say.small);
        await expect(qwen4.getByTestId('LlmSlowNote')).toHaveText(say.slower);
        await expect(small.getByTestId('LlmSlowNote')).toHaveCount(0);
        await expect(page.getByTestId('LlmMemoryNote')).toHaveCount(0);
        await expect(page.getByTestId('LlmSuggested')).toHaveCount(0);
        await expect(page.getByTestId('ActiveModelName')).toContainText('Qwen4 35B A3B');
        await shot(page, `172A-models-slower-${language}`);
      } finally {
        await clipper.stop();
      }
    });

    test(`recommended model (${language}): 173 A, the first start keeps Qwen4 with its note, and the 4B can be downloaded in its place`, async ({ page }) => {
      const clipper = await startClipper('m1-floor-first-start', language);
      try {
        await toModelsStep(page, clipper);
        const rows = page.getByTestId('FirstStartModelRows');
        await expect(rows).toContainText(say.recommendedRow);
        await expect(page.getByTestId('FirstStartLlmNote')).toHaveText(say.slower);
        await expect(page.getByTestId('FirstStartNotDownloaded')).toHaveCount(0);
        await expect(page.getByTestId('FirstStartModels')).toContainText(say.preferSpeed);
        await expect(page.getByTestId('FirstStartDownloadInstead')).toHaveText(say.instead);
        await shot(page, `173A-first-start-slower-${language}`);
        // «Descargar Qwen 3.5 4B en su lugar» switches the download: the 4B fits whole, so no note is left.
        await clickUntil(page, 'FirstStartDownloadInstead', () => expect(rows).not.toContainText(say.recommendedRow, { timeout: 2000 }));
        await expect(rows).toContainText('Qwen 3.5 4B');
        await expect(page.getByTestId('FirstStartLlmNote')).toHaveCount(0);
        await expect(page.getByTestId('FirstStartDownloadInstead')).toHaveCount(0);
      } finally {
        await clipper.stop();
      }
    });

    test(`recommended model (${language}): 174 B, with 16 GB the first start downloads the suggested 4B and lists Qwen4 not downloaded`, async ({ page }) => {
      const clipper = await startClipper('m1-low-memory-first-start', language);
      try {
        await toModelsStep(page, clipper);
        const skipped = page.getByTestId('FirstStartNotDownloaded');
        await expect(skipped).toContainText(say.recommendedRow);
        await expect(skipped.getByTestId('FirstStartMemoryNote')).toHaveText(say.memory);
        await expect(skipped).toContainText(say.notDownloaded);
        await expect(page.getByTestId('FirstStartSuggested')).toHaveText(say.suggested);
        await expect(page.getByTestId('FirstStartLlmNote')).toHaveCount(0);
        await shot(page, `174B-first-start-low-memory-${language}`);
        // «Descargarlo igualmente» makes Qwen4 the model downloaded, with the memory note under it and the 4B to go back to.
        await clickUntil(page, 'FirstStartDownloadAnyway', () => expect(page.getByTestId('FirstStartNotDownloaded')).toHaveCount(0, { timeout: 2000 }));
        await expect(page.getByTestId('FirstStartModelRows')).toContainText(say.recommendedRow);
        await expect(page.getByTestId('FirstStartLlmNote')).toHaveText(say.memory);
        await expect(page.getByTestId('FirstStartDownloadInstead')).toHaveText(say.instead);
        await shot(page, `174B-first-start-anyway-${language}`);
        await clickUntil(page, 'FirstStartDownloadInstead', () => expect(page.getByTestId('FirstStartNotDownloaded')).toContainText(say.recommendedRow, { timeout: 2000 }));
        await expect(page.getByTestId('FirstStartSuggested')).toBeVisible();
      } finally {
        await clipper.stop();
      }
    });

    test(`recommended model (${language}): 174 B, Models says Qwen4 needs more system memory and suggests the 4B`, async ({ page }) => {
      const clipper = await startClipper('m1-low-memory', language);
      try {
        await page.goto(clipper.launch);
        await page.getByTestId('NavModels').click();
        await expect(page.getByTestId('ModelsPage')).toBeVisible();
        const qwen4 = card(page, 'Qwen4 35B A3B');
        const small = card(page, 'Qwen 3.5 4B');
        await expect(qwen4.getByTestId('LlmMemoryNote')).toHaveText(say.memory);
        // The memory note takes the place of the slowness note.
        await expect(page.getByTestId('LlmSlowNote')).toHaveCount(0);
        await expect(small.getByTestId('LlmSuggested')).toHaveText(say.suggested);
        await expect(small.locator('.pill.info')).toHaveCount(0);
        await expect(page.getByTestId('ActiveModelName')).toContainText('Qwen 3.5 4B');
        await shot(page, `174B-models-low-memory-${language}`);
        // Chosen anyway, as in the mockup: Qwen4 active with its note, the 4B still suggested.
        await expect(async () => {
          const download = qwen4.getByTestId('DownloadLlm');
          if (await download.isVisible() && await download.isEnabled()) await download.click({ timeout: 2000 });
          await expect(page.getByTestId('ActiveModelName')).toContainText('Qwen4 35B A3B', { timeout: 2000 });
        }).toPass({ timeout: 30_000 });
        await expect(qwen4.getByTestId('LlmMemoryNote')).toHaveText(say.memory);
        await expect(small.getByTestId('LlmSuggested')).toBeVisible();
        await expect(small.getByTestId('DownloadLlm')).toBeVisible();
        await shot(page, `174B-models-recommended-anyway-${language}`);
      } finally {
        await clipper.stop();
      }
    });

    test(`recommended model (${language}): 175 A, a PC updated with the 4B is offered Qwen4 once, and ${language === 'es' ? '«Ahora no»' : 'the ×'} keeps the 4B`, async ({ page }) => {
      const clipper = await startClipper('m1-updated', language);
      try {
        await page.goto(clipper.launch);
        await expect(page.getByTestId('ProjectsPage')).toBeVisible();
        const offer = page.getByTestId('OfferRecommended');
        await expect(offer).toBeVisible();
        await expect(offer.getByTestId('OfferSubtitle')).toHaveText(say.subtitle);
        await expect(offer.getByTestId('OfferNow')).toHaveText(say.now);
        await expect(offer.getByTestId('OfferRecommendedModel')).toContainText('Qwen4 35B A3B');
        await expect(offer.getByTestId('OfferCard')).toHaveText('NVIDIA GeForce RTX 3070 · 8 GB');
        await expect(offer.getByTestId('OfferSlowNote')).toHaveText(say.slower);
        await shot(page, `175A-offer-${language}`);
        // Spanish answers with «Ahora no», English with the ×: both keep the 4B and end the offer.
        await offer.getByTestId(language === 'es' ? 'OfferLater' : 'OfferClose').click();
        await expect(offer).toHaveCount(0);
        await page.getByTestId('NavModels').click();
        await expect(page.getByTestId('ActiveModelName')).toContainText('Qwen 3.5 4B');
        await expect(page.getByTestId('LlmActivatesWhenReady')).toHaveCount(0);
        // A new start of the tab (the launch address is used once) does not offer it again.
        await page.reload();
        await expect(page.getByTestId('NavModels')).toBeEnabled();
        await page.waitForTimeout(1500);
        await expect(page.getByTestId('OfferRecommended')).toHaveCount(0);
      } finally {
        await clipper.stop();
      }
    });

    test(`recommended model (${language}): 175 A, «Descargar y usar» downloads Qwen4 while the 4B stays active`, async ({ page }) => {
      const clipper = await startClipper('m1-updated', language);
      try {
        await page.goto(clipper.launch);
        const offer = page.getByTestId('OfferRecommended');
        await expect(offer).toBeVisible();
        await offer.getByTestId('OfferAccept').click();
        await expect(offer).toHaveCount(0);
        await page.getByTestId('NavModels').click();
        await expect(page.getByTestId('ModelsPage')).toBeVisible();
        await expect(page.getByTestId('ActiveModelName')).toContainText('Qwen 3.5 4B');
        const qwen4 = card(page, 'Qwen4 35B A3B');
        await expect(qwen4.getByTestId('LlmActivatesWhenReady')).toHaveText(say.activates);
        await expect(qwen4.getByTestId('DownloadLlm')).toHaveCount(0);
        await shot(page, `175A-downloading-to-use-${language}`);
      } finally {
        await clipper.stop();
      }
    });
  });
}
