using Cooquoi.Context.Market.Domain.ProductHistories;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>The result of <see cref="StockAdding.Add"/>: the addition to save and the ProductHistory aggregates to insert.</summary>
public sealed record StockAdded(StockAdditionAggregate Addition, IReadOnlyList<ProductHistoryAggregate> NewHistories);
