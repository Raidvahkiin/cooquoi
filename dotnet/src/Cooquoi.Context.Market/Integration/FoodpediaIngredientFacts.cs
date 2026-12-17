using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Foodpedia.PublicApi;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Integration;

/// <summary>Answers "exists, retired, known units" per ingredient from the Foodpedia published queries (P1, P2); the only place that knows Foodpedia.</summary>
public sealed class FoodpediaIngredientFacts(IFoodpediaCatalog catalog)
{
    /// <summary>The facts of the ingredient, or null when Foodpedia does not know it.</summary>
    public async Task<LinkedIngredient?> FindAsync(Guid ingredientId, CancellationToken cancellationToken)
    {
        var ingredient = (await catalog.GetIngredientsAsync([ingredientId], Locale.English, cancellationToken)).SingleOrDefault();
        if (ingredient is null)
        {
            return null;
        }

        var factors = await catalog.GetDefaultFactorsAsync([ingredientId], Unit.All, cancellationToken);
        var converted = factors.GetValueOrDefault(ingredientId);
        // known: the units converting universally to the base unit, plus those Foodpedia converts by default
        var knownUnits = Unit.All
            .Where(unit => unit.ConvertsUniversallyTo(ingredient.BaseUnit) || converted?.ContainsKey(unit) == true)
            .ToHashSet();
        return new LinkedIngredient(ingredientId, !ingredient.IsActive, knownUnits);
    }

    /// <summary>The names of the known ingredients in the locale (or English), by id.</summary>
    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> ingredientIds, Locale locale, CancellationToken cancellationToken) =>
        ingredientIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await catalog.GetIngredientsAsync(ingredientIds, locale, cancellationToken)).ToDictionary(ingredient => ingredient.Id, ingredient => ingredient.Name);

    /// <summary>The known ingredients among <paramref name="ingredientIds"/> with their name in the locale (or English) and whether they are retired, by id.</summary>
    public async Task<IReadOnlyDictionary<Guid, IngredientInfo>> InfoAsync(IReadOnlyCollection<Guid> ingredientIds, Locale locale, CancellationToken cancellationToken) =>
        ingredientIds.Count == 0
            ? new Dictionary<Guid, IngredientInfo>()
            : (await catalog.GetIngredientsAsync(ingredientIds, locale, cancellationToken))
                .ToDictionary(ingredient => ingredient.Id, ingredient => new IngredientInfo(ingredient.Name, !ingredient.IsActive));

    /// <summary>The ids of the best matching active ingredients for the text, most relevant first.</summary>
    public Task<IReadOnlyList<Guid>> SearchAsync(string text, Locale locale, int limit, CancellationToken cancellationToken) =>
        catalog.SearchIngredientIdsAsync(text, locale, limit, cancellationToken);

    /// <summary>The ids of the active ingredients in the same Foodpedia category as the given ones (the given ones excluded).</summary>
    public async Task<IReadOnlyList<Guid>> SameCategoryAsync(IReadOnlyCollection<Guid> ingredientIds, CancellationToken cancellationToken) =>
        ingredientIds.Count == 0 ? [] : await catalog.GetIngredientIdsInSameCategoryAsync(ingredientIds, cancellationToken);
}

/// <summary>What the resolver needs to show an ingredient: its name and whether it is retired.</summary>
public sealed record IngredientInfo(string Name, bool IsRetired);
