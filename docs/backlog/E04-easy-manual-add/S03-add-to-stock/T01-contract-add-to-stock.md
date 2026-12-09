# E04.S03.T01 — Contract: C1 add to stock, Q4 add again

## Goal

The contract declares Market C1 (`addToStock`) and Q4 (`listProductHistory`) with their models and errors; the client is regenerated.

## Read only

- [Market use cases](../../../contexts/market/use-cases.md) C1 (and the paragraph after the commands table), Q4; [domain model](../../../contexts/market/domain-model.md) MK4, MK7–MK9
- `contracts/contexts/market/{models,errors,routes}.tsp` (from E04.S02.T01)
- `contracts/contexts/foodventory/routes.tsp:55-57` (restock: an action with a result and client ids)
- `contracts/common/operations.tsp` (`ActionWithResult` `:70`, `List` `:18`)
- `contracts/common/errors.tsp:9-22` (reuse the existing `occurredOn` code, do not add another)

## Reference

- `addToStock` = `ActionWithResult` on `POST /v1/products:add-to-stock`. Body: `id?` (uuid, = the stock addition id, the restock `sourceRef`), `occurredOn?` (date), `lines[]` (1–50): `productId` (existing product, required), `quantity?` (> 0, default 1), `expiry?` (date), `text?` (the typed text, ≤ 200, learned as alias in E04.S04.T03). Result `StockAdditionResult`: `id`, `lines[]` each `{ productId, ingredientLine? { ingredientId, amount, unit }, notStocked? ("noIngredient" | "ingredientRetired") }`, `stock` (`StockState` of the restocked ingredients, from the Foodventory `RestockAsync` result; reuse the Foodventory stock model if the contract has one).
- `listProductHistory` = `List` on `GET /v1/products/history`: `ProductHistoryEntry { product: ProductSummary, lastAddedOn, count, lastPackSize? }`.
- Errors: `market.productNotFound` is `common.notFound` with params; an unknown or invisible `productId` is 404 `common.notFound` (the contract declares it on `addToStock`); there is no `newProduct`: C1 never creates or edits a product (MK7).

## Skills

`contract`

## Model

sonnet

## Out of scope

Q1 resolve (E04.S04.T01); C# (T02–T05).

## Subtasks

- [x] T01.1 Models and errors
- [x] T01.2 Routes; regenerate client and OpenAPI per the `contract` skill

## Done when

`pnpm nx run-many -t build typecheck -p @cooquoi/contracts @cooquoi/api-client @cooquoi/webapp 2>&1 | tail -5` passes and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -8` lists exactly `addToStock` and `listProductHistory` as missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(contracts): Market add to stock (E04.S03.T01)`), stop.

Status: done

Report:
Added `addToStock` (ActionWithResult, POST /v1/products:add-to-stock) and `listProductHistory` (List) with models in `contracts/contexts/market/`; `StockAdditionResult.stock` is `StockState[]` (one per restocked ingredient).
No new error codes: `productNotFound` is `common.notFound`; reuses `foodventory.occurredOnOutOfRange`/`invalidQuantity` and `common.alreadyExists`. No translation changes needed.
Client regenerated; build+typecheck (contracts, api-client, webapp) pass; drift lists exactly the 2 missing paths.
