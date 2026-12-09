using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Lookups;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Raidvahkiin.Ddd.EntityFrameworkCore.Paging;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.ListStockItems;

public static class ListStockItemsEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.List(chain);

    /// <summary>Q2: the caller's household's stock items, by pantry or still to put away; names in the <c>Accept-Language</c> locale.</summary>
    [WolverineGet("/v1/stock-items", OperationId = "listStockItems")]
    [Authorize]
    [NonTransactional]
    public static async Task<Paged<StockItemView>> Get(
        [AsParameters] ListStockItems query,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var rows = StockItemQueries.Rows(db, householdId);
        if (query.PantryId == ListStockItems.NoPantry)
        {
            rows = rows.Where(row => row.PantryId == null);
        }
        else if (query.PantryId is not null)
        {
            var pantryId = new PantryId(Guid.Parse(query.PantryId));
            rows = rows.Where(row => row.PantryId == pantryId);
        }

        if (query.NeedsExpiry == true)
        {
            // the expiryMissing rule of StockItemViews, as plain column comparisons
            rows = rows.Where(row => row.ExpiresOn == null && row.ExpiryKind != ExpiryKind.LongLife);
        }

        return await rows.ToViewPageAsync(
            query.Sort is { Length: > 0 } sort ? sort : ["expiry"],
            new PageRequest(query.Page ?? 1, query.PageSize ?? ListStockItems.DefaultPageSize),
            (db, householdId, foodpedia, Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault())),
            cancellationToken);
    }
}
