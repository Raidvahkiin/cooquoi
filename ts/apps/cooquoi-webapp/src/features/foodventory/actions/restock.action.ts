'use server';
import { restock as restockRequest } from '@cooquoi/api-client';
import { defineAction } from '@/shared/actions';
import { createApiClient } from '@/shared/api';
import { restockSchema } from '../schemas/restock.schema';

/** Foodventory S1: the created stock items and the conversions worth defining. */
export const restock = defineAction(restockSchema, async ({ key, lines }) => {
  const { data } = await restockRequest({
    client: await createApiClient(),
    headers: { 'Idempotency-Key': key },
    body: { lines },
    throwOnError: true,
  });
  return data;
});
