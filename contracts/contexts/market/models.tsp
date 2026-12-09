import "@typespec/http";
import "../../common/main.tsp";

using Http;
using Cooquoi.Common;

namespace Cooquoi.Market;

/** Who sees a Product aggregate (MK6). */
union ProductScope {
  shared: "shared",
  household: "household",
}

/** Where a Product aggregate came from. */
union ProductSource {
  curated: "curated",
  household: "household",
  ai: "ai",
}

/** Amount of the ingredient in one product unit (MK3). */
model PackSize {
  amount: decimal;
  unit: Unit;
}

/** One Product aggregate; `version` is its ETag. */
model Product {
  id: Id;
  scope: ProductScope;
  name: string;
  brand?: string;
  barcode?: string;
  ingredientId?: Id;
  ingredientName?: string;
  packSize?: PackSize;
  source: ProductSource;
  ingredientRetired: boolean;
  version: int64;
}

/** One Product aggregate in a search result. */
model ProductSummary {
  id: Id;
  scope: ProductScope;
  name: string;
  brand?: string;
  ingredientId?: Id;
  ingredientName?: string;
  packSize?: PackSize;
  ingredientRetired: boolean;
}

/** Filter of the product search (Q2); `q` comes from the list query. */
model ProductFilter {}

/** Path of one Product aggregate, named as the backend route names it. */
alias ProductPath = {
  @path productId: Id;
};

/** One create or edit of a product (C2). */
model SaveProduct {
  /** Client id for a new product, or the id of an existing household product */
  id: Id;

  /** Version read with the product; required for an edit, absent for a create */
  version?: int64;

  /** 1-120 characters (`common.validation`) */
  name: string;

  /** At most 60 characters (`common.validation`) */
  brand?: string;
  ingredientId?: Id;
  packSize?: PackSize;

  /** Typed text to learn as an alias of this product */
  text?: string;
}

/** Body of a product save (C2): 1-50 creates or edits. */
model SaveProducts {
  @minItems(1) @maxItems(50) products: SaveProduct[];
}

/** A saved product and its new version. */
model SavedProduct {
  id: Id;
  version: int64;
}

/** The saved products, in request order. */
model SaveProductsResult {
  products: SavedProduct[];
}
