# Direction checks

Newest first. Written by `.agents/prompts/direction-check.md` at each epic close and every 3rd story. Verdict `keep going | adjust | stop`; `stop` halts autopilot until the user decides.

## 2026-12-18 — after E04.S06 (E04 close; S03, S04, S06 reviewed)

**Verdict: adjust**

Findings:
1. **In line.** E04 delivers roadmap step 2 as ADR 0025 says: Market resolves a typed list (alias → products → Foodpedia), C2 saves the products, and C1 restocks the Foodventory context synchronously (`source = market`, FV14 ids, the key commits with the Market save). Client ids and R1/R3 hold (ADR 0024 §7–§8). The 2026-12-17 actions landed: Foodpedia calls go through `Integration/`, aliases are learned once per normalized text, and one task owns the error codes. Nothing built makes the phone work (ADR 0023/0024) harder. Market.Domain is portable, and the resolver's normalizer sits in the domain.
2. **Dead end: product `version` is missing from Q1/Q2** (S06 criterion 3, report decision 2). The add screen cannot send If-Match. Editing a known product's pack size therefore creates a *new* household Product aggregate, and C2 then learns an alias to it. This produces the noisy catalogue OQ7 warned about, and it grows with every add. It also breaks ADR 0024's replay model: a phone edit without a version cannot be checked. The fix is small (add `version` to the resolve and search candidates, then send If-Match from the review rows). It gets dearer once roadmap step 3 adds prices to the same Product aggregate.
3. **Doc drift: the idempotency exemption.** `/v1/products:resolve` is exempt through `OperationContract.ReadWithBody` + `IdempotencyExempt`. `dotnet/AGENTS.md` (line ~92) still says every authenticated `POST` needs a key, so the next agent will either add a key or copy the rule wrongly. This check did not edit it: the line is agent instructions, outside `docs/`, and a worker was already blocked from editing it. It needs one line, approved by the user.
4. **Growing debt.** There are 6 `todo`/behaviour-change items with no story: findings #2 (split loses expiry) and #6, the flaky retired-ingredient test, the realm check, the catalogue `family:` groups and the AI-translation review. E04 added 5 more, mostly `waits for`. Also unchanged since 2026-12-08: "decimals as strings" is still parked in deferred E03.S03. Roadmap step 3 adds Market prices and Cookbook quantities, so that contract-wide change gets dearer with every new decimal field.
5. **Webapp patterns.** Two action shapes coexist (`defineAction` versus `resolve-line.action.ts`). Q5 is read through a Server Action. The resolve GET form puts the shopping list in the URL (`/stock/add?q=…`), where logs and history keep it, and silently caps lists at 50 lines. None blocks anything. The URL one is a mild privacy point worth a decision.
6. **Waste.** None found. S07 stays blocked on OQ2. Nothing before it needs AI, and the resolver plus alias learning cover the journey without it.
7. **Risk on the next 3 stories.** No next epic exists: `docs/backlog/README.md` lists none after E04, and roadmap step 3 (Cookbook and Market: recipes with quantities, vendor prices) is unplanned. Autopilot therefore has nothing runnable after the epic close, so the next step is a `backlog-plan` session. Other risks: (a) the manual checks in `autopilot-report.md` (no browser run yet), so the flow may have UI gaps that the tests miss; (b) the Market migrations are stacked (`InitialMarket` + 2), still waiting for a local DB reset; (c) the fr/vi strings have not been reviewed.

