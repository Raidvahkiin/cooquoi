using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks.Events;

/// <summary>A shelf life was learned for a storage from a typed expiry at put-away (FV15).</summary>
public sealed record ShelfLifeRememberedDomainEvent(IngredientStockId IngredientStockId, StorageType Storage, int Days) : IDomainEvent;
