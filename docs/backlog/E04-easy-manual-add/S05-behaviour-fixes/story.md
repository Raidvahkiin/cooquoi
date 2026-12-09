# E04.S05 — Behaviour fixes the webapp flow hits

## Goal

Fix two debt findings the E04 webapp flow runs into: right after the first sign-in the household has no Pantry aggregates yet (findings #1), so the "to put away" page has no suggested pantry and Q1 is empty; and a malformed JSON body returns a 400 without an error `code` (findings #4), which the webapp's `ActionResult` mapping cannot translate.

## Acceptance

- [x] Findings #1: `GET /v1/pantries` right after the first `me:sign-in` returns the default Pantry aggregates (integration test with no wait or polling), and a second sign-in still creates none.
- [x] Findings #4: a malformed JSON body returns 400 `application/problem+json` with `code = common.validation` (or a new catalogued code) and a field error; error-catalogue test green; drift `none`.
- [x] `docs/backlog/debt.md` rows #1 and #4 set to `done` with the commit.

Findings #2 (split loses the proposed expiry) waits for the put-away screen (out of scope of E04); #6 (unparseable query values) is not on the E04 path.

## Context

- `docs/backlog/E02-foodventory-api/findings.md` #1, #4
- `docs/backlog/direction.md` 2026-12-08 findings 3 and 6 (reactions that create entities, empty after first sign-in)
- `dotnet/src/Cooquoi.Context.Household/Features/SignIn/UserSignIn.cs:28-55`
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/HouseholdCreatedHandler.cs:11-22`

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-pantries-with-sign-in.md) | Default pantries exist when the first sign-in returns (findings #1) | done | — | yes | s05-t01 |
| [T02](T02-malformed-json-code.md) | Malformed JSON → coded validation problem (findings #4) | done | — | yes | s05-t02 |

T01 (Household/Foodventory sign-in path) and T02 (`Cooquoi.Platform`, building blocks) touch disjoint files.

## Summary

`UserSignIn` runs the Foodventory `HouseholdCreated` handler inline after its commit (7c55e54, 5423208). A per-household advisory lock serialises it with the outbox copy, and an inline failure is logged; the outbox still converges. `MalformedJsonMiddleware` (06bd71c, 691cc67) rewrites Wolverine's generic JSON 400 into `common.validation` with a `body` field error. It buffers only JSON requests (pinned to WolverineFx.Http 6.64.2). Reviewed with dotnet-review; all findings fixed. 470 .NET tests green. Drift lists only the three Market operations that E04.S02 is building.
