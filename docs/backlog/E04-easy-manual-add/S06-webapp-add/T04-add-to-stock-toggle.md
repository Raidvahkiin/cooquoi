# E04.S06.T04 — "Add to stock" toggle and C1

## Goal

After saving, an "Add to stock" toggle decides the outcome. On: Market C1 runs with the product ids and the stock view updates from the returned `StockState` without another request. Off: the flow stops after the save and keeps the products only.

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "`ActionResult`", "Examples"
- `ts/apps/cooquoi-webapp/src/features/market/actions/save-products.action.ts` (from T03) and the review state
- `contracts/contexts/market/routes.tsp` `addToStock` (`StockAdditionResult`)
- [Market use cases](../../../contexts/market/use-cases.md) C1 and the paragraph after the commands table, "Magic input flow" steps 4–5

## Reference

- `actions/add-to-stock.action.ts`: client `id` (`crypto.randomUUID()`, kept across retries so a replay is safe), `lines[]` with `productId` (from the known rows and from T03's saved ids), `quantity`, `expiry?`, `text` for lines that came from typed text and whose alias was not already sent through C2 (a new or edited product's alias is learned by C2, so send `text` only for known products). No `newProduct`: C1 never creates a product.
- Toggle default on, remembered in the session (client state only). Off: show the saved products and stop. If C2 succeeded and C1 fails, keep the saved ids and retry only C1 (both are replay-safe with their client ids).
- The result view shows stocked lines and `notStocked` ones (`noIngredient`, `ingredientRetired`) with translated reasons, and renders the returned `StockState` (the restocked ingredients with amounts and the to-put-away count) directly: the stock list or nav count shown on the page updates from it, with no second fetch.
- Hand-off for T05: the ids of the products just saved or added.

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

Similar products (T05); the to-put-away page (T08); direct add (T07).

## Subtasks

- [x] T04.1 Add-to-stock schema + action + tests (MSW: success, `notStocked`, unknown product 404, validation problem)
- [x] T04.2 Toggle component + flow: on → C1, off → stop; test both paths and C2-succeeded-C1-failed retry
- [x] T04.3 Result view from `StockState` (no second fetch); test that the nav count and stock summary change from the response
- [x] T04.4 Messages `{en,fr,vi}`

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` and `pnpm nx run-many -t biome-check knip 2>&1 | tail -5` pass.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): add to stock toggle (E04.S06.T04)`), stop.

Status: done

Report:

Added `addToStock` action + schema (id doubles as Idempotency-Key), `useSaveFlow` (C2 then C1, retry runs C1 only with the same id), Switch toggle (default on, session state) in `SaveBar`, `StockResult` rendering lines, per-ingredient stock and to-put-away count straight from `StockState`; messages en/fr/vi. Verified: lint, typecheck, test, biome-check, knip pass. No nav count exists yet, so the summary lives in the result view.
