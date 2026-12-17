namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>Orders a line's candidates: aliases, then similar products, then new products for ingredients; household before shared.</summary>
public static class CandidateRanking
{
    public const int MaxPerLine = 5;

    public static IReadOnlyList<Candidate> Rank(
        IEnumerable<AliasHit> aliasHits, IEnumerable<ProductHit> productHits, IEnumerable<IngredientHit> ingredientHits)
    {
        // MK5: a household alias wins over a shared one
        var aliases = aliasHits
            .OrderBy(hit => hit.Scope.IsShared)
            .Select(hit => new Candidate(CandidateKind.Alias, hit.ProductId, hit.IngredientId, 1m));
        var products = productHits
            .OrderBy(hit => hit.Scope.IsShared)
            .ThenByDescending(hit => hit.Similarity)
            .Select(hit => new Candidate(CandidateKind.Product, hit.ProductId, hit.IngredientId, hit.Similarity));
        var newProducts = ingredientHits
            .OrderByDescending(hit => hit.Similarity)
            .Select(hit => new Candidate(CandidateKind.NewProduct, null, hit.IngredientId, hit.Similarity));

        return
        [
            .. aliases.Concat(products).DistinctBy(candidate => candidate.ProductId)
                .Concat(newProducts.DistinctBy(candidate => candidate.IngredientId))
                .Take(MaxPerLine),
        ];
    }
}
