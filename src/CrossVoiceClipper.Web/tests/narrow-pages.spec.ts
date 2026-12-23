// The vertical window, V3 (D284, D285, 243, 246, 247): every other page, the first start, the project's
// other tabs and their states, and the dialogs, at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600 in Spanish and English. Nothing is
// cut: no box that hides its overflow holds more than it shows (a text that ends in «…» is not a cut), nothing goes past the window's right
// edge, and nothing but the Library's «Cobertura» table scrolls sideways. With NARROW_REPORT set, the findings are written to that file
// instead of failing. NARROW_LANGUAGES («de,ru,ar») does the same in other languages (I2).
import { expect, test, type Page } from '@playwright/test';
import { appendFileSync } from 'node:fs';
import { shot, startClipper } from './clipper';

const sizes = [[1080, 2512], [1280, 900], [800, 900], [720, 600]] as const;
const report = process.env.NARROW_REPORT;

/** What is cut on the page as it is drawn now. */
async function cuts(page: Page): Promise<string[]> {
  return page.evaluate(() => {
    const name = (e: Element) => {
      const id = (e as HTMLElement).dataset?.testid;
      const cls = typeof (e as HTMLElement).className === 'string' ? (e as HTMLElement).className.split(' ').filter(Boolean).slice(0, 2).join('.') : '';
      const text = ((e as HTMLElement).innerText ?? '').trim().replace(/\s+/g, ' ').slice(0, 32);
      return `${e.tagName.toLowerCase()}${id ? '#' + id : ''}${cls ? '.' + cls : ''}${text ? ` «${text}»` : ''}`;
    };
    const shown = (e: Element) => {
      const r = e.getBoundingClientRect();
      const s = getComputedStyle(e);
      return r.width > 0 && r.height > 0 && s.visibility !== 'hidden';
    };
    // The one box allowed to scroll sideways (D285), and what is drawn off the page on purpose.
    const allowed = (e: Element) => e.closest('[data-testid="LibraryCoverage"] .coverage-scroll, .coverage-scroll, .tab-ruler, [aria-hidden="true"]') !== null;
    const found: string[] = [];
    const width = window.innerWidth;
    const height = window.innerHeight;
    /** Whether a box between the element and the window clips it. */
    const held = (e: Element): boolean => {
      for (let cur: Element | null = e; cur && cur !== document.body; cur = cur.parentElement) {
        if (getComputedStyle(cur).position === 'fixed') return false;
        const up = cur.parentElement;
        if (!up || up === document.body) return false;
        if (getComputedStyle(up).overflowX !== 'visible') return true;
      }
      return false;
    };
    /** Whether the element is, or sits in, a box fixed to the window. */
    const fixedUp = (e: Element): boolean => {
      for (let cur: Element | null = e; cur && cur !== document.body; cur = cur.parentElement) if (getComputedStyle(cur).position === 'fixed') return true;
      return false;
    };
    for (const e of Array.from(document.querySelectorAll('body *'))) {
      if (!shown(e) || allowed(e)) continue;
      const el = e as HTMLElement;
      const s = getComputedStyle(e);
      if (el.scrollWidth > el.clientWidth + 1 && el.clientWidth > 0 && s.textOverflow !== 'ellipsis' && el.tagName !== 'BODY'
          && !(el.tagName === 'SELECT' || el.tagName === 'INPUT' || el.tagName === 'TEXTAREA')) {
        if (s.overflowX === 'hidden' || s.overflowX === 'clip') found.push(`cut: ${name(e)} ${el.scrollWidth}→${el.clientWidth}`);
        else if (s.overflowX === 'auto' || s.overflowX === 'scroll') found.push(`sideways: ${name(e)} ${el.scrollWidth}→${el.clientWidth}`);
      }
      // Past the window's edges, unless a box between it and the window clips it (a box fixed to the window, such as a dialog, is held only
      // by the window); only the outermost such box is named.
      const r = e.getBoundingClientRect();
      const past = (x: DOMRect) => x.left < -1 || x.right > width + 1 || (fixedUp(e) && (x.top < -1 || x.bottom > height + 1));
      if (past(r) && !held(e) && !(e.parentElement && e.parentElement !== document.body && past(e.parentElement.getBoundingClientRect()) && !held(e.parentElement)))
        found.push(`past the edge: ${name(e)} ${Math.round(r.left)}…${Math.round(r.right)} × ${Math.round(r.top)}…${Math.round(r.bottom)} in ${width} × ${height}`);
    }
    return found;
  });
}

