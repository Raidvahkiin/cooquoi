using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.Tests.IngredientStocks;

public sealed class HouseholdConversionTableTests
{
    private static readonly FoodpediaFacts Facts = TestFacts.Of();

    private static IngredientStockAggregate Stock(params Quantity[] restocked)
    {
        var stock = IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), Guid.NewGuid(), Facts));
        stock.Restock([.. restocked.Select(q => new NewStockLine(StockItemId.New(), q, null, StockSourceType.Manual))], Facts, TestFacts.Today, TestFacts.Today);
        stock.ClearDomainEvents();
        return stock;
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    public void FV11_amounts_must_be_above_0(decimal unitAmount, decimal baseAmount) =>
        Should.Throw<DomainException>(() => new HouseholdConversion(TestFacts.Can, unitAmount, baseAmount))
            .Error.ShouldBe(IngredientStockError.InvalidConversionAmount);

    [Fact]
    public void FV11_a_unit_that_converts_universally_needs_no_conversion() =>
        Should.Throw<DomainException>(() => HouseholdConversionTable.Empty.Define(new HouseholdConversion(Unit.Kilogram, 1m, 900m), Unit.Gram))
            .Error.ShouldBe(IngredientStockError.ConversionNotNeeded);

    [Fact]
    public void FV11_one_conversion_per_unit_the_last_replaces()
    {
        var table = HouseholdConversionTable.Empty
            .Define(new HouseholdConversion(TestFacts.Can, 1m, 400m), Unit.Gram)
            .Define(new HouseholdConversion(TestFacts.Can, 1m, 300m), Unit.Gram);

        table.Items.ShouldHaveSingleItem().BaseAmount.ShouldBe(300m);
    }

    [Fact]
    public void FV6_a_unit_reaches_a_household_conversion_through_a_universal_step()
    {
        var table = HouseholdConversionTable.Empty.Define(new HouseholdConversion(Unit.Millilitre, 100m, 103m), Unit.Gram);

        StockNormalizer.Normalize(1m, Unit.Cup, Facts, table).ShouldBe(257.5m);
    }

    [Fact]
    public void FV6_a_household_conversion_wins_over_the_Foodpedia_default_and_re_normalizes()
    {
        var stock = Stock(new Quantity(2m, TestFacts.Pack));
        var conversion = new HouseholdConversion(TestFacts.Pack, 1m, 450m);

        stock.DefineConversion(conversion, Facts);

        stock.Items[0].Normalized.ShouldBe(900m);
        stock.Conversions.Items.ShouldBe([conversion]);
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBe(new HouseholdConversionDefinedDomainEvent(stock.Id, TestFacts.Pack, 1m, 450m));
    }

    [Fact]
    public void FV6_removing_a_household_conversion_falls_back_to_the_Foodpedia_default()
    {
        var stock = Stock(new Quantity(2m, TestFacts.Pack));
        stock.DefineConversion(new HouseholdConversion(TestFacts.Pack, 1m, 450m), Facts);
        stock.ClearDomainEvents();

        stock.RemoveConversion(TestFacts.Pack, Facts);

        stock.Items[0].Normalized.ShouldBe(1000m);
        stock.Conversions.Items.ShouldBeEmpty();
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBe(new HouseholdConversionRemovedDomainEvent(stock.Id, TestFacts.Pack));
    }

    [Fact]
    public void FV6_an_unnormalized_item_becomes_normalized_and_the_level_follows()
    {
        var stock = Stock(new Quantity(2m, TestFacts.Can));
        stock.SetThreshold(new Threshold(500m, null));
        stock.ClearDomainEvents();

        stock.DefineConversion(new HouseholdConversion(TestFacts.Can, 1m, 400m), Facts);

        stock.Items[0].Normalized.ShouldBe(800m);
        stock.Level.ShouldBe(StockLevel.Ok);
        stock.DomainEvents.OfType<StockRunningLowDomainEvent>().ShouldHaveSingleItem().Level.ShouldBe(StockLevel.Ok);
    }

    [Fact]
    public void FV11_the_same_conversion_again_or_removing_none_raises_nothing()
    {
        var stock = Stock(new Quantity(2m, TestFacts.Can));
        stock.DefineConversion(new HouseholdConversion(TestFacts.Can, 1m, 400m), Facts);
        stock.ClearDomainEvents();

        stock.DefineConversion(new HouseholdConversion(TestFacts.Can, 1m, 400m), Facts);
        stock.RemoveConversion(TestFacts.Pack, Facts);

        stock.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void FV6_new_Foodpedia_conversions_re_normalize_and_the_same_facts_twice_raise_nothing()
    {
        var stock = Stock(new Quantity(1m, TestFacts.Can));
        stock.SetThreshold(new Threshold(100m, null));
        stock.ClearDomainEvents();
        var facts = Facts with { DefaultFactors = new Dictionary<Unit, decimal> { [TestFacts.Pack] = 500m, [TestFacts.Can] = 300m } };

        stock.ApplyFoodpediaConversions(facts);
        stock.Items[0].Normalized.ShouldBe(300m);
        stock.DomainEvents.OfType<StockRunningLowDomainEvent>().ShouldHaveSingleItem().Level.ShouldBe(StockLevel.Ok);
        stock.ClearDomainEvents();

        stock.ApplyFoodpediaConversions(facts);

        stock.DomainEvents.ShouldBeEmpty();
    }
}
