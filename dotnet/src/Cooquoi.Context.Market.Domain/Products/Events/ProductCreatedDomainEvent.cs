using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Products.Events;

/// <summary>A product was created; no household means shared.</summary>
public sealed record ProductCreatedDomainEvent(ProductId ProductId, Guid? HouseholdId, string Name) : IDomainEvent;
