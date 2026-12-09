# E04.S02 — Market context skeleton and Product aggregate

## Goal

The Market context exists as a module with its own schema, a domain-only project and mirrored tests (ADR 0023). A household member saves household Product aggregates in a batch, creates or edits (C2), searches products (Q2) and reads one (Q3). Products linked to a retired Foodpedia ingredient are flagged.

## Acceptance

- [x] Projects `Cooquoi.Context.Market`, `Cooquoi.Context.Market.Domain`, `tests/Cooquoi.Context.Market.Tests`, `tests/Cooquoi.Context.Market.Domain.Tests` in `Cooquoi.slnx`; architecture tests cover them (`Market` in `Contexts` of `DependencyRulesTests`, plus a rule that `….PublicApi` types do not depend on `….Domain`); schema `market`.
- [x] Domain tests `MK1_…`, `MK3_…`, `MK6_…`: name 1–120, brand ≤ 60; pack size needs an ingredient, amount > 0, unit known for that ingredient or `pack`.
- [x] C2 `POST /v1/products:save` (batch 1–50, client ids, `version` per edited product, Idempotency-Key) creates and edits household products; editing a shared product → 422; another household's → 404 (MK6, MK10); `ProductCreated` / `ProductRenamed` / `ProductLinked`. The optional `text` alias learning is wired in E04.S04.T03 (ProductAlias aggregate).
- [x] Q2 `GET /v1/products?q=` trigram + unaccent on names, household first, paged; Q3 `GET /v1/products/{id}` with ETag.
- [x] Foodpedia `IngredientRetired` flags linked products (`ingredientRetired = true`), tracked-session test. `IngredientRestored` waits for Foodpedia C10 (E04-OQ6).
- [x] Drift `none`; error-catalogue test green.

## Context

- [Market domain model](../../../contexts/market/domain-model.md) "Product (aggregate root)", "Invariants", "Persistence notes"
- [Market use cases](../../../contexts/market/use-cases.md) Q2, Q3, C2
- `dotnet/AGENTS.md` "Layout", "Hard rules", "Domain"
- [ADR 0023](../../../architecture/adr/0023-domain-only-assemblies.md) Decision

## Tasks

| Id | Title | Status | Depends on | Parallel-safe | Session |
|---|---|---|---|---|---|
| [T01](T01-contract-products.md) | Contract: Market context, Product routes, models, errors | done | — | yes | s02-t01 |
| [T02](T02-product-domain.md) | Market domain project: Product aggregate (MK1, MK3, MK6) | done | — | yes | s02-t02 |
| [T03](T03-context-skeleton.md) | Market module, schema, persistence, Foodpedia adapter, retired reaction | done | T02 | no | subagent (opus) |
| [T04](T04-product-endpoints.md) | Endpoint C2 (save products), Q2, Q3 | done | T01, T03 | no | subagent (sonnet) |

T01 (`contracts/`) and T02 (`dotnet/src/Cooquoi.Context.Market.Domain/`, its tests) touch disjoint files. MK2 (barcode uniqueness) is only the unique index in T03: no command sets a barcode before the scan epic.

## Summary

The Market context runs as a module with schema `market` and the domain-only `Cooquoi.Context.Market.Domain`. Its Product aggregate holds MK1/MK3/MK4/MK6/MK10 in the domain via `LinkedIngredient` and the expected version. C2 `products:save` (412 through the new `VersionedBatchAction` template), Q2 trigram search and Q3 are in. Foodpedia `IngredientRetired` flags linked products; this needed `MultipleHandlerBehavior.Separated` (Program.cs). Market reads Household and Foodpedia through PublicApi (context map updated). Reviewed with dotnet-review; findings fixed in aa623f1. Drift `none`. Commits: c6a2b5c, eb98957, 01600d5, 8d798cb, 153a114, baa7fe1, aa623f1, b1d3b79.
