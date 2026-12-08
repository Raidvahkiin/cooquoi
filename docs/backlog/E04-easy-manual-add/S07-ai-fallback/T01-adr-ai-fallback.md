# E04.S07.T01 — ADR: resolver AI fallback

## Goal

The decision on E04-OQ2 is recorded as an ADR: provider and model, call shape (one call per list, structured output of ingredient code and pack size), daily cap per household, cost estimate, privacy note.

## Read only

- [ADR 0005](../../../architecture/adr/0005-ai-suggestions-token-strategy.md) Decision
- [Market domain model](../../../contexts/market/domain-model.md) OQ2, "Domain services"
- `docs/README.md` ADR table (next number, format)
- [epic](../epic.md) OQ2

## Reference

- ADR format = `docs/architecture/adr/0025-market-feeds-foodventory-with-ingredients.md` (Context, Decision, Consequences, Alternatives). Add the row to `docs/README.md`; mark Market OQ2 and E04-OQ2 **Decided** with a link.

## Skills

none

## Model

opus

## Out of scope

Code (T02, T03).

## Subtasks

- [ ] T01.1 Write the ADR with the user's decision (ask if not given)
- [ ] T01.2 ADR table, Market OQ2, E04-OQ2 updated; story status → todo

## Done when

`grep -n 'OQ2' docs/backlog/E04-easy-manual-add/epic.md` shows **Decided** and the ADR is listed in `docs/README.md`.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`docs: ADR resolver AI fallback (E04.S07.T01)`), stop.

Status: blocked (OQ2)

Report:
