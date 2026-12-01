using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.ListLowStock;

public static class ListLowStockEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.List(chain);

    /// <summary>Q6: ingredients whose stored level is low, plus over with <c>includeOverstock</c>; the level is the aggregate's, never recomputed here (R2).</summary>
    [WolverineGet("/v1/stock/low", OperationId = "listLowStock")]
    [Authorize]
    [NonTransactional]
    public static async Task<Paged<IngredientStockView>> Get(
        [AsParameters] ListLowStock query,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var includeOver = query.IncludeOverstock == true;
        var rows = IngredientStockRows.Scope(db, householdId).Project()
            .Where(row => row.Level == StockLevel.Low || (includeOver && row.Level == StockLevel.Over));
        return await rows.ToViewPageAsync(
            query.Sort is { Length: > 0 } sort ? sort : ["total"],
            new PageRequest(query.Page ?? 1, query.PageSize ?? ListLowStock.DefaultPageSize),
            (db, householdId, foodpedia, Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault())),
            cancellationToken);
    }
}
