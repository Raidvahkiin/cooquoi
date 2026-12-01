using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

/// <summary>The threshold was set, or cleared when both levels are null (FV10).</summary>
public sealed record StockThresholdSetDomainEvent(
    IngredientStockId IngredientStockId, decimal? Low, decimal? Over) : IDomainEvent;
