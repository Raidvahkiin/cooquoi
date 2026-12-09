using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.Tests.IngredientStocks;

public sealed class IngredientStockAggregateTests
{
    private static readonly FoodpediaFacts Facts = TestFacts.Of();
    private static readonly PantryTarget Fridge = new(PantryId.New(), StorageType.Fridge);
    private static readonly PantryTarget Freezer = new(PantryId.New(), StorageType.Freezer);

    private static IngredientStockAggregate Existing()
    {
        var stock = IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), Guid.NewGuid(), Facts));
        stock.ClearDomainEvents();
        return stock;
    }

    private static (IngredientStockAggregate Stock, StockItemEntity Item) WithItem(decimal amount = 2m, Unit? unit = null)
    {
        var stock = Existing();
        var item = stock.Restock([new NewStockLine(StockItemId.New(), new Quantity(amount, unit ?? TestFacts.Pack), null, StockSourceType.Market)], Facts, TestFacts.Today, TestFacts.Today)[0];
        stock.ClearDomainEvents();
        return (stock, item);
    }

    [Fact]
    public void FV3_Create_refuses_a_retired_ingredient()
    {
        Should.Throw<DomainException>(() => IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), Guid.NewGuid(), TestFacts.Of(active: false))))
            .Error.ShouldBe(IngredientStockError.IngredientRetired);
    }

    [Fact]
    public void Create_copies_the_Foodpedia_facts_and_raises_IngredientStockCreated()
    {
        var stock = IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), Guid.NewGuid(), Facts));

        stock.IngredientId.ShouldBe(Facts.IngredientId);
        stock.BaseUnit.ShouldBe(Unit.Gram);
        stock.ExpiryKind.ShouldBe(ExpiryKind.Estimated);
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBe(new IngredientStockCreatedDomainEvent(stock.Id, Facts.IngredientId));
    }

    [Fact]
    public void FV3_restock_creates_items_with_no_pantry_normalized_with_expiry_and_raises_ItemsRestocked()
    {
        var stock = Existing();
        var typed = TestFacts.Today.AddDays(2);

        var items = stock.Restock(
            [
                new NewStockLine(StockItemId.New(), new Quantity(2m, TestFacts.Pack), null, StockSourceType.Manual),
                new NewStockLine(StockItemId.New(), new Quantity(1m, TestFacts.Can), typed, StockSourceType.Manual),
            ],
            Facts,
            TestFacts.Today,
            TestFacts.Today);

        items.ShouldAllBe(item => item.PantryId == null && item.AddedOn == TestFacts.Today);
        items[0].Remaining.ShouldBe(2m);
        items[0].Normalized.ShouldBe(1000m);
        items[0].Expiry.ShouldBe(new Expiry(TestFacts.Today.AddDays(5), ExpirySource.Proposed));
        items[1].Normalized.ShouldBeNull();
        items[1].Expiry.ShouldBe(new Expiry(typed, ExpirySource.Manual));
        stock.Total.ShouldBe(1000m);
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<ItemsRestockedDomainEvent>().ItemIds.ShouldBe([items[0].Id, items[1].Id]);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-7, true)]
    [InlineData(-8, false)]
    [InlineData(1, false)]
    public void R4_occurredOn_is_within_the_last_7_days_and_never_ahead(int daysFromToday, bool accepted)
    {
        var stock = Existing();
        var occurredOn = TestFacts.Today.AddDays(daysFromToday);
        var line = new NewStockLine(StockItemId.New(), new Quantity(1m, TestFacts.Pack), null, StockSourceType.Manual);

        if (accepted)
        {
            stock.Restock([line], Facts, TestFacts.Today, occurredOn).ShouldHaveSingleItem().AddedOn.ShouldBe(occurredOn);
            return;
        }

        Should.Throw<DomainException>(() => stock.Restock([line], Facts, TestFacts.Today, occurredOn))
            .Error.ShouldBe(IngredientStockError.OccurredOnOutOfRange);
        stock.Items.ShouldBeEmpty();
    }

    [Fact]
    public void FV3_a_retired_ingredient_cannot_be_restocked()
    {
        var stock = Existing();

        Should.Throw<DomainException>(() => stock.Restock(
                [new NewStockLine(StockItemId.New(), new Quantity(1m, Unit.Gram), null, StockSourceType.Manual)], TestFacts.Of(active: false), TestFacts.Today, TestFacts.Today))
            .Error.ShouldBe(IngredientStockError.IngredientRetired);
        stock.Items.ShouldBeEmpty();
    }

    [Fact]
    public void FV9_a_move_without_quantity_moves_the_whole_item_and_recomputes_the_proposed_expiry()
    {
        var (stock, item) = WithItem();

        stock.MoveItem(item.Id, Freezer, null, null, Facts, StockItemId.New());

        stock.Items.ShouldHaveSingleItem().PantryId.ShouldBe(Freezer.PantryId);
        item.Expiry.ShouldBeNull();
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBe(
            new StockItemMovedDomainEvent(stock.Id, item.Id, null, Freezer.PantryId, 2m, TestFacts.Pack, null));
    }

    [Fact]
    public void FV9_moving_the_whole_item_to_its_own_pantry_changes_nothing_and_raises_no_event()
    {
        var (stock, item) = WithItem();
        stock.MoveItem(item.Id, Fridge, null, null, Facts, StockItemId.New());
        stock.ClearDomainEvents();
        var expiry = item.Expiry;

        stock.MoveItem(item.Id, Fridge, null, null, Facts, StockItemId.New());

        item.PantryId.ShouldBe(Fridge.PantryId);
        item.Expiry.ShouldBe(expiry);
        stock.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void FV4_an_amount_that_rounds_to_zero_in_the_entered_unit_is_rejected_with_the_typed_amount_and_unit()
    {
        var (stock, item) = WithItem();

        var error = Should.Throw<DomainException>(() => stock.MoveItem(item.Id, Fridge, new Quantity(0.1m, Unit.Gram), null, Facts, StockItemId.New()));

        error.Error.ShouldBe(IngredientStockError.InvalidQuantity);
        error.Parameters["amount"].ShouldBe(0.1m);
        error.Parameters["unit"].ShouldBe("g");
    }

    [Fact]
    public void FV9_a_typed_expiry_at_put_away_is_manual()
    {
        var (stock, item) = WithItem();
        var typed = TestFacts.Today.AddDays(30);

        stock.MoveItem(item.Id, Freezer, null, typed, Facts, StockItemId.New());

        item.Expiry.ShouldBe(new Expiry(typed, ExpirySource.Manual));
    }

    [Fact]
    public void R1_a_restock_reusing_an_id_of_the_same_IngredientStock_is_already_exists()
    {
        var (stock, item) = WithItem();

        Should.Throw<DomainException>(() => stock.Restock(
                [new NewStockLine(item.Id, new Quantity(1m, TestFacts.Pack), null, StockSourceType.Manual)], Facts, TestFacts.Today, TestFacts.Today))
            .Error.ShouldBe(CommonError.AlreadyExists);
    }

    [Fact]
    public void R1_a_restock_repeating_an_id_within_its_lines_is_already_exists()
    {
        var stock = Existing();
        var id = StockItemId.New();

        Should.Throw<DomainException>(() => stock.Restock(
                [new NewStockLine(id, new Quantity(1m, TestFacts.Pack), null, StockSourceType.Manual), new NewStockLine(id, new Quantity(1m, TestFacts.Pack), null, StockSourceType.Manual)],
                Facts, TestFacts.Today, TestFacts.Today))
            .Error.ShouldBe(CommonError.AlreadyExists);
    }

    [Fact]
    public void FV9_a_quantity_below_remaining_splits_and_the_new_item_keeps_source_and_added_on()
    {
        var (stock, item) = WithItem();

        stock.MoveItem(item.Id, Fridge, new Quantity(250m, Unit.Gram), null, Facts, StockItemId.New());

        var split = stock.Items.Where(candidate => candidate.Id != item.Id).ShouldHaveSingleItem();
        split.PantryId.ShouldBe(Fridge.PantryId);
        split.Entered.ShouldBe(new Quantity(0.5m, TestFacts.Pack));
        split.Normalized.ShouldBe(250m);
        split.Source.ShouldBe(StockSourceType.Market);
        split.AddedOn.ShouldBe(item.AddedOn);
        item.PantryId.ShouldBeNull();
        item.Remaining.ShouldBe(1.5m);
        item.Normalized.ShouldBe(750m);
        stock.Total.ShouldBe(1000m);
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBe(
            new StockItemMovedDomainEvent(stock.Id, item.Id, null, Fridge.PantryId, 0.5m, TestFacts.Pack, split.Id));
    }

    [Fact]
    public void FV9_a_quantity_equal_to_remaining_is_a_whole_move()
    {
        var (stock, item) = WithItem();

        stock.MoveItem(item.Id, Fridge, new Quantity(1m, Unit.Kilogram), null, Facts, StockItemId.New());

        stock.Items.ShouldHaveSingleItem().PantryId.ShouldBe(Fridge.PantryId);
    }

    [Fact]
    public void FV9_a_quantity_above_remaining_is_rejected()
    {
        var (stock, item) = WithItem();

        Should.Throw<DomainException>(() => stock.MoveItem(item.Id, Fridge, new Quantity(3m, TestFacts.Pack), null, Facts, StockItemId.New()))
            .Error.ShouldBe(IngredientStockError.QuantityExceedsRemaining);
        item.PantryId.ShouldBeNull();
    }

    [Fact]
    public void FV9_a_quantity_with_no_path_to_the_entered_unit_is_rejected()
    {
        var (stock, item) = WithItem();

        var error = Should.Throw<DomainException>(() => stock.MoveItem(item.Id, Fridge, new Quantity(1m, TestFacts.Can), null, Facts, StockItemId.New()));

        error.Error.ShouldBe(IngredientStockError.UnitNotConvertible);
        error.Parameters["unit"].ShouldBe("can");
    }

    [Fact]
    public void FV9_the_exact_entered_unit_splits_an_unnormalized_item()
    {
        var (stock, item) = WithItem(3m, TestFacts.Can);

        stock.MoveItem(item.Id, Fridge, new Quantity(1m, TestFacts.Can), null, Facts, StockItemId.New());

        stock.Items.Count.ShouldBe(2);
        item.Remaining.ShouldBe(2m);
        item.Normalized.ShouldBeNull();
    }

    [Fact]
    public void An_unknown_item_is_not_found()
    {
        var (stock, _) = WithItem();

        Should.Throw<DomainException>(() => stock.MoveItem(StockItemId.New(), Fridge, null, null, Facts, StockItemId.New())).Error.ShouldBe(CommonError.NotFound);
    }

    [Fact]
    public void FV14_a_replayed_market_restock_adds_nothing_and_raises_nothing()
    {
        var stock = Existing();
        var sourceRef = Guid.NewGuid();
        NewStockLine[] lines = [new(StockItemId.FromSource(sourceRef, 0), new Quantity(2m, TestFacts.Pack), null, StockSourceType.Market)];
        stock.Restock(lines, Facts, TestFacts.Today, TestFacts.Today);
        stock.ClearDomainEvents();

        stock.Restock(lines, Facts, TestFacts.Today, TestFacts.Today).ShouldBeEmpty();

        stock.Items.Count.ShouldBe(1);
        stock.DomainEvents.ShouldBeEmpty();
        StockItemId.FromSource(sourceRef, 0).ShouldBe(StockItemId.FromSource(sourceRef, 0));
        StockItemId.FromSource(sourceRef, 1).ShouldNotBe(StockItemId.FromSource(sourceRef, 0));
    }
}
