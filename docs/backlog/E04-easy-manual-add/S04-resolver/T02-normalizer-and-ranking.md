# E04.S04.T02 — TextNormalizer (MK5), ProductAlias aggregate, candidate ranking, follow-up questions

## Goal

Pure domain code normalizes a typed line and extracts its quantity tokens, holds the ProductAlias aggregate, ranks resolver candidates and builds follow-up questions, with tests named after MK5.

## Read only

- [Market domain model](../../../contexts/market/domain-model.md) MK5, MK7, "ProductAlias (aggregate root)", "Domain services" (`TextNormalizer`, `ProductResolver`), "Offline"
- `dotnet/AGENTS.md` "Domain"
- `dotnet/src/Cooquoi.Context.Market.Domain/Products/ProductAggregate.cs`
- `dotnet/src/Cooquoi.SharedKernel/Unit.cs:9-40` (unit codes to recognise)

## Reference

- `Resolving/TextNormalizer.Normalize(string text)` → `NormalizedText { Text, decimal? Quantity, PackSize? Hint }`: `x4`/`4x`/leading `3` → quantity; `1l`, `1 L`, `500g`, `500 g`, `6x1l` (quantity 6, hint 1 l) → pack size hint with `Unit.FromCode`; lower case, strip accents (`string.Normalize(FormD)` minus non-spacing marks), collapse spaces. Never guess beyond these tokens.
- `ProductAliases/ProductAliasAggregate` (its own aggregate root, scope household or shared, not part of `ProductAggregate`): `Learn(ProductAliasId id, ProductScope scope, NormalizedText text, ProductId productId)` raises `ProductAliasLearned`; `Repoint(ProductId)` for an existing alias of the same text (the product itself never changes).
- `Resolving/CandidateRanking.Rank(aliasHits, productHits, ingredientHits)`: alias (household before shared) confidence 1; product hits by similarity, household first; ingredient hits as `newProduct` candidates below products; max 5 per line. Pure: the endpoint (T04) feeds it.
- `Resolving/FollowUpQuestions.For(line, candidates, packSizesSeen)`: ingredient question when several candidate ingredients or none settled; pack size question once an ingredient is known and no hint was parsed, choices = `packSizesSeen` (household products first, then shared, distinct); quantity question when none parsed; none for an exact alias hit. Choices come only from the inputs. Pure and deterministic, so it also runs on the phone (domain-model "Offline").

## Skills

`dotnet-domain`, `dotnet-test`

## Model

opus

## Out of scope

Persistence and learning of aliases (T03); queries and endpoint (T04).

## Subtasks

- [ ] T02.1 `TextNormalizer` + tests `MK5_…` (accents, spaces, each token form, "Danette x4", "lait entier Auchan 1L", "3 tomates", text with no token)
- [ ] T02.2 `ProductAliasAggregate` (`Learn`, `Repoint`) + event; tests: a household alias and a shared alias can share a text; repointing keeps one alias per (scope, text)
- [ ] T02.3 `CandidateRanking` + tests (alias wins, household before shared, products before ingredients, cap)
- [ ] T02.4 `FollowUpQuestions` + tests (alias hit → none; several ingredients → ingredient question; ingredient known without hint → pack sizes household first then shared; quantity missing; choices never invented)

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Domain.Tests -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): text normalizer, alias aggregate, ranking and questions (E04.S04.T02)`), stop.

Status: todo

Report:
