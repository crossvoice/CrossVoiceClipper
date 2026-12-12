// D231: the Library of a large real project in the browser, never part of the normal run (playwright.live.config.ts). The Host is
// CrossVoiceClipper.Tests --live-perf-host <store> <data> <web root> on a copy of the project (CLIPPER_PERF_STORE, CLIPPER_PERF_DATA,
// CLIPPER_PERF_PROJECT); it times opening the Library and «Aprobar y siguiente», and counts the Library reads each approval causes.
import { expect, test } from '@playwright/test';
import { spawn } from 'node:child_process';
import { mkdirSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { testsExe, webRoot } from '../tests/clipper';

const store = process.env.CLIPPER_PERF_STORE ?? '';
const data = process.env.CLIPPER_PERF_DATA ?? '';
const project = process.env.CLIPPER_PERF_PROJECT ?? 'Futurama';
const evidence = process.env.CLIPPER_PERF_EVIDENCE ?? path.join('..', '..', '.local', 'futurama-perf', 'evidence', 'web');

test('live perf: the Library of a large project, and «Aprobar y siguiente»', async ({ page }) => {
  test.skip(store === '' || data === '', 'CLIPPER_PERF_STORE and CLIPPER_PERF_DATA name the copy');
  test.setTimeout(600_000);
  const child = spawn(testsExe, ['--live-perf-host', store, data, webRoot], { stdio: ['pipe', 'pipe', 'inherit'] });
  try {
    const line = await new Promise<string>((resolve, reject) => {
      let buffer = '';
      child.stdout!.on('data', (chunk: Buffer) => {
        buffer += chunk.toString('utf8');
        const end = buffer.indexOf('\n');
        if (end >= 0) resolve(buffer.slice(0, end));
      });
      child.on('exit', code => reject(new Error('the Host ended with ' + code)));
    });
    const { launch } = JSON.parse(line) as { launch: string };
    const reads: { url: string; ms: number; bytes: number }[] = [];
    page.on('requestfinished', async request => {
      const url = new URL(request.url());
      if (request.method() !== 'GET' || !url.pathname.startsWith('/api/')) return;
      const response = await request.response();
      const timing = request.timing();
      reads.push({ url: url.pathname, ms: timing.responseEnd, bytes: (await response?.body().catch(() => Buffer.alloc(0)))?.length ?? 0 });
    });
    page.on('requestfailed', request => console.log(`failed ${request.method()} ${new URL(request.url()).pathname}: ${request.failure()?.errorText}`));
    await page.goto(launch);
    await page.getByTestId('ProjectRow').filter({ hasText: project }).click();
    let started = Date.now();
    await page.getByTestId('ProjectTabLibrary').click();
    await expect(page.getByTestId('ClipRow').first()).toBeVisible({ timeout: 300_000 });
    const openMs = Date.now() - started;
    await page.getByTestId('LibraryPending').click();
    // A pending clip whose character is known (approving needs one): Bender's.
    const chooseBender = async () => {
      await page.getByTestId('ClipRow').filter({ hasText: 'Bender' }).filter({ hasNotText: 'proposed' }).first().locator('.clip-title').click();
      await expect(page.getByTestId('EditorMain')).toBeEnabled({ timeout: 60_000 });
    };
    await chooseBender();
    await page.waitForTimeout(2000);
    const approvals: { ms: number; libraryReads: number; libraryBytes: number; answerBytes: number }[] = [];
    for (let i = 0; i < 3; i++) {
      const before = await page.getByTestId('ClipDetailTitle').textContent();
      reads.length = 0;
      const answer = page.waitForResponse(response => /\/clips\/[^/]+\/save$/.test(new URL(response.url()).pathname), { timeout: 300_000 });
      started = Date.now();
      await page.getByTestId('EditorMain').click();
      const body = await (await answer).body();
      await expect(page.getByTestId('ClipDetailTitle')).not.toHaveText(before ?? '', { timeout: 300_000 });
      const ms = Date.now() - started;
      // The event and the clients' 400–600 ms refreshes.
      await page.waitForTimeout(3000);
      const library = reads.filter(r => /\/api\/projects\/[^/]+\/clips$/.test(r.url));
      approvals.push({ ms, libraryReads: library.length, libraryBytes: library.reduce((a, r) => a + r.bytes, 0), answerBytes: body.length });
      await chooseBender();
    }
    const other = reads.map(r => r.url.replace(/[0-9a-f-]{36}/g, '{id}'));
    mkdirSync(evidence, { recursive: true });
    writeFileSync(path.join(evidence, 'web-perf.json'), JSON.stringify({ project, openMs, approvals, readsAfterLastApproval: other }, null, 2));
    console.log(JSON.stringify({ openMs, approvals, readsAfterLastApproval: other }));
  } finally {
    child.stdin!.end();
    await new Promise(r => setTimeout(r, 1000));
    if (child.exitCode === null) child.kill();
  }
});
