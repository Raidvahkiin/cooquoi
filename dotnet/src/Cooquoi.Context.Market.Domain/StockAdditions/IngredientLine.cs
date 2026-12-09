using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>What the Market context passes to the Foodventory restock for one addition line.</summary>
public sealed record IngredientLine(Guid IngredientId, decimal Amount, Unit Unit)
{
    private static readonly Unit Pack = Unit.FromCode("pack")!;

    /// <summary>MK8: quantity × pack size in its unit, or quantity <c>pack</c> with no pack size; null for a product that reaches no stock (MK4).</summary>
    public static IngredientLine? For(ProductAggregate product, decimal quantity) =>
        product is { IngredientId: { } ingredientId, IngredientRetired: false }
            ? product.PackSize is { } packSize
                ? new IngredientLine(ingredientId, quantity * packSize.Amount, packSize.Unit)
                : new IngredientLine(ingredientId, quantity, Pack)
            : null;
}
