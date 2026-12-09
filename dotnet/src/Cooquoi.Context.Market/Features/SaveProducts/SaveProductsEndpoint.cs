using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Platform.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Market.Features.SaveProducts;

/// <summary>A saved product and its version once the batch is stored.</summary>
public sealed record SavedProduct(Guid Id, long Version);

public sealed record SaveProductsResult(IReadOnlyList<SavedProduct> Products);

public static class SaveProductsEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.ActionWithResult(chain);

    /// <summary>C2: creates and edits the household's products in one atomic batch; replaying a client id answers 409.</summary>
    [WolverinePost("/v1/products:save", OperationId = "saveProducts")]
    [Authorize]
    [Transactional(typeof(MarketDbContext))]
    public static async Task<SaveProductsResult> Post(
        SaveProducts request, CurrentHousehold household, FoodpediaIngredientFacts foodpedia, MarketDbContext db, CancellationToken cancellationToken) =>
        new(await new ProductSaver(db, foodpedia, await household.GetIdAsync(cancellationToken)).SaveAsync(request.Products, cancellationToken));
}
