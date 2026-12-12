import { defineConfig } from '@playwright/test';
import base from './playwright.config';

// D231: live checks on a copy of a real project (tests-live), never part of the normal run: npx playwright test -c playwright.live.config.ts
export default defineConfig({ ...base, testDir: './tests-live', reporter: [['list']] });
