'use server';
import { searchIngredients, searchProducts } from '@cooquoi/api-client';
import { getLocale } from 'next-intl/server';
import { z } from 'zod';
import { defineAction } from '@/shared/actions';
import { createApiClient } from '@/shared/api';
import { toProductOptions } from '../models/product-option.view-model';

const searchSchema = z.object({ q: z.string().trim().min(1).max(100) });

/** Market Q2 for the household's products; when it finds none, Foodpedia ingredients (a new product). */
export const searchProductOptions = defineAction(
  searchSchema,
  async ({ q }) => {
    const options = {
      client: await createApiClient(),
      headers: { 'Accept-Language': await getLocale() },
      query: { q, pageSize: 10 },
      throwOnError: true as const,
    };
    const { data } = await searchProducts(options);
    if (data.items.length > 0) {
      return toProductOptions({ products: data.items });
    }
    const ingredients = await searchIngredients(options);
    return toProductOptions({ ingredients: ingredients.data.items });
  },
);
