# E04.S07.T02 — Resolver AI step, cap, `source = ai`

## Goal

Q1 sends the lines with no candidate to the AI port once per request within the household's daily cap, maps answers to Foodpedia ingredients, and returns them as `matchedBy: "ai"` candidates; C1 creates `source = ai` products from them.

## Read only

- The ADR from T01 (Decision)
- `dotnet/AGENTS.md` "Configuration", "Use cases"
- `dotnet/src/Cooquoi.Context.Market/Features/ResolveProducts/` and `dotnet/src/Cooquoi.Context.Market.Domain/Resolving/CandidateRanking.cs` (from E04.S04)
- `dotnet/src/Cooquoi.Context.Market/Features/AddToStock/` (from E04.S03.T03)

## Reference

- Port `Integration/IProductGuesser` (lines in, `{ line, ingredientCode, packSize? }` out) with a provider adapter per the ADR and a fake for tests; cap counter per household per day (a small table or the existing idempotency store, per the ADR); AI candidates ranked below every other kind, only for lines with none.
- Unknown ingredient codes from the model are dropped (never create a Foodpedia ingredient).

## Skills

`dotnet-feature`, `dotnet-test`

## Model

opus

## Out of scope

Webapp marker (T03).

## Subtasks

- [ ] T02.1 Port, fake, adapter, configuration
- [ ] T02.2 Resolver step + cap + tests (no candidate → AI; over cap → none; unknown code dropped)
- [ ] T02.3 C1 `source = ai` for products created from AI candidates; test

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Market.Tests -v q --no-progress` is green and drift reports none missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): AI fallback in the resolver (E04.S07.T02)`), stop.

Status: blocked (OQ2)

Report:
