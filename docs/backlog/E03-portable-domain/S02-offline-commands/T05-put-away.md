# E03.S02.T05 — Backend: batch put-away endpoint

## Goal

`POST /v1/stock-items:put-away` puts up to 50 whole items into Pantry aggregates in one transaction. It returns one `StockState` per touched IngredientStock aggregate. Drift is `none` at the end.

## Read only

- `dotnet/src/Cooquoi.Context.Foodventory/Features/MoveStockItem/` (both files): the single-item version to copy
- `dotnet/src/Cooquoi.Context.Foodventory/Features/Restock/RestockEndpoint.cs:31-70`: a multi-aggregate command in one transaction (groups lines per ingredient, loads several IngredientStock aggregates)
- `dotnet/src/Cooquoi.Context.Foodventory/Persistence/Lookups/StockItemLookup.cs` and `Persistence/Projections/StockState.cs` (from T04)
- `dotnet/AGENTS.md` "Use cases"

## Reference

- **Request** `Features/PutAwayStockItems/PutAwayStockItems.cs`: `PutAway(IReadOnlyList<Line> Lines)` with `Line(Guid StockItemId, Guid PantryId, DateOnly? Expiry)`.
  - Validator: 1 to 50 lines, and no duplicate `StockItemId` (`validation.unique`, or the existing code for duplicates if there is one). These are shape checks, R4.
- **Endpoint:**
  - Load every IngredientStock aggregate that holds one of the items, scoped to the household, in one query. If any item is missing, return 404 `common.notFound` (`resource` StockItem, `id`), as `StockItemLookup` does.
  - Load the target pantries, scoped to the household; 404 for a foreign or missing pantry.
  - Call `stock.MoveItem(itemId, target, amount: null, line.Expiry, facts, splitId: StockItemId.New())` per line. FV8 and FV15 apply per line through the domain.
  - `[Transactional]`, `OperationContract.ActionWithResult`, `[WolverinePost("/v1/stock-items:put-away", OperationId = "putAwayStockItems")]`.
  - Return `PutAwayResult(IReadOnlyList<StockState> Stocks)`.
  - Facts: `FoodpediaFactsProvider.GetAsync` for all ingredients at once, as restock does.
- **No business logic in the endpoint (R1):** the loop only loads and calls `MoveItem`.
- **Tests** (integration):
  - three items of two ingredients put away in one call;
  - one foreign pantry → 404 and nothing moved (transaction);
  - a duplicate item id → 400;
  - the same `Idempotency-Key` replays without moving twice;
  - FV2: an item of another household → 404.

## Skills

`dotnet-feature`, `dotnet-test`, `refactor`

## Model

sonnet

## Out of scope

Partial put-away (split) in batch: use `:move` for that. Webapp screens.

## Subtasks

- [ ] T05.1 Request and validator.
- [ ] T05.2 Endpoint and response.
- [ ] T05.3 Integration tests.
- [ ] T05.4 Full verification.

## Done when

- `dotnet build dotnet/Cooquoi.slnx -v q` has 0 warnings.
- `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` passes.
- `dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` is green.
- `pnpm nx run-many -t lint typecheck test biome-check knip build drift` is green, with drift `none`.

Then:
- tick the subtasks;
- write the report;
- set the status;
- commit `feat(foodventory): batch put-away (E03.S02.T05)`;
- stop.

Status: todo

Report:
