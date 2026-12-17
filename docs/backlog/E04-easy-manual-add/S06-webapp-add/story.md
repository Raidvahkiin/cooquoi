# E04.S06 — Webapp: magic input, follow-up questions, save and add to stock, similar products, add again, direct add, to put away

## Goal

In the webapp a household member types or pastes a list into one free-text input (placeholder examples from the household's history, a short "how it works" popover). Each line is resolved (Q1); what is unclear is asked survey style, one question at a time (which ingredient, which size, how many). New or edited products are saved once (C2); an "Add to stock" toggle then decides: on runs C1 and the stock updates from the returned `StockState`, off stops. Similar products (Q5) are suggested afterwards. "Add again" offers the household's recent products as one-tap suggestions. A direct ingredient add (Foodventory S1) covers loose items, and both flows link to the "to put away" list.

## Acceptance

- [ ] `/stock/add`: one multi-line input; lines split on new lines, commas and semicolons only (E04-OQ8); Q1 resolves them; placeholder examples come from the household's history (Q4) and a "how it works" popover explains the flow.
- [ ] Lines with `questions[]` are asked one at a time (ingredient, pack size, quantity) with the API's choices; progress, back and skip work.
- [ ] Rows can change product (Q1 list or Q2 search), quantity, expiry or be removed; one C2 call saves only new or edited products (none when all are known); a stale version or a pack size problem shows on the row.
- [ ] "Add to stock" toggle: on calls C1 with product ids only (client `id`) and renders the returned `StockState` (stocked lines, `notStocked` with the reason, nav count) without another fetch; off stops after the save.
- [ ] Q5 suggests similar products for what was handled; a tap starts a new review round.
- [ ] "Add again" (Q4) lists recent products; a tap adds that known product to the review.
- [ ] Direct add: pick an ingredient (Foodpedia search), amount, unit, optional expiry → Foodventory S1 restock.
- [ ] `/stock/to-put-away`: Foodventory Q2 `pantryId=none` list (read only), linked from both results and the nav; the nav shows Q1's to-put-away count.
- [ ] Every text in `messages/{en,fr,vi}.json`; Astryx components and tokens only; tests per `webapp-test`; `lint typecheck test biome-check knip` green.

## Context

- `ts/apps/cooquoi-webapp/AGENTS.md` "Structure", "File types", "`ActionResult`", "Examples", "UI, styling, text"
- [Market use cases](../../../contexts/market/use-cases.md) Q1, Q2, Q4, Q5, C1, C2, "Magic input flow"; [Foodventory use cases](../../../contexts/foodventory/use-cases.md) Q1, Q2, S1
- `ts/apps/cooquoi-webapp/src/features/foodpedia/` (the only feature so far: query, schema, view model, components)
- Open questions E04-OQ7, E04-OQ8; E04.S04.T01 (the `Question` model)

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-magic-input-resolve.md) | Add screen: magic input with hints, Q1 resolve, read-only results | doing | E04.S04 | no | subagent s06-t01 |
| [T02](T02-follow-up-questions.md) | Follow-up questions, one at a time | todo | T01 | no | |
| [T03](T03-review-edit-save.md) | Review, edit and save products through C2 (first Server Action) | todo | T02 | no | |
| [T04](T04-add-to-stock-toggle.md) | "Add to stock" toggle and C1, stock from `StockState` | todo | T03 | no | |
| [T05](T05-similar-products.md) | Similar products suggestions (Q5) | todo | T04 | no | |
| [T06](T06-add-again.md) | Add again list (Q4) | todo | T04 | no | |
| [T07](T07-direct-ingredient-add.md) | Direct ingredient add (Foodventory S1) | todo | T04 | no | |
| [T08](T08-to-put-away.md) | To put away list, links and nav count | todo | T04, E04.S05 | no | |

T05 and T06 work inside `features/market/` (T06 only adds a list component and view model: run them one after the other); T07 in `features/foodventory/`, but every task edits `messages/{en,fr,vi}.json`, so none runs in parallel (direction check 2026-12-17). T08 touches the nav and the result views, so it runs last.

## Summary
