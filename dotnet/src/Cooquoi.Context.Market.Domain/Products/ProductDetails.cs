namespace Cooquoi.Context.Market.Domain.Products;

/// <summary>What a household types for a product, on create and on edit.</summary>
public sealed record ProductDetails(ProductName Name, string? Brand, Guid? IngredientId, PackSize? PackSize);
