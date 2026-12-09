using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Market.Tests.Features.GetProduct;

public sealed class GetProductEndpointTests(ApiFixture api)
{
    [Fact]
    public async Task Get_answers_the_product_with_its_ingredient_name_and_ETag_and_404_for_another_household()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.EggAsync();
        var id = Guid.NewGuid();
        await api.SaveAsync(subject, 200, new { id, name = "Oeufs", ingredientId = egg, packSize = new { amount = 6, unit = "piece" } });

        var result = await api.GetAsync(subject, $"/v1/products/{id}");

        var product = await result.JsonAsync();
        product.GetProperty("ingredientName").GetString().ShouldNotBeNullOrEmpty();
        product.GetProperty("packSize").GetProperty("unit").GetString().ShouldBe("piece");
        product.GetProperty("source").GetString().ShouldBe("household");
        result.Context.Response.Headers.ETag.ToString().ShouldBe("\"0\"");
        await (await api.GetAsync(await api.NewUserAsync(), $"/v1/products/{id}", 404)).ShouldBeProblemAsync(404, "common.notFound");
    }
}
