using Cooquoi.Platform.OpenApi;
using Cooquoi.Platform.Validation;
using FluentValidation;

namespace Cooquoi.Context.Foodventory.Features.RemoveHouseholdConversion;

/// <summary>S11: body of <c>POST /v1/stock/{ingredientId}:remove-conversion</c>; removing an absent conversion changes nothing.</summary>
public sealed record RemoveHouseholdConversion(
    [property: ContractCodes(typeof(SharedKernel.Unit), nameof(SharedKernel.Unit.All))] string Unit);

public sealed class RemoveHouseholdConversionValidator : AbstractValidator<RemoveHouseholdConversion>
{
    public RemoveHouseholdConversionValidator() =>
        RuleFor(request => request.Unit).Must(unit => SharedKernel.Unit.FromCode(unit) is not null).WithErrorCode(ValidationCodes.OneOf);
}
