# E04.S05.T02 — Malformed JSON → coded validation problem

## Goal

A request whose JSON body cannot be read returns 400 `application/problem+json` with a catalogued `code` and a field error, like every other validation problem.

## Read only

- `docs/backlog/E02-foodventory-api/findings.md` #4
- `dotnet/AGENTS.md` "Errors"
- `dotnet/src/Cooquoi.Api/Program.cs:37-38,81` (ProblemDetails, `DomainExceptionHandler`, FluentValidation problem middleware)
- `dotnet/src/BuildingBlocks/Raidvahkiin.Ddd.AspNetCore/{ProblemKind.cs:15,DomainExceptionHandler.cs:16}`
- `dotnet/src/Cooquoi.Platform/Validation/ContractProblemDetailSource.cs:11-18`
- `contracts/common/errors.tsp:9-35` (common codes and field error codes)

## Reference

- Reproduce first: POST `{"lines": [` to `/v1/stock:restock` in a test and read the problem (likely `BadHttpRequestException` or a Wolverine JSON exception with type `httpstatuses.com/400`, maybe `ERR_VALIDATION` from `ProblemKind.cs:15`).
- Map that exception in the existing exception handler path to `common.validation` with one field error on `body` (field code from `contracts/common/errors.tsp:25-35`, e.g. an existing "invalid" code; add one there only if none fits, then regenerate per the `contract` skill).
- Test in `dotnet/tests/Cooquoi.Platform.Tests/` or the Foodventory restock tests with `Problems.cs` assertions (`dotnet/tests/Cooquoi.Testing/Problems.cs`).

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Unparseable query values (findings #6); pantries after sign-in (T01).

## Subtasks

- [x] T02.1 Failing test with the malformed body
- [x] T02.2 Map the exception to the coded problem
- [x] T02.3 Error-catalogue test and drift; `docs/backlog/debt.md` row #4 → `done`

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` is green and `pnpm nx run @cooquoi/contracts:drift 2>&1 | tail -5` reports none missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`fix(platform): malformed JSON returns a coded validation problem (E04.S05.T02)`), stop.

Status: done

Report:
`MalformedJsonMiddleware` (Platform, after the concurrency retry) rewrites Wolverine's generic `httpstatuses.com/400` into `common.validation` + field error `body` / `validation.invalid`; no contract change.
Test `MalformedJsonTests` (Platform.Tests); solution tests 446 green, drift clean, format clean.
Shortcut: buffers responses of requests with a body.
