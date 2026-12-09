namespace Cooquoi.Market;

/** Stable error codes of the Market context (`problem.code`), next to `CommonErrorCode`. */
union MarketErrorCode {
  packSizeNeedsIngredient: "market.packSizeNeedsIngredient",
  unitNotKnownForIngredient: "market.unitNotKnownForIngredient",
  productNotEditable: "market.productNotEditable",
  ingredientRetired: "market.ingredientRetired",
  occurredOnOutOfRange: "market.occurredOnOutOfRange",
}
