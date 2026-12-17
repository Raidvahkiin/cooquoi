import 'server-only';
import { resolveProducts } from '@cooquoi/api-client';
import { getLocale } from 'next-intl/server';
import { cache } from 'react';
import { type ApiError, createApiClient, toApiError } from '@/shared/api';
import {
  type ResolvedLineViewModel,
  toResolvedLineViewModel,
} from '../models/resolved-line.view-model';

export type ResolveLinesResult =
  | { lines: ResolvedLineViewModel[] }
  | { error: ApiError };

/** Market Q1 for the typed lines; a read, so no `Idempotency-Key`. No lines means no call. */
export const resolveLines = cache(
  async (lines: string[]): Promise<ResolveLinesResult> => {
    if (lines.length === 0) return { lines: [] };
    try {
      const result = await resolveProducts({
        client: await createApiClient(),
        headers: { 'Accept-Language': await getLocale() },
        body: { lines: lines.map((text) => ({ text })) },
      });
      // `proxy.ts` refreshes tokens beforehand, so a 401 here is an expired session.
      if (result.response?.status === 401) {
        return { error: { code: 'common.unauthorized' } };
      }
      if (result.error) return { error: toApiError(result.error) };
      return { lines: result.data.lines.map(toResolvedLineViewModel) };
    } catch (error) {
      return { error: toApiError(error) };
    }
  },
);
