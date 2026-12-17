using System.Text.Json;
using Cooquoi.Context.Foodpedia.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Foodpedia.Tests.Persistence;

public sealed class FoodpediaSeedTests(ApiFixture api)
{
    [Fact]
    public async Task Every_seeded_code_is_loaded_into_the_catalogue()
    {
        var expected = (await SeededCodes()).ToList();

        await using var db = api.CreateDbContext();
        var loaded = (await db.Ingredients.Select(i => i.Code.Value).ToListAsync(TestContext.Current.CancellationToken)).ToHashSet();

        expected.Count.ShouldBeGreaterThan(900);
        expected.Where(code => !loaded.Contains(code)).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_second_run_adds_nothing()
    {
        // Other tests create ingredients in the same database: count the seeded ones only.
        var seeded = (await SeededCodes()).ToHashSet();
        var before = await SeededRows(seeded);

        await api.Host.Services.MigrateAndSeedFoodpediaDatabaseAsync(TestContext.Current.CancellationToken);

        (await SeededRows(seeded)).ShouldBe(before);
    }

    private async Task<int> SeededRows(HashSet<string> seeded)
    {
        await using var db = api.CreateDbContext();
        var codes = await db.Ingredients.Select(i => i.Code.Value).ToListAsync(TestContext.Current.CancellationToken);
        return codes.Count(seeded.Contains);
    }

    private static async Task<IEnumerable<string>> SeededCodes()
    {
        await using var stream = typeof(FoodpediaModule).Assembly.GetManifestResourceStream("foodpedia-seed.json")!;
        using var seed = await JsonDocument.ParseAsync(stream, cancellationToken: TestContext.Current.CancellationToken);
        return seed.RootElement.GetProperty("ingredients").EnumerateArray().Select(i => i.GetProperty("code").GetString()!).ToList();
    }
}
