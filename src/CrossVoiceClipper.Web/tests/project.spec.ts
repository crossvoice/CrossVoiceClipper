// L3.1: a project in the browser (131 A, D150) with «Resumen» and «Ajustes del proyecto» (33 B, D82), against the «templates»
// scenario. L3.2 (D156, D158): «Fuentes» joins between them, a project with a template opens on it, and the tab that opens a
// project opens it in the Engine (once per page load), so «Abierto» is set; back to Projects, the tab leaves it (once).
import { expect, test } from '@playwright/test';
import { shot, startClipper } from './clipper';

for (const language of ['es', 'en'] as const) {
  test(`project (${language}): open from the list, the summary, switches, the last category, change template, audio, rename with F2`, async ({ page }) => {
    const clipper = await startClipper('templates', language);
    try {
      // D156: the page opens the project in the Engine once, and leaves it once when it goes back to Projects (checked on the wire).
      const openClose: string[] = [];
      page.on('request', request => {
        const match = /\/api\/projects\/[^/]+\/(open|close)$/.exec(new URL(request.url()).pathname);
        if (match) openClose.push(match[1]!);
      });
      await page.goto(clipper.launch);
      await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
      // D153: one click opens a project.
      await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
      await expect(page.getByTestId('ProjectPage')).toBeVisible();
      await expect(page.getByTestId('ProjectTitle')).toHaveText('Mandalorian');
      await expect(page.getByTestId('NavProjects')).toHaveClass(/on/);
      // L3.3 (D160): «Voces» joins between Fuentes and Ajustes del proyecto, L3.4 (D162) «Extracción» after it, and L3.5 (D164) «Biblioteca».
      // N2 (D212): «Compositor» joins between Biblioteca and Exportación.
      await expect(page.locator('[role="tab"]')).toHaveCount(8);
      await expect(page.getByTestId('ProjectTabSources')).toHaveAttribute('aria-selected', 'true');
      await page.getByTestId('ProjectTabSummary').click();
      await expect(page.getByTestId('ProjectSummary')).toBeVisible();
      await expect(page.getByTestId('FooterStatus')).toContainText('Mandalorian');
      await shot(page, `131A-summary-${language}`);
      // D156: opening it in the browser opens it in the Engine, so «Abierto» is set.
      const never = language === 'es' ? 'Todavía no se ha abierto' : 'Not opened yet';
      await expect(page.getByTestId('ProjectSummary')).not.toContainText(never);

      await page.getByTestId('ProjectTabSettings').click();
      await expect(page.getByTestId('ProjectTemplateTitle')).toHaveText('Game communication');
      await expect(page.getByTestId('ProjectEnabledText')).toContainText('18');
      await shot(page, `33B-project-settings-${language}`);
      await page.getByTestId('Switch_yes').click();
      await expect(page.getByTestId('ProjectEnabledText')).toContainText('17');
      await page.getByTestId('EnableAllCategories').click();
      await expect(page.getByTestId('ProjectEnabledText')).toContainText('18');
      // Every category but one off, then the last one: refused (project.last_category), and the switch goes back.
      const switches = page.locator('[data-testid^="Switch_"]');
      const count = await switches.count();
      for (let i = 1; i < count; i++) {
        await switches.nth(i).click();
        await expect(page.getByTestId('ProjectEnabledText')).toContainText(String(count - i));
      }
      await switches.nth(0).click();
      await expect(page.getByTestId('ProjectSwitchError')).toBeVisible();
      await expect(switches.nth(0).locator('input')).toBeChecked();
      await shot(page, `33B-last-category-${language}`);

      await page.getByTestId('ProjectChangeTemplate').click();
      const change = page.getByTestId('ChangeTemplateDialog');
      await expect(change.getByTestId('TemplateCard_game-communication')).toHaveCount(0);
      await change.getByTestId('TemplateCard_squire-boy').click();
      await expect(change.getByTestId('ChangeTemplateEffect')).toContainText('Squire Boy');
      await shot(page, `33B-change-template-${language}`);
      await change.getByTestId('ChangeTemplateConfirm').click();
      await expect(change).toBeHidden();
      await expect(page.getByTestId('ProjectTemplateTitle')).toHaveText('Squire Boy');
      await expect(page.getByTestId('ProjectMeta')).toContainText('Squire Boy');

      await page.getByTestId('ProjectNoiseReduction').selectOption('off');
      await expect(page.getByTestId('ProjectNoiseReduction')).toHaveValue('off');
      await page.reload();
      await expect(page.getByTestId('ProjectPage')).toBeVisible();
      await page.getByTestId('ProjectTabSettings').click();
      await expect(page.getByTestId('ProjectNoiseReduction')).toHaveValue('off');
      // D251 (180 A2): the project's «Igualar el volumen de los clips».
      await expect(page.getByTestId('ProjectLevelVolume')).toHaveValue('global');
      await page.getByTestId('ProjectLevelVolume').selectOption('off');
      await expect(page.getByTestId('ProjectLevelVolume')).toHaveValue('off');
      await page.reload();
      await expect(page.getByTestId('ProjectPage')).toBeVisible();
      await page.getByTestId('ProjectTabSettings').click();
      await expect(page.getByTestId('ProjectLevelVolume')).toHaveValue('off');

      await page.getByTestId('ProjectTitle').click();
      await page.keyboard.press('F2');
      await page.getByTestId('ProjectNameBox').fill('Mando');
      await page.getByTestId('ProjectNameConfirm').click();
      await expect(page.getByTestId('ProjectTitle')).toHaveText('Mando');
      await page.getByTestId('BackToProjects').click();
      await expect(page.getByTestId('ProjectRow').filter({ hasText: 'Mando' })).toHaveCount(1);
      // Each reload in the middle (noise reduction's, then D251's) is a new tab, which opens the project again.
      expect(openClose).toEqual(['open', 'open', 'open', 'close']);
    } finally {
      await clipper.stop();
    }
  });

  test(`project (${language}): a project whose template was deleted opens on its settings and chooses one`, async ({ page }) => {
    const clipper = await startClipper('templates', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('ProjectRow').filter({ hasText: 'Thomas Sowell' }).focus();
      await page.keyboard.press('Enter');
      await expect(page.getByTestId('ProjectNoTemplate')).toBeVisible();
      await expect(page.getByTestId('ProjectTabSettings')).toHaveAttribute('aria-selected', 'true');
      await shot(page, `33B-template-deleted-${language}`);
      await page.getByTestId('ProjectTemplateChoice').selectOption('squire-boy');
      await page.getByTestId('ProjectUseTemplate').click();
      await expect(page.getByTestId('ProjectNoTemplate')).toBeHidden();
      await expect(page.getByTestId('ProjectTemplateTitle')).toHaveText('Squire Boy');
      // The project's menu: delete goes back to Projects.
      await page.getByTestId('ProjectMenu').click();
      await page.getByTestId('ProjectMenuDelete').click();
      await page.getByTestId('DeleteConfirm').click();
      await expect(page.getByTestId('ProjectsPage')).toBeVisible();
      await expect(page.getByTestId('ProjectRow')).toHaveCount(2);
    } finally {
      await clipper.stop();
    }
  });
}
