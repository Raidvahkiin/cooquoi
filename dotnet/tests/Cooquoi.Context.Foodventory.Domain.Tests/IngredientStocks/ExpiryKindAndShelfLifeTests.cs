using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

namespace Cooquoi.Context.Foodventory.Domain.Tests.IngredientStocks;

public sealed class ExpiryKindAndShelfLifeTests
{
    private static readonly PantryTarget Fridge = new(PantryId.New(), StorageType.Fridge);
    private static readonly PantryTarget Freezer = new(PantryId.New(), StorageType.Freezer);
    private static readonly PantryTarget NoStorage = new(PantryId.New(), null);

    private static (IngredientStockAggregate Stock, StockItemEntity Item) WithItem(ExpiryKind kind = ExpiryKind.Estimated)
    {
        var facts = TestFacts.Of(kind);
        var stock = IngredientStockAggregate.Create(new NewIngredientStock(IngredientStockId.New(), Guid.NewGuid(), facts));
        var item = stock.Restock([new NewStockLine(StockItemId.New(), new Quantity(2m, TestFacts.Pack), null, StockSourceType.Receipt)], facts, TestFacts.Today, TestFacts.Today)[0];
        stock.ClearDomainEvents();
        return (stock, item);
    }

    private static void PutAway(IngredientStockAggregate stock, StockItemEntity item, PantryTarget target, int? days) =>
        stock.MoveItem(item.Id, target, null, days is { } d ? TestFacts.Today.AddDays(d) : null, TestFacts.Of(), StockItemId.New());

    [Fact]
    public void Override_makes_the_effective_kind_and_leaves_dates_alone()
    {
        var (stock, item) = WithItem();
        var expiry = item.Expiry;

        stock.OverrideExpiryKind(ExpiryKind.Printed);

        stock.EffectiveExpiryKind.ShouldBe(ExpiryKind.Printed);
        stock.ExpiryKind.ShouldBe(ExpiryKind.Estimated);
        item.Expiry.ShouldBe(expiry);
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBe(new ExpiryKindOverriddenDomainEvent(stock.Id, ExpiryKind.Printed));
    }

    [Fact]
    public void Override_cleared_falls_back_to_the_copied_kind_and_the_same_override_raises_nothing()
    {
        var (stock, _) = WithItem();
        stock.OverrideExpiryKind(ExpiryKind.LongLife);
        stock.ClearDomainEvents();

        stock.OverrideExpiryKind(ExpiryKind.LongLife);
        stock.DomainEvents.ShouldBeEmpty();

        stock.OverrideExpiryKind(null);
        stock.EffectiveExpiryKind.ShouldBe(ExpiryKind.Estimated);
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBe(new ExpiryKindOverriddenDomainEvent(stock.Id, null));
    }

    [Fact]
    public void ChangeFoodpediaExpiryKind_follows_Foodpedia_unless_overridden_and_leaves_dates_alone()
    {
        var (stock, item) = WithItem();
        var expiry = item.Expiry;
        stock.OverrideExpiryKind(ExpiryKind.Printed);

        stock.ChangeFoodpediaExpiryKind(ExpiryKind.LongLife);

        stock.ExpiryKind.ShouldBe(ExpiryKind.LongLife);
        stock.EffectiveExpiryKind.ShouldBe(ExpiryKind.Printed);
        item.Expiry.ShouldBe(expiry);
    }

    [Fact]
    public void FV15_a_typed_expiry_at_put_away_into_a_storage_is_remembered_and_proposed_next_time()
    {
        var (stock, item) = WithItem();
        stock.OverrideExpiryKind(null);
        stock.ClearDomainEvents();

        PutAway(stock, item, Freezer, days: 90);

        stock.RememberedShelfLives.DaysFor(StorageType.Freezer).ShouldBe(90);
        stock.DomainEvents.OfType<ShelfLifeRememberedDomainEvent>().ShouldHaveSingleItem()
            .ShouldBe(new ShelfLifeRememberedDomainEvent(stock.Id, StorageType.Freezer, 90));

        var other = stock.Restock([new NewStockLine(StockItemId.New(), new Quantity(1m, TestFacts.Pack), null, StockSourceType.Receipt)], TestFacts.Of(), TestFacts.Today, TestFacts.Today)[0];
        PutAway(stock, other, new PantryTarget(PantryId.New(), StorageType.Freezer), days: null);
        other.Expiry.ShouldBe(new Expiry(TestFacts.Today.AddDays(90), ExpirySource.Proposed));
    }

    [Theory]
    [InlineData(ExpiryKind.Printed)]
    [InlineData(ExpiryKind.LongLife)]
    public void FV15_nothing_is_remembered_unless_the_effective_kind_is_estimated(ExpiryKind kind)
    {
        var (stock, item) = WithItem();
        stock.OverrideExpiryKind(kind);
        stock.ClearDomainEvents();

        PutAway(stock, item, Fridge, days: 10);

        stock.RememberedShelfLives.Items.ShouldBeEmpty();
        stock.DomainEvents.OfType<ShelfLifeRememberedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public void FV15_nothing_is_remembered_without_a_storage_or_a_typed_date()
    {
        var (stock, item) = WithItem();
        PutAway(stock, item, NoStorage, days: 10);
        PutAway(stock, item, Fridge, days: null);

        stock.RememberedShelfLives.Items.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void FV15_days_not_above_zero_are_ignored(int days)
    {
        var (stock, item) = WithItem();

        PutAway(stock, item, Fridge, days);

        stock.RememberedShelfLives.Items.ShouldBeEmpty();
    }

    [Fact]
    public void FV15_one_per_storage_and_the_last_one_wins()
    {
        var (stock, item) = WithItem();

        PutAway(stock, item, Fridge, days: 4);
        PutAway(stock, item, Freezer, days: 60);
        PutAway(stock, item, Fridge, days: 6);

        stock.RememberedShelfLives.Items.ShouldBe([new RememberedShelfLife(StorageType.Freezer, 60), new RememberedShelfLife(StorageType.Fridge, 6)], ignoreOrder: true);
    }

    [Fact]
    public void FV8_remembered_days_come_before_the_Foodpedia_shelf_life_for_the_storage()
    {
        var remembered = RememberedShelfLives.Restore([new RememberedShelfLife(StorageType.Fridge, 9)]);

        ExpiryProposer.Propose(null, ExpiryKind.Estimated, StorageType.Fridge, TestFacts.Today, TestFacts.Of(), remembered)
            .ShouldBe(new Expiry(TestFacts.Today.AddDays(9), ExpirySource.Proposed));
        ExpiryProposer.Propose(null, ExpiryKind.Estimated, StorageType.Freezer, TestFacts.Today, TestFacts.Of(), remembered).ShouldBeNull();
    }

    [Fact]
    public void FV8_remembered_days_are_unused_while_the_kind_is_not_estimated()
    {
        var remembered = RememberedShelfLives.Restore([new RememberedShelfLife(StorageType.Fridge, 9)]);

        ExpiryProposer.Propose(null, ExpiryKind.Printed, StorageType.Fridge, TestFacts.Today, TestFacts.Of(ExpiryKind.Printed), remembered).ShouldBeNull();
    }

    [Fact]
    public void MarkIngredientRetired_twice_raises_once()
    {
        var (stock, _) = WithItem();

        stock.MarkIngredientRetired();
        stock.MarkIngredientRetired();

        stock.IngredientRetired.ShouldBeTrue();
        stock.DomainEvents.ShouldHaveSingleItem().ShouldBe(new StockIngredientRetiredDomainEvent(stock.Id, stock.IngredientId));
    }
}
