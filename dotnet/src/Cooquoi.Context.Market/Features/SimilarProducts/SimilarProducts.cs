using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Cooquoi.Context.Market.Features.SearchProducts;
using Cooquoi.Platform.OpenApi;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Cooquoi.Context.Market.Features.SimilarProducts;

/// <summary>
/// Q5: query string of <c>GET /v1/products/similar</c>. The paging members are the list template's; the answer is always the first page of at most 20.
/// Constructor-bound: Wolverine's [AsParameters] cannot set init-only members.
/// </summary>
public sealed record SimilarProducts(
    [FromQuery(Name = "productIds"), Required] string[] ProductIds,
    [FromQuery(Name = "q")] string? Q,
    [FromQuery(Name = "sort")] string[]? Sort,
    [FromQuery(Name = "page"), DefaultValue(1), Range(1, int.MaxValue)] int? Page,
    [FromQuery(Name = "pageSize"), DefaultValue(SimilarProducts.MaxProducts), Range(1, 100)] int? PageSize)
{
    public const int MaxProducts = 20;
}

public sealed class SimilarProductsValidator : AbstractValidator<SimilarProducts>
{
    public SimilarProductsValidator() =>
        RuleFor(query => query.ProductIds).Must(ids => ids is { Length: >= 1 and <= SimilarProducts.MaxProducts } && ids.All(id => Guid.TryParse(id, out _)));
}

public static class SimilarReasonCodes
{
    public static readonly string[] All = ["sameIngredient", "sameCategory", "oftenTogether"];
}

/// <summary>Q5: one product similar to the given ones.</summary>
public sealed record SimilarProduct(ProductSummary Product, [property: ContractCodes(typeof(SimilarReasonCodes), nameof(SimilarReasonCodes.All))] string Reason);
