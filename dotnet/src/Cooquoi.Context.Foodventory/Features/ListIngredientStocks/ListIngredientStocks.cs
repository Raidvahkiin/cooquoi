using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Cooquoi.Context.Foodventory.Features.ListIngredientStocks;

/// <summary>Q3: query string of <c>GET /v1/stock</c>. <c>pantryId</c> lists the ingredients with an item in that Pantry aggregate; <c>q</c> matches ingredient names.</summary>
public sealed record ListIngredientStocks(
    [FromQuery(Name = "pantryId")] string? PantryId,
    [FromQuery(Name = "q")] string? Q,
    [FromQuery(Name = "sort")] string[]? Sort,
    [FromQuery(Name = "page"), DefaultValue(1), Range(1, int.MaxValue)] int? Page,
    [FromQuery(Name = "pageSize"), DefaultValue(ListIngredientStocks.DefaultPageSize), Range(1, ListIngredientStocks.MaxPageSize)] int? PageSize)
{
    public const int MaxQueryLength = 100;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class ListIngredientStocksValidator : AbstractValidator<ListIngredientStocks>
{
    public ListIngredientStocksValidator()
    {
        RuleFor(query => query.PantryId).Must(id => id is null || Guid.TryParse(id, out _));
        RuleFor(query => query.Q).MaximumLength(ListIngredientStocks.MaxQueryLength);
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, ListIngredientStocks.MaxPageSize);
    }
}
