using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>The remembered shelf lives of one ingredient: at most one per storage, the last learned wins (FV15).</summary>
public sealed class RememberedShelfLives
{
    public static readonly RememberedShelfLives Empty = new([]);

    private RememberedShelfLives(IReadOnlyList<RememberedShelfLife> items) => Items = items;

    public IReadOnlyList<RememberedShelfLife> Items { get; }

    /// <summary>Rebuilds a stored set; its values were checked when learned.</summary>
    public static RememberedShelfLives Restore(IEnumerable<RememberedShelfLife> items) => new([.. items]);

    public int? DaysFor(StorageType storage) => Items.FirstOrDefault(item => item.Storage == storage)?.Days;

    /// <summary>
    /// FV15: learns from a typed expiry at put-away. Only for an effective kind <c>estimated</c>, a storage, and days &gt; 0
    /// (expiry − <paramref name="addedOn"/>); false when nothing is learned or the value is already remembered.
    /// </summary>
    public bool TryLearn(ExpiryKind effectiveKind, DateOnly? expiry, StorageType? storage, DateOnly addedOn, out RememberedShelfLives learned, out RememberedShelfLife shelfLife)
    {
        learned = this;
        shelfLife = null!;
        if (effectiveKind != ExpiryKind.Estimated || expiry is not { } date || storage is not { } where)
        {
            return false;
        }

        var days = date.DayNumber - addedOn.DayNumber;
        if (days <= 0 || DaysFor(where) == days)
        {
            return false;
        }

        shelfLife = new RememberedShelfLife(where, days);
        learned = new RememberedShelfLives([.. Items.Where(item => item.Storage != where), shelfLife]);
        return true;
    }
}
