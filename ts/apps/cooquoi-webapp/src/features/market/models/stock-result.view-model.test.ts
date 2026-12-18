import { expect, it } from 'vitest';
import type { ReviewRow } from './review-rows.view-model';
import { toStockLines, toStockResult } from './stock-result.view-model';

const rows: ReviewRow[] = [
  { id: 'new1', text: 'milk', name: 'Milk', ingredientId: 'i1' },
  { id: 'r2', text: 'danette', name: 'Danette', productId: 'p2', quantity: 2 },
];

it('sends created products by client id and text only for known ones', () => {
  expect(toStockLines(rows)).toEqual([
    {
      productId: 'new1',
      quantity: undefined,
      expiry: undefined,
      text: undefined,
    },
    { productId: 'p2', quantity: 2, expiry: undefined, text: 'danette' },
  ]);
});

const item = (ingredientName: string, amount: number, pantryId?: string) =>
  ({ ingredientName, remaining: { amount, unit: 'g' }, pantryId }) as never;

it('names the lines, sums the stock per ingredient and counts the items to put away', () => {
  const result = toStockResult(
    {
      id: 'x',
      lines: [
        {
          productId: 'new1',
          ingredientLine: { ingredientId: 'i1', amount: 1, unit: 'l' },
        },
        { productId: 'p2', notStocked: 'noIngredient' },
      ],
      stock: [
        {
          stockVersion: 1,
          items: [item('Milk', 100), item('Milk', 50, 'pan')],
        },
      ],
    },
    rows,
  );
  expect(result.lines.map((l) => [l.name, l.notStocked])).toEqual([
    ['Milk', undefined],
    ['Danette', 'noIngredient'],
  ]);
  expect(result.ingredients).toEqual([
    { name: 'Milk', amounts: [{ amount: 150, unit: 'g' }] },
  ]);
  expect(result.toPutAway).toBe(1);
});
