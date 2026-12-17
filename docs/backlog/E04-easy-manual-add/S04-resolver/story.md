# E04.S04 — Text resolver: normalizer, ProductAlias aggregate, Q1 resolve with questions, alias learning, Q5 similar products

## Goal

The Market context turns typed lines ("lait entier Auchan 1L", "Danette x4", "3 tomates") into a parsed quantity, a pack size hint and ranked candidates, cheapest first: alias → trigram products (household, then shared) → Foodpedia ingredient ("new product for ingredient X"). For a line it cannot settle it returns follow-up `questions[]` (which ingredient, which pack size, how many) with choices built from data. It never writes; C1 and C2 learn the confirmed text as an alias (ProductAlias aggregate, apart from Product), so the next add is exact. Q5 suggests similar products for what was just added.

## Acceptance

- [ ] MK5 `TextNormalizer`: lower case, no accents, single spaces, quantity tokens (`1l`, `x4`, `500 g`, `3` in front) removed and returned as quantity / pack size hint; domain tests `MK5_…`.
- [ ] Q1 `POST /v1/products:resolve` (a read with a body, ≤ 50 lines): per line the parsed quantity, the pack size hint, ranked candidates (product, or new product for an ingredient) with a confidence, and `questions[]` for what is missing; no write (no event, no row).
- [ ] Ranking: an exact alias wins; a household alias wins over a shared one (MK5); trigram product hits before Foodpedia ingredient hits; no candidate → empty list (the AI fallback is E04.S07).
- [ ] Follow-up questions: per unresolved line, which ingredient (candidate ingredients), which pack size (pack sizes seen for the chosen ingredient, household products first, then shared), how many; every choice built from data, none invented; none for a line settled by an exact alias.
- [ ] `ProductAlias` is its own aggregate (`product_aliases`, unique `(scope_household_id, normalized_text)`). C1 and C2 learn `text` as a household alias of the line's or product's id (`ProductAliasLearned`); the same text for another product is repointed, not duplicated; neither command changes a Product aggregate to do it.
- [ ] Q5 `GET /v1/products/similar?productIds=` (1–20 ids): same ingredient, same Foodpedia category, often added together in this household's stock additions; SQL only, no AI.
- [ ] Drift `none`; error-catalogue test green.

## Context

- [Market domain model](../../../contexts/market/domain-model.md) MK5, MK7, MK10, "ProductAlias", "Domain services" (`ProductResolver`, `SimilarProducts`), "Persistence notes"; [use cases](../../../contexts/market/use-cases.md) Q1, Q5, C1, C2
- `dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/FoodpediaCatalog.cs:49` (`SearchIngredientIdsAsync`)
- `dotnet/src/Cooquoi.Context.Foodpedia/Features/SearchIngredients/IngredientSearch.cs:53-58`

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-contract-resolve.md) | Contract: Q1 resolve with questions, Q5 similar | done | E04.S03 | yes | subagent s04-t01 |
| [T02](T02-normalizer-and-ranking.md) | TextNormalizer (MK5), ProductAlias aggregate, candidate ranking, follow-up questions | done | E04.S03 | yes | subagent s04-t02 |
| [T03](T03-alias-learning.md) | ProductAlias persistence; learning in C1 and C2 | done | T02 | no | subagent s04-t03 |
| [T04](T04-resolve-endpoint.md) | Q1 resolve endpoint with questions | doing | T01, T03, E04.S01.T03 | no | subagent s04-t04 |
| [T05](T05-similar-products.md) | Q5 similar products endpoint | done | T01, E04.S03.T04 | yes | subagent s04-t05 |

Error codes and their translations belong to T01 alone (direction check 2026-12-17: parallel contract and domain workers collided on them in S02/S03). T02–T05 reuse what T01 declared; a worker that needs a new code stops and reports. Every Foodpedia call (T04 ingredient search and names, T05 categories) goes through Market `Integration/` (extend `FoodpediaIngredientFacts`), never from `Features/`: the architecture test `Only_Integration_reaches_into_another_context` fails otherwise.

## Summary

State (2026-12-17, parent handover): T01 (3dcc181), T02 (4cd4c47, d8b3b3f) and T05 (99de60f) are merged on main; 581 .NET tests green. Next: T03, then T04, then the review, cleanup and close. Notes for the workers:
- T01: `resolveProducts` is a read-only POST without `Idempotency-Key`, so T04 must exempt `/v1/products:resolve` from `IdempotencyMiddleware`. No new error codes.
- T02: a leading bare number counts as a quantity only up to 99 ("1664 blonde" keeps its text); "1664 × 6" still reads 1664 as a count. Accents are stripped with a fixed table, because the repo uses `InvariantGlobalization` (`shortcut:` comment).
- T03: add a NEW migration (Market already has `InitialMarket` + `AddStockAdditions`; folding them waits for a user-approved DB reset, see `debt.md`).
- T05: adds `IFoodpediaCatalog.GetIngredientIdsInSameCategoryAsync`; oftenTogether is a raw jsonb query on `stock_additions` (`shortcut:` comment).
