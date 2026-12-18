import type { MarketProductHistoryEntry } from '@cooquoi/api-client';
import type { KnownProduct } from './similar-product.view-model';

/** Recent products to add again, each with its last pack size. */
export const toHistoryProducts = (
  entries: MarketProductHistoryEntry[],
): KnownProduct[] =>
  entries.map(({ product: p, lastPackSize }) => ({
    id: p.id,
    name: p.brand ? `${p.name} · ${p.brand}` : p.name,
    ingredientId: p.ingredientId,
    packSize: lastPackSize ?? p.packSize,
  }));
