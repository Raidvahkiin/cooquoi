using System.Text.Json;
using Cooquoi.Context.Foodpedia.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Foodpedia.Tests.Persistence;

public sealed class FoodpediaSeedTests(ApiFixture api)
{
    [Fact]
    public async Task Every_seeded_code_is_loaded_into_the_catalogue()
    {
        await using var stream = typeof(FoodpediaModule).Assembly.GetManifestResourceStream("foodpedia-seed.json")!;
        using var seed = await JsonDocument.ParseAsync(stream, cancellationToken: TestContext.Current.CancellationToken);
        var expected = seed.RootElement.GetProperty("ingredients").EnumerateArray().Select(i => i.GetProperty("code").GetString()!).ToList();

        await using var db = api.CreateDbContext();
        var loaded = (await db.Ingredients.Select(i => i.Code.Value).ToListAsync(TestContext.Current.CancellationToken)).ToHashSet();

        expected.Count.ShouldBeGreaterThan(900);
        expected.Where(code => !loaded.Contains(code)).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_second_run_adds_nothing()
    {
        await using var before = api.CreateDbContext();
        var count = await before.Ingredients.CountAsync(TestContext.Current.CancellationToken);

        await api.Host.Services.MigrateAndSeedFoodpediaDatabaseAsync(TestContext.Current.CancellationToken);

        await using var after = api.CreateDbContext();
        (await after.Ingredients.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(count);
    }
}
