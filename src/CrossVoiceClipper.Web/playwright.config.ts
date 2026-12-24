import { defineConfig } from '@playwright/test';
import path from 'node:path';

// L2: the web client's checks, against a real Host with the tests' fakes (CrossVoiceClipper.Tests --web-fixture), on Windows and
// on the Kubuntu PC (D142). CLIPPER_BROWSER picks the browser (firefox, as CrossVoice Overlay's web tools, or chromium); CLIPPER_EVIDENCE
// is where the screens and results go.
const evidence = process.env.CLIPPER_EVIDENCE ?? path.join('..', '..', '.local', 'evidence', 'l2-web');
// GitHub's machines: a check that fails is written on the run's page, and a write to their disks can take several seconds.
const github = process.env.GITHUB_ACTIONS === 'true';
export default defineConfig({
  testDir: './tests',
  fullyParallel: false,
  workers: 1,
  retries: 0,
  timeout: github ? 300_000 : 150_000,
  expect: { timeout: github ? 20_000 : 5_000 },
  outputDir: path.join(evidence, 'browser-artifacts'),
  reporter: [['list'], ['json', { outputFile: path.join(evidence, 'results.json') }], ...(github ? [['github'] as const] : [])],
  use: {
    browserName: (process.env.CLIPPER_BROWSER as 'firefox' | 'chromium' | undefined) ?? 'firefox',
    viewport: { width: 1600, height: 900 },
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    reducedMotion: 'reduce',
    // The checks play their audio (▶): silent, so nothing comes out of the PC's speakers while they run.
    launchOptions: { args: ['--mute-audio'], firefoxUserPrefs: { 'media.volume_scale': '0.0' } },
  },
});
