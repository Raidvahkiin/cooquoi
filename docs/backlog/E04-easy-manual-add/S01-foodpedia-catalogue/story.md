# E04.S01 — Foodpedia catalogue coverage

## Goal

The Foodpedia catalogue holds about 1,000 everyday ingredients with French names and synonyms (plus English and Vietnamese), a category tag, expiry kind, shelf life with recommended storage, and common conversions, loaded by the existing idempotent seeder. The resolver (E04.S04) and the direct add (E04.S06) find what French households type.

## Acceptance

- [ ] The source and its licence are confirmed and recorded (OQ1); attribution written if required.
- [ ] `foodpedia-seed.json` holds ≥ 900 ingredients; the 12 existing codes are unchanged; every ingredient has an `fr` name, a `category:` tag (F9), an expiry kind, and a shelf life when the kind is `estimated`.
- [ ] The user reviewed the AI-filled fields before the commit (OQ3).
- [ ] The seeder loads the file on an empty database and a second run adds nothing; `GET /v1/ingredients?q=patate` (fr) finds the potato.
- [ ] Foodpedia tests green.

## Context

- `dotnet/src/Cooquoi.Context.Foodpedia/Persistence/Seed/` (`FoodpediaSeeder.cs:25-43`, `SeedFile.cs:8-21`, `foodpedia-seed.json`)
- [Foodpedia domain model](../../../contexts/foodpedia/domain-model.md) "Invariants", "Seed data"
- Open questions E04-OQ1, E04-OQ3 ([epic](../epic.md#open-questions))

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-source-and-import.md) | Confirm the licence, import script to a staging file | done | — | yes | subagent s01-t01 |
| [T02](T02-fill-and-review.md) | Fill missing fields, user review, write the seed file | done | T01 | no | subagent s01-t02 |
| [T03](T03-seeder-load.md) | Seeder loads ~1,000 ingredients; search tests | doing | T02 | no | s01-t03 |

## Summary
