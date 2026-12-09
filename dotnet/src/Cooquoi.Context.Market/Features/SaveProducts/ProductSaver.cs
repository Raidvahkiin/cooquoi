using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Features.SaveProducts;

/// <summary>Loads what the batch edits, then makes one domain call per item (MK1, MK3, MK6, MK10); Wolverine saves the batch.</summary>
internal sealed class ProductSaver(MarketDbContext db, FoodpediaIngredientFacts foodpedia, Guid householdId)
{
    private readonly Dictionary<Guid, IngredientFacts> _facts = [];

    public async Task<IReadOnlyList<SavedProduct>> SaveAsync(IReadOnlyList<SaveProduct> items, CancellationToken cancellationToken)
    {
        var ids = items.Select(item => new ProductId(item.Id)).ToList();
        // another household's product is invisible: an edit of it is a 404, a create with its id a 409 at the primary key
        var existing = (await db.Products
            .Where(product => ids.Contains(product.Id) && (product.Scope.HouseholdId == householdId || product.Scope.HouseholdId == null))
            .ToListAsync(cancellationToken)).ToDictionary(product => product.Id.Value);
        var saved = new List<SavedProduct>();
        foreach (var item in items)
        {
            var details = new ProductDetails(
                new ProductName(item.Name), item.Brand, item.IngredientId, item.PackSize is { } size ? new PackSize(size.Amount, Unit.FromCode(size.Unit)!) : null);
            var facts = await FactsAsync(item.IngredientId, cancellationToken);
            var knownUnits = facts?.KnownUnits ?? new HashSet<Unit>();
            if (existing.TryGetValue(item.Id, out var product))
            {
                // MK10: the version read with the product
                if (item.Version != product.Version)
                {
                    throw item.Version is null
                        ? CommonError.AlreadyExists.ToException(("resource", "Product"), ("id", item.Id))
                        : CommonError.VersionMismatch.ToException(("expected", item.Version), ("current", product.Version));
                }

                EnsureLinkable(facts, product.IngredientId);
                product.Edit(details, knownUnits);
                saved.Add(new SavedProduct(item.Id, product.Version + (product.DomainEvents.Count == 0 ? 0 : 1)));
                continue;
            }

            if (item.Version is not null)
            {
                throw CommonError.NotFound.ToException(("resource", "Product"), ("id", item.Id));
            }

            EnsureLinkable(facts, null);
            db.Products.Add(ProductAggregate.CreateForHousehold(new ProductId(item.Id), householdId, details, ProductSource.Household, knownUnits));
            saved.Add(new SavedProduct(item.Id, 0));
        }

        return saved;
    }

    private async Task<IngredientFacts?> FactsAsync(Guid? ingredientId, CancellationToken cancellationToken)
    {
        if (ingredientId is not { } id)
        {
            return null;
        }

        if (!_facts.TryGetValue(id, out var facts))
        {
            facts = await foodpedia.FindAsync(id, cancellationToken)
                ?? throw CommonError.NotFound.ToException(("resource", "Ingredient"), ("id", id));
            _facts[id] = facts;
        }

        return facts;
    }

    /// <summary>A retired ingredient cannot be newly linked; one already linked stays until relinked.</summary>
    private static void EnsureLinkable(IngredientFacts? facts, Guid? currentIngredientId)
    {
        if (facts is { IsRetired: true } && facts.IngredientId != currentIngredientId)
        {
            throw MarketError.IngredientRetired.ToException(("ingredientId", facts.IngredientId));
        }
    }
}
