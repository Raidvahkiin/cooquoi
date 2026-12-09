using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Lookups;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Platform.Concurrency;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Features;

/// <summary>
/// The IngredientStock aggregate a replace-style write on <c>/v1/stock/{ingredientId}:…</c> works on (E02-OQ6): the household's
/// stock when it exists (<c>If-Match</c> required), a new one otherwise (no precondition, created on the fly).
/// </summary>
internal sealed record OpenedStock(IngredientStockAggregate Stock, FoodpediaFacts Facts, bool Existed)
{
    // extraUnits: units the write adds to the ones the items were entered in; Foodpedia factors are read for all of them
    public static async Task<OpenedStock> OpenAsync(
        Guid ingredientId, IReadOnlyCollection<Unit> extraUnits, HttpContext http, CurrentHousehold household, FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db, CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        // FV2: only the caller's household's stock
        var existing = await db.IngredientStocks.FirstOrDefaultAsync(
            stock => stock.HouseholdId == householdId && stock.IngredientId == ingredientId, cancellationToken);
        var units = (existing?.Items.Select(item => item.Entered.Unit) ?? []).Concat(extraUnits).Distinct().ToList();
        var facts = (await foodpedia.GetAsync(
            [ingredientId], units, cancellationToken, Locale.FromTagOrDefault(http.Request.Headers.AcceptLanguage.FirstOrDefault())))
            .GetValueOrDefault(ingredientId)
            ?? throw CommonError.NotFound.ToException(("resource", "Ingredient"), ("id", ingredientId));

        var stock = existing ?? IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), householdId, facts));
        if (existing is null)
        {
            db.IngredientStocks.Add(stock);
        }
        else
        {
            IfMatch.Require(http.Request, stock);
        }

        IfMatch.SetETagAfterSave(http, stock);
        return new OpenedStock(stock, facts, existing is not null);
    }

    public async Task<StockState> StateAsync(FoodventoryDbContext db, CancellationToken cancellationToken) =>
        StockStates.From(
            Stock, Facts, await db.Pantries.ListForHouseholdAsync(Stock.HouseholdId, cancellationToken),
            // the save bumps an existing stock's version; a new one stays at 0
            Existed ? StockStates.VersionAfterSave(Stock) : 0);
}
