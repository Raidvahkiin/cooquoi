# Market — Domain model

- **Status**: Draft (2026-12-08), products part only; vendors and prices later
- **Type**: Supporting context, downstream of the Foodpedia context and Identity & Household, upstream of the Foodventory context ([context map](../../business/context-map.md), [ADR 0025](../../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md))

## Purpose

The Market context knows **products**: what people buy and type ("lait entier Auchan 1L", "Danette x4", "Babybel"). It turns a product the user adds into an **ingredient amount** and restocks the Foodventory context with ingredient lines only, through its published restock command. Stock, recipes and suggestions never see a product.

It answers three questions:

1. *What did the user mean?* — resolve typed text (or later a barcode or a receipt line) to a product and a quantity.
2. *How much of which ingredient is that?* — product → ingredient and pack size.
3. *What does this household usually add?* — the product history, for "add again".

Vendors, price observations and preferred vendors join later (roadmap step 3); receipts are a later input that proposes product lines.

## Model

```mermaid
classDiagram
  direction LR

  class Product {
    «Aggregate root»
    ProductId id
    ProductScope scope
    ProductName name
    Brand? brand
    Barcode? barcode
    IngredientId? ingredientId
    PackSize? packSize
    ProductSource source
    bool ingredientRetired
    +rename(name, brand)
    +link(ingredientId, packSize)
    +unlink()
  }

  class ProductAlias {
    «Aggregate root»
    ProductAliasId id
    ProductScope scope
    NormalizedText text
    ProductId productId
    +repoint(productId)
  }

  class ProductHistory {
    «Aggregate root»
    HouseholdId householdId
    ProductId productId
    Date firstAddedOn
    Date lastAddedOn
    int timesAdded
    +recordAdd(date)
  }

  class StockAddition {
    «Aggregate root»
    StockAdditionId id
    HouseholdId householdId
    Date occurredOn
    AdditionLine[] lines
  }

  class AdditionLine {
    «Value object»
    ProductId productId
    decimal quantity
    IngredientLine? ingredientLine
    Date? expiry
  }

  Product "1" <-- "*" ProductHistory : by id
  Product "1" <-- "*" ProductAlias : by id
  StockAddition "1" *-- "1..*" AdditionLine
  AdditionLine --> Product : by id
```

### Product (aggregate root)

| Field | Meaning |
|---|---|
| `scope` | `shared` (visible to everyone, curated) or `household(householdId)` (created by a household, visible to it only) |
| `name`, `brand?` | As printed ("Lait entier", "Auchan") |
| `barcode?` | GTIN; set by scan later |
| `ingredientId?` | The Foodpedia Ingredient aggregate it contains. None for snacks and non-food: such a product is valid but never reaches stock (MK4) |
| `packSize?` | Amount of the ingredient in one product unit (`1 L`, `500 g`, `6 piece`), in any unit the Foodpedia context knows for that ingredient |
| `source` | `curated` \| `household` \| `ai` (proposed by the resolver, confirmed by a user) \| later `openFoodFacts` |
| `ingredientRetired` | Copied from Foodpedia `IngredientRetired` / `IngredientRestored`; a retired link cannot be added to stock until relinked |

### ProductAlias (aggregate root)

A text people typed, normalized (MK5), pointing to one product in a scope. Kept apart from Product so that using a product (C1) or learning how a household names it never changes the product itself. Learned by C1 and C2 from the confirmed `text` of a line; a household alias for the same text is repointed, not duplicated.

### ProductHistory (aggregate root)

One per household and product: first and last add dates and the count. Updated by every stock addition; drives "add again" (Q4). Advisory: editing it never changes stock.

### StockAddition (aggregate root)

The record of one "add to stock" (C1): who, when, which products, and the ingredient lines it produced. Its id is the `sourceRef` of the restock call, client-supplied for offline replay ([ADR 0024](../../architecture/adr/0024-offline-server-authority.md) §7). Kept for idempotency and audit; it is **not** a purchase and holds no price.

### IngredientLine (value object)

`ingredientId`, `amount`, `unit`: what the Market context passes to the Foodventory restock. Computed by MK8.

## Invariants

