# Debt ledger

Written by the cleanup pass after each story (`.agents/prompts/cleanup-pass.md`), read by the next one. Size `quick` = the cleanup pass fixes it; `story` = needs planning.

| Where | What | Size | Status |
|---|---|---|---|
| `HouseholdConfiguration.cs:24`, `PlatformDbContext.cs:24` | `HasMaxLength(20)` literals instead of the shared column-length constant | quick | todo |
| `StockItemViews.cs:53` | `shortcut:` for the unusual-date hint has no upgrade trigger | quick | todo |
| ADR 0023, E03 epic, E03.S01 story and T01 | Link to `docs/architecture/spike-flutter-native-domain.md`, which is not on `main`; remove the links or bring only the doc | quick | todo |
| Foodventory stock queries tests | No test for the fallback when Foodpedia no longer knows an ingredient (E02.S07 review item 8) | quick | todo |
| `docs/backlog/E0*/epic.md` and the files citing them | Epic open questions `Q1…` clash with query ids; rename to `OQ1…` and cite as `E02-OQ1` | quick | todo |
| `ListExpiringStockItemsEndpoint.cs:35` | "Today" is the UTC day, not the household's | story | waits for household time zones |
| Pantry name matching | Lowercased in C# (`ToLowerInvariant`) and SQL (`lower()`); keep the two in step | quick | todo |
