'use client';

import type {
  MarketSavedProduct,
  MarketStockAdditionResult,
} from '@cooquoi/api-client';
import { useState } from 'react';
import type { ActionResult } from '@/shared/actions';
import type { ApiError } from '@/shared/api';
import {
  type ReviewRow,
  toSaveProducts,
} from '../../models/review-rows.view-model';
import { toStockLines } from '../../models/stock-result.view-model';
import type { ReviewActions } from './use-review-rows';

type Steps = Pick<ReviewActions, 'save' | 'addToStock'>;

/** The save step (Market C2) then, when the toggle is on, the stock step (C1); `saved` keeps the saved ids and versions. */
export function useSaveFlow(rows: ReviewRow[], { save, addToStock }: Steps) {
  // New keys with every change of the rows: a retry of the same rows replays, other rows are a new request.
  const [keys, setKeys] = useState(() => newKeys());
  const [saved, setSaved] = useState<MarketSavedProduct[]>();
  const [stock, setStock] = useState<MarketStockAdditionResult>();
  // Client state only: on by default, kept while the screen lives.
  const [isStocking, setIsStocking] = useState(true);
  const [error, setError] = useState<ApiError>();
  const [isPending, setIsPending] = useState(false);

  // Once C2 succeeded, a retry runs C1 only (both replay with their ids).
  const submit = async () => {
    setIsPending(true);
    setError(undefined);
    const failed =
      (saved
        ? undefined
        : await run(saveRows({ rows, key: keys.save, save }), setSaved)) ??
      (isStocking
        ? await run(addToStock(stockInput(rows, keys.stock)), setStock)
        : undefined);
    setIsPending(false);
    setError(failed);
  };
  return {
    saved,
    stock,
    error,
    isPending,
    isStocking,
    setIsStocking,
    isDone: saved !== undefined && (!isStocking || stock !== undefined),
    submit,
    reset: () => {
      setKeys(newKeys());
      setError(undefined);
    },
  };
}

const newKeys = () => ({
  save: crypto.randomUUID(),
  stock: crypto.randomUUID(),
});

/** Nothing to create (every product is known): C2 is skipped. */
const saveRows = async ({
  rows,
  key,
  save,
}: {
  rows: ReviewRow[];
  key: string;
  save: Steps['save'];
}): Promise<ActionResult<MarketSavedProduct[]>> => {
  const products = toSaveProducts(rows);
  return products.length === 0
    ? { ok: true, data: [] }
    : save({ key, products });
};

async function run<T>(
  call: Promise<ActionResult<T>>,
  onDone: (data: T) => void,
): Promise<ApiError | undefined> {
  const result = await call;
  if (result.ok) onDone(result.data);
  return result.ok ? undefined : result.error;
}

const stockInput = (rows: ReviewRow[], id: string) => ({
  id,
  lines: toStockLines(rows),
});
