import "@typespec/http";
import "@typespec/openapi";
import "./models.tsp";

using Http;
using OpenAPI;
using Cooquoi.Common;

namespace Cooquoi.Market;

@tag("Market")
interface ProductOperations {
  /** Q2: searches the household's and the shared products, household first. */
  @route("/v1/products")
  @operationId("searchProducts")
  searchProducts is ListOperation<ProductFilter, ProductSummary>;

  /** Q3: reads one Product aggregate with its ingredient and pack size. */
  @route("/v1/products/{productId}")
  @operationId("getProduct")
  getProduct is ReadOperation<Product, ProductPath>;

  /**
   * C2: saves 1-50 products as a batch of creates and edits; each edit carries the `version` read.
   * Batch action with a per-item version: a stale one answers `common.versionMismatch` (412).
   * Errors: `market.packSizeNeedsIngredient` (422), `market.unitNotKnownForIngredient` (422; `params.ingredient`, `params.unit`),
   * `market.productNotEditable` (422), `market.ingredientRetired` (422).
   */
  @route("/v1/products:save")
  @operationId("saveProducts")
  saveProducts is VersionedBatchActionOperation<SaveProducts, SaveProductsResult>;
}
