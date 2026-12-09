using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Market.Tests.Features.SaveProducts;

public sealed class SaveProductsEndpointTests(ApiFixture api)
{
    private async Task<(string Name, long Version)> ReadAsync(Guid id)
    {
        await using var db = api.CreateDbContext();
        var product = await db.Products.AsNoTracking().SingleAsync(p => p.Id == new ProductId(id), TestContext.Current.CancellationToken);
        return (product.Name.Value, product.Version);
    }

    [Fact]
    public async Task A_batch_of_new_products_is_saved_in_order_and_answers_each_version()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.EggAsync();
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());

        var result = await api.SaveAsync(subject, 200,
            new { id = a, name = " Oeufs ", brand = "Auchan", ingredientId = egg, packSize = new { amount = 6, unit = "piece" } },
            new { id = b, name = "Sel" });

        var saved = (await result.JsonAsync()).GetProperty("products");
        saved[0].GetProperty("id").GetGuid().ShouldBe(a);
        saved[1].GetProperty("id").GetGuid().ShouldBe(b);
        saved[0].GetProperty("version").GetInt64().ShouldBe((await ReadAsync(a)).Version);
        (await ReadAsync(a)).Name.ShouldBe("Oeufs");
    }

    [Fact]
    public async Task MK1_a_blank_name_and_more_than_50_products_are_400_and_a_replayed_id_is_409()
    {
        var subject = await api.NewUserAsync();
        var id = Guid.NewGuid();

        await (await api.SaveAsync(subject, 400, new { id, name = "  " })).ShouldBeProblemAsync(400, "common.validation");
        await (await api.SaveAsync(subject, 400, [.. Enumerable.Range(0, 51).Select(i => (object)new { id = Guid.NewGuid(), name = $"P{i}" })]))
            .ShouldBeProblemAsync(400, "common.validation");

        await api.SaveAsync(subject, 200, new { id, name = "Sel" });
        await (await api.SaveAsync(subject, 409, new { id, name = "Sel" })).ShouldBeProblemAsync(409, "common.alreadyExists");
        (await ReadAsync(id)).Version.ShouldBe(0);
    }

    [Fact]
    public async Task MK3_a_pack_size_needs_an_ingredient_and_a_unit_it_knows()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.EggAsync();

        await (await api.SaveAsync(subject, 422, new { id = Guid.NewGuid(), name = "X", packSize = new { amount = 1, unit = "l" } }))
            .ShouldBeProblemAsync(422, "market.packSizeNeedsIngredient");
        await (await api.SaveAsync(subject, 422, new { id = Guid.NewGuid(), name = "X", ingredientId = egg, packSize = new { amount = 1, unit = "ml" } }))
            .ShouldBeProblemAsync(422, "market.unitNotKnownForIngredient");
        await api.SaveAsync(subject, 404, new { id = Guid.NewGuid(), name = "X", ingredientId = Guid.NewGuid() });
    }

    [Fact]
    public async Task MK10_an_edit_with_the_current_version_applies_and_a_stale_one_is_412()
    {
        var subject = await api.NewUserAsync();
        var (id, other) = (Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200, new { id, name = "Lait" });

        var edited = await api.SaveAsync(subject, 200, new { id, version = 0, name = "Lait entier" }, new { id = other, name = "Beurre" });

        (await ReadAsync(id)).ShouldBe(("Lait entier", 1));
        (await edited.JsonAsync()).GetProperty("products")[0].GetProperty("version").GetInt64().ShouldBe(1);
        (await ReadAsync(other)).Name.ShouldBe("Beurre");
        await (await api.SaveAsync(subject, 412, new { id, version = 0, name = "Lait demi" })).ShouldBeProblemAsync(412, "common.versionMismatch");
        (await ReadAsync(id)).Name.ShouldBe("Lait entier");
    }

    [Fact]
    public async Task MK4_a_retired_ingredient_cannot_be_newly_linked_but_an_already_linked_one_stays()
    {
        var subject = await api.NewUserAsync();
        var (linked, id) = (await api.NewIngredientAsync(), Guid.NewGuid());
        await api.SaveAsync(subject, 200, new { id, name = "Poisson", ingredientId = linked });
        await api.RetireAsync(linked);

        await (await api.SaveAsync(subject, 422, new { id = Guid.NewGuid(), name = "Autre", ingredientId = linked }))
            .ShouldBeProblemAsync(422, "market.ingredientRetired");
        await api.SaveAsync(subject, 200, new { id, version = 0, name = "Poisson frais", ingredientId = linked });

        (await ReadAsync(id)).Name.ShouldBe("Poisson frais");
        await api.SaveAsync(subject, 422, new { id = Guid.NewGuid(), name = "Neuf", ingredientId = await api.NewIngredientAsync(retired: true) });
    }

    [Fact]
    public async Task MK6_a_shared_product_is_422_and_another_households_is_404()
    {
        var subject = await api.NewUserAsync();
        var shared = Guid.NewGuid();
        await api.SaveAsync(subject, 200, new { id = shared, name = "Partagé" });
        await api.MakeSharedAsync(shared);

        await (await api.SaveAsync(subject, 422, new { id = shared, version = 0, name = "Mien" })).ShouldBeProblemAsync(422, "market.productNotEditable");

        var mine = Guid.NewGuid();
        await api.SaveAsync(await api.NewUserAsync(), 200, new { id = mine, name = "Autre" });
        await api.SaveAsync(subject, 404, new { id = mine, version = 0, name = "Volé" });
    }
}
