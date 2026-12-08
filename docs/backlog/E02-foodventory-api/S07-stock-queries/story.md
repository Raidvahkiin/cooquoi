# E02.S07 — Stock queries

## Goal

A household member reads their stock five ways: by pantry (including "to put away", `pantryId=none`), by ingredient with totals, one ingredient in detail, expiring soon, and low stock (Q2–Q6). Everything is scoped to their household and projected straight from the tables.

## Acceptance

- [x] Q2 `GET /v1/stock-items` (`pantryId` = id or `none`, `needsExpiry?`, `sort` = `expiry` | `added` (no `name`: names live in Foodpedia), paging) → `Page<StockItemView>`. `pantryId=none` lists only items with no pantry, each with a `suggestedPantryId`: the household's first Pantry aggregate whose storage matches the recommended storage, else none. `needsExpiry=true` lists only `printed` / `estimated` items with no expiry.
- [x] Q3 `GET /v1/stock` (`q?`, `pantryId?`, paging) → `Page<IngredientStockView>`:
  - `total` (base unit, put away or not), `unnormalized[]`, `earliestExpiry`, `missingExpiryCount`, `state`.
  - `q` matches the ingredient name in the `Accept-Language` locale. The ids come from Foodpedia P1/search; see the T03 Lookup.
- [x] Q4 `GET /v1/stock/{ingredientId}` → items per pantry and with none, total, threshold, household conversions, effective kind + override, remembered shelf lives, `version` + ETag.
- [x] Q5 `GET /v1/stock-items/expiring` (`withinDays` default 3, `includeExpired` default true, paging) → ordered by expiry; never `longLife`; missing expiry excluded.
- [x] Q6 `GET /v1/stock/low` (`includeOverstock?`, paging) → only ingredients with a threshold, in low (or over) state.
- [x] FV2: no query returns another household's data. Sort keys go through a `SortMap`. Drift `none`.

## Context

- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) "Queries"
- [Foodventory domain model](../../../contexts/foodventory/domain-model.md) "Expiry" (suggested pantry), "Threshold", "Persistence notes" (indexes)
- `dotnet/src/Cooquoi.Context.Foodpedia/Features/SearchIngredients/` (`IngredientSearch.cs:19`, `SearchIngredientsEndpoint.cs:20-39`, `SearchIngredients.cs:13`)
- Open questions E02-OQ5, E02-OQ7, E02-OQ8 ([epic](../epic.md#open-questions))

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-contract-queries.md) | Contract: stock queries Q2–Q6 | done | E02.S06 | yes | subagent (sonnet) |
| [T02](T02-stock-item-queries.md) | Stock item queries Q2 and Q5 | done | T01 | no | subagent (sonnet) |
| [T03](T03-ingredient-stock-queries.md) | Ingredient stock queries Q3, Q4 and Q6 | done | T02 | no | subagent (sonnet) |

T02 and T03 share the name lookup and `dotnet/generated/openapi.json`, so they run in order.

## Summary

Q2–Q6 are live, household-scoped (FV2), projected from the tables with `AsNoTracking`, `SortMap`, `ToPageAsync` (ADR 0024). R2: `total` = SUM(`normalized_amount`) like `IngredientStockAggregate.Total`, `state` = the stored `level`, effective kind = override ?? kind; reads and write responses share the row-based `StockItemViews.From`.
No `name` sort (names live in Foodpedia); `q` on Q3 uses the new `IFoodpediaCatalog.SearchIngredientIdsAsync` (all statuses, best 200). `q` is ignored on Q2/Q5/Q6 (shared `ListOperation` template).
Review fixes (7a2b8cf): Q4 effective kind, Q3 `pantryId` validator, sort-key docs, retired ingredients searchable, 401/FV2 tests.
Left: Q5 "today" is the UTC day (shortcut comment); no test pins the `FactsOrRetired` fallback; `expiryUnusual` (E02-OQ8) still false.
