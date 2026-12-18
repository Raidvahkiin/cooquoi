# E04.S06.T06 — Add again list (Q4)

## Goal

The add screen lists the household's recent products (Market Q4); a tap adds that known product, with its last pack size, to the list for review, skipping Q1 and C2 (nothing new to save).

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "File types", "UI, styling, text"
- `ts/apps/cooquoi-webapp/src/features/market/` (the Q4 query from T01, review state from T03–T04)
- `contracts/contexts/market/routes.tsp` `listProductHistory`

## Reference

- Reuse `queries/list-product-history.query.ts` from T01 (it already feeds the placeholder examples); add the list view model; a compact Astryx list beside or above the input; first page only (20), "more" out of scope.
- A tapped product becomes a review row with `productId` set and no `text`, so it goes only to C1 (T04).

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

Direct add (T07); paging the history.

## Subtasks

- [x] T06.1 View model + tests (the query and its MSW fixture exist from T01)
- [x] T06.2 List component; a tap adds a known product to the review (browser test); empty state message

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` passes.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): add again list (E04.S06.T06)`), stop.

Status: done

Report: add again list from Q4 (AddAgain, toHistoryProducts); tap adds known row(s) to review, C1 only; tests + lint/typecheck/biome/knip green.
