# E02.S07.T03 — Ingredient stock queries Q3, Q4 and Q6

## Goal

`GET /v1/stock` (by ingredient, with totals and state), `GET /v1/stock/{ingredientId}` (detail + ETag) and `GET /v1/stock/low` work for the caller's household.

## Read only

- `dotnet/AGENTS.md` "Use cases", "Responses and HTTP semantics" (read one: ETag)
- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) Q3, Q4, Q6; [domain model](../../../contexts/foodventory/domain-model.md) "IngredientStock" (Total), "Threshold"
- `dotnet/src/Cooquoi.Context.Foodventory/Features/ListStockItems/` (from T02)
- `dotnet/src/Cooquoi.Context.Foodpedia/Features/GetIngredient/GetIngredientEndpoint.cs` (read one + ETag)
- `dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/IFoodpediaCatalog.cs` (no name search yet)
- `dotnet/src/Cooquoi.Context.Foodventory/Persistence/Configurations/IngredientStockConfiguration.cs` (`level`, `threshold_low/over`, jsonb `conversions`, `remembered_shelf_lives`)
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/IngredientStockAggregate.cs:22` (`Total`), `IngredientStockAggregate.Threshold.cs` (`Level`)

## Reference

- Paths (ADR 0023): domain in `dotnet/src/Cooquoi.Context.Foodventory.Domain/` (IngredientStock aggregate partials `.Consumption`, `.Conversions`, `.Expiry`, `.Threshold`); domain tests in `dotnet/tests/Cooquoi.Context.Foodventory.Domain.Tests/`; integration tests in `dotnet/tests/Cooquoi.Context.Foodventory.Tests/`. Endpoints in `Features/ListIngredientStocks/`, `Features/GetIngredientStock/`, `Features/ListLowStock/`; the shared projection in `Persistence/Projections/IngredientStockRows.cs` (next to `StockItemViews`).
- ADR 0024 read rule: project from `ingredient_stocks` / `stock_items` with `AsNoTracking`, `SortMap` and `ToPageAsync`; never load aggregates to read. FV2 household scope on every query.
- Rule source (R2), decided here:
  - `total` = `SUM(normalized_amount)` over the stock's items, null as 0: the exact definition of `IngredientStockAggregate.Total` (`Domain/IngredientStocks/IngredientStockAggregate.cs:22`).
  - `state` = the stored `level` column the aggregate keeps (`IngredientStockAggregate.Level`, recomputed on every total or threshold change, E02.S06). Never recompute low/over from threshold in SQL. Map `StockLevel` to the contract with `ContractEnumNames`.
  - effective kind = `expiry_kind_override ?? expiry_kind` (domain `EffectiveExpiryKind`).
- Q3: group `stock_items` by IngredientStock in SQL (sum `normalized_amount`, min `expires_on`, count missing expiry where effective kind ≠ `longLife`) and load the unnormalized items of the page in a second query. `pantryId` only filters which stocks are listed (one item in that Pantry aggregate); `total`/`state` stay whole-stock. Order by name as in T02.
- `q`: Foodpedia's published API (`IFoodpediaCatalog`) has no name search. Add a minimal `SearchIngredientIdsAsync(q, locale, limit)` to `Foodpedia/PublicApi/IFoodpediaCatalog` reusing `IngredientSearch` (`Features/SearchIngredients/IngredientSearch.cs:19`), then filter stocks by those ids. Say so in the report.
- Q4: one IngredientStock projection (items via the row-based `StockItemViews` from T02, threshold columns, jsonb `conversions` and `remembered_shelf_lives`, kind + override, `version`) + `IfMatch.SetETag(response, version)`. 404 (`common.notFound`) when no stock for this household.
- Q6: `Where(threshold set && level in (low[, over]))` on the stored `level`.
- `IngredientStockRows` serves Q3, Q6 and E02.S08.T02.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

The summary (E02.S08); Q2/Q5 (T02)

## Subtasks

- [x] T03.1 `IngredientStockRows` projection
- [x] T03.2 `ListIngredientStocks` (Q3) + tests (total sums put away and not, unnormalized listed not summed, `q` in fr, `pantryId` filter, state)
- [x] T03.3 `GetIngredientStock` (Q4) + tests (ETag = version, 404 other household)
- [x] T03.4 `ListLowStock` (E02-OQ6) + tests (no threshold excluded, `includeOverstock`)
- [x] T03.5 Drift `none`, catalogue green

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress && pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -3` passes and prints `drift: none`.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodventory): ingredient stock queries (E02.S07.T03)`), stop.

Status: done

Report: Q3 `GET /v1/stock`, Q4 `GET /v1/stock/{ingredientId}` (ETag = version, 404 `common.notFound`) and Q6 `GET /v1/stock/low` on `IngredientStockRows` (SQL sums, stored `level`); `IFoodpediaCatalog.SearchIngredientIdsAsync` (P3, active ingredients only, cap 200) serves `q`; `StockItemQueries.FactsOrRetired` replaces `facts[id]` (unknown ingredient reads as retired).
Verified: 431 tests green (13 new), drift none, build 0 warnings, format clean.
Left: Q3 has no `name` sort (SQL cannot sort by Foodpedia names): keys `total`, `expiry` (default `expiry`); a stock with no items is not listed by Q3 but is by Q6; malformed `pantryId` is rejected in the endpoint (binder yields null).
