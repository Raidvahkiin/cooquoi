using Cooquoi.Context.Market.Domain.ProductAliases;
using Cooquoi.Context.Market.Domain.ProductAliases.Events;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Resolving;
using Cooquoi.Context.Market.Domain.Tests.Support;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Tests.ProductAliases;

public sealed class ProductAliasAggregateTests
{
    private static readonly Guid HouseholdId = Guid.NewGuid();
    private static readonly NormalizedText Danette = TextNormalizer.Normalize("Danette x4");

    [Fact]
    public void MK5_learning_stores_the_normalized_text_and_raises_the_event()
    {
        var product = ProductId.New();

        var alias = ProductAliasAggregate.Learn(ProductAliasId.New(), ProductScope.Household(HouseholdId), Danette, product);

        alias.Text.ShouldBe("danette");
        alias.ProductId.ShouldBe(product);
        alias.DomainEvents.ShouldHaveSingleItem().ShouldBe(new ProductAliasLearnedDomainEvent(alias.Id, HouseholdId, "danette", product));
    }

    [Fact]
    public void MK5_a_household_alias_and_a_shared_alias_can_share_a_text()
    {
        var mine = ProductAliasAggregate.Learn(ProductAliasId.New(), ProductScope.Household(HouseholdId), Danette, ProductId.New());
        var shared = ProductAliasAggregate.Learn(ProductAliasId.New(), ProductScope.Shared, Danette, ProductId.New());

        mine.Text.ShouldBe(shared.Text);
        mine.Scope.ShouldNotBe(shared.Scope);
    }

    [Fact]
    public void MK5_a_text_that_was_only_tokens_is_no_alias() =>
        ((Action)(() => ProductAliasAggregate.Learn(ProductAliasId.New(), ProductScope.Shared, TextNormalizer.Normalize("x4"), ProductId.New())))
            .ShouldFailWith(CommonError.Validation);

    [Fact]
    public void MK5_repointing_keeps_the_same_alias_for_the_scope_and_text()
    {
        var alias = ProductAliasAggregate.Learn(ProductAliasId.New(), ProductScope.Household(HouseholdId), Danette, ProductId.New());
        alias.ClearDomainEvents();
        var other = ProductId.New();

        alias.Repoint(other);

        alias.ProductId.ShouldBe(other);
        alias.Text.ShouldBe("danette");
        alias.Scope.ShouldBe(ProductScope.Household(HouseholdId));
        alias.DomainEvents.ShouldHaveSingleItem().ShouldBe(new ProductAliasRepointedDomainEvent(alias.Id, other));
    }

    [Fact]
    public void Repointing_to_the_same_product_changes_nothing()
    {
        var product = ProductId.New();
        var alias = ProductAliasAggregate.Learn(ProductAliasId.New(), ProductScope.Shared, Danette, product);
        alias.ClearDomainEvents();

        alias.Repoint(product);

        alias.DomainEvents.ShouldBeEmpty();
    }
}
