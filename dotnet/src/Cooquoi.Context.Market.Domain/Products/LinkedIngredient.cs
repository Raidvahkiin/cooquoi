using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Domain.Products;

/// <summary>What Foodpedia says of the ingredient a product links to: its id, whether it is retired and the units it knows (MK3).</summary>
public sealed record LinkedIngredient(Guid Id, bool IsRetired, IReadOnlySet<Unit> KnownUnits);
