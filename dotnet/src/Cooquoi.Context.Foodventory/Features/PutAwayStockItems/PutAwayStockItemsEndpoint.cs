using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Lookups;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.PutAwayStockItems;

public static class PutAwayStockItemsEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.ActionWithResult(chain);

    /// <summary>S2: puts whole items away in Pantry aggregates, one transaction; FV8 and FV15 apply per line through the domain.</summary>
    [WolverinePost("/v1/stock-items:put-away", OperationId = "putAwayStockItems")]
    [Authorize]
    [Transactional(typeof(FoodventoryDbContext))]
    public static async Task<PutAwayResult> Post(
        PutAway request,
        HttpRequest http,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var itemIds = request.Lines.Select(line => new StockItemId(line.StockItemId)).ToList();
        // FV2: only the caller's household's stocks
        var stocks = await db.IngredientStocks
            .Where(stock => stock.HouseholdId == householdId && stock.Items.Any(item => itemIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);
        var stockOf = new Dictionary<Guid, IngredientStockAggregate>();
        foreach (var stock in stocks)
        {
            foreach (var item in stock.Items)
            {
                stockOf[item.Id.Value] = stock;
            }
        }

        if (request.Lines.FirstOrDefault(line => !stockOf.ContainsKey(line.StockItemId)) is { } missing)
        {
            throw CommonError.NotFound.ToException(("resource", "StockItem"), ("id", missing.StockItemId));
        }

        var pantries = await db.Pantries.ListForHouseholdAsync(householdId, cancellationToken);
        var units = stocks.SelectMany(stock => stock.Items.Select(item => item.Entered.Unit)).Distinct().ToList();
        var facts = await foodpedia.GetAsync(
            [.. stocks.Select(stock => stock.IngredientId)], units, cancellationToken, Locale.FromTagOrDefault(http.Headers.AcceptLanguage.FirstOrDefault()));

        foreach (var line in request.Lines)
        {
            var target = pantries.FirstOrDefault(pantry => pantry.Id.Value == line.PantryId)
                ?? throw CommonError.NotFound.ToException(("resource", "Pantry"), ("id", line.PantryId));
            var stock = stockOf[line.StockItemId];
            stock.MoveItem(new StockItemId(line.StockItemId), new PantryTarget(target.Id, target.Storage), null, line.Expiry, facts[stock.IngredientId], StockItemId.New());
        }

        return new PutAwayResult([.. stocks.Select(stock => StockStates.From(stock, facts[stock.IngredientId], pantries, StockStates.VersionAfterSave(stock)))]);
    }
}
