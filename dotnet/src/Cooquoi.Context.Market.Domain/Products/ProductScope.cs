namespace Cooquoi.Context.Market.Domain.Products;

/// <summary>MK6: shared (curated, visible to everyone) or owned by one household (visible to it only).</summary>
public sealed record ProductScope
{
    public static readonly ProductScope Shared = new(householdId: null);

    private ProductScope(Guid? householdId) => HouseholdId = householdId;

    /// <summary>The owning household; null for a shared product.</summary>
    public Guid? HouseholdId { get; }

    public bool IsShared => HouseholdId is null;

    public static ProductScope Household(Guid householdId) => new(householdId);
}
