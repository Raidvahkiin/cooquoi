# E04.S05.T01 — Default pantries exist when the first sign-in returns

## Goal

When `me:sign-in` creates a household, the Foodventory context's default Pantry aggregates exist before the response is sent, so the first `GET /v1/pantries` is never empty.

## Read only

- `docs/backlog/E02-foodventory-api/findings.md` #1
- `docs/backlog/direction.md` 2026-12-08 findings 3 (reaction-created ids) and 6
- `dotnet/src/Cooquoi.Context.Household/Features/SignIn/{SignInEndpoint,UserSignIn}.cs` (`UserSignIn.cs:28-55`: own transaction, advisory lock, `SaveChangesAndFlushMessagesAsync`)
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/HouseholdCreatedHandler.cs:11-22`
- `dotnet/tests/Cooquoi.Context.Foodventory.Tests/Integration/HouseholdCreatedHandlerTests.cs:16-36`
- `dotnet/AGENTS.md` "Hard rules" (cross-context references through `PublicApi` only)

## Reference

Pick the smallest option that keeps the contexts decoupled, and say which in the report:
- (a) Sign-in waits for the cascade: after `SaveChangesAndFlushMessagesAsync`, the endpoint awaits the local handling of `HouseholdCreated` (Wolverine local invoke of the integration event instead of a fire-and-forget publish, with the handler staying idempotent as it is). Keep the outbox publish for other consumers.
- (b) Foodventory exposes `IFoodventoryPantries.EnsureDefaultsAsync(householdId, locale)` in its `PublicApi`; the Household sign-in calls it in the same request after its commit; the `HouseholdCreated` handler stays as the safety net (it already does nothing when pantries exist).
Default: (a) if Wolverine supports it without a second transaction on the Household side, else (b). Pantry ids stay `PantryId.New` (direction finding 3 is for E03.S04).

## Skills

`dotnet-feature`, `dotnet-test`

## Model

opus

## Out of scope

Deterministic ids for reaction-created entities (E03.S04); the malformed JSON fix (T02).

## Subtasks

- [x] T01.1 Test first: sign in a new user, then `GET /v1/pantries` with no tracked-session wait → three default pantries (fails today)
- [x] T01.2 Fix (a) or (b)
- [x] T01.3 Second sign-in creates none; the replayed `HouseholdCreated` still does nothing (existing test)
- [x] T01.4 `docs/backlog/debt.md` row #1 → `done`

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`fix(household): default pantries exist when first sign-in returns (E04.S05.T01)`), stop.

Status: done

Report:
- Option (a): `UserSignIn` invokes `HouseholdCreatedEvent` inline (`IMessageBus.InvokeAsync`) after its commit; the outbox publish stays. No second Household transaction.
- Inline invoke and outbox copy raced (23505, 40P01 on `ux_pantries_household_name_key`): `HouseholdCreatedHandler` now serializes per household with `pg_advisory_xact_lock`; a failed inline invoke is logged (outbox copy delivers), and the in-lock early return also invokes.
- Test `The_default_pantries_are_listed_as_soon_as_the_first_sign_in_returns` (untracked sign-in, then list → 3) failed before, passes now; existing replay test green.
- Full suite green twice (446), `dotnet format --verify-no-changes` clean; debt row → done.
