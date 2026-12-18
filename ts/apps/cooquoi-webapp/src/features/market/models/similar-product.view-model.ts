import type { MarketSimilarProduct } from '@cooquoi/api-client';
import type { ReviewRow } from './review-rows.view-model';

export type SimilarProductViewModel = {
  id: string;
  name: string;
  reason: MarketSimilarProduct['reason'];
  ingredientId?: string;
  packSize?: MarketSimilarProduct['product']['packSize'];
};

/** What a known product needs to become a review row. */
export type KnownProduct = Pick<
  SimilarProductViewModel,
  'id' | 'name' | 'ingredientId' | 'packSize'
>;

export const toSimilarProducts = (
  items: MarketSimilarProduct[],
): SimilarProductViewModel[] =>
  items.map(({ product: p, reason }) => ({
    id: p.id,
    name: p.brand ? `${p.name} · ${p.brand}` : p.name,
    reason,
    ingredientId: p.ingredientId,
    packSize: p.packSize,
  }));

/** A known product as a new review row (no text typed, no C2). */
export const toKnownRow = (product: KnownProduct): ReviewRow => ({
  id: crypto.randomUUID(),
  text: product.name,
  name: product.name,
  productId: product.id,
  ingredientId: product.ingredientId,
  packSize: product.packSize,
});
