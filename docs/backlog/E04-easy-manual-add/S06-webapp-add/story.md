# E04.S06 — Webapp: magic input, chips, add again, direct add, to put away

## Goal

In the webapp a household member types or pastes a list into one free-text input, sees each line resolved as an editable chip (product or new product for an ingredient, quantity, expiry), fixes what is wrong and confirms (Market C1). "Add again" offers the household's recent products as one-tap chips. A direct ingredient add (Foodventory S1) covers loose items, and both flows link to the "to put away" list.

## Acceptance

- [ ] `/stock/add`: one multi-line input; lines split on new lines, commas and semicolons only (E04-OQ8); Q1 resolves them; each line becomes a chip with its best candidate, quantity and pack size; lines with no candidate are marked to fix.
- [ ] A chip can change candidate (from Q1's list or a product search, Q2), quantity, expiry, or be removed; confirm calls C1 with a client `id` and each line's `text`; the result shows stocked lines and `notStocked` ones with the reason.
- [ ] "Add again" (Q4) lists recent products; a tap adds a chip.
- [ ] Direct add: pick an ingredient (Foodpedia search), amount, unit, optional expiry → Foodventory S1 restock.
- [ ] `/stock/to-put-away`: Foodventory Q2 `pantryId=none` list (read only), linked from both results and the nav; the nav shows Q1's to-put-away count.
- [ ] Every text in `messages/{en,fr,vi}.json`; Astryx components and tokens only; tests per `webapp-test`; `lint typecheck test biome-check knip` green.

## Context

- `ts/apps/cooquoi-webapp/AGENTS.md` "Structure", "File types", "`ActionResult`", "Examples", "UI, styling, text"
- [Market use cases](../../../contexts/market/use-cases.md) Q1, Q2, Q4, C1; [Foodventory use cases](../../../contexts/foodventory/use-cases.md) Q1, Q2, S1
- `ts/apps/cooquoi-webapp/src/features/foodpedia/` (the only feature so far: query, schema, view model, components)
- Open questions E04-OQ7, E04-OQ8

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-magic-input-resolve.md) | Add screen: magic input, Q1 resolve, read-only chips | todo | E04.S04 | no | |
| [T02](T02-edit-chips-confirm.md) | Editable chips and confirm through C1 (first Server Action) | todo | T01 | no | |
| [T03](T03-add-again.md) | Add again list (Q4) | todo | T02 | no | |
| [T04](T04-direct-ingredient-add.md) | Direct ingredient add (Foodventory S1) | todo | T02 | yes | |
| [T05](T05-to-put-away.md) | To put away list, links and nav count | todo | T02, E04.S05 | no | |

T03 works inside `features/market/`; T04 in `features/foodventory/`: disjoint. T05 touches the nav and both result views, so it runs last.

## Summary
