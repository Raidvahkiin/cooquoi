using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Cooquoi.Context.Market.Tests.Persistence;

public sealed class ProductPersistenceTests(ApiFixture api)
{
    [Fact]
    public async Task A_household_product_round_trips()
    {
        var household = Guid.NewGuid();
        var ingredient = Guid.NewGuid();
        var saved = await api.SaveAsync(SampleProducts.Milk(ingredient, household));

        await using var db = api.CreateDbContext();
        var loaded = await db.Products.AsNoTracking().SingleAsync(product => product.Id == saved.Id, TestContext.Current.CancellationToken);

        loaded.Scope.HouseholdId.ShouldBe(household);
        loaded.Name.Value.ShouldBe("Lait entier");
        loaded.Brand.ShouldBe("Auchan");
        loaded.IngredientId.ShouldBe(ingredient);
        loaded.PackSize.ShouldNotBeNull().Amount.ShouldBe(1m);
        loaded.PackSize.Unit.ShouldBe(Unit.Litre);
        loaded.Source.ShouldBe(saved.Source);
        loaded.IngredientRetired.ShouldBeFalse();
        (await db.Products.Where(product => product.Id == saved.Id).Select(product => EF.Property<string>(product, "SearchText"))
            .SingleAsync(TestContext.Current.CancellationToken)).ShouldBe("lait entier auchan");
    }

    [Fact]
    public async Task MK2_two_shared_products_cannot_hold_the_same_barcode()
    {
        var barcode = Random.Shared.NextInt64(10_000_000_000_000, 99_999_999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var first = await api.SaveAsync(SampleProducts.Milk(Guid.NewGuid()));
        var second = await api.SaveAsync(SampleProducts.Milk(Guid.NewGuid()));
        await using var db = api.CreateDbContext();
        var cancellationToken = TestContext.Current.CancellationToken;
        // household products may share a barcode; no command makes a product shared or sets a barcode yet (scan epic)
        await db.Database.ExecuteSqlAsync($"UPDATE market.products SET barcode = {barcode} WHERE id IN ({first.Id.Value}, {second.Id.Value})", cancellationToken);
        await db.Database.ExecuteSqlAsync($"UPDATE market.products SET household_id = NULL WHERE id = {first.Id.Value}", cancellationToken);

        var exception = await Should.ThrowAsync<PostgresException>(() =>
            db.Database.ExecuteSqlAsync($"UPDATE market.products SET household_id = NULL WHERE id = {second.Id.Value}", cancellationToken));

        exception.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        exception.ConstraintName.ShouldBe("ux_products_barcode_shared");
    }
}
