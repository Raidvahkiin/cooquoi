# E04 — Easy manual add (Market products → Foodventory)

## Goal

A household member types a list of what they bought ("lait entier 1L, Danette x4, 3 tomates") in one free-text input, answers short follow-up questions where the text is ambiguous, saves the new products (C2), and, with "Add to stock" on, confirms: the Market context records the addition and calls the Foodventory published command `RestockAsync` synchronously (`source = market`), so the ingredients are in stock when C1 answers. Roadmap step 2, manual add first; scan later. Webapp first.

## Source

- [ADR 0025](../../architecture/adr/0025-market-feeds-foodventory-with-ingredients.md) Decision
- [Market domain model](../../contexts/market/domain-model.md) (MK1–MK10, domain services, persistence notes) and [use cases](../../contexts/market/use-cases.md) (Q1–Q5, C1–C2)
- [Foodventory use cases](../../contexts/foodventory/use-cases.md) "Published commands" (`RestockAsync`), S1; [ADR 0026](../../architecture/adr/0026-context-reference-direction.md)
- [ADR 0023](../../architecture/adr/0023-domain-only-assemblies.md) (`Cooquoi.Context.Market.Domain` + `.Domain.Tests`) and [ADR 0024](../../architecture/adr/0024-offline-server-authority.md) Decision §7–§8 (client ids, `occurredOn`, R1–R4)
- [debt.md](../debt.md) findings #1 and #4; [direction.md](../direction.md) 2026-12-08

## Rules for every story

- Every new command follows ADR 0024 §7–§8: client-supplied ids, `occurredOn` where the date drives rules, R1 (one domain call per endpoint), R3 (a handler or published command maps its input to one domain call), R4 (validators check shape only).
- Contract first (`contract` skill), drift `none` at the end of each story, error-catalogue test green.
- No external search engine: Postgres `pg_trgm` + `unaccent`, the Foodpedia search pattern.
- Naming: "Market context" vs "Product aggregate", "Foodventory context" vs "IngredientStock aggregate", never bare.

## Out of scope

- Barcode scan, Open Food Facts (Market OQ4), receipts.
- Vendors and prices (roadmap step 3).
- Curator flows (shared products, promotion).
- Put away from the webapp (moving items into a Pantry aggregate); debt finding #2 (split loses the proposed expiry) comes with it.
- Phone-only E03.S03/S04 (deferred).

## Stories

| Id | Title | Status | Depends on |
|---|---|---|---|
| [E04.S01](S01-foodpedia-catalogue/story.md) | Foodpedia catalogue coverage: ~1,000 ingredients with French names and synonyms | done | — |
| [E04.S02](S02-market-products/story.md) | Market context skeleton and Product aggregate (C2 save products, Q2, Q3) | done | — |
| [E04.S03](S03-add-to-stock/story.md) | Add to stock: StockAddition, synchronous Foodventory restock (C1, Q4) | done | E04.S02 |
| [E04.S04](S04-resolver/story.md) | Text resolver: normalizer, ProductAlias aggregate, Q1 resolve with follow-up questions, alias learning (C1, C2), Q5 similar products | done | E04.S03 |
| [E04.S05](S05-behaviour-fixes/story.md) | Behaviour fixes the webapp flow hits (debt #1 pantries after sign-in, #4 uncoded 400) | done | — |
| [E04.S06](S06-webapp-add/story.md) | Webapp: magic input with follow-up questions, save and add to stock, similar products, add again, direct add, to put away | done | E04.S04, E04.S05 |
| [E04.S07](S07-ai-fallback/story.md) | AI fallback for the resolver | blocked (OQ2 decision) | E04.S04 |

S01, S02 and S05 can start in parallel (Foodpedia seed, new Market projects, Household/Platform files). S01 is not a hard dependency of S04, but the resolver's Foodpedia step is only useful with the catalogue loaded.

## Open questions

| # | Question | Default (**Decided** when confirmed) |
|---|---|---|
| OQ1 | Catalogue source and licence: CIQUAL (ANSES, data.gouv.fr) or Wikidata? | E04.S01.T01 confirms the licence before any download: CIQUAL (Licence Ouverte / Etalab, attribution) for the French food list, Wikidata (CC0) for en/vi labels. Attribution line in `docs/` if CIQUAL is used. **Decided** 2026-12-09: Ciqual 2025 (Licence Ouverte / Etalab 2.0, derived data redistributable with attribution, see [attribution](../../attribution.md)); Wikidata CC0 confirmed, its en/vi labels are left to T02 |
| OQ2 | AI fallback for the resolver: provider, cost cap per household, privacy note (= Market OQ2) | Small model, one call per list, cache through aliases, daily cap per household, ADR 0005's provider. **Blocks E04.S07** |
| OQ3 | One-shot AI fill of missing catalogue fields (expiry kind, shelf life, storage, conversions, en/vi names, synonyms): who pays, who reviews? | The worker session fills them itself in batches (no API key, no runtime cost); the user reviews a summary file before the commit |
| OQ4 | A product whose ingredient is not in the Foodpedia catalogue (= Market OQ1) | Allowed with no ingredient: `notStocked` (MK4); pending-ingredient proposals come later |
| OQ5 | Seed shared products, or start empty and learn (= Market OQ3)? | Start empty; S01's catalogue coverage matters more |
| OQ6 | Foodpedia `IngredientRestored`: Foodpedia C10 (restore) is not built, so the event does not exist | E04 reacts to `IngredientRetired` only; Market and Foodventory react to `IngredientRestored` when Foodpedia C10 is built |
| OQ7 | Resolver candidate "new product for ingredient X": C2 (save products) creates a household Product aggregate per typed text the user confirms ("tomates" → product for Tomato) | Yes, as in Market Q1/C2; the alias makes the next add exact. Revisit if household catalogues grow noisy |
| OQ8 | List splitting in the magic input | The webapp splits on new lines, commas and semicolons; everything else (quantities, "x4", units) is the resolver's job (MK5). No strict format |

## Autopilot state (2026-12-17)

Parent handover (its context was full). Done: S01, S02, S03, S05 (reviewed, cleaned). Direction check 2026-12-17: adjust (applied to S04/S06 briefs).
Next, in order:
1. S04: T03 (alias persistence and learning, ADD a new migration), then T04 (resolve endpoint; exempt `/v1/products:resolve` from idempotency), then the review, cleanup and close. Notes in S04 `story.md` "State". Drift fails only on `/v1/products:resolve` until T04.
2. S06 (webapp), then the direction check and epic close. S07 stays blocked (OQ2).
User-pending: a local Postgres reset (not approved; `debt.md` Market migrations row). Nothing pushed.
Workers ran as subagents in `.claude/worktrees/agent-*` (sessions were refused from this parent); those worktrees can be cleaned up.

## Autopilot state (2026-12-18)

Paused at the 5-hour cap. S04 done (reviewed, cleaned). S06 T01–T08 done and reviewed (e3d3b5d); criterion 3 open (no product `version` in Q1/Q2). Next: S06 cleanup pass, direction check, epic close. Report: [autopilot-report.md](autopilot-report.md). Nothing pushed.

## Close (2026-12-18)

E04 done: S01–S06 done, S07 blocked on OQ2 (user decision). Open items for the next plan (direction check 2026-12-18): Q1/Q2 return no product `version` (editing a known pack size creates a new product; S06 criterion 3), the `dotnet/AGENTS.md` idempotency line for read-only POST `:resolve`, roadmap step 3 has no epic yet (needs `backlog-plan`). Report: [autopilot-report.md](autopilot-report.md).
