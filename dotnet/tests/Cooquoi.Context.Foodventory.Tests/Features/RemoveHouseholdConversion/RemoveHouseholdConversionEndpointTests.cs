using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Foodventory.Tests.Features.RemoveHouseholdConversion;

public sealed class RemoveHouseholdConversionEndpointTests(ApiFixture api)
{
    private static readonly object Pack = new { unit = "pack", unitAmount = 1, baseAmount = 500 };

    [Fact]
    public async Task Defining_a_conversion_normalizes_the_item_and_removing_it_falls_back()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        (await api.RestockAsync(subject, salmon, 2, "pack")).Normalized.ShouldBeNull();

        var defined = (await (await api.PostStockAsync(subject, salmon, "define-conversion", Pack, "\"0\"", 200)).ReadAsJsonAsync<StockState>())!;
        defined.StockVersion.ShouldBe(1);
        defined.Items.ShouldHaveSingleItem().Normalized.ShouldBe(new QuantityView(1000m, "g"));

        var removed = (await (await api.PostStockAsync(subject, salmon, "remove-conversion", new { unit = "pack" }, "\"1\"", 200)).ReadAsJsonAsync<StockState>())!;
        removed.Items.ShouldHaveSingleItem().Normalized.ShouldBeNull();
    }

    [Fact]
    public async Task The_first_write_creates_the_stock_and_removing_an_absent_conversion_is_a_no_op()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");

        var result = await api.PostStockAsync(subject, salmon, "remove-conversion", new { unit = "pack" }, null, 200);

        (await result.ReadAsJsonAsync<StockState>())!.StockVersion.ShouldBe(0);
        await (await api.PostStockAsync(subject, salmon, "define-conversion", Pack, null, 428)).ShouldBeProblemAsync(428, "common.ifMatchRequired");
    }
}
