using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Products.Events;
using Cooquoi.Context.Market.Domain.Tests.Support;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Tests.Products;

public sealed class ProductAggregateTests
{
    private static readonly Guid Household = Guid.NewGuid();
    private static readonly Guid Milk = Guid.NewGuid();
    private static readonly IReadOnlySet<Unit> MilkUnits = new HashSet<Unit> { Unit.Millilitre, Unit.Litre };
    private static readonly ProductDetails LaitEntier = new(new ProductName("Lait entier"), "Auchan", Milk, new PackSize(1m, Unit.Litre));

    private static ProductAggregate Create(ProductDetails? details = null) =>
        ProductAggregate.CreateForHousehold(ProductId.New(), Household, details ?? LaitEntier, ProductSource.Household, MilkUnits);

    private static ProductAggregate Existing()
    {
        var product = Create();
        product.ClearDomainEvents();
        return product;
    }

    [Fact]
    public void Create_holds_the_details_in_the_household_scope_and_raises_ProductCreated()
    {
        var product = Create();

        product.Scope.HouseholdId.ShouldBe(Household);
        product.Name.Value.ShouldBe("Lait entier");
        product.Brand.ShouldBe("Auchan");
        product.IngredientId.ShouldBe(Milk);
        product.PackSize.ShouldBe(new PackSize(1m, Unit.Litre));
        product.Source.ShouldBe(ProductSource.Household);
        product.DomainEvents.ShouldHaveSingleItem().ShouldBe(new ProductCreatedDomainEvent(product.Id, Household, "Lait entier"));
    }

    [Fact]
    public void MK4_a_product_with_no_ingredient_nor_pack_size_is_valid() =>
        Create(LaitEntier with { IngredientId = null, PackSize = null }).IngredientId.ShouldBeNull();

    [Fact]
    public void MK1_a_brand_of_61_characters_is_invalid() =>
        ((Action)(() => Create(LaitEntier with { Brand = new string('a', 61) }))).ShouldFailWith(CommonError.Validation);

    [Fact]
    public void MK3_a_pack_size_needs_an_ingredient() =>
        ((Action)(() => Create(LaitEntier with { IngredientId = null }))).ShouldFailWith(MarketError.PackSizeNeedsIngredient);

    [Fact]
    public void MK3_a_pack_size_unit_unknown_for_the_ingredient_is_refused() =>
        ((Action)(() => Create(LaitEntier with { PackSize = new PackSize(500m, Unit.Gram) }))).ShouldFailWith(MarketError.UnitNotKnownForIngredient);

    [Fact]
    public void MK3_pack_is_always_allowed() =>
        Create(LaitEntier with { PackSize = new PackSize(6m, Unit.FromCode("pack")!) }).PackSize!.Unit.Code.ShouldBe("pack");

    [Fact]
    public void Edit_renames_and_raises_ProductRenamed_only()
    {
        var product = Existing();

        product.Edit(LaitEntier with { Name = new ProductName("Lait demi-écrémé"), Brand = null }, MilkUnits);

        product.Name.Value.ShouldBe("Lait demi-écrémé");
        product.Brand.ShouldBeNull();
        product.DomainEvents.ShouldHaveSingleItem().ShouldBe(new ProductRenamedDomainEvent(product.Id, "Lait demi-écrémé", null));
    }

    [Fact]
    public void Edit_unlinks_and_raises_ProductLinked_with_no_ingredient()
    {
        var product = Existing();

        product.Edit(LaitEntier with { IngredientId = null, PackSize = null }, new HashSet<Unit>());

        product.IngredientId.ShouldBeNull();
        product.PackSize.ShouldBeNull();
        product.DomainEvents.ShouldHaveSingleItem().ShouldBe(new ProductLinkedDomainEvent(product.Id, null, null, null));
    }

    [Fact]
    public void Edit_with_the_same_details_raises_nothing()
    {
        var product = Existing();

        product.Edit(LaitEntier with { Name = new ProductName("Lait entier") }, MilkUnits);

        product.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void MK3_Edit_refuses_an_unknown_unit_and_changes_nothing()
    {
        var product = Existing();

        ((Action)(() => product.Edit(new ProductDetails(new ProductName("Autre"), null, Milk, new PackSize(1m, Unit.Piece)), MilkUnits)))
            .ShouldFailWith(MarketError.UnitNotKnownForIngredient);

        product.Name.Value.ShouldBe("Lait entier");
        product.PackSize.ShouldBe(new PackSize(1m, Unit.Litre));
        product.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void MK6_a_shared_product_is_not_editable()
    {
        // A shared product only comes from storage (curated seed); built here as EF does.
        var product = Existing();
        typeof(ProductAggregate).GetProperty(nameof(ProductAggregate.Scope))!.SetValue(product, ProductScope.Shared);

        ((Action)(() => product.Edit(LaitEntier with { Name = new ProductName("Autre") }, MilkUnits))).ShouldFailWith(MarketError.ProductNotEditable);

        product.Name.Value.ShouldBe("Lait entier");
    }

    [Fact]
    public void MarkIngredientRetired_flags_once_and_relinking_clears_the_flag()
    {
        var product = Existing();

        product.MarkIngredientRetired();
        product.MarkIngredientRetired();

        product.IngredientRetired.ShouldBeTrue();
        product.DomainEvents.ShouldHaveSingleItem().ShouldBe(new ProductIngredientRetiredDomainEvent(product.Id, Milk));

        product.Edit(LaitEntier with { IngredientId = Guid.NewGuid() }, MilkUnits);

        product.IngredientRetired.ShouldBeFalse();
    }
}
