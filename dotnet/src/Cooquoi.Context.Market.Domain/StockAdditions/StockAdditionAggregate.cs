using Cooquoi.Context.Market.Domain.Products;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>The record of one "add to stock" (C1); not a purchase. Raises no event: C1 passes <see cref="IngredientLines"/> to the restock (MK9).</summary>
public sealed class StockAdditionAggregate : AggregateRoot<StockAdditionId>
{
    public const int MaxLines = 50;
    public const int MaxDaysBack = 7;
    public const decimal DefaultQuantity = 1m;

    private readonly List<AdditionLine> _lines = [];

    private StockAdditionAggregate() { }

    public Guid HouseholdId { get; private set; }
    public DateOnly OccurredOn { get; private set; }
    public IReadOnlyList<AdditionLine> Lines => _lines;

    /// <summary>MK9: only the lines that have an ingredient; empty when none, and then no restock call.</summary>
    public IReadOnlyList<IngredientLine> IngredientLines => [.. _lines.Select(line => line.IngredientLine).OfType<IngredientLine>()];

    public static StockAdditionAggregate Record(NewStockAddition request)
    {
        var (lines, today) = (request.Lines, request.Today);
        var occurredOn = request.OccurredOn ?? today;
        // MK7: shape rules the validator checks first
        Ensure.That(lines.Count is > 0 and <= MaxLines, CommonError.Validation, ("lines", lines.Count));
        Ensure.That(lines.All(line => line.Quantity is null or > 0), CommonError.Validation, ("quantity", 0));
        // MK7: the shopping day is today or up to 7 days back
        Ensure.That(
            occurredOn >= today.AddDays(-MaxDaysBack) && occurredOn <= today, MarketError.OccurredOnOutOfRange, ("occurredOn", occurredOn));
        var addition = new StockAdditionAggregate { Id = request.Id, HouseholdId = request.HouseholdId, OccurredOn = occurredOn };
        addition._lines.AddRange(lines.Select(line => ToLine(line, VisibleProduct(request, line.ProductId))));
        return addition;
    }

    /// <summary>MK6, MK7: an unknown product, or one the household cannot see, does not exist for it.</summary>
    private static ProductAggregate VisibleProduct(NewStockAddition request, ProductId id)
    {
        var product = request.Products.GetValueOrDefault(id);
        Ensure.That(
            product is not null && (product.Scope.IsShared || product.Scope.HouseholdId == request.HouseholdId),
            CommonError.NotFound,
            ("resource", "Product"),
            ("id", id.Value));
        return product!;
    }

    private static AdditionLine ToLine(AdditionInput input, ProductAggregate product)
    {
        var quantity = input.Quantity ?? DefaultQuantity;
        // MK4
        NotStockedReason? notStocked = product.IngredientId is null ? NotStockedReason.NoIngredient
            : product.IngredientRetired ? NotStockedReason.IngredientRetired
            : null;
        return new AdditionLine(product.Id, quantity, input.Expiry, IngredientLine.For(product, quantity), notStocked);
    }
}
