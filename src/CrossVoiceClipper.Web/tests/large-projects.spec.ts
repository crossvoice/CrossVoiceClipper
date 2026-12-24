// M2 «Large projects» (D248, D249) in the browser: 176 D (a folder of more than 1,000 files refused), 177 A (a folder of Clipper's
// library refused), a folder of 250 files folded and drawn in part, 178 B (one «Pausar» in the project banner for the sources and the
// extraction), 179 A with B (a row's «⋯», a right click and the bin in Proyectos), deleting a working project from inside it, and the
// Library read since its revision and drawn in part.
import { mkdirSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { expect, test, type Page, type Request } from '@playwright/test';
import { shot, startClipper, type Clipper } from './clipper';

const sep = process.platform === 'win32' ? '\\' : '/';

async function openProject(page: Page, name: string) {
  await page.getByTestId('ProjectRow').filter({ hasText: name }).click();
  await expect(page.getByTestId('ProjectPage')).toBeVisible();
}

async function secondLaunch(clipper: Clipper): Promise<string> {
  clipper.process.stdin!.write('launch\n');
  return new Promise<string>(resolve => clipper.process.stdout!.once('data', (chunk: Buffer) => resolve(chunk.toString('utf8').trim())));
}

/** A folder of <count> files the tests' fake media reads as audio («Pista 001.ogg» …), outside the library. */
function audioFolder(clipper: Clipper, name: string, count: number): string {
  const folder = path.join(clipper.data, name);
  mkdirSync(folder, { recursive: true });
  for (let i = 1; i <= count; i++) writeFileSync(path.join(folder, `Pista ${String(i).padStart(4, '0')}.ogg`), `AUDIO pista${i} 60000`);
  return folder;
}

/** Chooses <folder> in Clipper's folder window. */
async function pickFolder(page: Page, folder: string) {
  const picker = page.getByTestId('SourceFolderPicker');
  await expect(picker.getByTestId('FolderPath')).not.toHaveValue('');
  await picker.getByTestId('FolderPath').fill(folder);
  await picker.getByTestId('FolderPath').press('Enter');
  await expect(picker.getByTestId('FolderPath')).toHaveValue(folder);
  await picker.getByTestId('FolderChoose').click();
  await expect(picker).toHaveCount(0);
}

/** The Library's reads of a page (GET …/clips), with or without «since». */
function libraryReads(page: Page): { whole: string[]; since: string[]; stop: () => void } {
  const whole: string[] = [];
  const since: string[] = [];
  const listen = (request: Request) => {
    const url = new URL(request.url());
    if (request.method() !== 'GET' || !/\/api\/projects\/[^/]+\/clips$/.test(url.pathname)) return;
    (url.searchParams.has('since') ? since : whole).push(request.url());
  };
  page.on('request', listen);
  return { whole, since, stop: () => page.off('request', listen) };
}

const clipIds = (page: Page) => page.getByTestId('ClipRow').evaluateAll(rows => rows.map(r => r.getAttribute('data-clip')));

for (const language of ['es', 'en'] as const) {
  const es = language === 'es';

  test(`large projects (${language}): 176 D and 177 A refuse a folder, and a folder of 250 files opens folded and is drawn in part`, async ({ page }) => {
    const clipper = await startClipper('sources', language);
    try {
      const big = audioFolder(clipper, 'Archivo de audio', 1001);
      const medium = audioFolder(clipper, 'Doscientas cincuenta', 250);
      await page.goto(clipper.launch);
      await openProject(page, es ? 'Vacío' : 'Empty');
      await page.getByTestId('EmptyAddFolder').click();
      await pickFolder(page, big);

      // 176 D: counted, refused in red, with only «Cancelar» and «Elegir otra carpeta…».
      const dialog = page.getByTestId('AddSourceDialog');
      const refused = dialog.getByTestId('FolderRefused');
      await expect(refused).toHaveAttribute('data-problem', 'source.folder_too_large');
      await expect(refused.getByTestId('FolderRefusedTitle')).toHaveText(es ? 'Esta carpeta tiene demasiados archivos' : 'This folder has too many files');
      await expect(refused.getByTestId('FolderRefusedText')).toContainText(es ? 'hasta 1.000 archivos' : 'up to 1,000 files');
      // Numbers as the browser writes them (es-ES groups thousands from five digits: «1001», «70.412»).
      await expect(dialog.getByTestId('FolderCount')).toHaveText(es ? /^1\.?001 archivos de audio y vídeo · [\d.,]+ KB$/ : /^1,001 audio and video files · [\d.,]+ KB$/);
      await expect(dialog.getByTestId('TrackChosen')).toContainText('Archivo de audio');
      await expect(dialog.getByTestId('AddSourceConfirm')).toHaveCount(0);
      await expect(dialog.getByTestId('AddSourceCancel')).toBeVisible();
      await expect(dialog.getByTestId('AddSourceChooseOther')).toHaveText(es ? 'Elegir otra carpeta…' : 'Choose another folder…');
      await shot(page, `176D-folder-too-large-${language}`);

      // 177 A: a project's folder in Clipper's library names the project; no count.
      await dialog.getByTestId('AddSourceChooseOther').click();
      await pickFolder(page, clipper.library + sep + 'Mandalorian');
      await expect(refused).toHaveAttribute('data-problem', 'source.folder_in_library');
      await expect(refused.getByTestId('FolderRefusedTitle')).toHaveText(es ? 'Esta carpeta es de la biblioteca de Clipper' : "This folder is part of Clipper's library");
      await expect(refused.getByTestId('FolderRefusedText')).toHaveText(es
        ? 'Guarda los clips del proyecto «Mandalorian». Si la añades, Clipper trataría cada clip como un episodio nuevo. Elige la carpeta con los vídeos o audios originales.'
        : 'It holds the clips of the project «Mandalorian». If you added it, Clipper would treat every clip as a new episode. Choose the folder with the original videos or audio.');
      await expect(dialog.getByTestId('FolderCount')).toHaveCount(0);
      await expect(dialog.getByTestId('AddSourceConfirm')).toHaveCount(0);
      await shot(page, `177A-folder-in-library-${language}`);
      // The library's own folder names no project. «Cambiar» opens the folder window too.
      await dialog.getByTestId('TrackChange').click();
      await pickFolder(page, clipper.library);
      await expect(refused).toHaveAttribute('data-problem', 'source.folder_in_library');
      await expect(refused.getByTestId('FolderRefusedText')).toHaveText(es
        ? 'Guarda clips de Clipper. Si la añades, Clipper trataría cada clip como un episodio nuevo. Elige la carpeta con los vídeos o audios originales.'
        : "It holds Clipper's clips. If you added it, Clipper would treat every clip as a new episode. Choose the folder with the original videos or audio.");

      // A folder within the limit is added as before; with more than 200 files it opens folded.
      await dialog.getByTestId('AddSourceChooseOther').click();
      await pickFolder(page, medium);
      await expect(dialog).toHaveCount(0);
      const folder = page.getByTestId('SourceRow').filter({ hasText: 'Doscientas cincuenta' });
      await expect(folder).toHaveCount(1);
      await expect(folder.getByTestId('SourceToggle')).toHaveAttribute('aria-expanded', 'false');
      await expect(page.getByTestId('SourceFileRow')).toHaveCount(0);

      // Unfolded, only the files around the view are drawn; the filter, select-all and Shift+click count them all.
      await folder.getByTestId('SourceToggle').click();
      const rows = page.getByTestId('SourceFileRow');
      await expect(rows.first()).toBeVisible();
      const drawn = await rows.count();
      expect(drawn).toBeGreaterThan(5);
      expect(drawn).toBeLessThan(120);
      await expect(page.getByTestId('SourceFilterAll')).toHaveText(es ? 'Todos 250' : 'All 250');
      await rows.first().getByTestId('SourceItemSelect').click();
      await expect(page.getByTestId('SourceSelectedCount')).toContainText(es ? '1 seleccionado' : '1 selected');
      const scroll = page.getByTestId('SourcesScroll');
      await scroll.evaluate(e => { e.scrollTop = e.scrollHeight; });
      const lastRow = page.locator('[data-testid="SourceFileRow"][data-name="Pista 0250.ogg"]');
      await expect(lastRow).toBeVisible();
      await expect(page.locator('[data-testid="SourceFileRow"][data-name="Pista 0001.ogg"]')).toHaveCount(0);
      await lastRow.getByTestId('SourceItemSelect').click({ modifiers: ['Shift'] });
      await expect(page.getByTestId('SourceSelectedCount')).toContainText(es ? '250 seleccionados' : '250 selected');
      await shot(page, `M2-folder-drawn-in-part-${language}`);
      await page.getByTestId('SourceSelectAll').click();
      await expect(page.getByTestId('SourceSelectedCount')).toHaveCount(0);
      await page.getByTestId('SourceSelectAll').click();
      await expect(page.getByTestId('SourceSelectedCount')).toContainText(es ? '250 seleccionados' : '250 selected');
      await expect(page.getByTestId('GlobalBanner')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`large projects (${language}): 178 B pauses and resumes the project's work from the banner, on every tab`, async ({ page }) => {
    const clipper = await startClipper('sources', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page, 'Mandalorian');
      // The files wait for their preparation (no audio models in this scenario): «● Preparando N de M» and «Pausar» in «Renombrar»'s place.
      const pill = page.getByTestId('WorkPill');
      await expect(pill).toHaveText(es ? /^● Preparando 0 de \d+$/ : /^● Preparing 0 of \d+$/, { timeout: 20_000 });
      await expect(page.getByTestId('RenameProject')).toHaveCount(0);
      const pause = page.getByTestId('PauseWork');
      await expect(pause).toHaveText(es ? 'Pausar' : 'Pause');
      await expect(pause).toHaveAttribute('title', es ? 'Pausa la preparación de las fuentes y la extracción' : "Pauses the sources' preparation and the extraction");
      await shot(page, `178B-working-${language}`);

      await pause.click();
      await expect(pill).toHaveText(es ? /^● En pausa · 0 de \d+$/ : /^● Paused · 0 of \d+$/);
      await expect(pill).toHaveClass(/warn/);
      const resume = page.getByTestId('ResumeWork');
      await expect(resume).toHaveText(es ? 'Reanudar' : 'Resume');
      await expect(resume).toHaveClass(/primary/);
      await expect(page.getByTestId('PauseWork')).toHaveCount(0);
      // The folder not prepared says so in amber.
      const season = page.getByTestId('SourceRow').filter({ hasText: 'Temporada 1' });
      await expect(season.getByTestId('SourceFolderPaused')).toHaveText(es ? 'En pausa · 0 de 3' : 'Paused · 0 of 3');
      // A file added while paused is not copied: «En pausa».
      await page.getByTestId('AddSource').click();
      await page.getByTestId('AddFiles').click();
      const picker = page.getByTestId('SourceFilePicker');
      await expect(picker.getByTestId('FolderPath')).not.toHaveValue('');
      await picker.getByTestId('FolderPath').fill(path.join(clipper.data, 'media'));
      await picker.getByTestId('FolderPath').press('Enter');
      await picker.getByTestId('FolderEntry').filter({ hasText: 'Entrevista.mp4' }).dblclick();
      await expect(page.getByTestId('AddSourceDialog')).toHaveCount(0);
      const interview = page.getByTestId('SourceRow').filter({ hasText: 'Entrevista' });
      await expect(interview.getByTestId('SourceState')).toHaveAttribute('data-paused', 'true');
      await expect(interview.getByTestId('SourceItemPaused')).toHaveText(es ? 'En pausa' : 'Paused');
      await shot(page, `178B-paused-${language}`);
      // On every tab of the project.
      await page.getByTestId('ProjectTabVoices').click();
      await expect(pill).toHaveText(es ? /^● En pausa · 0 de \d+$/ : /^● Paused · 0 of \d+$/);
      await page.getByTestId('ProjectTabSummary').click();
      await expect(page.getByTestId('ResumeWork')).toBeVisible();

      // «Reanudar»: the work goes on; the file added is copied.
      await page.getByTestId('ResumeWork').click();
      await expect(pill).toHaveText(es ? /^● Preparando 0 de \d+$/ : /^● Preparing 0 of \d+$/);
      await page.getByTestId('ProjectTabSources').click();
      await expect(interview.getByTestId('SourceState')).toHaveAttribute('data-state', 'Ready', { timeout: 20_000 });
      await expect(interview.getByTestId('SourceState')).not.toHaveAttribute('data-paused', 'true');
      await expect(season.getByTestId('SourceFolderPaused')).toHaveCount(0);
      await expect(page.getByTestId('GlobalBanner')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`large projects (${language}): 178 B while extracting, «Pausar» holds the extraction and the sources together`, async ({ page }) => {
    const clipper = await startClipper('extraction', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page, 'Mandalorian');
      // Prepared and nothing extracting: no pill, «Renombrar» as before.
      await expect(page.getByTestId('RenameProject')).toBeVisible();
      await expect(page.getByTestId('WorkPill')).toHaveCount(0);
      await page.getByTestId('ProjectTabExtraction').click();
      await page.getByTestId('StartExtraction').click();
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');
      const pauses = page.waitForRequest(request => request.method() === 'POST' && /\/work\/pause$/.test(new URL(request.url()).pathname));
      await page.getByTestId('PauseExtraction').click();
      await pauses;
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● En pausa · 0 de 3' : '● Paused · 0 of 3');
      await expect(page.getByTestId('WorkPill')).toHaveCount(0);
      const resumes = page.waitForRequest(request => request.method() === 'POST' && /\/work\/resume$/.test(new URL(request.url()).pathname));
      await page.getByTestId('ResumeExtraction').click();
      await resumes;
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');
    } finally {
      await clipper.stop();
    }
  });

  test(`large projects (${language}): 179 a row's «⋯», a right click and the bin in Proyectos`, async ({ page }) => {
    const clipper = await startClipper('projects', language);
    try {
      await page.goto(clipper.launch);
      await expect(page.getByTestId('ProjectRow')).toHaveCount(3);
      const tarkov = page.getByTestId('ProjectRow').filter({ hasText: 'Escape from Tarkov' });
      const sowell = page.getByTestId('ProjectRow').filter({ hasText: 'Thomas Sowell' });

      // The hovered row shows its bin; the others do not.
      await tarkov.hover();
      await expect(tarkov.getByTestId('ProjectRowDelete')).toBeVisible();
      await expect(sowell.getByTestId('ProjectRowDelete')).toBeHidden();

      // 179 A: «⋯» opens the menu without opening the project.
      const more = tarkov.getByTestId('ProjectRowMore');
      await expect(more).toHaveAttribute('title', es ? 'Más acciones' : 'More actions');
      await more.click();
      const menu = page.getByTestId('ProjectRowMenu');
      await expect(menu).toBeVisible();
      await expect(page.getByTestId('ProjectsPage')).toBeVisible();
      await expect(page.getByTestId('ProjectPage')).toHaveCount(0);
      await expect(menu.getByTestId('ProjectRowMenuOpen')).toContainText(es ? 'Abrir' : 'Open');
      await expect(menu.getByTestId('ProjectRowMenuRename')).toContainText(es ? 'Renombrar' : 'Rename');
      await expect(menu.getByTestId('ProjectRowMenuRename')).toContainText('F2');
      await expect(menu.getByTestId('ProjectRowMenuDuplicate')).toContainText(es ? 'Duplicar…' : 'Duplicate…');
      await expect(menu.getByTestId('ProjectRowMenuOpenFolder')).toContainText(sep === '/'
        ? (es ? 'Abrir en el gestor de archivos' : 'Open in the file manager')
        : (es ? 'Abrir carpeta en el Explorador' : 'Open folder in Explorer'));
      await expect(menu.getByTestId('ProjectRowMenuDelete')).toContainText(es ? 'Eliminar proyecto…' : 'Delete project…');
      await expect(menu.locator('.menu-sep')).toHaveCount(1);
      await shot(page, `179A-row-menu-${language}`);
      // «⋯» again closes it; Escape too.
      await more.click();
      await expect(menu).toHaveCount(0);
      await more.click();
      await expect(menu).toBeVisible();
      await page.keyboard.press('Escape');
      await expect(menu).toHaveCount(0);

      // «Renombrar» from the menu.
      await more.click();
      await menu.getByTestId('ProjectRowMenuRename').click();
      await expect(page.getByTestId('ProjectNameBox')).toHaveValue('Escape from Tarkov');
      await page.keyboard.press('Escape');
      await expect(page.getByTestId('ProjectNameDialog')).toHaveCount(0);

      // 179 B: a right click shows the same menu at the pointer; «Eliminar proyecto…» asks with the usual confirmation.
      const box = (await sowell.boundingBox())!;
      await sowell.click({ button: 'right', position: { x: 300, y: box.height / 2 } });
      await expect(menu).toBeVisible();
      await expect(page.getByTestId('ProjectPage')).toHaveCount(0);
      const at = (await menu.boundingBox())!;
      expect(Math.abs(at.x - (box.x + 300))).toBeLessThan(4);
      await shot(page, `179B-right-click-${language}`);
      await menu.getByTestId('ProjectRowMenuDelete').click();
      const remove = page.getByTestId('DeleteProjectDialog');
      await expect(remove).toContainText('Thomas Sowell');
      await expect(remove.getByTestId('DeleteConfirm')).toBeEnabled();
      await remove.getByTestId('DeleteConfirm').click();
      await expect(remove).toHaveCount(0);
      await expect(page.getByTestId('ProjectRow')).toHaveCount(2);

      // The bin of the row focused with the keyboard asks the same; «Cancelar» keeps the project.
      await tarkov.focus();
      await page.mouse.move(5, 5);
      await expect(tarkov.getByTestId('ProjectRowDelete')).toBeVisible();
      await tarkov.getByTestId('ProjectRowDelete').click();
      await expect(remove).toContainText('Escape from Tarkov');
      await remove.getByTestId('DeleteCancel').click();
      await expect(page.getByTestId('ProjectRow')).toHaveCount(2);

      // «Abrir» opens the project.
      await more.click();
      await menu.getByTestId('ProjectRowMenuOpen').click();
      await expect(page.getByTestId('ProjectTitle')).toHaveText('Escape from Tarkov');
      await expect(page.getByTestId('GlobalBanner')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`large projects (${language}): «Eliminar proyecto…» from inside a project that is extracting goes to Proyectos without error notices`, async ({ page }) => {
    const clipper = await startClipper('extraction', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page, 'Mandalorian');
      await page.getByTestId('ProjectTabExtraction').click();
      await page.getByTestId('StartExtraction').click();
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');
      await page.getByTestId('ProjectTabLibrary').click();
      await page.getByTestId('ProjectMenu').click();
      await page.getByTestId('ProjectMenuDelete').click();
      const remove = page.getByTestId('DeleteProjectDialog');
      await expect(remove.getByTestId('DeleteConfirm')).toBeEnabled();
      await remove.getByTestId('DeleteConfirm').click();
      await expect(page.getByTestId('ProjectsPage')).toBeVisible({ timeout: 30_000 });
      await expect(page.getByTestId('ProjectRow').filter({ hasText: 'Mandalorian' })).toHaveCount(0);
      await expect(page.getByTestId('ProjectRow')).toHaveCount(1);
      // What the page's last calls answered about the deleted project is not said.
      await page.waitForTimeout(3000);
      await expect(page.getByTestId('GlobalBanner')).toHaveCount(0);
      await expect(page.getByTestId('ProjectsPage')).toBeVisible();
    } finally {
      await clipper.stop();
    }
  });

  test(`large projects (${language}): a change made in another tab arrives as a read since the shown revision`, async ({ page, context }) => {
    const clipper = await startClipper('library', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page, 'Mandalorian');
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(7);
      const other = await context.newPage();
      await other.goto(await secondLaunch(clipper));
      await openProject(other, 'Mandalorian');
      await other.getByTestId('ProjectTabLibrary').click();
      await expect(other.getByTestId('ClipRow')).toHaveCount(7);
      // Whatever the tab read while it opened is done.
      await page.waitForTimeout(1500);
      const reads = libraryReads(page);
      const answers: { partial: boolean; clips: number }[] = [];
      page.on('response', async response => {
        if (!new URL(response.url()).searchParams.has('since')) return;
        try { const body = await response.json() as { partial: boolean; clips: unknown[] }; answers.push({ partial: body.partial, clips: body.clips.length }); } catch { /* gone */ }
      });

      // The other tab rejects a clip: this one reads only what changed since what it shows.
      const target = other.getByTestId('ClipRow').filter({ hasText: 'Thanks again' }).first();
      await target.locator('.clip-title').click();
      await other.getByTestId('EditorReject').click();
      await expect(page.getByTestId('LibraryRejected')).toHaveText(es ? 'Rechazados 2' : 'Rejected 2');
      await expect(page.getByTestId('ClipRow')).toHaveCount(6);
      await page.waitForTimeout(1500);
      reads.stop();
      expect(reads.since.length).toBeGreaterThan(0);
      expect(reads.whole).toEqual([]);
      expect(answers.some(a => a.partial && a.clips < 7)).toBe(true);
      // The merged rows are the other tab's, in the same order.
      expect(await clipIds(page)).toEqual(await clipIds(other));
      await expect(page.getByTestId('GlobalBanner')).toHaveCount(0);
    } finally {
      await clipper.stop();
    }
  });

  test(`large projects (${language}): clips extracted while the Library shows arrive as reads since its revision, in the order of a whole read`, async ({ page }) => {
    const clipper = await startClipper('extraction', language);
    try {
      await page.goto(clipper.launch);
      await openProject(page, 'Mandalorian');
      await page.getByTestId('ProjectTabExtraction').click();
      await page.getByTestId('StartExtraction').click();
      await expect(page.getByTestId('ExtractionPill')).toHaveText(es ? '● Extrayendo 1 de 3' : '● Extracting 1 of 3');
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('LibraryEmpty')).toBeVisible();
      // The reads the project's opening asked for are done (its own events read the whole Library once).
      await page.waitForTimeout(1500);
      const reads = libraryReads(page);
      clipper.process.stdin!.write('release\n');
      await expect.poll(async () => (await clipIds(page)).length, { timeout: 30_000 }).toBeGreaterThan(3);
      // The last file's clips arrive too (the third fails its classification in this scenario).
      await page.waitForTimeout(3000);
      reads.stop();
      expect(reads.since.length).toBeGreaterThan(0);
      expect(reads.whole).toEqual([]);
      const merged = await clipIds(page);
      await page.reload();
      await page.getByTestId('ProjectTabLibrary').click();
      await expect(page.getByTestId('ClipRow')).toHaveCount(merged.length);
      expect(await clipIds(page)).toEqual(merged);
    } finally {
      await clipper.stop();
    }
  });

  test(`large projects (${language}): a Library of 21,000 clips draws only the rows in view and keeps the chosen one in sight`, async ({ page }) => {
    const clipper = await startClipper('library', language);
    try {
      // The Host's Library, each clip repeated as 3,000 published ones; their masters are silence.
      const copies = 3000;
      let total = 0;
      await page.route(url => /\/api\/projects\/[^/]+\/clips$/.test(url.pathname), async route => {
        const response = await route.fetch();
        const library = await response.json() as { clips: { id: string; state: string; text: string }[]; total: number; published: number; pending: number; rejected: number };
        const clips = [];
        for (let k = 0; k < copies; k++) for (const clip of library.clips) clips.push({ ...clip, id: `${clip.id}~${k}`, state: 'Published', text: `${clip.text} ${k}` });
        total = clips.length;
        await route.fulfill({ response, json: { ...library, clips, total, published: total, pending: 0, rejected: 0, partial: false } });
      });
      await page.route(url => /\/api\/projects\/[^/]+\/clips\/[^/]+\/audio$/.test(url.pathname), route => route.fulfill({ status: 200, body: Buffer.alloc(0) }));
      await page.goto(clipper.launch);
      await openProject(page, 'Mandalorian');
      await page.getByTestId('ProjectTabLibrary').click();
      const list = page.getByTestId('LibraryClips');
      // How many rows to expect is known once the route has answered.
      await expect.poll(() => total, { timeout: 30_000 }).toBeGreaterThan(0);
      await expect(list).toHaveAttribute('data-rows', String(total), { timeout: 30_000 });
      const drawn = await page.getByTestId('ClipRow').count();
      expect(drawn).toBeGreaterThan(5);
      expect(drawn).toBeLessThan(100);
      // Down chooses the next clips, each kept in view.
      await list.focus();
      for (let i = 0; i < 40; i++) await page.keyboard.press('ArrowDown');
      const chosen = page.locator('[data-testid="ClipRow"][aria-selected="true"]');
      await expect(chosen).toBeInViewport();
      // The end of the list is drawn when it is scrolled to.
      await list.evaluate(e => { e.scrollTop = e.scrollHeight; });
      await expect(page.getByTestId('ClipRow').last()).toBeInViewport();
      expect(await page.getByTestId('ClipRow').count()).toBeLessThan(100);
      const last = await page.getByTestId('ClipRow').last().getAttribute('data-clip');
      expect(last).toMatch(/~2999$/);
      // Up from far away brings the chosen clip back into view.
      await list.focus();
      await page.keyboard.press('ArrowUp');
      await expect(chosen).toBeInViewport();
      await shot(page, `M2-library-21000-${language}`);
    } finally {
      await clipper.stop();
    }
  });
}
