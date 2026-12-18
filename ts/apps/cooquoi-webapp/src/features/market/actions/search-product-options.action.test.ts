import { HttpResponse, http } from 'msw';
import { beforeEach, expect, it, vi } from 'vitest';
import { signIn } from '../../../../test/auth';
import { API_BASE_URL } from '../../../../test/fixtures/household';
import { server } from '../../../../test/msw/node';
import { searchProductOptions } from './search-product-options.action';

vi.mock('next-intl/server', () => ({ getLocale: async () => 'en' }));

beforeEach(async () => {
  await signIn();
});

const products = (items: unknown[]) =>
  http.get(`${API_BASE_URL}/v1/products`, () =>
    HttpResponse.json({
      items,
      page: 1,
      pageSize: 10,
      totalCount: items.length,
    }),
  );

it('returns the matching products', async () => {
  server.use(
    products([
      {
        id: 'p1',
        scope: 'household',
        name: 'Basmati',
        brand: 'Tilda',
        ingredientRetired: false,
      },
    ]),
  );
  await expect(searchProductOptions({ q: 'bas' })).resolves.toEqual({
    ok: true,
    data: [{ id: 'p1', label: 'Basmati · Tilda', kind: 'product' }],
  });
});

it('falls back to ingredients when no product matches', async () => {
  server.use(products([]));
  const result = await searchProductOptions({ q: 'ri' });
  expect(result).toMatchObject({
    ok: true,
    data: [
      { label: 'Salmon', kind: 'ingredient' },
      { label: 'Rice', kind: 'ingredient' },
    ],
  });
});
