using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Resolving;
using Cooquoi.Context.Market.Features.SearchProducts;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd;
using Resolved = Cooquoi.Context.Market.Domain.Resolving;

namespace Cooquoi.Context.Market.Features.ResolveProducts;

/// <summary>
/// Q1: normalizes every line, finds exact aliases of all of them in one query, searches products and ingredients only for the
/// lines without one, then reads the names, products and pack sizes the answers need in one query each. Reads only.
/// </summary>
internal sealed class ProductResolver(MarketDbContext db, FoodpediaIngredientFacts foodpedia, Guid householdId)
{
    private const int ProductsPerLine = 5;
    private const int IngredientsPerLine = 3;

    private sealed record Typed(string Text, Guid? Hint, NormalizedText Normalized);

    private sealed record Found(Typed Line, IReadOnlyList<Resolved.Candidate> Candidates, IReadOnlySet<ProductId> AliasProducts, IReadOnlySet<ProductId> SearchProducts);

    private sealed record ProductFacts(ProductId Id, string Name, bool IsShared, Guid? IngredientId, PackSize? PackSize);

    public async Task<ResolveProductsResult> ResolveAsync(IReadOnlyList<ResolveLine> lines, Locale locale, CancellationToken cancellationToken)
    {
        var typed = lines.Select(line => new Typed(line.Text, line.IngredientId, TextNormalizer.Normalize(line.Text))).ToList();
        var aliases = await AliasHitsAsync(typed, cancellationToken);

        var found = new List<Found>();
        foreach (var line in typed)
        {
            var exact = aliases.GetValueOrDefault(line.Normalized.Text)?.Where(hit => line.Hint is null || hit.IngredientId == line.Hint).ToList() ?? [];
            // shortcut: two sequential queries per line without an exact alias; batch them when lists of 50 get slow.
            found.Add(exact.Count > 0
                ? new Found(line, Resolved.CandidateRanking.Rank(exact, [], []), exact.Select(hit => hit.ProductId).ToHashSet(), new HashSet<ProductId>())
                : await SearchAsync(line, locale, cancellationToken));
        }

        var all = found.SelectMany(f => f.Candidates).ToList();
        var ingredientIds = all.Select(candidate => candidate.IngredientId).OfType<Guid>().Concat(typed.Select(line => line.Hint).OfType<Guid>()).Distinct().ToList();
        var ingredients = await foodpedia.InfoAsync(ingredientIds, locale, cancellationToken);
        EnsureHintsUsable(typed, ingredients);

        var products = await ProductsAsync(all, cancellationToken);
        var sizes = await PackSizesSeenAsync(all.Select(candidate => candidate.IngredientId).OfType<Guid>().Distinct().ToList(), cancellationToken);

        return new ResolveProductsResult([.. found.Select(f => ToLine(f, ingredients, products, sizes))]);
    }

    private async Task<Dictionary<string, List<AliasHit>>> AliasHitsAsync(IReadOnlyList<Typed> lines, CancellationToken cancellationToken)
    {
        var texts = lines.Select(line => line.Normalized.Text).Where(text => text.Length > 0).Distinct().ToList();
        var rows = await (
            from alias in db.ProductAliases.AsNoTracking()
            join product in db.Products.AsNoTracking() on alias.ProductId equals product.Id
            where texts.Contains(alias.Text) && (alias.Scope.HouseholdId == householdId || alias.Scope.HouseholdId == null)
            select new { alias.Text, alias.ProductId, IsShared = alias.Scope.HouseholdId == null, product.IngredientId })
            .ToListAsync(cancellationToken);
        return rows.GroupBy(row => row.Text).ToDictionary(
            group => group.Key,
            group => group.Select(row => new AliasHit(row.ProductId, row.IsShared ? ProductScope.Shared : ProductScope.Household(householdId), row.IngredientId)).ToList());
    }

    private async Task<Found> SearchAsync(Typed line, Locale locale, CancellationToken cancellationToken)
    {
        var text = line.Normalized.Text;
        if (text.Length == 0)
        {
            return new Found(line, [], new HashSet<ProductId>(), new HashSet<ProductId>());
        }

        var rows = ProductSearch.Rows(db, householdId, text);
        if (line.Hint is { } pinned)
        {
            rows = rows.Where(row => row.IngredientId == pinned);
        }

        var productRows = await ProductSearch.Sorts.Apply(rows, ProductSearch.DefaultSort(text), row => row.Id).Take(ProductsPerLine).ToListAsync(cancellationToken);
        var hits = productRows.Select(row => new ProductHit(
            row.Id, row.IsShared ? ProductScope.Shared : ProductScope.Household(householdId), row.IngredientId, Math.Clamp((decimal)(row.Score ?? 0f), 0m, 1m)));

        // the catalogue ranks, it does not score: the best match counts for 0.8, each next one 0.1 less
        var ingredientIds = line.Hint is { } hint ? [hint] : await foodpedia.SearchAsync(text, locale, IngredientsPerLine, cancellationToken);
        var ingredientHits = ingredientIds.Select((id, index) => new IngredientHit(id, line.Hint is null ? 0.8m - 0.1m * index : 1m));

        var candidates = Resolved.CandidateRanking.Rank([], hits, ingredientHits);
        return new Found(line, candidates, new HashSet<ProductId>(), productRows.Select(row => row.Id).ToHashSet());
    }

