using Cooquoi.Context.Foodventory.Features.ListPantries;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Context.Foodventory.Tests.Features.ListPantries;

public sealed class ListPantriesEndpointTests(ApiFixture api)
{
    private async Task<PantryList> ListAsync(string subject) =>
        (await (await api.Host.Scenario(s =>
        {
            s.AsUser(subject);
            s.Get.Url("/v1/pantries");
            s.StatusCodeShouldBe(200);
        })).ReadAsJsonAsync<PantryList>())!;

    [Fact]
    public async Task A_new_household_lists_its_default_pantries_sorted_by_name()
    {
        var list = await ListAsync(await api.NewUserAsync());

        list.Pantries.ShouldNotBeEmpty();
        list.Pantries.Select(p => p.Name).ShouldBe(list.Pantries.Select(p => p.Name).Order(StringComparer.Ordinal));
        list.Pantries.ShouldAllBe(p => p.ItemCount == 0 && p.Version == 0);
        list.ToPutAwayCount.ShouldBe(0);
    }

    [Fact]
    public async Task The_default_pantries_are_listed_as_soon_as_the_first_sign_in_returns()
    {
        var subject = $"subject-{Guid.NewGuid()}";
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Url("/v1/me:sign-in");
            s.StatusCodeShouldBe(204);
        });

        (await ListAsync(subject)).Pantries.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Pantries_are_sorted_ignoring_case_and_accents()
    {
        var subject = await api.NewUserAsync();
        foreach (var name in new[] { "Zz zebra", "zz Élan", "ZZ apple" })
        {
            await api.Host.Scenario(s =>
            {
                s.AsUser(subject).WithIdempotencyKey();
                s.Post.Json(new { name, storage = "room" }).ToUrl("/v1/pantries");
                s.StatusCodeShouldBe(201);
            });
        }

        var names = (await ListAsync(subject)).Pantries.Select(p => p.Name).Where(name => name.StartsWith("zz", StringComparison.OrdinalIgnoreCase));

        names.ShouldBe(["ZZ apple", "zz Élan", "Zz zebra"]);
    }

    [Fact]
    public async Task Only_the_callers_household_pantries_are_listed()
    {
        var owner = await api.NewUserAsync();
        var stranger = await api.NewUserAsync();
        await api.Host.Scenario(s =>
        {
            s.AsUser(owner).WithIdempotencyKey();
            s.Post.Json(new { name = "Zz owner only", storage = "freezer" }).ToUrl("/v1/pantries");
            s.StatusCodeShouldBe(201);
        });

        var own = await ListAsync(owner);
        var other = await ListAsync(stranger);

        own.Pantries.ShouldContain(p => p.Name == "Zz owner only" && p.Storage == "freezer");
        other.Pantries.ShouldNotContain(p => p.Name == "Zz owner only");
        own.Pantries.Select(p => p.Id).Intersect(other.Pantries.Select(p => p.Id)).ShouldBeEmpty();
    }
}
