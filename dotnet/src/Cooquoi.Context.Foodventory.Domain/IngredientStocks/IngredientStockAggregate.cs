using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>Everything one household holds of one ingredient, put away or not.</summary>
public sealed partial class IngredientStockAggregate : AggregateRoot<IngredientStockId>
{
    private readonly List<StockItemEntity> _items = [];

    private IngredientStockAggregate() { }

    public Guid HouseholdId { get; private set; }
    public Guid IngredientId { get; private set; }
    public Unit BaseUnit { get; private set; } = null!;

    /// <summary>Items currently held (remaining &gt; 0).</summary>
    public IReadOnlyList<StockItemEntity> Items => _items;

    /// <summary>Sum of normalized amounts, items with no pantry included; unnormalized items are left out.</summary>
    public decimal Total => _items.Sum(item => item.Normalized ?? 0m);

    public static IngredientStockAggregate Create(NewIngredientStock request)
    {
        Ensure.That(request.Facts.Active, IngredientStockError.IngredientRetired, ("ingredientId", request.Facts.IngredientId));
        var stock = new IngredientStockAggregate
        {
            Id = request.Id,
            HouseholdId = request.HouseholdId,
            IngredientId = request.Facts.IngredientId,
            BaseUnit = request.Facts.BaseUnit,
            ExpiryKind = request.Facts.ExpiryKind,
        };
        stock.Raise(new IngredientStockCreatedDomainEvent(stock.Id, stock.IngredientId));
        return stock;
    }

    /// <summary>Adds one item per line, with no pantry, normalized (FV6) and with a proposed expiry when none is typed (FV8).</summary>
    public IReadOnlyList<StockItemEntity> Restock(IReadOnlyList<NewStockLine> lines, FoodpediaFacts facts, DateOnly today, DateOnly occurredOn)
    {
        // R4: the shopping day is at most 7 days back, never ahead
        Ensure.That(occurredOn >= today.AddDays(-7) && occurredOn <= today, IngredientStockError.OccurredOnOutOfRange, ("occurredOn", occurredOn));
        // FV3
        Ensure.That(facts.Active, IngredientStockError.IngredientRetired, ("ingredientId", IngredientId));

        // FV14: a replayed market line (same derived id) is skipped, not rejected
        // shortcut: a fully consumed and deleted item would be re-added on a replay; upgrade if consumed items are ever deleted
        lines = [.. lines.Where(line => line.Source != StockSourceType.Market || _items.All(item => item.Id != line.Id))];
        if (lines.Count == 0)
        {
            return [];
        }

        EnsureIdsFree([.. lines.Select(line => line.Id)]);
        var items = lines.Select(line => StockItemEntity.Create(
                line.Id,
                pantryId: null,
                line.Quantity,
                StockNormalizer.Normalize(line.Quantity.Amount, line.Quantity.Unit, facts, Conversions),
                line.Expiry is { } date
                    ? new Expiry(date, ExpirySource.Manual)
                    : ExpiryProposer.Propose(current: null, EffectiveExpiryKind, storage: null, occurredOn, facts, RememberedShelfLives),
                occurredOn,
                line.Source))
            .ToList();
        _items.AddRange(items);
        Raise(new ItemsRestockedDomainEvent(Id, [.. items.Select(item => item.Id)]));
        AfterTotalChanged();
        return items;
    }

