using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>Everything one household holds of one ingredient, put away or not.</summary>
public sealed class IngredientStockAggregate : AggregateRoot<IngredientStockId>
{
    private readonly List<StockItemEntity> _items = [];

    private IngredientStockAggregate() { }

    public Guid HouseholdId { get; private set; }
    public Guid IngredientId { get; private set; }
    public Unit BaseUnit { get; private set; } = null!;
    public ExpiryKind ExpiryKind { get; private set; }

    /// <summary>The household's own ratios, applied before Foodpedia defaults (FV6, FV11).</summary>
    public HouseholdConversionTable Conversions { get; private set; } = HouseholdConversionTable.Empty;

    /// <summary>The household's own kind; the effective kind is this ?? <see cref="ExpiryKind"/>.</summary>
    public ExpiryKind? ExpiryKindOverride { get; private set; }

    public ExpiryKind EffectiveExpiryKind => ExpiryKindOverride ?? ExpiryKind;

    /// <summary>Days learned per storage at put-away; kept but unused while the effective kind is not estimated (FV15).</summary>
    public RememberedShelfLives RememberedShelfLives { get; private set; } = RememberedShelfLives.Empty;

    /// <summary>Set when the Foodpedia ingredient is retired; the items stay, flagged.</summary>
    public bool IngredientRetired { get; private set; }

    public Threshold? Threshold { get; private set; }

