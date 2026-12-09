# Context Map

## Bounded contexts

| Context | Responsibility | Type | Phase |
|---|---|---|---|
| **Planning & Suggestion** | Meal plans, budget tracking, AI suggestions, shopping lists | **Core** | After MVP |
| **Foodpedia** | Ingredients, units, conversions, shelf life — shared reference data | Supporting | MVP |
| **Foodventory** | Named pantries, stock items, quantities, expiry, thresholds | Supporting | MVP |
| **Market** | Products (catalogue, pack sizes, aliases, text resolver), the household's product history; later vendors, price observations, preferred vendors | Supporting | Products: MVP ([ADR 0025](../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md)); vendors and prices after MVP |
| **Cookbook** | Recipes, ingredients with quantities, servings, sharing | Supporting | After MVP |
| **Receipt Scanning** | Receipt photo → proposed product lines and prices, confirmed into the Market context | Supporting (AI is an external generic service) | Later |
| **Identity & Household** | Authentication (Keycloak), user profiles, households, memberships, sharing rules ([ADR 0015](../architecture/adr/0015-user-profile.md)) | Generic (auth) + small supporting model | MVP (minimal) |

- **Core** — the differentiator; gets the richest model and most investment.
- **Supporting** — necessary, simpler models.
- **Generic** — reuse off-the-shelf solutions (Keycloak for identity, an LLM for AI).

## Map

```mermaid
flowchart TB
  IDP["Keycloak<br/>(external, generic)"]
  ID["Identity & Household"]
  FP["Foodpedia"]
  PA["Foodventory"]
  MK["Market"]
  CB["Cookbook"]
  PS["Planning & Suggestion<br/>(core)"]
  RS["Receipt Scanning"]
  AI["LLM / AI agent<br/>(external, generic)"]
  EXT["Weather & price APIs<br/>(external)"]

  IDP -->|"user identity (ACL)"| ID
  ID -->|"household id, roles"| PA
  ID --> MK
  ID --> CB
  ID --> PS

  FP -->|"ingredients, units, conversions"| PA
  FP --> MK
  FP --> CB
  FP --> PS

  PA -->|"stock, expiring items"| PS
  MK -->|"prices at preferred vendors"| PS
  CB -->|"recipes"| PS
  EXT -->|"weather, prices"| PS
  PS <-->|"compact summaries / ranked ids"| AI

  MK -->|"restock (ingredient lines)"| PA
  RS -->|"proposed product lines, prices"| MK
  RS <--> AI

  PS -->|"consume for meal (published command)"| PA
```

## Relationships

| Upstream → Downstream | Pattern | Notes |
|---|---|---|
| Keycloak → Identity & Household | Anti-corruption layer | Only the subject id and roles cross the boundary; no Keycloak types in the domain. |
| Identity & Household → all | Shared identifiers | Contexts reference `HouseholdId` / `UserId` by id only. `UserId` is Cooquoi's own id, independent of the identity provider. |
| Foodpedia → Foodventory, Market, Cookbook, Planning | Open host service | Foodpedia publishes ingredients, units and conversions; downstream contexts reference ingredients by id and never modify them. |
| Foodventory, Market, Cookbook → Planning & Suggestion | Customer / supplier | Planning reads stock, prices and recipes through queries or published events. |
| Household → Foodventory, Market | Open host service | Foodventory and Market ask the Household context's `PublicApi` (`IHouseholdDirectory`) for the caller's current household; each wraps it in its own `Integration/CurrentHousehold`. |
| Foodventory → Market | Open host service (published command) | The Market context calls the Foodventory `RestockAsync` synchronously with ingredient lines only (`ingredientId`, `amount`, `unit`, `expiry?`, `source = market`); no product notion crosses ([ADR 0025](../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md)). The Foodventory context never references Market ([ADR 0026](../architecture/adr/0026-context-reference-direction.md)). |
| Receipt Scanning → Market | Input | A receipt proposes product lines and price observations; once confirmed, the Market context adds them like any product. |
| Foodventory → Planning & Suggestion | Open host service (published command) | Planning calls the Foodventory consume command for a cooked meal; the Foodventory context never references Planning ([ADR 0026](../architecture/adr/0026-context-reference-direction.md)). |
| Planning & Suggestion ↔ LLM | Anti-corruption layer | Domain sends compact summaries and receives ranked ids + explanations (see [ADR 0005](../architecture/adr/0005-ai-suggestions-token-strategy.md)). |

## Rules across contexts

- **Ownership**: every household-owned resource (pantry, budget, preferred vendors, recipes) carries a `HouseholdId` from day one, even while households have a single member.
- **Reference by id**: contexts never share entities; they hold ids of other contexts' aggregates.
- **No direct database access across contexts**: integration goes through queries exposed by the owning context or through domain/integration events.
- **References follow the upstream direction**: a context project references only upstream contexts; to act upstream, it calls a published command ([ADR 0026](../architecture/adr/0026-context-reference-direction.md)).
- **Products stop at the Market context**: stock, recipes and suggestions speak ingredients only; the Market context translates a product into an ingredient amount.
- **The quantity problem**: recipes, stock and products express quantities differently. Foodpedia's base units and conversions are the common ground that makes them comparable.
