using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

/// <summary>Overstock entered or left: <paramref name="Level"/> is the level now (back to ok when no longer over) (FV12).</summary>
public sealed record StockOverstockedDomainEvent(
    IngredientStockId IngredientStockId, Guid IngredientId, StockLevel Level, decimal Total) : IDomainEvent;
