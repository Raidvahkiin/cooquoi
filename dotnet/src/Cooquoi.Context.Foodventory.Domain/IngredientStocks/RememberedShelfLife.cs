using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;

namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

/// <summary>The household's own "this keeps <paramref name="Days"/> days in <paramref name="Storage"/>" (FV15).</summary>
public sealed record RememberedShelfLife(StorageType Storage, int Days);
