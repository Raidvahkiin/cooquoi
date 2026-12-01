using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

/// <summary>The household defined or replaced its conversion of <paramref name="Unit"/> (FV11).</summary>
public sealed record HouseholdConversionDefinedDomainEvent(
    IngredientStockId IngredientStockId, Unit Unit, decimal UnitAmount, decimal BaseAmount) : IDomainEvent;
