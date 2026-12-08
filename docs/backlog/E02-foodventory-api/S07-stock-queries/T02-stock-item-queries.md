# E02.S07.T02 — Stock item queries Q2 and Q5

## Goal

`GET /v1/stock-items` (by pantry or `none`, `needsExpiry`, sorted, paged) and `GET /v1/stock-items/expiring` return `StockItemView`s for the caller's household. The views carry ingredient names in the `Accept-Language` locale and, for items with no pantry, a suggested pantry.

## Read only

- `dotnet/AGENTS.md` "Use cases" (queries, query strings, locale)
- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) Q2, Q5; [domain model](../../../contexts/foodventory/domain-model.md) "Expiry" (the last line: suggested pantry)
- `dotnet/src/Cooquoi.Context.Foodpedia/Features/SearchIngredients/IngredientSearch.cs:19`, `SearchIngredientsEndpoint.cs:20-39`, `SearchIngredients.cs:13`
- `dotnet/src/Cooquoi.Context.Foodventory/Persistence/Projections/StockItemViews.cs` (`StockItemView`, `StockItemViews.From`) and `StockState.cs`
- `dotnet/src/Cooquoi.Context.Foodventory/Persistence/Lookups/PantryLookup.cs` (`ListForHouseholdAsync`: the suggestion order, by name)
- `dotnet/src/Cooquoi.Context.Foodventory/Persistence/Configurations/IngredientStockConfiguration.cs` (column names)
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/FoodpediaFactsProvider.cs` (`GetAsync(ids, units, ct, locale)`)
- `dotnet/src/Cooquoi.Context.Foodventory.Domain/IngredientStocks/IngredientStockAggregate.Expiry.cs` (`EffectiveExpiryKind`)

## Reference

- Paths (ADR 0023): domain in `dotnet/src/Cooquoi.Context.Foodventory.Domain/` (IngredientStock aggregate split into `.Consumption`, `.Conversions`, `.Expiry`, `.Threshold` partials); domain tests in `dotnet/tests/Cooquoi.Context.Foodventory.Domain.Tests/`; integration tests in `dotnet/tests/Cooquoi.Context.Foodventory.Tests/`. Endpoints go in `Features/ListStockItems/` and `Features/ListExpiringStockItems/`.
- Endpoints copy `SearchIngredientsEndpoint`: a positional query record with `[FromQuery(Name=…)]`, `[AsParameters]`, a `SortMap<StockItemRow>` (`expiry` → `expires_on` nulls last, `added`, `name`), and `ToPageAsync`.
- `name` sort needs Foodpedia names, which are in another schema. Sort by name in memory only on the page, or drop the `name` key. Pick one, and say so in the report and in the contract doc (fix T01 if dropped).
- ADR 0024 read rule: project rows straight from `stock_items` joined to `ingredient_stocks` (expiry kind + override, version) with `AsNoTracking`; never load IngredientStock aggregates to read. Household scope (FV2) on every query (`HouseholdId` shadow property on items).
- Reuse, don't redo: add a row-based overload next to `StockItemViews.From` (same file) and make the aggregate-based one delegate to it, so writes (`StockState`) and reads build the same `StockItemView` (R2). Names and recommended storage for the page's ingredient ids come from one `FoodpediaFactsProvider.GetAsync` call in the `Accept-Language` locale. The suggested pantry uses the household's pantries in `PantryLookup.ListForHouseholdAsync` order (a small per-request list; a projection of id + storage in the same order is fine too).
- Effective kind = `ExpiryKindOverride ?? ExpiryKind` (domain `EffectiveExpiryKind`). `StockItemViews.From` currently uses `stock.ExpiryKind`; switch it to the effective kind and cover it with a test (an override to `longLife` clears `expiryMissing`).
- `expiryMissing` = effective kind ≠ `longLife` and no expiry. `expiryUnusual` = false (E02-OQ8). `stockVersion` = the stock's `version`.
- Q5: `expires_on <= today + withinDays`, plus `expires_on >= today` unless `includeExpired`, plus effective kind ≠ `longLife`. Order by `expires_on`, then `added_on`. "Today" comes from `TimeProvider`.
- Rule source (R2): no business rule is rewritten in SQL here except the effective-kind coalesce and the window filter, which are plain column comparisons.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Q3, Q4, Q6 (T03); the summary (E02.S08)

## Subtasks

- [x] T02.1 `StockItemRow` projection and `SortMap`
- [x] T02.2 `ListStockItems` endpoint + tests (`pantryId=<id>`, `none` with suggested pantry, `needsExpiry`, sorts, paging, FV2)
- [x] T02.3 `ListExpiringStockItems` endpoint + tests (window default 3, expired in/out, longLife excluded, missing expiry excluded; fake `TimeProvider` if the fixture offers one, else dates relative to today)

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Foodventory.Tests -v q --no-progress` is green. Drift lists only the T03 operations.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodventory): stock item queries (E02.S07.T02)`), stop.

Status: done

Report:
Q2 `GET /v1/stock-items` and Q5 `/v1/stock-items/expiring` added (rows from tables, `StockItemQueries`, one Foodpedia call per page, suggested pantry); `StockItemViews` now has a row overload (aggregate one delegates) and uses the effective expiry kind.
`name` sort decision: dropped (names are in Foodpedia's schema); contract docs and use-cases Q2 fixed. `q` is accepted and ignored (the shared list contract declares it); `-expiry` puts missing dates first (Postgres).
Verified: Foodventory tests 126 green (solution 422), build 0 warnings, format clean, drift lists only listStock, getIngredientStock, listLowStock. Platform operation-id test updated.
