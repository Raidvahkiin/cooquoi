import type {
  FoodventoryPantrySummary,
  FoodventoryStockItemView,
} from '@cooquoi/api-client';

export const TO_PUT_AWAY_PAGE_SIZE = 20;

export type ToPutAwayViewModel = {
  page: number;
  totalPages: number;
  rows: {
    id: string;
    name: string;
    remaining: string;
    /** ISO date, absent when the expiry is missing. */
    expiry?: string;
    suggestedPantry?: string;
  }[];
};

type Page = {
  items: FoodventoryStockItemView[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export function toToPutAway(
  { items, page, pageSize, totalCount }: Page,
  pantries: FoodventoryPantrySummary[],
): ToPutAwayViewModel {
  return {
    page,
    totalPages: Math.max(1, Math.ceil(totalCount / pageSize)),
    rows: items.map((item) => ({
      id: item.id,
      name: item.ingredientName,
      remaining: `${item.remaining.amount} ${item.remaining.unit}`,
      expiry: item.expiry?.date,
      suggestedPantry: pantries.find((p) => p.id === item.suggestedPantryId)
        ?.name,
    })),
  };
}
