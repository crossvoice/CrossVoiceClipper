// L3.7: «Incidencias», the report form and the version notice in the browser (101 A, 102 B, 103 A with sheet 104, 16 A; D135–D139,
// D170) against the «reports» scenario: two errors that name «Mandalorian» and the library (one with a tool's text), a warning and an
// information event; a fake reporting service inside the fixture (never Overlay's real one), which «refuse-report» turns to its limit;
// and a latest release 1.0.0 in a file of the fixture's own.
import { expect, test, type Page } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

const send = (clipper: Clipper, line: string) => clipper.process.stdin!.write(line + '\n');

/** Sends a command to the fixture and waits for its answer on the output. */
async function ask(clipper: Clipper, line: string, answer: string): Promise<string> {
  // The output kept across chunks: an answer may arrive in two pieces (review of L3.7).
  let buffer = '';
  const heard = new Promise<string>(resolve => {
    const listen = (chunk: Buffer) => {
      buffer += chunk.toString('utf8');
      const found = buffer.split(/\r?\n/).slice(0, -1).find(l => l.startsWith(answer));
      if (found) { clipper.process.stdout!.off('data', listen); resolve(found); }
    };
    clipper.process.stdout!.on('data', listen);
  });
  send(clipper, line);
  return heard;
}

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

  test(`reports (${language}): what goes with its replaced names, the checks, the limit keeps the text, a sent report, the sent list, discarding`, async ({ page }) => {
    const clipper = await startClipper('reports', language);
    try {
      await page.goto(clipper.launch);
      await page.getByTestId('NavIssues').click();
      await page.getByTestId('DiagnosticsSendReport').click();
      const dialog = page.getByTestId('ReportDialog');
      await expect(dialog).toBeVisible();

      // 102 B: on the right everything else the report carries, gathered as a draft with the names and paths replaced (D135, D33).
      await expect(dialog.getByTestId('ReportClipper')).toHaveText(new RegExp(`^\\d+\\.\\d+\\.\\d+ · ${es ? 'Español' : 'English'}$`));
      await expect(dialog.getByTestId('ReportSystem')).not.toHaveText('');
      const codes = await dialog.getByTestId('ReportEventRow').evaluateAll(rows => rows.map(r => r.getAttribute('data-code')));
      expect(codes).toEqual(expect.arrayContaining(['link.download_failed', 'storage.failed', 'retention.failed']));
      expect(codes).not.toContain('settings.language_changed');
      await expect(dialog.getByTestId('ReportEventsTitle')).toContainText(`(${codes.length})`);
      await dialog.locator('[data-testid="ReportEventRow"][data-code="storage.failed"]').click();
      const details = dialog.getByTestId('ReportEventDetails');
      await expect(details).toContainText(es ? '‹proyecto 1›' : '‹project 1›');
      await expect(details).toContainText(es ? '‹biblioteca›' : '‹library›');
      await expect(details.getByTestId('ReportToken').first()).toBeVisible();
      await expect(details).not.toContainText('Mandalorian');
      await dialog.locator('[data-testid="ReportEventRow"][data-code="link.download_failed"]').click();
      await expect(details).toContainText(es ? 'texto de una herramienta, quitado' : 'tool');
      await expect(details).not.toContainText('bring you');
      await expect(dialog.getByTestId('ReportSize')).toHaveText(/^≈ \d/);

      // What the user writes: a text and an area are needed, and an email only if it reads as one.
      const sendButton = dialog.getByTestId('ReportSend');
      await expect(sendButton).toBeDisabled();
      await dialog.getByTestId('ReportText').fill(es ? 'Se queda parado al descargar un enlace.' : 'It stops when downloading a link.');
      await expect(sendButton).toBeDisabled();
      await dialog.getByTestId('ReportArea').selectOption('sources');
      await expect(sendButton).toBeEnabled();
      await dialog.getByTestId('ReportContact').fill('not-an-email');
      await expect(dialog.getByTestId('ReportContactInvalid')).toBeVisible();
      await expect(sendButton).toBeDisabled();
      await dialog.getByTestId('ReportContact').fill('tester@example.com');
      await expect(sendButton).toBeEnabled();
      // A suggestion has its own areas; going back to a technical problem asks for the area again.
      await dialog.getByTestId('ReportSuggestion').click();
      await expect(dialog.getByTestId('ReportArea').locator('option:not([hidden])')).toHaveCount(4);
      await dialog.getByTestId('ReportTechnical').click();
      await expect(sendButton).toBeDisabled();
      await dialog.getByTestId('ReportArea').selectOption('sources');
      await shot(page, `102B-report-${language}`);

      // Sheet 104 case 7: the privacy notice over the form; Escape closes only the notice.
      await dialog.getByTestId('ReportNotice').click();
      await expect(page.getByTestId('ReportNoticeText')).toContainText('over9th.com');
      await page.keyboard.press('Escape');
      await expect(page.getByTestId('ReportNoticeDialog')).toHaveCount(0);
      await expect(dialog).toBeVisible();

      // Sheet 104 case 5: the service's limit; the text stays and «Reintentar» sends it.
      await ask(clipper, 'refuse-report', 'refusing-report');
      await sendButton.click();
      await expect(dialog.getByTestId('ReportError')).toHaveClass(/warn/);
      await expect(dialog.getByTestId('ReportError')).toContainText(es ? 'Tu texto sigue en el formulario.' : 'form');
      await expect(dialog.getByTestId('ReportText')).toHaveValue(es ? 'Se queda parado al descargar un enlace.' : 'It stops when downloading a link.');
      await expect(sendButton).toHaveText(es ? 'Reintentar' : 'Try again');
      await ask(clipper, 'accept-report', 'accepting-report');
      await sendButton.click();
      await expect(dialog.getByTestId('ReportSentTitle')).toHaveText(es ? 'Informe enviado · REF-7F3A2C91' : /REF-7F3A2C91/);
      await expect(dialog.getByTestId('ReportSend')).toHaveCount(0);
      await expect(dialog.getByTestId('ReportClose')).toHaveText(es ? 'Cerrar' : 'Close');
      expect(await ask(clipper, 'reports-count', 'reports ')).toBe('reports 1');
      await shot(page, `102B-report-sent-${language}`);

      // Sheet 104 case 3: the reports sent from this PC.
      await expect(dialog.getByTestId('ReportSentList')).toContainText('(1)');
      await dialog.getByTestId('ReportSentList').click();
      await expect(page.getByTestId('SentReportRow')).toHaveCount(1);
      await expect(page.getByTestId('SentReportRow')).toContainText('REF-7F3A2C91');
      await expect(page.getByTestId('SentReportRow')).toContainText(es ? 'Problema técnico · Fuentes' : 'Sources');
      await page.keyboard.press('Escape');
      await expect(page.getByTestId('SentReportsDialog')).toHaveCount(0);
      // A sent report closes without asking.
      await dialog.getByTestId('ReportClose').click();
      await expect(dialog).toHaveCount(0);

      // Point 8: something written asks before it is lost, from Escape, «Cancelar» and another page of Clipper.
      await page.getByTestId('DiagnosticsSendReport').click();
      await expect(dialog.getByTestId('ReportEventRow').first()).toBeVisible();
      await dialog.getByTestId('ReportText').fill('borrador');
      await dialog.getByTestId('ReportText').press('Escape');
      await expect(page.getByTestId('ConfirmDialog')).toContainText(es ? '¿Descartar el informe?' : 'Discard the report?');
      await page.getByTestId('ConfirmCancel').click();
      await expect(dialog.getByTestId('ReportText')).toHaveValue('borrador');
      // «Incidencias» again is the page already shown: nothing asks and the form stays (review of L3.7).
      await page.getByTestId('NavIssues').click();
      await expect(page.getByTestId('ConfirmDialog')).toHaveCount(0);
      await expect(dialog.getByTestId('ReportText')).toHaveValue('borrador');
      await page.getByTestId('NavProjects').click();
      await expect(page.getByTestId('ConfirmDialog')).toBeVisible();
      await page.getByTestId('ConfirmAction').click();
      await expect(page.getByTestId('ProjectsPage')).toBeVisible();
      await expect(dialog).toHaveCount(0);
      // Nothing was sent by closing.
      expect(await ask(clipper, 'reports-count', 'reports ')).toBe('reports 1');
    } finally {
      await clipper.stop();
    }
  });
}
