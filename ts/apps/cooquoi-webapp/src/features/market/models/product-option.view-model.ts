import type {
  FoodpediaIngredientSummary,
  MarketPackSize,
  MarketProductSummary,
} from '@cooquoi/api-client';

/** A pick for a line to fix: an existing product, or an ingredient (a new product). */
export type ProductOption = {
  id: string;
  label: string;
  kind: 'product' | 'ingredient';
  ingredientId?: string;
  packSize?: MarketPackSize;
};

export function toProductOptions(
  source:
    | { products: MarketProductSummary[] }
    | { ingredients: Pick<FoodpediaIngredientSummary, 'id' | 'name'>[] },
): ProductOption[] {
  if ('products' in source) {
    return source.products.map((p) => ({
      id: p.id,
      label: p.brand ? `${p.name} · ${p.brand}` : p.name,
      kind: 'product',
      ingredientId: p.ingredientId,
      packSize: p.packSize,
    }));
  }
  return source.ingredients.map((i) => ({
    id: i.id,
    label: i.name,
    kind: 'ingredient',
    ingredientId: i.id,
  }));
}
