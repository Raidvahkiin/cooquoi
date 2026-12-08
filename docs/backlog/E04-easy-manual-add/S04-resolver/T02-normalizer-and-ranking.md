# E04.S04.T02 — TextNormalizer (MK5), ProductAlias, candidate ranking

## Goal

Pure domain code normalizes a typed line and extracts its quantity tokens, holds product aliases, and ranks resolver candidates, with tests named after MK5.

## Read only

- [Market domain model](../../../contexts/market/domain-model.md) MK5, "Domain services" (`TextNormalizer`, `ProductResolver`)
- `dotnet/AGENTS.md` "Domain"
- `dotnet/src/Cooquoi.Context.Market.Domain/Products/ProductAggregate.cs`
- `dotnet/src/Cooquoi.SharedKernel/Unit.cs:9-40` (unit codes to recognise)

## Reference

- `Resolving/TextNormalizer.Normalize(string text)` → `NormalizedText { Text, decimal? Quantity, PackSize? Hint }`: `x4`/`4x`/leading `3` → quantity; `1l`, `1 L`, `500g`, `500 g`, `6x1l` (quantity 6, hint 1 l) → pack size hint with `Unit.FromCode`; lower case, strip accents (`string.Normalize(FormD)` minus non-spacing marks), collapse spaces. Never guess beyond these tokens.
- `Products/ProductAlias` (owned by `ProductAggregate`, scope household or shared): `ProductAggregate.LearnAlias(NormalizedText, HouseholdId)` raises `ProductAliasLearned`.
- `Resolving/CandidateRanking.Rank(aliasHits, productHits, ingredientHits)`: alias (household before shared) confidence 1; product hits by similarity, household first; ingredient hits as `newProduct` candidates below products; max 5 per line. Pure: the endpoint (T04) feeds it.

## Skills

`dotnet-domain`, `dotnet-test`

## Model

opus

## Out of scope

Persistence of aliases (T03); queries and endpoint (T04).

## Subtasks

- [ ] T02.1 `TextNormalizer` + tests `MK5_…` (accents, spaces, each token form, "Danette x4", "lait entier Auchan 1L", "3 tomates", text with no token)
- [ ] T02.2 `ProductAlias` + `LearnAlias` + event; test that a household alias and a shared alias can share a text
- [ ] T02.3 `CandidateRanking` + tests (alias wins, household before shared, products before ingredients, cap)

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Domain.Tests -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): text normalizer and candidate ranking (E04.S04.T02)`), stop.

Status: todo

Report:
