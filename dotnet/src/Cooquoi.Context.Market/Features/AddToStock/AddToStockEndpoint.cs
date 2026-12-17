using Cooquoi.Context.Market.Domain.ProductHistories;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.StockAdditions;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Context.Market.Persistence.Lookups;
using Cooquoi.Platform.Idempotency;
using Cooquoi.Platform.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Market.Features.AddToStock;

public static class AddToStockEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.ActionWithResult(chain);

    /// <summary>
    /// C1: Foodventory saves in the restock, then Market saves here (own transaction, no outbox event). The Idempotency-Key commits with
    /// the Market save only, so a failure in between releases it: the client retries the same request and the restock is a no-op (FV14).
    /// </summary>
    [WolverinePost("/v1/products:add-to-stock", OperationId = "addToStock")]
    [Authorize]
    [NonTransactional]
    public static async Task<StockAdditionResult> Post(
        AddToStock request,
        CurrentHousehold household,
        FoodventoryRestockGateway restock,
        MarketDbContext db,
        TimeProvider time,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var productIds = request.Lines.Select(line => new ProductId(line.ProductId)).Distinct().ToList();
        var products = await VisibleProductLookup.LoadAsync(db, householdId, productIds, cancellationToken);
        var histories = await db.ProductHistories
            .Where(history => history.HouseholdId == householdId && productIds.Contains(history.ProductId))
            .ToDictionaryAsync(history => history.ProductId, cancellationToken);

        var added = StockAdding.Add(
            new NewStockAddition(
                new StockAdditionId(request.Id ?? Guid.CreateVersion7()),
                householdId,
                [.. request.Lines.Select(line => new AdditionInput(new ProductId(line.ProductId), line.Quantity, line.Expiry))],
                products,
                DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime),
                request.OccurredOn),
            histories,
            ProductHistoryId.New);

        db.StockAdditions.Add(added.Addition);
        db.ProductHistories.AddRange(added.NewHistories);
        StockAdditionResult result;
        using (IdempotencyCommitDeferral.Defer(http))
        {
            result = await restock.RestockAsync(added.Addition, cancellationToken);
        }

        await AliasLearner.LearnAsync(db, householdId, request.Lines.Select(line => (line.Text, new ProductId(line.ProductId))), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }
}
