using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Features.SearchProducts;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Market.Features.ListProductHistory;

public static class ListProductHistoryEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.List(chain);

    /// <summary>Q4: the household's products by recency, then frequency, with the last pack size.</summary>
    [WolverineGet("/v1/products/history", OperationId = "listProductHistory")]
    [Authorize]
    [NonTransactional]
    public static async Task<Paged<ProductHistoryEntry>> Get(
        [AsParameters] ListProductHistory query,
        CurrentHousehold household,
        FoodpediaIngredientFacts foodpedia,
        MarketDbContext db,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var rows = ProductHistoryQuery.Sorts.Apply(
            ProductHistoryQuery.Rows(db, await household.GetIdAsync(cancellationToken), ProductSearch.NormalizeText(query.Q)),
            query.Sort is { Length: > 0 } sort ? sort : ProductHistoryQuery.DefaultSort,
            row => row.Id);
        var page = await rows.ToPageAsync(new PageRequest(query.Page ?? 1, query.PageSize ?? ListProductHistory.DefaultPageSize), cancellationToken);
        var names = await foodpedia.NamesAsync(
            [.. page.Items.Where(row => row.IngredientId is not null).Select(row => row.IngredientId!.Value).Distinct()],
            Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault()),
            cancellationToken);
        return page.Map(row => row.ToEntry(names));
    }
}
