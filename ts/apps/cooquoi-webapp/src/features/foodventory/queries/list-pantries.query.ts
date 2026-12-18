import 'server-only';
import { type FoodventoryPantryList, listPantries } from '@cooquoi/api-client';
import { cache } from 'react';
import { type ApiError, createApiClient, toApiError } from '@/shared/api';

export type PantryListResult = FoodventoryPantryList | { error: ApiError };

/** Q1: the pantries and how many items still have none. */
export const getPantryList = cache(async (): Promise<PantryListResult> => {
  try {
    const result = await listPantries({ client: await createApiClient() });
    if (result.response?.status === 401) {
      return { error: { code: 'common.unauthorized' } };
    }
    if (result.error) return { error: toApiError(result.error) };
    return result.data;
  } catch (error) {
    return { error: toApiError(error) };
  }
});
