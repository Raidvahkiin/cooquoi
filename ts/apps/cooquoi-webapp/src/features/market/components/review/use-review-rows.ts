'use client';

import type {
  MarketSavedProduct,
  MarketStockAdditionResult,
} from '@cooquoi/api-client';
import { useState } from 'react';
import type { ActionResult } from '@/shared/actions';
import type { ProductOption } from '../../models/product-option.view-model';
import {
  canSaveRows,
  type ReviewRow,
  splitSaveError,
  toSaveProducts,
} from '../../models/review-rows.view-model';
import type { AddToStockInput } from '../../schemas/add-to-stock.schema';
import type { SaveProductsInput } from '../../schemas/save-products.schema';
import type { SimilarAction } from '../similar-products/similar-products';
import { useSaveFlow } from './use-save-flow';

export type ReviewActions = {
  save: (
    input: SaveProductsInput,
  ) => Promise<ActionResult<MarketSavedProduct[]>>;
  addToStock: (
    input: AddToStockInput,
  ) => Promise<ActionResult<MarketStockAdditionResult>>;
  search: (input: { q: string }) => Promise<ActionResult<ProductOption[]>>;
  similar: SimilarAction;
};

/** Review rows and, through `useSaveFlow`, the save and stock steps. */
export function useReviewRows(
  { initial, added }: { initial: ReviewRow[]; added?: ReviewRow[] },
  actions: ReviewActions,
) {
  const [rows, setRows] = useState(initial);
  const [seen, setSeen] = useState(added);
  const flow = useSaveFlow(rows, actions);

  // `added` grows over time (add-again taps): append the new rows, keep the edits made to earlier ones.
  if (added && added !== seen) {
    setSeen(added);
    const fresh = added.filter((a) => !seen?.some((r) => r.id === a.id));
    setRows((cur) => [...cur, ...fresh]);
    flow.reset();
  }

  const change = (next: ReviewRow[]) => {
    setRows(next);
    flow.reset();
  };
  const ids = toSaveProducts(rows).map((p) => p.id);
  return {
    ...flow,
    rows,
    errors: flow.error && splitSaveError(flow.error, ids),
    isLocked: flow.isPending || flow.saved !== undefined,
    canSave: !flow.isPending && !flow.isDone && canSaveRows(rows),
    update: (id: string, edit: (row: ReviewRow) => ReviewRow) =>
      change(rows.map((row) => (row.id === id ? edit(row) : row))),
    remove: (id: string) => change(rows.filter((row) => row.id !== id)),
  };
}
