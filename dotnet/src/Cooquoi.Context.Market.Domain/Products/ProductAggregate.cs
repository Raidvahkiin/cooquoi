using Cooquoi.Context.Market.Domain.Products.Events;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Products;

/// <summary>A product as sold (name, brand, pack size), linked or not to the Foodpedia ingredient it contains.</summary>
public sealed class ProductAggregate : AggregateRoot<ProductId>
{
    public const int BrandMaxLength = 60;

    private static readonly Unit Pack = Unit.FromCode("pack")!;

    private ProductAggregate() { }

    public ProductScope Scope { get; private set; } = null!;
    public ProductName Name { get; private set; } = null!;
    public string? Brand { get; private set; }
    public Guid? IngredientId { get; private set; }
    public PackSize? PackSize { get; private set; }
    public ProductSource Source { get; private set; }
    public bool IngredientRetired { get; private set; }

    /// <summary>
    /// A household product; <c>ingredient</c>: what Foodpedia says of <c>details.IngredientId</c> (null when unlinked).
    /// <c>expectedVersion</c> comes from the request: a create carries none, one naming a product that does not exist is a 404 (MK10).
    /// </summary>
    public static ProductAggregate CreateForHousehold(
        ProductId id, Guid householdId, ProductDetails details, ProductSource source, LinkedIngredient? ingredient, long? expectedVersion = null)
    {
        // MK10
        Ensure.That(expectedVersion is null, CommonError.NotFound, ("resource", "Product"), ("id", id.Value));
        EnsureValid(details, ingredient);
        EnsureLinkable(ingredient, null);
        var product = new ProductAggregate
        {
            Id = id,
            Scope = ProductScope.Household(householdId),
            Name = details.Name,
            Brand = details.Brand,
            IngredientId = details.IngredientId,
            PackSize = details.PackSize,
            Source = source,
        };
        product.Raise(new ProductCreatedDomainEvent(id, householdId, details.Name.Value));
        return product;
    }

    /// <summary>
    /// Renames, relinks or unlinks, changes the pack size; raises only what changed. <c>ingredient</c>: what Foodpedia says of
    /// <c>details.IngredientId</c> (null when unlinked); <c>expectedVersion</c>: the version the client read.
    /// </summary>
    public void Edit(ProductDetails details, LinkedIngredient? ingredient, long? expectedVersion)
    {
        // MK6: a shared product is changed by curators only
        Ensure.That(!Scope.IsShared, MarketError.ProductNotEditable, ("productId", Id.Value));
        // MK10: an edit names the version it read; a missing one means the id is taken by a product the client did not read
        Ensure.That(expectedVersion is not null, CommonError.AlreadyExists, ("resource", "Product"), ("id", Id.Value));
        Ensure.That(expectedVersion == Version, CommonError.VersionMismatch, ("expected", expectedVersion), ("current", Version));
        EnsureValid(details, ingredient);
        EnsureLinkable(ingredient, IngredientId);

        if (details.Name != Name || details.Brand != Brand)
        {
            Name = details.Name;
            Brand = details.Brand;
            Raise(new ProductRenamedDomainEvent(Id, Name.Value, Brand));
        }

        if (details.IngredientId != IngredientId || details.PackSize != PackSize)
        {
            IngredientRetired &= details.IngredientId == IngredientId;
            IngredientId = details.IngredientId;
            PackSize = details.PackSize;
            Raise(new ProductLinkedDomainEvent(Id, IngredientId, PackSize?.Amount, PackSize?.Unit.Code));
        }
    }

    /// <summary>The linked Foodpedia ingredient was retired: the product stays, flagged until relinked.</summary>
    public void MarkIngredientRetired()
    {
        if (IngredientRetired || IngredientId is not { } ingredientId)
        {
            return;
        }

        IngredientRetired = true;
        Raise(new ProductIngredientRetiredDomainEvent(Id, ingredientId));
    }

    /// <summary>MK4: a retired ingredient cannot be newly linked; one already linked stays until relinked.</summary>
    private static void EnsureLinkable(LinkedIngredient? ingredient, Guid? currentIngredientId) =>
        Ensure.That(
            ingredient is not { IsRetired: true } || ingredient.Id == currentIngredientId,
            MarketError.IngredientRetired,
            ("ingredientId", ingredient?.Id));

    private static void EnsureValid(ProductDetails details, LinkedIngredient? ingredient)
    {
        // MK1: a shape rule the validator checks first
        Ensure.That(details.Brand is null || details.Brand.Length <= BrandMaxLength, CommonError.Validation, ("brand", details.Brand ?? ""));
        if (details.PackSize is not { } packSize)
        {
            return;
        }

        // MK3
        Ensure.That(details.IngredientId is not null, MarketError.PackSizeNeedsIngredient);
        Ensure.That(
            packSize.Unit == Pack || ingredient?.KnownUnits.Contains(packSize.Unit) == true,
            MarketError.UnitNotKnownForIngredient,
            ("ingredient", details.IngredientId!.Value),
            ("unit", packSize.Unit.Code));
    }
}
