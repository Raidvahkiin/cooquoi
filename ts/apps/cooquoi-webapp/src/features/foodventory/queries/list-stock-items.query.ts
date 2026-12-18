import 'server-only';
import { listStockItems } from '@cooquoi/api-client';
import { cache } from 'react';
import { type ApiError, createApiClient, toApiError } from '@/shared/api';
import {
  TO_PUT_AWAY_PAGE_SIZE,
  type ToPutAwayViewModel,
  toToPutAway,
} from '../models/to-put-away.view-model';
import { getPantryList } from './list-pantries.query';

export type ToPutAwayResult = ToPutAwayViewModel | { error: ApiError };

/** Q2 with `pantryId=none`: the items to put away, with their suggested pantry named from Q1. */
export const listToPutAwayPage = cache(
  async (page: number): Promise<ToPutAwayResult> => {
    try {
      const [items, pantries] = await Promise.all([
        listStockItems({
          client: await createApiClient(),
          query: {
            pantryId: 'none',
            page,
            pageSize: TO_PUT_AWAY_PAGE_SIZE,
          },
        }),
        getPantryList(),
      ]);
      if (items.response?.status === 401) {
        return { error: { code: 'common.unauthorized' } };
      }
      if (items.error) return { error: toApiError(items.error) };
      // Names are a hint: without them the rows just show no suggestion.
      return toToPutAway(
        items.data,
        'pantries' in pantries ? pantries.pantries : [],
      );
    } catch (error) {
      return { error: toApiError(error) };
    }
  },
);
