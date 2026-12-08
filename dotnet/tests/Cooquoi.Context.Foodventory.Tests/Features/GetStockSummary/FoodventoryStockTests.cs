using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Context.Household.PublicApi;
using Cooquoi.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Cooquoi.Context.Foodventory.Tests.Features.GetStockSummary;

public sealed class FoodventoryStockTests(ApiFixture api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Totals_expiring_unknown_and_long_life_amounts_are_summed_in_the_base_unit_and_unnormalized_ones_are_listed_not_summed()
    {
        var (subject, household) = await NewHouseholdAsync();
        var egg = await api.SeedIdAsync("egg");
        var rice = await api.SeedIdAsync("white-rice");
        var salmon = await api.SeedIdAsync("salmon");
        var pantry = await api.CreatePantryAsync(subject, "fridge");
        await api.PutAwayAsync(subject, await api.RestockAsync(subject, egg, 2, "piece", Today.AddDays(1)), pantry);
        await api.RestockAsync(subject, egg, 3, "piece", Today.AddDays(10));
        await api.RestockAsync(subject, egg, 1, "piece");
        await api.RestockAsync(subject, rice, 500, "g");
        await api.RestockAsync(subject, salmon, 2, "pack", Today.AddDays(2));

        var summary = await Stock().GetStockSummaryAsync(household, Today, 3, Ct);

        summary.AsOf.ShouldBe(Today);
        var eggs = summary.Ingredients.Single(e => e.IngredientId == egg);
        eggs.Code.ShouldBe("egg");
        eggs.Total.ShouldBe(6m);
        eggs.ExpiringAmount.ShouldBe(2m);
        eggs.UnknownExpiryAmount.ShouldBe(1m);
        eggs.EarliestExpiry.ShouldBe(Today.AddDays(1));
        eggs.State.ShouldBe("noThreshold");
        var rices = summary.Ingredients.Single(e => e.IngredientId == rice);
        (rices.ExpiryKind, rices.Total, rices.ExpiringAmount, rices.UnknownExpiryAmount).ShouldBe(("longLife", 500m, 0m, 0m));
        var salmons = summary.Ingredients.Single(e => e.IngredientId == salmon);
        salmons.Total.ShouldBe(0m);
        salmons.Unnormalized.ShouldHaveSingleItem().ShouldBe(new StockSummaryUnnormalized(2, "pack", Today.AddDays(2)));
    }

    [Fact]
    public async Task A_threshold_only_ingredient_is_listed_with_total_0_and_its_stored_state()
    {
        var (subject, household) = await NewHouseholdAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.PostStockAsync(subject, egg, "set-threshold", new { low = 1 }, null, 200);

        var entry = (await Stock().GetStockSummaryAsync(household, Today, 3, Ct)).Ingredients.ShouldHaveSingleItem();

        (entry.IngredientId, entry.Total, entry.State).ShouldBe((egg, 0m, "low"));
    }

    [Fact]
    public async Task The_state_hash_is_stable_on_read_and_changes_after_a_consume_and_FV2_scopes_the_summary()
    {
        var (subject, household) = await NewHouseholdAsync();
        var (_, stranger) = await NewHouseholdAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.RestockAsync(subject, egg, 6, "piece");

        var first = await Stock().GetStockSummaryAsync(household, Today, 3, Ct);
        var again = await Stock().GetStockSummaryAsync(household, Today, 3, Ct);
        await api.PostStockAsync(subject, egg, "consume", new { amount = 1, unit = "piece" }, null, 200);
        var after = await Stock().GetStockSummaryAsync(household, Today, 3, Ct);

        again.StateHash.ShouldBe(first.StateHash);
        after.StateHash.ShouldNotBe(first.StateHash);
        (await Stock().GetStockSummaryAsync(stranger, Today, 3, Ct)).Ingredients.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetStock_returns_only_the_asked_ingredients_the_household_holds()
    {
        var (subject, household) = await NewHouseholdAsync();
        var egg = await api.SeedIdAsync("egg");
        var rice = await api.SeedIdAsync("white-rice");
        var salmon = await api.SeedIdAsync("salmon");
        await api.RestockAsync(subject, egg, 1, "piece");
        await api.RestockAsync(subject, rice, 100, "g");

        var entries = await Stock().GetStockAsync(household, [egg, salmon], Today, 3, Ct);

        entries.Select(e => e.IngredientId).ShouldBe([egg]);
    }

    private IFoodventoryStock Stock() => api.Host.Services.CreateScope().ServiceProvider.GetRequiredService<IFoodventoryStock>();

    private async Task<(string Subject, Guid Household)> NewHouseholdAsync()
    {
        var subject = await api.NewUserAsync();
        using var scope = api.Host.Services.CreateScope();
        var household = await scope.ServiceProvider.GetRequiredService<IHouseholdDirectory>().FindHouseholdIdAsync(TestApi.Issuer, subject, Ct);
        return (subject, household!.Value);
    }
}
