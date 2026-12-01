# E03.S02.T04 — Backend: `StockState` on every stock write, `ReplaceActionWithResult`

## Goal

Every stock write except restock returns the touched IngredientStock aggregate's state after the write, `StockState { stockVersion, items }`. A client, and later the phone, then updates its copy without reading again:
- discard returns `StockState` with 200;
- adjust and set expiry return `StockState` with 200 and an `ETag`;
- consume and move include `stock`.

## Read only

- `dotnet/AGENTS.md` "Responses and HTTP semantics"
- `dotnet/src/Cooquoi.Platform/OpenApi/OperationContract.cs:73-95` (`ActionWithResult`, `ReplaceAction`)
- `dotnet/src/Cooquoi.Context.Foodventory/Persistence/Projections/StockItemViews.cs:31-60` (`From(item, stock, facts, pantries, stockVersion)`)
- `dotnet/src/Cooquoi.Context.Foodventory/Features/MoveStockItem/MoveStockItemEndpoint.cs:40-70`: version after save, `View(...)`, how pantries and facts are loaded
- The endpoints of `Features/{DiscardStockItem,AdjustStockItem,SetStockItemExpiry,ConsumeIngredient,ConsumeStockItem}/`

## Reference

- **`StockState` record:** `Persistence/Projections/StockState.cs`, `sealed record StockState(int StockVersion, IReadOnlyList<StockItemView> Items)`. Add `static StockState From(IngredientStockAggregate stock, FoodpediaFacts facts, IReadOnlyList<PantryAggregate> pantries, int stockVersion)`, which maps every `stock.Items` with `StockItemViews.From`. One record per file (dotnet/AGENTS.md).
- **Version after save:** copy MoveStockItemEndpoint's no-op logic. It's `stock.Version + 1` only when the command raised a domain event; otherwise `stock.Version`. Adjust and set expiry are no-ops when nothing changes (E02.S05).
- **Pantries:** the endpoints load the household's pantries as MoveStockItemEndpoint does, for `suggestedPantryId`. Facts: the endpoints already fetch them with `GetOneAsync`. Discard has none yet: add the same call.
- **OperationContract:** add `ReplaceActionWithResult(HttpChain chain)`: 200 with the body and an `ETag`, If-Match required, problems `400, 401, 403, 404, 409, 412, 422, 428`. Copy `ReplaceAction` (line 87) and `ActionWithResult` (line 73).
- **Endpoints:**
  - Discard: `Task<StockState>`, `OperationContract.ActionWithResult`, drop `[EmptyResponse]`.
  - Adjust and set expiry: `Task<StockState>`, `OperationContract.ReplaceActionWithResult`, keep `IfMatch.Require` and `IfMatch.SetETagAfterSave`.
  - Consume (both) and move: add `Stock` to `ConsumeResult` and `MoveResult` (JSON `stock`).
- **Tests:** in each endpoint's existing integration test class, add one test that the response's `stock.stockVersion` equals the version a following GET or `ETag` would give, and that `stock.items` reflects the change: the discarded item is absent, the adjusted remaining is shown, the expiry is set.

## Skills

`dotnet-feature`, `dotnet-test`, `refactor`

## Model

sonnet

## Out of scope

Put-away (T05). Restock's response (unchanged).

## Subtasks

- [x] T04.1 `StockState` and its `From`.
- [x] T04.2 `OperationContract.ReplaceActionWithResult`.
- [x] T04.3 Discard, adjust and set expiry return `StockState`.
- [x] T04.4 Consume (S3, S4) and move gain `stock`.
- [x] T04.5 Integration tests.

## Done when

Build has 0 warnings, format passes, and the full `dotnet test` is green. `pnpm nx run-many -t drift` lists only `putAwayStockItems` as missing.

Then:
- tick the subtasks;
- write the report;
- set the status;
- commit `feat(foodventory): stock writes return the stock state (E03.S02.T04)`;
- stop.

Status: done

Report:
Added `StockState` (+ `From`, `VersionAfterSave`), `OperationContract.ReplaceActionWithResult`, `PantryLookup.ListForHouseholdAsync`; discard, adjust and set expiry return `StockState` (200, ETag), consume (both) and move gain `stock`.
Verified: build 0 warnings, format clean, `dotnet test` 335 passed (7 new, 8 existing 204 assertions moved to 200). Drift lists only `/v1/stock-items:put-away` as deleted (T05).
Not committed (told by parent).
