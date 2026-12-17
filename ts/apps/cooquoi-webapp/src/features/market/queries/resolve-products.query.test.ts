import { HttpResponse, http } from 'msw';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { signIn } from '../../../../test/auth';
import { API_BASE_URL } from '../../../../test/fixtures/household';
import { server } from '../../../../test/msw/node';
import { resolveLines } from './resolve-products.query';

vi.mock('next-intl/server', () => ({ getLocale: async () => 'fr' }));

beforeEach(async () => {
  await signIn();
});

describe('resolveLines', () => {
  it('sends the lines and maps the best candidate, the to-fix and the question lines', async () => {
    const result = await resolveLines(['danette 4', 'milk', 'zzz']);

    expect(result).toEqual({
      lines: [
        {
          text: 'danette 4',
          label: 'Danette ×4 · 125 g',
          toFix: false,
          questions: [],
          quantity: 4,
          best: expect.objectContaining({ productName: 'Danette' }),
        },
        {
          text: 'milk',
          label: 'Milk',
          toFix: false,
          questions: [{ kind: 'packSize' }],
          best: expect.objectContaining({ ingredientName: 'Milk' }),
        },
        { text: 'zzz', label: undefined, toFix: true, questions: [] },
      ],
    });
  });

  it('makes no call without lines', async () => {
    await expect(resolveLines([])).resolves.toEqual({ lines: [] });
  });

  it('returns a problem as an error with its code', async () => {
    server.use(
      http.post(`${API_BASE_URL}/v1/products\\:resolve`, () =>
        HttpResponse.json(
          {
            type: 'about:blank',
            title: 'Gone',
            status: 422,
            code: 'market.ingredientRetired',
          },
          { status: 422 },
        ),
      ),
    );
    await expect(resolveLines(['x'])).resolves.toEqual({
      error: { code: 'market.ingredientRetired' },
    });
  });
});
