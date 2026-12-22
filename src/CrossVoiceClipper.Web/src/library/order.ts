// 227 A: the Library's table ordered by a column, the web client's copy of the Engine's Client/LibraryOrdering (the Desktop orders with
// that one). The client orders the clips it already holds, after its filters; a clip's key is worked out once per column and language, and
// keys compare by numbers and plain text, so 70,000 clips are ordered without the table waiting.
// - Clip: its words, without case or accents and without what opens them («¡», «¿», quotes); sounds without words go after the clips with
//   words, by their group's name as the table shows it.
// - Personaje and Categoría: the name; a clip without one, or with a category retired from the template, goes last.
// - Estado: doubtful clips first, together by the reason the table shows under them, in the order of ClipReasons (one with no reason last
//   among them); then the published ones; then the rejected ones.
// What has no value (and the sounds without words, for Clip) stays last in both directions; clips with the same key keep the order they had
// without a column, the Engine's «Más recientes primero».
import { ClipReasons, LibraryColumns, type ClipDto, type LibraryOrderDto } from '../generated/contracts';
import { soundName } from './text';

/** A clip's place: its group first (0 a value, 1 a sound without words, 2 no value), never reversed; then its rank and its text. */
export type OrderKey = { group: number; rank: number; text: string };

export const Unordered: LibraryOrderDto = { column: null, descending: false };

const reasons: string[] = Object.values(ClipReasons);
const columns: string[] = Object.values(LibraryColumns);

/** The project's order as a read carries it; anything this client does not know is «Más recientes primero». */
export function known(order: LibraryOrderDto | null | undefined): LibraryOrderDto {
  return order && order.column !== null && columns.includes(order.column) ? { column: order.column, descending: order.descending } : Unordered;
}

/** The next order after a click on `column`'s header: from A to Z, from Z to A, then «Más recientes primero». */
export function next(now: LibraryOrderDto, column: string): LibraryOrderDto {
  if (now.column !== column) return { column, descending: false };
  return now.descending ? Unordered : { column, descending: true };
}

/** A text as it is ordered: lower case, without accents, and without what opens it before its first letter or digit. */
export function fold(text: string): string {
  return text.toLowerCase().normalize('NFD').replace(/\p{Mn}/gu, '').replace(/^[^\p{L}\p{Nd}]+/u, '');
}

function stateRank(clip: ClipDto): number {
  if (clip.state === 'Published') return 100;
  if (clip.state === 'Rejected') return 200;
  const reason = clip.composed ? ClipReasons.Composed : clip.reasons[0] ?? null;
  const index = reason === null ? -1 : reasons.indexOf(reason);
  return index < 0 ? reasons.length : index;
}

/** The key of `clip` for `column`. */
export function keyOf(clip: ClipDto, column: string): OrderKey {
  switch (column) {
    case LibraryColumns.Clip:
      return clip.text.trim().length > 0 ? { group: 0, rank: 0, text: fold(clip.text) } : { group: 1, rank: 0, text: fold(soundName(clip.soundGroup)) };
    case LibraryColumns.Character:
      return clip.voiceName ? { group: 0, rank: 0, text: fold(clip.voiceName) } : { group: 2, rank: 0, text: '' };
    case LibraryColumns.Category:
      return clip.categoryName ? { group: 0, rank: 0, text: fold(clip.categoryName) } : { group: 2, rank: 0, text: '' };
    default:
      return { group: 0, rank: stateRank(clip), text: '' };
  }
}

/** Two keys in the column's direction; 0 for the same place (the caller keeps their order). */
export function compare(a: OrderKey, b: OrderKey, descending: boolean): number {
  if (a.group !== b.group) return a.group - b.group;
  const by = a.rank !== b.rank ? a.rank - b.rank : a.text < b.text ? -1 : a.text > b.text ? 1 : 0;
  return descending ? -by : by;
}

/** `items` in the order of `keys` (one per item), keeping the order of items with the same key. */
export function sorted<T>(items: T[], keys: OrderKey[], descending: boolean): T[] {
  const at = items.map((_, i) => i);
  at.sort((x, y) => compare(keys[x]!, keys[y]!, descending) || x - y);
  return at.map(i => items[i]!);
}
