import type { MarketProductHistoryEntry } from '@cooquoi/api-client';
import { expect, it } from 'vitest';
import { toHistoryProducts } from './product-history.view-model';

const entry = (
  over: Partial<MarketProductHistoryEntry['product']>,
  lastPackSize?: { amount: number; unit: 'g' },
): MarketProductHistoryEntry => ({
  product: {
    id: 'p1',
    scope: 'household',
    name: 'Danette',
    ingredientRetired: false,
    ...over,
  },
  lastAddedOn: '2026-01-01',
  count: 1,
  lastPackSize,
});

it('prefers the last pack size and shows the brand', () => {
  const [a, b] = toHistoryProducts([
    entry(
      { brand: 'Danone', packSize: { amount: 100, unit: 'g' } },
      { amount: 125, unit: 'g' },
    ),
    entry({ id: 'p2', packSize: { amount: 1, unit: 'g' } }),
  ]);
  expect(a).toMatchObject({
    name: 'Danette · Danone',
    packSize: { amount: 125, unit: 'g' },
  });
  expect(b.packSize).toEqual({ amount: 1, unit: 'g' });
});
