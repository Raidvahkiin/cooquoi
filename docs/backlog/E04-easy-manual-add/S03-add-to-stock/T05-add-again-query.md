# E04.S03.T05 — Q4 add again

## Goal

`GET /v1/products/history` lists the household's products by recency and frequency with the last pack size, so the webapp can offer "add again".

## Read only

- `dotnet/AGENTS.md` "Use cases" (queries, `SortMap`, `ToPageAsync`)
- [Market use cases](../../../contexts/market/use-cases.md) Q4
- `contracts/contexts/market/routes.tsp` `listProductHistory` (from T01)
- `dotnet/src/Cooquoi.Context.Market/Features/SearchProducts/` (from E04.S02.T04, projection and paging)

## Reference

- `Features/ListProductHistory/`: project `product_histories` joined to `products` for the current household (`AsNoTracking`, `Select` into a row type), order by `last_added_on` desc then `count` desc, `ToPageAsync`. `lastPackSize` = the product's current pack size.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

The Foodventory reaction (T04).

## Subtasks

- [x] T05.1 Endpoint + projection
- [x] T05.2 Tests: two adds of A and one of B → A first when added last; another household's history hidden; paging
- [x] T05.3 Commit `dotnet/generated/openapi.json`; drift `none`

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -5` reports none missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): add again query (E04.S03.T05)`), stop.

Status: done

Report: `GET /v1/products/history` in `Features/ListProductHistory/` (join product_histories x products, household-scoped, sort lastAddedOn,count desc, `q` filter reusing the search predicate because the list template declares `q`). 2 tests (order/count/pack size/household isolation, paging); `listProductHistory` added to OperationContractTests. Market 22, Platform 19, Architecture 49 green; drift passes; openapi.json regenerated. No migration.
