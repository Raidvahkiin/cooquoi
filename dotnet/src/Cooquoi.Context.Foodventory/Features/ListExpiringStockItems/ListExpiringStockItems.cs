using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Cooquoi.Context.Foodventory.Features.ListExpiringStockItems;

/// <summary>Q5: query string of <c>GET /v1/stock-items/expiring</c>; <c>q</c> is part of the list contract and is accepted and ignored.</summary>
public sealed record ListExpiringStockItems(
    [FromQuery(Name = "withinDays"), DefaultValue(ListExpiringStockItems.DefaultWithinDays), Range(0, ListExpiringStockItems.MaxWithinDays)] int? WithinDays,
    [FromQuery(Name = "includeExpired"), DefaultValue(true)] bool? IncludeExpired,
    [FromQuery(Name = "q")] string? Q,
    [FromQuery(Name = "sort")] string[]? Sort,
    [FromQuery(Name = "page"), DefaultValue(1), Range(1, int.MaxValue)] int? Page,
    [FromQuery(Name = "pageSize"), DefaultValue(ListExpiringStockItems.DefaultPageSize), Range(1, ListExpiringStockItems.MaxPageSize)] int? PageSize)
{
    public const int DefaultWithinDays = 3;
    public const int MaxWithinDays = 60;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class ListExpiringStockItemsValidator : AbstractValidator<ListExpiringStockItems>
{
    public ListExpiringStockItemsValidator()
    {
        RuleFor(query => query.WithinDays).InclusiveBetween(0, ListExpiringStockItems.MaxWithinDays);
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, ListExpiringStockItems.MaxPageSize);
    }
}
