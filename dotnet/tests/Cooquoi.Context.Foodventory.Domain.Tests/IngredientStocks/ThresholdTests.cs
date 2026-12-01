using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.Tests.IngredientStocks;

public sealed class ThresholdTests
{
    private static readonly FoodpediaFacts Facts = TestFacts.Of();

    private static IngredientStockAggregate WithThreshold(decimal? low, decimal? over, params Quantity[] restocked)
    {
        var stock = IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), Guid.NewGuid(), Facts));
        stock.SetThreshold(new Threshold(low, over));
        if (restocked.Length > 0)
        {
            Restock(stock, restocked);
        }

        stock.ClearDomainEvents();
        return stock;
    }

    private static void Restock(IngredientStockAggregate stock, params Quantity[] quantities) =>
        stock.Restock([.. quantities.Select(q => new NewStockLine(StockItemId.New(), q, null, StockSourceType.Manual))], Facts, TestFacts.Today, TestFacts.Today);

    public static readonly TheoryData<decimal?, decimal?> ValidLevels = new() { { null, null }, { 0m, null }, { null, 0m }, { 0m, 0.5m } };

    public static readonly TheoryData<decimal?, decimal?> InvalidLevels = new() { { -1m, null }, { null, -1m }, { 500m, 500m }, { 500m, 100m } };

    [Theory]
    [MemberData(nameof(ValidLevels))]
    public void FV10_levels_of_0_or_more_with_over_above_low_are_valid(decimal? low, decimal? over) =>
        Should.NotThrow(() => new Threshold(low, over));

    [Theory]
    [MemberData(nameof(InvalidLevels))]
    public void FV10_a_negative_level_or_over_not_above_low_is_rejected(decimal? low, decimal? over) =>
        Should.Throw<DomainException>(() => new Threshold(low, over)).Error.ShouldBe(IngredientStockError.InvalidThreshold);

    [Fact]
    public void FV10_setting_a_threshold_raises_StockThresholdSet_and_evaluates_the_level()
    {
        var stock = IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), Guid.NewGuid(), Facts));
        stock.ClearDomainEvents();
        stock.Level.ShouldBe(StockLevel.NoThreshold);

        stock.SetThreshold(new Threshold(100m, null));

        stock.Level.ShouldBe(StockLevel.Low);
        stock.DomainEvents.ShouldBe([
            new StockThresholdSetDomainEvent(stock.Id, 100m, null),
            new StockRunningLowDomainEvent(stock.Id, stock.IngredientId, StockLevel.Low, 0m),
        ]);
    }

    [Fact]
    public void FV10_the_same_threshold_again_raises_nothing()
    {
        var stock = WithThreshold(100m, 900m);

        stock.SetThreshold(new Threshold(100m, 900m));

        stock.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void FV10_clearing_the_threshold_leaves_low_stock_with_no_threshold()
    {
        var stock = WithThreshold(100m, null);

        stock.SetThreshold(new Threshold(null, null));

        stock.Threshold.ShouldBeNull();
        stock.Level.ShouldBe(StockLevel.NoThreshold);
        stock.DomainEvents.ShouldBe([
            new StockThresholdSetDomainEvent(stock.Id, null, null),
            new StockRunningLowDomainEvent(stock.Id, stock.IngredientId, StockLevel.NoThreshold, 0m),
        ]);
    }

    [Fact]
    public void FV12_a_restock_crossing_over_raises_StockOverstocked_once()
    {
        var stock = WithThreshold(null, 800m);

        Restock(stock, new Quantity(2m, TestFacts.Pack));
        Restock(stock, new Quantity(1m, TestFacts.Pack));

        stock.Level.ShouldBe(StockLevel.Over);
        stock.DomainEvents.OfType<StockOverstockedDomainEvent>().ShouldHaveSingleItem()
            .ShouldBe(new StockOverstockedDomainEvent(stock.Id, stock.IngredientId, StockLevel.Over, 1000m));
    }

    [Fact]
    public void FV12_a_consumption_crossing_low_raises_StockRunningLow_once()
    {
        var stock = WithThreshold(600m, null, new Quantity(2m, TestFacts.Pack));

        stock.ConsumeFromStock(new Quantity(500m, Unit.Gram), null, Facts);
        stock.ConsumeFromStock(new Quantity(100m, Unit.Gram), null, Facts);

        stock.Level.ShouldBe(StockLevel.Low);
        stock.DomainEvents.OfType<StockRunningLowDomainEvent>().ShouldHaveSingleItem()
            .ShouldBe(new StockRunningLowDomainEvent(stock.Id, stock.IngredientId, StockLevel.Low, 500m));
    }

    [Fact]
    public void FV12_leaving_low_stock_raises_StockRunningLow_back_to_ok()
    {
        var stock = WithThreshold(600m, null);

        Restock(stock, new Quantity(2m, TestFacts.Pack));

        stock.DomainEvents.OfType<StockRunningLowDomainEvent>().ShouldHaveSingleItem().Level.ShouldBe(StockLevel.Ok);
    }

    [Fact]
    public void FV12_going_from_low_to_over_raises_both()
    {
        var stock = WithThreshold(100m, 800m);

        Restock(stock, new Quantity(2m, TestFacts.Pack));

        stock.DomainEvents.OfType<StockRunningLowDomainEvent>().ShouldHaveSingleItem().Level.ShouldBe(StockLevel.Over);
        stock.DomainEvents.OfType<StockOverstockedDomainEvent>().ShouldHaveSingleItem().Level.ShouldBe(StockLevel.Over);
    }

    [Fact]
    public void FV12_items_with_no_pantry_count_and_unnormalized_items_are_ignored()
    {
        var stock = WithThreshold(600m, null);

        Restock(stock, new Quantity(1m, TestFacts.Pack), new Quantity(5m, TestFacts.Can));

        stock.Items.ShouldAllBe(item => item.PantryId == null);
        stock.Level.ShouldBe(StockLevel.Low);
        stock.DomainEvents.OfType<StockRunningLowDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public void FV12_discarding_and_adjusting_re_evaluate_the_level()
    {
        var stock = WithThreshold(600m, 1200m, new Quantity(1m, TestFacts.Pack), new Quantity(1m, TestFacts.Pack));

        stock.AdjustItem(stock.Items[0].Id, 3m, Facts);
        stock.Level.ShouldBe(StockLevel.Over);
        stock.DiscardItem(stock.Items[0].Id, DiscardReason.Spoiled);
        stock.Level.ShouldBe(StockLevel.Low);
    }
}
