using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>Low and over levels in the base unit, each optional: low stock when total &lt; low, overstock when total &gt; over.</summary>
public sealed record Threshold
{
    public Threshold(decimal? low, decimal? over)
    {
        // FV10
        Ensure.That(
            low is null or >= 0 && over is null or >= 0 && (low is null || over is null || over > low),
            IngredientStockError.InvalidThreshold,
            ("low", low),
            ("over", over));
        Low = low;
        Over = over;
    }

    public decimal? Low { get; }
    public decimal? Over { get; }

    /// <summary>FV12: the level of <paramref name="total"/>, items with no pantry included.</summary>
    public StockLevel LevelOf(decimal total) =>
        total < Low ? StockLevel.Low
        : total > Over ? StockLevel.Over
        : StockLevel.Ok;
}
