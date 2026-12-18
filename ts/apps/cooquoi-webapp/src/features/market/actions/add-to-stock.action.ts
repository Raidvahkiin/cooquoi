'use server';
import { addToStock as addToStockRequest } from '@cooquoi/api-client';
import { defineAction } from '@/shared/actions';
import { createApiClient } from '@/shared/api';
import { addToStockSchema } from '../schemas/add-to-stock.schema';

/** Market C1: the line results and the new stock of each restocked ingredient. */
export const addToStock = defineAction(
  addToStockSchema,
  async ({ id, lines }) => {
    const { data } = await addToStockRequest({
      client: await createApiClient(),
      headers: { 'Idempotency-Key': id },
      body: { id, lines },
      throwOnError: true,
    });
    return data;
  },
);
