using Cooquoi.Context.Foodpedia.PublicApi.Events;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Platform.OpenApi;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Foodventory.Integration;

/// <summary>Updates the copied Foodpedia expiry kind of every household's IngredientStock aggregate of the ingredient; dates are untouched.</summary>
public static class FoodpediaExpiryKindChangedHandler
{
    public static async Task Handle(IngredientExpiryKindChangedEvent changed, FoodventoryDbContext db, CancellationToken cancellationToken)
    {
        var kind = ContractEnumNames.Parse<ExpiryKind>(changed.ExpiryKind);
        foreach (var stock in await db.IngredientStocks.Where(stock => stock.IngredientId == changed.IngredientId).ToListAsync(cancellationToken))
        {
            stock.ChangeFoodpediaExpiryKind(kind);
        }
    }
}
