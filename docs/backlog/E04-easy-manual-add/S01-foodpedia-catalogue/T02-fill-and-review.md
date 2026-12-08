# E04.S01.T02 — Fill missing fields, user review, write the seed file

## Goal

Every staged ingredient gets the fields the source lacks (French synonyms, en/vi names, base unit, expiry kind, shelf life and storage, common conversions), the user reviews them, and the result is merged into `foodpedia-seed.json`.

## Read only

- `scripts/foodpedia-catalogue/staging.json` (from T01)
- `dotnet/src/Cooquoi.Context.Foodpedia/Persistence/Seed/SeedFile.cs:8-21`, `foodpedia-seed.json` (the 12 existing ingredients as examples of good values)
- [Foodpedia domain model](../../../contexts/foodpedia/domain-model.md) "ShelfLife", "ExpiryKind", "Invariants", "Seed data"
- [epic](../epic.md) OQ3

## Reference

- Fill in batches of ~100 in this session (OQ3: no API key, no runtime cost): `fr` synonyms as French households type them ("patate" for pomme de terre, "courgette"/"zucchini"), `en` and `vi` primary names, `baseUnit` (`g`, `ml` or `piece`), `expiryKind` (`printed` for packaged dairy and meat, `estimated` for fresh produce with `shelfLife.days` and `recommendedStorage`, `longLife` for dry goods), conversions only where common (`piece` → grams for produce, `l` for liquids already base `ml` needs none).
- Review file `scripts/foodpedia-catalogue/review.md`: one table row per ingredient (code, fr, synonyms, kind, shelf life, storage), flagged rows first (low confidence). The user reads it; the task stops at `blocked (user review)` until they approve or edit, then resumes.
- Merge: append to `foodpedia-seed.json` sorted by code; never change the 12 existing entries.

## Skills

none

## Model

sonnet

## Out of scope

Seeder changes and tests (T03).

## Subtasks

- [ ] T02.1 Fill the staging entries batch by batch; flag doubtful ones
- [ ] T02.2 Write `review.md`; set status `blocked (user review)` and stop
- [ ] T02.3 After approval: apply the user's edits, merge into `foodpedia-seed.json`, delete `review.md`
- [ ] T02.4 Check: every entry has `fr`, a `category:` tag that exists in `tags`, `expiryKind`, and `shelfLife` when `estimated`

## Done when

`dotnet build dotnet/Cooquoi.slnx -v q -nologo -clp:ErrorsOnly` is clean, the T02.4 check passes (a one-line `node -e` over the JSON), and the user approved the review.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodpedia): ~1,000 seeded ingredients (E04.S01.T02)`), stop.

Status: todo

Report:
