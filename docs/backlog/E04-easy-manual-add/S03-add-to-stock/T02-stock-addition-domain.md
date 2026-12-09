# E04.S03.T02 — StockAddition and ProductHistory aggregates

## Goal

The Market domain records a stock addition: lines with products and quantities, the ingredient line each produces (MK8) or `notStocked` (MK4), the ingredient lines to restock (MK9, only lines with an ingredient; no domain event), and the household's ProductHistory aggregates.

## Read only

- [Market domain model](../../../contexts/market/domain-model.md) "Model" (`AdditionLine`), "ProductHistory", "StockAddition", "IngredientLine", MK4, MK7–MK9
- `dotnet/AGENTS.md` "Domain"
- `dotnet/src/Cooquoi.Context.Market.Domain/Products/ProductAggregate.cs` (from E04.S02.T02)
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/IngredientStockAggregate.cs:40-47` (`Restock`: `today` + `occurredOn` check, the 7-day rule)

## Reference

- `StockAdditions/StockAdditionAggregate.Record(StockAdditionId id, HouseholdId household, IReadOnlyList<AdditionInput> lines, DateOnly today, DateOnly occurredOn)`; `AdditionInput` carries the loaded `ProductAggregate`, quantity, expiry. MK7 checks like `IngredientStockAggregate.cs:43`. MK8 in `IngredientLine.For(product, quantity)`. Exposes `IngredientLines` (only lines that have an ingredient, empty when none: MK9); raises no event, Market's C1 passes them to the Foodventory restock (T04).
- `StockAdditionId` = the client id (becomes the restock `sourceRef`), `Guid.CreateVersion7()` when absent.
- `ProductHistories/ProductHistoryAggregate`: one per (household, product); `Start(...)` then `RecordAdd(DateOnly on)` updates first/last date and count. Advisory, no rule beyond that.
- Lines are existing products only (MK7): the addition never creates or edits a product. The endpoint's single domain call can be a small domain service `StockAdding.Add(...)` returning the addition and the history changes, to keep R1.

## Skills

`dotnet-domain`, `dotnet-test`

## Model

opus

## Out of scope

Endpoint, persistence and the Foodventory call (T04); aliases (E04.S04).

## Subtasks

- [x] T02.1 `StockAdditionId`, `AdditionLine`, `IngredientLine` (MK8), `NotStockedReason`
- [x] T02.2 `StockAdditionAggregate.Record` exposing the ingredient lines
- [x] T02.3 `ProductHistoryAggregate`
- [x] T02.4 Domain service for C1 if needed for R1 (addition + history only)
- [x] T02.5 Tests `MK4_…` (no ingredient, retired), `MK7_…` (0 and 51 lines, quantity 0, `occurredOn` 8 days back or tomorrow), `MK8_…` (pack size, no pack size → `pack`), `MK9_…` (no ingredient lines when no line has an ingredient; only ingredient lines exposed)

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Domain.Tests -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): StockAddition and ProductHistory (E04.S03.T02)`), stop.

Status: done

Report:
- Added `StockAdditions/` (`StockAdditionId`, `AdditionInput`, `AdditionLine`, `IngredientLine.For` MK8, `NotStockedReason`, `StockAdditionAggregate.Record` MK4/MK7/MK9, no event) and `ProductHistories/ProductHistoryAggregate` (`Start`, `RecordAdd`, no event: advisory).
- Domain service `StockAdding.Add(NewStockAddition, existing histories, newHistoryId)` returns the addition and the histories to insert (R1 for T04).
- MK7 errors: line count and quantity → `common.validation` (shape), product not visible → `common.notFound`, day range → new `market.occurredOnOutOfRange`.
- Market domain tests 47/47 green, format clean; `ErrorCatalogueTests` fails until T01 adds `market.occurredOnOutOfRange` to the contract.
