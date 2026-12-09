using System.Text.Json;
using Cooquoi.Context.Market.Tests.Support;

namespace Cooquoi.Context.Market.Tests.Features.SearchProducts;

public sealed class SearchProductsEndpointTests(ApiFixture api)
{
    private static string[] NamesOf(JsonElement page) => [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("name").GetString()!)];

    [Fact]
    public async Task Search_ignores_accents_ranks_the_household_first_and_hides_another_households()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var subject = await api.NewUserAsync();
        var shared = Guid.NewGuid();
        await api.SaveAsync(subject, 200, new { id = shared, name = $"Crème {tag}" }, new { id = Guid.NewGuid(), name = $"Crème fraîche {tag}" });
        await api.MakeSharedAsync(shared);
        await api.SaveAsync(await api.NewUserAsync(), 200, new { id = Guid.NewGuid(), name = $"Crème secrète {tag}" });

        var page = await (await api.GetAsync(subject, $"/v1/products?q=creme%20{tag}")).JsonAsync();

        NamesOf(page).ShouldBe([$"Crème fraîche {tag}", $"Crème {tag}"]);
        page.GetProperty("items")[1].GetProperty("scope").GetString().ShouldBe("shared");
        page.GetProperty("totalCount").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task Without_text_the_products_come_by_name()
    {
        var subject = await api.NewUserAsync();
        await api.SaveAsync(subject, 200, new { id = Guid.NewGuid(), name = "Sel" }, new { id = Guid.NewGuid(), name = "Ail" });

        // shared products of other tests are visible to everyone and come after the household's
        NamesOf(await (await api.GetAsync(subject, "/v1/products")).JsonAsync()).Take(2).ShouldBe(["Ail", "Sel"]);
    }
}
