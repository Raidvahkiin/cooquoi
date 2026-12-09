using Cooquoi.Context.Market.Domain.ProductHistories;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Features.SearchProducts;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd.EntityFrameworkCore.Sorting;

namespace Cooquoi.Context.Market.Features.ListProductHistory;

/// <summary>Projection the history sorts and pages in SQL: the history counters and the product's own columns.</summary>
internal sealed class HistoryRow
{
    public required ProductHistoryId Id { get; init; }
    public required DateOnly LastAddedOn { get; init; }
    public required int Count { get; init; }
    public required ProductId ProductId { get; init; }
    public required bool IsShared { get; init; }
    public required ProductName Name { get; init; }
    public string? Brand { get; init; }
    public Guid? IngredientId { get; init; }
    public decimal? PackAmount { get; init; }
    public Unit? PackUnit { get; init; }
    public required bool IngredientRetired { get; init; }

    public ProductHistoryEntry ToEntry(IReadOnlyDictionary<Guid, string> ingredientNames)
    {
        var product = new ProductRow
        {
            Id = ProductId,
            IsShared = IsShared,
            Name = Name,
            Brand = Brand,
            IngredientId = IngredientId,
            PackAmount = PackAmount,
            PackUnit = PackUnit,
            IngredientRetired = IngredientRetired,
        }.ToSummary(ingredientNames);
        return new ProductHistoryEntry(product, LastAddedOn, Count, product.PackSize);
    }
}

internal static class ProductHistoryQuery
{
    public static readonly SortMap<HistoryRow> Sorts = new SortMap<HistoryRow>()
        .Add("lastAddedOn", row => row.LastAddedOn)
        .Add("count", row => row.Count);

    public static readonly IReadOnlyList<string> DefaultSort = ["-lastAddedOn", "-count"];

    public static IQueryable<HistoryRow> Rows(MarketDbContext db, Guid householdId, string? text) =>
        db.ProductHistories.AsNoTracking()
            .Where(history => history.HouseholdId == householdId)
            .Join(db.Products, history => history.ProductId, product => product.Id, (history, product) => new { history, product })
            // Same text predicate as the product search (Q2).
            .Where(joined => text == null
                || EF.Property<string>(joined.product, "SearchText").Contains(ProductSearchText.Unaccent(text))
                || EF.Functions.TrigramsAreWordSimilar(ProductSearchText.Unaccent(text), EF.Property<string>(joined.product, "SearchText")))
            .Select(joined => new HistoryRow
            {
                Id = joined.history.Id,
                LastAddedOn = joined.history.LastAddedOn,
                Count = joined.history.TimesAdded,
                ProductId = joined.product.Id,
                IsShared = joined.product.Scope.HouseholdId == null,
                Name = joined.product.Name,
                Brand = joined.product.Brand,
                IngredientId = joined.product.IngredientId,
                PackAmount = joined.product.PackSize == null ? null : joined.product.PackSize.Amount,
                PackUnit = joined.product.PackSize == null ? null : joined.product.PackSize.Unit,
                IngredientRetired = joined.product.IngredientRetired,
            });
}
