# E03.S02.T03 — Backend: client ids, `occurredOn`, empty stock rule in the domain

## Goal

Create pantry, restock and move accept client-supplied ids, and a reused id returns 409 `common.alreadyExists`. Restock accepts `occurredOn`, checked in the domain. "A stock with no items counts as not found" moves from the endpoint into the domain.

## Read only

- `docs/architecture/adr/0024-offline-server-authority.md` Decision 7 and rules R1 and R4 (from T01)
- `dotnet/AGENTS.md` "Use cases", "Domain"
- `dotnet/src/Cooquoi.Context.Foodventory/Features/Restock/Restock.cs:20-25` (`ToNewStockLine` calls `StockItemId.New()`), `RestockEndpoint.cs:31-66` (`today` from `TimeProvider` at line 50)
- `dotnet/src/Cooquoi.Context.Foodventory/Features/CreatePantry/CreatePantryEndpoint.cs:27`, `Features/MoveStockItem/MoveStockItemEndpoint.cs:54`
- `dotnet/src/Cooquoi.Context.Foodventory/FoodventoryModule.cs:21-38` (`UniqueConstraints` passed to `ConstraintViolationInterceptor`)
- `dotnet/src/Cooquoi.Context.Foodventory/Features/ConsumeIngredient/ConsumeIngredientEndpoint.cs` `LoadAsync` (the `Items.Count > 0` check)

## Reference

- **Ids:** where the endpoint calls `<X>Id.New()` today, use `request.<id> is { } id ? new <X>Id(id) : <X>Id.New()`.
  - Restock: in `ToNewStockLine`.
  - Create pantry: line 27.
  - Move: line 54, from `splitStockItemId`.
  - Request records get the optional `Guid?` properties named as in the contract (T02).
- **Reused id → 409:** add `common.alreadyExists` to `CommonError` (Conflict kind; params `resource`, `id`).
  - Map the primary key constraints of the pantry and stock item tables to it in `FoodventoryModule.UniqueConstraints`. Use the real constraint names from the `InitialFoodventory` migration, `pk_…`, found with grep.
  - Check that the `ConstraintViolationInterceptor` sees primary key violations as unique violations (Postgres 23505). If it only matches named unique indexes, extend it in `Raidvahkiin.Ddd.EntityFrameworkCore` and report that change.
  - The error-catalogue test needs `CommonError.AlreadyExists` in `Raidvahkiin.Ddd`, which is already in `OwnAssemblies`.
- **`occurredOn`:**
  - `Restock` request gets `DateOnly? OccurredOn`. The endpoint passes `today` (from `TimeProvider`) and `occurredOn ?? today` to the domain.
  - In `IngredientStockAggregate.Restock`, add a check before any change: `occurredOn` must be between `today − 7 days` and `today`, otherwise `IngredientStockError.OccurredOnOutOfRange` (`foodventory.occurredOnOutOfRange`, BusinessRule; param `occurredOn`).
  - Items get `AddedOn = occurredOn`.
  - The domain still never reads the clock (ADR 0023): both dates are parameters.
- **Empty stock:** `ConsumeFromStock` (or a small aggregate method it calls) throws `CommonError.NotFound` (`resource` IngredientStock, `id` the ingredient id) when the aggregate holds no item. `LoadAsync` goes back to a plain household-scoped load. The integration test `An_ingredient_whose_items_are_all_consumed_is_not_found` must stay green unchanged.
- **Tests:**
  - Domain, in `Cooquoi.Context.Foodventory.Domain.Tests`: occurredOn at the limits (today, today − 7, today − 8 rejected, tomorrow rejected); empty stock is not found.
  - Integration: a client `stockItemId` is used and returned; the same id in another request gives 409 `common.alreadyExists`; restock with `occurredOn` sets `addedOn`; create pantry with an `id`.

## Skills

`dotnet-domain`, `dotnet-feature`, `dotnet-test`, `refactor`

## Model

sonnet

## Out of scope

`StockState` responses (T04), put-away (T05).

## Subtasks

- [x] T03.1 `CommonError.AlreadyExists` and the primary key constraint mapping, plus the interceptor change if needed.
- [x] T03.2 Optional client ids on create pantry, restock and move.
- [x] T03.3 `occurredOn` on restock with the domain check, and its domain tests.
- [x] T03.4 Empty stock rule in the domain; `LoadAsync` simplified.
- [x] T03.5 Integration tests.

## Done when

`dotnet build dotnet/Cooquoi.slnx -v q` has 0 warnings, `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` passes, and `dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` is green. Drift may still list the T04 and T05 operations.

Then:
- tick the subtasks;
- write the report;
- set the status;
- commit `feat(foodventory): client ids and occurredOn for offline replay (E03.S02.T03)`;
- stop.

Status: done (not committed, per parent)

Report:
- Added `CommonError.AlreadyExists` (+ `pk_pantries`/`pk_stock_items` mapped; interceptor needed no change), optional client ids on create pantry, restock line and move (`splitStockItemId`), `occurredOn` on restock (domain check R4, `IngredientStockError.OccurredOnOutOfRange`; `Restock(lines, facts, today, occurredOn)`), empty-stock NotFound in `ConsumeFromStock`, `LoadAsync` simplified.
- Aggregate also rejects an id already held by the same stock (EF would 500 on tracked duplicates); cross-stock reuse is caught by the PK. Proposed expiry now starts from `occurredOn`.
- Verified: build 0 warnings, format clean, `dotnet test` 329/329 green (new: domain limits and empty stock, integration for ids, occurredOn, split id).
