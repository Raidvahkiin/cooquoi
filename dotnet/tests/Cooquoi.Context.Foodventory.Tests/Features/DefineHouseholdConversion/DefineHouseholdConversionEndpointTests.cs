using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Foodventory.Tests.Features.DefineHouseholdConversion;

public sealed class DefineHouseholdConversionEndpointTests(ApiFixture api)
{
    private static readonly object Pack = new { unit = "pack", unitAmount = 1, baseAmount = 500 };

    [Fact]
    public async Task Consuming_in_the_defined_unit_works()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        await api.RestockAsync(subject, salmon, 2, "pack");
        await api.PostStockAsync(subject, salmon, "define-conversion", Pack, "\"0\"", 200);

        var result = await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { amount = 1, unit = "pack" }).ToUrl($"/v1/stock/{salmon}:consume");
            s.StatusCodeShouldBe(200);
        });

        (await result.ReadAsJsonAsync<ConsumeResult>())!.Stock.Items.ShouldHaveSingleItem().Remaining.Amount.ShouldBe(1m);
    }

    [Fact]
    public async Task FV11_a_universal_unit_is_not_needed_and_non_positive_amounts_are_unprocessable()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");

        await (await api.PostStockAsync(subject, salmon, "define-conversion", new { unit = "kg", unitAmount = 1, baseAmount = 1000 }, null, 422))
            .ShouldBeProblemAsync(422, "foodventory.conversionNotNeeded");
        await (await api.PostStockAsync(subject, salmon, "define-conversion", new { unit = "pack", unitAmount = 0, baseAmount = 500 }, null, 422))
            .ShouldBeProblemAsync(422, "foodventory.invalidConversionAmount");
    }

    [Fact]
    public async Task Without_a_token_the_request_is_unauthorized()
    {
        await api.Host.Scenario(s =>
        {
            s.Post.Json(Pack).ToUrl($"/v1/stock/{Guid.NewGuid()}:define-conversion");
            s.RemoveRequestHeader("Authorization");
            s.StatusCodeShouldBe(401);
        });
    }

    [Fact]
    public async Task A_stale_If_Match_on_an_existing_stock_is_a_precondition_failure()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        await api.RestockAsync(subject, salmon, 1, "fillet");

        await (await api.PostStockAsync(subject, salmon, "define-conversion", Pack, "\"9\"", 412)).ShouldBeProblemAsync(412, "common.versionMismatch");
    }
}
