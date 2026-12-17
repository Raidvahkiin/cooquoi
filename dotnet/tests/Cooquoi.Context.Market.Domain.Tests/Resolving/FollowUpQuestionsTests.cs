using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Resolving;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Domain.Tests.Resolving;

public sealed class FollowUpQuestionsTests
{
    private static readonly ProductScope Household = ProductScope.Household(Guid.NewGuid());
    private static readonly Guid Milk = Guid.NewGuid();
    private static readonly Guid Cream = Guid.NewGuid();
    private static readonly NormalizedText Bare = new("lait", null, null);

    [Fact]
    public void An_exact_alias_hit_needs_no_question() =>
        FollowUpQuestions.For(Bare, [new Candidate(CandidateKind.Alias, ProductId.New(), Milk, 1m)], []).ShouldBeEmpty();

    [Fact]
    public void Several_candidate_ingredients_ask_which_one_with_only_those_choices()
    {
        var line = Bare with { Quantity = 1m };
        Candidate[] candidates =
        [
            new(CandidateKind.Product, ProductId.New(), Milk, 0.7m),
            new(CandidateKind.NewProduct, null, Cream, 0.5m),
            new(CandidateKind.NewProduct, null, Milk, 0.4m),
        ];

        var question = FollowUpQuestions.For(line, candidates, []).ShouldHaveSingleItem().ShouldBeOfType<IngredientQuestion>();

        question.Choices.ShouldBe([Milk, Cream]);
    }

    [Fact]
    public void No_candidate_ingredient_asks_which_one_with_no_invented_choice()
    {
        var question = FollowUpQuestions.For(Bare with { Quantity = 1m }, [], []).ShouldHaveSingleItem().ShouldBeOfType<IngredientQuestion>();

        question.Choices.ShouldBeEmpty();
    }

    [Fact]
    public void A_known_ingredient_without_hint_asks_the_pack_sizes_seen_household_first_then_shared()
    {
        var oneLitre = new PackSize(1m, Unit.Litre);
        var halfLitre = new PackSize(0.5m, Unit.Litre);
        PackSizeSeen[] seen =
        [
            new(Milk, oneLitre, ProductScope.Shared),
            new(Milk, halfLitre, Household),
            new(Milk, halfLitre, ProductScope.Shared),
            new(Cream, new PackSize(200m, Unit.Millilitre), Household),
        ];

        var questions = FollowUpQuestions.For(Bare with { Quantity = 2m }, [new(CandidateKind.NewProduct, null, Milk, 0.8m)], seen);

        questions.ShouldHaveSingleItem().ShouldBeOfType<PackSizeQuestion>().Choices.ShouldBe([halfLitre, oneLitre]);
    }

    [Fact]
    public void A_parsed_hint_skips_the_pack_size_question_and_a_missing_quantity_asks_it()
    {
        var line = new NormalizedText("lait", null, new PackSize(1m, Unit.Litre));

        var questions = FollowUpQuestions.For(line, [new(CandidateKind.Product, ProductId.New(), Milk, 0.8m)], []);

        questions.ShouldHaveSingleItem().ShouldBeOfType<QuantityQuestion>();
    }
}
