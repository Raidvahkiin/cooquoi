using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>A pack size of a product linked to <c>IngredientId</c>, visible to the household.</summary>
public sealed record PackSizeSeen(Guid IngredientId, PackSize PackSize, ProductScope Scope);
