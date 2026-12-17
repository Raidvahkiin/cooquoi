import { describe, expect, it } from 'vitest';
import {
  MAX_ADD_LINES,
  parseAddList,
  parseAddSearchParams,
} from './add-list.schema';

describe('parseAddList', () => {
  it('splits on newlines, commas and semicolons and trims', () => {
    expect(parseAddList(' lait ,\n oeufs;riz\r\n')).toEqual([
      'lait',
      'oeufs',
      'riz',
    ]);
  });

  it('drops empty lines', () => {
    expect(parseAddList('\n ,; \n')).toEqual([]);
  });

  it('keeps the first 50 lines', () => {
    const text = Array.from({ length: 60 }, (_, i) => `p${i}`).join('\n');
    const lines = parseAddList(text);
    expect(lines).toHaveLength(MAX_ADD_LINES);
    expect(lines[49]).toBe('p49');
  });
});

describe('parseAddSearchParams', () => {
  it('reads q, the first value if repeated, and defaults to empty', () => {
    expect(parseAddSearchParams({ q: ['a', 'b'] })).toEqual({ text: 'a' });
    expect(parseAddSearchParams({})).toEqual({ text: '' });
  });
});
