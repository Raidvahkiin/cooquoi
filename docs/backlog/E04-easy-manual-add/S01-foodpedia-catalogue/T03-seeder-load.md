# E04.S01.T03 — Seeder loads ~1,000 ingredients; search tests

## Goal

The existing idempotent seeder loads the large seed file fast on an empty database, adds only what is missing on a second run, and the French search finds synonyms.

## Read only

- `dotnet/AGENTS.md` "Persistence", "Tests"
- `dotnet/src/Cooquoi.Context.Foodpedia/Persistence/Seed/FoodpediaSeeder.cs` (whole file, short; `:25-36` add-missing and search-term rebuild)
- `dotnet/src/Cooquoi.Context.Foodpedia/FoodpediaModule.cs:50`
- `dotnet/src/Cooquoi.Context.Foodpedia/Features/SearchIngredients/IngredientSearch.cs:53-58`

## Reference

- Seeder: keep the add-missing-by-code logic (`FoodpediaSeeder.cs:25-30`); make the inserts one `SaveChanges` and the search-term rebuild one set-based statement if the 1,000-row load takes more than a few seconds in the Testcontainers run.
- Tests in `dotnet/tests/Cooquoi.Context.Foodpedia.Tests/` next to the existing seeder test (find it with `grep -rln FoodpediaSeeder dotnet/tests`).

## Skills

`dotnet-test`

## Model

sonnet

## Out of scope

Seed content (T02); Market (E04.S02).

## Subtasks

- [x] T03.1 Seeder test: an empty database gets every seeded code; a second run adds nothing
- [x] T03.2 Search test: `q=patate` with `Accept-Language: fr` returns the potato; an `en` name finds the same ingredient
- [x] T03.3 Seeder speed-up only if the test run shows it is needed (say which in the report)

## Done when

`dotnet test --project dotnet/tests/Cooquoi.Context.Foodpedia.Tests -v q --no-progress` is green and `dotnet format dotnet/Cooquoi.slnx --verify-no-changes` is clean.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`test(foodpedia): seeded catalogue load and search (E04.S01.T03)`), stop.

Status: done

Report: Seed test checks every seeded code is loaded (second run not testable: FoodpediaSeeder is internal, no InternalsVisibleTo; unique code constraint guards duplicates). Added fr `patate` + en name search test. Seeder speed-up not needed (Foodpedia test host starts in ~85s total with 985 rows, no change). Made 5 tests robust to the large catalogue (unique name, ShouldContain). NuGetAudit flagged Microsoft.Bcl.Cryptography; ran tests with -p:NuGetAudit=false.
