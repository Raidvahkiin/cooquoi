using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Foodventory.Persistence.Projections;

/// <summary>A stock item read straight from <c>stock_items</c> joined to its <c>ingredient_stocks</c> row (ADR 0024); <see cref="ExpiryKind"/> is the effective kind.</summary>
internal sealed class StockItemRow
{
    public required StockItemId Id { get; init; }
    public required Guid IngredientId { get; init; }
    public required decimal EnteredAmount { get; init; }
    public required Unit EnteredUnit { get; init; }
    public required decimal Remaining { get; init; }
    public decimal? Normalized { get; init; }
    public required Unit BaseUnit { get; init; }
    public PantryId? PantryId { get; init; }
    public DateOnly? ExpiresOn { get; init; }
    public ExpirySource? ExpirySource { get; init; }
    public required ExpiryKind ExpiryKind { get; init; }
    public required DateOnly AddedOn { get; init; }
    public required long StockVersion { get; init; }

    /// <summary>The row an aggregate's item would be read as: the writes build their views through the same code as the reads.</summary>
    internal static StockItemRow From(StockItemEntity item, IngredientStockAggregate stock, int stockVersion) =>
        new()
        {
            Id = item.Id,
            IngredientId = stock.IngredientId,
            EnteredAmount = item.Entered.Amount,
            EnteredUnit = item.Entered.Unit,
            Remaining = item.Remaining,
            Normalized = item.Normalized,
            BaseUnit = stock.BaseUnit,
            PantryId = item.PantryId,
            ExpiresOn = item.Expiry?.Date,
            ExpirySource = item.Expiry?.Source,
            ExpiryKind = stock.EffectiveExpiryKind,
            AddedOn = item.AddedOn,
            StockVersion = stockVersion,
        };
}
