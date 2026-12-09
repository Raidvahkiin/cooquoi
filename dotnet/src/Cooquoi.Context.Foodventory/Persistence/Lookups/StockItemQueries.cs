using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Raidvahkiin.Ddd.EntityFrameworkCore.Sorting;

namespace Cooquoi.Context.Foodventory.Persistence.Lookups;

/// <summary>Q2 and Q5 read side (ADR 0024): table rows, never aggregates, scoped to the household (FV2).</summary>
internal static class StockItemQueries
{
    /// <summary>No <c>name</c> key: names live in Foodpedia's schema, so SQL cannot sort by them.</summary>
    public static readonly SortMap<StockItemRow> Sorts = new SortMap<StockItemRow>()
        .Add("expiry", row => row.ExpiresOn)
        .Add("added", row => row.AddedOn);

    /// <summary>Long-life items never expire in the sense of Q5 and the stock summary.</summary>
    public static IQueryable<StockItemRow> NotLongLife(this IQueryable<StockItemRow> rows) =>
        rows.Where(row => row.ExpiryKind != ExpiryKind.LongLife);

    public static IQueryable<StockItemRow> ExpiringBy(this IQueryable<StockItemRow> rows, DateOnly last) =>
        rows.NotLongLife().Where(row => row.ExpiresOn <= last);

    public static IQueryable<StockItemRow> Rows(FoodventoryDbContext db, Guid householdId) =>
        db.IngredientStocks.AsNoTracking()
            .Where(stock => stock.HouseholdId == householdId)
            .SelectMany(stock => stock.Items, (stock, item) => new StockItemRow
            {
                Id = item.Id,
                IngredientId = stock.IngredientId,
                EnteredAmount = item.Entered.Amount,
                EnteredUnit = item.Entered.Unit,
                Remaining = item.Remaining,
                Normalized = item.Normalized,
                BaseUnit = stock.BaseUnit,
                PantryId = item.PantryId,
                ExpiresOn = item.Expiry == null ? null : item.Expiry.Date,
                ExpirySource = item.Expiry == null ? null : item.Expiry.Source,
                ExpiryKind = stock.ExpiryKindOverride ?? stock.ExpiryKind,
                AddedOn = item.AddedOn,
                StockVersion = stock.Version,
            });

    /// <summary>Sorts and pages the rows, then names them in the context's locale (one Foodpedia call for the page).</summary>
    public static async Task<Paged<StockItemView>> ToViewPageAsync(
        this IQueryable<StockItemRow> rows,
        IReadOnlyList<string> sort,
        PageRequest page,
        (FoodventoryDbContext Db, Guid HouseholdId, FoodpediaFactsProvider Foodpedia, Locale Locale) context,
        CancellationToken cancellationToken)
    {
        var paged = await Sorts.Apply(rows, sort, row => row.Id).ToPageAsync(page, cancellationToken);
        var facts = await context.Foodpedia.GetAsync([.. paged.Items.Select(row => row.IngredientId).Distinct()], [], cancellationToken, context.Locale);
        var pantries = await context.Db.Pantries.ListForHouseholdAsync(context.HouseholdId, cancellationToken);
        return paged.Map(row => StockItemViews.From(row, FactsOrRetired(facts, row.IngredientId, row.BaseUnit, row.ExpiryKind), pantries));
    }

    /// <summary>An ingredient Foodpedia no longer knows reads as retired, named by its id, instead of failing the page.</summary>
    internal static FoodpediaFacts FactsOrRetired(
        IReadOnlyDictionary<Guid, FoodpediaFacts> facts, Guid ingredientId, Unit baseUnit, ExpiryKind expiryKind) =>
        facts.TryGetValue(ingredientId, out var known)
            ? known
            : new FoodpediaFacts(ingredientId, Active: false, baseUnit, expiryKind, null, null, new Dictionary<Unit, decimal>(), ingredientId.ToString());
}
