using Cooquoi.Context.Foodventory.Persistence.Projections;
using System.ComponentModel.DataAnnotations;
using FluentValidation;

namespace Cooquoi.Context.Foodventory.Features.PutAwayStockItems;

/// <summary>One whole stock item put away in a Pantry aggregate, with an optional new expiry.</summary>
public sealed record PutAwayLine(Guid StockItemId, Guid PantryId, DateOnly? Expiry = null);

/// <summary>Body of <c>POST /v1/stock-items:put-away</c>: up to 50 whole items in one transaction.</summary>
public sealed record PutAway([property: MinLength(1), MaxLength(PutAway.MaxLines)] IReadOnlyList<PutAwayLine> Lines)
{
    public const int MaxLines = 50;
}

public sealed class PutAwayValidator : AbstractValidator<PutAway>
{
    public PutAwayValidator()
    {
        RuleFor(request => request.Lines).NotEmpty();
        RuleFor(request => request.Lines).Must(lines => lines.Count <= PutAway.MaxLines).WithErrorCode("validation.max");
        RuleFor(request => request.Lines).Must(lines => lines.Select(line => line.StockItemId).Distinct().Count() == lines.Count);
    }
}

/// <summary>The IngredientStock aggregate states after the put-away.</summary>
public sealed record PutAwayResult(IReadOnlyList<StockState> Stocks);
