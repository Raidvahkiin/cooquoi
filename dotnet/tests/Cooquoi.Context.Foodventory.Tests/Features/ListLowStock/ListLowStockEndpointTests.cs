using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.Tests.Support;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;

namespace Cooquoi.Context.Foodventory.Tests.Features.ListLowStock;

public sealed class ListLowStockEndpointTests(ApiFixture api)
{
    [Fact]
    public async Task Only_stocks_with_a_threshold_under_it_are_listed_and_over_ones_join_with_includeOverstock()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var rice = await api.SeedIdAsync("white-rice");
        var salmon = await api.SeedIdAsync("salmon");
        await api.RestockAsync(subject, egg, 2, "piece");
        await api.RestockAsync(subject, rice, 900, "g");
        await api.RestockAsync(subject, salmon, 1, "fillet");
        await api.PostStockAsync(subject, egg, "set-threshold", new { low = 5 }, "\"0\"", 200);
        await api.PostStockAsync(subject, rice, "set-threshold", new { low = 100, over = 500 }, "\"0\"", 200);

        var low = await api.GetJsonAsync<Paged<IngredientStockView>>(subject, "/v1/stock/low");
        var withOver = await api.GetJsonAsync<Paged<IngredientStockView>>(subject, "/v1/stock/low?includeOverstock=true");

        low.Items.Single().IngredientId.ShouldBe(egg);
        low.Items.Single().State.ShouldBe("low");
        withOver.Items.Select(s => s.IngredientId).ShouldBe([egg, rice], ignoreOrder: true);
        withOver.Items.Single(s => s.IngredientId == rice).State.ShouldBe("over");
    }

    [Fact]
    public async Task A_threshold_set_before_any_item_counts_as_low_and_FV2_scopes_it_to_the_household()
    {
        var owner = await api.NewUserAsync();
        var stranger = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.PostStockAsync(owner, egg, "set-threshold", new { low = 1 }, null, 200);

        (await api.GetJsonAsync<Paged<IngredientStockView>>(owner, "/v1/stock/low")).Items.Single().Total.ShouldBe(0m);
        (await api.GetJsonAsync<Paged<IngredientStockView>>(stranger, "/v1/stock/low")).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Without_a_token_the_request_is_unauthorized()
    {
        await api.Host.Scenario(s =>
        {
            s.Get.Url("/v1/stock/low");
            s.RemoveRequestHeader("Authorization");
            s.StatusCodeShouldBe(401);
        });
    }
}
