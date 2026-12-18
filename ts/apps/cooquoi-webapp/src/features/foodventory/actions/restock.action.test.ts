import { HttpResponse, http } from 'msw';
import { beforeEach, describe, expect, it } from 'vitest';
import { signIn } from '../../../../test/auth';
import { API_BASE_URL } from '../../../../test/fixtures/household';
import { server } from '../../../../test/msw/node';
import { restock } from './restock.action';

const KEY = '0198f0a0-0000-7000-8000-0000000000e0';
const ITEM = '0198f0a0-0000-7000-8000-0000000000e1';
const INGREDIENT = '0198f0a0-0000-7000-8000-0000000000e2';
const line = {
  stockItemId: ITEM,
  ingredientId: INGREDIENT,
  amount: 250.5,
  unit: 'g' as const,
  expiry: '2026-12-31',
};

let received: { key: string | null; body: unknown };

function answerWith(status: number, body: Record<string, unknown>) {
  server.use(
    http.post(`${API_BASE_URL}/v1/stock\\:restock`, async ({ request }) => {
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

describe('restock', () => {
  it('sends the lines with the key and returns the items and proposals', async () => {
    const data = { items: [], conversionProposals: [] };
    answerWith(200, data);

    const result = await restock({ key: KEY, lines: [line] });

    expect(received).toEqual({ key: KEY, body: { lines: [line] } });
    expect(result).toEqual({ ok: true, data });
  });

  it.each([
    ['empty list', { key: KEY, lines: [] }],
    ['zero amount', { key: KEY, lines: [{ ...line, amount: 0 }] }],
    ['4 decimals', { key: KEY, lines: [{ ...line, amount: 1.0001 }] }],
    ['unknown unit', { key: KEY, lines: [{ ...line, unit: 'cm' as 'g' }] }],
  ])('rejects %s without calling the API', async (_, input) => {
    expect(await restock(input)).toMatchObject({
      ok: false,
      error: { code: 'common.validation' },
    });
  });

  it('returns the problem code of a retired ingredient', async () => {
    answerWith(422, {
      type: 'about:blank',
      title: 'No',
      status: 422,
      code: 'foodventory.ingredientRetired',
    });
    expect(await restock({ key: KEY, lines: [line] })).toEqual({
      ok: false,
      error: { code: 'foodventory.ingredientRetired' },
    });
  });
});
