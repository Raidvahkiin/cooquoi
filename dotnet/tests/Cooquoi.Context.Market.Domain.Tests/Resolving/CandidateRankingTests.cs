using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Resolving;

namespace Cooquoi.Context.Market.Domain.Tests.Resolving;

public sealed class CandidateRankingTests
{
    private static readonly ProductScope Household = ProductScope.Household(Guid.NewGuid());
    private static readonly Guid Milk = Guid.NewGuid();
    private static readonly Guid Cream = Guid.NewGuid();

    [Fact]
    public void MK5_a_household_alias_comes_first_then_a_shared_one_with_full_confidence()
    {
        var shared = new AliasHit(ProductId.New(), ProductScope.Shared, Milk);
        var mine = new AliasHit(ProductId.New(), Household, Milk);

        var ranked = CandidateRanking.Rank([shared, mine], [], []);

        ranked.ShouldBe(
        [
            new Candidate(CandidateKind.Alias, mine.ProductId, Milk, 1m),
            new Candidate(CandidateKind.Alias, shared.ProductId, Milk, 1m),
        ]);
    }

    [Fact]
    public void An_alias_wins_over_a_product_hit_of_the_same_product()
    {
        var alias = new AliasHit(ProductId.New(), ProductScope.Shared, Milk);

        var ranked = CandidateRanking.Rank([alias], [new ProductHit(alias.ProductId, ProductScope.Shared, Milk, 0.9m)], []);

        ranked.ShouldHaveSingleItem().Kind.ShouldBe(CandidateKind.Alias);
    }

    [Fact]
    public void Household_products_come_before_shared_ones_then_by_similarity_and_before_new_products()
    {
        var sharedBest = new ProductHit(ProductId.New(), ProductScope.Shared, Milk, 0.9m);
        var mineLow = new ProductHit(ProductId.New(), Household, Milk, 0.4m);
        var mineHigh = new ProductHit(ProductId.New(), Household, Milk, 0.6m);

        var ranked = CandidateRanking.Rank([], [sharedBest, mineLow, mineHigh], [new IngredientHit(Cream, 0.95m)]);

        ranked.ShouldBe(
        [
            new Candidate(CandidateKind.Product, mineHigh.ProductId, Milk, 0.6m),
            new Candidate(CandidateKind.Product, mineLow.ProductId, Milk, 0.4m),
            new Candidate(CandidateKind.Product, sharedBest.ProductId, Milk, 0.9m),
            new Candidate(CandidateKind.NewProduct, null, Cream, 0.95m),
        ]);
    }

    [Fact]
    public void A_line_gets_at_most_five_candidates()
    {
        var hits = Enumerable.Range(0, 8).Select(_ => new IngredientHit(Guid.NewGuid(), 0.5m));

        CandidateRanking.Rank([], [], hits).Count.ShouldBe(CandidateRanking.MaxPerLine);
    }
}
