using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>A product an alias of the line's exact text points to.</summary>
public sealed record AliasHit(ProductId ProductId, ProductScope Scope, Guid? IngredientId);
