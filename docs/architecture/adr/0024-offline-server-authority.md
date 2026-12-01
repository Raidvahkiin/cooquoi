# ADR 0024 — Offline: the server stays the authority and replays the phone's commands

- **Status**: Accepted
- **Date**: 2026-12-01

## Context

Offline use is essential: reading recipes while cooking, checking and changing stock in a shop with no signal. [ADR 0007](0007-mobile-strategy.md) says "PWA now, Flutter later", and E03.S01 made the domains portable ([ADR 0023](0023-domain-only-assemblies.md)).

A spike (branch `claude/spike-flutter-native-domain-1dc352`) compared three ways to handle events:

| Option | Cost | Verdict |
|---|---|---|
| **(a) The server re-runs the commands the phone queued** | Low | **Chosen** |
| (b) The phone sends its own events | Weeks | Rejected |
| (c) A local event bus across contexts | Months | Rejected |

## Decision

1. **The server is the authority.** The phone keeps a local copy and queues the user's **commands**, each with its `Idempotency-Key`. On reconnect it replays them, in order, to the existing endpoints. The server re-runs them and is the only author of real events.
2. **Only the user's commands are replayed. Reactions are recomputed:** on the phone for display only, on the server for real through the outbox. Never queue a derived command, or the server's own handler would apply it a second time.
3. **The mobile application layer lives in the native library, for the phone only:** per-context command functions; an in-memory store, hydrated once from the phone's SQLite and saved by Dart from the returned changes; a dispatcher that runs the reactions locally. It shares with the server the domain projects and the reactions, written as pure functions. A shared `Decide` function per use case is extracted only where the same fix keeps being needed on both sides.
4. **The webapp stays online first**, with a read-only offline cache (service worker) and writes queued as pending. The C# library in WebAssembly stays possible later, because the library's entry points are JSON in, JSON out. Revisit when the timing of the Flutter app is known.
5. **Offline window: at most 7 days**, the idempotency key retention ([ADR 0014](0014-backend-structure.md) §6d). The phone warns after 5 days and refuses new writes after 6. The server rejects an `occurredOn` older than 7 days.
6. **Reconnect behaviour:**
   - 2xx: confirm, and replace the local estimate with the server's state.
   - 404 for an item that is gone: a discard counts as done; a consume or move is dropped, with a notice.
   - 412: retry automatically when the field the command changes was not changed by someone else; otherwise ask the user.
   - 422: goes to a "Needs attention" list.
   - Commands that depend on a failed one are blocked with it.
   - After replay, re-hydrate from the server.
7. **Command conventions** (E03.S02): client-supplied ids, `occurredOn` where the date drives rules, writes return the new state, and batch actions for what users do in bulk.
8. **Four rules** keep the phone's application layer thin (also in `dotnet/AGENTS.md`):
   - **R1:** no business rule in an endpoint. An endpoint does HTTP, auth, If-Match and ETag, idempotency, loading and the household scope, then one domain call.
   - **R2:** state the phone shows (totals, low/over state, normalization) is computed in the aggregate or a domain service, never in an event handler.
   - **R3:** a reaction handler only maps the event's fields to one domain call. Example: `HouseholdCreatedHandler` calls `DefaultPantries.For`.
   - **R4:** validators check shape only (allowed values, required fields, lengths, protection limits). Any check a user can trigger with valid input lives in the domain.

**Deferred:** the snapshot (H1) and catalogue (H2) exports, then decimals as strings: E03.S03, after E02.S08. Rebuilding aggregates from a snapshot (D3), portable integration events, the dispatcher and the native proof: E03.S04.

## Consequences

- S06 and later commands follow the conventions and rules from the start.
- The server code does not change for the phone.
- The phone's application layer is a second, thin layer to maintain.
- Offline writes are bounded to 7 days, and a conflict after that is surfaced to the user, not merged silently.

## Alternatives

- **The phone sends its own events (b):** weeks of work, and two authors of real events.
- **A local bus across contexts (c):** months of work to rebuild the outbox on the phone.
- **A shared application layer for every use case:** couples the server's HTTP, persistence and idempotency concerns to the phone. Only a `Decide` function is shared, and only where needed.
- **The web running the library in WebAssembly now:** possible later through the JSON entry points, not worth it before the Flutter timing is known.
- **Avalonia instead of Flutter:** noted, decided outside this ADR. The decision here holds for either.
