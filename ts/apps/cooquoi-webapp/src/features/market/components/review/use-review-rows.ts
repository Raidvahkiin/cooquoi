'use client';

import type { MarketSavedProduct } from '@cooquoi/api-client';
import { useState } from 'react';
import type { ActionResult } from '@/shared/actions';
import type { ApiError } from '@/shared/api';
import type { ProductOption } from '../../models/product-option.view-model';
import {
  canSaveRows,
  type ReviewRow,
  splitSaveError,
  toSaveProducts,
} from '../../models/review-rows.view-model';
import type { SaveProductsInput } from '../../schemas/save-products.schema';

export type ReviewActions = {
  save: (
    input: SaveProductsInput,
  ) => Promise<ActionResult<MarketSavedProduct[]>>;
  search: (input: { q: string }) => Promise<ActionResult<ProductOption[]>>;
};

/** Review rows and the save step (Market C2); `saved` keeps the saved ids and versions for the stock step. */
export function useReviewRows(
  initial: ReviewRow[],
  save: ReviewActions['save'],
) {
  const [rows, setRows] = useState(initial);
  // A new key with every change: a retry of the same rows replays, other rows are a new request.
  const [key, setKey] = useState(() => crypto.randomUUID());
  const [saved, setSaved] = useState<MarketSavedProduct[]>();
  const [error, setError] = useState<ApiError>();
  const [isPending, setIsPending] = useState(false);

  const change = (next: ReviewRow[]) => {
    setRows(next);
    setKey(crypto.randomUUID());
    setError(undefined);
  };
  const submit = async () => {
    const products = toSaveProducts(rows);
    if (products.length === 0) return setSaved([]);
    setIsPending(true);
    setError(undefined);
    const result = await save({ key, products });
    setIsPending(false);
    if (result.ok) setSaved(result.data);
    else setError(result.error);
  };

  const ids = toSaveProducts(rows).map((p) => p.id);
  return {
    rows,
    saved,
    isPending,
    errors: error && splitSaveError(error, ids),
    isLocked: isPending || saved !== undefined,
    canSave: !isPending && saved === undefined && canSaveRows(rows),
    update: (id: string, edit: (row: ReviewRow) => ReviewRow) =>
      change(rows.map((row) => (row.id === id ? edit(row) : row))),
    remove: (id: string) => change(rows.filter((row) => row.id !== id)),
    submit,
  };
}
