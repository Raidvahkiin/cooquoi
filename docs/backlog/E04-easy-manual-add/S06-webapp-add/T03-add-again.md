# E04.S06.T03 — Add again list (Q4)

## Goal

The add screen lists the household's recent products (Market Q4); a tap adds a chip with that product and its last pack size.

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "File types", "UI, styling, text"
- `ts/apps/cooquoi-webapp/src/features/market/` (queries and chip state from T01–T02)
- `contracts/contexts/market/routes.tsp` `listProductHistory`

## Reference

- `queries/list-product-history.query.ts` + view model like T01's resolve query; a compact Astryx list beside or above the input; first page only (20), "more" out of scope.

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

Direct add (T04); paging the history.

## Subtasks

- [ ] T03.1 Query + view model + MSW fixture + tests
- [ ] T03.2 List component; tap adds a chip (browser test); empty state message

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` passes.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): add again list (E04.S06.T03)`), stop.

Status: todo

Report:
