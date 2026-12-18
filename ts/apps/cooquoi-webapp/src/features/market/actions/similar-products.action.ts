'use server';
import { similarProducts } from '@cooquoi/api-client';
import { getLocale } from 'next-intl/server';
import { z } from 'zod';
import { defineAction } from '@/shared/actions';
import { createApiClient } from '@/shared/api';
import { toSimilarProducts } from '../models/similar-product.view-model';

const schema = z.object({ productIds: z.array(z.string()).min(1).max(20) });

/** Market Q5: products similar to the ones just handled. */
export const similarProductsAction = defineAction(
  schema,
  async ({ productIds }) => {
    const { data } = await similarProducts({
      client: await createApiClient(),
      headers: { 'Accept-Language': await getLocale() },
      query: { productIds },
      throwOnError: true as const,
    });
    return toSimilarProducts(data.items);
  },
);
