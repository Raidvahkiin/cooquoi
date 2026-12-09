using Cooquoi.Context.Market.Domain.Products;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>The record of one "add to stock" (C1); not a purchase. Raises no event: C1 passes <see cref="IngredientLines"/> to the restock (MK9).</summary>
public sealed class StockAdditionAggregate : AggregateRoot<StockAdditionId>
{
    public const int MaxLines = 50;
    public const int MaxDaysBack = 7;

    private readonly List<AdditionLine> _lines = [];

    private StockAdditionAggregate() { }

    public Guid HouseholdId { get; private set; }
    public DateOnly OccurredOn { get; private set; }
    public IReadOnlyList<AdditionLine> Lines => _lines;

    /// <summary>MK9: only the lines that have an ingredient; empty when none, and then no restock call.</summary>
    public IReadOnlyList<IngredientLine> IngredientLines => [.. _lines.Select(line => line.IngredientLine).OfType<IngredientLine>()];

    public static StockAdditionAggregate Record(
        StockAdditionId id, Guid householdId, IReadOnlyList<AdditionInput> lines, DateOnly today, DateOnly occurredOn)
    {
        // MK7: shape rules the validator checks first
        Ensure.That(lines.Count is > 0 and <= MaxLines, CommonError.Validation, ("lines", lines.Count));
        Ensure.That(lines.All(line => line.Quantity > 0), CommonError.Validation, ("quantity", 0));
        // MK7: the shopping day is today or up to 7 days back
        Ensure.That(
            occurredOn >= today.AddDays(-MaxDaysBack) && occurredOn <= today, MarketError.OccurredOnOutOfRange, ("occurredOn", occurredOn));
        foreach (var product in lines.Select(line => line.Product))
        {
            // MK6, MK7: a product the household cannot see does not exist for it
            Ensure.That(
                product.Scope.IsShared || product.Scope.HouseholdId == householdId,
                CommonError.NotFound,
                ("resource", "Product"),
                ("id", product.Id.Value));
        }

        var addition = new StockAdditionAggregate { Id = id, HouseholdId = householdId, OccurredOn = occurredOn };
        addition._lines.AddRange(lines.Select(ToLine));
        return addition;
    }

    private static AdditionLine ToLine(AdditionInput input)
    {
        var product = input.Product;
        // MK4
        NotStockedReason? notStocked = product.IngredientId is null ? NotStockedReason.NoIngredient
            : product.IngredientRetired ? NotStockedReason.IngredientRetired
            : null;
        return new AdditionLine(product.Id, input.Quantity, input.Expiry, IngredientLine.For(product, input.Quantity), notStocked);
    }
}
