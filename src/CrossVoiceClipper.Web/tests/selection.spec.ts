// D299: which selected files stay selected when a folder's data arrives again. Pure code, so no Host or page is needed; the Desktop's
// same rule is checked by `tools/ui-render --m74`.
import { expect, test } from '@playwright/test';
import { stillSelected } from '../src/sources/selection';

const file = (id: string, leftOverFor: string | null = null, excluded = false) => ({ id, leftOverFor, excluded });

test('sources: a copy that now stays leaves the selection, so one of each is always kept (D299)', () => {
  const before = [file('a'), file('b', 'a'), file('c', 'a'), file('d')];
  // «a» stayed for «b» and «c», both ticked; with «a» excluded, or removed, «b» stays for «c».
  const excluded = [file('a', null, true), file('b'), file('c', 'b'), file('d')];
  expect(stillSelected(['b', 'c'], before, excluded, [excluded[1]!, excluded[2]!], true)).toEqual(['c']);
  const removed = [file('b'), file('c', 'b'), file('d')];
  expect(stillSelected(['b', 'c'], before, removed, [removed[0]!, removed[1]!], true)).toEqual(['c']);
  // The same data again changes nothing, not even for a file that stays and was ticked by hand.
  expect(stillSelected(['a', 'b'], before, before, before.slice(0, 3), true)).toEqual(['a', 'b']);
  // With another filter the choice is each file's own; what the filter no longer shows leaves the selection.
  expect(stillSelected(['b', 'c'], before, excluded, excluded, false)).toEqual(['b', 'c']);
  expect(stillSelected(['b', 'c'], before, removed, [removed[1]!], false)).toEqual(['c']);
});
