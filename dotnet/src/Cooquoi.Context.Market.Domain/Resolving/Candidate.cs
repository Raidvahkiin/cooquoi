using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>One resolver proposal for a line; <c>ProductId</c> is null for a <see cref="CandidateKind.NewProduct"/>.</summary>
public sealed record Candidate(CandidateKind Kind, ProductId? ProductId, Guid? IngredientId, decimal Confidence);
