import { HttpResponse, http } from 'msw';
import { beforeEach, expect, it, vi } from 'vitest';
import { signIn } from '../../../../test/auth';
import { API_BASE_URL } from '../../../../test/fixtures/household';
import { server } from '../../../../test/msw/node';
import { similarProductsAction } from './similar-products.action';

vi.mock('next-intl/server', () => ({ getLocale: async () => 'en' }));

beforeEach(async () => {
  await signIn();
});

it('returns the similar products', async () => {
  server.use(
    http.get(`${API_BASE_URL}/v1/products/similar`, ({ request }) => {
      expect(new URL(request.url).searchParams.getAll('productIds')).toEqual([
        'a',
        'b',
      ]);
      return HttpResponse.json({
        items: [
          {
            reason: 'oftenTogether',
            product: {
              id: 'p9',
              scope: 'household',
              name: 'Flan',
              ingredientRetired: false,
            },
          },
        ],
        page: 1,
        pageSize: 20,
        totalCount: 1,
      });
    }),
  );
  await expect(
    similarProductsAction({ productIds: ['a', 'b'] }),
  ).resolves.toEqual({
    ok: true,
    data: [{ id: 'p9', name: 'Flan', reason: 'oftenTogether' }],
  });
});

it('fails without throwing on a network error', async () => {
  server.use(
    http.get(`${API_BASE_URL}/v1/products/similar`, () => HttpResponse.error()),
  );
  await expect(
    similarProductsAction({ productIds: ['a'] }),
  ).resolves.toMatchObject({ ok: false });
});
