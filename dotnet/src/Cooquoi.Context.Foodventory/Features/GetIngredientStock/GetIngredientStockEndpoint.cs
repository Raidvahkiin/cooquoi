using System.Text.Json.Serialization;
using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Lookups;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Platform.Concurrency;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Foodventory.Features.GetIngredientStock;

public sealed record HouseholdConversionView(
    [property: ContractCodes(typeof(Unit), nameof(Unit.All))] string Unit,
    decimal UnitAmount,
    decimal BaseAmount);

public sealed record RememberedShelfLifeView([property: ContractEnum<StorageType>] string Storage, int Days);

/// <summary>Q4: one ingredient's whole IngredientStock aggregate; <paramref name="Version"/> is the ETag.</summary>
public sealed record IngredientStockDetail(
    IReadOnlyList<StockItemView> Items,
    decimal Total,
    IReadOnlyList<HouseholdConversionView> Conversions,
    [property: ContractEnum<ExpiryKind>] string ExpiryKind,
    IReadOnlyList<RememberedShelfLifeView> RememberedShelfLives,
    int Version,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SetThreshold.SetThreshold? Threshold = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull), ContractEnum<ExpiryKind>] string? ExpiryKindOverride = null);

public static class GetIngredientStockEndpoint
{
    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.Read(chain);

    /// <summary>Q4: the caller's household's stock of one ingredient; <c>ETag</c> = version. A literal route such as <c>/v1/stock/low</c> wins over <c>{ingredientId}</c>.</summary>
    [WolverineGet("/v1/stock/{ingredientId}", OperationId = "getIngredientStock")]
    [Authorize]
    [NonTransactional]
    public static async Task<IngredientStockDetail> Get(
        Guid ingredientId,
        CurrentHousehold household,
        FoodpediaFactsProvider foodpedia,
        FoodventoryDbContext db,
        HttpRequest request,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var stock = await db.IngredientStocks.AsNoTracking()
            .Where(candidate => candidate.HouseholdId == householdId && candidate.IngredientId == ingredientId)
            .Select(candidate => new
            {
                candidate.BaseUnit,
                Total = candidate.Items.Sum(item => item.Normalized ?? 0m),
                ThresholdLow = candidate.Threshold == null ? null : candidate.Threshold.Low,
                ThresholdOver = candidate.Threshold == null ? null : candidate.Threshold.Over,
                candidate.Conversions,
                candidate.ExpiryKind,
                candidate.ExpiryKindOverride,
                candidate.RememberedShelfLives,
                candidate.Version,
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw CommonError.NotFound.ToException(("resource", "IngredientStock"), ("id", ingredientId));

        var rows = await StockItemQueries.Rows(db, householdId)
            .Where(row => row.IngredientId == ingredientId)
            .OrderBy(row => row.ExpiresOn == null).ThenBy(row => row.ExpiresOn).ThenBy(row => row.AddedOn).ThenBy(row => row.Id)
            .ToListAsync(cancellationToken);
        var facts = await foodpedia.GetAsync([ingredientId], [], cancellationToken, Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault()));
        var pantries = await db.Pantries.ListForHouseholdAsync(householdId, cancellationToken);
        var known = StockItemQueries.FactsOrRetired(facts, ingredientId, stock.BaseUnit, stock.ExpiryKindOverride ?? stock.ExpiryKind);

        IfMatch.SetETag(response, stock.Version);
        return new IngredientStockDetail(
            [.. rows.Select(row => StockItemViews.From(row, known, pantries))],
            stock.Total,
            [.. stock.Conversions.Items.Select(item => new HouseholdConversionView(item.Unit.Code, item.UnitAmount, item.BaseAmount))],
            ContractEnumNames.ToCode(stock.ExpiryKindOverride ?? stock.ExpiryKind),
            [.. stock.RememberedShelfLives.Items.Select(item => new RememberedShelfLifeView(ContractEnumNames.ToCode(item.Storage), item.Days))],
            (int)stock.Version,
            stock is { ThresholdLow: null, ThresholdOver: null } ? null : new SetThreshold.SetThreshold(stock.ThresholdLow, stock.ThresholdOver),
            stock.ExpiryKindOverride is { } over ? ContractEnumNames.ToCode(over) : null);
    }
}
