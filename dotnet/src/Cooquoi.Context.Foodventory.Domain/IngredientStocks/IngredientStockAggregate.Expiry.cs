using Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

public sealed partial class IngredientStockAggregate
{
    public ExpiryKind ExpiryKind { get; private set; }

    /// <summary>The household's own kind; the effective kind is this ?? <see cref="ExpiryKind"/>.</summary>
    public ExpiryKind? ExpiryKindOverride { get; private set; }

    public ExpiryKind EffectiveExpiryKind => ExpiryKindOverride ?? ExpiryKind;

    /// <summary>Days learned per storage at put-away; kept but unused while the effective kind is not estimated (FV15).</summary>
    public RememberedShelfLives RememberedShelfLives { get; private set; } = RememberedShelfLives.Empty;

    /// <summary>Set when the Foodpedia ingredient is retired; the items stay, flagged.</summary>
    public bool IngredientRetired { get; private set; }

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
    // Event-less on purpose: the copied Foodpedia kind is not a household fact, and StockStates.VersionAfterSave counts events.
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
}
