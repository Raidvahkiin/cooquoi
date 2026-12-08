# E04.S03 — Add to stock: StockAddition, `IngredientsAcquired`, Foodventory restock

## Goal

A household member adds products to stock in one call (Market C1). The Market context records a StockAddition aggregate and the ProductHistory aggregates, and publishes `IngredientsAcquired` with ingredient lines only through the outbox. The Foodventory context restocks once per event with `source = market`. The household sees its products again by recency and frequency (Q4).

## Acceptance

- [ ] C1 `POST /v1/products:add-to-stock` (client `id` = `eventId`, `occurredOn?`, Idempotency-Key): lines by `productId` or `newProduct`; MK7 (1–50 lines, quantity > 0 default 1, `occurredOn` today to 7 days back), MK8 (amount = quantity × pack size, else quantity `pack`), MK4 (no or retired ingredient → `notStocked` with the reason), MK9 (one `IngredientsAcquired` with only the lines that have an ingredient, none when no line has one; replaying the same `id` changes nothing). Response: each line's ingredient line or `notStocked`, ids of created products.
- [ ] `IngredientsAcquired` `{ eventId, householdId, occurredOn, lines[]: ingredientId, amount, unit, expiry? }` in `Cooquoi.Context.Market/PublicApi/Events/`; no product id or name.
- [ ] Foodventory: `StockSourceType.Receipt` renamed `Market`, stored `receipt` values migrated; the handler maps the event to one restock call (R3) with item ids derived from `eventId` + line index; applying the same event twice adds nothing (FV14); a unit with no conversion stays unnormalized.
- [ ] Integration test across both contexts (Wolverine tracked session): C1 → the items exist with no pantry and `source = market`.
- [ ] Q4 `GET /v1/products/history`: the household's products by recency and frequency, with the last pack size, paged.
- [ ] Domain tests `MK4_…`, `MK7_…`–`MK9_…`, `FV14_…`; drift `none`; error-catalogue test green.

## Context

- [ADR 0025](../../../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md) Decision §3–§5
- [Market domain model](../../../contexts/market/domain-model.md) "ProductHistory", "StockAddition", "IngredientLine", MK4, MK7–MK9; [use cases](../../../contexts/market/use-cases.md) C1, Q4
- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) S1, "Events consumed"; [domain model](../../../contexts/foodventory/domain-model.md) FV14
- [ADR 0024](../../../architecture/adr/0024-offline-server-authority.md) Decision §7–§8

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-contract-add-to-stock.md) | Contract: C1 add to stock, Q4 add again | todo | E04.S02 | yes | |
| [T02](T02-stock-addition-domain.md) | StockAddition and ProductHistory aggregates (MK4, MK7–MK9) | todo | E04.S02 | yes | |
| [T03](T03-add-to-stock-endpoint.md) | C1 endpoint, persistence, `IngredientsAcquired` through the outbox | todo | T01, T02 | no | |
| [T04](T04-foodventory-reaction.md) | Foodventory reaction: `source = market`, FV14, cross-context test | todo | T03 | yes | |
| [T05](T05-add-again-query.md) | Q4 add again | todo | T03 | yes | |

T04 (Foodventory files) and T05 (`Cooquoi.Context.Market/Features/ListProductHistory/`) touch disjoint files.

## Summary
