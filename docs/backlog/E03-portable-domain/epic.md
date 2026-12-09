# E03 — Portable domain and offline-ready API

## Goal

Prepare the backend for an offline-capable mobile app without deciding its UI stack yet. Each bounded context's domain becomes its own pure assembly, which can also be compiled ahead of time (Native AOT, Avalonia, WebAssembly). Later stories make the API safe to replay from an offline queue of actions. The server stays the only author of events (spike option (a)).

## Source

- Spike "C# domain as a native library for Flutter", on branch `claude/spike-flutter-native-domain-1dc352` and not merged yet. The parts used here: §1 "What would have to move or change" (D1, D2) and §5 "Recommendation".
- [ADR 0014](../../architecture/adr/0014-backend-structure.md) §1 "Solution layout", §5 "Dependency rules"
- [ADR 0007](../../architecture/adr/0007-mobile-strategy.md) Decision

## Rules for every story

- No behaviour change visible through the API: the drift check stays `none` and every existing test keeps passing.
- Namespaces stay `Cooquoi.Context.<Name>.Domain.*`, so moved files keep their `using`s and the mirrored-test rule keeps working.
- Naming: "Foodventory context" vs "Pantry aggregate", never a bare "Pantry".

## Out of scope

- Snapshot rehydration of aggregates (spike D3).
- Shared JSON test cases.
- Decimals as strings in the contract.
- Any mobile code.
- The Native AOT proof on Android.

## Stories

| Id | Title | Status | Depends on |
|---|---|---|---|
| [E03.S01](S01-domain-assemblies/story.md) | Domain-only assemblies per context | done | E02.S05 |
| [E03.S02](S02-offline-commands/story.md) | Command conventions for offline replay: ADR 0024, rules R1–R4, client ids, `occurredOn`, `StockState` responses, batch put-away | done | E03.S01 |
| E03.S03 | Hydrate: H1 household snapshot (ETag = `stateHash`), H2 ingredient catalogue, decimals as strings in the contract | deferred (with mobile work; webapp first, decided 2026-12-08) | E02.S08 |
| E03.S04 | Phone application layer: snapshot rehydration (D3), portable integration events, dispatcher, in-memory store, `cq_*` entry points, native proof on Android | todo (to plan, with mobile work) | E03.S03 |

E02.S06 depends on E03.S01 and E03.S02:
- S01: S06 grows the IngredientStock aggregate, and moving files under a story in progress causes conflicts.
- S02: S06's new commands should follow the command conventions and rules R1–R4 from the start.

## Notes for the mobile work

- Hydrate (S03) must also bring the household's Market products and aliases and the Foodpedia catalogue, so the magic input resolves offline (Market domain model "Offline").
- On-device AI for opaque product names (Apple Foundation Models on iOS 26+, Android Gemini Nano through ML Kit GenAI, or a bundled small model): optional, behind the Market resolver interface; decide when S04 is planned. Without it, unresolved lines stay drafts until reconnect.

## Open questions

| # | Question | Default (**Decided** when confirmed) |
|---|---|---|
| OQ1 | Folder of the domain project: sibling `src/Cooquoi.Context.<Name>.Domain/`, or grouped `src/Contexts/<Name>/…`? | Sibling, with no move of the existing projects |
| OQ2 | Domain tests: keep them in `Cooquoi.Context.<Name>.Tests/Domain/`, or add `Cooquoi.Context.<Name>.Domain.Tests`? | New `tests/Cooquoi.Context.<Name>.Domain.Tests/` per context, mirroring the source structure; domain tests move there; the mirrored-test rule follows — **Decided 2026-11-27** |
| OQ3 | Check the AOT compatibility of the domain assemblies in CI with a real `dotnet publish -p:PublishAot=true`, or only with the `IsAotCompatible` analyzers (warnings as errors)? | Analyzers only. A real publish needs `clang` on the runner, which comes with the native proof |
