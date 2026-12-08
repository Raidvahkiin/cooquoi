# E04.S02.T04 — Endpoints C2, C3, Q2, Q3

## Goal

A household member creates, edits, searches and reads Product aggregates through `/v1/products`, as the contract from T01 says.

## Read only

- `dotnet/AGENTS.md` "Use cases", "Responses and HTTP semantics"
- [Market use cases](../../../contexts/market/use-cases.md) Q2, Q3, C2, C3
- `contracts/contexts/market/routes.tsp` (from T01)
- `dotnet/src/Cooquoi.Context.Foodpedia/Features/SearchIngredients/SearchIngredientsEndpoint.cs` and `IngredientSearch.cs:53-58`
- `dotnet/src/Cooquoi.Context.Foodventory/Features/` one create endpoint and one `:edit`-style replace action (`grep -rln 'IfMatch.Require' dotnet/src/Cooquoi.Context.Foodventory/Features`)
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/CurrentHousehold.cs`

## Reference

- C2 `Features/CreateProduct/`: validator (name 1–120, brand ≤ 60 shape only, R4), load ingredient facts through T03's adapter, one call `ProductAggregate.CreateForHousehold`, 201 `CreatedProduct`.
- C3 `Features/EditProduct/`: `LoadAsync` scoped to the household or shared (another household's → 404), `IfMatch.Require`, one `Edit` call, `SetETagAfterSave`.
- Q2 `Features/SearchProducts/`: copy `IngredientSearch.cs:53-58` (word similarity on `search_text`), filter `household_id = current or null`, household first then similarity, `ToPageAsync`. No `q` → household products by name.
- Q3 `Features/GetProduct/`: projection with `ingredientName` from `IFoodpediaCatalog.GetIngredientsAsync` in the `Accept-Language` locale; ETag.
- Tests: Foodventory endpoint tests through `dotnet/tests/Cooquoi.Testing/` (`Callers.cs`, `Problems.cs`).

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

C1, Q4 (E04.S03); Q1 resolve (E04.S04).

## Subtasks

- [ ] T04.1 C2 + tests (201, MK1/MK3 problems, Idempotency-Key replay)
- [ ] T04.2 C3 + tests (If-Match 428/412, shared → 422, other household → 404)
- [ ] T04.3 Q2 + tests (accent-insensitive "creme" finds "Crème", household before shared, another household's hidden)
- [ ] T04.4 Q3 + tests (ETag, 404)
- [ ] T04.5 Commit `dotnet/generated/openapi.json`; drift `none`

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -5` reports none missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): product endpoints (E04.S02.T04)`), stop.

Status: todo

Report:
