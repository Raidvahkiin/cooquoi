using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Cooquoi.Context.Foodventory.Features.ListStockItems;

/// <summary>Q2: query string of <c>GET /v1/stock-items</c>. <c>pantryId</c>: a Pantry aggregate id or <c>none</c> (items to put away).
/// <c>q</c> is part of the list contract but names live in Foodpedia's schema: it is accepted and ignored.</summary>
public sealed record ListStockItems(
    [FromQuery(Name = "pantryId")] string? PantryId,
    [FromQuery(Name = "needsExpiry")] bool? NeedsExpiry,
    [FromQuery(Name = "q")] string? Q,
    [FromQuery(Name = "sort")] string[]? Sort,
    [FromQuery(Name = "page"), DefaultValue(1), Range(1, int.MaxValue)] int? Page,
    [FromQuery(Name = "pageSize"), DefaultValue(ListStockItems.DefaultPageSize), Range(1, ListStockItems.MaxPageSize)] int? PageSize)
{
    public const string NoPantry = "none";
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class ListStockItemsValidator : AbstractValidator<ListStockItems>
{
    public ListStockItemsValidator()
    {
        RuleFor(query => query.PantryId).Must(id => id is null or ListStockItems.NoPantry || Guid.TryParse(id, out _));
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, ListStockItems.MaxPageSize);
    }
}
