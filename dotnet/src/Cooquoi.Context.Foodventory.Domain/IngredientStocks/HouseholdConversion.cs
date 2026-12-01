using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>The household's own ratio: <see cref="UnitAmount"/> <see cref="Unit"/> = <see cref="BaseAmount"/> of the base unit.</summary>
public sealed record HouseholdConversion
{
    public HouseholdConversion(Unit unit, decimal unitAmount, decimal baseAmount)
    {
        // FV11
        Ensure.That(unitAmount > 0 && baseAmount > 0, IngredientStockError.InvalidConversionAmount, ("unit", unit.Code));
        Unit = unit;
        UnitAmount = unitAmount;
        BaseAmount = baseAmount;
    }

    public Unit Unit { get; }
    public decimal UnitAmount { get; }
    public decimal BaseAmount { get; }
}
