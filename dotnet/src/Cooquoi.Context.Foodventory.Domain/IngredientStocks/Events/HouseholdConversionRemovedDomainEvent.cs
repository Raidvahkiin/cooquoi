using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

/// <summary>The household removed its conversion of <paramref name="Unit"/>.</summary>
public sealed record HouseholdConversionRemovedDomainEvent(
    IngredientStockId IngredientStockId, Unit Unit) : IDomainEvent;
