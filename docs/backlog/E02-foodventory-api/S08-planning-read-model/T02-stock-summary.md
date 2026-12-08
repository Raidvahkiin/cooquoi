# E02.S08.T02 — `GetStockSummary` / `GetStock` in-process and over HTTP

## Goal

`Cooquoi.Context.Foodventory/PublicApi/` publishes `GetStockSummary(householdId, asOf, expiringWithinDays = 3)` and `GetStock(householdId, ingredientIds)`, following the Foodpedia `PublicApi/` convention. `GET /v1/stock/summary` returns the same model for the caller's household.

## Read only

- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) "Read model (in-process query)"
- [ADR 0005](../../../architecture/adr/0005-ai-suggestions-token-strategy.md) "Decision" §6
- `dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/` (convention, from E02.S01.T04)
- `dotnet/src/Cooquoi.Context.Foodventory/Features/Shared/IngredientStockRows.cs`, `Features/ListIngredientStocks/` (from E02.S07.T03)
- `dotnet/AGENTS.md` "Use cases" (queries)

## Reference

- One projection, reused: build entries from `IngredientStockRows` plus two SQL aggregates per ingredient:
  - `expiringAmount`: sum of `normalized_amount` where `expires_on <= asOf + window` and the kind is not `longLife`.
  - `unknownExpiryAmount`: sum where `expires_on IS NULL` and the kind is not `longLife`.
- `code` comes from Foodpedia P1 (one call for all ids).
- `stateHash`: SHA-256 over the ordered `(ingredient_stock_id, version)` pairs of the household, hex. Any write bumps a version, so the hash follows (`AggregateSaveInterceptor`).
- In-process records are `PublicApi` types (primitives + SharedKernel). The HTTP endpoint `Features/GetStockSummary/` maps them 1:1 to the contract DTO with `asOf` = today (`TimeProvider`).
- `state` is the stored `Level` of the IngredientStock aggregate (ADR 0024 R2): never recompute it in the query. The query stays in the application project, not in `Cooquoi.Context.Foodventory.Domain` (ADR 0023).
- Planning does not exist yet, so the published API is tested directly and through the endpoint.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Planning & Suggestion code; the cache itself; verification (T03)

## Subtasks

- [x] T02.1 `PublicApi` records, `GetStockSummary`, `GetStock`, registration
- [x] T02.2 Tests: totals with items in and out of pantries; expiring vs unknown vs longLife; unnormalized listed not summed; threshold-only ingredient listed with total 0; `stateHash` stable on read and changed after a consume; `GetStock` subset; FV2
- [x] T02.3 `GetStockSummary` endpoint + test (same JSON as in-process for the caller)
- [x] T02.4 Drift `none`, catalogue green; `dotnet format`

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress && dotnet format dotnet/Cooquoi.slnx --verify-no-changes && pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -3` passes and prints `drift: none`.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodventory): stock summary for Planning (E02.S08.T02)`), stop.

Status: done

Report:
Added `PublicApi/` (`IFoodventoryStock`, `FoodventoryStock`, `StockSummary*` records, scoped in the module) and `Features/GetStockSummary/` (`GET /v1/stock/summary`, returns the in-process record as is); `FoodpediaFactsProvider.GetCodesAsync` for P1 codes.
`GetStockAsync` also takes `asOf` and the window (the entry carries `expiringAmount`). Entries cover stocks with items or a threshold; `stateHash` = SHA-256 over all household `(stock id, version)`.
Verified: `dotnet test` 444 green, `dotnet format` clean, drift none; `OperationContractTests` expected ids gained `getStockSummary`.
