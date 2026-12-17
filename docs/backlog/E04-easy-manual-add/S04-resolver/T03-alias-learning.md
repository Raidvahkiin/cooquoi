# E04.S04.T03 — ProductAlias persistence; learning in C1 and C2

## Goal

ProductAlias aggregates are stored with a trigram index, and Market C1 (add to stock) and C2 (save products) learn each line's or product's typed `text` as a household alias, without touching any Product aggregate.

## Read only

- `dotnet/AGENTS.md` "Persistence"
- [Market domain model](../../../contexts/market/domain-model.md) MK5, "ProductAlias (aggregate root)", "Persistence notes"
- `dotnet/src/Cooquoi.Context.Market/Persistence/Configurations/ProductConfiguration.cs` (from E04.S02.T03: search text and GIN index)
- `dotnet/src/Cooquoi.Context.Market/Features/AddToStock/` (E04.S03.T04) and `Features/SaveProducts/` (E04.S02.T04)
- `dotnet/src/Cooquoi.Context.Market.Domain/ProductAliases/ProductAliasAggregate.cs` (from T02)

## Reference

- `product_aliases` is its own table and aggregate (`ProductAliasConfiguration`, not owned by `products`): unique `(scope_household_id, normalized_text)` (nulls not distinct for shared), GIN `gin_trgm_ops` on `normalized_text`; migration. Map the unique index to `common.concurrencyConflict` in `MarketModule.UniqueConstraints`.
- C1 and C2: for each line or product with `text`, the endpoint loads the household's alias for the normalized text and calls `ProductAliasAggregate.Learn` or `Repoint` (kept in a small shared service so each endpoint stays at R1), in the same transaction as the command. C1 learns for the line's existing `productId`; C2 for the saved product's id (new or edited). C1 never writes a Product aggregate.
- One request can hold two lines with the same normalized text ("Danette x4", "danette"): learn once per normalized text (last line wins), or the unique index fails the whole command. C1's alias rows commit with the Market save under the deferred Idempotency-Key (`IdempotencyCommitDeferral`, E04.S03): a failed save after the restock is retried safely (FV14), so do not move learning before the restock call.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

The resolve endpoint (T04); Q5 (T05).

## Subtasks

- [x] T03.1 Configuration + migration
- [x] T03.2 C1 and C2 learn aliases (shared service; endpoints load the existing alias by normalized text)
- [x] T03.3 Tests: C1 with `text` stores the alias, raises `ProductAliasLearned`, leaves the Product rows unchanged; C2 with `text` does the same for a new and an edited product; the same text for another product repoints the alias (one row); another household's alias untouched; two lines with the same normalized text in one C1 call store one alias

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): ProductAlias persistence and learning in C1 and C2 (E04.S04.T03)`), stop.

Status: done

Report: ProductAliasConfiguration + AddProductAliases migration (unique nulls-not-distinct index is raw SQL: EF cannot index a complex property), AliasLearner shared by C1/C2 (empty normalized text skipped, last line wins), 4 integration tests; Market tests 31 and full solution 585 green. Left: the `Text` XML docs of AddToStockLine/SaveProduct still say ignored (they feed openapi.json; fix with the contract task).
