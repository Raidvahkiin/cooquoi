using Cooquoi.Context.Market.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Market.Persistence.Lookups;

/// <summary>MK6: the products a household can see (its own and the shared ones); another household's product is never loaded.</summary>
public static class VisibleProductLookup
{
    public static async Task<IReadOnlyDictionary<ProductId, ProductAggregate>> LoadAsync(
        MarketDbContext db, Guid householdId, IReadOnlyCollection<ProductId> ids, CancellationToken cancellationToken) =>
        await db.Products
            .Where(product => ids.Contains(product.Id) && (product.Scope.HouseholdId == householdId || product.Scope.HouseholdId == null))
            .ToDictionaryAsync(product => product.Id, cancellationToken);
}
