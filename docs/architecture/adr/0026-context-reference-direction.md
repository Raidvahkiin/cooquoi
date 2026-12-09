# ADR 0026 — References between contexts follow the upstream direction; Contracts projects when a cycle appears

- **Status**: Accepted
- **Date**: 2026-12-09

## Context

Contexts reach each other only from `Integration/` into the other context's `PublicApi/` (architecture tests in `DependencyRulesTests`). That is a namespace rule inside each context project, so calling another context's `PublicApi` needs a **project reference** to the whole context project, and .NET forbids two projects referencing each other.

Today the graph is acyclic: Foodventory → Foodpedia, Household; Market → Foodventory, Foodpedia ([ADR 0025](0025-market-feeds-foodventory-with-ingredients.md)). The first cycle is foreseeable: Planning reads the Foodventory stock summary, and the Foodventory context consumes Planning's `MealCooked`.

## Decision

1. **A context references only its upstream contexts** (the context map's direction). An upstream context never references a downstream one: to get something done upstream, the downstream context **calls a published command** in the upstream `PublicApi` (as Market → Foodventory restock) rather than publishing an event the upstream must reference.
2. **When a cycle cannot be avoided that way, split every context's published surface into a Contracts project**, in one change for all contexts:
   - `Cooquoi.Context.<Name>.Contracts`: the `I<Context>…` interfaces, their records and the integration events (`<Fact>Event`); it references only `Cooquoi.SharedKernel`.
   - The context project references its own Contracts project and implements the interfaces (internal classes, registered by `<Context>Module`).
   - Another context references only `….Contracts` projects, never a context project. The "only through `PublicApi`" rule then holds at compile time, and project cycles become impossible.
   - Namespaces stay `Cooquoi.Context.<Name>.PublicApi(.Events)`, so code using them does not change.
3. **Not now.** Until a cycle appears, `PublicApi/` stays a folder in the context project: one project less per context.

## Consequences

- The Planning context will consume stock for a cooked meal by calling a Foodventory published command, not through `MealCooked` (decision 1); `MealCooked` stays a Planning event for its own consumers.
- If decision 2 is triggered, the architecture tests on `PublicApi` namespaces become partly redundant with the compiler; keep them for the `Integration/`-only rule.

## Alternatives

- **Wolverine routing by message name without shared types**: no compile-time link, so contracts drift silently.
- **One shared "integration contracts" project for every context**: every change touches a project all contexts depend on.
- **Contracts projects now**: safe, but one project per context with no cycle to break yet.
