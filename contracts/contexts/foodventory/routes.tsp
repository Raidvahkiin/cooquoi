import "@typespec/http";
import "@typespec/openapi";
import "./models.tsp";

using Http;
using OpenAPI;
using Cooquoi.Common;

namespace Cooquoi.Foodventory;

@tag("Foodventory")
interface PantryOperations {
  /** Q1: the household's pantries with their item counts, and the count of items to put away. Not paged. */
  @route("/v1/pantries")
  @operationId("listPantries")
  listPantries is CollectionReadOperation<PantryList>;

  /**
   * C1: creates a Pantry aggregate.
   * Errors: `foodventory.nameTaken` (409), `common.alreadyExists` (409), `foodventory.invalidName` (422).
   */
  @route("/v1/pantries")
  @operationId("createPantry")
  createPantry is CreateOperation<CreatePantry, CreatedPantry>;

  /**
   * C2: renames a Pantry aggregate.
   * Errors: `foodventory.nameTaken` (409), `foodventory.invalidName` (422).
   */
  @route("/v1/pantries/{pantryId}:rename")
  @operationId("renamePantry")
  renamePantry is ReplaceActionOperation<RenamePantry, PantryPath>;

  /** C3: sets or clears the storage of a Pantry aggregate. */
  @route("/v1/pantries/{pantryId}:set-storage")
  @operationId("setPantryStorage")
  setPantryStorage is ReplaceActionOperation<SetPantryStorage, PantryPath>;

  /**
   * C4: deletes an empty Pantry aggregate.
   * Errors: `foodventory.notEmpty` (422).
   */
  @route("/v1/pantries/{pantryId}")
  @operationId("deletePantry")
  deletePantry is DeleteOperation<PantryPath>;
}

@tag("Foodventory")
interface StockOperations {
  /**
   * S1: restocks the household with one or more ingredient lines.
   * Errors: `common.alreadyExists` (409), `foodventory.ingredientRetired` (422), `foodventory.invalidQuantity` (422),
   * `foodventory.occurredOnOutOfRange` (422; `params.occurredOn`).
   */
  @route("/v1/stock:restock")
  @operationId("restock")
  restock is ActionWithResultOperation<Restock, RestockResult>;

  /**
   * S2: puts a stock item away in a Pantry aggregate, whole or in part.
   * Errors: `common.alreadyExists` (409), `foodventory.quantityExceedsRemaining` (422), `foodventory.invalidQuantity` (422),
   * `foodventory.unitNotConvertible` (422; `params.ingredientId`, `params.unit`).
   */
  @route("/v1/stock-items/{stockItemId}:move")
  @operationId("moveStockItem")
  moveStockItem is ActionWithResultOperation<MoveStockItem, MoveResult, StockItemPath>;

  /**
   * Puts several stock items away at once.
   * Errors: `foodventory.quantityExceedsRemaining` (422), `foodventory.invalidQuantity` (422),
   * `foodventory.unitNotConvertible` (422; `params.ingredientId`, `params.unit`).
   */
  @route("/v1/stock-items:put-away")
  @operationId("putAwayStockItems")
  putAway is ActionWithResultOperation<PutAway, PutAwayResult>;

  /**
   * S3: consumes an ingredient across its stock items; the response lists what was touched and any shortfall.
   * Errors: `foodventory.invalidQuantity` (422), `foodventory.unitNotConvertible` (422; `params.ingredientId`, `params.unit`).
   */
  @route("/v1/stock/{ingredientId}:consume")
  @operationId("consumeIngredient")
  consumeIngredient is ActionWithResultOperation<ConsumeIngredient, ConsumeResult, IngredientStockPath>;

  /**
   * S4: consumes part of one stock item; `unit` defaults to the entered unit.
   * Errors: `foodventory.invalidQuantity` (422), `foodventory.unitNotConvertible` (422; `params.ingredientId`, `params.unit`).
   */
  @route("/v1/stock-items/{stockItemId}:consume")
  @operationId("consumeStockItem")
  consumeStockItem is ActionWithResultOperation<ConsumeStockItem, ConsumeResult, StockItemPath>;

  /** S5: discards a stock item, with the reason. */
  @route("/v1/stock-items/{stockItemId}:discard")
  @operationId("discardStockItem")
  discardStockItem is ActionWithResultOperation<DiscardStockItem, StockState, StockItemPath>;

  /**
   * S6: corrects the remaining amount after a stock check; requires `If-Match` (the IngredientStock ETag).
   * Errors: `foodventory.invalidQuantity` (422).
   */
  @route("/v1/stock-items/{stockItemId}:adjust")
  @operationId("adjustStockItem")
  adjustStockItem is ReplaceActionWithResultOperation<AdjustStockItem, StockState, StockItemPath>;

