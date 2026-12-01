using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Domain.Pantries;

namespace Cooquoi.Context.Foodventory.Persistence.Projections;

/// <summary>An IngredientStock aggregate after a write: its version (the ETag) and every item (R2: computed from the aggregate).</summary>
public sealed record StockState(int StockVersion, IReadOnlyList<StockItemView> Items)
{
    internal static StockState From(IngredientStockAggregate stock, FoodpediaFacts facts, IReadOnlyList<PantryAggregate> pantries, int stockVersion) =>
        new(stockVersion, [.. stock.Items.Select(item => StockItemViews.From(item, stock, facts, pantries, stockVersion))]);

    /// <summary>The version once saved: a command that raised no domain event (a no-op) leaves it unchanged.</summary>
    internal static int VersionAfterSave(IngredientStockAggregate stock) => (int)stock.Version + (stock.DomainEvents.Count == 0 ? 0 : 1);
}
