# E04.S06.T03 — Review, edit and save products through C2

## Goal

After the questions, each line shows as an editable row (product or new product, quantity, expiry, pack size) that can be changed or removed. A "to fix" row can pick a product or ingredient through search. Rows for new or edited products are sent in one Market C2 (save products) call, through the webapp's first Server Action; known, unchanged products skip it.

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "`ActionResult`" and "Examples" (`:71-108`: `defineAction`, schema, action file)
- `ts/apps/cooquoi-webapp/src/shared/api/{create-api-client,to-api-error}.ts`
- `ts/apps/cooquoi-webapp/src/features/market/` (from T01–T02)
- `contracts/contexts/market/routes.tsp` `saveProducts`, `searchProducts`
- [Market use cases](../../../contexts/market/use-cases.md) C2 and the paragraph after the commands table, "Magic input flow" step 3

## Reference

- No Server Action exists yet: create `defineAction` and `ActionResult` where `AGENTS.md:71-108` places them (likely `src/shared/actions/`), exactly as documented, with a test; the first use is `features/market/actions/save-products.action.ts`.
- Row state in a client component. Row edits: quantity, expiry, remove, change product; a changed name, ingredient or pack size on a known household product makes it `edited` (carries its `version` from Q3/Q2 data; shared products are not editable, so a change there means a new household product).
- Save body: one C2 call with `products[]`: `id` (`crypto.randomUUID()` for a new product, kept across retries so a replay is safe; the existing id plus `version` for an edit), `name` (the typed text for a new product, E04-OQ7), `ingredientId`, `packSize?`, `text` (the typed line, so the alias is learned). No call when no row is new or edited.
- "To fix" row: a combobox searching Q2 products, falling back to Foodpedia ingredients (reuse `features/foodpedia` `searchIngredients` through its `index.ts`); picking an ingredient makes a new product row.
- C2 errors through `to-api-error.ts` (`market.packSizeNeedsIngredient`, `market.unitNotKnownForIngredient`, stale version) shown on the row.
- The result of C2 (saved product ids and versions) is kept for T04, which does not repeat it.

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

The "Add to stock" toggle and C1 (T04); similar products (T05); add again (T06); direct add (T07).

## Subtasks

- [x] T03.1 `defineAction` + `ActionResult` + test
- [x] T03.2 Save schema + `save-products` action + tests (MSW: new, edited with `version`, mixed batch, validation problem, stale version)
- [x] T03.3 Row editing: quantity, expiry, remove, edit pack size; tests
- [x] T03.4 "To fix" search combobox; test
- [x] T03.5 Review view: rows, a "Save" step that skips C2 when nothing is new or edited; row-level errors; messages

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` and `pnpm nx run-many -t biome-check knip 2>&1 | tail -5` pass.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): review rows and save products (E04.S06.T03)`), stop.

Status: done

Report: First Server Action: `shared/actions` (`defineAction`, `ActionResult`), `save-products` (C2, `throwOnError` + thrown problem to `ApiError`) and `search-product-options` actions passed to the review as `reviewActions`. Rows are editable (quantity, expiry, pack size, remove); a pack size change on a known product makes a new product (no `version` source in Q1, so no edit path yet); C2 is skipped when nothing is new; saved ids and versions stay in `useReviewRows().saved` for T04. Tests: define-action, save and search actions (MSW), view models, review component.
