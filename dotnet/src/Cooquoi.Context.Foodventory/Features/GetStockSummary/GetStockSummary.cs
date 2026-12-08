using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Cooquoi.Context.Foodventory.Features.GetStockSummary;

/// <summary>E02-OQ11: query string of <c>GET /v1/stock/summary</c>.</summary>
public sealed record GetStockSummary(
    [FromQuery(Name = "expiringWithinDays"), DefaultValue(GetStockSummary.DefaultExpiringWithinDays), Range(0, GetStockSummary.MaxExpiringWithinDays)] int? ExpiringWithinDays)
{
    public const int DefaultExpiringWithinDays = 3;
    public const int MaxExpiringWithinDays = 60;
}

public sealed class GetStockSummaryValidator : AbstractValidator<GetStockSummary>
{
    public GetStockSummaryValidator() =>
        RuleFor(query => query.ExpiringWithinDays).InclusiveBetween(0, GetStockSummary.MaxExpiringWithinDays);
}
