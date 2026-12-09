using Cooquoi.Context.Market.Domain.ProductHistories;
using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>C1 as one domain call (R1): records the addition and updates the household's ProductHistory aggregates.</summary>
public static class StockAdding
{
    /// <summary><c>histories</c>: the household's existing histories of the added products; missing ones are started and returned to insert.</summary>
    public static StockAdded Add(
        NewStockAddition request, IReadOnlyDictionary<ProductId, ProductHistoryAggregate> histories, Func<ProductHistoryId> newHistoryId)
    {
        var addition = StockAdditionAggregate.Record(request.Id, request.HouseholdId, request.Lines, request.Today, request.OccurredOn);
        var newHistories = new List<ProductHistoryAggregate>();
        foreach (var productId in addition.Lines.Select(line => line.ProductId).Distinct())
        {
            if (histories.TryGetValue(productId, out var history))
            {
                history.RecordAdd(addition.OccurredOn);
            }
            else
            {
                newHistories.Add(ProductHistoryAggregate.Start(newHistoryId(), request.HouseholdId, productId, addition.OccurredOn));
            }
        }

        return new StockAdded(addition, newHistories);
    }
}
