using Cooquoi.Context.Foodventory.Tests.Support;

namespace Cooquoi.Context.Foodventory.Tests.Features.ListExpiringStockItems;

public sealed class ListExpiringStockItemsEndpointTests(ApiFixture api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task The_window_defaults_to_three_days_and_includes_the_expired_ordered_by_expiry()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var expired = await api.RestockAsync(subject, egg, 1, "piece", Today.AddDays(-1));
        var edge = await api.RestockAsync(subject, egg, 1, "piece", Today.AddDays(3));
        var soon = await api.RestockAsync(subject, egg, 1, "piece", Today);
        await api.RestockAsync(subject, egg, 1, "piece", Today.AddDays(4));

        var page = await api.GetItemsAsync(subject, "/v1/stock-items/expiring", "fr");

        page.Items.Select(i => i.Id).ShouldBe([expired.Id, soon.Id, edge.Id]);
        page.Items.ShouldAllBe(i => i.IngredientName == "Œuf");
    }

    [Fact]
    public async Task WithinDays_widens_the_window_and_includeExpired_false_drops_the_past()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.RestockAsync(subject, egg, 1, "piece", Today.AddDays(-2));
        var near = await api.RestockAsync(subject, egg, 1, "piece", Today.AddDays(10));
        var today = await api.RestockAsync(subject, egg, 1, "piece", Today);

        var page = await api.GetItemsAsync(subject, "/v1/stock-items/expiring?withinDays=10&includeExpired=false");
        var onlyToday = await api.GetItemsAsync(subject, "/v1/stock-items/expiring?withinDays=0&includeExpired=false");

        page.Items.Select(i => i.Id).ShouldBe([today.Id, near.Id]);
        onlyToday.Items.Select(i => i.Id).ShouldBe([today.Id]);
    }

    [Fact]
    public async Task Long_life_and_missing_expiry_items_never_expire_soon()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var rice = await api.SeedIdAsync("white-rice");
        var salmon = await api.SeedIdAsync("salmon");
        await api.RestockAsync(subject, rice, 500, "g", Today);
        await api.RestockAsync(subject, egg, 1, "piece");
        await api.RestockAsync(subject, salmon, 1, "fillet", Today);
        await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "longLife" }, "\"0\"", 200);

        (await api.GetItemsAsync(subject, "/v1/stock-items/expiring")).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task A_withinDays_out_of_range_is_rejected()
    {
        var subject = await api.NewUserAsync();

        await api.GetItemsAsync(subject, "/v1/stock-items/expiring?withinDays=61", status: 400);
        await api.GetItemsAsync(subject, "/v1/stock-items/expiring?withinDays=-1", status: 400);
    }

    [Fact]
    public async Task FV2_only_the_callers_household_items_are_listed()
    {
        var owner = await api.NewUserAsync();
        var stranger = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var item = await api.RestockAsync(owner, egg, 1, "piece", Today);

        (await api.GetItemsAsync(owner, "/v1/stock-items/expiring")).Items.Select(i => i.Id).ShouldBe([item.Id]);
        (await api.GetItemsAsync(stranger, "/v1/stock-items/expiring")).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Without_a_token_the_request_is_unauthorized()
    {
        await api.Host.Scenario(s =>
        {
            s.Get.Url("/v1/stock-items/expiring");
            s.RemoveRequestHeader("Authorization");
            s.StatusCodeShouldBe(401);
        });
    }
}
