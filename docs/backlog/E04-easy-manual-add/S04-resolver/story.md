# E04.S04 — Text resolver: normalizer, aliases, Q1 resolve, alias learning

## Goal

The Market context turns typed lines ("lait entier Auchan 1L", "Danette x4", "3 tomates") into a parsed quantity, a pack size hint and ranked candidates, cheapest first: alias → trigram products (household, then shared) → Foodpedia ingredient ("new product for ingredient X"). It never writes; C1 learns the confirmed text as an alias, so the next add is exact.

## Acceptance

- [ ] MK5 `TextNormalizer`: lower case, no accents, single spaces, quantity tokens (`1l`, `x4`, `500 g`, `3` in front) removed and returned as quantity / pack size hint; domain tests `MK5_…`.
- [ ] Q1 `POST /v1/products:resolve` (a read with a body, ≤ 50 lines): per line the parsed quantity, the pack size hint, ranked candidates (product, or new product for an ingredient) with a confidence; no write (no event, no row).
- [ ] Ranking: an exact alias wins; a household alias wins over a shared one (MK5); trigram product hits before Foodpedia ingredient hits; no candidate → empty list (the AI fallback is E04.S07).
- [ ] C1 learns `text` as a household alias of the line's product (`ProductAliasLearned`); unique `(scope_household_id, normalized_text)`, a new text for the same alias moves it.
- [ ] Drift `none`; error-catalogue test green.

## Context

- [Market domain model](../../../contexts/market/domain-model.md) MK5, "Domain services", "Persistence notes"; [use cases](../../../contexts/market/use-cases.md) Q1, C1
- `dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/FoodpediaCatalog.cs:49` (`SearchIngredientIdsAsync`)
- `dotnet/src/Cooquoi.Context.Foodpedia/Features/SearchIngredients/IngredientSearch.cs:53-58`

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-contract-resolve.md) | Contract: Q1 resolve | todo | E04.S03 | yes | |
| [T02](T02-normalizer-and-ranking.md) | TextNormalizer (MK5), ProductAlias, candidate ranking | todo | E04.S03 | yes | |
| [T03](T03-alias-learning.md) | Alias persistence and learning in C1 | todo | T02 | no | |
| [T04](T04-resolve-endpoint.md) | Q1 resolve endpoint | todo | T01, T03 | no | |

## Summary
