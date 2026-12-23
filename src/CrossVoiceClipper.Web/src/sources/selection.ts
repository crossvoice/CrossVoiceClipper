// D299: which of a folder's selected files stay selected when its data arrives again. One the filter no longer shows leaves the selection, as in the
// Desktop; and with «Repetidos», so does a copy that was left over and now stays (the one that stayed was removed or excluded): removing the
// selected ones must leave one of each.

type File = { id: string; excluded: boolean; leftOverFor?: string | null };

const over = (files: File[]) => new Set(files.filter(f => !f.excluded && f.leftOverFor).map(f => f.id));

export function stillSelected(ids: string[], before: File[], now: File[], shown: File[], repeats: boolean): string[] {
  const inSight = new Set(shown.map(f => f.id));
  const was = over(before);
  const is = over(now);
  return ids.filter(id => inSight.has(id) && !(repeats && was.has(id) && !is.has(id)));
}
