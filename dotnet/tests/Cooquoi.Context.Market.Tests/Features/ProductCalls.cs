using System.Text.Json;
using Alba;
using Cooquoi.Context.Foodpedia.Domain.Ingredients;
using Cooquoi.Context.Foodpedia.Domain.Tags;
using Cooquoi.Context.Foodpedia.Persistence;
using Cooquoi.Context.Foodpedia.PublicApi;
using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.SharedKernel;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cooquoi.Context.Market.Tests.Features;

internal static class ProductCalls
{
    public static async Task<IScenarioResult> SaveAsync(this ApiFixture api, string subject, int status, params object[] products) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { products }).ToUrl("/v1/products:save");
            s.StatusCodeShouldBe(status);
        });

    public static async Task<IScenarioResult> GetAsync(this ApiFixture api, string subject, string url, int status = 200) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject);
            s.Get.Url(url);
            s.StatusCodeShouldBe(status);
        });

    public static async Task<JsonElement> JsonAsync(this IScenarioResult result) => (await result.ReadAsJsonAsync<JsonElement>()).Clone();

    /// <summary>Makes a saved product shared (no command does it before the curation epic).</summary>
    public static async Task MakeSharedAsync(this ApiFixture api, Guid id)
    {
        await using var db = api.CreateDbContext();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE market.products SET household_id = NULL WHERE id = {id}", TestContext.Current.CancellationToken);
    }

    /// <summary>A fresh Foodpedia ingredient (the seeded ones are shared by the other tests), retired or not.</summary>
    public static async Task<Guid> NewIngredientAsync(this ApiFixture api, bool retired = false, string category = "fish-seafood")
    {
        var ingredient = IngredientAggregate.Create(new NewIngredient(
            IngredientId.New(), IngredientCode.Create($"market-{Guid.NewGuid():N}"),
            [new LocalizedName(Locale.English, $"Market {Guid.NewGuid():N}", [])], Unit.Gram,
            [TagCode.Parse($"category:{category}")], [], ExpiryKind.Printed, new ShelfLife(2, StorageType.Fridge)));
        if (retired)
        {
            ingredient.Retire();
        }

        await using var scope = api.Host.Services.CreateAsyncScope();
        var foodpedia = scope.ServiceProvider.GetRequiredService<FoodpediaDbContext>();
        foodpedia.Ingredients.Add(ingredient);
        await foodpedia.SaveChangesAsync(TestContext.Current.CancellationToken);
        return ingredient.Id.Value;
    }

    public static async Task RetireAsync(this ApiFixture api, Guid ingredientId)
    {
        await using var scope = api.Host.Services.CreateAsyncScope();
        var foodpedia = scope.ServiceProvider.GetRequiredService<FoodpediaDbContext>();
        (await foodpedia.Ingredients.SingleAsync(i => i.Id == new IngredientId(ingredientId), TestContext.Current.CancellationToken)).Retire();
        await foodpedia.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>A seeded ingredient (Egg knows piece and gram, not millilitre).</summary>
    public static async Task<Guid> EggAsync(this ApiFixture api)
    {
        using var scope = api.Host.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<IFoodpediaCatalog>()
            .SearchIngredientIdsAsync("Egg", Locale.English, 1, TestContext.Current.CancellationToken))[0];
    }
}
