using Cooquoi.Context.Foodpedia.PublicApi.Events;
using Cooquoi.Context.Foodventory.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Foodventory.Integration;

/// <summary>FV3: flags every household's IngredientStock aggregate of the retired ingredient; the items stay.</summary>
public static class FoodpediaIngredientRetiredHandler
{
    public static async Task Handle(IngredientRetiredEvent retired, FoodventoryDbContext db, CancellationToken cancellationToken)
    {
        foreach (var stock in await db.IngredientStocks.Where(stock => stock.IngredientId == retired.IngredientId).ToListAsync(cancellationToken))
        {
            stock.MarkIngredientRetired();
        }
    }
}
