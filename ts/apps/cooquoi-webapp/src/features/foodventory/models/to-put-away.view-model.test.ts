import { expect, it } from 'vitest';
import { toToPutAway } from './to-put-away.view-model';

const item = (over: object) =>
  ({
    id: 'i1',
    ingredientName: 'Milk',
    remaining: { amount: 2, unit: 'l' },
    ...over,
  }) as never;

it('names the suggested pantry and the missing expiry', () => {
  const vm = toToPutAway(
    {
      items: [
        item({ suggestedPantryId: 'p1', expiry: { date: '2026-12-30' } }),
        item({ id: 'i2' }),
      ],
      page: 1,
      pageSize: 20,
      totalCount: 41,
    },
    [{ id: 'p1', name: 'Fridge', itemCount: 0, version: 1 }],
  );
  expect(vm.totalPages).toBe(3);
  expect(vm.rows[0]).toMatchObject({
    remaining: '2 l',
    expiry: '2026-12-30',
    suggestedPantry: 'Fridge',
  });
  expect(vm.rows[1]).toMatchObject({
    expiry: undefined,
    suggestedPantry: undefined,
  });
});
