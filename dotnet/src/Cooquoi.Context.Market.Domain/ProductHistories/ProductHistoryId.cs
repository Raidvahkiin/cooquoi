namespace Cooquoi.Context.Market.Domain.ProductHistories;

public readonly record struct ProductHistoryId(Guid Value)
{
    public static ProductHistoryId New() => new(Guid.CreateVersion7());
}
