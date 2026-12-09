# E04.S04.T03 — Alias persistence and learning in C1

## Goal

Product aliases are stored with a trigram index, and Market C1 learns each line's typed `text` as a household alias of the line's product.

## Read only

- `dotnet/AGENTS.md` "Persistence"
- [Market domain model](../../../contexts/market/domain-model.md) MK5, "Persistence notes"
- `dotnet/src/Cooquoi.Context.Market/Persistence/Configurations/ProductConfiguration.cs` (from E04.S02.T03: search text and GIN index)
- `dotnet/src/Cooquoi.Context.Market/Features/AddToStock/` (from E04.S03.T04)
- `dotnet/src/Cooquoi.Context.Market.Domain/Products/ProductAlias.cs` (from T02)

## Reference

- `product_aliases` owned by `products`: unique `(scope_household_id, normalized_text)` (nulls not distinct for shared), GIN `gin_trgm_ops` on `normalized_text`; migration. Map the unique index to `common.concurrencyConflict` in `MarketModule.UniqueConstraints`.
- C1: for each line with `text`, the domain call (E04.S03.T02's service) also calls `LearnAlias`. An alias of the same text on another household product moves (remove from the old product, add to the new), in the same transaction.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

The resolve endpoint (T04).

## Subtasks

- [ ] T03.1 Configuration + migration
- [ ] T03.2 C1 learns aliases (domain service + endpoint loads products holding the alias)
- [ ] T03.3 Tests: C1 with `text` stores the alias and raises `ProductAliasLearned`; the same text on another product moves it; another household's alias untouched

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): learn aliases on add to stock (E04.S04.T03)`), stop.

Status: todo

Report:
