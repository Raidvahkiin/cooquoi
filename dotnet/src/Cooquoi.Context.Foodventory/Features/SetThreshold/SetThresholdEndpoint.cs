using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Platform.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.SetThreshold;

public static class SetThresholdEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.ReplaceActionWithResult(chain);

    /// <summary>S8: sets or clears the household's threshold of one ingredient (replace-style: If-Match once the stock exists, E02-OQ6).</summary>
    [WolverinePost("/v1/stock/{ingredientId}:set-threshold", OperationId = "setThreshold")]
    [Authorize]
    [Transactional(typeof(FoodventoryDbContext))]
    public static async Task<StockState> Post(
        Guid ingredientId,
        SetThreshold request,
        HttpContext http,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        CancellationToken cancellationToken)
    {
        var opened = await OpenedStock.OpenAsync(ingredientId, [], http, household, foodpedia, db, cancellationToken);
        opened.Stock.SetThreshold(new Threshold(request.Low, request.Over));
        return await opened.StateAsync(db, cancellationToken);
    }
}
