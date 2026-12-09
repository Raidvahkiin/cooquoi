using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Market.Features.SearchProducts;

public static class SearchProductsEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.List(chain);

    /// <summary>Q2: the household's and the shared products matching the text, household first.</summary>
    [WolverineGet("/v1/products", OperationId = "searchProducts")]
    [Authorize]
    [NonTransactional]
    public static async Task<Paged<ProductSummary>> Get(
        [AsParameters] SearchProducts query,
        CurrentHousehold household,
        FoodpediaIngredientFacts foodpedia,
        MarketDbContext db,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var text = ProductSearch.NormalizeText(query.Q);
        var rows = ProductSearch.Sorts.Apply(
            ProductSearch.Rows(db, await household.GetIdAsync(cancellationToken), text),
            query.Sort is { Length: > 0 } sort ? sort : ProductSearch.DefaultSort(text),
            row => row.Id);
        var page = await rows.ToPageAsync(new PageRequest(query.Page ?? 1, query.PageSize ?? SearchProducts.DefaultPageSize), cancellationToken);
        var names = await foodpedia.NamesAsync(
            [.. page.Items.Where(row => row.IngredientId is not null).Select(row => row.IngredientId!.Value).Distinct()],
            Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault()),
            cancellationToken);
        return page.Map(row => row.ToSummary(names));
    }
}
