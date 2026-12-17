using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Market.Tests.Features.SimilarProducts;

public sealed class SimilarProductsEndpointTests(ApiFixture api)
{
    private static string Url(params Guid[] ids) => "/v1/products/similar?" + string.Join('&', ids.Select(id => $"productIds={id}"));

    private async Task<(string Name, string Reason)[]> SimilarAsync(string subject, params Guid[] ids) =>
        [.. (await (await api.GetAsync(subject, Url(ids))).JsonAsync()).GetProperty("items").EnumerateArray()
            .Select(i => (i.GetProperty("product").GetProperty("name").GetString()!, i.GetProperty("reason").GetString()!))];

    private async Task AddAsync(string subject, params Guid[] products) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { lines = products.Select(p => new { productId = p }) }).ToUrl("/v1/products:add-to-stock");
            s.StatusCodeShouldBe(200);
        });

    [Fact]
    public async Task A_product_of_the_same_ingredient_is_found_and_the_input_is_excluded()
    {
        var subject = await api.NewUserAsync();
        var ingredient = await api.NewIngredientAsync();
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200, new { id = a, name = "A", ingredientId = ingredient }, new { id = b, name = "B", ingredientId = ingredient });

        (await SimilarAsync(subject, a)).ShouldBe([("B", "sameIngredient")]);
    }

    [Fact]
    public async Task A_product_of_another_ingredient_of_the_same_category_is_found()
    {
        var subject = await api.NewUserAsync();
        var category = $"market-{Guid.NewGuid():N}";
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200,
            new { id = a, name = "A", ingredientId = await api.NewIngredientAsync(category: category) },
            new { id = b, name = "B", ingredientId = await api.NewIngredientAsync(category: category) });

        (await SimilarAsync(subject, a)).ShouldBe([("B", "sameCategory")]);
    }

    [Fact]
    public async Task Products_added_together_are_found_and_another_households_pairing_is_ignored()
    {
        var subject = await api.NewUserAsync();
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200, new { id = a, name = "A" }, new { id = b, name = "B" });
        await api.MakeSharedAsync(a);
        await AddAsync(subject, a, b);
        await AddAsync(subject, a, b);
        var other = await api.NewUserAsync();
        await api.SaveAsync(other, 200, new { id = c, name = "C" });
        await AddAsync(other, a, c);

        (await SimilarAsync(subject, a)).ShouldBe([("B", "oftenTogether")]);
    }

    [Fact]
    public async Task Household_products_come_before_shared_ones()
    {
        var subject = await api.NewUserAsync();
        var ingredient = await api.NewIngredientAsync();
        var (a, shared, mine) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200,
            new { id = a, name = "A", ingredientId = ingredient },
            new { id = shared, name = "A shared", ingredientId = ingredient },
            new { id = mine, name = "Z mine", ingredientId = ingredient });
        await api.MakeSharedAsync(shared);

        (await SimilarAsync(subject, a)).Select(r => r.Name).ShouldBe(["Z mine", "A shared"]);
    }

    [Fact]
    public async Task Twenty_one_ids_or_none_are_rejected()
    {
        var subject = await api.NewUserAsync();
        var many = (await api.GetAsync(subject, Url([.. Enumerable.Range(0, 21).Select(_ => Guid.NewGuid())]), 400)).JsonAsync();
        (await many).GetProperty("code").GetString().ShouldBe("common.validation");
        await api.GetAsync(subject, "/v1/products/similar", 400);
    }
}
