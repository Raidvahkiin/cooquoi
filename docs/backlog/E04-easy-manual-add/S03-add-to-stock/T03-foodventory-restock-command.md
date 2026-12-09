# E04.S03.T03 — Foodventory published `RestockAsync`, `Receipt` → `Market` rename, FV14

## Goal

The Foodventory context publishes `IFoodventoryStock.RestockAsync(householdId, occurredOn, lines[ingredientId, amount, unit, expiry?], source, sourceRef)`: load, one domain call (S1), `SaveChangesAsync`, plain records back. It is idempotent on `sourceRef`. The old `Receipt` source is renamed `Market` with stored values migrated. No handler, no tracked session.

## Read only

- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) S1, "Published commands"; [domain model](../../../contexts/foodventory/domain-model.md) FV14 and the `source` row
- [ADR 0026](../../../architecture/adr/0026-context-reference-direction.md) Decision; `dotnet/AGENTS.md` "Published command", "Persistence"
- `dotnet/src/Cooquoi.Context.Foodventory/PublicApi/{IFoodventoryStock,FoodventoryStock}.cs` (E02.S08: the existing published queries, the shape to follow)
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/{StockSourceType,NewStockLine,StockItemId}.cs`, `IngredientStockAggregate.cs:40-47`
- `dotnet/src/Cooquoi.Context.Foodventory/Features/Restock/RestockEndpoint.cs` (grouping by ingredient, facts, loading and creating stocks)

## Reference

- `RestockAsync` is the first published command: same flow as `RestockEndpoint` without HTTP, `occurredOn` from the caller, `today` from the clock. Called from Market's endpoint it is not inside Foodventory's Wolverine transactional middleware, so it calls `FoodventoryDbContext.SaveChangesAsync` itself. Returns plain records (`StockState` of the restocked ingredients, in `PublicApi`, primitives only: no Domain types). If the flow needs more than one domain call per ingredient, extract the endpoint's grouping into a shared application function both use (R3).
- Rename `StockSourceType.Receipt` → `Market` (`StockSourceType.cs:4`); fix the test usages (`IngredientStockAggregateTests.cs:25,190`, `ExpiryKindAndShelfLifeTests.cs:17,81`, `IngredientStockPersistenceTests.cs:33,51,112`). Stored as camelCase string (`FoodventoryDbContext.cs:18`, column `IngredientStockConfiguration.cs:53`). Per `dotnet/AGENTS.md` "Persistence" (one `Initial<Context>` migration until the first release): delete `Persistence/Migrations/`, regenerate `InitialFoodventory`, reset the local database.
- FV14 in the domain: `StockItemId.FromSource(Guid sourceRef, int lineIndex)` (a deterministic name-based UUID; no helper exists, write a small one in the domain). Replaying the same `sourceRef`: lines whose derived id already exists in the aggregate are skipped, not rejected (domain test `FV14_…`). Write a `shortcut:` comment that a fully consumed and deleted item would be re-added on a replay, to upgrade if consumed items are ever deleted.
- A line that fails (unknown ingredient) throws; Market's endpoint does not save then.
- Foodventory never references Market (ADR 0026); only Market's `Integration/` calls this.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Market C1 and its gateway (T04); Q4 (T05); webapp.

## Subtasks

- [x] T03.1 Rename + regenerate `InitialFoodventory` + fixed tests
- [x] T03.2 `StockItemId.FromSource` + skip-existing in `Restock`; tests `FV14_…`
- [x] T03.3 `RestockAsync` + `StockState` record on `IFoodventoryStock` / `FoodventoryStock` (saves itself; shared restock flow if needed)
- [x] T03.4 Tests under `dotnet/tests/Cooquoi.Context.Foodventory.Tests/PublicApi/`: items with no pantry, `source = market`, ids derived; the same `sourceRef` again adds nothing; a unit with no conversion is stored unnormalized; an unknown ingredient throws and saves nothing

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodventory): published RestockAsync, source Market (E04.S03.T03)`), stop.

Status: done

Report: RestockAsync + RestockLine on IFoodventoryStock (saves itself, reuses public StockState), StockItemId.FromSource (SHA-256 based), Market lines skipped on replay (FV14, shortcut comment), Receipt renamed Market. No migration regenerated: the stored value was never in a migration or the snapshot. Tests: domain FV14 plus PublicApi/FoodventoryRestockTests; full solution green, format clean. source is a string parsed to StockSourceType; contracts/ not touched.
