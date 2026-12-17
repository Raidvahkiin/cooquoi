import { HttpResponse, http } from 'msw';
import { beforeEach, expect, it, vi } from 'vitest';
import { signIn } from '../../../../test/auth';
import { API_BASE_URL } from '../../../../test/fixtures/household';
import { server } from '../../../../test/msw/node';
import { listProductHistoryPage } from './list-product-history.query';

vi.mock('next-intl/server', () => ({ getLocale: async () => 'fr' }));

beforeEach(async () => {
  await signIn();
});

it('returns the first page of history entries', async () => {
  const result = await listProductHistoryPage();
  expect(result).toMatchObject({
    entries: [{ product: { name: 'Danette' }, count: 3 }],
  });
});

it('returns a network failure as common.unexpected', async () => {
  server.use(
    http.get(`${API_BASE_URL}/v1/products/history`, () => HttpResponse.error()),
  );
  await expect(listProductHistoryPage()).resolves.toEqual({
    error: { code: 'common.unexpected' },
  });
});
