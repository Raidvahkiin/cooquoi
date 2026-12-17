namespace Cooquoi.Context.Market.Domain.ProductAliases;

public readonly record struct ProductAliasId(Guid Value)
{
    public static ProductAliasId New() => new(Guid.CreateVersion7());
}
