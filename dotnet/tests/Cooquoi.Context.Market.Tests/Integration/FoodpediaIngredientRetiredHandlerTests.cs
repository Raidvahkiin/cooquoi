using Cooquoi.Context.Foodpedia.PublicApi.Events;
using Cooquoi.Context.Market.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Market.Tests.Integration;

public sealed class FoodpediaIngredientRetiredHandlerTests(ApiFixture api)
{
    [Fact]
    public async Task R3_a_retired_ingredient_flags_its_products_and_leaves_the_others()
    {
        var retired = Guid.NewGuid();
        var linked = await api.SaveAsync(SampleProducts.Milk(retired));
        var other = await api.SaveAsync(SampleProducts.Milk(Guid.NewGuid()));

        await api.PublishTracked(new IngredientRetiredEvent(retired));

        await using var db = api.CreateDbContext();
        var flags = await db.Products.AsNoTracking()
            .Where(product => product.Id == linked.Id || product.Id == other.Id)
            .ToDictionaryAsync(product => product.Id, product => product.IngredientRetired, TestContext.Current.CancellationToken);
        flags[linked.Id].ShouldBeTrue();
        flags[other.Id].ShouldBeFalse();
    }
}
