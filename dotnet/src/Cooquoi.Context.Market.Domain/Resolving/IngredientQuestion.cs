namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>Which ingredient is it? No choices when none was found: the user answers by hand.</summary>
public sealed record IngredientQuestion(IReadOnlyList<Guid> Choices) : FollowUpQuestion;
