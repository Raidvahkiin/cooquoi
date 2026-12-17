using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Context.Market.Persistence.Lookups;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Features.SaveProducts;

/// <summary>Loads what the batch edits, then makes one domain call per item (MK1, MK3, MK4, MK6, MK10); Wolverine saves the batch.</summary>
internal sealed class ProductSaver(MarketDbContext db, FoodpediaIngredientFacts foodpedia, Guid householdId)
{
    private readonly Dictionary<Guid, LinkedIngredient> _ingredients = [];

    public async Task<IReadOnlyList<SavedProduct>> SaveAsync(IReadOnlyList<SaveProduct> items, CancellationToken cancellationToken)
    {
        var ids = items.Select(item => new ProductId(item.Id)).ToList();
        // another household's product is invisible: an edit of it is a 404, a create with its id a 409 at the primary key
        var existing = await VisibleProductLookup.LoadAsync(db, householdId, ids, cancellationToken);
        var saved = new List<SavedProduct>();
        foreach (var item in items)
        {
            var details = new ProductDetails(
                new ProductName(item.Name), item.Brand, item.IngredientId, item.PackSize is { } size ? new PackSize(size.Amount, Unit.FromCode(size.Unit)!) : null);
            var ingredient = await IngredientAsync(item.IngredientId, cancellationToken);
            if (!existing.TryGetValue(new ProductId(item.Id), out var product))
            {
                product = ProductAggregate.CreateForHousehold(new ProductId(item.Id), householdId, details, ProductSource.Household, ingredient, item.Version);
                db.Products.Add(product);
            }
            else
            {
                product.Edit(details, ingredient, item.Version);
            }

            saved.Add(new SavedProduct(product));
        }

        await AliasLearner.LearnAsync(db, householdId, items.Select(item => (item.Text, new ProductId(item.Id))), cancellationToken);

        return saved;
    }

    private async Task<LinkedIngredient?> IngredientAsync(Guid? ingredientId, CancellationToken cancellationToken)
    {
        if (ingredientId is not { } id)
        {
            return null;
        }

        if (!_ingredients.TryGetValue(id, out var ingredient))
        {
            ingredient = await foodpedia.FindAsync(id, cancellationToken)
                ?? throw CommonError.NotFound.ToException(("resource", "Ingredient"), ("id", id));
            _ingredients[id] = ingredient;
        }

        return ingredient;
    }
}
