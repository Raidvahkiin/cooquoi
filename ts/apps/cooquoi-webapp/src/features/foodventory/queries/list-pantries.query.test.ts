import { beforeEach, expect, it } from 'vitest';
import { signIn } from '../../../../test/auth';
import { getPantryList } from './list-pantries.query';

beforeEach(async () => {
  await signIn();
});

it('returns the pantries and the to-put-away count', async () => {
  await expect(getPantryList()).resolves.toMatchObject({ toPutAwayCount: 1 });
});
