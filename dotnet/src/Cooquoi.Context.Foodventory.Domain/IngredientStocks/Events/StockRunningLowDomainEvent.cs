using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

/// <summary>Low stock entered or left: <paramref name="Level"/> is the level now (back to ok when no longer low) (FV12).</summary>
public sealed record StockRunningLowDomainEvent(
    IngredientStockId IngredientStockId, Guid IngredientId, StockLevel Level, decimal Total) : IDomainEvent;
