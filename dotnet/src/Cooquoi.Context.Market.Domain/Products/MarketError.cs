using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Products;

/// <summary>Errors of the Market context; rule ids from the domain model.</summary>
public static class MarketError
{
    public static readonly DomainError PackSizeNeedsIngredient = new(
        "market.packSizeNeedsIngredient", ErrorKind.BusinessRule, "A pack size needs an ingredient.");

    public static readonly DomainError UnitNotKnownForIngredient = new(
        "market.unitNotKnownForIngredient", ErrorKind.BusinessRule, "Unit '{unit}' is not known for ingredient '{ingredient}'.");

    public static readonly DomainError ProductNotEditable = new(
        "market.productNotEditable", ErrorKind.BusinessRule, "Product '{productId}' is shared and cannot be edited by a household.");

    public static readonly DomainError IngredientRetired = new(
        "market.ingredientRetired", ErrorKind.BusinessRule, "Ingredient '{ingredientId}' is retired and cannot be linked to a product.");

    public static readonly DomainError OccurredOnOutOfRange = new(
        "market.occurredOnOutOfRange", ErrorKind.BusinessRule, "The shopping day '{occurredOn}' must be today or up to 7 days back.");
}
