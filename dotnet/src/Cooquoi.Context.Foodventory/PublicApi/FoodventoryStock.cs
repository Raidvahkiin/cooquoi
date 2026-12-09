using System.Security.Cryptography;
using System.Text;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Integration;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Foodventory.Persistence.Lookups;
using Cooquoi.Context.Foodventory.Persistence.Projections;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Foodventory.PublicApi;

/// <summary>Reads project from the Foodventory database (no tracking), scoped to the household (FV2); <c>state</c> is the stored level, never recomputed (R2).</summary>
public sealed class FoodventoryStock(FoodventoryDbContext db, FoodpediaFactsProvider foodpedia, TimeProvider time) : IFoodventoryStock
{
    public async Task<StockSummary> GetStockSummaryAsync(
        Guid householdId, DateOnly asOf, int expiringWithinDays, CancellationToken cancellationToken)
    {
        var ingredients = await EntriesAsync(householdId, null, asOf, expiringWithinDays, cancellationToken);
        // any write bumps the version of its IngredientStock aggregate (AggregateSaveInterceptor), so the hash follows
        var versions = await db.IngredientStocks.AsNoTracking()
            .Where(stock => stock.HouseholdId == householdId)
            .OrderBy(stock => stock.Id)
            .Select(stock => new { stock.Id, stock.Version })
            .ToListAsync(cancellationToken);
        var text = string.Join(';', versions.Select(stock => $"{stock.Id.Value}:{stock.Version}"));
        return new StockSummary(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))), asOf, ingredients);
    }

    public Task<IReadOnlyList<StockSummaryEntry>> GetStockAsync(
        Guid householdId, IReadOnlyCollection<Guid> ingredientIds, DateOnly asOf, int expiringWithinDays, CancellationToken cancellationToken) =>
        EntriesAsync(householdId, ingredientIds, asOf, expiringWithinDays, cancellationToken);

    public async Task<IReadOnlyList<StockState>> RestockAsync(
        Guid householdId, DateOnly occurredOn, IReadOnlyList<RestockLine> lines, string source, Guid sourceRef, CancellationToken cancellationToken)
    {
        var sourceType = Enum.Parse<StockSourceType>(source, ignoreCase: true);
        var ingredientIds = lines.Select(line => line.IngredientId).Distinct().ToList();
        var units = lines.Select(line => Unit.FromCode(line.Unit) ?? throw new ArgumentException($"Unknown unit {line.Unit}.")).Distinct().ToList();
        var facts = await foodpedia.GetAsync(ingredientIds, units, cancellationToken, Locale.English);
        foreach (var id in ingredientIds.Where(id => !facts.ContainsKey(id)))
        {
            throw CommonError.NotFound.ToException(("resource", "Ingredient"), ("id", id));
        }

        // FV2: only the household's stocks
        var stocks = await db.IngredientStocks
            .Where(stock => stock.HouseholdId == householdId && ingredientIds.Contains(stock.IngredientId))
            .ToDictionaryAsync(stock => stock.IngredientId, cancellationToken);
        var pantries = await db.Pantries.AsNoTracking().Where(pantry => pantry.HouseholdId == householdId).OrderBy(pantry => pantry.Name)
            .ToListAsync(cancellationToken);
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

        var restocked = new List<(IngredientStockAggregate Stock, bool Existed)>();
        foreach (var group in lines.Select((line, index) => (line, index)).GroupBy(entry => entry.line.IngredientId))
        {
            var existing = stocks.GetValueOrDefault(group.Key);
            var stock = existing ?? IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), householdId, facts[group.Key]));
            if (existing is null)
            {
                db.IngredientStocks.Add(stock);
            }

            // FV14: the id comes from the source reference and the line's position in the whole restock
            stock.Restock(
                [.. group.Select(entry => new NewStockLine(
                    StockItemId.FromSource(sourceRef, entry.index),
                    new Quantity(entry.line.Amount, Unit.FromCode(entry.line.Unit)!),
                    entry.line.Expiry,
                    sourceType))],
                facts[group.Key], today, occurredOn);
            restocked.Add((stock, existing is not null));
        }

        var states = restocked
            .Select(entry => StockStates.From(entry.Stock, facts[entry.Stock.IngredientId], pantries, entry.Existed ? StockStates.VersionAfterSave(entry.Stock) : 0))
            .ToList();
        await db.SaveChangesAsync(cancellationToken);
        return states;
    }

    private async Task<IReadOnlyList<StockSummaryEntry>> EntriesAsync(
        Guid householdId, IReadOnlyCollection<Guid>? ingredientIds, DateOnly asOf, int expiringWithinDays, CancellationToken cancellationToken)
    {
        var last = asOf.AddDays(expiringWithinDays);
        var stocks = IngredientStockRows.Scope(db, householdId).Where(stock => stock.Items.Any() || stock.Threshold != null);
        var items = StockItemQueries.Rows(db, householdId);
        if (ingredientIds is not null)
        {
            stocks = stocks.Where(stock => ingredientIds.Contains(stock.IngredientId));
            items = items.Where(row => ingredientIds.Contains(row.IngredientId));
        }

        var rows = await stocks.Project().OrderBy(row => row.IngredientId).ToListAsync(cancellationToken);
        var amounts = (await items
                .NotLongLife()
                .GroupBy(row => row.IngredientId)
                .Select(group => new
                {
                    IngredientId = group.Key,
                    Expiring = group.Sum(row => row.ExpiresOn <= last ? row.Normalized ?? 0m : 0m),
                    Unknown = group.Sum(row => row.ExpiresOn == null ? row.Normalized ?? 0m : 0m),
                })
                .ToListAsync(cancellationToken))
            .ToDictionary(amount => amount.IngredientId);
        var unnormalized = (await items
                .Where(row => row.Normalized == null)
                .Select(row => new { row.IngredientId, row.Remaining, row.EnteredUnit, row.ExpiresOn })
                .ToListAsync(cancellationToken))
            .ToLookup(row => row.IngredientId, row => new StockSummaryUnnormalized(row.Remaining, row.EnteredUnit.Code, row.ExpiresOn));
        var codes = await foodpedia.GetCodesAsync([.. rows.Select(row => row.IngredientId)], cancellationToken);
        return [.. rows.Select(row => new StockSummaryEntry(
            row.IngredientId,
            codes.GetValueOrDefault(row.IngredientId) ?? row.IngredientId.ToString(),
            row.BaseUnit.Code,
            ContractEnumNames.ToCode(row.ExpiryKind),
            row.Total,
            amounts.TryGetValue(row.IngredientId, out var sums) ? sums.Expiring : 0m,
            sums?.Unknown ?? 0m,
            [.. unnormalized[row.IngredientId]],
            ContractEnumNames.ToCode(row.Level),
            row.EarliestExpiry))];
    }
}
