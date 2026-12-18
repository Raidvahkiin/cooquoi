'use server';
import { saveProducts as saveProductsRequest } from '@cooquoi/api-client';
import { defineAction } from '@/shared/actions';
import { createApiClient } from '@/shared/api';
import { saveProductsSchema } from '../schemas/save-products.schema';

/** Market C2: the saved product ids and versions, in request order. */
export const saveProducts = defineAction(
  saveProductsSchema,
  async ({ key, products }) => {
    const { data } = await saveProductsRequest({
      client: await createApiClient(),
      headers: { 'Idempotency-Key': key },
      body: { products },
      throwOnError: true,
    });
    return data.products;
  },
);
