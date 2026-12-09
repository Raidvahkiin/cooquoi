using System.Text.Json.Serialization;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.PublicApi;

namespace Cooquoi.Context.Foodventory.Persistence.Projections;

/// <summary>Response of S3 and S4: the items touched, the stock after the write, and the amount that could not be covered.</summary>
public sealed record ConsumeResult(
    IReadOnlyList<ConsumedItem> Consumed,
    StockState Stock,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] QuantityView? Shortfall = null)
{
    internal static ConsumeResult From(ConsumptionResult result, StockState stock) => new(
        [.. result.Consumed.Select(item => new ConsumedItem(item.ItemId.Value, new QuantityView(item.Amount.Amount, item.Amount.Unit.Code), item.Depleted))],
        stock,
        result.Shortfall is { } shortfall ? new QuantityView(shortfall.Amount, shortfall.Unit.Code) : null);
}