type Visit = { label: string; open: (page: Page) => Promise<void>; close?: (page: Page) => Promise<void> };

async function project(page: Page, tab: string) {
  if (await page.getByTestId('ProjectPage').count() === 0) {
    await page.getByTestId('NavProjects').click();
    await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).click();
  }
  await page.setViewportSize({ width: 1600, height: 900 });
  await page.waitForTimeout(200);
  await page.getByTestId(tab).click();
}

const escape = async (page: Page) => { await page.keyboard.press('Escape'); await page.waitForTimeout(200); };

async function rowMenu(page: Page, item: string) {
  await page.getByTestId('NavProjects').click();
  await page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' }).getByTestId('ProjectRowMore').click();
  await page.getByTestId(item).click();
}

const scenarios: [string, Visit[]][] = [
  ['assistant', [
    { label: 'categorias', open: p => p.getByTestId('NavCategories').click() },
    { label: 'categorias-nueva', open: async p => { await p.getByTestId('NavCategories').click(); await p.getByTestId('AddCategory').click(); await p.getByTestId('AddCategoryDialog').waitFor(); }, close: escape },
    { label: 'proyectos', open: p => p.getByTestId('NavProjects').click() },
    { label: 'duplicar', open: async p => { await rowMenu(p, 'ProjectRowMenuDuplicate'); await p.getByTestId('DuplicateProjectDialog').waitFor(); }, close: escape },
    { label: 'borrar-proyecto', open: async p => { await rowMenu(p, 'ProjectRowMenuDelete'); await p.getByTestId('DeleteProjectDialog').waitFor(); }, close: escape },
    { label: 'modelos', open: p => p.getByTestId('NavModels').click() },
    { label: 'perfiles', open: p => p.getByTestId('NavExports').click() },
    { label: 'perfil-nuevo', open: async p => { await p.getByTestId('NavExports').click(); await p.getByTestId('ExportNewProfile').click(); await p.getByTestId('ExportProfileDialog').waitFor(); }, close: escape },
    { label: 'ajustes', open: p => p.getByTestId('NavSettings').click() },
    { label: 'licencias', open: async p => { await p.getByTestId('NavSettings').click(); await p.getByTestId('OpenLicenses').click(); await p.getByTestId('LicensesDialog').waitFor(); }, close: escape },
    { label: 'incidencias', open: p => p.getByTestId('NavIssues').click() },
    { label: 'informe', open: async p => { await p.getByTestId('NavIssues').click(); await p.getByTestId('DiagnosticsReportGitHub').click(); await p.getByTestId('ReportDialog').waitFor(); }, close: escape },
    { label: 'resumen', open: p => project(p, 'ProjectTabSummary') },
    { label: 'portada', open: async p => { await project(p, 'ProjectTabSummary'); await p.getByTestId('ProjectCover').click(); await p.getByTestId('ProjectCoverDialog').waitFor(); }, close: escape },
    { label: 'fuentes', open: p => project(p, 'ProjectTabSources') },
    { label: 'anadir-fuente', open: async p => { await project(p, 'ProjectTabSources'); await p.getByTestId('AddSource').click(); await p.getByTestId('AddSourceDialog').waitFor(); }, close: escape },
    { label: 'extraccion', open: p => project(p, 'ProjectTabExtraction') },
    { label: 'cobertura', open: async p => { await project(p, 'ProjectTabLibrary'); await p.getByTestId('LibraryViewCoverage').click(); }, close: p => p.getByTestId('LibraryViewClips').click() },
    { label: 'compositor', open: p => project(p, 'ProjectTabComposer') },
    { label: 'ajustes-proyecto', open: p => project(p, 'ProjectTabSettings') },
    { label: 'cambiar-plantilla', open: async p => { await project(p, 'ProjectTabSettings'); await p.getByTestId('ProjectChangeTemplate').click(); await p.getByTestId('ChangeTemplateDialog').waitFor(); }, close: escape },
    { label: 'volver-a-extraer', open: async p => { await project(p, 'ProjectTabLibrary'); await p.getByTestId('ProjectMenu').click(); await p.getByTestId('LibraryMenuReextract').click(); await p.getByTestId('ReextractDialog').waitFor(); }, close: escape },
    { label: 'asistente', open: async p => { await project(p, 'ProjectTabLibrary'); await p.getByTestId('AssistantTab').click(); await p.getByTestId('AssistantPanel').waitFor(); }, close: async p => { await p.keyboard.press('Control+j'); } },
  ]],
  ['sources', [
    { label: 'fuentes-archivo', open: async p => {
      await project(p, 'ProjectTabSources');
      // The file opens once it is prepared.
      const file = p.getByTestId('SourceRow').filter({ hasText: 'Detrás de las cámaras' });
      await expect.poll(async () => { await file.dblclick(); return p.getByTestId('SourceDetail').count(); }, { timeout: 60_000, intervals: [1000] }).toBeGreaterThan(0);
    } },
  ]],
  ['extraction', [
    { label: 'extraccion-antes', open: p => project(p, 'ProjectTabExtraction') },
  ]],
  ['first-start', [
    { label: 'primer-arranque', open: p => p.getByTestId('FirstStart').waitFor() },
    { label: 'elegir-carpeta', open: async p => { await p.getByTestId('FirstStartPick').click(); await p.getByTestId('FolderBrowser').waitFor(); }, close: escape },
    { label: 'primer-arranque-modelos', open: async p => { await p.getByTestId('FirstStartContinue').click(); await p.getByTestId('FirstStartModels').waitFor(); } },
    { label: 'primer-arranque-plantillas', open: async p => { await p.getByTestId('FirstStartModelsContinue').click(); await p.getByTestId('FirstStartTemplates').waitFor(); } },
  ]],
];

