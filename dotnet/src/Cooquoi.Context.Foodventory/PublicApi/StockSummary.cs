using System.Text.Json.Serialization;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Foodventory.PublicApi;

/// <summary>The household's stock as Planning reads it (E02-OQ11). <paramref name="StateHash"/> is the stock part of the suggestion cache key.</summary>
public sealed record StockSummary(string StateHash, DateOnly AsOf, IReadOnlyList<StockSummaryEntry> Ingredients);

/// <summary>
/// One ingredient with stock or a threshold. Amounts are in the base unit; <paramref name="State"/> is the stored level (ADR 0024 R2).
/// <paramref name="ExpiringAmount"/> and <paramref name="UnknownExpiryAmount"/> never count <c>longLife</c> stock.
/// </summary>
public sealed record StockSummaryEntry(
    Guid IngredientId,
    string Code,
    [property: ContractCodes(typeof(Unit), nameof(Unit.BaseUnits))] string BaseUnit,
    [property: ContractEnum<ExpiryKind>] string ExpiryKind,
    decimal Total,
    decimal ExpiringAmount,
    decimal UnknownExpiryAmount,
    IReadOnlyList<StockSummaryUnnormalized> Unnormalized,
    [property: ContractEnum<StockLevel>] string State,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateOnly? EarliestExpiry = null);

/// <summary>An amount without a conversion to the base unit: flagged, never summed.</summary>
public sealed record StockSummaryUnnormalized(
    decimal Amount,
    [property: ContractCodes(typeof(Unit), nameof(Unit.All))] string Unit,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateOnly? Expiry = null);
