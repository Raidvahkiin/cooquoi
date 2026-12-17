import type { MarketProductHistoryEntry } from '@cooquoi/api-client';
import { expect, it } from 'vitest';
import { toInputExamples } from './input-examples.view-model';

const entry = (
  name: string,
  lastPackSize?: { amount: number; unit: 'g' },
): MarketProductHistoryEntry => ({
  product: { id: name, scope: 'household', name, ingredientRetired: false },
  lastAddedOn: '2026-01-01',
  count: 1,
  lastPackSize,
});

it('builds up to three lines from the last products and pack sizes', () => {
  const examples = toInputExamples([
    entry('Danette', { amount: 125, unit: 'g' }),
    entry('Riz'),
    entry('Lait'),
    entry('Oeufs'),
  ]);
  expect(examples).toEqual({
    lines: ['Danette 125 g', 'Riz', 'Lait'],
    isGeneric: false,
  });
});

it('is generic when the history is empty', () => {
  expect(toInputExamples([])).toEqual({ lines: [], isGeneric: true });
});
