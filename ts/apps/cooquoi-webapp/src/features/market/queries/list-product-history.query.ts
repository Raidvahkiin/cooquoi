import 'server-only';
import {
  listProductHistory,
  type MarketProductHistoryEntry,
} from '@cooquoi/api-client';
import { getLocale } from 'next-intl/server';
import { cache } from 'react';
import { type ApiError, createApiClient, toApiError } from '@/shared/api';

export type ProductHistoryResult =
  | { entries: MarketProductHistoryEntry[] }
  | { error: ApiError };

/** Market Q4, first page: the household's products by recency and frequency. */
export const listProductHistoryPage = cache(
  async (): Promise<ProductHistoryResult> => {
    try {
      const result = await listProductHistory({
        client: await createApiClient(),
        headers: { 'Accept-Language': await getLocale() },
      });
      if (result.response?.status === 401) {
        return { error: { code: 'common.unauthorized' } };
      }
      if (result.error) return { error: toApiError(result.error) };
      return { entries: result.data.items };
    } catch (error) {
      return { error: toApiError(error) };
    }
  },
);
