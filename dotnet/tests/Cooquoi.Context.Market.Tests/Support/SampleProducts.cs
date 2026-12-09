using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Tests.Support;

internal static class SampleProducts
{
    private static readonly IReadOnlySet<Unit> MilkUnits = new HashSet<Unit> { Unit.Millilitre, Unit.Litre };

    public static ProductAggregate Milk(Guid ingredientId, Guid? householdId = null) =>
        ProductAggregate.CreateForHousehold(
            ProductId.New(),
            householdId ?? Guid.NewGuid(),
            new ProductDetails(new ProductName("Lait entier"), "Auchan", ingredientId, new PackSize(1m, Unit.Litre)),
            ProductSource.Household,
            new LinkedIngredient(ingredientId, false, MilkUnits));

    public static async Task<ProductAggregate> SaveAsync(this ApiFixture api, ProductAggregate product)
    {
        await using MarketDbContext db = api.CreateDbContext();
        db.Products.Add(product);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return product;
    }
}
