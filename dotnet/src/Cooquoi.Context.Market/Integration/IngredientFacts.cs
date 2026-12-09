using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Integration;

/// <summary>What Market needs to know of a Foodpedia ingredient (MK3): whether it is retired and the units it knows.</summary>
public sealed record IngredientFacts(Guid IngredientId, bool IsRetired, IReadOnlySet<Unit> KnownUnits);
