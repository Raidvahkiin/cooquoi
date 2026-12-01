using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Foodventory.Tests.Features.SetThreshold;

public sealed class SetThresholdEndpointTests(ApiFixture api)
{
    [Fact]
    public async Task The_first_write_creates_the_stock_without_If_Match_and_answers_version_0()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");

        var result = await api.PostStockAsync(subject, egg, "set-threshold", new { low = 2, over = 10 }, null, 200);

        var state = (await result.ReadAsJsonAsync<StockState>())!;
        state.StockVersion.ShouldBe(0);
        state.Items.ShouldBeEmpty();
        result.Context.Response.Headers.ETag.ToString().ShouldBe("\"0\"");
    }

    [Fact]
    public async Task Once_the_stock_exists_If_Match_is_required_then_the_version_moves_on()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.RestockAsync(subject, egg, 6, "piece");

        await (await api.PostStockAsync(subject, egg, "set-threshold", new { low = 2 }, null, 428)).ShouldBeProblemAsync(428, "common.ifMatchRequired");
        var result = await api.PostStockAsync(subject, egg, "set-threshold", new { low = 2 }, "\"0\"", 200);

        (await result.ReadAsJsonAsync<StockState>())!.StockVersion.ShouldBe(1);
        result.Context.Response.Headers.ETag.ToString().ShouldBe("\"1\"");
        await (await api.PostStockAsync(subject, egg, "set-threshold", new { low = 3 }, "\"0\"", 412)).ShouldBeProblemAsync(412, "common.versionMismatch");
    }

    [Fact]
    public async Task FV10_an_over_level_not_above_the_low_level_is_unprocessable()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");

        await (await api.PostStockAsync(subject, egg, "set-threshold", new { low = 5, over = 5 }, null, 422)).ShouldBeProblemAsync(422, "foodventory.invalidThreshold");
    }

    [Fact]
    public async Task An_unknown_ingredient_is_not_found()
    {
        var subject = await api.NewUserAsync();

        await (await api.PostStockAsync(subject, Guid.NewGuid(), "set-threshold", new { low = 1 }, null, 404)).ShouldBeProblemAsync(404, "common.notFound");
    }

    [Fact]
    public async Task Consuming_below_the_low_level_raises_StockRunningLow()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.RestockAsync(subject, egg, 6, "piece");
        await api.PostStockAsync(subject, egg, "set-threshold", new { low = 5 }, "\"0\"", 200);

        var tracked = await api.Tracked(async () => await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { amount = 2, unit = "piece" }).ToUrl($"/v1/stock/{egg}:consume");
            s.StatusCodeShouldBe(200);
        }));

        tracked.FindEnvelopesWithMessageType<StockRunningLowDomainEvent>().ShouldNotBeEmpty();
    }
}
