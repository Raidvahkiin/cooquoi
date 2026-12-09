# E04.S02.T01 — Contract: Market context, Product routes, models, errors

## Goal

The TypeSpec contract declares the Market context with C2 (save products), Q2 and Q3, the `Product` models and the `market.*` error codes, and the client is regenerated.

## Read only

- [Market use cases](../../../contexts/market/use-cases.md) Q2, Q3, C2; [domain model](../../../contexts/market/domain-model.md) "Product (aggregate root)", MK1, MK3, MK6, MK10
- `contracts/contexts/foodventory/{main,models,errors,routes}.tsp` (layout to copy)
- `contracts/main.tsp:3-6` (context imports)
- `contracts/common/operations.tsp` (templates: List `:18`, Read `:25`, Create `:35`, ReplaceAction `:88`)

## Reference

- New folder `contracts/contexts/market/` mirroring `contracts/contexts/foodventory/`; import it in `contracts/main.tsp`.
- Routes: `saveProducts` = batch action `POST /v1/products:save` (body `products[]` 1–50: `id` client id, `version?` required for an edit, `name`, `brand?`, `ingredientId?`, `packSize?`, `text?` alias to learn; response lists each product with its new `version`; no template fits, so copy an existing action shape in `common/operations.tsp` or add a small template); `searchProducts` = `List` (`GET /v1/products?q=&page=&pageSize=`); `getProduct` = `Read`.
- Models: `Product` (id, scope `shared|household`, name, brand?, barcode?, ingredientId?, ingredientName?, packSize? `{ amount, unit }`, source `curated|household|ai`, ingredientRetired, version), `ProductSummary` for the list.
- Errors (`contracts/contexts/market/errors.tsp`): `market.packSizeNeedsIngredient`, `market.unitNotKnownForIngredient` (params ingredient, unit), `market.productNotEditable` (shared product), a per-item stale-version code (reuse the common precondition code if the `contract` skill says so), `market.ingredientRetired`. Name lengths are validation (`common.validation`).

## Skills

`contract`

## Model

sonnet

## Out of scope

C1, Q4 (E04.S03.T01); Q1 resolve, Q5 (E04.S04); C# (T02–T04).

## Subtasks

- [x] T01.1 `models.tsp`, `errors.tsp`
- [x] T01.2 `routes.tsp`, `main.tsp`, root import
- [x] T01.3 Regenerate the client and the OpenAPI file per the `contract` skill; webapp still typechecks

## Done when

`pnpm nx run-many -t build typecheck -p @cooquoi/contracts @cooquoi/api-client @cooquoi/webapp 2>&1 | tail -5` passes, and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -8` lists exactly the three new operations as missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(contracts): Market products (E04.S02.T01)`), stop.

Status: done

Report:
Market context added (models, errors, routes, root import); openapi.yaml regenerated, api-client generated output is not tracked.
saveProducts uses ActionWithResultOperation (200 + per-product version); stale version reuses common.versionMismatch (409), no new code.
build/typecheck pass; drift lists only the 3 new paths (/v1/products, /v1/products/{productId}, /v1/products:save) as missing.
