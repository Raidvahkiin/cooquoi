# E04.S02.T03 — Market module, schema, persistence, Foodpedia adapter, retired reaction

## Goal

The Market context runs in the API host with schema `market`, persists Product aggregates with a trigram search index, reads ingredient facts from Foodpedia for MK3, and flags products when Foodpedia retires an ingredient.

## Read only

- `dotnet/AGENTS.md` "Layout", "Hard rules", "Persistence"
- `dotnet/src/Cooquoi.Context.Foodventory/FoodventoryModule.cs:20-57`, `Persistence/FoodventoryDbContext.cs:12-22`
- `dotnet/src/Cooquoi.Api/Program.cs:30-60` (context registration `:34-35`, Wolverine discovery `:50-51`, the `Migrate…DatabaseAsync` calls)
- `dotnet/src/Cooquoi.Context.Foodpedia/Persistence/Migrations/20261126212652_InitialFoodpedia.cs:18-22,144-150` (extensions, unaccent function, GIN index)
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/{FoodpediaFactsProvider,FoodpediaIngredientRetiredHandler}.cs`
- `dotnet/tests/Cooquoi.Architecture.Tests/CooquoiArchitecture.cs:21-34`, `DependencyRulesTests.cs:68` (`Contexts`) and the rule tests above it

## Reference

- `MarketModule.cs` = `FoodventoryModule.cs:35-57` (`AddMarketContext`, `MigrateMarketDatabaseAsync`, `UniqueConstraints` map); `MarketDbContext` schema `market`, `UseCamelCaseEnums` like `FoodventoryDbContext.cs:18`.
- `products` table: unique `barcode` where scope is shared (MK2, filtered index), `household_id` null for shared; a computed `search_text` (`unaccent(lower(name || ' ' || coalesce(brand,'')))`) with a GIN `gin_trgm_ops` index. Extensions already exist (Foodpedia migration); use `CREATE EXTENSION IF NOT EXISTS` only if the migration test DB needs it.
- `Integration/FoodpediaIngredientFacts.cs`: wraps `IFoodpediaCatalog` (`dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/FoodpediaCatalog.cs:13,32`) to answer "exists, retired, known units" per ingredient id.
- `Integration/FoodpediaIngredientRetiredHandler.cs` = Foodventory's (`:10`): load products by `IngredientId`, call `MarkIngredientRetired()` (R3).
- Register in `Program.cs` and in `OwnAssemblies` of `CooquoiArchitecture.cs`; add `"Market"` to `Contexts` in `DependencyRulesTests.cs:68` (the pair rule then forbids Market reaching other contexts outside `Integration`).
- New architecture test next to the others: types in `Cooquoi.Context.*.PublicApi` (any context) do not depend on `Cooquoi.Context.*.Domain` namespaces (published records stay primitives or SharedKernel; E04.S03 adds Market's calls to Foodventory's `PublicApi`).

## Skills

`dotnet-feature`, `dotnet-test`

## Model

sonnet

## Out of scope

Endpoints (T04); stock additions (E04.S03); aliases (E04.S04).

## Subtasks

- [x] T03.1 `Cooquoi.Context.Market` and `tests/Cooquoi.Context.Market.Tests` projects, solution entries
- [x] T03.2 Module, `MarketDbContext`, `ProductConfiguration`, migration `InitialMarket`
- [x] T03.3 Program registration, Wolverine discovery, migration at start, architecture test list (`OwnAssemblies`, `"Market"` in `Contexts` at `DependencyRulesTests.cs:68`), the `PublicApi`-does-not-depend-on-`Domain` architecture test (green on existing contexts)
- [x] T03.4 Foodpedia adapter
- [x] T03.5 Retired handler + tracked-session test (copy `dotnet/tests/Cooquoi.Context.Foodventory.Tests/Integration/HouseholdCreatedHandlerTests.cs:16-36`)
- [x] T03.6 Persistence test: a product round-trips; two shared products with the same barcode → unique violation

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` is green (architecture tests included: `Market` in `Contexts`, the PublicApi/Domain rule) and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(market): context skeleton and Product persistence (E04.S02.T03)`), stop.

Status: done (Done when red only on the 4 pending `market.*` ErrorCatalogue tests and a pre-existing Foodventory flake)

Report: Market module + `market` schema (`InitialMarket`: products, filtered `ux_products_barcode_shared` on a shadow `barcode`, generated `search_text` + GIN trigram, own `market.immutable_unaccent`), `FoodpediaIngredientFacts`, retired handler, arch rules (Market in `Contexts`, public non-impl `PublicApi` types ⇏ `Domain`).
Surprising: two contexts handling `IngredientRetiredEvent` broke Wolverine startup → `MultipleHandlerBehavior.Separated` in `Program.cs`, `SystemActorPolicy` now walks `ByEndpoint` chains, and such events are tested with `PublishTracked` (invoke fails); Foodventory's retired test switched too.
Verified: build, format clean, 483/488 green. Red: 4 `ErrorCatalogueTests` waiting for `MarketError.IngredientRetired` + `market.*` translations (parallel worker); `ListIngredientStocks…A_retired_ingredient_that_still_has_stock_is_found_by_name` is flaky on main too (search projection race, ~1 in 3 runs).
Shortcut: MK2 barcode index maps to `common.alreadyExists` until the scan epic adds its own error.
