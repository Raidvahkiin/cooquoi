using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Cooquoi.Context.Market.Features.ListProductHistory;

/// <summary>Q4: query string of <c>GET /v1/products/history</c>. Constructor-bound: Wolverine's [AsParameters] cannot set init-only members.</summary>
public sealed record ListProductHistory(
    [FromQuery(Name = "q")] string? Q,
    [FromQuery(Name = "sort")] string[]? Sort,
    [FromQuery(Name = "page"), DefaultValue(1), Range(1, int.MaxValue)] int? Page,
    [FromQuery(Name = "pageSize"), DefaultValue(ListProductHistory.DefaultPageSize), Range(1, ListProductHistory.MaxPageSize)] int? PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class ListProductHistoryValidator : AbstractValidator<ListProductHistory>
{
    public ListProductHistoryValidator()
    {
        RuleFor(query => query.Q).MaximumLength(100);
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, ListProductHistory.MaxPageSize);
    }
}
