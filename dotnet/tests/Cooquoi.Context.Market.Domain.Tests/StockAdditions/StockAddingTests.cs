using Cooquoi.Context.Market.Domain.ProductHistories;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.StockAdditions;

namespace Cooquoi.Context.Market.Domain.Tests.StockAdditions;

public sealed class StockAddingTests
{
    private static readonly Guid Household = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 12, 10);

    private static ProductAggregate Chips() => ProductAggregate.CreateForHousehold(
        ProductId.New(), Household, new ProductDetails(new ProductName("Chips"), null, null, null), ProductSource.Household, null);

    [Fact]
    public void Add_records_the_addition_starts_missing_histories_once_and_updates_existing_ones()
    {
        var known = Chips();
        var fresh = Chips();
        var history = ProductHistoryAggregate.Start(ProductHistoryId.New(), Household, known.Id, Today.AddDays(-30));
        var request = new NewStockAddition(
            StockAdditionId.New(),
            Household,
            [new(known.Id), new(fresh.Id), new(fresh.Id, 2m)],
            new Dictionary<ProductId, ProductAggregate> { [known.Id] = known, [fresh.Id] = fresh },
            Today);

        var result = StockAdding.Add(request, new Dictionary<ProductId, ProductHistoryAggregate> { [known.Id] = history }, ProductHistoryId.New);

        result.Addition.Id.ShouldBe(request.Id);
        result.Addition.Lines.Count.ShouldBe(3);
        history.TimesAdded.ShouldBe(2);
        history.LastAddedOn.ShouldBe(Today);
        var started = result.NewHistories.ShouldHaveSingleItem();
        started.ProductId.ShouldBe(fresh.Id);
        started.TimesAdded.ShouldBe(1);
    }
}
