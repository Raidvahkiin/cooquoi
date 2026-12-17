using Cooquoi.Context.Market.Domain.ProductAliases.Events;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Resolving;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.ProductAliases;

/// <summary>
/// MK5: a normalized text people typed, naming one product in a scope. Apart from the product, so learning a name never changes it;
/// one alias per (scope, text) is a database constraint.
/// </summary>
public sealed class ProductAliasAggregate : AggregateRoot<ProductAliasId>
{
    private ProductAliasAggregate() { }

    public ProductScope Scope { get; private set; } = null!;
    public string Text { get; private set; } = null!;
    public ProductId ProductId { get; private set; }

    public static ProductAliasAggregate Learn(ProductAliasId id, ProductScope scope, NormalizedText text, ProductId productId)
    {
        // MK5: a line that was only tokens names nothing
        Ensure.That(text.Text.Length > 0, CommonError.Validation, ("text", text.Text));
        var alias = new ProductAliasAggregate { Id = id, Scope = scope, Text = text.Text, ProductId = productId };
        alias.Raise(new ProductAliasLearnedDomainEvent(id, scope.HouseholdId, text.Text, productId));
        return alias;
    }

    /// <summary>The same text in the same scope now names another product (MK5: repointed, not duplicated).</summary>
    public void Repoint(ProductId productId)
    {
        if (productId == ProductId)
        {
            return;
        }

        ProductId = productId;
        Raise(new ProductAliasRepointedDomainEvent(Id, productId));
    }
}
