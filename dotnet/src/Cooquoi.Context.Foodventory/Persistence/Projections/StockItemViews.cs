using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Domain.Pantries;
using System.Text.Json.Serialization;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Foodventory.Persistence.Projections;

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

public static class StockItemViews
{
    /// <summary>
    /// <paramref name="stockVersion"/> is the version once saved (the response is built before the save).
    /// <paramref name="pantries"/> are the household's, in suggestion order.
    /// </summary>
    internal static StockItemView From(
        StockItemEntity item, IngredientStockAggregate stock, FoodpediaFacts facts, IReadOnlyList<PantryAggregate> pantries, int stockVersion) =>
        From(StockItemRow.From(item, stock, stockVersion), facts, pantries);

    /// <summary>The one place a <see cref="StockItemView"/> is built: writes (from the aggregate) and reads (from table rows) agree (R2).</summary>
    internal static StockItemView From(StockItemRow row, FoodpediaFacts facts, IReadOnlyList<PantryAggregate> pantries)
    {
        var unit = row.EnteredUnit.Code;
        return new StockItemView(
            row.Id.Value,
            row.IngredientId,
            facts.Name,
            new QuantityView(row.EnteredAmount, unit),
            new QuantityView(row.Remaining, unit),
            ContractEnumNames.ToCode(row.ExpiryKind),
            row.ExpiresOn is null && row.ExpiryKind != ExpiryKind.LongLife,
            // shortcut: the unusual-date hint is not computed yet, so never set; upgrade when open question E02-OQ8 (`expiryUnusual`) is decided
            ExpiryUnusual: false,
            !facts.Active,
            row.AddedOn,
            (int)row.StockVersion,
            row.PantryId?.Value,
            row.Normalized is { } normalized ? new QuantityView(normalized, row.BaseUnit.Code) : null,
            row is { ExpiresOn: { } date, ExpirySource: { } source } ? new ExpiryView(date, ContractEnumNames.ToCode(source)) : null,
            // the household's first Pantry aggregate whose storage is the recommended one
            row.PantryId is null && facts.RecommendedStorage is { } storage
                ? pantries.FirstOrDefault(pantry => pantry.Storage == storage)?.Id.Value
                : null);
    }
}
