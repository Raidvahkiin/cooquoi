# E03.S02.T01 — ADR 0024 and the four rules

## Goal

ADR 0024 records the offline design, and amends ADR 0007. Four rules that keep a future phone application layer thin are written where workers and reviewers read them.

## Read only

- `docs/architecture/adr/0023-domain-only-assemblies.md`: format and tone to copy
- `docs/architecture/adr/0007-mobile-strategy.md`: Decision
- `docs/README.md`: ADR table
- `dotnet/AGENTS.md` "Use cases" (line ~61), "Domain" (~110), "Hard rules" (~49)
- `.agents/skills/dotnet-domain/SKILL.md` "Do not"; `.agents/skills/dotnet-feature/SKILL.md`; `.agents/skills/dotnet-review/SKILL.md`: their checklist headings only (`grep -n '^#'`)

## Reference

These are the facts for ADR 0024. Do not re-derive them.

**Context:**
- Offline use is essential: reading recipes while cooking, checking and changing stock in a shop with no signal.
- ADR 0007 says "PWA now, Flutter later", and E03.S01 made the domains portable (ADR 0023).
- The spike (branch `claude/spike-flutter-native-domain-1dc352`) compared three ways to handle events:
  - (a) the server re-runs commands the phone queued;
  - (b) the phone sends its own events, which costs weeks;
  - (c) a local event bus across contexts, which costs months.

**Decision:**
1. **The server is the authority.** The phone keeps a local copy and queues the user's **commands**, each with its `Idempotency-Key`. On reconnect, it replays them to the existing endpoints in order. The server re-runs them and is the only author of real events (option (a)).
2. **Only the user's commands are replayed. Reactions are recomputed:** on the phone, for display only; on the server, for real, through the outbox. Never queue a derived command, or the server's own handler would apply it a second time.
3. **The mobile application layer lives in the native library, for the phone only:**
   - per-context command functions;
   - an in-memory store, hydrated once from the phone's SQLite and saved by Dart from the returned changes;
   - a dispatcher that runs the reactions locally.

   It shares with the server the domain projects and the reactions, written as pure functions. A shared `Decide` function per use case is extracted only where the same fix keeps being needed on both sides.
4. **The webapp stays online first**, with a read-only offline cache (service worker) and writes queued as pending. The C# library in WebAssembly stays possible later, because the library's entry points are JSON in, JSON out. Revisit when the timing of the Flutter app is known.
5. **Offline window: at most 7 days**, the idempotency key retention (ADR 0014 §6d). The phone warns after 5 days and refuses new writes after 6. The server rejects an `occurredOn` older than 7 days.
6. **Reconnect behaviour:**
   - 2xx: confirm, and replace the local estimate with the server's state.
   - 404 for an item that's gone: a discard counts as done; a consume or move is dropped, with a notice.
   - 412: retry automatically when the field the command changes was not changed by someone else; otherwise ask the user.
   - 422: goes to a "Needs attention" list.
   - Commands that depend on a failed one are blocked with it.
   - After replay, re-hydrate from the server.
7. **Command conventions** (E03.S02): client-supplied ids, `occurredOn` where the date drives rules, writes return the new state, and batch actions for what users do in bulk.

**Rules** (also in `dotnet/AGENTS.md`):
- **R1:** no business rule in an endpoint. An endpoint does HTTP, auth, If-Match and ETag, idempotency, loading and the household scope, then one domain call.
- **R2:** state the phone shows (totals, low/over state, normalization) is computed in the aggregate or a domain service, never in an event handler.
- **R3:** a reaction handler only maps the event's fields to one domain call. Example: `HouseholdCreatedHandler` → `DefaultPantries.For`.
- **R4:** validators check shape only (allowed values, required fields, lengths, protection limits). Any check a user can trigger with valid input lives in the domain.

**Deferred:**
- H1 snapshot and H2 catalogue, then decimals as strings: E03.S03, after E02.S08.
- Rebuilding aggregates from a snapshot (D3), portable integration events, the dispatcher and the native proof: E03.S04.

**Consequences:** S06 and later commands follow the conventions and rules from the start. The server code doesn't change for the phone. The phone's application layer is a second, thin layer to maintain.

## Skills

none (docs only)

## Model

sonnet

## Out of scope

Any code or contract change (T02–T05).

## Subtasks

- [x] T01.1 `docs/architecture/adr/0024-offline-server-authority.md`, Status `Accepted`.
  - Sections: Context, Decision, Consequences, Alternatives.
  - Alternatives: the phone sending its own events; a local bus across contexts; a shared application layer for every use case; the web running the library in WebAssembly now; Avalonia instead of Flutter (noted, decided outside this ADR).
- [x] T01.2 ADR 0007: a one-line note under Decision, "Amended by ADR 0024 (offline)". Add the `docs/README.md` ADR row.
- [x] T01.3 `dotnet/AGENTS.md`:
  - R1 in "Use cases";
  - R2 and R4 in "Domain";
  - R3 in "Domain", next to the integration event row;
  - a "Command conventions" line in "Responses and HTTP semantics": client ids, `occurredOn`, and stock writes returning `StockState`.
- [x] T01.4 Skills:
  - `dotnet-domain` "Do not": no derived state in handlers (R2), no user-triggerable check only in a validator (R4);
  - `dotnet-feature`: the steps follow R1 and R3, and new commands follow the conventions;
  - `dotnet-review` checklist: one line for each of R1–R4.

## Done when

`grep -n '0024' docs/README.md docs/architecture/adr/0007-mobile-strategy.md` shows the row and the note. `grep -c 'R1\|R2\|R3\|R4' dotnet/AGENTS.md` is 4 or more.

Then:
- tick the subtasks;
- write the report;
- set the status;
- commit `docs(adr): 0024 offline server authority and command rules (E03.S02.T01)`;
- stop.

Status: done

Report:

- Added ADR 0024 (Accepted), the ADR 0007 amendment note and the `docs/README.md` row.
- `dotnet/AGENTS.md`: R1 (Use cases), R2-R4 (Domain), command conventions line (Responses); skills dotnet-domain, dotnet-feature, dotnet-review updated.
- Verified: both done-when greps pass (row + note; 4+ R matches). Not committed, per parent.
