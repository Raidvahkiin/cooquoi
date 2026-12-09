using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Context.Market.Domain.StockAdditions;

namespace Cooquoi.Context.Market.Integration;

/// <summary>Restocks Foodventory with the ingredient lines of an addition (ADR 0026); the only place that knows Foodventory.</summary>
public sealed class FoodventoryRestockGateway(IFoodventoryStock stock)
{
    /// <summary>
    /// MK9: no call when no line has an ingredient. Foodventory saves itself; <c>sourceRef</c> makes a retry a no-op (FV14).
    /// Answers the C1 response, which carries Foodventory's published <see cref="StockState"/>.
    /// </summary>
    public async Task<StockAdditionResult> RestockAsync(StockAdditionAggregate addition, CancellationToken cancellationToken)
    {
        var lines = addition.Lines
            .Where(line => line.IngredientLine is not null)
            .Select(line => new RestockLine(line.IngredientLine!.IngredientId, line.IngredientLine.Amount, line.IngredientLine.Unit.Code, line.Expiry))
            .ToList();
        IReadOnlyList<StockState> restocked = lines.Count == 0
            ? []
            : await stock.RestockAsync(addition.HouseholdId, addition.OccurredOn, lines, "market", addition.Id.Value, cancellationToken);
        return new StockAdditionResult(addition.Id.Value, [.. addition.Lines.Select(AddToStockLineResult.From)], restocked);
    }
}
