using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Features.SearchProducts;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Market.Features.SimilarProducts;

public static class SimilarProductsEndpoint
{
    private const int Cap = 20;

    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.List(chain);

    /// <summary>Q5: products with the same ingredient, then the same category, then often added together; household before shared, at most 20.</summary>
    [WolverineGet("/v1/products/similar", OperationId = "similarProducts")]
    [Authorize]
    [NonTransactional]
    public static async Task<Paged<SimilarProduct>> Get(
        [AsParameters] SimilarProducts query,
        CurrentHousehold household,
        FoodpediaIngredientFacts foodpedia,
        MarketDbContext db,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var inputs = query.ProductIds.Select(Guid.Parse).Distinct().ToList();
        var inputIds = inputs.Select(id => new ProductId(id)).ToList();
        var visible = ProductSearch.Rows(db, householdId, null);
        var ingredientIds = (await visible.Where(row => inputIds.Contains(row.Id) && row.IngredientId != null)
            .Select(row => row.IngredientId!.Value).Distinct().ToListAsync(cancellationToken));

        var sameIngredient = await visible.Where(row => !inputIds.Contains(row.Id) && row.IngredientId != null && ingredientIds.Contains(row.IngredientId.Value))
            .OrderBy(row => row.IsShared).ThenBy(row => row.Name).Take(Cap).ToListAsync(cancellationToken);

        var categoryIngredientIds = await foodpedia.SameCategoryAsync(ingredientIds, cancellationToken);
        var sameCategory = await visible.Where(row => !inputIds.Contains(row.Id) && row.IngredientId != null && categoryIngredientIds.Contains(row.IngredientId.Value))
            .OrderBy(row => row.IsShared).ThenBy(row => row.Name).Take(Cap).ToListAsync(cancellationToken);

        // shortcut: counts the products added in the same StockAddition (jsonb lines), not product_histories, which keeps no pairing; fine until additions grow large, then keep a pair counter
        var togetherIds = await db.Database.SqlQuery<Guid>($"""
            SELECT (line ->> 'productId')::uuid AS "Value"
            FROM market.stock_additions addition
            CROSS JOIN LATERAL jsonb_array_elements(addition.lines) line
            WHERE addition.household_id = {householdId}
              AND EXISTS (SELECT 1 FROM jsonb_array_elements(addition.lines) given WHERE (given ->> 'productId')::uuid = ANY({inputs.ToArray()}))
              AND (line ->> 'productId')::uuid <> ALL({inputs.ToArray()})
            GROUP BY 1
            ORDER BY count(*) DESC
            LIMIT {Cap}
            """).ToListAsync(cancellationToken);
        var togetherProductIds = togetherIds.Select(id => new ProductId(id)).ToList();
        var together = (await visible.Where(row => togetherProductIds.Contains(row.Id)).ToListAsync(cancellationToken))
            .OrderBy(row => row.IsShared).ThenBy(row => togetherProductIds.IndexOf(row.Id)).ToList();

        var merged = sameIngredient.Select(row => (row, reason: "sameIngredient"))
            .Concat(sameCategory.Select(row => (row, reason: "sameCategory")))
            .Concat(together.Select(row => (row, reason: "oftenTogether")))
            .DistinctBy(pair => pair.row.Id).Take(Cap).ToList();
        var names = await foodpedia.NamesAsync(
            [.. merged.Where(pair => pair.row.IngredientId is not null).Select(pair => pair.row.IngredientId!.Value).Distinct()],
            Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault()),
            cancellationToken);
        return new Paged<SimilarProduct>([.. merged.Select(pair => new SimilarProduct(pair.row.ToSummary(names), pair.reason))], 1, Cap, merged.Count);
    }
}