    private static void EnsureHintsUsable(IEnumerable<Typed> lines, IReadOnlyDictionary<Guid, IngredientInfo> ingredients)
    {
        foreach (var hint in lines.Select(line => line.Hint).OfType<Guid>().Distinct())
        {
            var info = ingredients.GetValueOrDefault(hint) ?? throw CommonError.NotFound.ToException(("resource", "Ingredient"), ("id", hint));
            Ensure.That(!info.IsRetired, MarketError.IngredientRetired, ("ingredientId", hint));
        }
    }

    private async Task<Dictionary<ProductId, ProductFacts>> ProductsAsync(IEnumerable<Resolved.Candidate> candidates, CancellationToken cancellationToken)
    {
        var ids = candidates.Select(candidate => candidate.ProductId).OfType<ProductId>().Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var rows = await db.Products.AsNoTracking().Where(product => ids.Contains(product.Id))
            .Select(product => new ProductRowFacts(
                product.Id, product.Name, product.Scope.HouseholdId == null, product.IngredientId,
                product.PackSize == null ? null : product.PackSize.Amount, product.PackSize == null ? null : product.PackSize.Unit))
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(row => row.Id, row => row.ToFacts());
    }

    /// <summary>The pack sizes of the products linked to these ingredients: household first, then shared.</summary>
    private async Task<List<(PackSizeSeen Seen, ProductFacts Product)>> PackSizesSeenAsync(List<Guid> ingredientIds, CancellationToken cancellationToken)
    {
        if (ingredientIds.Count == 0)
        {
            return [];
        }

        var rows = await db.Products.AsNoTracking()
            .Where(product => product.IngredientId != null && ingredientIds.Contains(product.IngredientId.Value) && product.PackSize != null
                && (product.Scope.HouseholdId == householdId || product.Scope.HouseholdId == null))
            .Select(product => new ProductRowFacts(
                product.Id, product.Name, product.Scope.HouseholdId == null, product.IngredientId, product.PackSize!.Amount, product.PackSize.Unit))
            .ToListAsync(cancellationToken);
        return [.. rows.OrderBy(row => row.IsShared).ThenBy(row => row.Name.Value, StringComparer.Ordinal).Select(row => row.ToFacts())
            .Select(facts => (new PackSizeSeen(facts.IngredientId!.Value, facts.PackSize!, facts.IsShared ? ProductScope.Shared : ProductScope.Household(householdId)), facts))];
    }

    private static ResolvedLine ToLine(
        Found found,
        IReadOnlyDictionary<Guid, IngredientInfo> ingredients,
        IReadOnlyDictionary<ProductId, ProductFacts> products,
        List<(PackSizeSeen Seen, ProductFacts Product)> sizes)
    {
        var normalized = found.Line.Normalized;
        var candidates = found.Candidates.Select(candidate => ToCandidate(candidate, ingredients, products)).ToList();
        var questions = FollowUpQuestions.For(normalized, found.Candidates, sizes.Select(size => size.Seen))
            .Select(question => ToQuestion(question, ingredients, sizes)).ToList();
        return new ResolvedLine(found.Line.Text, normalized.Text, candidates, questions, normalized.Quantity, ToView(normalized.Hint));
    }

    private static string? NameOf(IReadOnlyDictionary<Guid, IngredientInfo> ingredients, Guid? id) =>
        id is { } value ? ingredients.GetValueOrDefault(value)?.Name : null;

    private static Candidate ToCandidate(
        Resolved.Candidate candidate, IReadOnlyDictionary<Guid, IngredientInfo> ingredients, IReadOnlyDictionary<ProductId, ProductFacts> products)
    {
        var product = candidate.ProductId is { } id ? products.GetValueOrDefault(id) : null;
        var matchedBy = candidate.Kind switch
        {
            CandidateKind.Alias => "alias",
            CandidateKind.Product => "productSearch",
            _ => "ingredientSearch",
        };
        return new Candidate(
            candidate.Kind == CandidateKind.NewProduct ? "newProduct" : "product", (double)candidate.Confidence, matchedBy,
            candidate.ProductId?.Value, product?.Name, candidate.IngredientId, NameOf(ingredients, candidate.IngredientId), ToView(product?.PackSize));
    }

    private static Question ToQuestion(
        FollowUpQuestion question, IReadOnlyDictionary<Guid, IngredientInfo> ingredients, List<(PackSizeSeen Seen, ProductFacts Product)> sizes) =>
        question switch
        {
            IngredientQuestion ingredient => new Question("ingredient",
                IngredientChoices: [.. ingredient.Choices.Select(id => new IngredientChoice(id, NameOf(ingredients, id) ?? string.Empty))]),
            PackSizeQuestion packSize => new Question("packSize",
                PackSizeChoices: [.. packSize.Choices.Select(choice =>
                {
                    var representative = sizes.FirstOrDefault(size => size.Seen.PackSize == choice).Product;
                    return new PackSizeChoice(ToView(choice)!, representative?.Id.Value, representative?.Name);
                })]),
            _ => new Question("quantity"),
        };

    private static PackSizeView? ToView(PackSize? size) => size is null ? null : new PackSizeView(size.Amount, size.Unit.Code);

    private sealed record ProductRowFacts(ProductId Id, ProductName Name, bool IsShared, Guid? IngredientId, decimal? Amount, Unit? Unit)
    {
        public ProductFacts ToFacts() => new(Id, Name.Value, IsShared, IngredientId, Amount is { } amount && Unit is { } unit ? new PackSize(amount, unit) : null);
    }
}
