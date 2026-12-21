// M5 (D253): «Duplicar…» in the browser (185 A and 186 A), against the «exports» scenario: both «⋯» menus, the parts and what needs
// what, the name proposed and a taken one, a copy with its sources, settings and voices, one with the clips, one with another template,
// the progress on a drive that cannot share the audio with «Cancelar», and «Abrir la copia» from the open project.
import { readdirSync } from 'node:fs';
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

const row = (page: Page, name: string) => page.getByTestId('ProjectRow').and(page.locator(`[data-name="${name}"]`));

async function duplicate(page: Page, name: string) {
  await row(page, name).getByTestId('ProjectRowMore').click();
  await page.getByTestId('ProjectRowMenuDuplicate').click();
  await expect(page.getByTestId('DuplicateProjectDialog')).toBeVisible();
  await expect(page.getByTestId('DuplicateConfirm')).toBeEnabled();
}

/** Tells the fixture Host something and waits for its answer when it gives one. */
async function tell(clipper: Clipper, command: string, answer?: string) {
  const heard = answer === undefined ? Promise.resolve() : new Promise<void>(resolve => {
    const listen = (chunk: Buffer) => { if (chunk.toString('utf8').includes(answer)) { clipper.process.stdout!.off('data', listen); resolve(); } };
    clipper.process.stdout!.on('data', listen);
  });
  clipper.process.stdin!.write(command + '\n');
  await heard;
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';
  const copyOf = (name: string, n = 1) => es ? `${name} (copia${n > 1 ? ' ' + n : ''})` : `${name} (copy${n > 1 ? ' ' + n : ''})`;

  test(`duplicate (${language}): the parts, the copy ready without preparing anything, its clips only when marked, another template`, async ({ page }) => {
    const clipper = await startClipper('exports', language);
    try {
      await page.goto(clipper.launch);
      await duplicate(page, 'Mandalorian');
      const dialog = page.getByTestId('DuplicateProjectDialog');
      const part = (name: string) => dialog.getByTestId('Duplicate' + name);
      await expect(dialog).toContainText(es ? 'Duplicar «Mandalorian»' : 'Duplicate «Mandalorian»');
      await expect(part('Name')).toHaveValue(copyOf('Mandalorian'));
      await expect(part('SourcesMeta')).toHaveText(es ? '1 carpeta vigilada · 2 archivos · 20 min' : '1 watched folder · 2 files · 20 min');
      await expect(part('VoicesMeta')).toContainText(es ? '2 personajes' : '2 characters');
      for (const name of ['Sources', 'Settings', 'Voices']) await expect(part(name)).toBeChecked();
      await expect(part('Clips')).not.toBeChecked();
      await expect(part('Clips')).toBeEnabled();
      await expect(part('Size')).toContainText(es ? 'se comparte' : 'is shared');
      await shot(page, `185A2-duplicate-${language}`);

      // The voices need the sources and the clips the other three; what was marked comes back with them.
      await part('Clips').check();
      await part('Sources').uncheck();
      await expect(part('Voices')).toBeDisabled();
      await expect(part('Voices')).not.toBeChecked();
      await expect(part('Clips')).toBeDisabled();
      await expect(dialog).toContainText(es ? 'Las voces van con sus fuentes' : 'Voices go with their sources');
      await shot(page, `185A5-duplicate-${language}`);
      await part('Settings').uncheck();
      await expect(part('Confirm')).toBeDisabled();
      await part('Settings').check();
      await part('Sources').check();
      await expect(part('Voices')).toBeChecked();
      await expect(part('Clips')).toBeChecked();
      await part('Clips').uncheck();

      // A name that is taken is said in place, and nothing is made.
      await part('Name').fill('Escape from Tarkov');
      await part('Name').press('Enter');
      await expect(part('Error')).toBeVisible();
      await part('Name').fill(copyOf('Mandalorian'));
      await expect(part('Error')).toHaveCount(0);
      await part('Confirm').click();
      await expect(part('Done')).toBeVisible();
      await expect(dialog).toContainText(es ? `«${copyOf('Mandalorian')}» está lista` : `«${copyOf('Mandalorian')}» is ready`);
      await expect(part('Done')).toContainText(es ? '2 archivos' : '2 files');
      await expect(part('DoneNote')).toContainText(es ? 'Todavía no tiene clips' : 'It has no clips yet');
      await expect(part('DoneNote')).not.toContainText(es ? 'deja de trabajar' : 'stops the work');
      await shot(page, `186A2-duplicate-${language}`);
      await part('Close').click();
      await expect(dialog).toHaveCount(0);
      await expect(page.getByTestId('ProjectRow')).toHaveCount(3);

      // The next one is proposed as «(copia 2)»; with the clips, the whole Library goes.
      const clips = await row(page, 'Mandalorian').locator('td').nth(3).innerText();
      await expect(row(page, copyOf('Mandalorian')).locator('td').nth(3)).toHaveText('0');
      await duplicate(page, 'Mandalorian');
      await expect(part('Name')).toHaveValue(copyOf('Mandalorian', 2));
      await part('Clips').check();
      await part('Confirm').click();
      await expect(part('Done')).toContainText(es ? `${clips} clips, con tu revisión` : `${clips} clips, with your review`);
      await part('Close').click();
      await expect(row(page, copyOf('Mandalorian', 2)).locator('td').nth(3)).toHaveText(clips);

      // Without the settings, the template chosen here.
      await duplicate(page, 'Mandalorian');
      await part('Settings').uncheck();
      await part('Template').selectOption('squire-boy');
      await shot(page, `185A3-duplicate-${language}`);
      await part('Name').fill('Mando Squire Boy');
      await part('Confirm').click();
      await expect(part('Done')).toContainText('Squire Boy');
      await part('Open').click();
      await expect(page.getByTestId('ProjectTitle')).toHaveText('Mando Squire Boy');
      await expect(page.getByTestId('ProjectMeta')).toContainText('Squire Boy');
      await page.getByTestId('ProjectTabVoices').click();
      await expect(page.getByTestId('VoicesBadge')).toHaveText('2');
      await expect(page.getByTestId('GlobalBanner')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`duplicate (${language}): the audio copied whole shows its progress, «Cancelar» leaves nothing, and the copy opens from the open project`, async ({ page }) => {
    const clipper = await startClipper('exports', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await expect(page.getByTestId('ProjectTitle')).toHaveText('Mandalorian');
      await tell(clipper, 'hold-copy', 'held-copy');
      await page.getByTestId('ProjectMenu').click();
      await page.getByTestId('ProjectMenuDuplicate').click();
      const dialog = page.getByTestId('DuplicateProjectDialog');
      await expect(dialog.getByTestId('DuplicateSize')).toContainText(es ? 'con el audio entero' : 'with the whole audio');
      await dialog.getByTestId('DuplicateConfirm').click();
      await expect(dialog.getByTestId('DuplicateStage')).toHaveText(es ? 'Copiando el audio de las fuentes' : "Copying the sources' audio");
      await expect(dialog.getByTestId('DuplicateFiles')).toContainText(es ? '0 de 2 archivos' : '0 of 2 files');
      await expect(dialog.getByTestId('DuplicateNote')).toContainText(es ? 'no puede compartir el audio' : "can't share the audio");
      await shot(page, `186A1-duplicate-${language}`);
      // The dialog stays until the copy ends or is cancelled.
      await page.keyboard.press('Escape');
      await expect(dialog).toBeVisible();
      await Promise.all([page.waitForResponse(r => r.url().endsWith('/duplicate/cancel')), dialog.getByTestId('DuplicateCancel').click()]);
      await expect(dialog.getByTestId('DuplicateStage')).toHaveText(es ? 'Cancelando…' : 'Cancelling…');
      await tell(clipper, 'release-copy');
      await expect(dialog).toHaveCount(0);
      expect(readdirSync(clipper.library).sort()).toEqual(['Escape from Tarkov', 'Mandalorian']);
      await expect(page.getByTestId('GlobalBanner')).toHaveCount(0);

      await page.getByTestId('ProjectMenu').click();
      await page.getByTestId('ProjectMenuDuplicate').click();
      await dialog.getByTestId('DuplicateConfirm').click();
      await expect(dialog.getByTestId('DuplicateDoneNote')).toContainText(es ? 'Al abrirla, «Mandalorian» deja de trabajar' : 'Opening it stops the work on «Mandalorian»');
      // Enter opens it, as in the Desktop.
      await expect(dialog.getByTestId('DuplicateOpen')).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(page.getByTestId('ProjectTitle')).toHaveText(copyOf('Mandalorian'));
      await expect(page.getByTestId('WorkingElsewhere')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });
}
