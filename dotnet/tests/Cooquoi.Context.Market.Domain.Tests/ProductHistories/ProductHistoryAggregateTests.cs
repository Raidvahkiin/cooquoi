using Cooquoi.Context.Market.Domain.ProductHistories;
using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.Tests.ProductHistories;

public sealed class ProductHistoryAggregateTests
{
    private static readonly DateOnly Day = new(2026, 12, 10);

    private static ProductHistoryAggregate Start() =>
        ProductHistoryAggregate.Start(ProductHistoryId.New(), Guid.NewGuid(), ProductId.New(), Day);

    [Fact]
    public void Start_counts_one_add_on_that_day()
    {
        var history = Start();

        history.FirstAddedOn.ShouldBe(Day);
        history.LastAddedOn.ShouldBe(Day);
        history.TimesAdded.ShouldBe(1);
    }

    [Fact]
    public void RecordAdd_moves_the_last_day_and_counts()
    {
        var history = Start();

        history.RecordAdd(Day.AddDays(3));

        history.FirstAddedOn.ShouldBe(Day);
        history.LastAddedOn.ShouldBe(Day.AddDays(3));
        history.TimesAdded.ShouldBe(2);
    }

    [Fact]
    public void RecordAdd_of_an_earlier_day_replayed_offline_moves_the_first_day_only()
    {
        var history = Start();

        history.RecordAdd(Day.AddDays(-2));

        history.FirstAddedOn.ShouldBe(Day.AddDays(-2));
        history.LastAddedOn.ShouldBe(Day);
    }
}
