import { describe, expect, it } from 'vitest';
import { z } from 'zod';
import { defineAction } from './define-action';

const schema = z.object({ name: z.string().min(1) });

describe('defineAction', () => {
  it('returns the handler result for a valid input', async () => {
    const action = defineAction(schema, async ({ name }) => name.length);
    await expect(action({ name: 'abc' })).resolves.toEqual({
      ok: true,
      data: 3,
    });
  });

  it('returns field errors without calling the handler for an invalid input', async () => {
    let isCalled = false;
    const action = defineAction(schema, async () => {
      isCalled = true;
    });
    await expect(action({ name: '' })).resolves.toEqual({
      ok: false,
      error: {
        code: 'common.validation',
        fieldErrors: { name: [{ code: 'validation.invalid' }] },
      },
    });
    expect(isCalled).toBe(false);
  });

  it('turns a thrown problem into its error code', async () => {
    const action = defineAction(schema, async () => {
      throw { code: 'market.productNotEditable' };
    });
    await expect(action({ name: 'a' })).resolves.toEqual({
      ok: false,
      error: { code: 'market.productNotEditable' },
    });
  });
});