Actions (no `todo` brief to edit: E04 has none left, S07 is `blocked` and untouched):
- For the epic-close pass: carry the product `version` fix (finding 2) as a named open item in the E04 summary, not as "done". Set E04 in `docs/backlog/README.md` to done with S07 blocked.
- For whoever plans roadmap step 3 (`backlog-plan`): make the **first** story "Market Q1/Q2 return the product `version`; the add screen edits with If-Match" (contract → backend → `api-client-sync`). Put "decimals as strings" before any price or recipe-quantity field. Fold in the debt row for `resolve-line.action.ts`, since that story touches the survey anyway.
- Decisions to check (user): (1) add to `dotnet/AGENTS.md` idempotency: "read-only POST actions (`:resolve`) use `OperationContract.ReadWithBody` and need no key"; (2) whether the resolve stays a GET with the list in the URL, or becomes a POST form; (3) approve the local Postgres reset to fold the Market migrations; (4) a native-speaker pass on the fr/vi strings; (5) run the manual checks in `autopilot-report.md`.

## 2026-12-17 — after E04.S03 (S05, S02, S03 done)

**Verdict: adjust**

Findings:
1. **In line.** Market C2/Q2/Q3 and C1/Q4 follow ADR 0025 (synchronous `RestockAsync`, `source = market`, FV14 derived ids, replay-safe) and ADR 0024 §7–§8 (client ids, R1). S05 closed debt #1 and #4 before the webapp flow needs them. The 2026-12-08 dead end (reaction-created ids) is still parked with the phone work; nothing built since makes it worse.
2. **Building blocks, not drift.** Cross-context consistency needed `IdempotencyCommitDeferral` and `MultipleHandlerBehavior.Separated`. Both are generic and sit in the platform. But every later handler now runs in its own transaction, and every sync cross-context command depends on the deferral. S04.T03 (alias learning in C1) is the first to rely on that ordering. The phone (ADR 0024 §2) will need the same rule: the key commits with the caller's save.
3. **Architecture rule cost.** "Only `Integration/` reaches another context" put the C1 response in `Integration/` (debt, wontfix). That is acceptable once. S04.T04 and T05 call Foodpedia (ingredient search, names, categories), and their briefs pointed at `FoodpediaCatalog` from `Features/`, which the architecture test rejects. That was a dead end in the briefs, not in the code.
4. **Growing debt.** The open items are the catalogue groups (`family:` tags, whole animal + cuts), the AI-filled translation review, findings #2 and #6, the flaky retired-ingredient test and the realm check. Ingredient composition (egg → yolk + white, leftovers) is an idea for recipe consumption and needs an ADR, not E04. The groups change ingredient names, not product or alias ids, so S04 does not have to wait for them. Q5 `sameCategory` is the coarse signal until `family:` exists, at which point `sameFamily` is the cheap upgrade.
5. **Waste.** None found in S04/S06: each Q/C serves the magic-input journey. S07 stays blocked on OQ2, and nothing before it needs AI.
6. **Risk on the next 3 stories (S01 close, S04, S06).** (a) Parallel workers collided on error codes and translations between contract and domain tasks. S04.T01/T02 and S06.T05–T07 were marked parallel-safe. (b) C1 with two lines that normalize to the same text ("Danette x4", "danette") would hit the alias unique index and fail the whole add. (c) S04.T04 tests on Foodpedia search depend on the seed that S01.T03 replaces (5 Foodpedia tests broke on the last seed change). (d) The epic table in `docs/backlog/README.md` still says E04 `todo`.

Actions (edits to `todo` briefs):
- S04 `story.md`: T01 alone owns error codes and translations, and T02–T05 add none. All Foodpedia calls go through `Integration/` (extend `FoodpediaIngredientFacts`). T04 now depends on E04.S01.T03.
- S04 T03: learn once per normalized text in a request (last line wins), plus a test. Alias rows commit with the Market save under the deferred Idempotency-Key, after the restock.
- S04 T04: Foodpedia through `Integration/`. Run after S01.T03. Tests assert on named ingredients, not the catalogue's top N.
- S04 T05: category lookup through `Integration/`; no new error code there.
- S06 `story.md`: T07 is no longer parallel-safe, because every task edits `messages/{en,fr,vi}.json`.
- Not edited (for the epic-close pass): set E04 to `doing` in `docs/backlog/README.md`. When `family:` tags land, add `sameFamily` to Q5.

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
