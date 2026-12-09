# E04.S02.T02 — Market domain project: Product aggregate

## Goal

`Cooquoi.Context.Market.Domain` holds the Product aggregate with its value objects, events and errors (MK1, MK3, MK6), with domain tests in the mirrored `Cooquoi.Context.Market.Domain.Tests`.

## Read only

- [Market domain model](../../../contexts/market/domain-model.md) "Model" class diagram, "Product (aggregate root)", "Invariants" MK1, MK3, MK6, MK10, "Domain events"
- `dotnet/AGENTS.md` "Domain", "Errors"
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/Cooquoi.Context.Foodventory.Domain.csproj` and `dotnet/tests/Cooquoi.Context.Foodventory.Domain.Tests/Cooquoi.Context.Foodventory.Domain.Tests.csproj`
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/IngredientStockAggregate.cs:1-60` (aggregate shape, `Ensure`, `Raise`)
- `dotnet/src/Cooquoi.SharedKernel/Unit.cs:9-40`

## Reference

- Projects: copy the Foodventory domain and domain-tests csproj; add both to `dotnet/Cooquoi.slnx` next to `:6-7` and `:23-24`.
- `Products/ProductAggregate.cs`: `CreateForHousehold(ProductId id, HouseholdId household, ProductName name, string? brand, IngredientRef? ingredient, PackSize? packSize, ProductSource source)` and `Edit(...)` (rename, relink or unlink, change pack size). MK3 takes the units Foodpedia knows for the ingredient as an argument (`IReadOnlySet<Unit> knownUnits`), so the domain stays pure; `pack` is always allowed. `MarkIngredientRetired()` like `IngredientStockAggregate.MarkIngredientRetired`.
- `ProductId.New()` with `Guid.CreateVersion7()` like `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/StockItemId.cs:5`.
- Events `ProductCreated`, `ProductRenamed`, `ProductLinked`; errors `MarketError.*` with the codes from T01.
- MK6: a household product carries its `HouseholdId`; `Edit` on a shared product throws `market.productNotEditable`.

## Skills

`dotnet-domain`, `dotnet-test`

## Model

opus

## Out of scope

Persistence and module (T03); StockAddition, ProductHistory (E04.S03.T02); aliases (the ProductAlias aggregate, E04.S04.T03); the batch loop of C2 (T04).

## Subtasks

- [ ] T02.1 Projects and solution entries
- [ ] T02.2 Ids and value objects: `ProductId`, `ProductName` (MK1), `PackSize` (amount > 0, unit), `ProductScope`, `ProductSource`
- [ ] T02.3 `ProductAggregate` with create, edit, retire flag; events; `MarketError`
- [ ] T02.4 Tests `MK1_…`, `MK3_…` (no ingredient, amount ≤ 0, unknown unit, `pack` allowed), `MK6_…` (shared not editable)

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Domain.Tests -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): Product aggregate (E04.S02.T02)`), stop.

Status: todo

Report:
