# E04.S07 — AI fallback for the resolver

Status: blocked (E04-OQ2 decision)

## Goal

When a typed line gets no candidate from aliases, products or Foodpedia, the resolver asks a small AI model once per list for an ingredient and pack size, capped per household; a confirmed answer becomes a household product (`source = ai`) and an alias, so the same text never costs a second call.

## Acceptance

- [ ] E04-OQ2 decided and recorded as an ADR (provider, model, daily cap per household, privacy note: only the typed lines leave, no household data).
- [ ] Q1 calls the AI only for lines with no candidate, one call per request; candidates carry `matchedBy: "ai"` and a confidence; over the cap → no AI candidates, no error.
- [ ] No AI call in tests (a fake behind an interface); C1 creates `source = ai` products from AI candidates.
- [ ] The webapp marks AI candidates on review rows.

## Context

- [Market domain model](../../../contexts/market/domain-model.md) "Domain services" (`ProductResolver`), OQ2
- [ADR 0005](../../../architecture/adr/0005-ai-suggestions-token-strategy.md) Decision
- `dotnet/src/Cooquoi.Context.Market/Features/ResolveProducts/` (from E04.S04.T04)

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-adr-ai-fallback.md) | ADR: resolver AI fallback (provider, cap, privacy) | blocked (OQ2) | — | yes | |
| [T02](T02-resolver-fallback.md) | Resolver AI step, cap, `source = ai` | blocked (OQ2) | T01, E04.S04 | no | |
| [T03](T03-webapp-ai-marker.md) | Webapp row marker for AI candidates | blocked (OQ2) | T02, E04.S06 | no | |

## Summary
