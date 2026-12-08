namespace Cooquoi.Context.Foodventory.PublicApi;

/// <summary>The Foodventory context's published queries (ADR 0010 §1), resolved from DI by other contexts.</summary>
public interface IFoodventoryStock
{
    /// <summary>E02-OQ11: every ingredient the household holds or has a threshold for, with the amounts expiring by <paramref name="asOf"/> + <paramref name="expiringWithinDays"/> days.</summary>
    Task<StockSummary> GetStockSummaryAsync(
        Guid householdId, DateOnly asOf, int expiringWithinDays, CancellationToken cancellationToken);

    /// <summary>The summary entries of <paramref name="ingredientIds"/> the household holds or has a threshold for.</summary>
    Task<IReadOnlyList<StockSummaryEntry>> GetStockAsync(
        Guid householdId, IReadOnlyCollection<Guid> ingredientIds, DateOnly asOf, int expiringWithinDays, CancellationToken cancellationToken);
}
