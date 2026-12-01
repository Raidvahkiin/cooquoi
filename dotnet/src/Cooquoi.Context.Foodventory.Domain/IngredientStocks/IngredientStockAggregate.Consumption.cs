using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

public sealed partial class IngredientStockAggregate
{
    /// <summary>FV7: consumes <paramref name="amount"/> from the items of <paramref name="pantryId"/> (all when none), earliest expiry first.</summary>
    public ConsumptionResult ConsumeFromStock(Quantity amount, PantryId? pantryId, FoodpediaFacts facts)
    {
        // a stock whose items are all gone holds nothing: not found, not a shortfall
        if (_items.Count == 0)
        {
            throw CommonError.NotFound.ToException(("resource", "IngredientStock"), ("id", IngredientId));
        }

        return ConsumeFrom(_items.Where(item => pantryId is null || item.PantryId == pantryId), amount, facts);
    }

    /// <summary>FV7 on one item: a quantity beyond its remaining consumes it all and reports the shortfall.</summary>
    public ConsumptionResult ConsumeItem(StockItemId itemId, Quantity amount, FoodpediaFacts facts) =>
        ConsumeFrom([Find(itemId)], amount, facts);

    private ConsumptionResult ConsumeFrom(IEnumerable<StockItemEntity> candidates, Quantity amount, FoodpediaFacts facts)
    {
        var plan = StockConsumption.Prepare(candidates, amount, facts, Conversions)
            ?? throw IngredientStockError.UnitNotConvertible.ToException(("ingredientId", IngredientId), ("unit", amount.Unit.Code));

        foreach (var (step, index) in plan.Steps.Select((step, index) => (step, index)))
        {
            var item = step.Item;
            if (step.Depleted)
            {
                // FV5
                _items.Remove(item);
            }
            else
            {
                item.Reduce(step.Taken, StockNormalizer.Normalize(item.Remaining - step.Taken, item.Entered.Unit, facts, Conversions));
            }

            var shortfall = index == plan.Steps.Count - 1 ? plan.Shortfall : null;
            Raise(new StockItemConsumedDomainEvent(Id, item.Id, step.Taken, item.Entered.Unit, shortfall));
        }

        AfterTotalChanged();
        return plan.ToResult();
    }

    /// <summary>The unit the item was entered in.</summary>
    public Unit EnteredUnitOf(StockItemId itemId) => Find(itemId).Entered.Unit;
}
