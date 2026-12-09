using System.Text.Json.Serialization;
using Cooquoi.Context.Foodventory.PublicApi;
using Cooquoi.Context.Market.Domain.StockAdditions;
using Cooquoi.Platform.OpenApi;

namespace Cooquoi.Context.Market.Integration;

/// <summary>C1 response: the lines in request order and the stock of each restocked ingredient, as Foodventory publishes it (contract <c>Foodventory.StockState</c>).</summary>
public sealed record StockAdditionResult(Guid Id, IReadOnlyList<AddToStockLineResult> Lines, IReadOnlyList<StockState> Stock);

/// <summary>Stocked as <c>IngredientLine</c>, or <c>NotStocked</c> and why.</summary>
public sealed record AddToStockLineResult(
    Guid ProductId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] StockedIngredientLine? IngredientLine = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull), ContractEnum<NotStockedReason>] string? NotStocked = null)
{
    internal static AddToStockLineResult From(AdditionLine line) =>
        new(
            line.ProductId.Value,
            line.IngredientLine is { } ingredient ? new StockedIngredientLine(ingredient.IngredientId, ingredient.Amount, ingredient.Unit.Code) : null,
            line.NotStocked is { } reason ? ContractEnumNames.ToCode(reason) : null);
}

public sealed record StockedIngredientLine(Guid IngredientId, decimal Amount, [property: ContractCodes(typeof(SharedKernel.Unit), nameof(SharedKernel.Unit.All))] string Unit);