for (const language of process.env.NARROW_LANGUAGES?.split(',') ?? ['es', 'en']) {
  for (const [scenario, visits] of scenarios) {
    test(`narrow pages (${language}, ${scenario}): nothing cut at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600`, async ({ page }) => {
      test.setTimeout(600_000);
      const clipper = await startClipper(scenario, language);
      const problems: string[] = [];
      try {
        await page.setViewportSize({ width: 1600, height: 900 });
        page.setDefaultTimeout(15_000);
        await page.goto(clipper.launch);
        await page.waitForTimeout(800);
        for (const visit of visits) {
          await page.setViewportSize({ width: 1600, height: 900 });
          try {
            await visit.open(page);
          } catch (e) {
            problems.push(`${visit.label}: could not open (${String(e).split('\n')[0]})`);
            continue;
          }
          await page.waitForTimeout(500);
          for (const [width, height] of sizes) {
            await page.setViewportSize({ width, height });
            await page.waitForTimeout(350);
            for (const found of await cuts(page)) problems.push(`${visit.label} ${width} × ${height}: ${found}`);
            await shot(page, `v3-${visit.label}-${width}x${height}-${language}`);
          }
          await page.setViewportSize({ width: 1600, height: 900 });
          if (visit.close) await visit.close(page);
        }
      } finally {
        await clipper.stop();
      }
      if (report) appendFileSync(report, [`## ${language} · ${scenario}`, '', ...problems.map(p => '- ' + p), '', ''].join('\n'));
      else expect(problems, problems.join('\n')).toEqual([]);
    });
  }
}
