namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>Client-supplied for offline replay; also the <c>sourceRef</c> of the Foodventory restock (MK9).</summary>
public readonly record struct StockAdditionId(Guid Value)
{
    public static StockAdditionId New() => new(Guid.CreateVersion7());
}
