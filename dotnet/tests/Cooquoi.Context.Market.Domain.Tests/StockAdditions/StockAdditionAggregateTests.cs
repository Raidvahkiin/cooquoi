using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.StockAdditions;
using Cooquoi.Context.Market.Domain.Tests.Support;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Tests.StockAdditions;

public sealed class StockAdditionAggregateTests
{
    private static readonly Guid Household = Guid.NewGuid();
    private static readonly Guid Milk = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 12, 10);
    private static readonly LinkedIngredient MilkFacts = new(Milk, false, new HashSet<Unit> { Unit.Litre });

    private static ProductAggregate Product(PackSize? packSize = null, Guid? ingredientId = null, Guid? household = null) =>
        ProductAggregate.CreateForHousehold(
            ProductId.New(),
            household ?? Household,
            new ProductDetails(new ProductName("Lait entier"), null, ingredientId, packSize),
            ProductSource.Household,
            ingredientId is null ? null : MilkFacts);

    private static ProductAggregate LaitEntier() => Product(new PackSize(1m, Unit.Litre), Milk);

    private static ProductAggregate Chips() => Product();

    private static StockAdditionAggregate Record(IReadOnlyList<(ProductAggregate Product, AdditionInput Input)> lines, DateOnly? occurredOn = null) =>
        StockAdditionAggregate.Record(new NewStockAddition(
            StockAdditionId.New(),
            Household,
            [.. lines.Select(line => line.Input)],
            lines.Select(line => line.Product).DistinctBy(product => product.Id).ToDictionary(product => product.Id),
            Today,
            occurredOn));

    private static (ProductAggregate, AdditionInput) Line(ProductAggregate product, decimal? quantity = 1m, DateOnly? expiry = null) =>
        (product, new AdditionInput(product.Id, quantity, expiry));

    [Fact]
    public void Record_keeps_the_household_the_day_the_lines_and_raises_no_event()
    {
        var milk = LaitEntier();
        var expiry = Today.AddDays(5);

        var addition = Record([Line(milk, 2m, expiry)], Today.AddDays(-1));

        addition.HouseholdId.ShouldBe(Household);
        addition.OccurredOn.ShouldBe(Today.AddDays(-1));
        addition.Lines.ShouldHaveSingleItem().ShouldBe(
            new AdditionLine(milk.Id, 2m, expiry, new IngredientLine(Milk, 2m, Unit.Litre), null));
        addition.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void MK4_a_product_with_no_ingredient_is_not_stocked()
    {
        var line = Record([Line(Chips())]).Lines.ShouldHaveSingleItem();

        line.IngredientLine.ShouldBeNull();
        line.NotStocked.ShouldBe(NotStockedReason.NoIngredient);
    }

    [Fact]
    public void MK4_a_product_with_a_retired_ingredient_is_not_stocked()
    {
        var milk = LaitEntier();
        milk.MarkIngredientRetired();

        var line = Record([Line(milk)]).Lines.ShouldHaveSingleItem();

        line.IngredientLine.ShouldBeNull();
        line.NotStocked.ShouldBe(NotStockedReason.IngredientRetired);
    }

    [Fact]
    public void MK7_an_addition_with_no_line_is_invalid() =>
        ((Action)(() => Record([]))).ShouldFailWith(CommonError.Validation);

    [Fact]
    public void MK7_an_addition_with_51_lines_is_invalid() =>
        ((Action)(() => Record([.. Enumerable.Range(0, 51).Select(_ => Line(LaitEntier()))]))).ShouldFailWith(CommonError.Validation);

    [Fact]
    public void MK7_an_addition_with_50_lines_is_valid() =>
        Record([.. Enumerable.Range(0, 50).Select(_ => Line(LaitEntier()))]).Lines.Count.ShouldBe(50);

    [Fact]
    public void MK7_a_quantity_of_0_is_invalid() =>
        ((Action)(() => Record([Line(LaitEntier(), 0m)]))).ShouldFailWith(CommonError.Validation);

    [Fact]
    public void MK7_a_shopping_day_8_days_back_is_refused() =>
        ((Action)(() => Record([Line(LaitEntier())], Today.AddDays(-8)))).ShouldFailWith(MarketError.OccurredOnOutOfRange);

    [Fact]
    public void MK7_a_shopping_day_7_days_back_is_accepted() =>
        Record([Line(LaitEntier())], Today.AddDays(-7)).OccurredOn.ShouldBe(Today.AddDays(-7));

    [Fact]
    public void MK7_a_shopping_day_tomorrow_is_refused() =>
        ((Action)(() => Record([Line(LaitEntier())], Today.AddDays(1)))).ShouldFailWith(MarketError.OccurredOnOutOfRange);

    [Fact]
    public void MK7_a_product_of_another_household_is_not_found() =>
        ((Action)(() => Record([Line(Product(household: Guid.NewGuid()))]))).ShouldFailWith(CommonError.NotFound);

    [Fact]
    public void MK7_an_unknown_product_is_not_found()
    {
        var unknown = new AdditionInput(ProductId.New());

        ((Action)(() => Record([(LaitEntier(), unknown)]))).ShouldFailWith(CommonError.NotFound);
    }

    [Fact]
    public void MK7_the_quantity_defaults_to_1_and_the_shopping_day_to_today()
    {
        var addition = Record([Line(LaitEntier(), quantity: null)]);

        addition.OccurredOn.ShouldBe(Today);
        addition.Lines.ShouldHaveSingleItem().Quantity.ShouldBe(1m);
    }

    [Fact]
    public void MK9_no_ingredient_line_when_no_line_has_an_ingredient() =>
        Record([Line(Chips()), Line(Chips())]).IngredientLines.ShouldBeEmpty();

    [Fact]
    public void MK9_only_the_lines_with_an_ingredient_are_exposed()
    {
        var addition = Record([Line(Chips()), Line(LaitEntier(), 2m)]);

        addition.Lines.Count.ShouldBe(2);
        addition.IngredientLines.ShouldHaveSingleItem().ShouldBe(new IngredientLine(Milk, 2m, Unit.Litre));
    }
}
