using Cooquoi.Context.Market.Domain.Products;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.ProductAliases.Events;

/// <summary>A normalized text now names a product; no household means shared.</summary>
public sealed record ProductAliasLearnedDomainEvent(ProductAliasId ProductAliasId, Guid? HouseholdId, string Text, ProductId ProductId) : IDomainEvent;
