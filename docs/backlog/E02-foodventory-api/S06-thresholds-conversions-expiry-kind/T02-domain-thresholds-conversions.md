# E02.S06.T02 — Domain: thresholds with state transitions, household conversions, re-normalization

## Goal

The IngredientStock aggregate gains:
- `Threshold` (FV10) and `SetThreshold`.
- A stock level (`ok` | `low` | `over` | `noThreshold`) re-evaluated after every write that changes the total, raising `StockRunningLowDomainEvent` / `StockOverstockedDomainEvent` only on change (FV12).
- `HouseholdConversion` with `DefineConversion` / `RemoveConversion` (FV11), which re-normalize every item (FV6).
- `ApplyFoodpediaConversions(FoodpediaFacts)` for the event handler of T05.

R2 (ADR 0024): the level and the re-normalization are computed here, in the IngredientStock aggregate, never in a handler or endpoint.

## Read only

- [Foodventory domain model](../../../contexts/foodventory/domain-model.md) "Normalization", "Threshold", FV6, FV10–FV12
- `dotnet/AGENTS.md` "Domain" (R2)
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/` (`IngredientStockAggregate`, `StockNormalizer` — see its `// 2. household conversions: E02.S06` marker, `IngredientStockError`, `Events/`)
- `dotnet/src/Cooquoi.Context.Foodpedia.Domain/Ingredients/ConversionTable.cs` (FV11 mirrors F7)
- `dotnet/src/Cooquoi.SharedKernel/Unit.cs:43-44`

## Reference

- Domain project `dotnet/src/Cooquoi.Context.Foodventory.Domain/` (ADR 0023: AOT-compatible, no EF or ASP.NET). Tests in `dotnet/tests/Cooquoi.Context.Foodventory.Domain.Tests/IngredientStocks/`, mirroring the source folders. The domain never calls `<X>Id.New()` or reads the clock: callers pass ids and dates in.
- `HouseholdConversionTable` is a value object, like Foodpedia's `ConversionTable` (FV11: amounts > 0 → `IngredientStockError.InvalidConversionAmount`; one per unit, replacing; a universally convertible unit → `IngredientStockError.ConversionNotNeeded`). Threshold violations → `IngredientStockError.InvalidThreshold`. Codes camelCase: `foodventory.invalidConversionAmount`, `foodventory.conversionNotNeeded`, `foodventory.invalidThreshold`. `StockNormalizer` step 2 uses the table (`cup` through a household `ml` conversion: universal step first).
- One private `AfterTotalChanged()` that every mutating method calls last: it recomputes the level and raises only on a change. Restock, consume, adjust, discard and the conversion methods call it; a move does not change the total.
- Re-normalization recomputes `normalized` from `remaining` in the entered unit, so it is exact (domain model "StockItem": the last paragraph).
- Domain events in `Events/`: `StockRunningLowDomainEvent`, `StockOverstockedDomainEvent` (each carries the level left, so "back to ok" is visible), `HouseholdConversionDefinedDomainEvent`, `HouseholdConversionRemovedDomainEvent`, plus one for `SetThreshold` if the existing commands raise one per change (follow `StockItemAdjustedDomainEvent`). A no-op raises nothing (`StockState.VersionAfterSave` relies on it).

## Skills

`dotnet-domain`, `dotnet-test`

## Model

opus (a cross-cutting state transition over every mutation, plus re-normalization)

## Out of scope

Override and FV15 (T03); persistence and endpoints (T04); handlers (T05); exposing the level in `StockState` (E02.S07 queries)

## Subtasks

- [x] T02.1 `Threshold` + tests `FV10_…`
- [x] T02.2 Level evaluation + tests `FV12_…` (restock crosses over, consume crosses low, raised once, items with no pantry count, unnormalized ignored)
- [x] T02.3 `HouseholdConversionTable` + tests `FV11_…`
- [x] T02.4 Define/remove conversion with re-normalization + tests `FV6_…` (household before Foodpedia, removal falls back, unnormalized becomes normalized)
- [x] T02.5 `ApplyFoodpediaConversions` + test (same facts twice: nothing raised)

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Foodventory.Domain.Tests -v q --no-progress` is green and `dotnet build dotnet/Cooquoi.slnx -v q` has 0 warnings.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit only your files (`git commit -m … -- <paths>`; T01 runs at the same time in this checkout) as `feat(foodventory): thresholds and household conversions in the domain (E02.S06.T02)`, stop.

Status: done

Report:
- Added `Threshold`, `StockLevel`, `HouseholdConversion(Table)`, 5 events (incl. `StockThresholdSetDomainEvent`), 3 errors; IngredientStock aggregate gains `SetThreshold`, `DefineConversion`, `RemoveConversion`, `ApplyFoodpediaConversions`, private `AfterTotalChanged` (low→over raises both events; level carried is the new one).
- `StockNormalizer`/`StockConsumption` take the `HouseholdConversionTable` (step 2). Re-normalizing callers must pass `FoodpediaFacts.DefaultFactors` for every entered unit of the stock (T04/T05).
- Verified: domain tests 99/99, solution build 0 warnings, `dotnet format` clean; mutations of FV10, FV12 and step-2 order turn tests red.
- Left: `IngredientStockAggregate.cs` is now 314 lines (convention ≤ 200, was 219 already); `HouseholdConversionTable.Restore` unused until T04 mapping. Removing an absent conversion is a no-op, not 404.
