import { HttpResponse, http } from 'msw';
import { beforeEach, expect, it } from 'vitest';
import { signIn } from '../../../../test/auth';
import { API_BASE_URL } from '../../../../test/fixtures/household';
import { server } from '../../../../test/msw/node';
import { listToPutAwayPage } from './list-stock-items.query';

beforeEach(async () => {
  await signIn();
});

it('lists the items to put away with the suggested pantry named', async () => {
  await expect(listToPutAwayPage(1)).resolves.toMatchObject({
    page: 1,
    rows: [{ name: 'Milk', remaining: '1 l', suggestedPantry: 'Fridge' }],
  });
});

it('returns a network failure as common.unexpected', async () => {
  server.use(
    http.get(`${API_BASE_URL}/v1/stock-items`, () => HttpResponse.error()),
  );
  await expect(listToPutAwayPage(1)).resolves.toEqual({
    error: { code: 'common.unexpected' },
  });
});