    /// <summary>The total against the threshold, re-evaluated after every change of either (FV12).</summary>
    public StockLevel Level { get; private set; }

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
        Raise(new StockItemMovedDomainEvent(Id, item.Id, from, target.PantryId, moved, unit, split.Id));
    }

    /// <summary>FV7: consumes <paramref name="amount"/> from the items of <paramref name="pantryId"/> (all when none), earliest expiry first.</summary>
    public ConsumptionResult ConsumeFromStock(Quantity amount, PantryId? pantryId, FoodpediaFacts facts)
    {
        // a stock whose items are all gone holds nothing: not found, not a shortfall
        if (_items.Count == 0)
        {
            throw CommonError.NotFound.ToException(("resource", "IngredientStock"), ("id", IngredientId));
        }

        return ConsumeFrom(_items.Where(item => pantryId is null || item.PantryId == pantryId), amount, facts);
    }

    /// <summary>FV7 on one item: a quantity beyond its remaining consumes it all and reports the shortfall.</summary>
    public ConsumptionResult ConsumeItem(StockItemId itemId, Quantity amount, FoodpediaFacts facts) =>
        ConsumeFrom([Find(itemId)], amount, facts);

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

    /// <summary>Sets or clears (null) the household's own expiry kind; dates are never touched.</summary>
    public void OverrideExpiryKind(ExpiryKind? kind)
    {
        if (kind == ExpiryKindOverride)
        {
            return;
        }

        ExpiryKindOverride = kind;
        Raise(new ExpiryKindOverriddenDomainEvent(Id, kind));
    }

    /// <summary>Follows a Foodpedia kind change; idempotent, dates are never touched.</summary>
    public void ChangeFoodpediaExpiryKind(ExpiryKind kind) => ExpiryKind = kind;

    /// <summary>Flags the stock as of a retired Foodpedia ingredient; idempotent.</summary>
    public void MarkIngredientRetired()
    {
        if (IngredientRetired)
        {
            return;
        }

        IngredientRetired = true;
        Raise(new StockIngredientRetiredDomainEvent(Id, IngredientId));
    }

    /// <summary>FV10: sets the threshold; none (or no level at all) clears it.</summary>
    public void SetThreshold(Threshold? threshold)
    {
        threshold = threshold is { Low: null, Over: null } ? null : threshold;
        if (threshold == Threshold)
        {
            return;
        }

        Threshold = threshold;
        Raise(new StockThresholdSetDomainEvent(Id, threshold?.Low, threshold?.Over));
        AfterTotalChanged();
    }

    /// <summary>
    /// FV11: defines or replaces the household conversion of its unit, then re-normalizes every item (FV6).
    /// <paramref name="facts"/> carries the Foodpedia defaults of every unit the items were entered in.
    /// </summary>
    public void DefineConversion(HouseholdConversion conversion, FoodpediaFacts facts)
    {
        var table = Conversions.Define(conversion, BaseUnit);
        if (Conversions.Items.Contains(conversion))
        {
            return;
        }

        Conversions = table;
        Renormalize(facts);
        Raise(new HouseholdConversionDefinedDomainEvent(Id, conversion.Unit, conversion.UnitAmount, conversion.BaseAmount));
        AfterTotalChanged();
    }

    /// <summary>Removes the household conversion of <paramref name="unit"/>, if any, and re-normalizes (FV6): Foodpedia defaults apply again.</summary>
    public void RemoveConversion(Unit unit, FoodpediaFacts facts)
    {
        if (Conversions.Items.All(item => item.Unit != unit))
        {
            return;
        }

        Conversions = Conversions.Remove(unit);
        Renormalize(facts);
        Raise(new HouseholdConversionRemovedDomainEvent(Id, unit));
        AfterTotalChanged();
    }

    /// <summary>FV6: re-normalizes after a Foodpedia conversion change, with defaults for every unit the items were entered in.</summary>
    public void ApplyFoodpediaConversions(FoodpediaFacts facts)
    {
        Renormalize(facts);
        AfterTotalChanged();
    }

    /// <summary>FV6: recomputed from what remains in the entered unit, so it is exact.</summary>
    private void Renormalize(FoodpediaFacts facts)
    {
        foreach (var item in _items)
        {
            item.Renormalize(StockNormalizer.Normalize(item.Remaining, item.Entered.Unit, facts, Conversions));
        }
    }

    /// <summary>FV12: re-evaluates the level; raises only when it changes, so a no-op raises nothing.</summary>
    private void AfterTotalChanged()
    {
        var was = Level;
        Level = Threshold?.LevelOf(Total) ?? StockLevel.NoThreshold;
        if (Level == was)
        {
            return;
        }

        if (was == StockLevel.Low || Level == StockLevel.Low)
        {
            Raise(new StockRunningLowDomainEvent(Id, IngredientId, Level, Total));
        }

        if (was == StockLevel.Over || Level == StockLevel.Over)
        {
            Raise(new StockOverstockedDomainEvent(Id, IngredientId, Level, Total));
        }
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

    private ConsumptionResult ConsumeFrom(IEnumerable<StockItemEntity> candidates, Quantity amount, FoodpediaFacts facts)
    {
        var plan = StockConsumption.Prepare(candidates, amount, facts, Conversions)
            ?? throw IngredientStockError.UnitNotConvertible.ToException(("ingredientId", IngredientId), ("unit", amount.Unit.Code));

        foreach (var (step, index) in plan.Steps.Select((step, index) => (step, index)))
        {
            var item = step.Item;
            if (step.Depleted)
            {
                // FV5
                _items.Remove(item);
            }
            else
            {
                item.Reduce(step.Taken, StockNormalizer.Normalize(item.Remaining - step.Taken, item.Entered.Unit, facts, Conversions));
            }

            var shortfall = index == plan.Steps.Count - 1 ? plan.Shortfall : null;
            Raise(new StockItemConsumedDomainEvent(Id, item.Id, step.Taken, item.Entered.Unit, shortfall));
        }

        AfterTotalChanged();
        return plan.ToResult();
    }

    /// <summary>The unit the item was entered in.</summary>
    public Unit EnteredUnitOf(StockItemId itemId) => Find(itemId).Entered.Unit;

    private StockItemEntity Find(StockItemId itemId) =>
        _items.FirstOrDefault(candidate => candidate.Id == itemId)
        ?? throw CommonError.NotFound.ToException(("resource", "StockItem"), ("id", itemId.Value));
}
