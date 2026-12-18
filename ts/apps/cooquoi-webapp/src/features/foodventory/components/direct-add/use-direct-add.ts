'use client';

import type { CommonUnit, FoodventoryRestockResult } from '@cooquoi/api-client';
import { type FormEvent, useMemo, useState } from 'react';
import type { ActionResult } from '@/shared/actions';
import type { ApiError } from '@/shared/api';
import type { RestockInput } from '../../schemas/restock.schema';

type Option = { id: string; label: string };

export type DirectAddActions = {
  restock: (
    input: RestockInput,
  ) => Promise<ActionResult<FoodventoryRestockResult>>;
  searchIngredients: (input: { q: string }) => Promise<ActionResult<Option[]>>;
};

const newIds = () => ({
  key: crypto.randomUUID(),
  stockItemId: crypto.randomUUID(),
});

/** The ingredient picker source: a failed search shows as no result, the user can type again. */
export function useSearchSource(search: DirectAddActions['searchIngredients']) {
  return useMemo(
    () => ({
      search: async (q: string) => {
        const found = await search({ q });
        return found.ok ? found.data : [];
      },
      bootstrap: () => [],
    }),
    [search],
  );
}

function useLine() {
  const [ingredient, setIngredient] = useState<Option | null>(null);
  const [amount, setAmount] = useState<number | null>(null);
  const [unit, setUnit] = useState<CommonUnit>('g');
  const [expiry, setExpiry] = useState<string>();
  const clear = () => {
    setIngredient(null);
    setAmount(null);
    setExpiry(undefined);
  };
  return {
    ingredient,
    setIngredient,
    amount,
    setAmount,
    unit,
    setUnit,
    expiry,
    setExpiry,
    clear,
  };
}

/** The form state of one ingredient line and its restock (S1); the ids are kept on a failure so a retry replays. */
export function useDirectAdd(restock: DirectAddActions['restock']) {
  const { clear, ...line } = useLine();
  const [ids, setIds] = useState(newIds);
  const [result, setResult] = useState<FoodventoryRestockResult>();
  const [error, setError] = useState<ApiError>();
  const [isPending, setIsPending] = useState(false);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (!line.ingredient) return;
    setIsPending(true);
    const done = await restock({
      key: ids.key,
      lines: [
        {
          stockItemId: ids.stockItemId,
          ingredientId: line.ingredient.id,
          amount: line.amount ?? 0, // none: the action's validation error shows
          unit: line.unit,
          expiry: line.expiry,
        },
      ],
    });
    setIsPending(false);
    setError(done.ok ? undefined : done.error);
    if (!done.ok) return;
    setResult(done.data);
    setIds(newIds());
    clear();
  };

  return {
    ...line,
    result,
    error,
    isPending,
    submit,
  };
}
