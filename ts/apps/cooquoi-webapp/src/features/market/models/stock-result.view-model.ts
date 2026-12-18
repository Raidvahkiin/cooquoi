import type {
  MarketNotStockedReason,
  MarketStockAdditionResult,
} from '@cooquoi/api-client';
import type { ReviewRow } from './review-rows.view-model';

export type StockResultViewModel = {
  lines: {
    key: string;
    name: string;
    amount?: { amount: number; unit: string };
    notStocked?: MarketNotStockedReason;
  }[];
  /** What the household holds now of each restocked ingredient, per unit. */
  ingredients: { name: string; amounts: { amount: number; unit: string }[] }[];
  /** Items with no pantry yet. */
  toPutAway: number;
};

/** The product ids the stock step sends: known products by id, created ones by their client id; typed text only for known ones. */
export const toStockLines = (rows: ReviewRow[]) =>
  rows.map(({ id, productId, quantity, expiry, text }) => ({
    productId: productId ?? id,
    quantity,
    expiry,
    text: productId ? text : undefined,
  }));

/** Lines named after the review rows (results come in request order) and the returned stock, read directly. */
export function toStockResult(
  { lines, stock }: MarketStockAdditionResult,
  rows: ReviewRow[],
): StockResultViewModel {
  const items = stock.flatMap((state) => state.items);
  const ingredients = new Map<string, Map<string, number>>();
  for (const { ingredientName, remaining } of items) {
    const units = ingredients.get(ingredientName) ?? new Map();
    units.set(
      remaining.unit,
      (units.get(remaining.unit) ?? 0) + remaining.amount,
    );
    ingredients.set(ingredientName, units);
  }
  return {
    lines: lines.map((line, index) => ({
      key: `${line.productId}-${index}`,
      name: rows[index]?.name ?? line.productId,
      amount: line.ingredientLine,
      notStocked: line.notStocked,
    })),
    ingredients: [...ingredients].map(([name, units]) => ({
      name,
      amounts: [...units].map(([unit, amount]) => ({ amount, unit })),
    })),
    toPutAway: items.filter((item) => !item.pantryId).length,
  };
}
