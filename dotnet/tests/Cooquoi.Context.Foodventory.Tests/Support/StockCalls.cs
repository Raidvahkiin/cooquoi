using Alba;
using Cooquoi.Context.Foodpedia.Domain.Ingredients;
using Cooquoi.Context.Foodpedia.Persistence;
using Cooquoi.Context.Foodventory.Features.Restock;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cooquoi.Context.Foodventory.Tests.Support;

/// <summary>Calls shared by the tests of the replace-style writes on <c>/v1/stock/{ingredientId}:…</c>.</summary>
public static class StockCalls
{
    public static async Task<Guid> SeedIdAsync(this ApiFixture api, string code)
    {
        await using var scope = api.Host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FoodpediaDbContext>();
        return (await db.Ingredients.AsNoTracking().SingleAsync(i => i.Code == IngredientCode.Create(code), TestContext.Current.CancellationToken)).Id.Value;
    }

    public static async Task<StockItemView> RestockAsync(this ApiFixture api, string subject, Guid ingredient, decimal amount, string unit)
    {
        var result = await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { lines = new[] { new { ingredientId = ingredient, amount, unit } } }).ToUrl("/v1/stock:restock");
            s.StatusCodeShouldBe(200);
        });
        return (await result.ReadAsJsonAsync<RestockResult>())!.Items.Single();
    }

    public static async Task<IScenarioResult> PostStockAsync(this ApiFixture api, string subject, Guid ingredient, string action, object body, string? ifMatch, int status) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            if (ifMatch is not null)
            {
                s.WithRequestHeader("If-Match", ifMatch);
            }

            s.Post.Json(body).ToUrl($"/v1/stock/{ingredient}:{action}");
            s.StatusCodeShouldBe(status);
        });
}
