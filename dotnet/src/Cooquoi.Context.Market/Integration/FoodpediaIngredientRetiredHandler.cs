using Cooquoi.Context.Foodpedia.PublicApi.Events;
using Cooquoi.Context.Market.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Market.Integration;

/// <summary>R3: flags every Product aggregate linked to the retired ingredient; the products stay.</summary>
public static class FoodpediaIngredientRetiredHandler
{
    public static async Task Handle(IngredientRetiredEvent retired, MarketDbContext db, CancellationToken cancellationToken)
    {
        foreach (var product in await db.Products.Where(product => product.IngredientId == retired.IngredientId).ToListAsync(cancellationToken))
        {
            product.MarkIngredientRetired();
        }
    }
}
