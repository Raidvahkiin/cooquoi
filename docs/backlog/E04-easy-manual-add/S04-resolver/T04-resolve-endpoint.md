# E04.S04.T04 — Q1 resolve endpoint

## Goal

`POST /v1/products:resolve` returns, per typed line, the parsed quantity, the pack size hint, ranked candidates and follow-up `questions[]`, in a fixed number of queries per request, without writing.

## Read only

- `dotnet/AGENTS.md` "Use cases"
- `contracts/contexts/market/routes.tsp` `resolveProducts` (from T01)
- `dotnet/src/Cooquoi.Context.Market/Features/SearchProducts/` (trigram query, from E04.S02.T04)
- `dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/FoodpediaCatalog.cs:13,49` (`GetIngredientsAsync`, `SearchIngredientIdsAsync`)
- `dotnet/src/Cooquoi.Context.Market.Domain/Resolving/` (`CandidateRanking`, `FollowUpQuestions` from T02)

## Reference

- `Features/ResolveProducts/`: normalize all lines (T02); one query for exact aliases of all normalized texts (household + shared); per line without an exact alias, the trigram product search (household + shared, top 5) and `SearchIngredientIdsAsync(normalized, locale, 3)`; names through `GetIngredientsAsync` once; `CandidateRanking.Rank`. Pack sizes seen: one query of products by ingredient id for the ingredients involved (household products first, then shared), fed to `FollowUpQuestions.For`; ingredient names for choices from the same `GetIngredientsAsync` call. `shortcut:` comment if the per-line searches are sequential queries: batch them when lists of 50 get slow.
- Idempotency-Key not required (T01's opt-out).
- Foodpedia calls go through `Integration/` (extend `Integration/FoodpediaIngredientFacts.cs`); `Features/` may not name Foodpedia types (architecture test).
- Run after E04.S01.T03 (985-ingredient seed): tests assert on ingredients they name, never on the top N of the whole catalogue.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

AI fallback (E04.S07); webapp (E04.S06); Q5 (T05).

## Subtasks

- [x] T04.1 Request, validator (1–50 lines, 1–200 chars), endpoint
- [x] T04.2 Tests: alias exact hit (confidence 1); household alias beats shared; "creme fraiche" finds the "Crème fraîche" product; unknown product text → Foodpedia `newProduct` candidate (seed ingredient); gibberish → no candidates; quantity and hint parsed; ambiguous text → an ingredient question with candidate ingredients; known ingredient, no size → a pack size question listing household sizes before shared; settled alias hit → no questions; no row written
- [x] T04.3 Commit `dotnet/generated/openapi.json`; drift `none`

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -5` reports none missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): resolve typed lines (E04.S04.T04)`), stop.

Status: done

Report:
Q1 `POST /v1/products:resolve` in `Features/ResolveProducts/`; read-only, exempt from Idempotency-Key via `IdempotencyExempt` metadata (`OperationContract.ReadWithBody`). 9 tests; drift none; ingredient rank score 0.8 minus 0.1 per rank.
