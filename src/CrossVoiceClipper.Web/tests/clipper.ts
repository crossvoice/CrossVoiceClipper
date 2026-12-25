// Starts a real Clipper Host for one check: CrossVoiceClipper.Tests --web-fixture <scenario> <data> <web root> <language>, on its
// own temporary data folder, and reads the launch line it prints (Technical Architecture §18).
import { spawn, type ChildProcess } from 'node:child_process';
import { mkdtempSync, rmSync, mkdirSync, realpathSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import type { Page } from '@playwright/test';

const here = path.dirname(fileURLToPath(import.meta.url));

export type Scenario = 'first-start' | 'empty' | 'projects' | 'unavailable' | 'ready' | 'no-gpu' | 'templates' | 'sources' | 'voices' | 'extraction' | 'library' | 'exports' | 'reports' | 'below-floor' | 'composer'
  // M1 (D244–D247): an RTX 3070 with 8 GB at Clipper's floor (WebFixture.cs).
  | 'm1-floor-first-start' | 'm1-floor' | 'm1-low-memory-first-start' | 'm1-low-memory' | 'm1-updated'
  // M8: the library's projects with a fake model behind the assistant.
  | 'assistant' | 'assistant-answers'
  // M7.4: a project whose files repeat each other, with the assistant's fake model.
  | 'repeats'
  // M6.2: the assistant with a fake wiki on this PC.
  | 'wiki'
  // D292: the assistant's fake model that reads images; one that does not; one whose image reader is missing.
  | 'images' | 'images-model' | 'images-missing'
  // M9: the assistant's fake model that does what the question says after «>> », over the library's project and the Compositor's.
  | 'itself' | 'itself-composer'
  // D310: one made-up project from «Extraer» to the Compositor, for the README's animation (WebTour.cs).
  | 'tour';
export type Clipper = { launch: string; web: string; key: string; library: string; data: string; process: ChildProcess; stop: () => Promise<void> };

const windows = process.platform === 'win32';
const repo = path.resolve(here, '..', '..', '..');
export const testsExe = process.env.CLIPPER_TESTS_EXE
  ?? path.join(repo, 'tests', 'CrossVoiceClipper.Tests', 'bin', 'Debug', 'net10.0', windows ? 'CrossVoiceClipper.Tests.exe' : 'CrossVoiceClipper.Tests');
export const webRoot = process.env.CLIPPER_WEB_ROOT ?? path.resolve(here, '..', 'dist');
export const evidence = process.env.CLIPPER_EVIDENCE ?? path.join(repo, '.local', 'evidence', 'l2-web');

export async function startClipper(scenario: Scenario, language: string = 'es'): Promise<Clipper> {
  // The real path: a temporary folder can be named in its short 8.3 form (C:\Users\RUNNER~1\… on GitHub's Windows runners), while
  // the Host shows and redacts the long one.
  // CLIPPER_FIXTURE_ROOT puts the check's folders under a neutral folder (the user's guide's screenshots show no path of this PC).
  const base = process.env.CLIPPER_FIXTURE_ROOT ?? tmpdir();
  mkdirSync(base, { recursive: true });
  const data = realpathSync.native(mkdtempSync(path.join(base, 'clipper-web-')));
  const child = spawn(testsExe, ['--web-fixture', scenario, data, webRoot, language], { stdio: ['pipe', 'pipe', 'inherit'] });
  const line = await new Promise<string>((resolve, reject) => {
    let buffer = '';
    // A ceiling, not a wait: here the Host starts in about 2 s, but a busy CI runner once needed more than 30 s (run 49132656663).
    const timer = setTimeout(() => { child.kill(); reject(new Error('the fixture Host did not start')); }, 90_000);
    child.stdout!.on('data', (chunk: Buffer) => {
      buffer += chunk.toString('utf8');
      const end = buffer.indexOf('\n');
      if (end >= 0) { clearTimeout(timer); resolve(buffer.slice(0, end)); }
    });
    child.on('exit', code => { clearTimeout(timer); reject(new Error('the fixture Host ended with ' + code)); });
  });
  const info = JSON.parse(line) as { launch: string; web: string; key: string; library: string };
  const stop = async () => {
    if (child.exitCode === null) {
      child.stdin!.end();
      await Promise.race([new Promise(r => child.once('exit', r)), new Promise(r => setTimeout(r, 8000))]);
      if (child.exitCode === null) child.kill();
    }
    // CLIPPER_KEEP=1 keeps the data folder (its diagnostics) to look at a failure.
    if (process.env.CLIPPER_KEEP === '1') { console.log('kept: ' + data); return; }
    try { rmSync(data, { recursive: true, force: true }); } catch { /* a file still held; the temp folder is left */ }
  };
  return { ...info, data, process: child, stop };
}

/** I1 (229 A, 230 A): chooses a language in the searchable list, as a person does: opens it and clicks the language. */
export async function chooseLanguage(page: Page, testId: string, code: string) {
  await page.getByTestId(testId).click();
  await page.getByTestId(`${testId}-${code}`).click();
}

/** Saves a screen of the check into the evidence folder, by name and language. With CLIPPER_SHOT_SIZE («1920x1200») the window is that
 * size only for the screen and goes back after, so the checks run as always and the user's guide gets whole screens. */
export async function shot(page: Page, name: string) {
  const folder = path.join(evidence, 'screens');
  mkdirSync(folder, { recursive: true });
  const size = /^(\d+)x(\d+)$/.exec(process.env.CLIPPER_SHOT_SIZE ?? '');
  const before = page.viewportSize();
  if (size) {
    await page.setViewportSize({ width: Number(size[1]), height: Number(size[2]) });
    // The guide's screenshots show what a person writes, not the fake model's orders after «>>» (assistant checks).
    await page.evaluate(() => {
      for (const box of Array.from(document.querySelectorAll('[data-testid="AssistantQuestion"]'))) {
        const texts = document.createTreeWalker(box, NodeFilter.SHOW_TEXT);
        for (let n = texts.nextNode(); n; n = texts.nextNode()) n.nodeValue = n.nodeValue!.replace(/\s*>> [\s\S]*$/, '');
      }
    });
    await page.waitForTimeout(400);
  }
  await page.waitForTimeout(150);
  await page.screenshot({ path: path.join(folder, `${name}.png`) });
  if (size && before) {
    await page.setViewportSize(before);
    await page.waitForTimeout(150);
  }
}
