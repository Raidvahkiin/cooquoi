using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.StockAdditions;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Domain.Tests.StockAdditions;

public sealed class IngredientLineTests
{
    private static readonly Guid Milk = Guid.NewGuid();

    private static ProductAggregate Product(Guid? ingredientId, PackSize? packSize = null) =>
        ProductAggregate.CreateForHousehold(
            ProductId.New(),
            Guid.NewGuid(),
            new ProductDetails(new ProductName("Lait entier"), null, ingredientId, packSize),
            ProductSource.Household,
            ingredientId is null ? null : new LinkedIngredient(Milk, false, new HashSet<Unit> { Unit.Litre }));

    [Fact]
    public void MK8_the_amount_is_quantity_times_the_pack_size_in_its_unit() =>
        IngredientLine.For(Product(Milk, new PackSize(0.5m, Unit.Litre)), 3m).ShouldBe(new IngredientLine(Milk, 1.5m, Unit.Litre));

    [Fact]
    public void MK8_with_no_pack_size_the_amount_is_the_quantity_in_pack() =>
        IngredientLine.For(Product(Milk), 2m).ShouldBe(new IngredientLine(Milk, 2m, Unit.FromCode("pack")!));

    [Fact]
    public void MK4_a_product_with_no_ingredient_gives_no_line() =>
        IngredientLine.For(Product(null), 1m).ShouldBeNull();
}
