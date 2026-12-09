# ADR 0025 — Market owns products and restocks the Foodventory context with ingredient lines only

- **Status**: Accepted
- **Date**: 2026-12-08 (revised 2026-12-09: synchronous published command instead of an event)

## Context

Adding stock must take little input. People type what is on the pack ("lait entier Auchan 1L", "Danette x4", "Babybel") or scan it, not an ingredient name. The Foodventory context, recipes and suggestions work on **ingredients** (Foodpedia), never on products. The [context map](../../business/context-map.md) put products in the Market context (after MVP) and had Receipt Scanning publish `ReceiptScanned` straight to the Foodventory context.

A receipt is only one convenient way to add products; adding a product needs no purchase. The question is which context knows products, and how a product added by the user becomes stock without the Foodventory context learning what a product is.

## Decision

1. **The Foodventory context stores ingredients only.** It has no product, brand, barcode or price, now or later. Recipes and suggestions stay ingredient-based.
2. **The Market context owns products**: the catalogue (product → ingredient and pack size, brand, barcode, aliases), the text resolver ("Danette x4" → product and quantity), the household's product history and, later, vendors and price observations. A product with no ingredient (snack, non-food) is valid in the Market context and never reaches stock.
3. **The Foodventory context publishes a restock command in its own language**: `IFoodventoryStock.RestockAsync(householdId, occurredOn, lines[]: ingredientId, amount, unit, expiry?, source, sourceRef)` in its `PublicApi/`, returning the new `StockState`. Its implementation is application code: load, one domain call (S1), save ([ADR 0024](0024-offline-server-authority.md) R1 without HTTP). It is idempotent on `sourceRef` (FV14): stock item ids derive from `sourceRef` and the line index.
4. **Saving a product and adding to stock are separate Market commands**: C2 saves new or changed products only; C1 adds **existing** products to stock, optionally, and never creates or edits a product ([Market use cases](../../contexts/market/use-cases.md)). In C1 the Market context computes each line's ingredient line (MK8), calls `RestockAsync` **synchronously** from its `Integration/` adapter with `source = market` and `sourceRef` = the stock addition id, then saves its own data (addition, history, aliases). The response returns the lines and the `StockState`. No product id or name crosses the boundary.
5. **Order and failure.** The Foodventory context saves first, the Market context second, each in its own schema; there is no transaction across them. If the Market save fails, retrying C1 (same `Idempotency-Key` and addition id) is safe because the restock is idempotent. Errors from the restock (unknown ingredient, unit) reach the user in the same response.
6. **The direct ingredient add stays** a Foodventory command (S1), for what is not a product (loose vegetables) and for one-tap adds.
7. **Receipts become an input of the Market context**, not a context that writes stock: a scanned receipt proposes product lines (and price observations), the user confirms, and the same Market C1 runs. `ReceiptScanned` → Foodventory is removed from the map.
8. **Reference direction**: Market references Foodventory and Foodpedia; the Foodventory context never references Market ([ADR 0026](0026-context-reference-direction.md)).

## Consequences

- The Foodventory `PublicApi` gains its first published **command**; `dotnet/AGENTS.md` describes `PublicApi` as published queries and commands.
- The Foodventory context gains a `market` restock source (code: `StockSourceType.Receipt` becomes `Market`); its domain does not change.
- The Market context moves before the MVP for its product part; vendors and prices stay with roadmap step 3.
- Offline (ADR 0024): the phone queues only Market C1; the phone's application layer calls the local restock function directly, the server replays C1, which restocks again idempotently.
- A stock correction after the add is made in the Foodventory context. Editing the Market history does not change stock.
- The Market context depends on the Foodventory context at runtime; in one process this costs nothing. If they ever became separate services, this call is the one to make resilient.

## Alternatives

- **Integration event `IngredientsAcquired` handled by the Foodventory context** (first version of this ADR): decoupled at runtime, but the stock changes after the response (no `StockState`), errors reach no user (dead letter), and the Foodventory context would reference Market to read the event.
- **Restock accepts `productId` lines and asks the Market context**: the Foodventory context learns the product notion.
- **A Purchase aggregate in the Market context driving stock**: adding a product needs no purchase; a receipt is only one input.
- **The client maps product → ingredient and calls S1**: no Market history, and the mapping rule (pack size × quantity) moves to every client.
- **A Wolverine command (`IMessageBus.InvokeAsync`) instead of the interface**: same behaviour, but the contract is a message type and the repo's convention between contexts is the `PublicApi` interface.
