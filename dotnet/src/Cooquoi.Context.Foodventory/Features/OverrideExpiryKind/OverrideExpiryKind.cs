using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Platform.OpenApi;
using Cooquoi.Platform.Validation;
using FluentValidation;

namespace Cooquoi.Context.Foodventory.Features.OverrideExpiryKind;

/// <summary>S9: body of <c>POST /v1/stock/{ingredientId}:override-expiry-kind</c>; <c>null</c> goes back to the Foodpedia kind.</summary>
public sealed record OverrideExpiryKind([property: ContractEnum<ExpiryKind>] string? Kind);

public sealed class OverrideExpiryKindValidator : AbstractValidator<OverrideExpiryKind>
{
    public OverrideExpiryKindValidator() =>
        RuleFor(request => request.Kind).IsContractEnum<OverrideExpiryKind, ExpiryKind>().When(request => request.Kind is not null);
}
