# E04.S06.T08 — To put away list, links and nav count

## Goal

`/stock/to-put-away` lists the items with no pantry (Foodventory Q2 `pantryId=none`) with their suggested pantry; both add results link to it, and the nav shows Q1's to-put-away count.

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "Structure", "UI, styling, text"
- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) "Queries" (`StockItemView`, Q1, Q2)
- `contracts/contexts/foodventory/routes.tsp` (list pantries, list stock items)
- `ts/apps/cooquoi-webapp/src/shared/ui/app-frame/app-frame.tsx`
- `ts/apps/cooquoi-webapp/src/features/foodpedia/components/ingredient-search/ingredient-pagination.tsx` (paging)

## Reference

- `features/foodventory/queries/{list-stock-items,list-pantries}.query.ts` + view model (name, remaining quantity, expiry or "expiry missing", suggested pantry); route `src/app/(app)/stock/to-put-away/page.tsx`; read only.
- Nav count from Q1 `toPutAwayCount` in `app-frame.tsx` (a badge on the "Add" or a "To put away" item). C1 restocks Foodventory synchronously (and the add flow updates the stock view from its returned `StockState`) and returns the `StockState`, so the list is already filled when the link is followed; no polling.

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

Moving items into a Pantry aggregate (later epic, with debt finding #2).

## Subtasks

- [x] T08.1 Queries + view model + MSW + tests
- [x] T08.2 Page + paging + empty state
- [x] T08.3 Links from the add-to-stock and direct-add results; nav count; browser test

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` and `pnpm nx run-many -t biome-check knip 2>&1 | tail -5` pass.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): to put away list (E04.S06.T08)`), stop.

Status: done

Report:
Added Q1/Q2 queries, view model, `/stock/to-put-away` page (table, paging, empty state), links from both add results, nav item with Q1 count; en/fr/vi messages; MSW + tests. lint/typecheck/test, biome-check, knip pass. Suggested pantry named via Q1; nav count hidden at 0 or on error.
