using Cooquoi.Context.Market.Domain.Products;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.ProductAliases.Events;

/// <summary>An alias now names another product.</summary>
public sealed record ProductAliasRepointedDomainEvent(ProductAliasId ProductAliasId, ProductId ProductId) : IDomainEvent;
