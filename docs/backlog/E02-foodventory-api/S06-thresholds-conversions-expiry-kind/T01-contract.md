# E02.S06.T01 — Contract: threshold, override, household conversions and errors

## Goal

The contract declares S8 `:set-threshold`, S9 `:override-expiry-kind`, S10 `:define-conversion` and S11 `:remove-conversion` on `/v1/stock/{ingredientId}`, each returning `StockState` like `:adjust`. It adds the codes `foodventory.invalidThreshold`, `foodventory.conversionNotNeeded` and `foodventory.invalidConversionAmount` (open question E02-OQ4), with webapp messages.

## Read only

- `.claude/skills/contract/SKILL.md` (steps 1–4)
- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) S8–S11
- `contracts/common/operations.tsp:105-120` (`ReplaceActionWithResultOperation`)
- `contracts/contexts/foodventory/routes.tsp:100-110` (`adjustStockItem`, the pattern to copy)
- `contracts/contexts/foodpedia/routes.tsp:35-38` and the `DefineConversion` model in `contracts/contexts/foodpedia/models.tsp`
- `contracts/contexts/foodventory/{models,routes,errors}.tsp`
- Open question E02-OQ6 ([epic](../epic.md#open-questions))

## Reference

- All four use `ReplaceActionWithResultOperation<Body, StockState, IngredientStockPath>` (E03.S02 command conventions; same as `:adjust`). Doc comment for E02-OQ6: "`If-Match` is required once the ingredient has stock data; the first write on an ingredient with none creates it." Check that `IfMatchHeader` lets that request through without the header; if it is required in the schema, note it in the report and keep the template (the backend enforces Q6).
- Bodies:
  - `SetThreshold { low?: decimal, over?: decimal }`
  - `OverrideExpiryKind { kind: ExpiryKind | null }`
  - `DefineHouseholdConversion { unit, unitAmount, baseAmount }` (copy Foodpedia's `DefineConversion`)
  - `RemoveHouseholdConversion { unit }`
- Codes camelCase (ADR 0021), messages in en, fr, vi for the three errors. URL actions stay kebab-case.

## Skills

`contract`

## Model

haiku

## Out of scope

C# (T02–T05); queries (E02.S07.T01). Drift is red until T04 adds the endpoints: expected.

## Subtasks

- [x] T01.1 Four bodies and routes with doc comments
- [x] T01.2 Three codes and messages
- [x] T01.3 `pnpm nx run @cooquoi/api-client:generate`; commit

## Done when

`pnpm nx run-many -t typecheck test lint -p @cooquoi/webapp @cooquoi/api-client @cooquoi/contracts 2>&1 | tail -5` is green.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit only your files (`git commit -m … -- <paths>`; T02 runs at the same time in this checkout) as `feat(contracts): Foodventory thresholds, override and household conversions (E02.S06.T01)`, stop.

Status: done

Report:
- Four ops on `/v1/stock/{ingredientId}` (`setThreshold`, `overrideExpiryKind`, `defineHouseholdConversion`, `removeHouseholdConversion`; all `ReplaceActionWithResultOperation` returning `StockState`). `defineHouseholdConversion` is named apart from Foodpedia's `defineConversion` because operationIds are unique per document.
- Codes `foodventory.invalidThreshold`, `conversionNotNeeded`, `invalidConversionAmount` added to the union with en/fr/vi messages. The existing foodventory codes were missing from `to-api-error.ts` and mapped to `common.unexpected`, so all eleven are registered there now.
- E02-OQ6: the template keeps `If-Match` required in the schema, as the task allowed. The doc comments say it is required only once stock exists, so the backend (T02–T04) must enforce the create-on-first-write path.
- Green: `pnpm nx run-many -t typecheck test lint -p @cooquoi/webapp @cooquoi/api-client @cooquoi/contracts`. Drift still red until T04.
