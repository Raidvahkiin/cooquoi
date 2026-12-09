using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Cooquoi.Context.Market.Features.SearchProducts;

/// <summary>Q2: query string of <c>GET /v1/products</c>. Constructor-bound: Wolverine's [AsParameters] cannot set init-only members.</summary>
public sealed record SearchProducts(
    [FromQuery(Name = "q")] string? Q,
    [FromQuery(Name = "sort")] string[]? Sort,
    [FromQuery(Name = "page"), DefaultValue(1), Range(1, int.MaxValue)] int? Page,
    [FromQuery(Name = "pageSize"), DefaultValue(SearchProducts.DefaultPageSize), Range(1, SearchProducts.MaxPageSize)] int? PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class SearchProductsValidator : AbstractValidator<SearchProducts>
{
    public SearchProductsValidator()
    {
        RuleFor(query => query.Q).MaximumLength(100);
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, SearchProducts.MaxPageSize);
    }
}
