using Cooquoi.Context.Foodventory.Features.GetIngredientStock;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Foodventory.Tests.Features.GetIngredientStock;

public sealed class GetIngredientStockEndpointTests(ApiFixture api)
{
    [Fact]
    public async Task The_detail_carries_items_threshold_conversions_and_the_version_as_ETag()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        var first = await api.RestockAsync(subject, salmon, 2, "pack");
        await api.RestockAsync(subject, salmon, 400, "g");
        await api.PostStockAsync(subject, salmon, "set-threshold", new { low = 100 }, "\"1\"", 200);
        await api.PostStockAsync(subject, salmon, "define-conversion", new { unit = "pack", unitAmount = 1, baseAmount = 250 }, "\"2\"", 200);
        await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "longLife" }, "\"3\"", 200);

        var result = await api.Host.Scenario(s =>
        {
            s.AsUser(subject);
            s.Get.Url($"/v1/stock/{salmon}");
            s.StatusCodeShouldBe(200);
        });

        var detail = (await result.ReadAsJsonAsync<IngredientStockDetail>())!;
        result.Context.Response.Headers.ETag.ToString().ShouldBe("\"4\"");
        detail.Version.ShouldBe(4);
        detail.Items.Select(i => i.Id).ShouldContain(first.Id);
        detail.Items.Count.ShouldBe(2);
        detail.Total.ShouldBe(900m);
        detail.Threshold.ShouldNotBeNull().Low.ShouldBe(100m);
        detail.Threshold.Over.ShouldBeNull();
        detail.Conversions.ShouldHaveSingleItem().ShouldBe(new HouseholdConversionView("pack", 1, 250));
        detail.ExpiryKind.ShouldBe("longLife");
        detail.ExpiryKindOverride.ShouldBe("longLife");
        detail.RememberedShelfLives.ShouldBeEmpty();
    }

    [Fact]
    public async Task FV2_another_households_ingredient_and_an_unknown_one_are_not_found()
    {
        var owner = await api.NewUserAsync();
        var stranger = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.RestockAsync(owner, egg, 1, "piece");

        await (await api.Host.Scenario(s =>
        {
            s.AsUser(stranger);
            s.Get.Url($"/v1/stock/{egg}");
            s.StatusCodeShouldBe(404);
        })).ShouldBeProblemAsync(404, "common.notFound");
        await api.GetJsonAsync<IngredientStockDetail>(owner, $"/v1/stock/{Guid.NewGuid()}", status: 404);
    }

    [Fact]
    public async Task Without_a_token_the_request_is_unauthorized()
    {
        await api.Host.Scenario(s =>
        {
            s.Get.Url($"/v1/stock/{Guid.NewGuid()}");
            s.RemoveRequestHeader("Authorization");
            s.StatusCodeShouldBe(401);
        });
    }

    [Fact]
    public async Task A_malformed_ingredient_id_is_not_found()
    {
        var subject = await api.NewUserAsync();

        await api.Host.Scenario(s =>
        {
            s.AsUser(subject);
            s.Get.Url("/v1/stock/nope");
            s.StatusCodeShouldBe(404);
        });
    }
}
