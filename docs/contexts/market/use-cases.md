# Market — Use cases

- **Status**: Draft (2026-12-08), products part only
- **Model**: [domain model](domain-model.md) · **Decision**: [ADR 0025](../../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md)

Ids are local to this context; cite them from elsewhere as "Market Q1", "Market C1".

## Actors

| Actor | Does |
|---|---|
| **Household member** | Types or picks products, saves new or changed ones, adds them to stock or not, fixes a product's ingredient or pack size |
| **Curator** *(later)* | Makes a household product shared, curates shared products |
| **Foodpedia context** | Publishes `IngredientRetired` / `IngredientRestored` |
| **Foodventory context** | Restocks through its published command, called by C1 |

## Queries

| # | Use case | Input | Returns |
|---|---|---|---|
| Q1 | **Resolve text** (`POST /v1/products:resolve`, a read with a body) | `lines[]`: `text` ("lait entier Auchan 1L", "Danette x4"), `ingredientId?` (hint, to re-resolve after the user picked an ingredient), max 50 | Per line: parsed quantity and pack size hint, ranked candidates (product, or "new product for ingredient X"), confidence, and `questions[]` for what is missing (which ingredient, which size, how many), each with choices built from data. Never writes |
| Q2 | **Search products** (`GET /v1/products?q=`) | text, paging | Household and shared products, household first |
| Q3 | **Get product** (`GET /v1/products/{id}`) | — | Product with ingredient, pack size, ETag |
| Q4 | **Add again** (`GET /v1/products/history`) | paging | The household's products by recency and frequency, with the last pack size |
| Q5 | **Similar products** (`GET /v1/products/similar?productIds=`) | 1–20 product ids | Products with the same ingredient, in the same Foodpedia category, or often added together by this household (`SimilarProducts`) |

## Commands

| # | Use case | Input | Rules | Event |
|---|---|---|---|---|
| C1 | **Add to stock** (`POST /v1/products:add-to-stock`) | `id?` (client id = the restock `sourceRef`), `occurredOn?`, `lines[]`: `productId` (existing), `quantity?` (default 1), `expiry?`, `text?` (the typed text, learned as alias) | MK4, MK7–MK9, MK5 for the alias | `ProductAliasLearned`; calls Foodventory `RestockAsync` |
| C2 | **Save products** (`POST /v1/products:save`, batch) | `products[]`: `id` (client id for a new product, or an existing household product), `version?` (required for an edit, per product), `name`, `brand?`, `ingredientId?`, `packSize?`, `text?` (learned as alias) | MK1, MK3, MK5, MK6, MK10 | `ProductCreated` / `ProductRenamed` / `ProductLinked`, `ProductAliasLearned` |

The C1 response returns each line with its ingredient line (or `notStocked` and why) and the `StockState` from the restock. C1 never creates or edits a product: the client calls C2 first, only for new or changed products, so re-adding known products is a single call. A failure between C2 and C1 leaves products saved and nothing stocked, which is harmless; both are safe to replay with their client ids. The restock runs first, then the Market save ([ADR 0025](../../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md) §5). C1 accepts an `Idempotency-Key`; replaying the same `id` changes nothing.

## Events consumed

| Event | From | Effect |
|---|---|---|
| `IngredientRetired` / `IngredientRestored` | Foodpedia context | Flag / unflag linked products (MK4) |

## Events published

`ProductCreated`, `ProductLinked`, `ProductRenamed`, `ProductAliasLearned`.

## Out of scope for now (later)

- Vendors, price observations, preferred vendors (roadmap step 3).
- Barcode scan and Open Food Facts lookup (OQ4); receipts (Receipt Scanning as an input).
- Curator flows: shared products, promotion of household products.
- AI fallback in the resolver until OQ2 is decided (its own story).

## Magic input flow (clients)

1. One input accepts a list; examples come from the household's own history; a short "how it works" hint.
2. Q1 resolves each line; lines with `questions[]` are asked one at a time, survey style.
3. New or edited products → C2 once for the batch. Known, unchanged products skip it.
4. "Add to stock" on → C1 with every product id; the response carries the new `StockState`, so the stock updates at once. Off → stop after 3.
5. Q5 suggests similar products for what was just added.

Offline: see the [domain model](domain-model.md#offline).
