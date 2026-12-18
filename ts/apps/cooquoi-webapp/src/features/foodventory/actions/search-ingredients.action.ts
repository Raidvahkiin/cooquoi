'use server';
import { searchIngredients } from '@cooquoi/api-client';
import { getLocale } from 'next-intl/server';
import { z } from 'zod';
import { defineAction } from '@/shared/actions';
import { createApiClient } from '@/shared/api';

/** Foodpedia Q1 in the user's locale, as the options of the ingredient picker. */
export const searchIngredientOptions = defineAction(
  z.object({ q: z.string().trim().min(1).max(100) }),
  async ({ q }) => {
    const { data } = await searchIngredients({
      client: await createApiClient(),
      headers: { 'Accept-Language': await getLocale() },
      query: { q, pageSize: 10 },
      throwOnError: true,
    });
    return data.items.map(({ id, name }) => ({ id, label: name }));
  },
);
