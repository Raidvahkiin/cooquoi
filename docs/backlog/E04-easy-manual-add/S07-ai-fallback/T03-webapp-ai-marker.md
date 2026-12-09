# E04.S07.T03 — Webapp row marker for AI candidates

## Goal

The add screen marks AI candidates on review rows so the member checks them before confirming.

## Read only

- `contracts/contexts/market/models.tsp` (`Candidate.matchedBy` already has `ai`, from E04.S04.T01)
- `ts/apps/cooquoi-webapp/src/features/market/models/resolved-line.view-model.ts` and the review row component (from E04.S06)
- `ts/apps/cooquoi-webapp/AGENTS.md` "UI, styling, text"

## Reference

- An Astryx badge on the row, text in `messages/{en,fr,vi}.json`.

## Skills

`webapp-ui`, `webapp-test`

## Model

haiku

## Out of scope

Backend (T02).

## Subtasks

- [ ] T03.1 View model flag + row badge + MSW fixture with an `ai` candidate + test

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` passes.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): mark AI candidates (E04.S07.T03)`), stop.

Status: blocked (OQ2)

Report:
