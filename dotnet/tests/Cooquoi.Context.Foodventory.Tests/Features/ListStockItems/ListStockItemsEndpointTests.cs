using Cooquoi.Context.Foodpedia.Domain.Ingredients;
using Cooquoi.Context.Foodpedia.Features.CreateIngredient;
using Cooquoi.Context.Foodpedia.Persistence;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cooquoi.Context.Foodventory.Tests.Features.ListStockItems;

public sealed class ListStockItemsEndpointTests(ApiFixture api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Items_to_put_away_carry_the_suggested_pantry_and_the_name_in_the_requested_locale()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        await api.RestockAsync(subject, salmon, 1, "fillet");

        var page = await api.GetItemsAsync(subject, "/v1/stock-items?pantryId=none", "fr");

        var item = page.Items.ShouldHaveSingleItem();
        item.IngredientName.ShouldBe("Saumon");
        item.PantryId.ShouldBeNull();
        item.SuggestedPantryId.ShouldNotBeNull();
        (await api.GetPantryStorageAsync(subject, item.SuggestedPantryId!.Value)).ShouldBe("fridge");
    }

    [Fact]
    public async Task An_ingredient_Foodpedia_no_longer_knows_is_still_listed_named_by_its_id()
    {
        var subject = await api.NewUserAsync();
        var created = await api.Host.Scenario(s =>
        {
            s.AsCurator().WithIdempotencyKey();
            s.Post.Json(new CreateIngredient($"test-{Guid.NewGuid():N}"[..20], [new("en", $"Vanished {Guid.NewGuid():N}")], "g", ["category:fish-seafood"], "estimated", null, new(2, "fridge"))).ToUrl("/v1/ingredients");
            s.StatusCodeShouldBe(201);
        });
        var id = (await created.ReadAsJsonAsync<CreatedIngredient>())!.Id;
        await api.RestockAsync(subject, id, 100, "g");
        await using (var scope = api.Host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoodpediaDbContext>();
            db.Ingredients.Remove(await db.Ingredients.SingleAsync(i => i.Id == new IngredientId(id), TestContext.Current.CancellationToken));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var page = await api.GetItemsAsync(subject, "/v1/stock-items?pantryId=none");

        page.Items.ShouldHaveSingleItem().IngredientName.ShouldBe(id.ToString());
    }

    [Fact]
    public async Task A_pantry_id_lists_its_items_and_none_lists_the_others()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var pantry = await api.CreatePantryAsync(subject, "fridge");
        var placed = await api.RestockAsync(subject, egg, 6, "piece");
        var waiting = await api.RestockAsync(subject, egg, 2, "piece");
        await api.PutAwayAsync(subject, placed, pantry);

        var inPantry = await api.GetItemsAsync(subject, $"/v1/stock-items?pantryId={pantry}");
        var none = await api.GetItemsAsync(subject, "/v1/stock-items?pantryId=none");
        var all = await api.GetItemsAsync(subject, "/v1/stock-items");

        inPantry.Items.Select(i => i.Id).ShouldBe([placed.Id]);
        inPantry.Items.Single().PantryId.ShouldBe(pantry);
        none.Items.Select(i => i.Id).ShouldBe([waiting.Id]);
        all.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task NeedsExpiry_lists_only_the_items_whose_expiry_is_missing()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var rice = await api.SeedIdAsync("white-rice");
        var missing = await api.RestockAsync(subject, egg, 1, "piece");
        await api.RestockAsync(subject, egg, 1, "piece", Today.AddDays(9));
        await api.RestockAsync(subject, rice, 500, "g");

        var page = await api.GetItemsAsync(subject, "/v1/stock-items?needsExpiry=true");

        var item = page.Items.ShouldHaveSingleItem();
        item.Id.ShouldBe(missing.Id);
        item.ExpiryMissing.ShouldBeTrue();
    }

    [Fact]
    public async Task An_override_to_longLife_clears_expiryMissing()
    {
        var subject = await api.NewUserAsync();
        var salmon = await api.SeedIdAsync("salmon");
        await api.RestockAsync(subject, salmon, 1, "fillet");
        (await api.GetItemsAsync(subject, "/v1/stock-items")).Items.Single().ExpiryMissing.ShouldBeTrue();

        await api.PostStockAsync(subject, salmon, "override-expiry-kind", new { kind = "longLife" }, "\"0\"", 200);

        var item = (await api.GetItemsAsync(subject, "/v1/stock-items")).Items.Single();
        item.ExpiryKind.ShouldBe("longLife");
        item.ExpiryMissing.ShouldBeFalse();
        (await api.GetItemsAsync(subject, "/v1/stock-items?needsExpiry=true")).Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Items_sort_by_expiry_with_missing_last_descending_with_missing_first_and_page()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var late = await api.RestockAsync(subject, egg, 1, "piece", Today.AddDays(20));
        var none = await api.RestockAsync(subject, egg, 1, "piece");
        var soon = await api.RestockAsync(subject, egg, 1, "piece", Today.AddDays(2));

        var byExpiry = await api.GetItemsAsync(subject, "/v1/stock-items");
        var descending = await api.GetItemsAsync(subject, "/v1/stock-items?sort=-expiry");
        var paged = await api.GetItemsAsync(subject, "/v1/stock-items?pageSize=2&page=2");

        byExpiry.Items.Select(i => i.Id).ShouldBe([soon.Id, late.Id, none.Id]);
        descending.Items.Select(i => i.Id).ShouldBe([none.Id, late.Id, soon.Id]); // Postgres puts nulls first when descending
        paged.TotalCount.ShouldBe(3);
        paged.Items.Select(i => i.Id).ShouldBe([none.Id]);
    }

    [Fact]
    public async Task An_unknown_sort_key_and_a_malformed_pantry_id_are_rejected()
    {
        var subject = await api.NewUserAsync();

        await api.GetItemsAsync(subject, "/v1/stock-items?sort=name", status: 400);
        await api.GetItemsAsync(subject, "/v1/stock-items?pantryId=nope", status: 400);
    }

    [Fact]
    public async Task FV2_only_the_callers_household_items_are_listed()
    {
        var owner = await api.NewUserAsync();
        var stranger = await api.NewUserAsync();
        var egg = await api.SeedIdAsync("egg");
        var item = await api.RestockAsync(owner, egg, 1, "piece");

        (await api.GetItemsAsync(owner, "/v1/stock-items")).Items.Select(i => i.Id).ShouldBe([item.Id]);
        (await api.GetItemsAsync(stranger, "/v1/stock-items")).TotalCount.ShouldBe(0);
        (await api.GetItemsAsync(stranger, "/v1/stock-items?pantryId=none")).TotalCount.ShouldBe(0);
        var pantry = await api.CreatePantryAsync(owner, "fridge");
        await api.PutAwayAsync(owner, item, pantry);
        (await api.GetItemsAsync(stranger, $"/v1/stock-items?pantryId={pantry}")).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Without_a_token_the_request_is_unauthorized()
    {
        await api.Host.Scenario(s =>
        {
            s.Get.Url("/v1/stock-items");
            s.RemoveRequestHeader("Authorization");
            s.StatusCodeShouldBe(401);
        });
    }
}
