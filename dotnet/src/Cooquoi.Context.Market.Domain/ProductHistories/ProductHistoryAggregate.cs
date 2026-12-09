using Cooquoi.Context.Market.Domain.Products;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.ProductHistories;

/// <summary>One per household and product: first and last add dates and the count, for "add again" (Q4). Advisory, never changes stock.</summary>
public sealed class ProductHistoryAggregate : AggregateRoot<ProductHistoryId>
{
    private ProductHistoryAggregate() { }

    public Guid HouseholdId { get; private set; }
    public ProductId ProductId { get; private set; }
    public DateOnly FirstAddedOn { get; private set; }
    public DateOnly LastAddedOn { get; private set; }
    public int TimesAdded { get; private set; }

    /// <summary>The first add of the product by the household.</summary>
    public static ProductHistoryAggregate Start(ProductHistoryId id, Guid householdId, ProductId productId, DateOnly on) =>
        new() { Id = id, HouseholdId = householdId, ProductId = productId, FirstAddedOn = on, LastAddedOn = on, TimesAdded = 1 };

    /// <summary>A later add; an offline replay may carry an earlier day than the last one.</summary>
    public void RecordAdd(DateOnly on)
    {
        FirstAddedOn = on < FirstAddedOn ? on : FirstAddedOn;
        LastAddedOn = on > LastAddedOn ? on : LastAddedOn;
        TimesAdded++;
    }
}
