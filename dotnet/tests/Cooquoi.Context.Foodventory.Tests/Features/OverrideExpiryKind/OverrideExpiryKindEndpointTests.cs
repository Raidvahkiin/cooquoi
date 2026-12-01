using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Foodventory.Tests.Features.OverrideExpiryKind;

public sealed class OverrideExpiryKindEndpointTests(ApiFixture api)
{
    [Fact]
    public async Task A_printed_override_on_an_estimated_ingredient_leaves_the_next_restock_without_proposal()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "estimated" }, null, 200);
        (await api.RestockAsync(subject, salmon, 1, "fillet")).Expiry!.Source.ShouldBe("proposed");

        var result = await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "printed" }, "\"1\"", 200);

        (await result.ReadAsJsonAsync<StockState>())!.Items.ShouldHaveSingleItem().ExpiryKind.ShouldBe("printed");
        (await api.RestockAsync(subject, salmon, 1, "fillet")).Expiry.ShouldBeNull();
    }

    [Fact]
    public async Task Null_goes_back_to_the_Foodpedia_kind_and_an_unknown_kind_is_rejected()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "longLife" }, null, 200);
        await api.RestockAsync(subject, salmon, 1, "fillet");

        var result = await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = (string?)null }, "\"1\"", 200);

        (await result.ReadAsJsonAsync<StockState>())!.Items.ShouldHaveSingleItem().ExpiryKind.ShouldBe("printed");
        await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "bogus" }, "\"2\"", 400);
    }

    [Fact]
    public async Task FV15_the_shelf_life_typed_at_put_away_is_proposed_at_the_next_put_away()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "estimated" }, null, 200);
        var pantry = (await (await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { name = $"Pantry {Guid.NewGuid():N}", storage = "fridge" }).ToUrl("/v1/pantries");
            s.StatusCodeShouldBe(201);
        })).ReadAsJsonAsync<Cooquoi.Context.Foodventory.Features.CreatePantry.CreatedPantry>())!.Id;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        async Task<StockItemView> PutAwayAsync(StockItemView item, DateOnly? expiry)
        {
            var result = await api.Host.Scenario(s =>
            {
                s.AsUser(subject).WithIdempotencyKey();
                s.Post.Json(new { lines = new[] { new { stockItemId = item.Id, pantryId = pantry, expiry } } }).ToUrl("/v1/stock-items:put-away");
                s.StatusCodeShouldBe(200);
            });
            return (await result.ReadAsJsonAsync<Cooquoi.Context.Foodventory.Features.PutAwayStockItems.PutAwayResult>())!.Stocks.Single().Items.Single(i => i.Id == item.Id);
        }

        await PutAwayAsync(await api.RestockAsync(subject, salmon, 1, "fillet"), today.AddDays(5));
        var next = await PutAwayAsync(await api.RestockAsync(subject, salmon, 1, "fillet"), null);

        next.Expiry.ShouldBe(new ExpiryView(today.AddDays(5), "proposed"));
    }

    [Fact]
    public async Task Without_a_token_the_request_is_unauthorized()
    {
        await api.Host.Scenario(s =>
        {
            s.Post.Json(new { kind = "printed" }).ToUrl($"/v1/stock/{Guid.NewGuid()}:override-expiry-kind");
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

        await (await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "printed" }, "\"9\"", 412)).ShouldBeProblemAsync(412, "common.versionMismatch");
    }
}
