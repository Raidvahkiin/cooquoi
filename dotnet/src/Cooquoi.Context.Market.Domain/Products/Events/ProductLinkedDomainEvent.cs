using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Products.Events;

/// <summary>The ingredient link or pack size of a product changed; no ingredient means unlinked.</summary>
public sealed record ProductLinkedDomainEvent(ProductId ProductId, Guid? IngredientId, decimal? PackAmount, string? PackUnit) : IDomainEvent;
