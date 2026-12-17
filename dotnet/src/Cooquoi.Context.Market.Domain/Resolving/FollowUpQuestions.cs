namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>The questions a line still needs, built from its candidates and the pack sizes seen; pure, so it runs offline.</summary>
public static class FollowUpQuestions
{
    public static IReadOnlyList<FollowUpQuestion> For(
        NormalizedText line, IReadOnlyList<Candidate> candidates, IEnumerable<PackSizeSeen> packSizesSeen)
    {
        if (candidates is [{ Kind: CandidateKind.Alias }, ..])
        {
            return [];
        }

        var questions = new List<FollowUpQuestion>();
        var ingredients = candidates.Select(candidate => candidate.IngredientId).OfType<Guid>().Distinct().ToList();
        if (ingredients is [var ingredient])
        {
            if (line.Hint is null)
            {
                questions.Add(new PackSizeQuestion(
                [
                    .. packSizesSeen
                        .Where(seen => seen.IngredientId == ingredient)
                        .OrderBy(seen => seen.Scope.IsShared)
                        .Select(seen => seen.PackSize)
                        .Distinct(),
                ]));
            }
        }
        else
        {
            questions.Add(new IngredientQuestion(ingredients));
        }

        if (line.Quantity is null)
        {
            questions.Add(new QuantityQuestion());
        }

        return questions;
    }
}
