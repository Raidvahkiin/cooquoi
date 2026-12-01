using Cooquoi.Context.Foodpedia.PublicApi.Events;
using Cooquoi.Context.Foodventory.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace Cooquoi.Context.Foodventory.Integration;

/// <summary>FV6: re-normalizes every household's IngredientStock aggregate of the ingredient with the fresh Foodpedia conversions.</summary>
public static class FoodpediaConversionDefinedHandler
{
    [Transactional(typeof(FoodventoryDbContext))] // the facts provider also reaches the Foodpedia DbContext
    public static async Task Handle(
        ConversionDefinedEvent defined, FoodventoryDbContext db, FoodpediaFactsProvider foodpedia, CancellationToken cancellationToken)
    {
        var stocks = await db.IngredientStocks.Where(stock => stock.IngredientId == defined.IngredientId).ToListAsync(cancellationToken);
        var units = stocks.SelectMany(stock => stock.Items.Select(item => item.Entered.Unit)).Distinct().ToList();
        var facts = await foodpedia.GetAsync([defined.IngredientId], units, cancellationToken);
        if (!facts.TryGetValue(defined.IngredientId, out var fresh))
        {
            return;
        }

        foreach (var stock in stocks)
        {
            stock.ApplyFoodpediaConversions(fresh);
        }
    }
}
