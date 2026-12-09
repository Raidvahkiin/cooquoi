using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Platform.Concurrency;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd;
using Wolverine.Attributes;
using Wolverine.Http;

namespace Cooquoi.Context.Market.Features.GetProduct;

public static class GetProductEndpoint
{
    private const string BarcodeProperty = "Barcode";

    /// <summary>OpenAPI responses of the contract template.</summary>
    public static void Configure(HttpChain chain) => OperationContract.Read(chain);

    /// <summary>Q3: a shared product or one of the caller's household; another household's is a 404. <c>ETag</c> = version.</summary>
    [WolverineGet("/v1/products/{productId}", OperationId = "getProduct")]
    [Authorize]
    [NonTransactional]
    public static async Task<ProductDetail> Get(
        Guid productId,
        CurrentHousehold household,
        FoodpediaIngredientFacts foodpedia,
        MarketDbContext db,
        HttpRequest request,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        var householdId = await household.GetIdAsync(cancellationToken);
        var id = new ProductId(productId);
        var found = await db.Products.AsNoTracking()
            .Where(candidate => candidate.Id == id && (candidate.Scope.HouseholdId == householdId || candidate.Scope.HouseholdId == null))
            .Select(candidate => new { Product = candidate, Barcode = EF.Property<string?>(candidate, BarcodeProperty) })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw CommonError.NotFound.ToException(("resource", "Product"), ("id", productId));
        var product = found.Product;
        var names = await foodpedia.NamesAsync(
            product.IngredientId is { } ingredientId ? [ingredientId] : [], Locale.FromTagOrDefault(request.Headers.AcceptLanguage.FirstOrDefault()), cancellationToken);

        IfMatch.SetETag(response, product.Version);
        return new ProductDetail(
            productId,
            ScopeCodes.Of(product.Scope.IsShared),
            product.Name.Value,
            ContractEnumNames.ToCode(product.Source),
            product.IngredientRetired,
            product.Version,
            product.Brand,
            found.Barcode,
            product.IngredientId,
            product.IngredientId is { } linked ? names.GetValueOrDefault(linked) : null,
            product.PackSize is { } size ? new PackSizeView(size.Amount, size.Unit.Code) : null);
    }
}
