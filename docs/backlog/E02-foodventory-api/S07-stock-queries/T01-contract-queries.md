# E02.S07.T01 — Contract: stock queries Q2–Q6

## Goal

The contract declares the five read operations with their filters, sort keys and views (`IngredientStockView`, `IngredientStockDetail`), reusing `StockItemView`, `Quantity`, `ExpiryKind` and the S06 bodies (`SetThreshold`, `DefineHouseholdConversion`) already in `models.tsp`.

## Read only

- `.claude/skills/contract/SKILL.md` (steps 1–4)
- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) "Queries"
- `contracts/contexts/foodpedia/routes.tsp:12-26` (`ListOperation` with filter, `ReadOperation`), the `IngredientFilter` model in `models.tsp`
- `contracts/common/operations.tsp:18-34`
- `contracts/contexts/foodventory/models.tsp` (`StockItemView`, `StockState`, `Quantity`, `ExpiryKind`, `IngredientStockPath`, `SetThreshold`, `DefineHouseholdConversion`)
- Open questions E02-OQ5, E02-OQ7 ([epic](../epic.md#open-questions))

## Reference

- Q2 `GET /v1/stock-items` `ListOperation<StockItemFilter, StockItemView>`: `pantryId?: string` (a uuid or the literal `none`; document it), `needsExpiry?: boolean`, `sort` keys `expiry`, `name`, `added` (default `expiry`). No `tags` (Q7).
- Q5 `GET /v1/stock-items/expiring` `ListOperation<ExpiringFilter, StockItemView>`: `withinDays?: int32` (default 3, 0–60), `includeExpired?: boolean` (default true).
- Q3 `GET /v1/stock` `ListOperation<IngredientStockFilter, IngredientStockView>`: `q?` (≤ 100), `pantryId?`. `IngredientStockView`:
  - `ingredientId`, `ingredientName`, `baseUnit`, `total: decimal`.
  - `unnormalized: Quantity[]`, `earliestExpiry?: plainDate`, `missingExpiryCount`.
  - `state: "ok" | "low" | "over" | "noThreshold"`, `expiryKind` (effective), `ingredientRetired`.
- Q4 `GET /v1/stock/{ingredientId}` `ReadOperation<IngredientStockDetail, IngredientStockPath>`:
  - `items: StockItemView[]` (the client groups by `pantryId`), `total`, `threshold?`.
  - `conversions: { unit, unitAmount, baseAmount }[]`, `expiryKind`, `expiryKindOverride?`.
  - `rememberedShelfLives: { storage, days }[]`, `version`.
- Q6 `GET /v1/stock/low` `ListOperation<LowStockFilter, IngredientStockView>`: `includeOverstock?: boolean`.
- Conventions (ADR 0021): enum values camelCase (`noThreshold`), URL segments kebab-case. The `state` union mirrors the domain `StockLevel` enum (`noThreshold`, `ok`, `low`, `over`) so the backend maps it with `ContractEnumNames`; name it `StockLevel`.
- `threshold?` reuses the `SetThreshold` shape (`low?`, `over?`); `conversions` items reuse the `DefineHouseholdConversion` shape. `rememberedShelfLives[].storage` is `StorageType`.
- Q3 `pantryId` filters which ingredients are listed (those with an item in that Pantry aggregate); `total` and `state` stay the whole IngredientStock aggregate's, so they match the writes (R2). Document it.
- Q4 sets an `ETag` header (= `version`), like the other read operations.
- Q5: the route order or a guid constraint keeps `/v1/stock/low` from matching `{ingredientId}`. Note it in the doc comment for the backend.

## Skills

`contract`

## Model

sonnet

## Out of scope

C# (T02, T03); the summary (E02.S08.T01)

## Subtasks

- [x] T01.1 Filters and views
- [x] T01.2 Five routes with doc comments (use-case ids, defaults, sort keys)
- [x] T01.3 `pnpm nx run @cooquoi/api-client:generate`; commit

## Done when

`pnpm nx run-many -t typecheck test lint -p @cooquoi/webapp @cooquoi/api-client @cooquoi/contracts 2>&1 | tail -5` is green.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(contracts): Foodventory stock queries (E02.S07.T01)`), stop.

Status: done

Report: added StockItemFilter, ExpiringFilter, IngredientStockFilter, LowStockFilter, StockLevel, IngredientStockView, IngredientStockDetail (+ HouseholdConversionView, RememberedShelfLife) and five routes (listStockItems, listExpiringStockItems, listStock, getIngredientStock, listLowStock) in StockOperations; client regenerated. Done-when green. Drift not run (backend lacks the operations, expected).
