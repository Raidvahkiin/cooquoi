using System.Text.Json;
using Cooquoi.Context.Foodventory.Tests.Support;

namespace Cooquoi.Context.Foodventory.Tests.Features.GetStockSummary;

public sealed class GetStockSummaryEndpointTests(ApiFixture api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task The_summary_of_the_caller_lists_its_stock_and_the_window_widens_the_expiring_amount()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.RestockAsync(subject, egg, 2, "piece", Today.AddDays(5));

        var narrow = await api.GetJsonAsync<JsonElement>(subject, "/v1/stock/summary");
        var wide = await api.GetJsonAsync<JsonElement>(subject, "/v1/stock/summary?expiringWithinDays=5");

        narrow.GetProperty("asOf").GetString().ShouldBe(Today.ToString("yyyy-MM-dd"));
        narrow.GetProperty("stateHash").GetString().ShouldNotBeNullOrEmpty();
        var entry = narrow.GetProperty("ingredients").EnumerateArray().ShouldHaveSingleItem();
        entry.GetProperty("code").GetString().ShouldBe("egg");
        entry.GetProperty("total").GetDecimal().ShouldBe(2m);
        entry.GetProperty("expiringAmount").GetDecimal().ShouldBe(0m);
        wide.GetProperty("ingredients")[0].GetProperty("expiringAmount").GetDecimal().ShouldBe(2m);
    }

    [Fact]
    public async Task A_window_out_of_range_is_rejected_and_without_a_token_the_request_is_unauthorized()
    {
        var subject = await api.NewUserAsync();
        await api.GetJsonAsync<JsonElement>(subject, "/v1/stock/summary?expiringWithinDays=61", status: 400);
        await api.Host.Scenario(s =>
        {
            s.Get.Url("/v1/stock/summary");
            s.RemoveRequestHeader("Authorization");
            s.StatusCodeShouldBe(401);
        });
    }
}
