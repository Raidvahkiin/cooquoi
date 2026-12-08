using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Platform.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.DefineHouseholdConversion;

public static class DefineHouseholdConversionEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.ReplaceActionWithResult(chain);

    /// <summary>S10: defines or replaces the household conversion of one unit; the items are re-normalized (If-Match once the stock exists, E02-OQ6).</summary>
    [WolverinePost("/v1/stock/{ingredientId}:define-conversion", OperationId = "defineHouseholdConversion")]
    [Authorize]
    [Transactional(typeof(FoodventoryDbContext))]
    public static async Task<StockState> Post(
        Guid ingredientId,
        DefineHouseholdConversion request,
        HttpContext http,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        CancellationToken cancellationToken)
    {
        // the validator guarantees a known unit code
        var unit = SharedKernel.Unit.FromCode(request.Unit)!;
        var opened = await OpenedStock.OpenAsync(ingredientId, [unit], http, household, foodpedia, db, cancellationToken);
        opened.Stock.DefineConversion(new HouseholdConversion(unit, request.UnitAmount, request.BaseAmount), opened.Facts);
        return await opened.StateAsync(db, cancellationToken);
    }
}
