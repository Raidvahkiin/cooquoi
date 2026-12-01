# E03.S02 — Command conventions for offline replay

## Goal

Before E02.S06 adds new commands:
- record the offline decision as ADR 0024;
- write the four rules that keep a future phone application layer thin;
- make the existing Foodventory commands safe to replay from an offline queue.

What changes in the commands:
- the client may supply new ids;
- a restock carries when it happened;
- every stock write returns the IngredientStock aggregate's new state;
- putting away a whole shop is one call.

## Acceptance

- [ ] ADR 0024 "Offline: server authority and command replay" is accepted and amends ADR 0007 (Decision). It is indexed in `docs/README.md`.
- [ ] Four rules are written in `dotnet/AGENTS.md`, the `dotnet-domain`, `dotnet-feature` and `dotnet-review` skills:
  - R1: no business rule in an endpoint;
  - R2: state the phone shows is computed in the aggregate, never in an event handler;
  - R3: a reaction handler only maps the event's fields to one domain call;
  - R4: validators check shape only, and any check a user can trigger with valid input lives in the domain.
- [ ] **Client ids:** `CreatePantry.id?`, `RestockLine.stockItemId?` and `MoveStockItem.splitStockItemId?`.
  - When given, the server uses them; when absent, it generates them as today.
  - An id already in use returns 409 `common.alreadyExists`, mapped from the primary key constraint, not a 500.
  - Replaying with the same `Idempotency-Key` still returns the stored response.
- [ ] **`occurredOn?`** (plain date) on restock sets the items' `addedOn`, which drives FV7 order, FV8 proposals and FV15 learning.
  - The domain checks `today − 7 days ≤ occurredOn ≤ today`; otherwise 422 `foodventory.occurredOnOutOfRange`. This follows R4, and the 7 days match the idempotency key retention (ADR 0014 §6d).
  - Absent means today.
- [ ] **Writes return state:** a `StockState { stockVersion, items: StockItemView[] }` holds every item of the touched IngredientStock aggregate after the write.
  - `:adjust` and `:set-expiry` return 200 with `StockState` and an `ETag`, through a new template `ReplaceActionWithResultOperation` (If-Match).
  - `:discard` returns 200 with `StockState`.
  - `ConsumeResult` (S3, S4) and `MoveResult` (S2) gain `stock: StockState`.
  - `RestockResult` is unchanged: its items already carry `stockVersion`.
- [ ] **Batch put-away:** `POST /v1/stock-items:put-away` with `lines[]` (`stockItemId`, `pantryId`, `expiry?`), 1 to 50 lines, whole items only, as one transaction.
  - It returns `StockState[]`, one per touched IngredientStock aggregate.
  - Errors are the same as `:move`: 404 for an item or pantry not in the household (FV2); FV8 and FV15 apply per line.
- [ ] "A stock with no items counts as not found" moves from `ConsumeIngredientEndpoint.LoadAsync` into the domain (R1).
- [ ] Domain tests for the `occurredOn` range and the empty stock rule. Integration tests per changed endpoint.
- [ ] Error catalogue green, with `common.alreadyExists` and `foodventory.occurredOnOutOfRange` in `messages/{en,fr,vi}.json`.
- [ ] Full verification green, with drift `none` at the end of the story.

## Context

- [E03 epic](../epic.md); decisions from the parent session are copied into each task's Reference.
- `contracts/contexts/foodventory/models.tsp` (`CreatePantry` 37, `RestockLine` 116, `MoveResult` 152, `ConsumeResult` 183), `routes.tsp`, `contracts/common/operations.tsp` (`ActionWithResultOperation` 68–84, `ReplaceActionOperation` 86–105)
- `dotnet/src/Cooquoi.Platform/OpenApi/OperationContract.cs` (`ActionWithResult` 73, `ReplaceAction` 87)
- `dotnet/src/Cooquoi.Context.Foodventory/Persistence/Projections/StockItemViews.cs:37-60`, `Features/MoveStockItem/MoveStockItemEndpoint.cs:54-60`
- `dotnet/AGENTS.md` "Use cases", "Responses and HTTP semantics", "Domain"

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-adr-and-rules.md) | ADR 0024 and the four rules | done | — | yes | subagent (sonnet) |
| [T02](T02-contract.md) | Contract: client ids, `occurredOn`, `StockState` responses, put-away, new template and errors | done | — | yes | subagent (sonnet) |
| [T03](T03-ids-occurred-on.md) | Backend: client ids, `occurredOn`, empty stock rule in the domain | todo | T02 | no | |
| [T04](T04-state-responses.md) | Backend: `StockState` on every stock write, `ReplaceActionWithResult` | todo | T03 | no | |
| [T05](T05-put-away.md) | Backend: batch put-away endpoint | todo | T04 | no | |

- T01 touches docs and skills only, T02 touches `contracts/`, the generated client and the webapp messages. They don't overlap.
- T03–T05 all regenerate `dotnet/generated/openapi.json`, so they run in order.
- Drift is red between T02 and T05, as in E02.S05. T05 closes it.

## Summary

(written when done)
