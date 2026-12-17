import 'server-only';
import { type MarketResolveLine, resolveProducts } from '@cooquoi/api-client';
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

/** Market Q1; a read, so no `Idempotency-Key`. No lines means no call. */
export async function resolveLineInputs(
  lines: MarketResolveLine[],
): Promise<ResolveLinesResult> {
  if (lines.length === 0) return { lines: [] };
  try {
    const result = await resolveProducts({
      client: await createApiClient(),
      headers: { 'Accept-Language': await getLocale() },
      body: { lines },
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
}

/** Market Q1 for the typed lines. */
export const resolveLines = cache((lines: string[]) =>
  resolveLineInputs(lines.map((text) => ({ text }))),
);
