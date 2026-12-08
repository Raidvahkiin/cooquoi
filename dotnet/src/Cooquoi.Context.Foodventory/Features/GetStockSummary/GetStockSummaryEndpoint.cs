using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Platform.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.GetStockSummary;

public static class GetStockSummaryEndpoint
{
    /// <summary>OpenAPI responses: 200, 400, 401 as the list template (the literal route wins over <c>/v1/stock/{ingredientId}</c>).</summary>
    public static void Configure(HttpChain chain) => OperationContract.List(chain);

    /// <summary>E02-OQ11: the in-process stock summary of the caller's household, as of today.</summary>
    [WolverineGet("/v1/stock/summary", OperationId = "getStockSummary")]
    [Authorize]
    [NonTransactional]
    public static async Task<StockSummary> Get(
        [AsParameters] GetStockSummary query,
        CurrentHousehold household,
        IFoodventoryStock stock,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        // shortcut: today is the UTC day, not the household's; upgrade when households get a time zone
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        return await stock.GetStockSummaryAsync(householdId, today, query.ExpiringWithinDays ?? GetStockSummary.DefaultExpiringWithinDays, cancellationToken);
    }
}
