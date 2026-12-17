// M1 (174 B): system memory as a PC is sold, as the Desktop's SystemMemorySize. A PC reports less than its modules (a 32 GB PC reads
// about 31 GiB, the catalog's threshold is 30 GiB), so the GiB are rounded up to the next size PCs are sold with. No imports, so the
// web client's checks test it directly.

const Sizes = [8, 12, 16, 24, 32, 48, 64, 96, 128];

/** The whole GB shown: the next of 8, 12, 16, 24, 32, 48, 64, 96 and 128 GiB; below 8 or above 128, the GiB rounded up. */
export function systemMemoryGigabytes(bytes: number): number {
  const gib = bytes / (1024 * 1024 * 1024);
  const whole = Math.max(1, Math.ceil(gib));
  if (gib < Sizes[0]! || gib > Sizes[Sizes.length - 1]!) return whole;
  return Sizes.find(size => size >= gib)!;
}
