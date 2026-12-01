using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Cooquoi.Context.Foodventory.Features.ListLowStock;

/// <summary>Q6: query string of <c>GET /v1/stock/low</c>; <c>q</c> is part of the list contract and is accepted and ignored.</summary>
public sealed record ListLowStock(
    [FromQuery(Name = "includeOverstock")] bool? IncludeOverstock,
    [FromQuery(Name = "q")] string? Q,
    [FromQuery(Name = "sort")] string[]? Sort,
    [FromQuery(Name = "page"), DefaultValue(1), Range(1, int.MaxValue)] int? Page,
    [FromQuery(Name = "pageSize"), DefaultValue(ListLowStock.DefaultPageSize), Range(1, ListLowStock.MaxPageSize)] int? PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class ListLowStockValidator : AbstractValidator<ListLowStock>
{
    public ListLowStockValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, ListLowStock.MaxPageSize);
    }
}
