// M2 (D248): long lists drawn by hand, only around what is in view (a Library of 70,000 clips, a folder of thousands of files). The rows
// not drawn are space of the height they had when last drawn, or of a typical row until they were drawn once; no library.

/** The heights of a list's rows as they were drawn, by row id. */
export class RowHeights {
  private readonly heights = new Map<string, number>();
  /** The first rows' average, kept from then on: a typical height that moved with every drawing would move every row above the view,
   * and the list under the pointer with them. */
  private typical: number | null = null;

  /** Where each row starts, one more for the end; a row never drawn takes the typical height (or <estimate> before any drawing). */
  offsets(ids: readonly { id: string }[], estimate: number): Float64Array {
    const typical = this.typical ?? estimate;
    const result = new Float64Array(ids.length + 1);
    for (let i = 0; i < ids.length; i++) result[i + 1] = result[i]! + (this.heights.get(ids[i]!.id) ?? typical);
    return result;
  }

  /** Keeps the height of each drawn row; true when one changed. */
  measure(rows: Iterable<HTMLElement>, idOf: (row: HTMLElement) => string | undefined): boolean {
    let changed = false;
    let sum = 0;
    let count = 0;
    for (const row of rows) {
      const id = idOf(row);
      if (id === undefined) continue;
      const height = row.getBoundingClientRect().height;
      sum += height;
      count++;
      const before = this.heights.get(id);
      if (before !== undefined && Math.abs(before - height) < 0.5) continue;
      this.heights.set(id, height);
      changed = true;
    }
    if (this.typical === null && count > 0) this.typical = sum / count;
    return changed;
  }
}

/** The first row whose bottom is below <y>, for rows starting at <offsets>. */
export function rowAt(offsets: Float64Array, y: number): number {
  let low = 0;
  let high = offsets.length - 2;
  if (high < 0) return 0;
  while (low < high) {
    const middle = (low + high) >> 1;
    if (offsets[middle + 1]! <= y) low = middle + 1; else high = middle;
  }
  return low;
}

/** The rows to draw for a view from <top> of <height>, with <margin> drawn beyond each edge; last < first when there is none. */
export function drawnRows(offsets: Float64Array, top: number, height: number, margin: number): { first: number; last: number } {
  const count = offsets.length - 1;
  if (count <= 0) return { first: 0, last: -1 };
  return { first: rowAt(offsets, Math.max(0, top - margin)), last: Math.min(count - 1, rowAt(offsets, top + height + margin)) };
}
