# E04.S06.T02 — Follow-up questions, one at a time

## Goal

For each resolved line with `questions[]` (Q1), the screen asks them survey style, one at a time: which ingredient, which pack size, how many. Answering all questions settles the line; no line is saved or stocked yet.

## Read only

- `ts/apps/cooquoi-webapp/AGENTS.md` "Structure", "File types", "UI, styling, text"
- [Market use cases](../../../contexts/market/use-cases.md) Q1, "Magic input flow" step 2; [domain model](../../../contexts/market/domain-model.md) "ProductResolver"
- `ts/apps/cooquoi-webapp/src/features/market/` (resolved-line view model and components from T01)
- `contracts/contexts/market/models.tsp` `Question` (from E04.S04.T01)

## Reference

- `models/survey.view-model.ts`: flattens the lines' `questions` into an ordered queue (line by line; per line ingredient, then pack size, then quantity); an answer updates the line (chosen ingredient, a pack size from the choices or typed amount and unit, quantity) and removes its question. The pack size choices were built by the API for the ingredient the Q1 candidate proposed; after the user picks another ingredient, re-resolve that one line through Q1 with `{ text, ingredientId }` (the ingredient hint, E04.S04.T01) to get the pack size choices for the chosen ingredient.
- `components/survey/`: one question card at a time (Astryx card, radio choices, "Other" for a typed size, number field for quantity), progress "2 of 5", back and skip; wording from `messages/{en,fr,vi}.json` by `kind`; the line text is shown as the card title.
- Output of the survey: lines each with a chosen `ingredientId` or product, pack size and quantity, marked `new` (needs C2) or `known` (existing product, no C2). Held in client state for T03.

## Skills

`webapp-feature`, `webapp-ui`, `webapp-test`

## Model

sonnet

## Out of scope

Saving new products (T03); add to stock (T04); changing the API (questions come from Q1 as is).

## Subtasks

- [x] T02.1 `survey.view-model.ts` + tests (order, one line with three questions, none for a settled line, skip)
- [x] T02.2 Question card component for the three kinds + messages
- [x] T02.3 Survey flow component: one at a time, progress, back, skip; browser test with MSW fixtures (answer a pack size, then a quantity)
- [x] T02.4 Mark each answered line `new` or `known`; tests

## Done when

`pnpm nx run-many -t lint typecheck test -p @cooquoi/webapp 2>&1 | tail -5` and `pnpm nx run-many -t biome-check knip 2>&1 | tail -5` pass.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(webapp): follow-up questions survey (E04.S06.T02)`), stop.

Status: done

Report: Survey under the results (`components/survey/`, `models/survey.view-model.ts`): ingredient, pack size, quantity one at a time with progress, back, skip; lines end `new` or `known`. Picking an ingredient re-resolves the line via server action `resolveLineForIngredient`. lint/typecheck/test/biome/knip pass.
