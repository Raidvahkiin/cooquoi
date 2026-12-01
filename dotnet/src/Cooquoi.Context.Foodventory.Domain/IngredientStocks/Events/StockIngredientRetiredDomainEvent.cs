using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

/// <summary>The Foodpedia ingredient of this stock was retired; the items stay, flagged.</summary>
public sealed record StockIngredientRetiredDomainEvent(IngredientStockId IngredientStockId, Guid IngredientId) : IDomainEvent;
