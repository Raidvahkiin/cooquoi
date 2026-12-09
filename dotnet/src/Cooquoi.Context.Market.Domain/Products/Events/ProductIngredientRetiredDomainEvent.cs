using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Products.Events;

/// <summary>The Foodpedia ingredient of this product was retired; it cannot reach stock until relinked.</summary>
public sealed record ProductIngredientRetiredDomainEvent(ProductId ProductId, Guid IngredientId) : IDomainEvent;
