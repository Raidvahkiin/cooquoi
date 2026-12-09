using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Domain.Pantries;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Platform.OpenApi;

namespace Cooquoi.Context.Foodventory.Persistence.Projections;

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
