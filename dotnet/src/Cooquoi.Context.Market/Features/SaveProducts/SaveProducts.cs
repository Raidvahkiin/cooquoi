using System.ComponentModel.DataAnnotations;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Platform.Validation;
using Cooquoi.SharedKernel;
using FluentValidation;

namespace Cooquoi.Context.Market.Features.SaveProducts;

/// <summary>C2: body of <c>POST /v1/products:save</c>, 1-50 creates (no <c>Version</c>) and edits.</summary>
public sealed record SaveProducts([property: MinLength(1), MaxLength(SaveProducts.MaxProducts)] IReadOnlyList<SaveProduct> Products)
{
    public const int MaxProducts = 50;
}

/// <summary><c>Text</c> is the typed text, learned as a household alias of the product (MK5).</summary>
public sealed record SaveProduct(
    Guid Id,
    string Name,
    long? Version = null,
    string? Brand = null,
    Guid? IngredientId = null,
    PackSizeView? PackSize = null,
    string? Text = null);

public sealed class SaveProductsValidator : AbstractValidator<SaveProducts>
{
    public SaveProductsValidator()
    {
        RuleFor(request => request.Products).NotEmpty().Must(products => products.Count <= SaveProducts.MaxProducts);
        RuleFor(request => request.Products).Must(products => products.Select(product => product.Id).Distinct().Count() == products.Count);
        RuleForEach(request => request.Products).ChildRules(product =>
        {
            product.RuleFor(item => item.Name).NotEmpty().MaximumLength(ProductName.MaxLength);
            product.RuleFor(item => item.Brand).MaximumLength(ProductAggregate.BrandMaxLength);
            product.RuleFor(item => item.PackSize!.Amount).GreaterThan(0).When(item => item.PackSize is not null);
            product.RuleFor(item => item.PackSize!.Unit).Must(unit => Unit.FromCode(unit) is not null).WithErrorCode(ValidationCodes.OneOf)
                .When(item => item.PackSize is not null);
        });
    }
}
