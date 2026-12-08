using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Platform.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.OverrideExpiryKind;

public static class OverrideExpiryKindEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.ReplaceActionWithResult(chain);

    /// <summary>S9: overrides the expiry kind for the household, or clears the override with <c>null</c> (If-Match once the stock exists, E02-OQ6).</summary>
    [WolverinePost("/v1/stock/{ingredientId}:override-expiry-kind", OperationId = "overrideExpiryKind")]
    [Authorize]
    [Transactional(typeof(FoodventoryDbContext))]
    public static async Task<StockState> Post(
        Guid ingredientId,
        OverrideExpiryKind request,
        HttpContext http,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        CancellationToken cancellationToken)
    {
        var opened = await OpenedStock.OpenAsync(ingredientId, [], http, household, foodpedia, db, cancellationToken);
        opened.Stock.OverrideExpiryKind(ContractEnumNames.ParseOptional<ExpiryKind>(request.Kind));
        return await opened.StateAsync(db, cancellationToken);
    }
}
