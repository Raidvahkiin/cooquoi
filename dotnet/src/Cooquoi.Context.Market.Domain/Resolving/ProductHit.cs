using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>A product whose name or alias is similar to the line (0–1).</summary>
public sealed record ProductHit(ProductId ProductId, ProductScope Scope, Guid? IngredientId, decimal Similarity);
