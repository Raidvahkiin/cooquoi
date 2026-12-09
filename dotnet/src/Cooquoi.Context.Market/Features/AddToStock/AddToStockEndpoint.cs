using Cooquoi.Context.Market.Domain.ProductHistories;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.StockAdditions;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Platform.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Market.Features.AddToStock;

public static class AddToStockEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.ActionWithResult(chain);

    /// <summary>
    /// C1: Foodventory saves in the restock, then Market saves here (own transaction, no outbox event). A failure in between leaves stock without
    /// an addition; the client retries with the same id and the restock is a no-op (FV14).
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
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var productIds = request.Lines.Select(line => new ProductId(line.ProductId)).Distinct().ToList();
        // MK6: another household's product is invisible
        var products = await db.Products
            .Where(product => productIds.Contains(product.Id) && (product.Scope.HouseholdId == householdId || product.Scope.HouseholdId == null))
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        var histories = await db.ProductHistories
            .Where(history => history.HouseholdId == householdId && productIds.Contains(history.ProductId))
            .ToDictionaryAsync(history => history.ProductId, cancellationToken);
        var lines = request.Lines
            .Select(line => new AdditionInput(
                products.GetValueOrDefault(new ProductId(line.ProductId))
                    ?? throw CommonError.NotFound.ToException(("resource", "Product"), ("id", line.ProductId)),
                line.Quantity ?? 1m,
                line.Expiry))
            .ToList();

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var added = StockAdding.Add(
            new NewStockAddition(new StockAdditionId(request.Id ?? Guid.CreateVersion7()), householdId, lines, today, request.OccurredOn ?? today),
            histories,
            ProductHistoryId.New);

        db.StockAdditions.Add(added.Addition);
        db.ProductHistories.AddRange(added.NewHistories);
        var result = await restock.RestockAsync(added.Addition, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }
}
