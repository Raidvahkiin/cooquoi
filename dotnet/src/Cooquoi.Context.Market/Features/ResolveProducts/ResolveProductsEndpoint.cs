using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Market.Features.ResolveProducts;

public static class ResolveProductsEndpoint
{
    /// <summary>OpenAPI responses of the contract operation; a read, so no <c>Idempotency-Key</c>.</summary>
    public static void Configure(HttpChain chain) => OperationContract.ReadWithBody(chain);

    /// <summary>Q1: ranked candidates and follow-up questions per typed line; never writes.</summary>
    [WolverinePost("/v1/products:resolve", OperationId = "resolveProducts")]
    [Authorize]
    [NonTransactional]
    public static async Task<ResolveProductsResult> Post(
        ResolveProducts request,
        CurrentHousehold household,
        FoodpediaIngredientFacts foodpedia,
        MarketDbContext db,
        HttpRequest http,
        CancellationToken cancellationToken) =>
        await new ProductResolver(db, foodpedia, await household.GetIdAsync(cancellationToken))
            .ResolveAsync(request.Lines, Locale.FromTagOrDefault(http.Headers.AcceptLanguage.FirstOrDefault()), cancellationToken);
}
