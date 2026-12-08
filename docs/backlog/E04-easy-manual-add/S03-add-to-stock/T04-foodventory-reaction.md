# E04.S03.T04 — Foodventory reaction: `source = market`, FV14, cross-context test

## Goal

The Foodventory context restocks the ingredient lines of each `IngredientsAcquired` once, as S1 with `source = market`, and the old `Receipt` source is renamed `Market` with stored values migrated.

## Read only

- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) S1, "Events consumed"; [domain model](../../../contexts/foodventory/domain-model.md) FV14 and the `source` row
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/{StockSourceType,NewStockLine,StockItemId}.cs`, `IngredientStockAggregate.cs:40-47`
- `dotnet/src/Cooquoi.Context.Foodventory/Features/Restock/RestockEndpoint.cs` (grouping by ingredient, facts, loading and creating stocks)
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/HouseholdCreatedHandler.cs:11-13` (R3 reaction shape)
- `dotnet/tests/Cooquoi.Context.Foodventory.Tests/Integration/HouseholdCreatedHandlerTests.cs:16-36`, `dotnet/tests/Cooquoi.Testing/TestApi.cs:49` (`TrackAsync`)

## Reference

- Rename `StockSourceType.Receipt` → `Market` (`StockSourceType.cs:4`); fix the test usages (`IngredientStockAggregateTests.cs:25,190`, `ExpiryKindAndShelfLifeTests.cs:17,81`, `IngredientStockPersistenceTests.cs:33,51,112`). Stored as camelCase string (`FoodventoryDbContext.cs:18`, column `IngredientStockConfiguration.cs:53`): migration `UPDATE … SET source = 'market' WHERE source = 'receipt'` (and back in `Down`).
- FV14 in the domain: `StockItemId.FromEvent(Guid eventId, int lineIndex)` (a deterministic name-based UUID; no helper exists, write a small one in the domain). Replaying the same event: lines whose derived id already exists in the aggregate are skipped, not rejected (domain test `FV14_…`). Write a `shortcut:` comment that a fully consumed and deleted item would be re-added on a replay past Wolverine's inbox, to upgrade if consumed items are ever deleted.
- `Integration/MarketIngredientsAcquiredHandler`: maps the event to the restock (same flow as `RestockEndpoint`, `source = Market`, `occurredOn` from the event, `today` from the clock). If the flow needs more than one domain call per ingredient, extract the endpoint's grouping into a shared application function both use (R3). Foodventory references `Cooquoi.Context.Market` `PublicApi` only, as it does Foodpedia.
- A line that still fails (unknown ingredient) throws → Wolverine dead-letter queue (ADR 0025 §5); no catch.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Market C1 (T03); Q4 (T05); webapp.

## Subtasks

- [ ] T04.1 Rename + migration + fixed tests
- [ ] T04.2 `StockItemId.FromEvent` + skip-existing in `Restock`; tests `FV14_…`
- [ ] T04.3 Handler (and shared restock flow if needed)
- [ ] T04.4 Integration test: C1 through the API → tracked session → items with no pantry, `source = market`, ids derived; the same event invoked again adds nothing; a unit with no conversion is stored unnormalized

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodventory): restock from IngredientsAcquired (E04.S03.T04)`), stop.

Status: todo

Report:
