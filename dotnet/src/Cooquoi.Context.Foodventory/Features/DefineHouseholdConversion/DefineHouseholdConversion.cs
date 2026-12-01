using Cooquoi.Platform.OpenApi;
using Cooquoi.Platform.Validation;
using FluentValidation;

namespace Cooquoi.Context.Foodventory.Features.DefineHouseholdConversion;

/// <summary>S10: body of <c>POST /v1/stock/{ingredientId}:define-conversion</c>: <c>UnitAmount</c> of <c>Unit</c> is <c>BaseAmount</c> in the base unit (FV11: 422 <c>foodventory.invalidConversionAmount</c>, <c>foodventory.conversionNotNeeded</c>).</summary>
public sealed record DefineHouseholdConversion(
    [property: ContractCodes(typeof(SharedKernel.Unit), nameof(SharedKernel.Unit.All))] string Unit,
    decimal UnitAmount,
    decimal BaseAmount);

public sealed class DefineHouseholdConversionValidator : AbstractValidator<DefineHouseholdConversion>
{
    public DefineHouseholdConversionValidator() =>
        RuleFor(request => request.Unit).Must(unit => SharedKernel.Unit.FromCode(unit) is not null).WithErrorCode(ValidationCodes.OneOf);
}
