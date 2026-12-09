# E04.S03.T04 — C1 endpoint, persistence, synchronous restock through the gateway

## Goal

`POST /v1/products:add-to-stock` records the addition, updates the ProductHistory aggregates and restocks Foodventory by calling `IFoodventoryStock.RestockAsync` (T03) from `Integration/FoodventoryRestockGateway`. Foodventory saves first, then Market saves. No outbox event.

## Read only

- `dotnet/AGENTS.md` "Use cases", "Responses and HTTP semantics" (idempotency, command conventions), "Persistence", "Published command"
- [ADR 0026](../../../architecture/adr/0026-context-reference-direction.md) Decision
- `contracts/contexts/market/routes.tsp` `addToStock` (from T01)
- `dotnet/src/Cooquoi.Context.Foodventory/PublicApi/{IFoodventoryStock,FoodventoryStock}.cs` (`RestockAsync` from T03)
- `dotnet/src/Cooquoi.Context.Foodventory/Features/Restock/{Restock,RestockEndpoint}.cs` (client ids `Restock.cs:22-26`, `occurredOn` default `RestockEndpoint.cs:64`)
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/FoodpediaFactsProvider.cs` (the shape of an `Integration/` adapter over a published API)

## Reference

- `Features/AddToStock/`: validator shape only (R4: 1–50 lines, `productId` present, quantity > 0, text ≤ 200). Endpoint: load the named products (household or shared; unknown or another household's → 404 `common.notFound` with the id; never creates a product), the ingredient facts through `Integration/FoodpediaIngredientFacts` (E04.S02.T03), the existing ProductHistory rows; one domain call (T02); `db.Add` the addition and history changes; call the gateway; return 200 `StockAdditionResult` carrying the `StockState` returned by `RestockAsync`.
- `Integration/FoodventoryRestockGateway`: maps the ingredient lines to `RestockAsync(householdId, occurredOn, lines, source = market, sourceRef = stockAdditionId)`. Market references the Foodventory and Foodpedia projects (ADR 0026); the `PublicApi` records stay primitives (no Domain types). No call when no line has an ingredient (MK9).
- Order and failure: `RestockAsync` saves Foodventory itself (T03), then the endpoint saves Market with its own `SaveChangesAsync` (this endpoint needs it explicitly, as the "exception: its own transaction" in `dotnet/AGENTS.md`; do not rely on the transactional middleware for the Foodventory part). A failure between the two saves leaves stock restocked and no StockAddition: the client retries with the same id and the restock is a no-op (FV14, ids from `sourceRef` + line index), so C1 is retry-safe.
- Replay paths: same `Idempotency-Key` → the middleware returns the stored response (nothing runs). New key, same `id`, StockAddition already saved → 409 `common.alreadyExists` through the `pk_stock_additions` constraint mapping, as for every client id (ADR 0024 §7). New key, same `id`, StockAddition missing (the Market save failed earlier) → C1 runs normally; the restock is a no-op and returns the current `StockState`.
- Persistence: `stock_additions` (lines as JSON), `product_histories` (unique `household_id, product_id`, mapped to `common.concurrencyConflict` in `UniqueConstraints` like `FoodventoryModule.cs:28-29`); migration (regenerate `InitialMarket` per `dotnet/AGENTS.md` "Persistence").

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Foodventory `RestockAsync` itself (T03); Q4 (T05); alias learning from `text` (the ProductAlias aggregate, E04.S04.T03: accept and ignore `text` here); creating or editing products (C2, E04.S02.T04).

## Subtasks

- [x] T04.1 Configurations + migration (`stock_additions`, `product_histories`)
- [x] T04.2 Request, validator, endpoint, own `SaveChangesAsync` after the restock
- [x] T04.3 `Integration/FoodventoryRestockGateway`; Market project references Foodventory
- [x] T04.4 Tests through the endpoint (both contexts in the same test host; check Market rows and Foodventory stock): existing product with pack size → ingredient line; unknown or invisible product id → 404 as the contract says (nothing written); no-ingredient product → `notStocked`, no restock; Foodventory stock holds the ingredient lines only (no pantry, `source = market`) and the response carries `StockState`; same `id` after a failed Market save → stock restocked once; same `id` after success with a new key → 409 `common.alreadyExists`; MK7 problems; another household's product → 404
- [x] T04.5 Commit `dotnet/generated/openapi.json`

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green (and `Cooquoi.Architecture.Tests` still green with the new Market → Foodventory reference) and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -5` lists only `listProductHistory` missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): add to stock (E04.S03.T04)`), stop.

Status: done

Report:
Design: `StockState`/`StockItemView`/`QuantityView`/`ExpiryView` moved to `Foodventory.PublicApi` (factories stay in `Persistence/Projections/StockStates`), so `RestockAsync` returns published records; Market's `Integration/FoodventoryRestockGateway` builds the C1 response `Integration/StockAdditionResult` carrying them (one schema each, no collision, rules unchanged).
Regenerated `InitialMarket` (re-added the hand-written unaccent SQL it had dropped); a local DB that applied the old `InitialMarket` needs its `market` schema or Postgres volume reset.
6 endpoint tests (MK7/MK8/MK9, 404 incl. other household, 409 replay, retry after failed Market save); `addToStock` added to the operation-list test.
Market, Foodventory, Architecture, Platform tests green; format clean; drift lists only `listProductHistory`.
