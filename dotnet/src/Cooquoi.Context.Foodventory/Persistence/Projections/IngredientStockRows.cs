using System.Text.Json.Serialization;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence.Lookups;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Raidvahkiin.Ddd.EntityFrameworkCore.Sorting;

namespace Cooquoi.Context.Foodventory.Persistence.Projections;

/// <summary>One ingredient with stock, summarised over its whole IngredientStock aggregate (Q3, Q6).</summary>
public sealed record IngredientStockView(
    Guid IngredientId,
    string IngredientName,
    [property: ContractCodes(typeof(Unit), nameof(Unit.BaseUnits))] string BaseUnit,
    decimal Total,
    IReadOnlyList<QuantityView> Unnormalized,
    int MissingExpiryCount,
    [property: ContractEnum<StockLevel>] string State,
    [property: ContractEnum<ExpiryKind>] string ExpiryKind,
    bool IngredientRetired,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateOnly? EarliestExpiry = null);

/// <summary>An <c>ingredient_stocks</c> row with its items summed in SQL (ADR 0024); <see cref="ExpiryKind"/> is the effective kind.</summary>
internal sealed class IngredientStockRow
{
    public required Guid IngredientId { get; init; }
    public required Unit BaseUnit { get; init; }

    /// <summary>R2: <c>SUM(normalized_amount)</c>, unnormalized items counting as 0.</summary>
    public required decimal Total { get; init; }

    public DateOnly? EarliestExpiry { get; init; }
    public required int MissingExpiryCount { get; init; }

    /// <summary>The stored <c>level</c> column, never recomputed from the threshold (R2).</summary>
    public required StockLevel Level { get; init; }

    public required ExpiryKind ExpiryKind { get; init; }
}

internal static class IngredientStockRows
{
    /// <summary>No <c>name</c> key: names live in Foodpedia's schema, so SQL cannot sort by them.</summary>
    public static readonly SortMap<IngredientStockRow> Sorts = new SortMap<IngredientStockRow>()
        .Add("total", row => row.Total)
        .Add("expiry", row => row.EarliestExpiry);

    /// <summary>The household's stocks (FV2), untracked.</summary>
    public static IQueryable<IngredientStockAggregate> Scope(FoodventoryDbContext db, Guid householdId) =>
        db.IngredientStocks.AsNoTracking().Where(stock => stock.HouseholdId == householdId);

    public static IQueryable<IngredientStockRow> Project(this IQueryable<IngredientStockAggregate> stocks) =>
        stocks.Select(stock => new IngredientStockRow
        {
            IngredientId = stock.IngredientId,
            BaseUnit = stock.BaseUnit,
            Total = stock.Items.Sum(item => item.Normalized ?? 0m),
            EarliestExpiry = stock.Items.Min(item => item.Expiry == null ? (DateOnly?)null : item.Expiry.Date),
            MissingExpiryCount = (stock.ExpiryKindOverride ?? stock.ExpiryKind) == ExpiryKind.LongLife
                ? 0
                : stock.Items.Count(item => item.Expiry == null),
            Level = stock.Level,
            ExpiryKind = stock.ExpiryKindOverride ?? stock.ExpiryKind,
        });

    /// <summary>Sorts and pages the rows, then names them in the context's locale and lists the unnormalized items of the page.</summary>
    public static async Task<Paged<IngredientStockView>> ToViewPageAsync(
        this IQueryable<IngredientStockRow> rows,
        IReadOnlyList<string> sort,
        PageRequest page,
        (FoodventoryDbContext Db, Guid HouseholdId, FoodpediaFactsProvider Foodpedia, Locale Locale) context,
        CancellationToken cancellationToken)
    {
        var paged = await Sorts.Apply(rows, sort, row => row.IngredientId).ToPageAsync(page, cancellationToken);
        var ids = paged.Items.Select(row => row.IngredientId).ToList();
        var facts = await context.Foodpedia.GetAsync(ids, [], cancellationToken, context.Locale);
        var unnormalized = (await StockItemQueries.Rows(context.Db, context.HouseholdId)
                .Where(item => ids.Contains(item.IngredientId) && item.Normalized == null)
                .Select(item => new { item.IngredientId, item.EnteredUnit, item.Remaining })
                .ToListAsync(cancellationToken))
            .GroupBy(item => (item.IngredientId, item.EnteredUnit))
            .ToLookup(group => group.Key.IngredientId, group => new QuantityView(group.Sum(item => item.Remaining), group.Key.EnteredUnit.Code));
        return paged.Map(row => From(row, StockItemQueries.FactsOrRetired(facts, row.IngredientId, row.BaseUnit, row.ExpiryKind), [.. unnormalized[row.IngredientId]]));
    }

    private static IngredientStockView From(IngredientStockRow row, FoodpediaFacts facts, IReadOnlyList<QuantityView> unnormalized) =>
        new(
            row.IngredientId,
            facts.Name,
            row.BaseUnit.Code,
            row.Total,
            unnormalized,
            row.MissingExpiryCount,
            ContractEnumNames.ToCode(row.Level),
            ContractEnumNames.ToCode(row.ExpiryKind),
            !facts.Active,
            row.EarliestExpiry);
}
