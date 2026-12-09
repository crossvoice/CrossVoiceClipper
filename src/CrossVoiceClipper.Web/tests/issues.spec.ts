// L3.7 and S11.4b: «Incidencias», «Informar en GitHub» and the version notice in the browser (101 A, 103 A, 16 A, 121 B with sheet 122;
// D136, D170, D197, D199) against the «reports» scenario: two errors that name «Mandalorian» and the library (one with a tool's text), a
// warning and an information event, and a latest release 1.0.0 in a file of the fixture's own. Clipper sends no report.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper } from './clipper';

/** «Descargar» opens a page in a new tab: the checks record its address instead of leaving the PC. */
async function recordOpen(page: Page) {
  await page.addInitScript(() => {
    (window as unknown as { opened: string[] }).opened = [];
    window.open = ((url?: string | URL) => { (window as unknown as { opened: string[] }).opened.push(String(url)); return null; }) as typeof window.open;
  });
}

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`issues (${language}): the count, the diagnostics page with its filters and details, Ajustes' Ayuda, the version notice`, async ({ page, browserName }) => {
    const clipper = await startClipper('reports', language);
    try {
      await recordOpen(page);
      await page.goto(clipper.launch);
      await expect(page.getByTestId('ProjectsPage')).toBeVisible();

      // 101 A: «Incidencias» at the bottom of the sidebar with the errors never seen in this browser.
      await expect(page.getByTestId('NavIssues')).toContainText(es ? 'Incidencias' : 'Issues');
      await expect(page.getByTestId('NavIssuesCount')).toHaveText('2');
      await expect(page.getByTestId('NavIssues')).toHaveAttribute('title', es ? 'Ver incidencias y diagnóstico · 2 errores nuevos' : /2 new errors/);

      // 103 A (D136, D170): four seconds after the first page, the Host's read of the latest release shows next to the version.
      await expect(page.getByTestId('UpdateNoticeText')).toHaveText(es ? 'Hay una nueva versión disponible: 1.0.0' : /1\.0\.0/, { timeout: 15_000 });
      await page.getByTestId('UpdateDownload').click();
      expect(await page.evaluate(() => (window as unknown as { opened: string[] }).opened)).toEqual(['https://releases.invalid/crossvoice-clipper/v1.0.0']);
      await shot(page, `103A-update-notice-${language}`);
      // A second tab of this browser counts the same errors (a positive control for the shared moment below).
      const other = await page.context().newPage();
      await other.goto(clipper.web);
      await expect(other.getByTestId('NavIssuesCount')).toHaveText('2');

      // S10's Ayuda in Ajustes: today's errors and «Ver diagnóstico».
      await page.getByTestId('NavSettings').click();
      await expect(page.getByTestId('SettingsErrorsToday')).toHaveText(es ? '● 2 errores hoy' : '● 2 errors today');
      await page.getByTestId('OpenDiagnostics').click();

      // 16 A as a page (D170): the count is cleared while it shows.
      await expect(page.getByTestId('IssuesPage')).toBeVisible();
      await expect(page.getByTestId('NavIssues')).toHaveClass(/on/);
      await expect(page.getByTestId('NavIssuesCount')).toHaveCount(0);
      // The other tab learns that this browser saw them (D170: the moment is kept per browser).
      await expect(other.getByTestId('NavIssuesCount')).toHaveCount(0);
      await expect(page.getByTestId('DiagnosticsErrors')).toHaveText(es ? 'Errores (2)' : 'Errors (2)');
      await expect(page.getByTestId('DiagnosticsWarnings')).toHaveText(es ? 'Avisos (1)' : 'Warnings (1)');
      await expect(page.getByTestId('DiagnosticsFooter')).toHaveText(es ? 'Solo en tu equipo · 7 días' : /7 days/);
      const all = await page.getByTestId('DiagnosticsRow').count();
      expect(all).toBeGreaterThanOrEqual(4);
      await expect(page.getByTestId('DiagnosticsAll')).toHaveText(new RegExp(`\\(${all}\\)$`));
      await page.getByTestId('DiagnosticsErrors').click();
      await expect(page.getByTestId('DiagnosticsRow')).toHaveCount(2);
      await expect(page.locator('[data-testid="DiagnosticsRow"][data-level="error"]')).toHaveCount(2);
      // The newest first and selected: the download that failed, its details as the Desktop writes them, the tool's text included (local).
      await expect(page.getByTestId('DiagnosticsRow').first()).toHaveAttribute('data-code', 'link.download_failed');
      await expect(page.getByTestId('DiagnosticsRow').first()).toHaveAttribute('aria-selected', 'true');
      await expect(page.getByTestId('DiagnosticsDetails')).toContainText(es ? 'Código' : 'Code');
      await expect(page.getByTestId('DiagnosticsDetails')).toContainText('link.download_failed');
      await page.getByTestId('DiagnosticsRow').nth(1).click();
      await expect(page.getByTestId('DiagnosticsDetails')).toContainText('database is locked');
      await page.getByTestId('DiagnosticsWarnings').click();
      await expect(page.getByTestId('DiagnosticsRow')).toHaveCount(1);
      await expect(page.getByTestId('DiagnosticsRow')).toHaveAttribute('data-code', 'retention.failed');
      if (browserName === 'chromium') await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
      await page.getByTestId('DiagnosticsCopy').click();
      await expect(page.getByTestId('DiagnosticsCopy')).toHaveText(es ? 'Copiado' : 'Copied');
      if (browserName === 'chromium') expect(await page.evaluate(() => navigator.clipboard.readText())).toContain('retention.failed');
      await page.getByTestId('DiagnosticsAll').click();
      await shot(page, `16A-issues-${language}`);

      // The address survives a reload. Two tabs showing the page settle on one moment instead of marking each other's (review of L3.7).
      await page.reload();
      await expect(page.getByTestId('IssuesPage')).toBeVisible();
      await other.getByTestId('NavIssues').click();
      await expect(other.getByTestId('IssuesPage')).toBeVisible();
      const seen = () => page.evaluate(() => window.localStorage.getItem('clipper.issuesSeenUtc'));
      await page.waitForTimeout(500);
      const settled = await seen();
      await page.waitForTimeout(1500);
      expect(await seen()).toBe(settled);
      await other.close();
      await page.getByTestId('NavProjects').click();
      await expect(page.getByTestId('ProjectsPage')).toBeVisible();
      await expect(page.getByTestId('NavIssuesCount')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`report on GitHub (${language}): the text as copied with its replaced names, «Copiar», «Copiar y abrir GitHub», a failed copy`, async ({ page, browserName }) => {
    const clipper = await startClipper('reports', language);
    try {
      await recordOpen(page);
      await page.goto(clipper.launch);
      await page.getByTestId('NavIssues').click();
      await expect(page.getByTestId('DiagnosticsReportGitHub')).toHaveText(es ? 'Informar en GitHub' : 'Report on GitHub');
      await page.getByTestId('DiagnosticsReportGitHub').click();
      const dialog = page.getByTestId('ReportDialog');
      await expect(dialog).toBeVisible();
      const area = dialog.getByTestId('ReportText');
      await expect(area).toContainText('### Diagnostics');
      const text = (await area.textContent()) ?? '';
      // 121 B: English, in one fenced block, the errors and warnings only, names and paths replaced, the tool's text left out.
      expect(text).toContain('```text\n');
      expect(text).toMatch(/Events {3}3 in the last 7 days \(2 errors, 1 warning\)/);
      expect(text).toContain('link.download_failed');
      expect(text).toContain('storage.failed');
      expect(text).toContain('retention.failed');
      expect(text).not.toContain('language.changed');
      expect(text).toContain("Detail: ‹a tool's text, left out›");
      expect(text).toMatch(/‹project \d+›/);
      for (const leak of ['Mandalorian', 'fixture01', 'warm', clipper.library]) expect(text).not.toContain(leak);
      await expect(dialog.getByTestId('ReportSummary')).toContainText(es ? '3 errores y avisos' : '3 errors and warnings');
      await expect(dialog.getByTestId('ReportPublic')).toHaveText(es ? 'Las incidencias de GitHub son públicas. Revisa el texto antes de publicarlo.' : /GitHub issues are public/);
      await shot(page, `121B-report-github-${language}`);

      // «Copiar»: the exact text on the clipboard, «Copiado» for a moment, the dialog stays.
      if (browserName === 'chromium') await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
      await dialog.getByTestId('ReportCopy').click();
      await expect(dialog.getByTestId('ReportCopy')).toHaveText(es ? 'Copiado' : 'Copied');
      if (browserName === 'chromium') expect((await page.evaluate(() => navigator.clipboard.readText())).replace(/\r\n/g, '\n')).toBe(text);
      await expect(dialog.getByTestId('ReportCopy')).toHaveText(es ? 'Copiar' : 'Copy', { timeout: 5000 });
      expect(await page.evaluate(() => (window as unknown as { opened: string[] }).opened)).toEqual([]);

      // «Copiar y abrir GitHub»: the new issue's form, with no data in the address, and the dialog closes.
      await dialog.getByTestId('ReportCopyOpen').click();
      await expect(dialog).toHaveCount(0);
      expect(await page.evaluate(() => (window as unknown as { opened: string[] }).opened))
        .toEqual(['https://github.com/crossvoice/CrossVoiceClipper/issues/new?template=bug_report.yml']);

      // Sheet 122 case 4: the clipboard refuses; the text is selected to copy by hand and GitHub does not open.
      await page.evaluate(() => {
        Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText: () => Promise.reject(new Error('denied')) } });
      });
      await page.getByTestId('DiagnosticsReportGitHub').click();
      await expect(dialog.getByTestId('ReportText')).toContainText('### Diagnostics');
      await dialog.getByTestId('ReportCopyOpen').click();
      await expect(dialog.getByTestId('ReportCopyFailed')).toHaveText(es ? 'No se pudo copiar. Selecciona el texto y cópialo a mano. GitHub no se ha abierto.' : /could not be copied/);
      expect(await page.evaluate(() => window.getSelection()?.toString() ?? '')).toContain('### Diagnostics');
      expect(await page.evaluate(() => (window as unknown as { opened: string[] }).opened)).toHaveLength(1);
      await shot(page, `122-copy-failed-${language}`);
      await dialog.getByTestId('ReportClose').click();
      await expect(dialog).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });
}
