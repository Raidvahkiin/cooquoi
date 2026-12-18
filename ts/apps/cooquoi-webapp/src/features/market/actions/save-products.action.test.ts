import { HttpResponse, http } from 'msw';
import { beforeEach, describe, expect, it } from 'vitest';
import { signIn } from '../../../../test/auth';
import { API_BASE_URL } from '../../../../test/fixtures/household';
import { server } from '../../../../test/msw/node';
import { saveProducts } from './save-products.action';

const KEY = '0198f0a0-0000-7000-8000-0000000000c0';
const NEW_ID = '0198f0a0-0000-7000-8000-0000000000c1';
const EDIT_ID = '0198f0a0-0000-7000-8000-0000000000c2';

let received: { key: string | null; body: unknown };

function answerWith(status: number, body: Record<string, unknown>) {
  server.use(
    http.post(`${API_BASE_URL}/v1/products\\:save`, async ({ request }) => {
      received = {
        key: request.headers.get('Idempotency-Key'),
        body: await request.json(),
      };
      return HttpResponse.json(body, { status });
    }),
  );
}

beforeEach(async () => {
  await signIn();
});

describe('saveProducts', () => {
  it('sends a new and an edited product in one call with the key, and returns the saved versions', async () => {
    const products = [
      { id: NEW_ID, name: 'Milk', text: 'milk' },
      {
        id: EDIT_ID,
        version: 3,
        name: 'Danette',
        packSize: { amount: 1, unit: 'kg' as const },
      },
    ];
    answerWith(200, {
      products: [
        { id: NEW_ID, version: 1 },
        { id: EDIT_ID, version: 4 },
      ],
    });

    const result = await saveProducts({ key: KEY, products });

    expect(received).toEqual({ key: KEY, body: { products } });
    expect(result).toEqual({
      ok: true,
      data: [
        { id: NEW_ID, version: 1 },
        { id: EDIT_ID, version: 4 },
      ],
    });
  });

  it('rejects an invalid product without calling the API', async () => {
    const result = await saveProducts({
      key: KEY,
      products: [{ id: NEW_ID, name: '' }],
    });
    expect(result).toMatchObject({
      ok: false,
      error: { code: 'common.validation' },
    });
  });

  it.each([
    ['market.packSizeNeedsIngredient', 422],
    ['common.versionMismatch', 412],
  ])('returns the problem code %s', async (code, status) => {
    answerWith(status, { type: 'about:blank', title: 'No', status, code });
    const result = await saveProducts({
      key: KEY,
      products: [{ id: NEW_ID, name: 'Milk' }],
    });
    expect(result).toEqual({ ok: false, error: { code } });
  });
});
