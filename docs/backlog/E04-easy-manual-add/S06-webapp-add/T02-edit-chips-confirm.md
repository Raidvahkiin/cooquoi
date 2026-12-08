# E04.S06.T02 — Editable chips and confirm through C1

## Goal

Each chip can be changed (candidate, quantity, expiry) or removed, a "to fix" chip can pick a product or ingredient through search, and confirm sends Market C1 through the webapp's first Server Action, then shows the result.

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "`ActionResult`" and "Examples" (`:71-108`: `defineAction`, schema, action file)
- `ts/apps/cooquoi-webapp/src/shared/api/{create-api-client,to-api-error}.ts`
- `ts/apps/cooquoi-webapp/src/features/market/` (from T01)
- `contracts/contexts/market/routes.tsp` `addToStock`, `searchProducts`
- [Market use cases](../../../contexts/market/use-cases.md) C1 and the paragraph after the commands table

## Reference

- No Server Action exists yet: create `defineAction` and `ActionResult` where `AGENTS.md:71-108` places them (likely `src/shared/actions/`), exactly as documented, with a test; the first use is `features/market/actions/add-to-stock.action.ts`.
- Chip state in a client component; confirm builds the C1 body: client `id` (`crypto.randomUUID()`, kept across retries so a replay is safe), lines with `productId` or `newProduct { name: typed text, ingredientId, packSize? }` (E04-OQ7), `quantity`, `expiry?`, `text` (the typed line, so the alias is learned).
- "To fix" chip: a combobox searching Q2 products, falling back to Foodpedia ingredients (reuse `features/foodpedia` `searchIngredients` through its `index.ts`).
- Result view: stocked lines and `notStocked` ones (`noIngredient`, `ingredientRetired`) with translated reasons; error codes through `to-api-error.ts`.

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

Add again (T03); direct add (T04); to put away link (T05).

## Subtasks

- [ ] T02.1 `defineAction` + `ActionResult` + test
- [ ] T02.2 Confirm schema + `add-to-stock` action + tests (MSW: success, `notStocked`, validation problem)
- [ ] T02.3 Chip editing: quantity, expiry, remove, change candidate; tests
- [ ] T02.4 "To fix" search combobox; test
- [ ] T02.5 Result view + messages

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` and `pnpm nx run-many -t biome-check knip 2>&1 | tail -5` pass.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): edit chips and add to stock (E04.S06.T02)`), stop.

Status: todo

Report:
