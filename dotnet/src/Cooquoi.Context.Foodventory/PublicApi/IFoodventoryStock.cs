using Cooquoi.Context.Foodventory.Persistence.Projections;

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

    /// <summary>
    /// S1 as a published command (ADR 0026): adds the lines with no pantry, once per <paramref name="sourceRef"/> (FV14), saves itself and returns the stocks of the ingredients.
    /// A failing line (unknown or retired ingredient, invalid amount) throws and saves nothing.
    /// </summary>
    Task<IReadOnlyList<StockState>> RestockAsync(
        Guid householdId, DateOnly occurredOn, IReadOnlyList<RestockLine> lines, string source, Guid sourceRef, CancellationToken cancellationToken);
}

/// <summary>One line of a published restock; <paramref name="Unit"/> is a contract unit code.</summary>
public sealed record RestockLine(Guid IngredientId, decimal Amount, string Unit, DateOnly? Expiry = null);
