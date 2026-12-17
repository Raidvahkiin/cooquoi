# E04.S04.T01 — Contract: Q1 resolve with questions, Q5 similar products

## Goal

The contract declares `resolveProducts` (`POST /v1/products:resolve`) with its candidate and question models, and `similarProducts` (`GET /v1/products/similar`); the client is regenerated.

## Read only

- [Market use cases](../../../contexts/market/use-cases.md) Q1, Q5, "Magic input flow"; [domain model](../../../contexts/market/domain-model.md) "ProductResolver", "SimilarProducts"
- `contracts/contexts/market/{models,routes}.tsp`
- `contracts/common/operations.tsp` (`ActionWithResult` `:70`, `List` `:18`; check whether an operation template fits a read with a body, otherwise declare the route by hand with `@post` and no Idempotency-Key)

## Reference

- Body `{ lines: ResolveLine[] }` (1–50), `ResolveLine = { text (1–200), ingredientId? }`: the optional ingredient hint pins the line to that ingredient (re-resolve after the user picks another ingredient in a follow-up question; pack size choices then come for it). Result `ResolvedLine[]` in input order: `{ text, normalizedText, quantity?, packSizeHint? { amount, unit }, candidates: Candidate[], questions: Question[] }`. `Candidate` = `{ kind: "product" | "newProduct", productId?, productName?, ingredientId, ingredientName?, packSize?, confidence (0–1), matchedBy: "alias" | "productSearch" | "ingredientSearch" | "ai" }` (`ai` reserved for E04.S07, never returned before it). `ingredientId` may be absent for a product with no ingredient.
- `Question` = `{ kind: "ingredient" | "packSize" | "quantity", choices[] }`; ingredient choices `{ ingredientId, ingredientName }` (the candidate ingredients), packSize choices `{ packSize { amount, unit }, productId?, productName? }` (pack sizes seen for the ingredient, household products first, then shared; the client may also let the user type another), quantity has no choices (the client shows a number field, default from the parsed quantity). Empty `questions` when the line is settled. The client picks the wording from `kind`; the API sends no prose.
- `similarProducts` = `List` on `GET /v1/products/similar?productIds=` (1–20 ids, `common.validation` otherwise): items `{ product: ProductSummary, reason: "sameIngredient" | "sameCategory" | "oftenTogether" }`, capped at 20 (say in the report if paged instead).
- `resolveProducts` is a query: no Idempotency-Key header (keep the middleware from requiring it; say in the report how the route opts out, e.g. an existing query-with-body example or the template parameter).

## Skills

`contract`

## Model

sonnet

## Out of scope

C# (T02–T05); the AI step itself (E04.S07).

## Subtasks

- [x] T01.1 Models (candidate, question, similar) and routes; regenerate per the `contract` skill

## Done when

`pnpm nx run-many -t build typecheck -p @cooquoi/contracts @cooquoi/api-client @cooquoi/webapp 2>&1 | tail -5` passes and drift lists only `resolveProducts` and `similarProducts` missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(contracts): Market resolve (E04.S04.T01)`), stop.

Status: done

Report:

New error codes: none (resolve reuses `common.notFound` / `market.ingredientRetired` for a bad hint, similar uses `common.notFound` / `common.validation`); no i18n or `MarketError` change needed.
`resolveProducts` is declared inline (`@post`, no `IdempotencyKeyHeader`; `ActionWithResultOperation` requires it). The C# middleware still demands `Idempotency-Key` on every POST: T04 must exempt `/v1/products:resolve`.
`similarProducts` is `ListOperation` so it returns `Page<SimilarProduct>` (page size cap 100, not 20; T05 enforces 20). `Question` carries `ingredientChoices?` / `packSizeChoices?` by kind. Drift lists only the two missing paths; contracts/api-client/webapp build+typecheck and Architecture tests green.
