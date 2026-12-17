using Cooquoi.Context.Market.Domain.ProductAliases;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Resolving;
using Cooquoi.Context.Market.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Market.Features;

/// <summary>MK5: C1 and C2 learn the typed text of a line as the household's alias; no Product aggregate is touched. The caller saves.</summary>
internal static class AliasLearner
{
    public static async Task LearnAsync(
        MarketDbContext db, Guid householdId, IEnumerable<(string? Text, ProductId ProductId)> typed, CancellationToken cancellationToken)
    {
        // the unique index would fail the whole command on two lines with one normalized text: the last one wins
        var byText = new Dictionary<string, ProductId>(StringComparer.Ordinal);
        foreach (var (text, productId) in typed)
        {
            // a line that was only tokens names nothing
            if (text is not null && TextNormalizer.Normalize(text).Text is { Length: > 0 } normalized)
            {
                byText[normalized] = productId;
            }
        }

        if (byText.Count == 0)
        {
            return;
        }

        var texts = byText.Keys.ToList();
        var existing = await db.ProductAliases
            .Where(alias => alias.Scope.HouseholdId == householdId && texts.Contains(alias.Text))
            .ToDictionaryAsync(alias => alias.Text, cancellationToken);
        foreach (var (text, productId) in byText)
        {
            if (existing.TryGetValue(text, out var alias))
            {
                alias.Repoint(productId);
            }
            else
            {
                db.ProductAliases.Add(ProductAliasAggregate.Learn(ProductAliasId.New(), ProductScope.Household(householdId), new NormalizedText(text, null, null), productId));
            }
        }
    }
}
