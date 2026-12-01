using Alba;
using Cooquoi.Context.Foodpedia.Domain.Ingredients;
using Cooquoi.Context.Foodpedia.Persistence;
using Cooquoi.Context.Foodventory.Features.CreatePantry;
using Cooquoi.Context.Foodventory.Features.Restock;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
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

    public static async Task<StockItemView> RestockAsync(this ApiFixture api, string subject, Guid ingredient, decimal amount, string unit, DateOnly? expiry = null)
    {
        var result = await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { lines = new[] { new { ingredientId = ingredient, amount, unit, expiry } } }).ToUrl("/v1/stock:restock");
            s.StatusCodeShouldBe(200);
        });
        return (await result.ReadAsJsonAsync<RestockResult>())!.Items.Single();
    }

    public static async Task<Guid> CreatePantryAsync(this ApiFixture api, string subject, string storage) =>
        (await (await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { name = $"Pantry {Guid.NewGuid():N}", storage }).ToUrl("/v1/pantries");
            s.StatusCodeShouldBe(201);
        })).ReadAsJsonAsync<CreatedPantry>())!.Id;

    public static async Task PutAwayAsync(this ApiFixture api, string subject, StockItemView item, Guid pantry) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { lines = new[] { new { stockItemId = item.Id, pantryId = pantry } } }).ToUrl("/v1/stock-items:put-away");
            s.StatusCodeShouldBe(200);
        });

    public static async Task<Paged<StockItemView>> GetItemsAsync(this ApiFixture api, string subject, string url, string? locale = null, int status = 200) =>
        (await (await api.Host.Scenario(s =>
        {
            s.AsUser(subject);
            if (locale is not null)
            {
                s.WithRequestHeader("Accept-Language", locale);
            }

            s.Get.Url(url);
            s.StatusCodeShouldBe(status);
        })).ReadAsJsonAsync<Paged<StockItemView>>())!;

    public static async Task<T> GetJsonAsync<T>(this ApiFixture api, string subject, string url, string? locale = null, int status = 200) =>
        (await (await api.Host.Scenario(s =>
        {
            s.AsUser(subject);
            if (locale is not null)
            {
                s.WithRequestHeader("Accept-Language", locale);
            }

            s.Get.Url(url);
            s.StatusCodeShouldBe(status);
        })).ReadAsJsonAsync<T>())!;

    public static async Task<string?> GetPantryStorageAsync(this ApiFixture api, string subject, Guid pantry) =>
        (await (await api.Host.Scenario(s =>
        {
            s.AsUser(subject);
            s.Get.Url("/v1/pantries");
            s.StatusCodeShouldBe(200);
        })).ReadAsJsonAsync<Cooquoi.Context.Foodventory.Features.ListPantries.PantryList>())!.Pantries.Single(p => p.Id == pantry).Storage;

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