| Id | Rule |
|---|---|
| MK1 | A product has a name (1–120 characters); a brand is at most 60. |
| MK2 | A barcode is unique among shared products; a household product cannot take a barcode a shared product holds. |
| MK3 | A pack size needs an ingredient; its amount is > 0 and its unit is one the Foodpedia context knows for that ingredient, or `pack`. |
| MK4 | A product with no ingredient (or a retired one) produces no ingredient line; the addition reports it as `notStocked`. |
| MK5 | An alias is normalized (lower case, no accents, single spaces, quantity tokens such as `1l`, `x4`, `500 g` removed) and points to one product per scope; a household alias wins over a shared one. |
| MK6 | A household product is visible to its household only; making it shared is a curator action. |
| MK7 | A stock addition has 1–50 lines, each an **existing** product visible to the household; each quantity is > 0 (default 1); `occurredOn` is today or up to 7 days back. A stock addition never creates or changes a product. |
| MK8 | Line amount = quantity × pack size, in the pack size unit; with no pack size, amount = quantity and unit `pack`. |
| MK10 | Save products (C2) is a batch of 1–50 creates or edits with client ids; an edit of a product the household cannot change (shared, or another household's) is refused. |
| MK9 | One restock call per stock addition, with the lines that have an ingredient (`sourceRef` = the addition id); none when no line has one. Applied once per id. |

## Domain services

| Service | Role |
|---|---|
| `TextNormalizer` | MK5 normalization; also extracts the quantity tokens it removes (`x4` → quantity 4; `1L` → a pack size hint). |
| `ProductResolver` | For each typed line, ranks candidates cheapest first: alias (exact) → barcode → trigram search on product names and aliases (household, then shared) → Foodpedia ingredient search (proposes a new household product for that ingredient) → AI fallback (later story, capped). Never writes. For a line it cannot settle it returns **follow-up questions** with choices built from data: candidate ingredients, pack sizes seen for that ingredient (household products first, then shared), quantity. The user confirms through C2 (new or edited products) and C1 (add to stock), which learn the alias. |
| `SimilarProducts` | For products just added: other products with the same ingredient, products in the same Foodpedia category, and products this household often adds in the same stock addition. SQL only. |

## Domain events

| Event | When | Consumers |
|---|---|---|
| `ProductCreated` / `ProductLinked` / `ProductRenamed` | Product lifecycle | — |
| `ProductAliasLearned` | A confirmed text added as an alias | — |

Calls: Foodventory `RestockAsync` (published command, synchronous) in C1.

Consumed: `IngredientRetired` / `IngredientRestored` (Foodpedia context): flag or unflag linked products.

## Persistence notes

- Schema `market`; tables `products` (unique `barcode` where scope is shared), `product_aliases` (aggregate; unique `scope_household_id, normalized_text`), `product_histories` (unique `household_id, product_id`), `stock_additions` (lines as JSON).
- Trigram (`pg_trgm`, `unaccent`) GIN index on product names and aliases, as in the Foodpedia context. No external search engine: Postgres stays fast far past the expected catalogue size.

## Offline

The resolver's deterministic steps (normalizer, rules, alias lookup, ranking) are pure code in `Cooquoi.Context.Market.Domain` and run on the phone ([ADR 0023](../../architecture/adr/0023-domain-only-assemblies.md)) over the household's products and aliases and the Foodpedia catalogue from the hydrate. Follow-up questions work offline too. The AI step is server-only: a line it would need stays a **draft** until the phone reconnects, or the user answers "which ingredient?" by hand. On-device AI (Apple Foundation Models, Android Gemini Nano, or a bundled small model) is an optional later step behind the same resolver interface, decided with the mobile work.

## Open questions

| Id | Question | Leaning |
|---|---|---|
| OQ1 | A product whose ingredient is not in the Foodpedia catalogue: block, or let the household propose a pending ingredient? | Pending ingredient proposed to the curator; the product stays `notStocked` until linked |
| OQ2 | AI fallback for the resolver: provider, cost cap per household, privacy note | Small model, one call per list, cache through aliases, daily cap per household; follows [ADR 0005](../../architecture/adr/0005-ai-suggestions-token-strategy.md)'s provider |
| OQ3 | Seed shared products, or start empty and learn? | Start empty; Foodpedia coverage (~1,000 ingredients with French synonyms) matters more |
| OQ4 | Open Food Facts for barcodes (ODbL: share-alike, attribution) | Scan epic: look up per scanned barcode, store as a shared product with attribution; no full dump |
