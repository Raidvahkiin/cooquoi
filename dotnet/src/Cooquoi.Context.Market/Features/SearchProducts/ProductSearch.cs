using System.Text;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd.EntityFrameworkCore.Sorting;

namespace Cooquoi.Context.Market.Features.SearchProducts;

/// <summary>Projection the search sorts and pages in SQL, before mapping to <see cref="ProductSummary"/>.</summary>
internal sealed class ProductRow
{
    public required ProductId Id { get; init; }
    public required bool IsShared { get; init; }
    public required ProductName Name { get; init; }
    public string? Brand { get; init; }
    public Guid? IngredientId { get; init; }
    public decimal? PackAmount { get; init; }
    public Unit? PackUnit { get; init; }
    public required bool IngredientRetired { get; init; }

    /// <summary>Null when there is no text query.</summary>
    public float? Score { get; init; }

    public ProductSummary ToSummary(IReadOnlyDictionary<Guid, string> ingredientNames) =>
        new(Id.Value, ScopeCodes.Of(IsShared), Name.Value, IngredientRetired, Brand, IngredientId,
            IngredientId is { } ingredientId ? ingredientNames.GetValueOrDefault(ingredientId) : null,
            PackAmount is { } amount && PackUnit is { } unit ? new PackSizeView(amount, unit.Code) : null);
}

/// <summary>Word similarity on the accent-stripped <c>search_text</c> (name and brand), typo-tolerant (pg_trgm default threshold 0.6); household products first.</summary>
internal static class ProductSearch
{
    private const string SearchTextProperty = "SearchText";

    public static readonly SortMap<ProductRow> Sorts = new SortMap<ProductRow>()
        .Add("scope", row => row.IsShared)
        .Add("relevance", row => row.Score)
        .Add("name", row => row.Name);

    public static IReadOnlyList<string> DefaultSort(string? text) => text is null ? ["scope", "name"] : ["scope", "-relevance", "name"];

    /// <summary>Lower-case, precomposed (NFC): <c>unaccent</c> only knows precomposed letters.</summary>
    public static string? NormalizeText(string? q) =>
        string.IsNullOrWhiteSpace(q) ? null : q.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant();

    public static IQueryable<ProductRow> Rows(MarketDbContext db, Guid householdId, string? text) =>
        db.Products.AsNoTracking()
            .Where(product => product.Scope.HouseholdId == householdId || product.Scope.HouseholdId == null)
            // Both predicates are served by the gin_trgm_ops index: LIKE '%…%' and <% (word similarity ≥ 0.6).
            .Where(product => text == null
                || EF.Property<string>(product, SearchTextProperty).Contains(ProductSearchText.Unaccent(text))
                || EF.Functions.TrigramsAreWordSimilar(ProductSearchText.Unaccent(text), EF.Property<string>(product, SearchTextProperty)))
            .Select(product => new ProductRow
            {
                Id = product.Id,
                IsShared = product.Scope.HouseholdId == null,
                Name = product.Name,
                Brand = product.Brand,
                IngredientId = product.IngredientId,
                PackAmount = product.PackSize == null ? null : product.PackSize.Amount,
                PackUnit = product.PackSize == null ? null : product.PackSize.Unit,
                IngredientRetired = product.IngredientRetired,
                Score = text == null
                    ? null
                    : (float?)EF.Functions.TrigramsWordSimilarity(ProductSearchText.Unaccent(text), EF.Property<string>(product, SearchTextProperty)),
            });
}
