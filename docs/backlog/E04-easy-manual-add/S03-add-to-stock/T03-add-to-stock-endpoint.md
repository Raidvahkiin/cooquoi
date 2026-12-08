# E04.S03.T03 — C1 endpoint, persistence, `IngredientsAcquired` through the outbox

## Goal

`POST /v1/products:add-to-stock` records the addition, creates the new household products, updates the ProductHistory aggregates and publishes the `IngredientsAcquired` integration event in the same transaction (outbox).

## Read only

- `dotnet/AGENTS.md` "Use cases", "Responses and HTTP semantics" (idempotency, command conventions), "Persistence"
- `contracts/contexts/market/routes.tsp` `addToStock` (from T01)
- `dotnet/src/Cooquoi.Context.Foodventory/Features/Restock/{Restock,RestockEndpoint}.cs` (client ids `Restock.cs:22-26`, `occurredOn` default `RestockEndpoint.cs:64`, one transaction)
- `dotnet/src/Cooquoi.Context.Foodpedia/Integration/IntegrationEventsHandler.cs:19` and `dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/Events/IngredientRetiredEvent.cs:4` (domain event → integration event cascade)
- `dotnet/src/Cooquoi.Api/Program.cs:54-60` (outbox, domain events scraped from aggregates)

## Reference

- `Features/AddToStock/`: validator shape only (R4: 1–50 lines, exactly one of `productId`/`newProduct`, quantity > 0, text ≤ 200). Endpoint: load the named products (household or shared; unknown → 404 `common.notFound` with the id), the ingredient facts through `Integration/FoodpediaIngredientFacts` (E04.S02.T03), the existing ProductHistory rows; one domain call (T02); `db.Add` the new aggregates; return 200 `StockAdditionResult`.
- Replaying the same `id`: an existing StockAddition with that id → return the stored result, change nothing (MK9 "applied once per id"); Idempotency-Key covers the HTTP replay.
- Persistence: `stock_additions` (lines as JSON), `product_histories` (unique `household_id, product_id`, mapped to `common.concurrencyConflict` in `UniqueConstraints` like `FoodventoryModule.cs:28-29`); migration.
- Integration event: `PublicApi/Events/IngredientsAcquiredEvent` `{ EventId, HouseholdId, OccurredOn, Lines[] (IngredientId, Amount, Unit code, Expiry?) }`; `Integration/IntegrationEventsHandler` returns it from the domain event, as Foodpedia does.

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Foodventory reaction (T04); Q4 (T05); alias learning from `text` (E04.S04.T03: accept and ignore `text` here).

## Subtasks

- [ ] T03.1 Configurations + migration (`stock_additions`, `product_histories`)
- [ ] T03.2 Request, validator, endpoint
- [ ] T03.3 Integration event + cascade handler
- [ ] T03.4 Tests: existing product with pack size → ingredient line; `newProduct` creates a household product; no-ingredient product → `notStocked`, no event; `IngredientsAcquired` published once with ingredient lines only (tracked session); same `id` replayed → same result, no second event; MK7 problems; another household's product → 404
- [ ] T03.5 Commit `dotnet/generated/openapi.json`

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -5` lists only `listProductHistory` missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): add to stock (E04.S03.T03)`), stop.

Status: todo

Report:
