// D254 (183 A): the image chosen for a project's cover: read, framed in a square and written as the PNG the Engine keeps, as the Desktop's
// CoverImaging and CoverFraming do. The limits are Overlay's for a Profile's cover, so an image that works here works there.

export type CoverProblem = 'NotImage' | 'TooLarge' | 'Damaged' | 'Unreadable' | 'DropOne' | 'ClipboardEmpty';

export class CoverError extends Error {
  constructor(public readonly problem: CoverProblem) { super(problem); }
}

const MaxBytes = 16 * 1024 * 1024;
const MaxSourceSide = 8192;
/** The kept cover's largest side, as the Engine asks (CoverPng.MaxSide). */
const MaxSide = 1024;

const starts = (bytes: Uint8Array, with_: number[]) => with_.every((b, i) => bytes[i] === b);

/** The image upright: the browser applies a photo's own orientation. */
export async function readImage(blob: Blob): Promise<ImageBitmap> {
  let head: Uint8Array;
  try { head = new Uint8Array(await blob.slice(0, 8).arrayBuffer()); } catch { throw new CoverError('Unreadable'); }
  if (!starts(head, [137, 80, 78, 71, 13, 10, 26, 10]) && !starts(head, [0xFF, 0xD8, 0xFF])) throw new CoverError('NotImage');
  if (blob.size > MaxBytes) throw new CoverError('TooLarge');
  let image: ImageBitmap;
  try { image = await createImageBitmap(blob); } catch { throw new CoverError('Damaged'); }
  if (image.width > MaxSourceSide || image.height > MaxSourceSide) { image.close(); throw new CoverError('TooLarge'); }
  return image;
}

export type Region = { x: number; y: number; width: number; height: number };

const clamp = (value: number, low: number, high: number) => Math.min(Math.max(value, low), high);

/** The square frame over an image. At zoom 1 the whole image is inside the square and nothing is cut; at «fill» the image fills it, where
 * a new image starts. Positions are pixels of the image. Each change is a new framing. */
export class Framing {
  readonly fill: number;
  readonly maxZoom: number;

  private constructor(readonly width: number, readonly height: number, readonly zoom: number, readonly centerX: number, readonly centerY: number) {
    const large = Math.max(width, height);
    this.fill = large / Math.min(width, height);
    // Up to eight times closer than filling the frame, and never fewer than 32 pixels in it.
    this.maxZoom = Math.max(this.fill, Math.min(this.fill * 8, large / 32));
  }

  static filled(width: number, height: number) { return new Framing(width, height, Math.max(width, height) / Math.min(width, height), width / 2, height / 2); }
  static whole(width: number, height: number) { return new Framing(width, height, 1, width / 2, height / 2); }

  get side() { return Math.max(this.width, this.height) / this.zoom; }

  /** The frame's center moved; along a side the image does not fill, it stays centered. */
  movedTo(x: number, y: number) { return this.at(this.zoom, x, y); }

  /** Another zoom, keeping one point of the image where it is in the frame (the pointer's, or the center). */
  zoomedTo(zoom: number, keep?: { x: number; y: number }) {
    const next = clamp(zoom, 1, this.maxZoom);
    const point = keep ?? { x: this.centerX, y: this.centerY };
    const ratio = this.zoom / next;
    return this.at(next, point.x + (this.centerX - point.x) * ratio, point.y + (this.centerY - point.y) * ratio);
  }

  private at(zoom: number, x: number, y: number) {
    const side = Math.max(this.width, this.height) / zoom;
    return new Framing(this.width, this.height, zoom,
      side >= this.width ? this.width / 2 : clamp(x, side / 2, this.width - side / 2),
      side >= this.height ? this.height / 2 : clamp(y, side / 2, this.height - side / 2));
  }

  /** The pixels kept: what of the image is inside the square. */
  get region(): Region {
    const half = this.side / 2;
    const left = Math.min(Math.round(Math.max(0, this.centerX - half)), this.width - 1);
    const top = Math.min(Math.round(Math.max(0, this.centerY - half)), this.height - 1);
    const right = Math.round(Math.min(this.width, this.centerX + half));
    const bottom = Math.round(Math.min(this.height, this.centerY + half));
    return { x: left, y: top, width: Math.max(1, right - left), height: Math.max(1, bottom - top) };
  }

  /** The image's point under a point of a frame of that size. */
  pointAt(x: number, y: number, frame: number) {
    const pixels = this.side / frame;
    return { x: this.centerX + (x - frame / 2) * pixels, y: this.centerY + (y - frame / 2) * pixels };
  }
}

/** Draws the framed image in a square canvas of «size» CSS pixels. */
export function draw(canvas: HTMLCanvasElement, image: ImageBitmap, framing: Framing, size: number) {
  const scale = window.devicePixelRatio || 1;
  canvas.width = canvas.height = Math.round(size * scale);
  const context = canvas.getContext('2d');
  if (!context) return;
  context.imageSmoothingQuality = 'high';
  const per = canvas.width / framing.side;
  context.drawImage(image, canvas.width / 2 - framing.centerX * per, canvas.height / 2 - framing.centerY * per, framing.width * per, framing.height * per);
}

/** The framed part of the image as a PNG of at most 1024 per side. */
export async function encode(image: ImageBitmap, region: Region): Promise<Blob> {
  const scale = Math.min(1, MaxSide / Math.max(region.width, region.height));
  const width = Math.max(1, Math.round(region.width * scale));
  const height = Math.max(1, Math.round(region.height * scale));
  let source: CanvasImageSource = image;
  let from = region;
  // Halved while it is more than twice as large, so a big photo keeps its detail instead of skipping pixels.
  while (from.width > width * 2 || from.height > height * 2) {
    const half = { x: 0, y: 0, width: Math.max(width, Math.ceil(from.width / 2)), height: Math.max(height, Math.ceil(from.height / 2)) };
    source = paint(source, from, half.width, half.height);
    from = half;
  }
  const canvas = paint(source, from, width, height);
  return new Promise((resolve, reject) => canvas.toBlob(blob => (blob ? resolve(blob) : reject(new CoverError('Damaged'))), 'image/png'));
}

function paint(source: CanvasImageSource, from: Region, width: number, height: number): HTMLCanvasElement {
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  const context = canvas.getContext('2d');
  if (!context) throw new CoverError('Damaged');
  context.imageSmoothingQuality = 'high';
  context.drawImage(source, from.x, from.y, from.width, from.height, 0, 0, width, height);
  return canvas;
}
