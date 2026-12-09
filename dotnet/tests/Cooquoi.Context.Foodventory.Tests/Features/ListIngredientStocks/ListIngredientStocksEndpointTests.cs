using Cooquoi.Context.Foodpedia.Domain.Ingredients;
using Cooquoi.Context.Foodpedia.Features.CreateIngredient;
using Cooquoi.Context.Foodpedia.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;

namespace Cooquoi.Context.Foodventory.Tests.Features.ListIngredientStocks;

public sealed class ListIngredientStocksEndpointTests(ApiFixture api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task The_total_sums_the_items_put_away_or_not_and_leaves_unnormalized_items_out_of_it()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var salmon = await api.SeedIdAsync("salmon");
        var pantry = await api.CreatePantryAsync(subject, "fridge");
        await api.PutAwayAsync(subject, await api.RestockAsync(subject, egg, 6, "piece", Today.AddDays(5)), pantry);
        await api.RestockAsync(subject, egg, 2, "piece");
        await api.RestockAsync(subject, salmon, 2, "pack");

        var page = await api.GetJsonAsync<Paged<IngredientStockView>>(subject, "/v1/stock");

        var eggs = page.Items.Single(s => s.IngredientId == egg);
        eggs.Total.ShouldBe(8m);
        eggs.BaseUnit.ShouldBe("piece");
        eggs.EarliestExpiry.ShouldBe(Today.AddDays(5));
        eggs.MissingExpiryCount.ShouldBe(1);
        eggs.State.ShouldBe("noThreshold");
        eggs.Unnormalized.ShouldBeEmpty();
        var salmons = page.Items.Single(s => s.IngredientId == salmon);
        salmons.Total.ShouldBe(0m);
        salmons.Unnormalized.ShouldHaveSingleItem().ShouldBe(new QuantityView(2, "pack"));
        page.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task The_state_is_the_one_the_aggregate_stored()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.RestockAsync(subject, egg, 6, "piece");
        await api.PostStockAsync(subject, egg, "set-threshold", new { low = 10 }, "\"0\"", 200);

        (await api.GetJsonAsync<Paged<IngredientStockView>>(subject, "/v1/stock")).Items.Single().State.ShouldBe("low");
    }

    [Fact]
    public async Task Q_matches_the_name_in_the_requested_locale()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var salmon = await api.SeedIdAsync("salmon");
        await api.RestockAsync(subject, egg, 1, "piece");
        await api.RestockAsync(subject, salmon, 1, "fillet");

        var page = await api.GetJsonAsync<Paged<IngredientStockView>>(subject, "/v1/stock?q=saumon", "fr");

        var found = page.Items.ShouldHaveSingleItem();
        found.IngredientId.ShouldBe(salmon);
        found.IngredientName.ShouldBe("Saumon");
        page.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task A_pantry_id_selects_the_ingredients_with_an_item_there_and_keeps_the_whole_total()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var rice = await api.SeedIdAsync("white-rice");
        var pantry = await api.CreatePantryAsync(subject, "fridge");
        await api.PutAwayAsync(subject, await api.RestockAsync(subject, egg, 6, "piece"), pantry);
        await api.RestockAsync(subject, egg, 2, "piece");
        await api.RestockAsync(subject, rice, 500, "g");

        var page = await api.GetJsonAsync<Paged<IngredientStockView>>(subject, $"/v1/stock?pantryId={pantry}");

        var found = page.Items.ShouldHaveSingleItem();
        found.IngredientId.ShouldBe(egg);
        found.Total.ShouldBe(8m);
        await api.GetJsonAsync<Paged<IngredientStockView>>(subject, "/v1/stock?pantryId=nope", status: 400);
    }

    [Fact]
    public async Task FV2_only_the_callers_household_stock_is_listed()
    {
        var owner = await api.NewUserAsync();
        var stranger = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        await api.RestockAsync(owner, egg, 1, "piece");

        (await api.GetJsonAsync<Paged<IngredientStockView>>(owner, "/v1/stock")).Items.Single().IngredientId.ShouldBe(egg);
        (await api.GetJsonAsync<Paged<IngredientStockView>>(stranger, "/v1/stock")).TotalCount.ShouldBe(0);
        (await api.GetJsonAsync<Paged<IngredientStockView>>(stranger, "/v1/stock?q=egg")).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task A_query_over_100_characters_is_rejected()
    {
        var subject = await api.NewUserAsync();

        await api.GetJsonAsync<Paged<IngredientStockView>>(subject, $"/v1/stock?q={new string('a', 101)}", status: 400);
    }

    [Fact]
    public async Task A_retired_ingredient_that_still_has_stock_is_found_by_name()
    {
        var subject = await api.NewUserAsync();
        var name = $"Zanderfish {Guid.NewGuid():N}";
        var created = await api.Host.Scenario(s =>
        {
            s.AsCurator().WithIdempotencyKey();
            s.Post.Json(new CreateIngredient($"test-{Guid.NewGuid():N}"[..20], [new("en", name)], "g", ["category:fish-seafood"], "estimated", null, new(2, "fridge"))).ToUrl("/v1/ingredients");
            s.StatusCodeShouldBe(201);
        });
        var id = (await created.ReadAsJsonAsync<CreatedIngredient>())!.Id;
        await api.RestockAsync(subject, id, 100, "g");
        await using (var scope = api.Host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoodpediaDbContext>();
            (await db.Ingredients.SingleAsync(i => i.Id == new IngredientId(id), TestContext.Current.CancellationToken)).Retire();
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var page = await api.GetJsonAsync<Paged<IngredientStockView>>(subject, $"/v1/stock?q={Uri.EscapeDataString(name)}");

        page.Items.ShouldHaveSingleItem().IngredientId.ShouldBe(id);
    }

    [Fact]
    public async Task Without_a_token_the_request_is_unauthorized()
    {
        await api.Host.Scenario(s =>
        {
            s.Get.Url("/v1/stock");
            s.RemoveRequestHeader("Authorization");
            s.StatusCodeShouldBe(401);
        });
    }
}
