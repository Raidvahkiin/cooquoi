# ADR 0025 — Market owns products and feeds the Foodventory context with ingredient lines only

- **Status**: Accepted
- **Date**: 2026-12-08

## Context

Adding stock must take little input. People type what is on the pack ("lait entier Auchan 1L", "Danette x4", "Babybel") or scan it, not an ingredient name. The Foodventory context, recipes and suggestions work on **ingredients** (Foodpedia), never on products. The [context map](../../business/context-map.md) puts products in the Market context (after MVP) and had Receipt Scanning publish `ReceiptScanned` straight to the Foodventory context.

A receipt is only one convenient way to add products; adding a product needs no purchase. The question is which context knows products, and how a product added by the user becomes stock without the Foodventory context learning what a product is.

## Decision

1. **The Foodventory context stores ingredients only.** It has no product, brand, barcode or price, now or later. Recipes and suggestions stay ingredient-based.
2. **The Market context owns products**: the catalogue (product → ingredient and pack size, brand, barcode, aliases), the text resolver ("Danette x4" → product and quantity), the household's product history and, later, vendors and price observations. A product with no ingredient (snack, non-food) is valid in the Market context and never reaches stock.
3. **Adding products is a Market command** (Market C1, see [Market use cases](../../contexts/market/use-cases.md)). The Market context resolves each line to an ingredient, an amount and a unit, records the household's product history, and publishes the integration event **`IngredientsAcquired`**: `{ eventId, householdId, occurredOn, lines[]: ingredientId, amount, unit, expiry? }`. No product id or name crosses the boundary.
4. **The Foodventory context reacts with a restock** (S1, `source = market`), once per event: stock item ids derive from `eventId` and the line index (FV14). The handler maps the event to one domain call ([ADR 0024](0024-offline-server-authority.md) R3).
5. **Rejections are avoided upstream, never lost downstream.** The Market context validates each line against Foodpedia (the ingredient exists, the unit is known or is `pack`) and stamps `occurredOn` at the add. The Foodventory context stays lenient: a unit with no conversion is stored unnormalized (as today). A line that still fails goes to Wolverine's dead-letter queue, logged, and is visible to operators.
6. **The direct ingredient add stays** a Foodventory command (S1), for what is not a product (loose vegetables) and for one-tap adds.
7. **Receipts become an input of the Market context**, not a context that writes stock: a scanned receipt proposes product lines (and price observations), the user confirms, and the same Market C1 runs. `ReceiptScanned` → Foodventory is removed from the map.
8. **No event comes back.** The Market context already knows what was added; the Foodventory context publishes nothing for it.

## Consequences

- The stock changes a moment after the Market command (outbox delivery). The Market response cannot return the new `StockState`; clients refresh the stock afterwards.
- The Foodventory context gains a `market` restock source and one reaction handler; its domain does not change.
- The Market context moves before the MVP for its product part; vendors and prices stay with roadmap step 3.
- Offline (ADR 0024): the phone queues only Market C1; the restock is a reaction, estimated on the phone, recomputed on the server.
- A stock correction after the event is made in the Foodventory context. Editing the Market history does not change stock.

## Alternatives

- **Restock accepts `productId` lines and asks the Market context** (synchronous published API): immediate errors and `StockState`, but the Foodventory context learns the product notion. Rejected: products must stay out of stock.
- **A Purchase aggregate in the Market context driving stock**: adding a product needs no purchase; a receipt is only one input.
- **The client maps product → ingredient and calls S1**: no Market history, and the mapping rule (pack size × quantity) moves to every client.
- **Receipt Scanning writes stock directly** (previous map): two upstreams of stock with product knowledge; replaced by decision 7.
