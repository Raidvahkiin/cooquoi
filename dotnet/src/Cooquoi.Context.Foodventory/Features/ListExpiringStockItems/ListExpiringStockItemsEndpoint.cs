using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Lookups;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.ListExpiringStockItems;

public static class ListExpiringStockItemsEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.List(chain);

    /// <summary>Q5: items expiring within <c>withinDays</c> (expired ones too by default), never long-life ones, by expiry then date added.</summary>
    [WolverineGet("/v1/stock-items/expiring", OperationId = "listExpiringStockItems")]
    [Authorize]
    [NonTransactional]
    public static async Task<Paged<StockItemView>> Get(
        [AsParameters] ListExpiringStockItems query,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        TimeProvider time,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        // shortcut: today is the UTC day, not the household's; upgrade when households get a time zone
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var last = today.AddDays(query.WithinDays ?? ListExpiringStockItems.DefaultWithinDays);
        var rows = StockItemQueries.Rows(db, householdId)
            .Where(row => row.ExpiresOn <= last && row.ExpiryKind != ExpiryKind.LongLife);
        if (query.IncludeExpired == false)
        {
            rows = rows.Where(row => row.ExpiresOn >= today);
        }

        return await rows.ToViewPageAsync(
            query.Sort is { Length: > 0 } sort ? sort : ["expiry", "added"],
            new PageRequest(query.Page ?? 1, query.PageSize ?? ListExpiringStockItems.DefaultPageSize),
            (db, householdId, foodpedia, Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault())),
            cancellationToken);
    }
}
