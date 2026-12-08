# E04.S04.T01 — Contract: Q1 resolve

## Goal

The contract declares `resolveProducts` (`POST /v1/products:resolve`) with its candidate models; the client is regenerated.

## Read only

- [Market use cases](../../../contexts/market/use-cases.md) Q1
- `contracts/contexts/market/{models,routes}.tsp`
- `contracts/common/operations.tsp` (`ActionWithResult` `:70`; check whether an operation template fits a read with a body, otherwise declare the route by hand with `@post` and no Idempotency-Key)

## Reference

- Body `{ lines: string[] }` (1–50, each 1–200). Result `ResolvedLine[]` in input order: `{ text, normalizedText, quantity?, packSizeHint? { amount, unit }, candidates: Candidate[] }`. `Candidate` = `{ kind: "product" | "newProduct", productId?, productName?, ingredientId, ingredientName?, packSize?, confidence (0–1), matchedBy: "alias" | "productSearch" | "ingredientSearch" | "ai" }` (`ai` reserved for E04.S07, never returned before it). `ingredientId` may be absent for a product with no ingredient.
- It is a query: no Idempotency-Key header (keep the middleware from requiring it; say in the report how the route opts out, e.g. an existing query-with-body example or the template parameter).

## Skills

`contract`

## Model

sonnet

## Out of scope

C# (T02–T04); the AI step itself (E04.S07).

## Subtasks

- [ ] T01.1 Models and route; regenerate per the `contract` skill

## Done when

`pnpm nx run-many -t build typecheck -p @cooquoi/contracts @cooquoi/api-client @cooquoi/webapp 2>&1 | tail -5` passes and drift lists only `resolveProducts` missing.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(contracts): Market resolve (E04.S04.T01)`), stop.

Status: todo

Report:
