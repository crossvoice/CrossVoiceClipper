// M1 (174 B): the web client's system memory sizes, as the Desktop's SystemMemorySize (checked by the tests' «models: system memory reads
// as PCs are sold»): the GiB a PC reports rounded up to the size PCs are sold with. Pure code, so no Host or page is needed.
import { expect, test } from '@playwright/test';
import { systemMemoryGigabytes } from '../src/memory';

const gib = 1024 * 1024 * 1024;

test('memory: system memory reads as PCs are sold, in GB (M1, 174 B)', () => {
  const cases: [number, number][] = [
    [30, 32], [31, 32], [15.9, 16], [16, 16], [7.8, 8], [11.9, 12], [23.5, 24], [32.5, 48], [63.8, 64], [95.5, 96], [127.9, 128],
    [5.9, 6], [0.2, 1], [191.5, 192],
  ];
  for (const [reported, sold] of cases) expect(systemMemoryGigabytes(Math.floor(reported * gib)), `${reported} GiB`).toBe(sold);
});
