# E04.S03 — Add to stock: StockAddition, synchronous Foodventory restock

## Goal

A household member adds products to stock in one call (Market C1). The Market context records a StockAddition aggregate and the ProductHistory aggregates, and calls the Foodventory published command `IFoodventoryStock.RestockAsync` (ingredient lines only, `source = market`, `sourceRef` = the stock addition id) from its `Integration/` adapter. Foodventory saves first, then Market; a retry of C1 with the same id restocks once (FV14). Market references Foodventory and Foodpedia, Foodventory never references Market (ADR 0026). The household sees its products again by recency and frequency (Q4).

## Acceptance

- [x] C1 `POST /v1/products:add-to-stock` (client `id` = the stock addition id = `sourceRef`, `occurredOn?`, Idempotency-Key): lines by existing `productId` only, never creating or editing a product (the client calls C2 first); MK7 (1–50 lines each an existing visible product, quantity > 0 default 1, `occurredOn` today to 7 days back), MK8 (amount = quantity × pack size, else quantity `pack`), MK4 (no or retired ingredient → `notStocked` with the reason), MK9 (only the lines that have an ingredient go to the restock, no call when none has one). Response: each line's ingredient line or `notStocked`, and the `StockState` of the restocked ingredients. C1 response carries `StockState`; retrying C1 with the same id restocks once.
- [x] No integration event. `Cooquoi.Context.Market/Integration/FoodventoryRestockGateway` calls `IFoodventoryStock.RestockAsync(householdId, occurredOn, lines[ingredientId, amount, unit, expiry?], source, sourceRef)`; no product id or name crosses.
- [x] Foodventory: `StockSourceType.Receipt` renamed `Market`, stored `receipt` values migrated; `RestockAsync` is a published command (load, one domain call, `SaveChangesAsync` itself, plain records back) with item ids derived from `sourceRef` + line index; the same `sourceRef` twice adds nothing (FV14); a unit with no conversion stays unnormalized.
- [x] An unknown or invisible (another household's) product id is rejected as the contract says (404), nothing written.
- [x] Integration test through the C1 endpoint (both contexts in the same test host): Market rows and Foodventory stock (no pantry, `source = market`) exist; a retry with the same id changes nothing.
- [x] Q4 `GET /v1/products/history`: the household's products by recency and frequency, with the last pack size, paged.
- [x] Domain tests `MK4_…`, `MK7_…`–`MK9_…`, `FV14_…`; drift `none`; error-catalogue test green.

## Context

- [ADR 0025](../../../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md) Decision §3–§5
- [Market domain model](../../../contexts/market/domain-model.md) "ProductHistory", "StockAddition", "IngredientLine", MK4, MK7–MK9, MK10 (C2 is E04.S02); [use cases](../../../contexts/market/use-cases.md) C1, Q4
- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) S1, "Published commands"; [domain model](../../../contexts/foodventory/domain-model.md) FV14
- [ADR 0026](../../../architecture/adr/0026-context-reference-direction.md) Decision; `dotnet/AGENTS.md` "Published command"
- [ADR 0024](../../../architecture/adr/0024-offline-server-authority.md) Decision §7–§8

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-contract-add-to-stock.md) | Contract: C1 add to stock, Q4 add again | done | E04.S02 | yes | s03-t01 |
| [T02](T02-stock-addition-domain.md) | StockAddition and ProductHistory aggregates (MK4, MK7–MK9) | done | E04.S02 | yes | s03-t02 |
| [T03](T03-foodventory-restock-command.md) | Foodventory published `RestockAsync`, `Receipt` → `Market` rename, FV14 | done | E04.S02 | yes | s03-t03 |
| [T04](T04-add-to-stock-endpoint.md) | C1 endpoint, persistence, synchronous restock through the gateway | done | T01, T02, T03 | no | subagent sonnet → opus (blocked on PublicApi types) |
| [T05](T05-add-again-query.md) | Q4 add again | done | T04 | yes | s03-t05 |

T03 (Foodventory files) is parallel-safe with T01 and T02; T05 (`Cooquoi.Context.Market/Features/ListProductHistory/`) touch disjoint files.

## Summary

Market C1 `POST /v1/products:add-to-stock` records a StockAddition (MK4, MK7–MK9 in the domain, through `StockAdding.Add`). It then calls the Foodventory context's published `IFoodventoryStock.RestockAsync` synchronously (`source = market`, FV14 derived ids, replay-safe), and returns the published `StockState` records, which now live in `Foodventory.PublicApi`. The Idempotency-Key commits with the Market save (`IdempotencyCommitDeferral`), so a same-key retry after a failed Market save restocks once (ADR 0025 §5). Q4 `GET /v1/products/history` lists add-again candidates. Migrations: S02 `InitialMarket` is unchanged, with `AddStockAdditions` on top. Reviewed with dotnet-review; fixed in ce28fbf. The gateway still builds the response in `Integration/`, because the architecture rule forbids `Features/` from naming another context's types. Commits: f7c108b, 578ed32, 180402a, f6d7764, 391c91c, a037063, ce28fbf.
