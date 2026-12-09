using System.Text.Json.Serialization;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Foodventory.PublicApi;

/// <summary>An IngredientStock aggregate after a write: its version (the ETag) and every item (R2: computed from the aggregate).</summary>
public sealed record StockState(int StockVersion, IReadOnlyList<StockItemView> Items);

public sealed record QuantityView(decimal Amount, [property: ContractCodes(typeof(Unit), nameof(Unit.All))] string Unit);

public sealed record ExpiryView(DateOnly Date, [property: ContractEnum<ExpirySource>] string Source);

/// <summary>One stock item as the API shows it; <paramref name="StockVersion"/> is the ETag of its IngredientStock aggregate.</summary>
public sealed record StockItemView(
    Guid Id,
    Guid IngredientId,
    string IngredientName,
    QuantityView Entered,
    QuantityView Remaining,
    [property: ContractEnum<ExpiryKind>] string ExpiryKind,
    bool ExpiryMissing,
    bool ExpiryUnusual,
    bool IngredientRetired,
    DateOnly AddedOn,
    int StockVersion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? PantryId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] QuantityView? Normalized = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExpiryView? Expiry = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? SuggestedPantryId = null);
