# E02.S06.T04 — Persistence and endpoints S8–S11

## Goal

The new IngredientStock state is persisted (threshold, level, household conversions, override, remembered shelf lives, `ingredient_retired`), and `:set-threshold`, `:override-expiry-kind`, `:define-conversion` and `:remove-conversion` work and return `StockState`. On an ingredient with no IngredientStock aggregate yet, the first write creates it (E02-OQ6).

## Read only

- `dotnet/AGENTS.md` "Use cases" (R1), "Responses and HTTP semantics", "Persistence" (mapping table), "Domain" (R4)
- `dotnet/src/Cooquoi.Context.Foodventory/Persistence/Configurations/IngredientStockConfiguration.cs`
- `dotnet/src/Cooquoi.Context.Foodpedia/Persistence/Configurations/IngredientConfiguration.cs` (OwnsOne, and its conversions jsonb converter)
- `dotnet/src/Cooquoi.Context.Foodventory/Features/AdjustStockItem/` (`OperationContract.ReplaceActionWithResult`, `StockState` response: the pattern to copy)
- `dotnet/src/Cooquoi.Context.Foodventory/Features/Restock/RestockEndpoint.cs:50-60` (create-on-the-fly with `IngredientStockAggregate.Create`)
- `contracts/contexts/foodventory/routes.tsp` (the four routes from T01)
- Open question E02-OQ6 ([epic](../epic.md#open-questions))

## Reference

- Mapping: threshold `OwnsOne` columns (`threshold_low`, `threshold_over`); the level as a code column; household conversions as jsonb (like Foodpedia's conversions); remembered shelf lives as jsonb; `expiry_kind_override` code column; `ingredient_retired` bool. Code columns use the shared code-length constant. Regenerate the single `InitialFoodventory` migration (no extra migration files; keep the hand-written unaccent SQL).
- Endpoints `Features/SetThreshold/`, `OverrideExpiryKind/`, `DefineHouseholdConversion/`, `RemoveHouseholdConversion/`, each copying `AdjustStockItem`:
  - `Configure` → `OperationContract.ReplaceActionWithResult(chain)`; response `StockState` (`StockState.From(…, StockState.VersionAfterSave(stock))`) + ETag via `IfMatch.SetETagAfterSave`.
  - `LoadAsync` by `(household, ingredientId)`, returning null when absent. When absent, create it like `RestockEndpoint` does (`IngredientStockId.New()` in the endpoint, facts from `FoodpediaFactsProvider`); a retired ingredient → 422 `foodventory.ingredientRetired`, raised by the domain, not the endpoint.
  - `IfMatch.Require` only when the aggregate already existed (E02-OQ6).
  - R1: the endpoint does HTTP, If-Match/ETag, loading and the household scope, then one domain call. R4: validators check shape only (enum values, required fields); FV10/FV11 errors come from the domain.
- Restock proposals and consumption use household conversions: check that `RestockEndpoint` and the consume endpoints pass the aggregate's conversions through (they should already, via the aggregate after T02), and adjust only if not.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Handlers (T05); queries (E02.S07); exposing the level in `StockState`

## Subtasks

- [x] T04.1 Mapping and regenerated `InitialFoodventory` migration
- [x] T04.2 `SetThreshold` endpoint + tests (200 `StockState` + ETag, FV10 422, created on the fly without If-Match, 428 without If-Match once it exists, `StockRunningLowDomainEvent` after consume below low, tracked)
- [x] T04.3 `OverrideExpiryKind` endpoint + tests (printed override on an estimated ingredient: next restock has no proposal)
- [x] T04.4 Define/remove conversion endpoints + tests (unnormalized item becomes normalized; remove falls back; `conversionNotNeeded` for `kg` on a `g` ingredient; consume in the new unit works)
- [x] T04.5 FV15 end to end: put away with a typed date into the fridge, next restock + put-away proposes the remembered days
- [x] T04.6 Drift `none`, catalogue green

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress && pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -3` passes and prints `drift: none`; `dotnet build dotnet/Cooquoi.slnx -v q` has 0 warnings.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodventory): thresholds, override and household conversions endpoints (E02.S06.T04)`), stop.

Status: done

Report:
- Mapping: threshold `OwnsOne` (`threshold_low/over`), level and `expiry_kind_override` code columns, conversions and remembered shelf lives as jsonb (`StockJson`), `ingredient_retired`; `InitialFoodventory` regenerated with the unaccent and expiry-index SQL kept.
- Four endpoints share `Features/OpenedStock` (load by household + ingredient, create on the fly, `If-Match` only when it existed, ETag); no Wolverine `LoadAsync` since a missing stock is not a 404.
- Domain change: `IngredientStockAggregate.Create` now refuses a retired ingredient (FV3, test added); added the missing `RememberedShelfLivesTests`.
- Tests: endpoint tests for all four (428/412/422/404, running-low event, FV15 end to end); solution 400 green, 0 warnings, format clean, `drift: none`. Restock and consume already use the aggregate conversions.
