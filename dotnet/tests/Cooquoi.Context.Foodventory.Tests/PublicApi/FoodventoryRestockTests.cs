using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Context.Household.PublicApi;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cooquoi.Context.Foodventory.Tests.PublicApi;

public sealed class FoodventoryRestockTests(ApiFixture api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Lines_become_market_items_with_no_pantry_and_ids_derived_from_the_source_and_a_replay_adds_nothing()
    {
        var household = await NewHouseholdAsync();
        var egg = await api.SeedIdAsync("egg");
        var salmon = await api.SeedIdAsync("salmon");
        var sourceRef = Guid.NewGuid();
        RestockLine[] lines = [new(egg, 6, "piece"), new(salmon, 2, "pack", Today.AddDays(2))];

        var states = await Stock().RestockAsync(household, Today, lines, "market", sourceRef, Ct);
        await Stock().RestockAsync(household, Today, lines, "market", sourceRef, Ct);

        var items = states.SelectMany(state => state.Items).ToList();
        items.Count.ShouldBe(2);
        items.ShouldAllBe(item => item.PantryId == null);
        items.Select(item => item.Id).ShouldBe([StockItemId.FromSource(sourceRef, 0).Value, StockItemId.FromSource(sourceRef, 1).Value], ignoreOrder: true);
        using var scope = api.Host.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<FoodventoryDbContext>().IngredientStocks
            .AsNoTracking().Where(stock => stock.HouseholdId == household).SelectMany(stock => stock.Items).ToListAsync(Ct);
        stored.Count.ShouldBe(2);
        stored.ShouldAllBe(item => item.Source == StockSourceType.Market);
    }

    [Fact]
    public async Task A_unit_with_no_conversion_is_stored_unnormalized()
    {
        var household = await NewHouseholdAsync();
        var salmon = await api.SeedIdAsync("salmon");

        var state = (await Stock().RestockAsync(household, Today, [new(salmon, 2, "pack")], "market", Guid.NewGuid(), Ct)).Single();

        state.Items.Single().Normalized.ShouldBeNull();
    }

    [Fact]
    public async Task An_unknown_ingredient_throws_and_saves_nothing()
    {
        var household = await NewHouseholdAsync();
        var egg = await api.SeedIdAsync("egg");

        await Should.ThrowAsync<Exception>(() =>
            Stock().RestockAsync(household, Today, [new(egg, 1, "piece"), new(Guid.NewGuid(), 1, "piece")], "market", Guid.NewGuid(), Ct));

        using var scope = api.Host.Services.CreateScope();
        (await scope.ServiceProvider.GetRequiredService<FoodventoryDbContext>().IngredientStocks.AsNoTracking()
            .AnyAsync(stock => stock.HouseholdId == household, Ct)).ShouldBeFalse();
    }

    private IFoodventoryStock Stock() => api.Host.Services.CreateScope().ServiceProvider.GetRequiredService<IFoodventoryStock>();

    private async Task<Guid> NewHouseholdAsync()
    {
        var subject = await api.NewUserAsync();
        using var scope = api.Host.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<IHouseholdDirectory>().FindHouseholdIdAsync(TestApi.Issuer, subject, Ct))!.Value;
    }
}