  /** S7: sets or clears the expiry date; the source becomes `manual`. Requires `If-Match`. */
  @route("/v1/stock-items/{stockItemId}:set-expiry")
  @operationId("setStockItemExpiry")
  setStockItemExpiry is ReplaceActionWithResultOperation<SetStockItemExpiry, StockState, StockItemPath>;

  /**
   * S8: sets or clears the low and over thresholds of an ingredient, in the base unit.
   * Requires `If-Match` once the ingredient has stock data; the first write on an ingredient with none creates it (Q6).
   * Errors: `foodventory.invalidThreshold` (422).
   */
  @route("/v1/stock/{ingredientId}:set-threshold")
  @operationId("setThreshold")
  setThreshold is ReplaceActionWithResultOperation<SetThreshold, StockState, IngredientStockPath>;

  /**
   * S9: overrides the expiry kind of an ingredient for this household; `null` goes back to the Foodpedia kind.
   * Requires `If-Match` once the ingredient has stock data (Q6).
   */
  @route("/v1/stock/{ingredientId}:override-expiry-kind")
  @operationId("overrideExpiryKind")
  overrideExpiryKind is ReplaceActionWithResultOperation<OverrideExpiryKind, StockState, IngredientStockPath>;

  /**
   * S10: defines or replaces the household conversion of one unit; re-normalizes the stock items.
   * Requires `If-Match` once the ingredient has stock data (Q6).
   * Errors: `foodventory.invalidConversionAmount` (422), `foodventory.conversionNotNeeded` (422).
   */
  @route("/v1/stock/{ingredientId}:define-conversion")
  @operationId("defineHouseholdConversion")
  defineHouseholdConversion is ReplaceActionWithResultOperation<DefineHouseholdConversion, StockState, IngredientStockPath>;

  /**
   * S11: removes the household conversion of one unit; the stock items are re-normalized.
   * Requires `If-Match` once the ingredient has stock data (Q6).
   */
  @route("/v1/stock/{ingredientId}:remove-conversion")
  @operationId("removeHouseholdConversion")
  removeHouseholdConversion is ReplaceActionWithResultOperation<RemoveHouseholdConversion, StockState, IngredientStockPath>;

  /**
   * Q2: lists stock items. `pantryId` is a uuid or the literal `none` (items to put away).
   * `q` is ignored (names live in Foodpedia). Sort keys: `expiry` (missing last), `added`; default `expiry`.
   */
  @route("/v1/stock-items")
  @operationId("listStockItems")
  listStockItems is ListOperation<StockItemFilter, StockItemView>;

  /**
   * Q5: stock items expiring within `withinDays` (default 3, 0 to 60), expired ones included by default.
   * `q` is ignored. Sort keys: `expiry` (missing last), `added`; default `expiry` then `added`.
   * Backend: `/v1/stock-items/expiring` must not match a stock item id route.
   */
  @route("/v1/stock-items/expiring")
  @operationId("listExpiringStockItems")
  listExpiringStockItems is ListOperation<ExpiringFilter, StockItemView>;

  /**
   * Q3: lists the ingredients with stock; `q` is at most 100 characters and matches at most the 200 best-ranked ingredients.
   * Sort keys: `total`, `expiry` (earliest, missing last); default `expiry`.
   * `pantryId` selects the ingredients with an item in that Pantry aggregate; `total` and `state` stay the whole IngredientStock aggregate's.
   */
  @route("/v1/stock")
  @operationId("listStock")
  listStock is ListOperation<IngredientStockFilter, IngredientStockView>;

  /**
   * Q4: one ingredient's stock with its items, threshold, conversions and remembered shelf lives; `ETag` is `version`.
   * Backend: `/v1/stock/low` (Q6) must not match `{ingredientId}`: order the route first or constrain it to a guid.
   */
  @route("/v1/stock/{ingredientId}")
  @operationId("getIngredientStock")
  getIngredientStock is ReadOperation<IngredientStockDetail, IngredientStockPath>;

  /**
   * Q6: ingredients under their lower threshold, plus those over the upper one with `includeOverstock`.
   * `q` is ignored. Sort keys: `total`, `expiry`; default `total`.
   */
  @route("/v1/stock/low")
  @operationId("listLowStock")
  listLowStock is ListOperation<LowStockFilter, IngredientStockView>;

  /**
   * Q11: the stock summary for planning, `expiringWithinDays` 0 to 60 (default 3). No `ETag`: `stateHash` plays that role.
   * Inline, not a template: a query-only read with no path id and no ETag.
   * Backend: `/v1/stock/summary` must not match `{ingredientId}`: order the route first or constrain it to a guid.
   */
  @route("/v1/stock/summary")
  @operationId("getStockSummary")
  @get
  op getStockSummary(...StockSummaryFilter): {
    @body body: StockSummary;
  } | BadRequestProblem | UnauthorizedProblem;
}
