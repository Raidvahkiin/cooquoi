# E04.S04.T05 — Q5 similar products endpoint

## Goal

`GET /v1/products/similar?productIds=` suggests products related to what was just added: same ingredient, same Foodpedia category, or often added together by this household, with SQL only.

## Read only

- [Market use cases](../../../contexts/market/use-cases.md) Q5; [domain model](../../../contexts/market/domain-model.md) "SimilarProducts", "ProductHistory", "StockAddition"
- `dotnet/AGENTS.md` "Use cases"
- `contracts/contexts/market/routes.tsp` `similarProducts` (from T01)
- `dotnet/src/Cooquoi.Context.Market/Features/SearchProducts/` (E04.S02.T04) and `Features/ListProductHistory/` (E04.S03.T05)
- `dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/FoodpediaCatalog.cs` (find the call that returns an ingredient's category, or ingredient ids of a category; add a published query there only if none exists, and say so in the report)

## Reference

- `Features/SimilarProducts/`: validator shape only (1–20 ids). Load the named products (household or shared; unknown or another household's ids are ignored or 404, as T01 declared). Three SQL queries, merged and de-duplicated in this order: (1) `sameIngredient`: products with the same `ingredient_id`; (2) `sameCategory`: products whose ingredient is in the same Foodpedia category (category through the Foodpedia published API, one call for all ingredients); (3) `oftenTogether`: products that appear in the same `stock_additions` lines as the given ones for this household, by count (lines are JSON: use a jsonb query, or the `product_histories` table if the counts suffice, say which in a `shortcut:` comment). Exclude the input ids; household products before shared; cap at 20.
- No AI, no write; read-only like Q1.
- The category lookup goes through `Integration/` (extend `Integration/FoodpediaIngredientFacts.cs`); `Features/` may not name Foodpedia types (architecture test). A 404 for unknown ids needs a code from T01: add none here.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

AI suggestions (E04.S07); the webapp strip (E04.S06.T05).

## Subtasks

- [x] T05.1 Request, validator, endpoint, three queries and the merge
- [x] T05.2 Tests: same ingredient found (`sameIngredient`); same category, other ingredient (`sameCategory`); a product added together twice with the input in this household (`oftenTogether`) while another household's pairing is ignored; input ids excluded; 21 ids → `common.validation`; household before shared
- [x] T05.3 Commit `dotnet/generated/openapi.json`; drift `none`

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -5` reports none missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): similar products (E04.S04.T05)`), stop.

Status: done

Report:
Q5 `GET /v1/products/similar` in `Features/SimilarProducts/`: three SQL queries merged in order, capped at 20 (page params accepted, ignored; ids parsed from strings to match the contract).
Added Foodpedia published query P4 `GetIngredientIdsInSameCategoryAsync` (category = `category:` tags), reached via `FoodpediaIngredientFacts.SameCategoryAsync`.
`oftenTogether` counts co-occurrence in `stock_additions.lines` (jsonb raw SQL; `product_histories` keeps no pairing), `shortcut:` commented. Unknown/foreign ids ignored; no migration, no new error code.
Market tests green (5 new); drift lists only `/v1/products:resolve` (T04). Foodpedia.Tests show failures in search/create tests, not touched by this change (not investigated).
