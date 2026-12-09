# Market — Use cases

- **Status**: Draft (2026-12-08), products part only
- **Model**: [domain model](domain-model.md) · **Decision**: [ADR 0025](../../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md)

Ids are local to this context; cite them from elsewhere as "Market Q1", "Market C1".

## Actors

| Actor | Does |
|---|---|
| **Household member** | Types or picks products, adds them to stock, fixes a product's ingredient or pack size |
| **Curator** *(later)* | Makes a household product shared, curates shared products |
| **Foodpedia context** | Publishes `IngredientRetired` / `IngredientRestored` |
| **Foodventory context** | Restocks through its published command, called by C1 |

## Queries

| # | Use case | Input | Returns |
|---|---|---|---|
| Q1 | **Resolve text** (`POST /v1/products:resolve`, a read with a body) | `lines[]`: free text ("lait entier Auchan 1L", "Danette x4"), max 50 | Per line: parsed quantity and pack size hint, ranked candidates (product, or "new product for ingredient X"), confidence. Never writes |
| Q2 | **Search products** (`GET /v1/products?q=`) | text, paging | Household and shared products, household first |
| Q3 | **Get product** (`GET /v1/products/{id}`) | — | Product with ingredient, pack size, ETag |
| Q4 | **Add again** (`GET /v1/products/history`) | paging | The household's products by recency and frequency, with the last pack size |

## Commands

| # | Use case | Input | Rules | Event |
|---|---|---|---|---|
| C1 | **Add to stock** (`POST /v1/products:add-to-stock`) | `id?` (client id = the restock `sourceRef`), `occurredOn?`, `lines[]`: `productId` **or** `newProduct { name, brand?, ingredientId?, packSize? }`, `quantity?` (default 1), `expiry?`, `text?` (the typed text, learned as alias) | MK1, MK3–MK9 | `ProductCreated`, `ProductAliasLearned`; calls Foodventory `RestockAsync` |
| C2 | **Create household product** (`POST /v1/products`) | `name`, `brand?`, `ingredientId?`, `packSize?` | MK1, MK3, MK6 | `ProductCreated` |
| C3 | **Edit product** (`/v1/products/{id}:edit`, `If-Match`) | `name?`, `brand?`, `ingredientId?` (or none), `packSize?` | MK1, MK3; household products only | `ProductRenamed` / `ProductLinked` |

The C1 response returns each line with its ingredient line (or `notStocked` and why), the ids of products it created, and the `StockState` from the restock. The restock runs first, then the Market save ([ADR 0025](../../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md) §5). C1 accepts an `Idempotency-Key`; replaying the same `id` changes nothing.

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
