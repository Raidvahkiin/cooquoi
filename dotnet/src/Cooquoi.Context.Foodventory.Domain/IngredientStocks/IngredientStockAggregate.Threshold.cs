using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

public sealed partial class IngredientStockAggregate
{
    public Threshold? Threshold { get; private set; }

    /// <summary>The total against the threshold, re-evaluated after every change of either (FV12).</summary>
    public StockLevel Level { get; private set; }

    /// <summary>FV10: sets the threshold; none (or no level at all) clears it.</summary>
    public void SetThreshold(Threshold? threshold)
    {
        threshold = threshold is { Low: null, Over: null } ? null : threshold;
        if (threshold == Threshold)
        {
            return;
        }

        Threshold = threshold;
        Raise(new StockThresholdSetDomainEvent(Id, threshold?.Low, threshold?.Over));
        AfterTotalChanged();
    }

    /// <summary>FV12: re-evaluates the level; raises only when it changes, so a no-op raises nothing.</summary>
    private void AfterTotalChanged()
    {
        var was = Level;
        Level = Threshold?.LevelOf(Total) ?? StockLevel.NoThreshold;
        if (Level == was)
        {
            return;
        }

        if (was == StockLevel.Low || Level == StockLevel.Low)
        {
            Raise(new StockRunningLowDomainEvent(Id, IngredientId, Level, Total));
        }

        if (was == StockLevel.Over || Level == StockLevel.Over)
        {
            Raise(new StockOverstockedDomainEvent(Id, IngredientId, Level, Total));
        }
    }
}
