using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Domain.Pantries;
using Cooquoi.Context.Foodventory.PublicApi;

namespace Cooquoi.Context.Foodventory.Persistence.Projections;

/// <summary>Builds the published <see cref="StockState"/> from an IngredientStock aggregate.</summary>
internal static class StockStates
{
    internal static StockState From(IngredientStockAggregate stock, FoodpediaFacts facts, IReadOnlyList<PantryAggregate> pantries, int stockVersion) =>
        new(stockVersion, [.. stock.Items.Select(item => StockItemViews.From(item, stock, facts, pantries, stockVersion))]);

    /// <summary>The version once saved: a command that raised no domain event (a no-op) leaves it unchanged.</summary>
    internal static int VersionAfterSave(IngredientStockAggregate stock) => (int)stock.Version + (stock.DomainEvents.Count == 0 ? 0 : 1);
}
