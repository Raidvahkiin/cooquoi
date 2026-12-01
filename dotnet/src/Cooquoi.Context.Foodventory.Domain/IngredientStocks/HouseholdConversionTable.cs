using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>A household's conversions for one ingredient: at most one per unit, none a universal conversion could replace (FV11).</summary>
public sealed class HouseholdConversionTable : IEquatable<HouseholdConversionTable>
{
    public static readonly HouseholdConversionTable Empty = new([]);

    private HouseholdConversionTable(IReadOnlyList<HouseholdConversion> items) => Items = items;

    public IReadOnlyList<HouseholdConversion> Items { get; }

    /// <summary>Rebuilds a stored table; its conversions were checked when defined.</summary>
    public static HouseholdConversionTable Restore(IEnumerable<HouseholdConversion> items) => new([.. items]);

    /// <summary>Adds the conversion, replacing the one already defined for its unit.</summary>
    public HouseholdConversionTable Define(HouseholdConversion conversion, Unit baseUnit)
    {
        // FV11
        Ensure.That(
            !conversion.Unit.ConvertsUniversallyTo(baseUnit),
            IngredientStockError.ConversionNotNeeded,
            ("unit", conversion.Unit.Code),
            ("baseUnit", baseUnit.Code));
        return new HouseholdConversionTable([.. Items.Where(item => item.Unit != conversion.Unit), conversion]);
    }

    public HouseholdConversionTable Remove(Unit unit) => new([.. Items.Where(item => item.Unit != unit)]);

    /// <summary>
    /// The amount in the base unit through the conversion of <paramref name="unit"/>, else through a universal step to the unit
    /// of one of these conversions (<c>cup</c> → <c>ml</c> → <c>g</c>); <c>null</c> when none applies.
    /// </summary>
    public decimal? Normalize(decimal amount, Unit unit)
    {
        var conversion = Items.FirstOrDefault(item => item.Unit == unit)
            ?? Items.FirstOrDefault(item => unit.ConvertsUniversallyTo(item.Unit));
        return conversion is null
            ? null
            : StockNormalizer.ConvertUniversally(amount, unit, conversion.Unit) * conversion.BaseAmount / conversion.UnitAmount;
    }

    public bool Equals(HouseholdConversionTable? other) => other is not null && Items.SequenceEqual(other.Items);

    public override bool Equals(object? obj) => Equals(obj as HouseholdConversionTable);

    public override int GetHashCode() => Items.Aggregate(0, HashCode.Combine);
}
