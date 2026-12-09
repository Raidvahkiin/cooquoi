using Cooquoi.Context.Foodpedia.PublicApi;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Cooquoi.Context.Market.Tests.Integration;

public sealed class FoodpediaIngredientFactsTests(ApiFixture api)
{
    [Fact]
    public async Task MK3_a_seeded_ingredient_knows_its_base_unit_and_its_conversions_only()
    {
        using var scope = api.Host.Services.CreateScope();
        var cancellationToken = TestContext.Current.CancellationToken;
        var egg = (await scope.ServiceProvider.GetRequiredService<IFoodpediaCatalog>().SearchIngredientIdsAsync("Egg", Locale.English, 1, cancellationToken))[0];

        var facts = (await scope.ServiceProvider.GetRequiredService<FoodpediaIngredientFacts>().FindAsync(egg, cancellationToken)).ShouldNotBeNull();

        facts.IsRetired.ShouldBeFalse();
        facts.KnownUnits.ShouldContain(Unit.Piece);
        facts.KnownUnits.ShouldContain(Unit.Gram);
        facts.KnownUnits.ShouldNotContain(Unit.Millilitre);
    }

    [Fact]
    public async Task An_unknown_ingredient_has_no_facts()
    {
        using var scope = api.Host.Services.CreateScope();

        var facts = await scope.ServiceProvider.GetRequiredService<FoodpediaIngredientFacts>().FindAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        facts.ShouldBeNull();
    }
}
