using System.Text.Json;
using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Market.Tests.Features.ListProductHistory;

public sealed class ListProductHistoryEndpointTests(ApiFixture api)
{
    private async Task AddAsync(string subject, Guid product) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { lines = new[] { new { productId = product } } }).ToUrl("/v1/products:add-to-stock");
            s.StatusCodeShouldBe(200);
        });

    private static string[] NamesOf(JsonElement page) => [.. page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("product").GetProperty("name").GetString()!)];

    [Fact]
    public async Task The_last_added_product_comes_first_with_its_count_and_pack_size_and_another_households_history_is_hidden()
    {
        var subject = await api.NewUserAsync();
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200, new { id = a, name = "A", ingredientId = await api.NewIngredientAsync(), packSize = new { amount = 500, unit = "g" } }, new { id = b, name = "B" });
        await AddAsync(subject, a);
        await AddAsync(subject, b);
        await AddAsync(subject, a);
        var other = await api.NewUserAsync();
        var c = Guid.NewGuid();
        await api.SaveAsync(other, 200, new { id = c, name = "C" });
        await AddAsync(other, c);

        var page = await (await api.GetAsync(subject, "/v1/products/history")).JsonAsync();

        NamesOf(page).ShouldBe(["A", "B"]);
        page.GetProperty("totalCount").GetInt32().ShouldBe(2);
        var first = page.GetProperty("items")[0];
        first.GetProperty("count").GetInt32().ShouldBe(2);
        first.GetProperty("lastPackSize").GetProperty("amount").GetDecimal().ShouldBe(500m);
    }

    [Fact]
    public async Task The_history_is_paged()
    {
        var subject = await api.NewUserAsync();
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200, new { id = a, name = "A" }, new { id = b, name = "B" });
        await AddAsync(subject, a);
        await AddAsync(subject, b);
        await AddAsync(subject, a);

        var page = await (await api.GetAsync(subject, "/v1/products/history?page=2&pageSize=1&sort=-count")).JsonAsync();

        NamesOf(page).ShouldBe(["B"]);
        page.GetProperty("totalCount").GetInt32().ShouldBe(2);
    }
}
