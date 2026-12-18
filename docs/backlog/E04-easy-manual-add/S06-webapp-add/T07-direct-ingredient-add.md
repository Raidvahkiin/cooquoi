# E04.S06.T07 — Direct ingredient add (Foodventory S1)

## Goal

A household member adds a loose ingredient (no product) with amount, unit and optional expiry through Foodventory S1 restock.

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "Examples" (action), "UI, styling, text"
- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) S1
- `contracts/contexts/foodventory/routes.tsp:55-57` (restock) and its models
- `ts/apps/cooquoi-webapp/src/features/foodpedia/index.ts` (ingredient search to reuse)
- `ts/apps/cooquoi-webapp/src/features/market/actions/add-to-stock.action.ts` (from T04: action pattern)

## Reference

- New feature `src/features/foodventory/`: `schemas/restock.schema.ts` (amount > 0, ≤ 3 decimals, unit from the contract's unit list), `actions/restock.action.ts` (client `stockItemId` per line, `crypto.randomUUID()`), `components/direct-add/` (ingredient combobox from Foodpedia search, amount, unit select, date). Show it as a tab or section of `/stock/add`.
- Result: the restocked items (from the `StockState` response) and the unnormalized warning when a line has a conversion proposal.

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

Put away (later epic); to put away list (T08).

## Subtasks

- [x] T07.1 Schema + action + tests (MSW: success, retired ingredient 422)
- [x] T07.2 Form component + messages + browser test

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` and `pnpm nx run-many -t biome-check knip 2>&1 | tail -5` pass.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): direct ingredient add (E04.S06.T07)`), stop.

Status: done

Report: New feature `foodventory` (schema, restock + ingredient search actions, `DirectAdd` section under the add screen); lint, typecheck, test, biome-check, knip pass. Own ingredient search action (features cannot import foodpedia); section, not tab.
