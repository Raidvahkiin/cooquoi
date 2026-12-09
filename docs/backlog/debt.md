# Debt ledger

Written by the cleanup pass after each story (`.agents/prompts/cleanup-pass.md`), read by the next one. Size `quick` = the cleanup pass fixes it; `story` = needs planning. Paths are under `dotnet/src/` unless they start with `docs/`.

| Where | What | Size | Status |
|---|---|---|---|
| `Cooquoi.Context.Household/Persistence/Configurations/HouseholdConfiguration.cs:24`, `Cooquoi.Platform/Persistence/PlatformDbContext.cs:24` | `HasMaxLength(20)` literal; use `ColumnLengths.Code` (`Cooquoi.Platform/Persistence/ColumnLengths.cs:6`) | quick | done |
| `Cooquoi.Context.Foodventory/Persistence/Projections/StockItemViews.cs:53` | `shortcut:` for the unusual-date hint lacks a trigger; append "upgrade when open question Q8 (`expiryUnusual`) is decided" | quick | done |
| `docs/architecture/adr/0023-domain-only-assemblies.md`, `docs/architecture/adr/0024-offline-server-authority.md`, `docs/backlog/E03-portable-domain/epic.md`, `.../S01-domain-assemblies/story.md`, `.../S01-domain-assemblies/T01-adr-and-rules.md`, `.../S02-offline-commands/T01-adr-and-rules.md` | Link to `docs/architecture/spike-flutter-native-domain.md`, which is not on `main`; delete the link (keep the sentence) | quick | done |
| `dotnet/tests/Cooquoi.Context.Foodventory.Tests` (stock queries tests) | No test for the fallback when Foodpedia no longer knows an ingredient (E02.S07 review item 8): the query still returns the stock with the fallback name | quick | done |
| `docs/backlog/E0*/epic.md` "Open questions" tables, and citers found by `grep -rnE '\bQ[0-9]+\b' docs/backlog dotnet/src` | Epic open questions `Q1…` clash with query ids `Q1–Q6`; rename to `OQ1…`, cite from elsewhere as `E02-OQ1`. Leave query ids from `use-cases.md` alone | quick | done |
| `Cooquoi.Context.Foodventory/Persistence/Lookups/PantryNameLookup.cs:15` (C# `ToLowerInvariant`) vs `Persistence/Configurations/PantryConfiguration.cs:27` (SQL `unaccent(lower(name))`) | The lookup key is normalised twice in two languages; check both agree (accents) and make the lookup use the computed column only (checked: FV1 accent test passes; C# lowering kept, no behaviour change needed) | quick | done |
| `Cooquoi.Context.Foodventory/Features/ListExpiringStockItems/ListExpiringStockItemsEndpoint.cs:35` | "Today" is the UTC day, not the household's | story | waits for household time zones |
| `Cooquoi.Context.Foodventory/Features/GetStockSummary/GetStockSummary.cs:9` | `[Range]` duplicates the validator 0-60 rule but OpenAPI generation needs it (drift fails without); keep | quick | wontfix |
| `aspire/keycloak/realms/cooquoi-realm.json:76` | `enabled` is a quoted placeholder string: verify the client is disabled without `COOQUOI_DEV_CLI_ENABLED` (needs Aspire) | quick | todo |
| `docs/backlog/E02-foodventory-api/findings.md` #1 | Default pantries appear after sign-in (`HouseholdCreated` event), not with it: `GET /v1/pantries` right after the first `me:sign-in` is empty | story | done (E04.S05.T01, 7c55e54, 5423208) |
| `docs/backlog/E02-foodventory-api/findings.md` #2 | A split-off stock item loses its proposed expiry date (`MoveItem` split path) | story | behaviour change |
| `docs/backlog/E02-foodventory-api/findings.md` #4 | Malformed JSON body returns 400 `httpstatuses.com/400` without an error `code`; map to a catalogued validation error | story | done (E04.S05.T02, 06bd71c, 691cc67) |
| `docs/backlog/E02-foodventory-api/findings.md` #6 | Wolverine `RejectUnparseableQueryValues` is false: a bad `?page=abc` binds the default; set it to true (changes responses) | story | behaviour change |
| `dotnet/AGENTS.md` | Says API `:5281`; under Aspire it is `https://localhost:7281` (findings #7) | quick | done |
| `Cooquoi.Platform/Validation/MalformedJsonMiddleware.cs:12` | `shortcut:` buffers the response of JSON-bodied requests; upgrade if such an endpoint streams a large response | story | waits for a streaming endpoint |
