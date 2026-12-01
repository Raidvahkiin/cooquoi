using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

public sealed partial class IngredientStockAggregate
{
    /// <summary>The household's own ratios, applied before Foodpedia defaults (FV6, FV11).</summary>
    public HouseholdConversionTable Conversions { get; private set; } = HouseholdConversionTable.Empty;

    /// <summary>
    /// FV11: defines or replaces the household conversion of its unit, then re-normalizes every item (FV6).
    /// <paramref name="facts"/> carries the Foodpedia defaults of every unit the items were entered in.
    /// </summary>
    public void DefineConversion(HouseholdConversion conversion, FoodpediaFacts facts)
    {
        var table = Conversions.Define(conversion, BaseUnit);
        if (Conversions.Items.Contains(conversion))
        {
            return;
        }

        Conversions = table;
        Renormalize(facts);
        Raise(new HouseholdConversionDefinedDomainEvent(Id, conversion.Unit, conversion.UnitAmount, conversion.BaseAmount));
        AfterTotalChanged();
    }

    /// <summary>Removes the household conversion of <paramref name="unit"/>, if any, and re-normalizes (FV6): Foodpedia defaults apply again.</summary>
    public void RemoveConversion(Unit unit, FoodpediaFacts facts)
    {
        if (Conversions.Items.All(item => item.Unit != unit))
        {
            return;
        }

        Conversions = Conversions.Remove(unit);
        Renormalize(facts);
        Raise(new HouseholdConversionRemovedDomainEvent(Id, unit));
        AfterTotalChanged();
    }

    /// <summary>FV6: re-normalizes after a Foodpedia conversion change, with defaults for every unit the items were entered in.</summary>
    public void ApplyFoodpediaConversions(FoodpediaFacts facts)
    {
        Renormalize(facts);
        AfterTotalChanged();
    }

    /// <summary>FV6: recomputed from what remains in the entered unit, so it is exact.</summary>
    private void Renormalize(FoodpediaFacts facts)
    {
        foreach (var item in _items)
        {
            item.Renormalize(StockNormalizer.Normalize(item.Remaining, item.Entered.Unit, facts, Conversions));
        }
    }
}
