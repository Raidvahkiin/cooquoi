import { expect, it } from 'vitest';
import { toKnownRow, toSimilarProducts } from './similar-product.view-model';

const [similar] = toSimilarProducts([
  {
    reason: 'sameCategory',
    product: {
      id: 'p2',
      scope: 'household',
      name: 'Flan',
      brand: 'Alsa',
      ingredientId: 'i2',
      ingredientRetired: false,
    },
  },
]);

it('labels a product with its brand and keeps the reason', () => {
  expect(similar).toMatchObject({
    id: 'p2',
    name: 'Flan · Alsa',
    reason: 'sameCategory',
  });
});

it('makes a known review row', () => {
  expect(toKnownRow(similar)).toMatchObject({
    productId: 'p2',
    ingredientId: 'i2',
    name: 'Flan · Alsa',
  });
});
