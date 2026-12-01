using Alba;
using Cooquoi.Context.Foodpedia.Domain.Ingredients;
using Cooquoi.Context.Foodpedia.Persistence;
using Cooquoi.Context.Foodventory.Features.CreatePantry;
using Cooquoi.Context.Foodventory.Features.PutAwayStockItems;
using Cooquoi.Context.Foodventory.Features.Restock;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cooquoi.Context.Foodventory.Tests.Features.PutAwayStockItems;

public sealed class PutAwayStockItemsEndpointTests(ApiFixture api)
{
    private async Task<Guid> SeedIdAsync(string code)
    {
        await using var scope = api.Host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FoodpediaDbContext>();
        return (await db.Ingredients.AsNoTracking().SingleAsync(i => i.Code == IngredientCode.Create(code), TestContext.Current.CancellationToken)).Id.Value;
    }

    private async Task<StockItemView> RestockAsync(string subject, string ingredient, decimal amount, string unit)
    {
        var id = await SeedIdAsync(ingredient);
        var result = await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { lines = new[] { new { ingredientId = id, amount, unit } } }).ToUrl("/v1/stock:restock");
            s.StatusCodeShouldBe(200);
        });
        return (await result.ReadAsJsonAsync<RestockResult>())!.Items.Single();
    }

    private async Task<Guid> CreatePantryAsync(string subject)
    {
        var result = await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { name = $"Pantry {Guid.NewGuid():N}", storage = "fridge" }).ToUrl("/v1/pantries");
            s.StatusCodeShouldBe(201);
        });
        return (await result.ReadAsJsonAsync<CreatedPantry>())!.Id;
    }

    private async Task<IScenarioResult> PutAwayAsync(string subject, object[] lines, int status, Guid? key = null) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey(key);
            s.Post.Json(new { lines }).ToUrl("/v1/stock-items:put-away");
            s.StatusCodeShouldBe(status);
        });

    private static object Line(Guid item, Guid pantry) => new { stockItemId = item, pantryId = pantry };

    [Fact]
    public async Task Items_of_two_ingredients_are_put_away_in_one_call()
    {
        var subject = await api.NewUserAsync();
        var pantry = await CreatePantryAsync(subject);
        var salmon = await RestockAsync(subject, "salmon", 2, "fillet");
        var egg1 = await RestockAsync(subject, "egg", 6, "piece");
        var egg2 = await RestockAsync(subject, "egg", 4, "piece");

        var result = (await (await PutAwayAsync(subject, [Line(salmon.Id, pantry), Line(egg1.Id, pantry), Line(egg2.Id, pantry)], 200))
            .ReadAsJsonAsync<PutAwayResult>())!;

        result.Stocks.Count.ShouldBe(2);
        result.Stocks.SelectMany(stock => stock.Items).Count().ShouldBe(3);
        result.Stocks.SelectMany(stock => stock.Items).ShouldAllBe(item => item.PantryId == pantry);
        result.Stocks.ShouldAllBe(stock => stock.StockVersion == 1 || stock.StockVersion == 2);
    }

    [Fact]
    public async Task A_foreign_pantry_is_a_404_and_nothing_is_moved()
    {
        var subject = await api.NewUserAsync();
        var stranger = await api.NewUserAsync();
        var pantry = await CreatePantryAsync(subject);
        var foreign = await CreatePantryAsync(stranger);
        var salmon = await RestockAsync(subject, "salmon", 2, "fillet");
        var egg = await RestockAsync(subject, "egg", 6, "piece");

        await (await PutAwayAsync(subject, [Line(salmon.Id, pantry), Line(egg.Id, foreign)], 404)).ShouldBeProblemAsync(404, "common.notFound");

        var state = (await (await PutAwayAsync(subject, [Line(salmon.Id, pantry)], 200)).ReadAsJsonAsync<PutAwayResult>())!;
        state.Stocks.Single().StockVersion.ShouldBe(1);
    }

    [Fact]
    public async Task A_duplicate_item_id_is_a_400()
    {
        var subject = await api.NewUserAsync();
        var pantry = await CreatePantryAsync(subject);
        var salmon = await RestockAsync(subject, "salmon", 2, "fillet");

        await (await PutAwayAsync(subject, [Line(salmon.Id, pantry), Line(salmon.Id, pantry)], 400)).ShouldBeProblemAsync(400, "common.validation");
    }

    [Fact]
    public async Task The_same_idempotency_key_replays_without_moving_twice()
    {
        var subject = await api.NewUserAsync();
        var pantry = await CreatePantryAsync(subject);
        var salmon = await RestockAsync(subject, "salmon", 2, "fillet");
        var key = Guid.NewGuid();

        var first = (await (await PutAwayAsync(subject, [Line(salmon.Id, pantry)], 200, key)).ReadAsJsonAsync<PutAwayResult>())!;
        var replay = (await (await PutAwayAsync(subject, [Line(salmon.Id, pantry)], 200, key)).ReadAsJsonAsync<PutAwayResult>())!;

        first.Stocks.Single().StockVersion.ShouldBe(1);
        replay.Stocks.Single().StockVersion.ShouldBe(1);
    }

    [Fact]
    public async Task An_item_of_another_household_is_a_404()
    {
        var owner = await api.NewUserAsync();
        var stranger = await api.NewUserAsync();
        var pantry = await CreatePantryAsync(stranger);
        var salmon = await RestockAsync(owner, "salmon", 2, "fillet");

        await (await PutAwayAsync(stranger, [Line(salmon.Id, pantry)], 404)).ShouldBeProblemAsync(404, "common.notFound");
    }
}
