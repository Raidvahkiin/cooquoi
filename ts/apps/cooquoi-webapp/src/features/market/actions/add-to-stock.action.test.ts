import { HttpResponse, http } from 'msw';
import { beforeEach, describe, expect, it } from 'vitest';
import { signIn } from '../../../../test/auth';
import { API_BASE_URL } from '../../../../test/fixtures/household';
import { server } from '../../../../test/msw/node';
import { addToStock } from './add-to-stock.action';

const ID = '0198f0a0-0000-7000-8000-0000000000d0';
const PRODUCT = '0198f0a0-0000-7000-8000-0000000000d1';

let received: { key: string | null; body: unknown };

function answerWith(status: number, body: Record<string, unknown>) {
  server.use(
    http.post(
      `${API_BASE_URL}/v1/products\\:add-to-stock`,
      async ({ request }) => {
        received = {
          key: request.headers.get('Idempotency-Key'),
          body: await request.json(),
        };
        return HttpResponse.json(body, { status });
      },
    ),
  );
}

beforeEach(async () => {
  await signIn();
});

describe('addToStock', () => {
  it('sends the lines with the id as key and returns the results and the stock', async () => {
    const lines = [{ productId: PRODUCT, quantity: 2, text: 'danette' }];
    const data = {
      id: ID,
      lines: [
        { productId: PRODUCT, notStocked: 'noIngredient' },
        {
          productId: PRODUCT,
          ingredientLine: { ingredientId: 'i', amount: 250, unit: 'g' },
        },
      ],
      stock: [{ stockVersion: 2, items: [] }],
    };
    answerWith(200, data);

    const result = await addToStock({ id: ID, lines });

    expect(received).toEqual({ key: ID, body: { id: ID, lines } });
    expect(result).toEqual({ ok: true, data });
  });

  it('rejects an empty list without calling the API', async () => {
    const result = await addToStock({ id: ID, lines: [] });
    expect(result).toMatchObject({
      ok: false,
      error: { code: 'common.validation' },
    });
  });

  it.each([
    ['common.notFound', 404],
    ['foodventory.invalidQuantity', 422],
  ])('returns the problem code %s', async (code, status) => {
    answerWith(status, { type: 'about:blank', title: 'No', status, code });
    const result = await addToStock({
      id: ID,
      lines: [{ productId: PRODUCT }],
    });
    expect(result).toEqual({ ok: false, error: { code } });
  });
});
