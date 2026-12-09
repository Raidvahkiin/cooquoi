# E04.S02.T04 — Endpoints C2 (save products), Q2, Q3

## Goal

A household member saves (creates or edits), searches and reads Product aggregates through `/v1/products`, as the contract from T01 says.

## Read only

- `dotnet/AGENTS.md` "Use cases", "Responses and HTTP semantics"
- [Market use cases](../../../contexts/market/use-cases.md) Q2, Q3, C2
- `contracts/contexts/market/routes.tsp` (from T01)
- `dotnet/src/Cooquoi.Context.Foodpedia/Features/SearchIngredients/SearchIngredientsEndpoint.cs` and `IngredientSearch.cs:53-58`
- `dotnet/src/Cooquoi.Context.Foodventory/Features/` one create endpoint and one If-Match endpoint (`grep -rln 'IfMatch.Require' dotnet/src/Cooquoi.Context.Foodventory/Features`)
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/CurrentHousehold.cs`

## Reference

- C2 `Features/SaveProducts/` (`POST /v1/products:save`): validator (1–50 items, name 1–120, brand ≤ 60, edits carry `version`: shape only, R4); a new id → `ProductAggregate.CreateForHousehold`, an existing id → `Edit` after a household-scoped load (another household's → 404, shared → 422, stale version rejected, MK10); ingredient facts through T03's adapter; one atomic save for the batch; replaying the same ids changes nothing. `text` is accepted and ignored here: the alias is learned in E04.S04.T03.
- Q2 `Features/SearchProducts/`: copy `IngredientSearch.cs:53-58` (word similarity on `search_text`), filter `household_id = current or null`, household first then similarity, `ToPageAsync`. No `q` → household products by name.
- Q3 `Features/GetProduct/`: projection with `ingredientName` from `IFoodpediaCatalog.GetIngredientsAsync` in the `Accept-Language` locale; ETag.
- Tests: Foodventory endpoint tests through `dotnet/tests/Cooquoi.Testing/` (`Callers.cs`, `Problems.cs`).

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

C1, Q4 (E04.S03); Q1 resolve, Q5, alias learning (E04.S04).

## Subtasks

- [x] T04.1 C2 create path + tests (batch of new products, MK1/MK3 problems, replay with the same ids)
- [x] T04.2 C2 edit path + tests (stale `version`, shared → 422, other household → 404, mixed create and edit batch, batch > 50 rejected)
- [x] T04.3 Q2 + tests (accent-insensitive "creme" finds "Crème", household before shared, another household's hidden)
- [x] T04.4 Q3 + tests (ETag, 404)
- [x] T04.5 Commit `dotnet/generated/openapi.json`; drift `none`

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -5` reports none missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): product endpoints (E04.S02.T04)`), stop.

Status: done

Report:
Added C2 `POST /v1/products:save`, Q2 `GET /v1/products` (trigram on `search_text`, household first) and Q3 `GET /v1/products/{id}` (ETag, localized ingredient name) in Market `Features/`, plus `Integration/CurrentHousehold` (Market now references Household) and `FoodpediaIngredientFacts.NamesAsync`.
Verified: Market tests 13/13, architecture 49/49, build and format clean, drift `none`; `dotnet/generated/openapi.json` committed.
Surprise: a stale edit `version` answers 412 `common.versionMismatch` (the error's kind), not 409 as the `saveProducts` contract doc comment says; contract text left as is. A duplicate id in one batch is a 400; a create with an existing id is 409, retired-ingredient 422 is coded but untested.
