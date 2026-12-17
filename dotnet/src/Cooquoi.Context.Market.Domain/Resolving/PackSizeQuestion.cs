using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>Which pack size? Household pack sizes first, then shared.</summary>
public sealed record PackSizeQuestion(IReadOnlyList<PackSize> Choices) : FollowUpQuestion;
