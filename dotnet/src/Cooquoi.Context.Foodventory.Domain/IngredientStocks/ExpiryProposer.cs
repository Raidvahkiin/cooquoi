using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>FV8: the expiry the system proposes for an item, from the effective kind, its storage and the Foodpedia shelf life.</summary>
public static class ExpiryProposer
{
    /// <summary>
    /// A manual expiry is kept; otherwise a proposal is (re)computed for <paramref name="storage"/>, possibly none.
    /// Only <c>estimated</c> is proposed: <c>printed</c> is asked, <c>longLife</c> needs none.
    /// </summary>
    public static Expiry? Propose(Expiry? current, ExpiryKind kind, StorageType? storage, DateOnly addedOn, FoodpediaFacts facts, RememberedShelfLives remembered)
    {
        if (current is { Source: ExpirySource.Manual })
        {
            return current;
        }

        if (kind != ExpiryKind.Estimated)
        {
            return null;
        }

        // the remembered shelf life of the storage (FV15) comes first, then the Foodpedia one when the storage is none or recommended
        var storageMatches = storage is null || storage == facts.RecommendedStorage;
        var days = storage is { } where ? remembered.DaysFor(where) : null;
        days ??= storageMatches ? facts.ShelfLifeDays : null;
        return days is { } value ? new Expiry(addedOn.AddDays(value), ExpirySource.Proposed) : null;
    }
}
