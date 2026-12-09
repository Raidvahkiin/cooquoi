# Cooquoi documentation

Business and architecture documentation. Language-agnostic: it describes **what** and **why**.
Implementation details (**how** in a given codebase) live next to the code, in each project's `AGENTS.md`.

## Business

- [Vision](business/vision.md) — what Cooquoi is, actors, key journeys, scope
- [Glossary](business/glossary.md) — ubiquitous language shared by code, docs and conversations
- [Context map](business/context-map.md) — bounded contexts and how they relate

## Bounded contexts

Deep dives per context will live in `contexts/<name>/` (domain model, invariants, use cases).

| Context | Status |
|---|---|
| [Foodpedia](contexts/foodpedia/domain-model.md) | Reviewed ([use cases](contexts/foodpedia/use-cases.md)) |
| [Foodventory](contexts/foodventory/domain-model.md) | Draft ([use cases](contexts/foodventory/use-cases.md)) |
| [Market](contexts/market/domain-model.md) | Draft ([use cases](contexts/market/use-cases.md)); products first, vendors and prices later |
| Cookbook | Later |
| Planning & Suggestion | Later |
| Receipt Scanning | Later (an input of the Market context) |
| Identity & Household | Foundation (minimal) |

## Architecture decisions

| ADR | Title | Status |
|---|---|---|
| [0001](architecture/adr/0001-toolchain-folder-layout.md) | Toolchain-based folder layout | Accepted |
| [0002](architecture/adr/0002-csharp-backend-with-aspire.md) | C# backend orchestrated with Aspire | Accepted |
| [0003](architecture/adr/0003-wolverine.md) | Wolverine for messaging and handlers | Proposed |
| [0004](architecture/adr/0004-keycloak-identity.md) | Keycloak as identity broker | Accepted |
| [0005](architecture/adr/0005-ai-suggestions-token-strategy.md) | AI suggestions: code computes, AI ranks | Accepted |
| [0006](architecture/adr/0006-cicd-github-actions-coolify.md) | CI/CD: GitHub Actions + Coolify on a VPS | Accepted |
| [0007](architecture/adr/0007-mobile-strategy.md) | Mobile: PWA first, Flutter as the future native target | Accepted |
| [0008](architecture/adr/0008-web-ui-astryx.md) | Web UI: Astryx design system | Accepted |
| [0009](architecture/adr/0009-api-contract-typespec.md) | API contract: TypeSpec contract-first, typed list queries | Accepted |
| [0010](architecture/adr/0010-modular-monolith-persistence.md) | Modular monolith and persistence | Accepted |
| [0011](architecture/adr/0011-webapp-api-auth.md) | Webapp ↔ API: Next.js as backend-for-frontend, bearer-only API | Accepted |
| [0012](architecture/adr/0012-internationalization.md) | Internationalization: English, French, Vietnamese | Accepted |
| [0013](architecture/adr/0013-webapp-structure.md) | Webapp structure and conventions | Accepted |
| [0014](architecture/adr/0014-backend-structure.md) | Backend structure and conventions | Accepted (spike items pending) |
| [0015](architecture/adr/0015-user-profile.md) | User profile stored in the backend | Accepted |
| [0016](architecture/adr/0016-package-manager-and-runtime.md) | Package manager, runtime and TypeScript versions | Accepted |
| 0017 | Curator app (reserved, written by E01.S06.T01) | — |
| [0018](architecture/adr/0018-https-everywhere-in-dev.md) | HTTPS everywhere in development | Accepted |
| [0019](architecture/adr/0019-webapp-sessions-in-redis.md) | Server-side webapp sessions in Redis | Accepted |
| [0020](architecture/adr/0020-build-tools-nx-and-dotnet.md) | Build tools: Nx for TypeScript and TypeSpec, the .NET toolchain for C# | Accepted |
| [0021](architecture/adr/0021-enum-values-camel-case.md) | Enum values and error codes are camelCase; URL segments stay kebab-case | Accepted |
| [0022](architecture/adr/0022-property-names-camel-case.md) | Property names are camelCase outside the process | Accepted |
| [0023](architecture/adr/0023-domain-only-assemblies.md) | One portable, domain-only assembly per bounded context | Accepted |
| [0024](architecture/adr/0024-offline-server-authority.md) | Offline: the server stays the authority and replays the phone's commands | Accepted |
| [0025](architecture/adr/0025-market-feeds-foodventory-with-ingredients.md) | Market owns products and restocks the Foodventory context with ingredient lines only | Accepted |
| [0026](architecture/adr/0026-context-reference-direction.md) | References between contexts follow the upstream direction; Contracts projects when a cycle appears | Accepted |

## Work

- [Backlog](backlog/README.md) — epics, stories and tasks, sized for agent sessions

## Conventions

- Diagrams are written in **Mermaid** inside Markdown.
- One ADR per decision, numbered, never rewritten once accepted — supersede it with a new ADR instead.
- Use the terms defined in the [glossary](business/glossary.md); add new terms there first.
