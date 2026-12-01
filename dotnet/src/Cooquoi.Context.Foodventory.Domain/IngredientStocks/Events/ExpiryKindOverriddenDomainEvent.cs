using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

/// <summary>The household set its own expiry kind, or cleared it when <paramref name="Kind"/> is null.</summary>
public sealed record ExpiryKindOverriddenDomainEvent(IngredientStockId IngredientStockId, ExpiryKind? Kind) : IDomainEvent;
