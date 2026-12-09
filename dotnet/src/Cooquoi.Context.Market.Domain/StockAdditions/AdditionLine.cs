using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>One recorded line: the ingredient line it produced (MK8), or why it is not stocked (MK4).</summary>
public sealed record AdditionLine(
    ProductId ProductId, decimal Quantity, DateOnly? Expiry, IngredientLine? IngredientLine, NotStockedReason? NotStocked);