    /// <summary>
    /// FV9: puts away or moves the whole item, or splits off <paramref name="amount"/> into a new item (<paramref name="splitId"/>) in the target.
    /// A typed <paramref name="expiry"/> is manual; otherwise a proposed one is recomputed for the target storage (FV8).
    /// </summary>
    public void MoveItem(
        StockItemId itemId, PantryTarget target, Quantity? amount, DateOnly? expiry, FoodpediaFacts facts, StockItemId splitId)
    {
        var item = Find(itemId);
        var moved = amount is null ? item.Remaining : StockConsumption.ToEnteredUnit(IngredientId, item, amount, facts, Conversions);
        // FV9
        Ensure.That(
            moved <= item.Remaining,
            IngredientStockError.QuantityExceedsRemaining,
            ("amount", moved),
            ("unit", item.Entered.Unit.Code),
            ("remaining", item.Remaining));

        if (RememberedShelfLives.TryLearn(EffectiveExpiryKind, expiry, target.Storage, item.AddedOn, out var learned, out var shelfLife))
        {
            RememberedShelfLives = learned;
            Raise(new ShelfLifeRememberedDomainEvent(Id, shelfLife.Storage, shelfLife.Days));
        }

        var newExpiry = expiry is { } date
            ? new Expiry(date, ExpirySource.Manual)
            : ExpiryProposer.Propose(item.Expiry, EffectiveExpiryKind, target.Storage, item.AddedOn, facts, RememberedShelfLives);
        var from = item.PantryId;

        if (moved == item.Remaining)
        {
            if (from == target.PantryId && newExpiry == item.Expiry)
            {
                return;
            }

            item.MoveTo(target.PantryId, newExpiry);
            Raise(new StockItemMovedDomainEvent(Id, item.Id, from, target.PantryId, moved, item.Entered.Unit, SplitItemId: null));
            return;
        }

        SplitOff(item, moved, target, newExpiry, facts, splitId);
    }

    private void SplitOff(StockItemEntity item, decimal moved, PantryTarget target, Expiry? newExpiry, FoodpediaFacts facts, StockItemId splitId)
    {
        EnsureIdsFree([splitId]);
        var unit = item.Entered.Unit;
        var split = StockItemEntity.Create(
            splitId,
            target.PantryId,
            new Quantity(moved, unit),
            StockNormalizer.Normalize(moved, unit, facts, Conversions),
            newExpiry,
            item.AddedOn,
            item.Source);
        item.Reduce(moved, StockNormalizer.Normalize(item.Remaining - moved, unit, facts, Conversions));
        _items.Add(split);
        Raise(new StockItemMovedDomainEvent(Id, item.Id, item.PantryId, target.PantryId, moved, unit, split.Id));
    }

    /// <summary>Removes the item, whatever remains of it, unconsumed.</summary>
    public void DiscardItem(StockItemId itemId, DiscardReason reason)
    {
        var item = Find(itemId);
        _items.Remove(item);
        Raise(new StockItemDiscardedDomainEvent(Id, item.Id, reason, item.Remaining, item.Entered.Unit));
        AfterTotalChanged();
    }

    /// <summary>Corrects what remains, in the entered unit (FV4, FV5): 0 depletes the item, more than entered is allowed.</summary>
    public void AdjustItem(StockItemId itemId, decimal remaining, FoodpediaFacts facts)
    {
        var item = Find(itemId);
        // FV4, FV5
        Ensure.That(remaining >= 0 && decimal.Round(remaining, 3) == remaining, IngredientStockError.InvalidQuantity, ("remaining", remaining));

        if (remaining == item.Remaining)
        {
            return;
        }

        var unit = item.Entered.Unit;
        if (remaining == 0)
        {
            _items.Remove(item);
        }
        else
        {
            item.Adjust(remaining, StockNormalizer.Normalize(remaining, unit, facts, Conversions));
        }

        Raise(new StockItemAdjustedDomainEvent(Id, item.Id, remaining, unit));
        AfterTotalChanged();
    }

    /// <summary>FV8: a typed date is manual and may be in the past; none clears the expiry.</summary>
    public void SetItemExpiry(StockItemId itemId, DateOnly? date)
    {
        var item = Find(itemId);
        var expiry = date is { } typed ? new Expiry(typed, ExpirySource.Manual) : null;
        if (expiry == item.Expiry)
        {
            return;
        }

        item.SetExpiry(expiry);
        Raise(new StockItemExpiryChangedDomainEvent(Id, item.Id, expiry));
    }

    /// <summary>R1: a client-supplied id already held by this stock (or repeated) is 409; other stocks' ids are caught by the primary key.</summary>
    private void EnsureIdsFree(IReadOnlyList<StockItemId> ids)
    {
        var seen = _items.Select(item => item.Id).ToHashSet();
        foreach (var id in ids.Where(id => !seen.Add(id)))
        {
            throw CommonError.AlreadyExists.ToException(("resource", "StockItem"), ("id", id.Value));
        }
    }

    private StockItemEntity Find(StockItemId itemId) =>
        _items.FirstOrDefault(candidate => candidate.Id == itemId)
        ?? throw CommonError.NotFound.ToException(("resource", "StockItem"), ("id", itemId.Value));
}