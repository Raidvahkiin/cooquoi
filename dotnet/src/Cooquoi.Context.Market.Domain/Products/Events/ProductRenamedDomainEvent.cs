using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Products.Events;

/// <summary>The name or brand of a product changed.</summary>
public sealed record ProductRenamedDomainEvent(ProductId ProductId, string Name, string? Brand) : IDomainEvent;
