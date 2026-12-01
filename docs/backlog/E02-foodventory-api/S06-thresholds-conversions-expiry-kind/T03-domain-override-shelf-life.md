# E02.S06.T03 — Domain: expiry kind override and remembered shelf life

## Goal

The IngredientStock aggregate gains:
- `OverrideExpiryKind(ExpiryKind?)` (`ExpiryKindOverriddenDomainEvent`); the effective kind is override ?? copied kind.
- `ChangeFoodpediaExpiryKind(ExpiryKind)` for T05.
- `MarkIngredientRetired()` for T05.
- `RememberedShelfLife` learning at put-away (FV15, `ShelfLifeRememberedDomainEvent`), used first by `ExpiryProposer` (FV8).

## Read only

- [Foodventory domain model](../../../contexts/foodventory/domain-model.md) "Expiry", "RememberedShelfLife", FV8, FV15
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/IngredientStockAggregate.cs` (`MoveItem`, the `// FV15: E02.S06.T02` marker), `ExpiryProposer.cs` (its `// … FV15 … E02.S06` marker)
- `dotnet/tests/Cooquoi.Context.Foodventory.Domain.Tests/IngredientStocks/` (FV8 tests)

## Reference

- Domain project only (ADR 0023); tests in `dotnet/tests/Cooquoi.Context.Foodventory.Domain.Tests/IngredientStocks/`. The domain never reads the clock: `addedOn` and dates come from the item and the caller.
- FV15 in `MoveItem`: only when the effective kind is `estimated`, the request carries a typed expiry, and the target Pantry aggregate has a storage. Then `days = expiry − addedOn`, kept only when > 0; one per storage, the last one wins. Raise `ShelfLifeRememberedDomainEvent`. Remove both `FV15` markers.
- `ExpiryProposer`: remembered days for the storage first, else the Foodpedia shelf life when the storage is none or equals the recommended one, else none. Remembered values are kept but unused while the effective kind is not `estimated`.
- Override and kind changes never touch dates (domain model "Expiry", last bullet). A no-op (same kind) raises nothing.
- `MarkIngredientRetired`, `ChangeFoodpediaExpiryKind`: idempotent by state (T05 handlers rely on it; R3 keeps the handler to one call).

## Skills

`dotnet-domain`, `dotnet-test`

## Model

sonnet

## Out of scope

Endpoints and persistence (T04); handlers (T05); suggesting an override automatically

## Subtasks

- [x] T03.1 `OverrideExpiryKind`, `ChangeFoodpediaExpiryKind`, effective kind + tests (dates untouched, flags follow)
- [x] T03.2 `RememberedShelfLife` + FV15 in `MoveItem` + tests `FV15_…` (estimated only, storage needed, ≤ 0 ignored, last wins)
- [x] T03.3 `ExpiryProposer` remembered-first + tests `FV8_…`
- [x] T03.4 `MarkIngredientRetired` + test (twice: raised once)

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Foodventory.Domain.Tests -v q --no-progress` is green and `dotnet build dotnet/Cooquoi.slnx -v q` has 0 warnings.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodventory): expiry kind override and remembered shelf life (E02.S06.T03)`), stop.

Status: done

Report:
Changed: IngredientStock aggregate gains `ExpiryKindOverride`/`EffectiveExpiryKind`, `OverrideExpiryKind`, `ChangeFoodpediaExpiryKind`, `MarkIngredientRetired` (+ `IngredientRetired` flag, `StockIngredientRetiredDomainEvent`), `RememberedShelfLives` (value object holding FV15 learning via `TryLearn`) raised as `ShelfLifeRememberedDomainEvent`; `ExpiryProposer.Propose` takes the remembered lives (remembered first).
Verified: Domain tests green (112), build 0 warnings, `dotnet format` clean; new tests in `ExpiryKindAndShelfLifeTests.cs`.
Left: aggregate file is ~360 lines (was 314, convention 200): the learning rule lives in `RememberedShelfLives`, the rest is thin methods and properties; splitting the aggregate is a separate refactor.
T04 must map `ExpiryKindOverride`, `RememberedShelfLives`, `IngredientRetired`; `IngredientStockPersistenceTests` already fail on `HouseholdConversion` binding (from T02, not this task).
