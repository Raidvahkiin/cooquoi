# E04.S06.T05 — Similar products suggestions (Q5)

## Goal

After the save or add, the screen suggests similar products (Market Q5) for the products just handled, as one-tap additions to a new round.

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "File types", "UI, styling, text"
- [Market use cases](../../../contexts/market/use-cases.md) Q5, "Magic input flow" step 5
- `contracts/contexts/market/routes.tsp` `similarProducts`
- `ts/apps/cooquoi-webapp/src/features/market/` (hand-off ids from T04)

## Reference

- `queries/similar-products.query.ts` + `models/similar-product.view-model.ts` (name, pack size, reason label from `sameIngredient` / `sameCategory` / `oftenTogether`); called with the product ids from T04 (max 20).
- `components/similar-products/`: a short "You may also add" strip under the result; a tap puts that known product in a new review round (like add again, T06: `productId`, no C2). Hide the strip when empty; a failed Q5 never blocks the result (show nothing).

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

AI suggestions; paging; changing the ranking (API).

## Subtasks

- [x] T05.1 Query + view model + MSW fixture + tests
- [x] T05.2 Strip component + messages; browser test: a tap starts a new review round; empty and error show nothing

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` passes.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): similar products (E04.S06.T05)`), stop.

Status: done

Report: Q5 via server action (client strip) + view model + strip under result; tap starts a new review round with the known product. lint, typecheck, test pass.
