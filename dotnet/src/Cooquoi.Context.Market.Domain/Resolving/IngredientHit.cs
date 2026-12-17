namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>A Foodpedia ingredient whose name is similar to the line (0–1): a new household product for it is proposed.</summary>
public sealed record IngredientHit(Guid IngredientId, decimal Similarity);
