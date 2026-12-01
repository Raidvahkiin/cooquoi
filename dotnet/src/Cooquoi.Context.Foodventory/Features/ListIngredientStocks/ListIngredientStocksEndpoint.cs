using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Raidvahkiin.Ddd;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.ListIngredientStocks;

public static class ListIngredientStocksEndpoint
{
    /// <summary>Foodpedia hits kept for <c>q</c>; more matches than this are cut, best first.</summary>
    private const int MaxNameMatches = 200;

    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.List(chain);

    /// <summary>Q3: the caller's household's ingredients with stock, totals and state over the whole IngredientStock aggregate; names in the <c>Accept-Language</c> locale.</summary>
    [WolverineGet("/v1/stock", OperationId = "listStock")]
    [Authorize]
    [NonTransactional]
    public static async Task<Paged<IngredientStockView>> Get(
        [AsParameters] ListIngredientStocks query,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var locale = Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault());
        var stocks = IngredientStockRows.Scope(db, householdId).Where(stock => stock.Items.Any());
        // the binder turns a malformed uuid into null: reject it instead of listing everything
        if (query.PantryId is null && request.Query.ContainsKey("pantryId"))
        {
            throw CommonError.Validation.ToException(("pantryId", "must be a uuid"));
        }

        if (query.PantryId is { } pantry)
        {
            var pantryId = new PantryId(pantry);
            stocks = stocks.Where(stock => stock.Items.Any(item => item.PantryId == pantryId));
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var matches = await foodpedia.SearchAsync(query.Q, locale, MaxNameMatches, cancellationToken);
            stocks = stocks.Where(stock => matches.Contains(stock.IngredientId));
        }

        return await stocks.Project().ToViewPageAsync(
            query.Sort is { Length: > 0 } sort ? sort : ["expiry"],
            new PageRequest(query.Page ?? 1, query.PageSize ?? ListIngredientStocks.DefaultPageSize),
            (db, householdId, foodpedia, locale),
            cancellationToken);
    }
}
