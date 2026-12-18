# E04 autopilot report

## 2026-12-18 — paused at the 5-hour cap (89%)

### Done

Local commits since `origin/main` (c48f406), nothing pushed:

| Story / task | Commit | What |
|---|---|---|
| S04.T03 | a4023b2 | ProductAlias table (`AddProductAliases` migration, added, nothing squashed), `AliasLearner` used by C1 and C2 |
| S04.T04 | 4634a55 | Q1 `POST /v1/products:resolve`, `IdempotencyExempt` metadata |
| S04 review | 8cad157 | Two missing tests: the 50-line cap and the 401 |
| S04 close / cleanup | ed336ba, 2d536f4 | `ProductResolver` split; 3 debt lines |
| S06.T01–T08 | c3935b6, 06d3cb1, 9fe3ded, 61b1d35, afa55f8, 174f302, df8199a, f105642 | Webapp `/stock/add` (magic input, questions survey, review + C2, add to stock + C1, similar products, add again, direct add), `/stock/to-put-away`, nav count |
| S06 review | e3d3b5d | Add-again edits kept across taps, `UNITS` moved to `shared/units`, tests for to-put-away, `StockResult` links and the nav count |
| backlog docs | 8b9f897, 24c02e4, c8d4873 + this commit | Statuses |

Checks: .NET 597/597 tests pass (after S04), drift `none` (rerun without cache), `pnpm nx run-many -t lint typecheck test biome-check knip build` passes after e3d3b5d.

### Decisions to check

1. **The `dotnet/AGENTS.md` idempotency rule was not updated.** Auto mode blocked a worker brief that edited `AGENTS.md`. The exemption lives in `dotnet/src/Cooquoi.Platform/Idempotency/IdempotencyExempt.cs` and `OperationContract.ReadWithBody` (`dotnet/src/Cooquoi.Platform/OpenApi/OperationContract.cs`). Add one line to the AGENTS.md rule: "read-only POST actions (`:resolve`) use `ReadWithBody` and need no key".
2. **Editing a known product's pack size creates a new product** (S06.T03, `ts/apps/cooquoi-webapp/src/features/market/components/review/`). Q1/Q2 return no product `version`, so the webapp cannot send If-Match. S06 acceptance criterion 3 ("a stale version shows on the row") is left open. The fix would be a contract change adding `version` to the resolve/search candidates.
3. The `product_aliases` unique index `(scope_household_id, normalized_text) NULLS NOT DISTINCT` is raw SQL in the migration, because EF cannot index a complex-property column (`.../Persistence/Migrations/20261217231825_AddProductAliases.cs`).
4. Alias learning: one alias per normalized text per request, last line wins, and empty normalized text is skipped (`dotnet/src/Cooquoi.Context.Market/Features/AliasLearner.cs`). C1 sends `text` only for known products, since C2 already learned new ones (S06.T04).
5. Resolver scoring: Foodpedia ingredient hits score 0.8 − 0.1 × rank, because the catalogue gives no score. An `ingredientId` hint narrows to that ingredient. An unknown hint returns 404 and a retired one 422 (`.../Features/ResolveProducts/ProductResolver.cs`).
6. The webapp resolve is a GET form (`/stock/add?q=…`), rendered on the server like the Foodpedia search. Long lists make long URLs. Lines are silently capped at 50.
7. The Server Action pattern `shared/actions` (`defineAction`, `ActionResult`) was introduced in S06.T03. `features/market/actions/resolve-line.action.ts` still returns its own shape. Q5 is read through a Server Action because a client strip loads it after the save.
8. Direct add is a section under the add screen, not a tab. Its ingredient search is its own action in `features/foodventory`, because biome forbids cross-feature imports.
9. The fr/vi strings for S06 were written by the workers and have not been reviewed by a native speaker.

### Must check manually (tests cannot prove these)

Run `aspire run` and sign in, then on `/stock/add`:
- Type "lait entier 1L, Danette x4, 3 tomates": three lines resolve; the survey asks ingredient, then pack size, then quantity; back and skip work.
- Pick a non-default ingredient in the survey: the re-resolve server action returns sensible pack size choices (not covered by MSW).
- In the review: edit rows, use the "to fix" typeahead (real Q2 and ingredient search), and check how C2 errors show (`packSizeNeedsIngredient`).
- With "Add to stock" on, save: the stock result shows; `notStocked` reasons read well in fr and vi; with it off, the flow stops after the save. If C1 fails after C2 succeeded, the retry calls C1 only.
- The similar products strip after a save (needs some history), and a tap starts a new round.
- Add again: tap two products with an edit in between; the edit and any removal survive.
- Direct add with an expiry date and a unit with no conversion (warning banner).
- The "To put away (N)" nav count after an add (it is server-rendered, so it may need a navigation to refresh), the paging on `/stock/to-put-away`, and the links to it.
- The same text a second time resolves as an exact alias (C1/C2 learning), and "1664 × 6" still reads 1664 as the count (known edge case).

### Debt added

`docs/backlog/debt.md`: the Q5 query logic sits in `SimilarProductsEndpoint` (layering blocks a lookup); the resolver's per-line searches run sequentially (`shortcut:`); the accent table in `TextNormalizer` (`shortcut:`). Also: `resolve-line.action.ts` is not on `defineAction`, and Q1/Q2 have no product `version` (decision 2).

### Next

After the 5-hour reset: the S06 cleanup pass, then the direction check (`opus`), then the epic close (statuses, summary). S07 stays blocked on OQ2. Then ask about the push.

## 2026-12-18 (after the 5-hour reset) — E04 closed

### Done

| Step | Commit | What |
|---|---|---|
| S06 cleanup | e1f1139 | No code change needed (i18n complete, size limits met); 2 debt lines |
| Direction check | 34047c5 | Verdict **adjust**: E04 matches ADR 0024/0025; open items listed below |
| Epic close | this commit | S06 done, E04 done in `docs/backlog/README.md`, S07 still blocked (OQ2) |

All local, nothing pushed. Checks after e1f1139: `pnpm nx run-many -t lint typecheck test biome-check knip build drift --skip-nx-cache` passes; .NET unchanged since 597/597.

### Decisions to check

Same as the first section, plus from the direction check ([direction.md](../direction.md), top entry):
1. **Dead end:** Q1/Q2 have no product `version`, so editing a known product's pack size creates a new product and learns an alias to it, the noisy catalogue OQ7 warned about. The direction check proposes that the next plan start with a story adding `version` to Q1/Q2 with If-Match on edits (`docs/backlog/debt.md`).
2. **For you:** add the idempotency exemption line to `dotnet/AGENTS.md`. Auto mode blocks agents from editing it.
3. **For you:** decide whether the resolve form may keep the typed list in the URL (`/stock/add?q=…`, so it lands in history and logs) or should move to a POST.
4. Roadmap step 3 has no epic yet: a `backlog-plan` session is needed before any new autopilot run. "Decimals as strings" should come before any price field.

### Must check manually

Unchanged from the first section (browser run of `/stock/add`, `/stock/to-put-away`, fr/vi strings). Also still pending: the local Postgres reset that would fold the Market migrations (`debt.md`, not approved).

### Debt added

`debt.md`: `resolve-line.action.ts` not on `defineAction` (quick); Q1/Q2 product `version` (story).

### Next

Your calls: push the local commits since c48f406 (`git log --oneline c48f406..HEAD`), OQ2 for S07, and planning the next epic.
