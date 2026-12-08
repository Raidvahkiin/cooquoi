# E02.S06.T05 — Handlers for Foodpedia integration events

## Goal

The Foodventory context consumes the Foodpedia integration events from E02.S01.T04:
- `ConversionDefinedEvent` re-normalizes every household's IngredientStock aggregate for that ingredient (FV6).
- `IngredientExpiryKindChangedEvent` updates the copied kind (dates untouched).
- `IngredientRetiredEvent` flags the items (FV3).

## Read only

- [Foodventory use cases](../../../contexts/foodventory/use-cases.md) "Events consumed"
- `dotnet/AGENTS.md` "Hard rules" (handler naming), "Domain" (R2, R3), "Audit and actors"
- `dotnet/src/Cooquoi.Context.Foodpedia/PublicApi/Events/`
- `dotnet/src/Cooquoi.Context.Foodventory/Integration/HouseholdCreatedHandler.cs`
- `dotnet/tests/Cooquoi.Context.Foodventory.Tests/Integration/HouseholdCreatedHandlerTests.cs` (tracked-session test)
- Open question E02-OQ9 ([epic](../epic.md#open-questions))

## Reference

- One `…Handler` per event in `Integration/`, copying `HouseholdCreatedHandler`. Load every IngredientStock aggregate with that `ingredient_id` (all households; a system actor) and fresh facts from `FoodpediaFactsProvider`, then make one domain call per aggregate: `ApplyFoodpediaConversions` / `ChangeFoodpediaExpiryKind` / `MarkIngredientRetired`. Wolverine saves once.
- R3: the handler only maps the event's fields to that one domain call; no business logic, no branching on state. R2: re-normalization and level changes happen inside the aggregate.
- Idempotent by state: applying the same facts twice changes nothing and raises nothing.
- No handlers for `BaseUnitChanged`, `ConversionRemoved` or `IngredientRestored` (E02-OQ9: the Foodpedia events do not exist yet).

## Skills

`dotnet-feature` (event reactions), `dotnet-test`

## Model

sonnet

## Out of scope

`MealCooked`, `ReceiptScanned`; new Foodpedia events

## Subtasks

- [x] T05.1 `FoodpediaConversionDefinedHandler` + test (curator defines `piece` on onion: an unnormalized `piece` item gets normalized)
- [x] T05.2 `FoodpediaExpiryKindChangedHandler` + test (estimated → printed: proposed date kept, `expiryMissing` logic follows)
- [x] T05.3 `FoodpediaIngredientRetiredHandler` + test (flag set; restock now 422)
- [x] T05.4 Redelivery of each event changes nothing

## Done when

`dotnet test --solution dotnet/Cooquoi.slnx -v q --no-progress` is green and `dotnet build dotnet/Cooquoi.slnx -v q` has 0 warnings.

Then: tick the subtasks, write the report (≤5 lines), set the status, commit (`feat(foodventory): react to Foodpedia ingredient changes (E02.S06.T05)`), stop.

Status: done

Report:
Added three `Integration/Foodpedia…Handler`s (conversion defined, expiry kind changed, ingredient retired): each loads the IngredientStock aggregates of the ingredient (all households) and makes one domain call per aggregate; the conversion one reads facts once via `FoodpediaFactsProvider.GetAsync` for all entered units.
Conversion handler needs `[Transactional(typeof(FoodventoryDbContext))]`: the facts provider also reaches the Foodpedia DbContext, so Wolverine cannot pick one and the host failed to start.
Tests (`FoodpediaIngredientHandlersTests`, fresh Foodpedia ingredient per test): normalizes `pack` items, kind copied, flag set and restock 422; redelivery leaves the version unchanged. Solution 403 tests green, build 0 warnings, format clean.
