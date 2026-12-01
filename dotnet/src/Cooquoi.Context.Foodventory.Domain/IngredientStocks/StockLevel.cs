namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>Where the total stands against the threshold (FV12).</summary>
public enum StockLevel
{
    NoThreshold,
    Ok,
    Low,
    Over,
}
