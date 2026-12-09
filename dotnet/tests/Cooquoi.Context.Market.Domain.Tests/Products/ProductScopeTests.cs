using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.Tests.Products;

public sealed class ProductScopeTests
{
    [Fact]
    public void MK6_a_household_scope_carries_its_household()
    {
        var household = Guid.NewGuid();

        var scope = ProductScope.Household(household);

        scope.HouseholdId.ShouldBe(household);
        scope.IsShared.ShouldBeFalse();
        scope.ShouldBe(ProductScope.Household(household));
    }

    [Fact]
    public void MK6_the_shared_scope_has_no_household() => ProductScope.Shared.IsShared.ShouldBeTrue();
}
