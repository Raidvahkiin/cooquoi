# Direction checks

Newest first. Written by `.agents/prompts/direction-check.md` at each epic close and every 3rd story. Verdict `keep going | adjust | stop`; `stop` halts autopilot until the user decides.

## 2026-12-08 — after E02.S08 (E02 close)

**Verdict: keep going**

Findings:
1. **In line.** E02 delivered the roadmap step 1 API with the E03.S01/S02 conventions already applied (domain-only assemblies, client ids, `occurredOn`, `StockState` responses, R1–R4). The split bug (findings #2) sits in the domain (`IngredientStockAggregate.MoveItem` / `ExpiryProposer`), not in an endpoint: R1 holds, and one fix will serve server and phone. Nothing in the code contradicts the decided direction (Flutter + NativeAOT FFI, phone-only application layer, webapp online first, server authority with replay).
2. **Doc drift.** The E03 epic still says "without deciding its UI stack yet", lists D3, decimals as strings and the native proof as out of scope while S03/S04 include them, and its Source is a spike doc on an unmerged branch. ADR 0007 still names a Dart client generated from the contract as the Flutter path (only amended by 0024 for offline). S03/S04 planning has nothing on `main` to read for D1–D3.
3. **Dead end for reactions on the phone.** `HouseholdCreatedHandler` creates the default Pantry aggregates with `PantryId.New` (fresh server ids). ADR 0024 §2 recomputes reactions on the phone: any reaction that creates an entity gets a different id on each side, so a queued command that names it 404s on replay. Harmless today (household creation needs the network), but E03.S04 must settle it before it ports reactions.
4. **Growing debt.** Four `story`-sized behaviour changes from the findings (#1 pantries after sign-in, #2 split loses the proposed date, #4 uncatalogued 400, #6 unparseable query values) have no story. #2 is a domain bug the phone would inherit; #4 and #6 change responses, like decimals as strings. The `cooquoi-dev-cli` "disabled unless dev" check (`cooquoi-realm.json:76`) is still `todo`: a password-grant client must not be live outside dev.
5. **Waste and order.** The roadmap is "API first, suggestions before UI"; H1/H2 and the whole of E03.S04 serve only the phone, whose timing is open (ADR 0024 §4). Decimals as strings, though, is a contract-wide change that gets dearer with every new context (Cookbook, Market quantities and prices).
6. **Risk on the next 3 stories (E03.S03 planning, then S04 or roadmap step 2).** H1 right after the first sign-in returns no Pantry aggregates (findings #1), so the hydrate and its ETag (`stateHash`) must cover that; `stateHash` today covers stock only, not pantries, conversions or thresholds, so it cannot be H1's ETag as is. Decimals as strings breaks the generated client and the webapp fixtures (`api-client-sync`).

Actions (for whoever plans E03.S03; no brief edited here, S03/S04 have none yet):
- Planning E03.S03 must settle: H1 ETag scope (a household-snapshot hash, not the stock summary's `stateHash`); the empty-after-first-sign-in case (findings #1: create pantries in the sign-in transaction, or the client polls); decimals as strings as its **first** task, together with findings #4 and #6 so responses change once; fold findings #2 in as a domain task before S04.
- Planning E03.S04 must settle: deterministic ids for entities created by reactions (e.g. derived from the household id and a slot), or "reaction-created entities are display-only until rehydrate".
- When planning E03: merge or summarise the Flutter native-domain spike on `main`, update the epic's Goal, Source and Out of scope, and record the Flutter + NativeAOT FFI choice in an ADR that supersedes ADR 0007 §2.
- Consider running roadmap step 2–4 (scan, Cookbook/Market, Planning API) after S03's decimals task and before H1/H2 + S04, which wait for the Flutter timing.
- Cleanup pass: close the `cooquoi-realm.json:76` check before any non-dev deployment.
