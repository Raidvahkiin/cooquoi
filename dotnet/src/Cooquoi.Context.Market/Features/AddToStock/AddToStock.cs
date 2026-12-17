using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using FluentValidation;

namespace Cooquoi.Context.Market.Features.AddToStock;

/// <summary>C1: body of <c>POST /v1/products:add-to-stock</c>, 1-50 lines of existing products.</summary>
public sealed record AddToStock(
    [property: MinLength(1), MaxLength(AddToStock.MaxLines)] IReadOnlyList<AddToStockLine> Lines,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? Id = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateOnly? OccurredOn = null)
{
    public const int MaxLines = 50;
    public const int TextMaxLength = 200;
}

/// <summary><c>Text</c> is the typed text, learned as a household alias of the product (MK5).</summary>
public sealed record AddToStockLine(Guid ProductId, decimal? Quantity = null, DateOnly? Expiry = null, string? Text = null);

public sealed class AddToStockValidator : AbstractValidator<AddToStock>
{
    public AddToStockValidator()
    {
        RuleFor(request => request.Lines).NotEmpty().Must(lines => lines.Count <= AddToStock.MaxLines).WithErrorCode("validation.max");
        RuleForEach(request => request.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.ProductId).NotEmpty();
            line.RuleFor(item => item.Quantity).GreaterThan(0).When(item => item.Quantity is not null);
            line.RuleFor(item => item.Text).MaximumLength(AddToStock.TextMaxLength);
        });
    }
}
